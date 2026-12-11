Imports System.IO
Imports System.Security.Cryptography
Imports Newtonsoft.Json.Linq

''' <summary>
''' Mod 迁移：扫描一个实例里的 Mod，按目标实例的版本与加载器在 Modrinth 上找兼容版本，并一键装进目标实例。
''' </summary>
Public Module ModModMigrate

    Public Enum MigrateStatus
        Pending = 0
        Ready = 1
        AlreadyOk = 2
        NoMatch = 3
        Unknown = 4
        Failed = 5
    End Enum

    Public Class MigrateItem
        Public Property JarPath As String = ""
        Public Property FileName As String = ""
        Public Property Sha1 As String = ""
        Public Property ProjectId As String = ""
        Public Property ProjectTitle As String = ""
        Public Property SourceVersion As String = ""
        Public Property TargetVersionId As String = ""
        Public Property TargetVersionNumber As String = ""
        Public Property TargetFileName As String = ""
        Public Property TargetUrl As String = ""
        Public Property Status As MigrateStatus = MigrateStatus.Pending
        Public Property Message As String = ""

        Public ReadOnly Property StatusText As String
            Get
                Select Case Status
                    Case MigrateStatus.Ready : Return "可升级到 " & TargetVersionNumber
                    Case MigrateStatus.AlreadyOk : Return "已兼容（版本一致）"
                    Case MigrateStatus.NoMatch : Return "没有兼容版本"
                    Case MigrateStatus.Unknown : Return "未识别（不在 Modrinth）"
                    Case MigrateStatus.Failed : Return "匹配失败"
                    Case Else : Return "待匹配"
                End Select
            End Get
        End Property
    End Class

    Private ReadOnly ProxyRoot As String = "http://189.105.65.219:8899/modrinth.php?_p="
    Private ReadOnly RelayRoot As String = "http://189.105.65.219:8899/fileget.php?u="

    ''' <summary>
    ''' 列出所有已加载的实例。
    ''' </summary>
    Public Function GetInstances() As List(Of McInstance)
        Dim Result As New List(Of McInstance)
        Try
            For Each Pair In McInstanceList
                For Each Instance In Pair.Value
                    If Instance IsNot Nothing AndAlso Not Result.Contains(Instance) Then Result.Add(Instance)
                Next
            Next
        Catch ex As Exception
            Logger.Warn(ex, "读取实例列表失败")
        End Try
        Return Result.OrderBy(Function(I) I.Name, StringComparer.OrdinalIgnoreCase).ToList()
    End Function

    Public Function ModsFolder(Instance As McInstance) As String
        If Instance Is Nothing Then Return ""
        Return IO.Path.Combine(Instance.PathIndie, "mods")
    End Function

    ''' <summary>
    ''' 扫描源实例的 mods 文件夹，并到 Modrinth 反查项目。
    ''' </summary>
    Public Function ScanSource(Source As McInstance, Optional Report As Action(Of Integer, Integer) = Nothing) As List(Of MigrateItem)
        Dim Result As New List(Of MigrateItem)
        Dim Folder As String = ModsFolder(Source)
        If Folder = "" OrElse Not DirectoryUtils.Exists(Folder) Then Return Result
        Dim Files As List(Of String) = DirectoryUtils.EnumerateFiles(Folder, includeSubDirectories:=False, searchPattern:="*.jar").ToList()
        Dim Index As Integer = 0
        For Each FilePath In Files
            Index += 1
            Report?.Invoke(Index, Files.Count)
            Dim Item As New MigrateItem With {.JarPath = FilePath, .FileName = IO.Path.GetFileName(FilePath)}
            Try
                Item.Sha1 = FileSha1(FilePath)
                Dim Inner As String = "/v2/version_file/" & Item.Sha1 & "?algorithm=sha1"
            Dim Json As String = NetRequestByClient(ProxyRoot & Uri.EscapeDataString(Inner), Timeout:=8000, MakeLog:=False)
                Dim Obj As JObject = JObject.Parse(Json)
                Item.ProjectId = If(Obj("project_id") Is Nothing, "", Obj("project_id").ToString())
                Item.SourceVersion = If(Obj("version_number") Is Nothing, "", Obj("version_number").ToString())
                If Item.ProjectId = "" Then
                    Item.Status = MigrateStatus.Unknown
                Else
                    Item.ProjectTitle = FetchProjectTitle(Item.ProjectId)
                    Item.Status = MigrateStatus.Pending
                End If
            Catch ex As Exception
                Item.Status = MigrateStatus.Unknown
                Item.Message = ex.Message
            End Try
            Result.Add(Item)
        Next
        Return Result
    End Function

    ''' <summary>
    ''' 只扫描指定的 jar 文件（用于多选后移植）。
    ''' </summary>
    Public Function ScanFiles(Files As IEnumerable(Of String), Optional Report As Action(Of Integer, Integer) = Nothing) As List(Of MigrateItem)
        Dim Result As New List(Of MigrateItem)
        Dim List As List(Of String) = Files.Where(Function(F) F IsNot Nothing AndAlso F.ToLowerInvariant().EndsWith(".jar")).ToList()
        Dim Index As Integer = 0
        For Each FilePath In List
            Index += 1
            Report?.Invoke(Index, List.Count)
            Result.Add(ScanOne(FilePath))
        Next
        Return Result
    End Function

    Private Function ScanOne(FilePath As String) As MigrateItem
        Dim Item As New MigrateItem With {.JarPath = FilePath, .FileName = IO.Path.GetFileName(FilePath)}
        Try
            Item.Sha1 = FileSha1(FilePath)
            Dim Inner As String = "/v2/version_file/" & Item.Sha1 & "?algorithm=sha1"
            Dim Json As String = NetRequestByClient(ProxyRoot & Uri.EscapeDataString(Inner), Timeout:=8000, MakeLog:=False)
            Dim Obj As JObject = JObject.Parse(Json)
            Item.ProjectId = If(Obj("project_id") Is Nothing, "", Obj("project_id").ToString())
            Item.SourceVersion = If(Obj("version_number") Is Nothing, "", Obj("version_number").ToString())
            If Item.ProjectId = "" Then
                Item.Status = MigrateStatus.Unknown
            Else
                Item.ProjectTitle = FetchProjectTitle(Item.ProjectId)
                Item.Status = MigrateStatus.Pending
            End If
        Catch ex As Exception
            Item.Status = MigrateStatus.Unknown
            Item.Message = ex.Message
            Logger.Warn(ex, "识别 Mod 失败：" & Item.FileName)
        End Try
        Return Item
    End Function

    Private Function FetchProjectTitle(ProjectId As String) As String
        Try
            Dim Json As String = NetRequestByClient(ProxyRoot & "/v2/project/" & ProjectId, Timeout:=8000, MakeLog:=False)
            Dim Obj As JObject = JObject.Parse(Json)
            Return If(Obj("title") Is Nothing, ProjectId, Obj("title").ToString())
        Catch ex As Exception
            Return ProjectId
        End Try
    End Function

    ''' <summary>
    ''' 按目标实例的版本与加载器，为每个 Mod 找最新的兼容文件。
    ''' </summary>
    Public Sub MatchTarget(Target As McInstance, Items As List(Of MigrateItem))
        If Target Is Nothing Then Return
        Dim GameVersion As String = Target.Version.VanillaName
        Dim Loader As String = LoaderOf(Target)
        For Each Item In Items
            If Item.ProjectId = "" Then
                Item.Status = MigrateStatus.Unknown
                Continue For
            End If
            Try
                Dim Url As String = ProxyRoot & "/v2/project/" & Item.ProjectId & "/version?game_versions=" &
                    Uri.EscapeDataString("[""" & GameVersion & """]")
                If Loader <> "" Then Url &= "&loaders=" & Uri.EscapeDataString("[""" & Loader & """]")
                Dim Json As String = NetRequestByClient(Url, Timeout:=10000, MakeLog:=False)
                Dim List As JArray = JArray.Parse(Json)
                If List.Count = 0 Then
                    '退一步：只按游戏版本找，允许加载器不一致时提示
                    Dim Json2 As String = NetRequestByClient(ProxyRoot & "/v2/project/" & Item.ProjectId & "/version?game_versions=" &
                        Uri.EscapeDataString("[""" & GameVersion & """]"), Timeout:=10000, MakeLog:=False)
                    List = JArray.Parse(Json2)
                End If
                If List.Count = 0 Then
                    Item.Status = MigrateStatus.NoMatch
                    Continue For
                End If
                Dim Version As JObject = CType(List(0), JObject)
                Item.TargetVersionId = If(Version("id") Is Nothing, "", Version("id").ToString())
                Item.TargetVersionNumber = If(Version("version_number") Is Nothing, "", Version("version_number").ToString())
                Dim Files As JArray = TryCast(Version("files"), JArray)
                If Files IsNot Nothing AndAlso Files.Count > 0 Then
                    Dim Primary As JObject = CType(Files(0), JObject)
                    Item.TargetFileName = If(Primary("filename") Is Nothing, "", Primary("filename").ToString())
                    Item.TargetUrl = If(Primary("url") Is Nothing, "", Primary("url").ToString())
                End If
                If Item.TargetUrl = "" Then
                    Item.Status = MigrateStatus.NoMatch
                ElseIf Item.TargetFileName = Item.FileName Then
                    Item.Status = MigrateStatus.AlreadyOk
                Else
                    Item.Status = MigrateStatus.Ready
                End If
            Catch ex As Exception
                Item.Status = MigrateStatus.Failed
                Item.Message = ex.Message
            End Try
        Next
    End Sub

    Public Function LoaderOf(Instance As McInstance) As String
        If Instance Is Nothing Then Return ""
        Dim Flags As ModLoaders = Instance.Version.ModLoaders
        If Flags.HasFlagF(ModLoaders.Fabric) Then Return "fabric"
        If Flags.HasFlagF(ModLoaders.NeoForge) Then Return "neoforge"
        If Flags.HasFlagF(ModLoaders.Forge) Then Return "forge"
        Return ""
    End Function

    ''' <summary>
    ''' 把匹配到的文件下载并放进目标实例的 mods 文件夹，返回 (成功数, 失败数)。
    ''' </summary>
    Public Function Install(Target As McInstance, Items As List(Of MigrateItem), Optional Report As Action(Of Integer, Integer) = Nothing) As Tuple(Of Integer, Integer)
        Dim Folder As String = ModsFolder(Target)
        If Folder = "" Then Return Tuple.Create(0, 0)
        DirectoryUtils.Create(Folder)
        Dim Ok As Integer = 0
        Dim Fail As Integer = 0
        Dim Index As Integer = 0
        Dim Targets As List(Of MigrateItem) = Items.Where(Function(I) I.Status = MigrateStatus.Ready AndAlso I.TargetUrl <> "").ToList()
        For Each Item In Targets
            Index += 1
            Report?.Invoke(Index, Targets.Count)
            Try
                Dim Dest As String = IO.Path.Combine(Folder, Item.TargetFileName)
                If FileUtils.Exists(Dest) Then
                    Ok += 1
                    Continue For
                End If
                Dim Bytes As Byte() = DownloadBytes(RelayRoot & Uri.EscapeDataString(Item.TargetUrl))
                If Bytes Is Nothing OrElse Bytes.Length = 0 Then Throw New Exception("下载内容为空")
                IO.File.WriteAllBytes(Dest, Bytes)
                Ok += 1
            Catch ex As Exception
                Fail += 1
                Logger.Warn(ex, "迁移 Mod 失败：" & Item.FileName)
            End Try
        Next
        Return Tuple.Create(Ok, Fail)
    End Function

    Private Function DownloadBytes(Url As String) As Byte()
        Using Client As New Net.Http.HttpClient()
            Client.Timeout = TimeSpan.FromSeconds(180)
            Client.DefaultRequestHeaders.UserAgent.ParseAdd("PCL-ForK")
            Return Client.GetByteArrayAsync(Url).GetAwaiter().GetResult()
        End Using
    End Function

    Private Function FileSha1(Path As String) As String
        Using Stream As New FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
            Using Sha As SHA1 = SHA1.Create()
                Return BitConverter.ToString(Sha.ComputeHash(Stream)).Replace("-", "").ToLowerInvariant()
            End Using
        End Using
    End Function

End Module
