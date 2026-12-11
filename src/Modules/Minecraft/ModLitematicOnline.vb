Imports System.Net.Http

Public Class OnlineLitematicItem
    Public Property Name As String
    Public Property FileName As String
    Public Property Repo As String
    Public Property RepoDisplay As String
    Public Property Path As String
    Public Property Size As Long
    Public Property DownloadUrl As String
End Class

''' <summary>
''' 在线投影库：索引与文件都放在自建对象存储上，索引里带直链，下载走对象存储 CDN。
''' </summary>
Public Module ModLitematicOnline

    Public ReadOnly Items As New List(Of OnlineLitematicItem)
    Public Property LastError As String = ""
    Public Property HasLoaded As Boolean = False

    Public Const IndexUrl As String = "https://pcl-update.cn-nb2.rains3.com/mc/litematic/index.json"

    Public Function Fetch() As Boolean
        Try
            SyncLock Items
                Items.Clear()
            End SyncLock
            LastError = ""
            Dim Json As String = NetRequestByLoader(IndexUrl, 40000, True)
            Dim Root As JObject = JObject.Parse(Json)
            Dim List As JArray = TryCast(Root("items"), JArray)
            If List Is Nothing Then
                LastError = "索引内容为空"
                Return False
            End If
            For Each Node As JToken In List
                Dim Obj = TryCast(Node, JObject)
                If Obj Is Nothing Then Continue For
                Dim FileName As String = If(Obj("name") Is Nothing, "", Obj("name").ToString())
                If FileName = "" Then Continue For
                Dim Url As String = If(Obj("url") Is Nothing, "", Obj("url").ToString())
                If Url = "" Then Continue For
                Dim Repo As String = If(Obj("repo") Is Nothing, "", Obj("repo").ToString())
                Dim Item As New OnlineLitematicItem With {
                    .Name = FileName.Substring(0, Math.Max(0, FileName.Length - ".litematic".Length)),
                    .FileName = FileName,
                    .Repo = Repo,
                    .RepoDisplay = If(Repo = "", "对象存储", Repo.Split("/"c).Last()),
                    .Path = If(Obj("path") Is Nothing, "", Obj("path").ToString()),
                    .Size = If(Obj("size") Is Nothing, 0L, Obj("size").ToObject(Of Long)),
                    .DownloadUrl = Url}
                SyncLock Items
                    Items.Add(Item)
                End SyncLock
            Next
            HasLoaded = Items.Count > 0
            If Not HasLoaded Then LastError = "索引里还没有投影，稍后再试"
            Return HasLoaded
        Catch ex As Exception
            LastError = ex.Message
            Logger.Warn(ex, "获取在线投影库失败")
            Return False
        End Try
    End Function

    Public Function Download(Item As OnlineLitematicItem, Optional Folder As String = Nothing) As String
        If String.IsNullOrWhiteSpace(Folder) Then Folder = IO.Path.Combine(Paths.Base, "PCL\Litematic")
        DirectoryUtils.Create(Folder)
        Using Client As New HttpClient()
            Client.Timeout = TimeSpan.FromSeconds(90)
            Client.DefaultRequestHeaders.UserAgent.ParseAdd("PCL-ForK")
            Dim Bytes As Byte() = Client.GetByteArrayAsync(Item.DownloadUrl).GetAwaiter().GetResult()
            If Bytes Is Nothing OrElse Bytes.Length = 0 Then Throw New Exception("下载内容为空")
            If Bytes.Length < 2 OrElse Bytes(0) <> &H1F OrElse Bytes(1) <> &H8B Then Throw New Exception("下载到的不是有效的 litematic 文件")
            Dim Target As String = IO.Path.Combine(Folder, Item.FileName)
            IO.File.WriteAllBytes(Target, Bytes)
            Return Target
        End Using
    End Function

    Public Function FormatSize(Size As Long) As String
        If Size < 1024 Then Return Size & " B"
        If Size < 1024 * 1024 Then Return (Size / 1024).ToString("0.#") & " KB"
        Return (Size / 1024 / 1024).ToString("0.##") & " MB"
    End Function

End Module
