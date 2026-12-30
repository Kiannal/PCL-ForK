Imports System.Diagnostics
Imports System.IO
Imports System.IO.Compression
Imports System.Net
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

' Minecraft 基岩版（Windows 版）管理：
' - 通过 Microsoft Store 官方接口下载/更新商店版本
' - 从版本数据库获取基岩版各版本，下载 Appx / MSIXVC，解压并注册为本地多版本
' - 检测已安装包、切换版本、启动与卸载
Public Class ModBedrock

    Public Const ProductId As String = "9NBLGGH2JHXJ"
    Public Const PackageFamily As String = "Microsoft.MinecraftUWP_8wekyb3d8bbwe"
    Public Const PackageName As String = "Microsoft.MinecraftUWP"
    Public Const AppUserModelId As String = "Microsoft.MinecraftUWP_8wekyb3d8bbwe!Game"
    Public Const StoreWebUrl As String = "https://www.xbox.com/zh-cn/games/store/minecraft-java-bedrock-edition-for-pc/9nxp44l49shj"

    Private Const VersionListUrl As String = "https://data.mcappx.com/v2/bedrock.json"
    Private Const VersionListUserAgent As String = "mcappx_developer"
    Private Const Fe3Url As String = "https://fe3.delivery.mp.microsoft.com/ClientWebService/client.asmx/secured"
    Private Const Fe3DeviceAttributes As String = "E:BranchReadinessLevel=CBB&DchuNvidiaGrfxExists=1&ProcessorIdentifier=Intel64%20Family%206%20Model%2063%20Stepping%202&CurrentBranch=rs4_release&DataVer_RS5=1942&FlightRing=Retail&AttrDataVer=57&InstallLanguage=en-US&DchuAmdGrfxExists=1&OSUILocale=en-US&InstallationType=Client&FlightingBranchName=&Version_RS5=10&UpgEx_RS5=Green&GStatus_RS5=2&OSSkuId=48&App=WU&InstallDate=1529700913&ProcessorManufacturer=GenuineIntel&AppVer=10.0.17134.471&OSArchitecture=AMD64&UpdateManagementGroup=2&IsDeviceRetailDemo=0&HidOverGattReg=C%3A%5CWINDOWS%5CSystem32%5CDriverStore%5CFileRepository%5Chidbthle.inf_amd64_467f181075371c89%5CMicrosoft.Bluetooth.Profiles.HidOverGatt.dll&IsFlightingEnabled=0&DchuIntelGrfxExists=1&TelemetryLevel=1&DefaultUserRegion=244&DeferFeatureUpdatePeriodInDays=365&Bios=Unknown&WuClientVer=10.0.17134.471&PausedFeatureStatus=1&Steam=URL%3Asteam%20protocol&Free=8to16&OSVersion=10.0.17134.472&DeviceFamily=Windows.Desktop"

    Public Class BedrockPackageInfo
        Public Installed As Boolean = False
        Public Version As String = ""
        Public PackageFullName As String = ""
        Public Status As String = ""
        Public InstallLocation As String = ""
        Public Aumid As String = ""
        Public IsLocal As Boolean = False
    End Class

    Public Class BedrockVersionInfo
        Public Property Version As String = ""
        Public Property RawId As String = ""
        Public Property RawVersion As String = ""
        Public Property BuildType As String = "UWP"
        Public Property ReleaseType As String = "Release"
        Public Property ReleaseDate As String = ""
        Public Property DownloadSource As String = ""
    End Class

    Public Class BedrockLocalVersion
        Public Property Version As String = ""
        Public Property RawId As String = ""
        Public Property RawVersion As String = ""
        Public Property BuildType As String = "UWP"
        Public Property ReleaseType As String = "Release"
        Public Property ReleaseDate As String = ""
        Public Property FolderPath As String = ""
        Public Property PackageFile As String = ""
        Public Property SizeBytes As Long = 0
        Public Property Active As Boolean = False
    End Class

    Private Class VersionListCache
        Public Property Time As Long = 0
        Public Property Versions As List(Of BedrockVersionInfo) = New List(Of BedrockVersionInfo)
    End Class

    Private Class VersionMarker
        Public Property version As String = ""
        Public Property id As String = ""
        Public Property rawVersion As String = ""
        Public Property buildType As String = "UWP"
        Public Property releaseType As String = "Release"
        Public Property releaseDate As String = ""
        Public Property packageFile As String = ""
        Public Property size As Long = 0
    End Class

    Public Delegate Sub BedrockProgressDelegate(Stage As String, Percent As Double, Detail As String)

    ''' <summary>
    ''' 启动页当前选中的基岩版本地版本；为 Nothing 时启动页使用 Java 版版本。
    ''' </summary>
    Public Shared SelectedLaunchVersion As BedrockLocalVersion = Nothing

    Private Shared Function GetPowerShellPath() As String
        Try
            Dim P As String = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell\v1.0\powershell.exe")
            If IO.File.Exists(P) Then Return P
        Catch
        End Try
        Return "powershell.exe"
    End Function

    Private Shared Function RunPowerShellFile(Content As String, Arguments As String, TimeoutMs As Integer) As String
        Dim ScriptPath As String = IO.Path.Combine(PathTemp, "pcl_bedrock_" & Guid.NewGuid().ToString("N") & ".ps1")
        Try
            IO.File.WriteAllText(ScriptPath, Content, New UTF8Encoding(False))
            Dim Info As New ProcessStartInfo(GetPowerShellPath(), "-NoProfile -ExecutionPolicy Bypass -File """ & ScriptPath & """ " & Arguments) With {
                .UseShellExecute = False,
                .CreateNoWindow = True,
                .RedirectStandardOutput = True,
                .RedirectStandardError = True,
                .StandardOutputEncoding = Encoding.UTF8,
                .StandardErrorEncoding = Encoding.UTF8
            }
            Using Proc As Process = Process.Start(Info)
                Dim OutTask As Threading.Tasks.Task(Of String) = Proc.StandardOutput.ReadToEndAsync()
                Dim ErrTask As Threading.Tasks.Task(Of String) = Proc.StandardError.ReadToEndAsync()
                If Not Proc.WaitForExit(TimeoutMs) Then
                    Try
                        Proc.Kill()
                    Catch
                    End Try
                    Throw New TimeoutException("PowerShell 操作超时")
                End If
                Dim Out As String = OutTask.Result
                Dim Err As String = ErrTask.Result
                If Out.Trim().Length > 0 Then Return Out
                Return Err
            End Using
        Finally
            Try
                If IO.File.Exists(ScriptPath) Then IO.File.Delete(ScriptPath)
            Catch
            End Try
        End Try
    End Function

    ''' <summary>
    ''' 以管理员身份运行一段 PowerShell 脚本（会触发 UAC 提示），脚本结果通过临时日志返回。
    ''' </summary>
    Private Shared Function RunElevatedPowerShell(InnerScript As String, TimeoutMs As Integer) As String
        Dim LogPath As String = IO.Path.Combine(PathTemp, "pcl_bedrock_elev_" & Guid.NewGuid().ToString("N") & ".txt")
        Try
            If IO.File.Exists(LogPath) Then IO.File.Delete(LogPath)
            Dim EscapedLog As String = LogPath.Replace("'", "''")
            Dim Wrapped As String = "try { " & InnerScript & " [IO.File]::WriteAllText('" & EscapedLog & "', 'OK') } catch { [IO.File]::WriteAllText('" & EscapedLog & "', 'ERROR|' + $_.Exception.Message) }"
            Dim Encoded As String = Convert.ToBase64String(Encoding.Unicode.GetBytes(Wrapped))
            Dim Outer As String = String.Join(vbLf, {
                "$ErrorActionPreference = 'Stop'",
                "try {",
                "  Start-Process -FilePath 'powershell.exe' -Verb RunAs -Wait -WindowStyle Hidden -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-EncodedCommand','" & Encoded & "'",
                "} catch {",
                "  [IO.File]::WriteAllText('" & EscapedLog & "', 'ERROR|' + $_.Exception.Message)",
                "}"
            })
            RunPowerShellFile(Outer, "", TimeoutMs)
            If IO.File.Exists(LogPath) Then
                Dim Result As String = IO.File.ReadAllText(LogPath, Encoding.UTF8).Trim()
                If Result.StartsWith("ERROR|") Then Return Result.Substring(6)
                If Result = "OK" Then Return Nothing
                Return If(Result = "", "操作未返回结果", Result)
            End If
            Return "操作被取消或未完成"
        Catch ex As Exception
            Return ex.Message
        Finally
            Try
                If IO.File.Exists(LogPath) Then IO.File.Delete(LogPath)
            Catch
            End Try
        End Try
    End Function

    ' -------------------- 已安装包查询 / 启动 / 卸载 --------------------

    ''' <summary>
    ''' 查询当前用户是否已安装 Minecraft 基岩版（Windows 版）。
    ''' </summary>
    Public Shared Function GetInstalled() As BedrockPackageInfo
        Dim Result As New BedrockPackageInfo
        Try
            Dim Script As String = String.Join(vbLf, {
                "$ErrorActionPreference = 'SilentlyContinue'",
                "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8",
                "$p = Get-AppxPackage -Name '" & PackageName & "' | Select-Object -First 1",
                "if ($null -eq $p) { [Console]::Out.WriteLine('NOT_INSTALLED'); exit 0 }",
                "[Console]::Out.WriteLine('INSTALLED')",
                "[Console]::Out.WriteLine('VERSION=' + $p.Version.ToString())",
                "[Console]::Out.WriteLine('FULLNAME=' + $p.PackageFullName)",
                "[Console]::Out.WriteLine('STATUS=' + [string]$p.Status)",
                "[Console]::Out.WriteLine('LOCATION=' + $p.InstallLocation)",
                "$aumid = ''",
                "try { $appId = @((Get-AppxPackageManifest $p).Package.Applications.Application)[0].Id; if ($appId) { $aumid = $p.PackageFamilyName + '!' + $appId } } catch { }",
                "[Console]::Out.WriteLine('AUMID=' + $aumid)"
            })
            Dim Out As String = RunPowerShellFile(Script, "", 15000)
            For Each RawLine As String In Out.Replace(vbCrLf, vbLf).Split(ChrW(10))
                Dim Line As String = RawLine.Trim()
                If Line = "INSTALLED" Then
                    Result.Installed = True
                ElseIf Line.StartsWithF("VERSION=") Then
                    Result.Version = Line.Substring(8).Trim()
                ElseIf Line.StartsWithF("FULLNAME=") Then
                    Result.PackageFullName = Line.Substring(9).Trim()
                ElseIf Line.StartsWithF("STATUS=") Then
                    Result.Status = Line.Substring(7).Trim()
                ElseIf Line.StartsWithF("LOCATION=") Then
                    Result.InstallLocation = Line.Substring(9).Trim()
                ElseIf Line.StartsWithF("AUMID=") Then
                    Result.Aumid = Line.Substring(6).Trim()
                End If
            Next
            If Result.Installed Then
                Dim Root As String = NormalizePath(GetVersionsRoot())
                Result.IsLocal = Result.InstallLocation <> "" AndAlso NormalizePath(Result.InstallLocation).StartsWith(Root, StringComparison.OrdinalIgnoreCase)
            End If
        Catch ex As Exception
            Logger.Warn(ex, "检测 Minecraft 基岩版安装状态失败")
        End Try
        Return Result
    End Function

    ''' <summary>
    ''' 启动已安装的 Minecraft 基岩版。返回 Nothing 表示成功，否则返回错误信息。
    ''' </summary>
    Public Shared Function Launch(Optional Aumid As String = Nothing) As String
        Try
            Dim Id As String = If(String.IsNullOrWhiteSpace(Aumid), AppUserModelId, Aumid)
            Dim Info As New ProcessStartInfo("explorer.exe", """shell:AppsFolder\" & Id & """") With {
                .UseShellExecute = True
            }
            Process.Start(Info)
            Logger.Info("正在启动 Minecraft 基岩版：" & Id)
            Return Nothing
        Catch ex As Exception
            Logger.Warn(ex, "启动 Minecraft 基岩版失败")
            Return ex.Message
        End Try
    End Function

    Public Shared Function GetDataFolder() As String
        Return IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", PackageFamily)
    End Function

    Public Shared Function IsGameRunning() As Boolean
        Try
            Return Process.GetProcessesByName("Minecraft.Windows").Length > 0
        Catch
            Return False
        End Try
    End Function

    Public Shared Sub KillRunningGame()
        Try
            For Each P As Process In Process.GetProcessesByName("Minecraft.Windows")
                Try
                    P.Kill()
                Catch
                End Try
            Next
        Catch
        End Try
    End Sub

    ''' <summary>
    ''' 卸载当前已安装的 Minecraft 基岩版。返回 Nothing 表示成功，否则返回错误信息。
    ''' </summary>
    Public Shared Function Uninstall(PackageFullName As String) As String
        If String.IsNullOrWhiteSpace(PackageFullName) Then Return "未找到已安装的基岩版包"
        Try
            Dim Script As String = String.Join(vbLf, {
                "$ErrorActionPreference = 'Stop'",
                "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8",
                "try {",
                "  Remove-AppxPackage -Package '" & PackageFullName.Replace("'", "''") & "'",
                "  [Console]::Out.WriteLine('OK')",
                "} catch {",
                "  [Console]::Out.WriteLine('ERROR|' + $_.Exception.Message)",
                "  exit 1",
                "}"
            })
            Dim Out As String = RunPowerShellFile(Script, "", 120000).Trim()
            If Out.Contains("OK") AndAlso Not Out.Contains("ERROR|") Then Return Nothing
            If Out.Contains("ERROR|") Then Return Out.Substring(Out.IndexOf("ERROR|", StringComparison.Ordinal) + 6).Trim()
            Return If(Out = "", "卸载失败", Out)
        Catch ex As Exception
            Logger.Warn(ex, "卸载 Minecraft 基岩版失败")
            Return ex.Message
        End Try
    End Function

    ' -------------------- 商店安装 / 更新（AppInstallManager） --------------------

    ''' <summary>
    ''' 创建一个执行 Store 安装 / 更新操作的 PowerShell 进程（尚未启动）。
    ''' Mode 为 "install" 或 "update"；CancelFile 出现后脚本会取消安装。
    ''' </summary>
    Public Shared Function CreateStoreProcess(Mode As String, CancelFile As String) As Process
        Dim Script As String = String.Join(vbLf, {
            "param([string]$ProductId, [string]$Pfn, [string]$Mode, [string]$CancelFile)",
            "$ErrorActionPreference = 'Stop'",
            "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8",
            "function Emit([string]$s) { [Console]::Out.WriteLine($s); [Console]::Out.Flush() }",
            "Add-Type -AssemblyName System.Runtime.WindowsRuntime",
            "$asTaskGeneric = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]",
            "function Await($op, $type) {",
            "  $asTask = $asTaskGeneric.MakeGenericMethod($type)",
            "  $task = $asTask.Invoke($null, @($op))",
            "  $task.Wait(-1) | Out-Null",
            "  if ($task.IsFaulted) { throw $task.Exception.InnerException }",
            "  if ($task.IsCanceled) { throw 'Operation canceled' }",
            "  return $task.Result",
            "}",
            "$mgrType = [Windows.ApplicationModel.Store.Preview.InstallControl.AppInstallManager,Windows.ApplicationModel.Store.Preview.InstallControl,ContentType=WindowsRuntime]",
            "$itemType = [Windows.ApplicationModel.Store.Preview.InstallControl.AppInstallItem,Windows.ApplicationModel.Store.Preview.InstallControl,ContentType=WindowsRuntime]",
            "$listType = [System.Collections.Generic.IReadOnlyList`1].MakeGenericType(@($itemType))",
            "$mgr = [Activator]::CreateInstance($mgrType)",
            "$item = $null",
            "try {",
            "  if ($Mode -eq 'update') {",
            "    $item = Await ($mgr.UpdateAppByPackageFamilyNameAsync($Pfn)) $itemType",
            "  } else {",
            "    $items = Await ($mgr.StartProductInstallAsync($ProductId, '', '', '', $false, $false, [Guid]::NewGuid().ToString(), $null)) $listType",
            "    if ($items -and $items.Count -gt 0) { $item = $items[0] }",
            "  }",
            "} catch {",
            "  Emit ('ERROR|' + $_.Exception.Message)",
            "  exit 1",
            "}",
            "if ($null -eq $item) { Emit 'NONE'; exit 0 }",
            "Emit ('START|' + $item.ProductId + '|' + $item.PackageFamilyName)",
            "$last = ''",
            "while ($true) {",
            "  if (Test-Path -LiteralPath $CancelFile) {",
            "    try { $item.Cancel() } catch { }",
            "    Emit 'CANCELLED'",
            "    exit 0",
            "  }",
            "  try {",
            "    $st = $item.GetCurrentStatus()",
            "    $state = [string]$st.InstallState",
            "    $pct = [double]$st.PercentComplete",
            "    if ([double]::IsNaN($pct) -or $pct -lt 0 -or $pct -gt 100) { $pct = 0 }",
            "    $bytes = [uint64]$st.BytesDownloaded",
            "    $total = [uint64]$st.DownloadSizeInBytes",
            "    $err = ''",
            "    try { if ($null -ne $st.ErrorCode) { $err = [string]$st.ErrorCode.Message } } catch { }",
            "    $line = 'STATUS|' + $state + '|' + ([string]::Format([Globalization.CultureInfo]::InvariantCulture, '{0:0.0}', $pct)) + '|' + $bytes + '|' + $total + '|' + $err",
            "    if ($line -ne $last) { Emit $line; $last = $line }",
            "    if ($state -eq 'Completed') { Emit 'DONE'; exit 0 }",
            "    if ($state -eq 'Error') { if ($err -eq '') { $err = 'Microsoft Store returned an unknown error' }; Emit ('ERROR|' + $err); exit 1 }",
            "    if ($state -eq 'Canceled') { Emit 'CANCELLED'; exit 0 }",
            "  } catch {",
            "    Emit ('ERROR|' + $_.Exception.Message)",
            "    exit 1",
            "  }",
            "  Start-Sleep -Milliseconds 400",
            "}"
        })
        Dim ScriptPath As String = IO.Path.Combine(PathTemp, "pcl_bedrock_store_" & Guid.NewGuid().ToString("N") & ".ps1")
        IO.File.WriteAllText(ScriptPath, Script, New UTF8Encoding(False))
        Dim Args As String = "-NoProfile -ExecutionPolicy Bypass -File """ & ScriptPath & """ -ProductId """ & ProductId & """ -Pfn """ & PackageFamily & """ -Mode """ & Mode & """ -CancelFile """ & CancelFile & """"
        Dim Info As New ProcessStartInfo(GetPowerShellPath(), Args) With {
            .UseShellExecute = False,
            .CreateNoWindow = True,
            .RedirectStandardOutput = True,
            .RedirectStandardError = True,
            .StandardOutputEncoding = Encoding.UTF8,
            .StandardErrorEncoding = Encoding.UTF8
        }
        Return New Process With {.StartInfo = Info, .EnableRaisingEvents = False}
    End Function

    ' -------------------- 本地版本目录 / 版本列表 --------------------

    Public Shared Function GetBedrockRoot() As String
        Dim Base As String = ""
        Try
            Base = McFolderSelected
        Catch
        End Try
        If String.IsNullOrWhiteSpace(Base) Then Base = PathPure.Value
        Return IO.Path.Combine(Base, "bedrock")
    End Function

    Public Shared Function GetVersionsRoot() As String
        Return IO.Path.Combine(GetBedrockRoot(), "versions")
    End Function

    Private Shared Function GetCacheRoot() As String
        Return IO.Path.Combine(GetBedrockRoot(), ".cache")
    End Function

    Private Shared Function GetVersionListCachePath() As String
        Return IO.Path.Combine(GetBedrockRoot(), "version-db.json")
    End Function

    Private Shared Function NormalizePath(P As String) As String
        If P Is Nothing Then Return ""
        Dim Full As String = P
        Try
            Full = IO.Path.GetFullPath(P)
        Catch
        End Try
        Return Full.Replace("/"c, "\"c).TrimEnd("\"c).ToLowerInvariant()
    End Function

    Private Shared Function SafeName(Value As String) As String
        If String.IsNullOrWhiteSpace(Value) Then Return "unknown"
        Return Regex.Replace(Value, "[^0-9A-Za-z._-]", "_")
    End Function

    Private Shared Function NormalizeRawVersion(Id As String) As String
        If String.IsNullOrWhiteSpace(Id) Then Return ""
        Dim Parts As String() = Id.Split("."c)
        If Parts.Length >= 4 Then Return Id
        Return Id & ".0"
    End Function

    Private Shared Function CompareVersionStrings(A As String, B As String) As Integer
        Dim PA As String() = If(A, "").Split("."c)
        Dim PB As String() = If(B, "").Split("."c)
        For I As Integer = 0 To Math.Max(PA.Length, PB.Length) - 1
            Dim NA As Integer = 0
            Dim NB As Integer = 0
            If I < PA.Length Then Integer.TryParse(PA(I), NA)
            If I < PB.Length Then Integer.TryParse(PB(I), NB)
            If NA <> NB Then Return NA.CompareTo(NB)
        Next
        Return String.CompareOrdinal(A, B)
    End Function

    Private Shared Function HttpGetString(Url As String, UserAgent As String, TimeoutMs As Integer) As String
        Try
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12
        Catch
        End Try
        Dim Req As HttpWebRequest = DirectCast(WebRequest.Create(Url), HttpWebRequest)
        Req.Method = "GET"
        Req.UserAgent = UserAgent
        Req.Timeout = TimeoutMs
        Req.ReadWriteTimeout = TimeoutMs
        Req.AutomaticDecompression = DecompressionMethods.GZip Or DecompressionMethods.Deflate
        Using Resp As HttpWebResponse = DirectCast(Req.GetResponse(), HttpWebResponse)
            Using Reader As New StreamReader(Resp.GetResponseStream(), Encoding.UTF8)
                Return Reader.ReadToEnd()
            End Using
        End Using
    End Function

    ''' <summary>
    ''' 获取基岩版正式版版本列表；Force=False 时优先使用 24 小时内的本地缓存。
    ''' </summary>
    Public Shared Function FetchVersionList(Optional Force As Boolean = False) As List(Of BedrockVersionInfo)
        Dim CachePath As String = GetVersionListCachePath()
        If Not Force Then
            Try
                If IO.File.Exists(CachePath) Then
                    Dim Cache As VersionListCache = JsonConvert.DeserializeObject(Of VersionListCache)(IO.File.ReadAllText(CachePath, Encoding.UTF8))
                    If Cache IsNot Nothing AndAlso Cache.Versions IsNot Nothing AndAlso Cache.Versions.Count > 0 AndAlso
                       (DateTime.UtcNow.Ticks - Cache.Time) < TimeSpan.FromHours(24).Ticks Then
                        Return Cache.Versions
                    End If
                End If
            Catch
            End Try
        End If

        Dim Text As String = ""
        Dim FetchError As Exception = Nothing
        Try
            Text = HttpGetString(VersionListUrl, VersionListUserAgent, 20000)
        Catch ex As Exception
            FetchError = ex
        End Try

        If Text <> "" Then
            Try
                Dim Parsed As List(Of BedrockVersionInfo) = ParseVersionList(Text)
                If Parsed.Count > 0 Then
                    Try
                        IO.Directory.CreateDirectory(GetBedrockRoot())
                        Dim Cache As New VersionListCache With {.Time = DateTime.UtcNow.Ticks, .Versions = Parsed}
                        IO.File.WriteAllText(CachePath, JsonConvert.SerializeObject(Cache), New UTF8Encoding(False))
                    Catch
                    End Try
                    Return Parsed
                End If
            Catch ex As Exception
                FetchError = ex
            End Try
        End If

        Try
            If IO.File.Exists(CachePath) Then
                Dim Cache As VersionListCache = JsonConvert.DeserializeObject(Of VersionListCache)(IO.File.ReadAllText(CachePath, Encoding.UTF8))
                If Cache IsNot Nothing AndAlso Cache.Versions IsNot Nothing AndAlso Cache.Versions.Count > 0 Then Return Cache.Versions
            End If
        Catch
        End Try
        If FetchError IsNot Nothing Then Throw FetchError
        Throw New Exception("版本列表为空")
    End Function

    Private Shared Function ParseVersionList(Text As String) As List(Of BedrockVersionInfo)
        Dim Root As JObject = JObject.Parse(Text)
        Dim VersionsObj As JObject = TryCast(Root("From_mcappx.com"), JObject)
        If VersionsObj Is Nothing Then
            For Each Prop As JProperty In Root.Properties()
                If Prop.Name = "CreationTime" Then Continue For
                Dim Obj As JObject = TryCast(Prop.Value, JObject)
                If Obj IsNot Nothing Then
                    VersionsObj = Obj
                    Exit For
                End If
            Next
        End If
        If VersionsObj Is Nothing Then Throw New Exception("无法解析版本数据库")
        Dim Result As New List(Of BedrockVersionInfo)
        Dim Seen As New HashSet(Of String)
        For Each Prop As JProperty In VersionsObj.Properties()
            Dim Build As JObject = TryCast(Prop.Value, JObject)
            If Build Is Nothing Then Continue For
            Dim TypeText As String = If(Build.Value(Of String)("Type"), "Release")
            If Not TypeText.Equals("Release", StringComparison.OrdinalIgnoreCase) Then Continue For
            Dim BuildType As String = If(Build.Value(Of String)("BuildType"), "UWP")
            If Not BuildType.Equals("UWP", StringComparison.OrdinalIgnoreCase) AndAlso Not BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase) Then Continue For
            Dim Id As String = If(Build.Value(Of String)("ID"), "").Trim()
            If Id = "" Then Id = Prop.Name
            Dim DateText As String = If(Build.Value(Of String)("Date"), "")
            Dim Variations As JArray = TryCast(Build("Variations"), JArray)
            If Variations Is Nothing Then Continue For
            Dim Chosen As JObject = Nothing
            For Each Item As JToken In Variations
                Dim V As JObject = TryCast(Item, JObject)
                If V Is Nothing Then Continue For
                If Chosen Is Nothing OrElse V.Value(Of String)("Arch").Equals("x64", StringComparison.OrdinalIgnoreCase) Then
                    If V.Value(Of String)("Arch").Equals("x64", StringComparison.OrdinalIgnoreCase) Then
                        Chosen = V
                        Exit For
                    End If
                    If Chosen Is Nothing Then Chosen = V
                End If
            Next
            If Chosen Is Nothing Then Continue For
            Dim ArchivalStatus As Integer = 0
            Integer.TryParse(Chosen.Value(Of String)("ArchivalStatus"), ArchivalStatus)
            If ArchivalStatus = 0 OrElse ArchivalStatus = 1 Then Continue For
            Dim Meta As JArray = TryCast(Chosen("MetaData"), JArray)
            If Meta Is Nothing Then Continue For
            Dim Source As String = ""
            For I As Integer = Meta.Count - 1 To 0 Step -1
                Dim S As String = TryCast(Meta(I), JToken).ToString().Trim()
                If S.Length > 0 Then
                    Source = S
                    Exit For
                End If
            Next
            If Source = "" Then Continue For
            Dim VersionName As String = Prop.Name.Trim()
            If VersionName = "" Then VersionName = Id
            Dim Key As String = Id & "|" & BuildType
            If Not Seen.Add(Key) Then Continue For
            Result.Add(New BedrockVersionInfo With {
                .Version = VersionName,
                .RawId = Id,
                .RawVersion = NormalizeRawVersion(Id),
                .BuildType = BuildType.ToUpperInvariant(),
                .ReleaseType = TypeText,
                .ReleaseDate = DateText,
                .DownloadSource = Source
            })
        Next
        Result.Sort(Function(A, B)
                        Dim C As Integer = String.CompareOrdinal(If(B.ReleaseDate, ""), If(A.ReleaseDate, ""))
                        If C <> 0 Then Return C
                        Return CompareVersionStrings(B.Version, A.Version)
                    End Function)
        Return Result
    End Function

    ' -------------------- FE3 下载地址解析 --------------------

    Private Shared Function XmlEscape(Value As String) As String
        Return Value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("""", "&quot;").Replace("'", "&apos;")
    End Function

    Private Shared Function ResolveFe3Url(UpdateId As String) As String
        If Not Regex.IsMatch(UpdateId, "^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$") Then
            Throw New Exception("无效的版本更新标识：" & UpdateId)
        End If
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12
        Dim Now As DateTime = DateTime.UtcNow
        Dim Created As String = Now.ToString("yyyy-MM-ddTHH:mm:ssZ")
        Dim Expires As String = Now.AddMinutes(5).ToString("yyyy-MM-ddTHH:mm:ssZ")
        Dim Body As String =
            "<s:Envelope xmlns:a=""http://www.w3.org/2005/08/addressing"" xmlns:s=""http://www.w3.org/2003/05/soap-envelope"">" &
            "<s:Header>" &
            "<a:Action s:mustUnderstand=""1"">http://www.microsoft.com/SoftwareDistribution/Server/ClientWebService/GetExtendedUpdateInfo2</a:Action>" &
            "<a:MessageID>urn:uuid:5754a03d-d8d5-489f-b24d-efc31b3fd32d</a:MessageID>" &
            "<a:To s:mustUnderstand=""1"">" & Fe3Url & "</a:To>" &
            "<o:Security s:mustUnderstand=""1"" xmlns:o=""http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd"">" &
            "<Timestamp xmlns=""http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd"">" &
            "<Created>" & Created & "</Created><Expires>" & Expires & "</Expires>" &
            "</Timestamp>" &
            "<wuws:WindowsUpdateTicketsToken wsu:id=""ClientMSA"" xmlns:wsu=""http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd"" xmlns:wuws=""http://schemas.microsoft.com/msus/2014/10/WindowsUpdateAuthorization"">" &
            "<TicketType Name=""AAD"" Version=""1.0"" Policy=""MBI_SSL""></TicketType>" &
            "</wuws:WindowsUpdateTicketsToken>" &
            "</o:Security>" &
            "</s:Header>" &
            "<s:Body>" &
            "<GetExtendedUpdateInfo2 xmlns=""http://www.microsoft.com/SoftwareDistribution/Server/ClientWebService"">" &
            "<updateIDs><UpdateIdentity><UpdateID>" & UpdateId & "</UpdateID><RevisionNumber>1</RevisionNumber></UpdateIdentity></updateIDs>" &
            "<infoTypes><XmlUpdateFragmentType>FileUrl</XmlUpdateFragmentType></infoTypes>" &
            "<deviceAttributes>" & XmlEscape(Fe3DeviceAttributes) & "</deviceAttributes>" &
            "</GetExtendedUpdateInfo2>" &
            "</s:Body></s:Envelope>"
        Dim Req As HttpWebRequest = DirectCast(WebRequest.Create(Fe3Url), HttpWebRequest)
        Req.Method = "POST"
        Req.ContentType = "application/soap+xml; charset=utf-8"
        Req.UserAgent = "Windows-Update-Agent"
        Req.Timeout = 30000
        Req.ReadWriteTimeout = 30000
        Dim Bytes As Byte() = Encoding.UTF8.GetBytes(Body)
        Req.ContentLength = Bytes.Length
        Using RS As Stream = Req.GetRequestStream()
            RS.Write(Bytes, 0, Bytes.Length)
        End Using
        Dim ResponseText As String = ""
        Using Resp As HttpWebResponse = DirectCast(Req.GetResponse(), HttpWebResponse)
            Using Reader As New StreamReader(Resp.GetResponseStream(), Encoding.UTF8)
                ResponseText = Reader.ReadToEnd()
            End Using
        End Using
        Dim Urls As New List(Of String)
        For Each M As Match In Regex.Matches(ResponseText, "<Url>([^<]+)</Url>")
            Urls.Add(WebUtility.HtmlDecode(M.Groups(1).Value))
        Next
        Dim Preferred As String = Urls.FirstOrDefault(Function(U) U.StartsWith("http://tlu.dl.delivery.mp.microsoft.com/", StringComparison.OrdinalIgnoreCase))
        If Preferred IsNot Nothing Then Return Preferred
        If Urls.Count > 0 Then Return Urls(0)
        Throw New Exception("Microsoft 更新服务未返回此版本的下载地址")
    End Function

    Public Shared Function GetDownloadUrl(Version As BedrockVersionInfo) As String
        If Version Is Nothing Then Throw New ArgumentNullException(NameOf(Version))
        Dim Source As String = If(Version.DownloadSource, "").Trim()
        If Source.StartsWith("http://", StringComparison.OrdinalIgnoreCase) OrElse Source.StartsWith("https://", StringComparison.OrdinalIgnoreCase) Then
            Try
                Dim U As New Uri(Source)
                If U.Host.EndsWith(".xboxlive.cn", StringComparison.OrdinalIgnoreCase) Then
                    Dim Builder As New UriBuilder(U)
                    Builder.Host = U.Host.Substring(0, U.Host.Length - 3) & ".com"
                    Builder.Scheme = "http"
                    Return Builder.Uri.ToString()
                End If
            Catch
            End Try
            Return Source
        End If
        Return ResolveFe3Url(Source)
    End Function

    ' -------------------- 下载 / 解压 / 本地版本管理 --------------------

    Private Shared Function FormatSize(Value As Long) As String
        If Value >= 1073741824L Then Return (Value / 1073741824.0).ToString("0.00", Globalization.CultureInfo.InvariantCulture) & " GB"
        If Value >= 1048576L Then Return (Value / 1048576.0).ToString("0.0", Globalization.CultureInfo.InvariantCulture) & " MB"
        If Value >= 1024L Then Return (Value / 1024.0).ToString("0.0", Globalization.CultureInfo.InvariantCulture) & " KB"
        Return Value.ToString() & " B"
    End Function

    Private Shared Sub ExtractAppx(AppxPath As String, DestDir As String, Progress As BedrockProgressDelegate, CancelToken As CancellationToken)
        If IO.Directory.Exists(DestDir) Then IO.Directory.Delete(DestDir, True)
        IO.Directory.CreateDirectory(DestDir)
        Dim DestRoot As String = IO.Path.GetFullPath(DestDir).TrimEnd("\"c) & "\"
        Using Archive As ZipArchive = ZipFile.OpenRead(AppxPath)
            Dim Total As Integer = Math.Max(1, Archive.Entries.Count)
            Dim Done As Integer = 0
            Dim LastReport As DateTime = DateTime.MinValue
            Dim LastPercent As Integer = -1
            For Each Entry As ZipArchiveEntry In Archive.Entries
                If CancelToken.IsCancellationRequested Then Throw New OperationCanceledException(CancelToken)
                Dim Target As String = IO.Path.GetFullPath(IO.Path.Combine(DestDir, Entry.FullName))
                If Not Target.StartsWith(DestRoot, StringComparison.OrdinalIgnoreCase) Then
                    Done += 1
                    Continue For
                End If
                If Entry.FullName.EndsWith("/") OrElse Entry.FullName.EndsWith("\") Then
                    IO.Directory.CreateDirectory(Target)
                Else
                    Dim Parent As String = IO.Path.GetDirectoryName(Target)
                    If Not String.IsNullOrEmpty(Parent) Then IO.Directory.CreateDirectory(Parent)
                    Entry.ExtractToFile(Target, True)
                End If
                Done += 1
                Dim Now As DateTime = DateTime.UtcNow
                Dim Pct As Double = Done * 100.0 / Total
                Dim IntPct As Integer = CInt(Math.Floor(Pct))
                If (Now - LastReport).TotalMilliseconds >= 150 OrElse IntPct <> LastPercent Then
                    LastReport = Now
                    LastPercent = IntPct
                    If Progress IsNot Nothing Then Progress("extract", Pct, "已解压 " & Done & " / " & Total & " 个文件")
                End If
            Next
        End Using
        Dim Sig As String = IO.Path.Combine(DestDir, "AppxSignature.p7x")
        Try
            If IO.File.Exists(Sig) Then IO.File.Delete(Sig)
        Catch
        End Try
        If Progress IsNot Nothing Then Progress("extract", 100, "解压完成")
    End Sub

    Public Shared Function GetDownloadCachePath(Version As BedrockVersionInfo) As String
        If Version Is Nothing Then Throw New ArgumentNullException(NameOf(Version))
        Dim CacheDir As String = GetCacheRoot()
        IO.Directory.CreateDirectory(CacheDir)
        Dim Ext As String = If(Version.BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase), ".msixvc", ".appx")
        Return IO.Path.Combine(CacheDir, SafeName(Version.RawId) & Ext)
    End Function

    Public Shared Sub CleanupDownloadCache(Version As BedrockVersionInfo)
        If Version Is Nothing Then Return
        Try
            Dim P As String = GetDownloadCachePath(Version)
            If IO.File.Exists(P) Then IO.File.Delete(P)
            Dim Part As String = P & ".part"
            If IO.File.Exists(Part) Then IO.File.Delete(Part)
        Catch
        End Try
    End Sub

    ''' <summary>
    ''' 将 PCL 多线程下载引擎下载完成的安装包解压 / 整理到本地版本目录，并写入版本标记。
    ''' </summary>
    Public Shared Function PrepareDownloadedVersion(Version As BedrockVersionInfo, DownloadedFile As String, Progress As BedrockProgressDelegate, CancelToken As CancellationToken) As BedrockLocalVersion
        If Version Is Nothing Then Throw New ArgumentNullException(NameOf(Version))
        If String.IsNullOrWhiteSpace(DownloadedFile) OrElse Not IO.File.Exists(DownloadedFile) Then Throw New Exception("未找到已下载的 Minecraft 基岩版安装包")
        Dim VersionsRoot As String = GetVersionsRoot()
        IO.Directory.CreateDirectory(VersionsRoot)
        Dim FolderName As String = SafeName(Version.RawId)
        Dim Folder As String = IO.Path.Combine(VersionsRoot, FolderName)
        Dim IsGdk As Boolean = Version.BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase) OrElse DownloadedFile.EndsWith(".msixvc", StringComparison.OrdinalIgnoreCase)
        Dim Marker As New VersionMarker With {
            .version = Version.Version,
            .id = Version.RawId,
            .rawVersion = Version.RawVersion,
            .buildType = Version.BuildType,
            .releaseType = Version.ReleaseType,
            .releaseDate = Version.ReleaseDate,
            .packageFile = If(IsGdk, "package.msixvc", ""),
            .size = 0
        }
        If IsGdk Then
            Dim PkgPath As String = IO.Path.Combine(Folder, "package.msixvc")
            IO.Directory.CreateDirectory(Folder)
            Try
                If CancelToken.IsCancellationRequested Then Throw New OperationCanceledException(CancelToken)
                If Progress IsNot Nothing Then Progress("extract", 10, "正在准备安装包……")
                If IO.File.Exists(PkgPath) Then IO.File.Delete(PkgPath)
                IO.File.Move(DownloadedFile, PkgPath)
                Marker.size = New FileInfo(PkgPath).Length
                IO.File.WriteAllText(IO.Path.Combine(Folder, "bedrock-version.json"), JsonConvert.SerializeObject(Marker, Formatting.Indented), New UTF8Encoding(False))
                If Progress IsNot Nothing Then Progress("extract", 100, "准备完成")
            Catch
                Try
                    If IO.File.Exists(PkgPath) Then IO.File.Delete(PkgPath)
                Catch
                End Try
                Throw
            End Try
        Else
            Dim InstalledInfo As BedrockPackageInfo = GetInstalled()
            If InstalledInfo.Installed AndAlso NormalizePath(InstalledInfo.InstallLocation) = NormalizePath(Folder) Then
                Throw New Exception("该版本目录正在被系统使用，无法覆盖")
            End If
            Try
                If CancelToken.IsCancellationRequested Then Throw New OperationCanceledException(CancelToken)
                If IO.Directory.Exists(Folder) Then IO.Directory.Delete(Folder, True)
                ExtractAppx(DownloadedFile, Folder, Progress, CancelToken)
                If CancelToken.IsCancellationRequested Then Throw New OperationCanceledException(CancelToken)
                Marker.size = New FileInfo(DownloadedFile).Length
                IO.File.WriteAllText(IO.Path.Combine(Folder, "bedrock-version.json"), JsonConvert.SerializeObject(Marker, Formatting.Indented), New UTF8Encoding(False))
                Try
                    IO.File.Delete(DownloadedFile)
                Catch
                End Try
            Catch
                Try
                    If IO.Directory.Exists(Folder) Then IO.Directory.Delete(Folder, True)
                Catch
                End Try
                Throw
            End Try
        End If
        Return New BedrockLocalVersion With {
            .Version = Version.Version,
            .RawId = Version.RawId,
            .RawVersion = Version.RawVersion,
            .BuildType = Version.BuildType,
            .ReleaseType = Version.ReleaseType,
            .ReleaseDate = Version.ReleaseDate,
            .FolderPath = Folder,
            .PackageFile = If(IsGdk, IO.Path.Combine(Folder, "package.msixvc"), ""),
            .SizeBytes = Marker.size
        }
    End Function

    Public Shared Function GetLocalVersions(Optional Installed As BedrockPackageInfo = Nothing) As List(Of BedrockLocalVersion)
        Dim Result As New List(Of BedrockLocalVersion)
        Dim Root As String = GetVersionsRoot()
        If Not IO.Directory.Exists(Root) Then Return Result
        If Installed Is Nothing Then Installed = GetInstalled()
        Dim ActiveLocation As String = NormalizePath(Installed.InstallLocation)
        Dim RootNorm As String = NormalizePath(Root)
        Try
            For Each Dir As String In IO.Directory.GetDirectories(Root)
                Dim MarkerPath As String = IO.Path.Combine(Dir, "bedrock-version.json")
                If Not IO.File.Exists(MarkerPath) Then Continue For
                Try
                    Dim M As VersionMarker = JsonConvert.DeserializeObject(Of VersionMarker)(IO.File.ReadAllText(MarkerPath, Encoding.UTF8))
                    If M Is Nothing OrElse String.IsNullOrWhiteSpace(M.version) Then Continue For
                    Dim Item As New BedrockLocalVersion With {
                        .Version = M.version,
                        .RawId = M.id,
                        .RawVersion = If(String.IsNullOrWhiteSpace(M.rawVersion), NormalizeRawVersion(M.id), M.rawVersion),
                        .BuildType = If(String.IsNullOrWhiteSpace(M.buildType), "UWP", M.buildType),
                        .ReleaseType = If(String.IsNullOrWhiteSpace(M.releaseType), "Release", M.releaseType),
                        .ReleaseDate = M.releaseDate,
                        .FolderPath = Dir,
                        .PackageFile = If(String.IsNullOrWhiteSpace(M.packageFile), "", IO.Path.Combine(Dir, M.packageFile)),
                        .SizeBytes = M.size
                    }
                    If Item.BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase) Then
                        Item.Active = Installed.Installed AndAlso Installed.Version = Item.RawVersion AndAlso
                                      Not (ActiveLocation <> "" AndAlso ActiveLocation.StartsWith(RootNorm, StringComparison.OrdinalIgnoreCase))
                    Else
                        Item.Active = Installed.Installed AndAlso NormalizePath(Dir) = ActiveLocation
                    End If
                    Result.Add(Item)
                Catch
                End Try
            Next
        Catch ex As Exception
            Logger.Warn(ex, "读取本地基岩版版本失败")
        End Try
        Result.Sort(Function(A, B) CompareVersionStrings(B.Version, A.Version))
        Return Result
    End Function

    ' -------------------- 开发人员模式 / 注册 / 删除 --------------------

    Public Shared Function CheckDeveloperMode() As Boolean
        Try
            Using Key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock")
                If Key Is Nothing Then Return False
                Dim Value As Object = Key.GetValue("AllowDevelopmentWithoutDevLicense")
                If Value Is Nothing Then Return False
                Return Convert.ToInt32(Value) = 1
            End Using
        Catch
            Return False
        End Try
    End Function

    ''' <summary>
    ''' 通过 UAC 管理员提权开启 Windows 开发人员模式。返回 Nothing 表示成功。
    ''' </summary>
    Public Shared Function EnableDeveloperMode() As String
        Dim Inner As String = "New-Item -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock' -Force | Out-Null; Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock' -Name AllowDevelopmentWithoutDevLicense -Value 1 -Type DWord;"
        Return RunElevatedPowerShell(Inner, 120000)
    End Function

    ''' <summary>
    ''' 把本地下载的版本注册为当前系统使用的 Minecraft 基岩版。返回 Nothing 表示成功，否则返回错误信息。
    ''' </summary>
    Public Shared Function RegisterLocalVersion(Local As BedrockLocalVersion) As String
        If Local Is Nothing Then Return "版本不存在"
        If Local.BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase) Then
            If String.IsNullOrWhiteSpace(Local.PackageFile) OrElse Not IO.File.Exists(Local.PackageFile) Then Return "未找到 GDK 安装包文件"
            Dim Pkg As String = Local.PackageFile.Replace("'", "''")
            Dim Inner As String =
                "$ErrorActionPreference='Stop';" &
                "$pkgs = Get-AppxPackage -Name '" & PackageName & "';" &
                "foreach ($p in $pkgs) { try { Remove-AppxPackage -Package $p.PackageFullName -PreserveApplicationData -ErrorAction SilentlyContinue } catch { } };" &
                "Add-AppxPackage -Path '" & Pkg & "' -ForceApplicationShutdown -ForceUpdateFromAnyVersion;"
            Return RunElevatedPowerShell(Inner, 900000)
        End If
        Dim Folder As String = Local.FolderPath.Replace("'", "''")
        Dim Script As String = String.Join(vbLf, {
            "$ErrorActionPreference = 'Stop'",
            "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8",
            "try {",
            "  $target = '" & Folder & "'",
            "  $manifest = Join-Path $target 'AppxManifest.xml'",
            "  if (-not (Test-Path -LiteralPath $manifest)) { throw '未找到 AppxManifest.xml，版本文件可能已损坏' }",
            "  $targetNorm = $target.TrimEnd('\')",
            "  $pkgs = Get-AppxPackage -Name '" & PackageName & "'",
            "  foreach ($p in $pkgs) {",
            "    if ($p.InstallLocation.TrimEnd('\') -ne $targetNorm) {",
            "      try { Remove-AppxPackage -Package $p.PackageFullName -PreserveApplicationData -ErrorAction SilentlyContinue } catch { }",
            "    }",
            "  }",
            "  Add-AppxPackage -Register $manifest -ForceApplicationShutdown -ForceUpdateFromAnyVersion",
            "  [Console]::Out.WriteLine('BEDROCK_REGISTER_OK')",
            "} catch {",
            "  [Console]::Out.WriteLine('ERROR|' + $_.Exception.Message)",
            "  exit 1",
            "}"
        })
        Try
            Dim Out As String = RunPowerShellFile(Script, "", 240000).Trim()
            If Out.Contains("BEDROCK_REGISTER_OK") Then Return Nothing
            If Out.Contains("ERROR|") Then Return Out.Substring(Out.IndexOf("ERROR|", StringComparison.Ordinal) + 6).Trim()
            If Out.Contains("0x80073CFF") OrElse Out.ToLowerInvariant().Contains("developer") Then Return "需要开启 Windows 开发人员模式"
            Return If(Out = "", "注册版本失败", Out)
        Catch ex As Exception
            Return ex.Message
        End Try
    End Function

    ''' <summary>
    ''' 删除一个本地版本；若该版本当前已注册，会先取消注册（保留存档）。返回 Nothing 表示成功。
    ''' </summary>
    Public Shared Function RemoveLocalVersion(Local As BedrockLocalVersion) As String
        If Local Is Nothing Then Return "版本不存在"
        Try
            If Local.Active Then
                Dim Installed As BedrockPackageInfo = GetInstalled()
                If Installed.Installed AndAlso Installed.PackageFullName <> "" Then
                    Dim Script As String = String.Join(vbLf, {
                        "$ErrorActionPreference = 'SilentlyContinue'",
                        "Remove-AppxPackage -Package '" & Installed.PackageFullName.Replace("'", "''") & "' -PreserveApplicationData"
                    })
                    RunPowerShellFile(Script, "", 120000)
                End If
            End If
            If IO.Directory.Exists(Local.FolderPath) Then IO.Directory.Delete(Local.FolderPath, True)
            Return Nothing
        Catch ex As Exception
            Logger.Warn(ex, "删除本地基岩版版本失败")
            Return ex.Message
        End Try
    End Function

End Class
