Imports System.IO
Imports Newtonsoft.Json.Linq

''' <summary>
''' 游戏实例远程分享：把实例整理成可重建的清单，生成带有效期与权限的邀请码。
''' 清单里优先写入公开下载地址，接收方不必重传游戏文件。
''' </summary>
Public Module ModInstanceShare

    Public Const ShareApiRoot As String = "http://189.105.65.219:8899"
    Public Const SharePageRoot As String = "https://pcl-fork.xin/share.html"

    Public Class FileEntry
        Public Property FileName As String = ""
        Public Property Sha1 As String = ""
        Public Property Url As String = ""
        Public Property Size As Long = 0
    End Class

    Public Class PackManifest
        Public Property Name As String = ""
        Public Property Minecraft As String = ""
        Public Property Loader As String = ""
        Public Property LoaderVersion As String = ""
        Public Property Mods As New List(Of FileEntry)
        Public Property ResourcePacks As New List(Of FileEntry)
        Public Property ShaderPacks As New List(Of FileEntry)
        Public Property Created As Date = Date.MinValue
        Public Overrides Function ToString() As String
            Return Name
        End Function
    End Class

    Public Class ShareOptions
        ''' <summary>有效期天数，0 表示永久。</summary>
        Public Property ExpireDays As Integer = 7
        ''' <summary>接收方是否可以在此基础上修改。</summary>
        Public Property Writable As Boolean = False
    End Class

    Public Class ShareResult
        Public Property Success As Boolean = False
        Public Property Code As String = ""
        Public Property Message As String = ""
        Public ReadOnly Property Url As String
            Get
                If Code = "" Then Return ""
                Return SharePageRoot & "?c=" & Code
            End Get
        End Property
    End Class

    ''' <summary>
    ''' 把实例整理成分享清单，同时尝试为每个文件补上公开下载地址。
    ''' </summary>
    Public Function BuildPack(Instance As McInstance) As PackManifest
        Dim Pack As New PackManifest With {.Created = Date.UtcNow}
        Try
            If Instance Is Nothing Then Return Pack
            Pack.Name = Instance.Name
            Pack.Minecraft = Instance.Version.Vanilla.ToString()
            Pack.Loader = Instance.Version.ModLoaders.ToString()
            If Instance.Version.ModLoaderVersions IsNot Nothing Then
                For Each Pair In Instance.Version.ModLoaderVersions
                    If Instance.Version.ModLoaders.HasFlagF(Pair.Key) Then
                        Pack.LoaderVersion = Pair.Value
                        Exit For
                    End If
                Next
            End If

            For Each File In DirectoryUtils.EnumerateFiles(Instance.PathIndie & "mods\", includeSubDirectories:=True, searchPattern:="*.jar")
                Pack.Mods.Add(DescribeFile(File))
            Next
            For Each File In DirectoryUtils.EnumerateFiles(Instance.PathIndie & "resourcepacks\", includeSubDirectories:=True, searchPattern:="*.zip")
                Pack.ResourcePacks.Add(DescribeFile(File))
            Next
            For Each File In DirectoryUtils.EnumerateFiles(Instance.PathIndie & "shaderpacks\", includeSubDirectories:=True, searchPattern:="*.zip")
                Pack.ShaderPacks.Add(DescribeFile(File))
            Next

            FillDownloadUrls(Pack.Mods)
        Catch ex As Exception
            Logger.Warn(ex, "整理实例分享清单失败")
        End Try
        Return Pack
    End Function

    Private Function DescribeFile(Path As String) As FileEntry
        Dim Entry As New FileEntry With {.FileName = IO.Path.GetFileName(Path)}
        Try
            Dim Info As New IO.FileInfo(Path)
            Entry.Size = Info.Length
            Entry.Sha1 = CryptographyUtils.ComputeFileHash(Path, CryptographyUtils.HashMethod.Sha1)
        Catch ex As Exception
            Logger.Warn(ex, $"计算文件指纹失败：{Path}")
        End Try
        Return Entry
    End Function

    ''' <summary>
    ''' 用 Modrinth 的文件指纹接口批量查下载地址，命中的文件接收方可以直接下载。
    ''' </summary>
    Public Sub FillDownloadUrls(Files As List(Of FileEntry))
        Try
            Dim WithHash = Files.Where(Function(F) Not String.IsNullOrEmpty(F.Sha1)).ToList()
            If Not WithHash.Any() Then Return
            '接口一次最多接受若干条，分批处理
            For Offset = 0 To WithHash.Count - 1 Step 50
                Dim Batch = WithHash.Skip(Offset).Take(50).ToList()
                Dim Request As New JObject From {
                    {"hashes", New JArray(Batch.Select(Function(F) F.Sha1).ToArray())},
                    {"algorithm", "sha1"}}
                Dim Response As JObject = JObject.Parse(NetRequestByClient(
                    "https://api.modrinth.com/v2/version_files",
                    Method:=Net.Http.HttpMethod.Post,
                    Content:=Request.ToString(Newtonsoft.Json.Formatting.None),
                    ContentType:="application/json",
                    RequireJson:=True, MakeLog:=False))
                For Each Entry In Batch
                    Dim Hit As JToken = Response(Entry.Sha1)
                    If Hit Is Nothing Then Continue For
                    Dim FilesToken = TryCast(Hit("files"), JArray)
                    If FilesToken Is Nothing Then Continue For
                    For Each FileToken In FilesToken
                        Dim Obj = TryCast(FileToken, JObject)
                        If Obj Is Nothing Then Continue For
                        If Obj("hashes") IsNot Nothing AndAlso Obj("hashes")("sha1") IsNot Nothing AndAlso
                           String.Equals(Obj("hashes")("sha1").ToString(), Entry.Sha1, StringComparison.OrdinalIgnoreCase) Then
                            Entry.Url = If(Obj("url") Is Nothing, "", Obj("url").ToString())
                            Exit For
                        End If
                    Next
                Next
            Next
        Catch ex As Exception
            Logger.Warn(ex, "查询公开下载地址失败，接收方将需要自行补文件")
        End Try
    End Sub

    ''' <summary>
    ''' 把清单上传到分享服务，返回邀请码。必须在后台线程调用。
    ''' </summary>
    Public Function CreateShare(Pack As PackManifest, Options As ShareOptions) As ShareResult
        Dim Result As New ShareResult
        Try
            If Pack Is Nothing Then
                Result.Message = "没有可分享的内容"
                Return Result
            End If
            Dim Payload As New JObject From {
                {"name", Pack.Name}, {"minecraft", Pack.Minecraft},
                {"loader", Pack.Loader}, {"loaderVersion", Pack.LoaderVersion},
                {"expireDays", Options.ExpireDays}, {"writable", Options.Writable},
                {"created", Pack.Created.ToString("o")}}
            Payload("mods") = SerializeFiles(Pack.Mods)
            Payload("resourcepacks") = SerializeFiles(Pack.ResourcePacks)
            Payload("shaderpacks") = SerializeFiles(Pack.ShaderPacks)

            Dim Body As New JObject From {{"pack", Payload}}
            Dim Response As String = NetRequestByClient(
                ShareApiRoot & "/share.php?action=create",
                Method:=Net.Http.HttpMethod.Post,
                Content:=Body.ToString(Newtonsoft.Json.Formatting.None),
                ContentType:="application/json",
                RequireJson:=True, MakeLog:=False)
            Dim Json As JObject = JObject.Parse(Response)
            Result.Success = Json("ok") IsNot Nothing AndAlso Json("ok").ToObject(Of Boolean)()
            Result.Code = If(Json("code") Is Nothing, "", Json("code").ToString())
            Result.Message = If(Json("msg") Is Nothing, "", Json("msg").ToString())
            If Result.Success Then
                Logger.Info($"已创建实例分享：{Result.Code}，有效期 {Options.ExpireDays} 天，可编辑 {Options.Writable}")
            End If
        Catch ex As Exception
            Result.Message = "上传失败：" & ex.Message
            Logger.Warn(ex, "创建实例分享失败")
        End Try
        Return Result
    End Function

    Private Function SerializeFiles(Files As List(Of FileEntry)) As JArray
        Dim Array As New JArray
        For Each File In Files
            Array.Add(New JObject From {
                {"file", File.FileName}, {"sha1", File.Sha1},
                {"url", File.Url}, {"size", File.Size}})
        Next
        Return Array
    End Function

    ''' <summary>
    ''' 按邀请码取回清单。必须在后台线程调用。
    ''' </summary>
    Public Function FetchShare(Code As String, ByRef Writable As Boolean, ByRef ExpireAt As Date) As PackManifest
        Writable = False
        ExpireAt = Date.MinValue
        Try
            If String.IsNullOrWhiteSpace(Code) Then Return Nothing
            Dim Reason As String = Nothing
            Dim Response As String = NetRequestByClient(
                ShareApiRoot & "/share.php?action=get&code=" & Uri.EscapeDataString(Code.Trim()),
                Encoding:=Global.System.Text.Encoding.UTF8, MakeLog:=False)
            Dim Json As JObject = JObject.Parse(Response)
            If Json("ok") Is Nothing OrElse Not Json("ok").ToObject(Of Boolean)() Then
                Reason = If(Json("msg") Is Nothing, "分享不存在或已过期", Json("msg").ToString())
                Logger.Warn($"读取实例分享失败：{Reason}")
                Return Nothing
            End If
            Writable = Json("writable") IsNot Nothing AndAlso Json("writable").ToObject(Of Boolean)()
            If Json("expireAt") IsNot Nothing Then Date.TryParse(Json("expireAt").ToString(), ExpireAt)
            Dim PackJson = TryCast(Json("pack"), JObject)
            If PackJson Is Nothing Then Return Nothing
            Dim Pack As New PackManifest With {
                .Name = If(PackJson("name") Is Nothing, "分享的实例", PackJson("name").ToString()),
                .Minecraft = If(PackJson("minecraft") Is Nothing, "", PackJson("minecraft").ToString()),
                .Loader = If(PackJson("loader") Is Nothing, "", PackJson("loader").ToString()),
                .LoaderVersion = If(PackJson("loaderVersion") Is Nothing, "", PackJson("loaderVersion").ToString())}
            ReadFiles(PackJson("mods"), Pack.Mods)
            ReadFiles(PackJson("resourcepacks"), Pack.ResourcePacks)
            ReadFiles(PackJson("shaderpacks"), Pack.ShaderPacks)
            Return Pack
        Catch ex As Exception
            Logger.Warn(ex, "读取实例分享失败")
            Return Nothing
        End Try
    End Function

    Private Sub ReadFiles(Token As JToken, Target As List(Of FileEntry))
        Dim Array = TryCast(Token, JArray)
        If Array Is Nothing Then Return
        For Each Item In Array
            Dim Obj = TryCast(Item, JObject)
            If Obj Is Nothing Then Continue For
            Target.Add(New FileEntry With {
                .FileName = If(Obj("file") Is Nothing, "", Obj("file").ToString()),
                .Sha1 = If(Obj("sha1") Is Nothing, "", Obj("sha1").ToString()),
                .Url = If(Obj("url") Is Nothing, "", Obj("url").ToString()),
                .Size = If(Obj("size") Is Nothing, 0L, Obj("size").ToObject(Of Long))})
        Next
    End Sub

    ''' <summary>
    ''' 在本地重建分享的实例。只下载清单里带地址的文件，其余提示用户自行补齐。
    ''' 返回下载任务，调用方负责挂到任务栏。
    ''' </summary>
    Public Function RestorePack(Pack As PackManifest, TargetInstanceName As String, ByRef Missing As List(Of String)) As LoaderCombo(Of String)
        Missing = New List(Of String)
        Try
            If Pack Is Nothing Then Return Nothing
            Dim TargetFolder As String = McFolderSelected & "versions\" & TargetInstanceName & "\"
            DirectoryUtils.Create(TargetFolder)
            Dim ModsFolder As String = IO.Path.Combine(TargetFolder, "mods")
            DirectoryUtils.Create(ModsFolder)

            Dim Files As New List(Of NetFile)
            For Each Entry In Pack.Mods
                If String.IsNullOrEmpty(Entry.Url) Then
                    Missing.Add(Entry.FileName)
                    Continue For
                End If
                Dim LocalPath As String = IO.Path.Combine(ModsFolder, Entry.FileName)
                If FileUtils.Exists(LocalPath) Then Continue For
                Dim Checker As FileChecker = Nothing
                If Not String.IsNullOrEmpty(Entry.Sha1) Then Checker = New FileChecker With {.Hash = Entry.Sha1}
                Files.Add(New NetFile({Entry.Url}, LocalPath, Checker))
            Next
            If Not Files.Any() Then Return Nothing
            Dim Download As New LoaderDownload("下载分享实例的 Mod", Files)
            Logger.Info($"准备重建实例 {TargetInstanceName}：可下载 {Files.Count} 个，需自行补齐 {Missing.Count} 个")
            Return New LoaderCombo(Of String)($"重建实例 {TargetInstanceName}", {Download})
        Catch ex As Exception
            Logger.Warn(ex, "重建分享实例失败")
            Return Nothing
        End Try
    End Function

    ''' <summary>
    ''' 邀请码格式检查，避免把整段链接粘进来。
    ''' </summary>
    Public Function NormalizeCode(Input As String) As String
        If String.IsNullOrWhiteSpace(Input) Then Return ""
        Dim Text As String = Input.Trim()
        Dim Marker As Integer = Text.IndexOf("c=", StringComparison.OrdinalIgnoreCase)
        If Marker >= 0 Then Text = Text.Substring(Marker + 2)
        Text = Text.Split("&"c)(0).Trim()
        Return Text
    End Function

End Module