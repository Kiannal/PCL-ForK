Imports Newtonsoft.Json.Linq

''' <summary>
''' 「我的服务器」：通过自建后端控制远端开服，只发送开关指令与令牌，不上传任何本地信息。
''' </summary>
Public Module ModSelfServer

    Public Const DefaultBase As String = "http://189.105.65.219:8899"

    Public Class ServerState
        Public Property Ok As Boolean = False
        Public Property Running As Boolean = False
        Public Property StateText As String = ""
        Public Property Address As String = ""
        Public Property Message As String = ""
    End Class

    Private ReadOnly Property BaseUrl As String
        Get
            Dim Value As String = Settings.Get(Of String)("SelfServerBase")
            If String.IsNullOrWhiteSpace(Value) Then Value = DefaultBase
            Return Value.TrimEnd("/"c)
        End Get
    End Property

    Public Const DefaultToken As String = "pclfk-2fd9c7a1"

    Public Property AccessToken As String
        Get
            Dim Value As String = Settings.Get(Of String)("SelfServerToken")
            If String.IsNullOrWhiteSpace(Value) Then Return DefaultToken
            Return Value.Trim
        End Get
        Set(value As String)
            Settings.Set("SelfServerToken", If(value, "").Trim)
        End Set
    End Property

    Public Property ServerAddress As String
        Get
            Dim Value As String = Settings.Get(Of String)("SelfServerAddress")
            If String.IsNullOrWhiteSpace(Value) Then Value = "189.105.65.219:25565"
            Return Value
        End Get
        Set(value As String)
            Settings.Set("SelfServerAddress", If(value, "").Trim)
        End Set
    End Property

    ''' <summary>
    ''' 查询服务器状态。
    ''' </summary>
    Public Function QueryStatus() As ServerState
        Return CallApi("status")
    End Function

    Public Function StartServer() As ServerState
        Return CallApi("start")
    End Function

    Public Function StopServer() As ServerState
        Return CallApi("stop")
    End Function

    Public Function RestartServer() As ServerState
        Return CallApi("restart")
    End Function

    Private Function CallApi(Action As String) As ServerState
        Dim Result As New ServerState
        Try
            If String.IsNullOrWhiteSpace(AccessToken) Then
                Result.Message = "还没有填写开服令牌，请在页面下方填写"
                Return Result
            End If
            Dim Url As String = $"{BaseUrl}/server.php?action={Action}&token={Uri.EscapeDataString(AccessToken)}"
            Dim Text As String = NetRequestByClient(Url, Timeout:=15000, MakeLog:=False)
            Dim Json As JObject = JObject.Parse(Text)
            Result.Ok = Json("ok") IsNot Nothing AndAlso Json("ok").ToObject(Of Boolean)()
            Result.Running = Json("running") IsNot Nothing AndAlso Json("running").ToObject(Of Boolean)()
            Result.StateText = If(Json("state") Is Nothing, "", Json("state").ToString())
            Result.Address = If(Json("address") Is Nothing, ServerAddress, Json("address").ToString())
            Result.Message = If(Json("msg") Is Nothing, "", Json("msg").ToString())
        Catch ex As Exception
            Logger.Warn(ex, "查询服务器状态失败")
            Result.Ok = False
            Result.Message = "连接失败：" & ex.Message
        End Try
        Return Result
    End Function

    Public Class PlayerInfo
        Public Property Online As Integer = -1
        Public Property Max As Integer = -1
        Public Property Names As New List(Of String)
        Public Property Ops As New List(Of String)
        Public Property Message As String = ""
        Public Property Ok As Boolean = False
    End Class

    Public Class FileItem
        Public Property Name As String = ""
        Public Property IsFolder As Boolean = False
        Public Property Size As Long = 0
        Public Property Editable As Boolean = False
    End Class

    ''' <summary>
    ''' 读取在线玩家与 OP 列表。
    ''' </summary>
    Public Function GetPlayers() As PlayerInfo
        Dim Result As New PlayerInfo
        Try
            Dim Url As String = $"server.php?action=players&token={Uri.EscapeDataString(AccessToken)}"
            Dim Json As JObject = JObject.Parse(CallRaw(Url))
            Result.Ok = Json("ok") IsNot Nothing AndAlso Json("ok").ToObject(Of Boolean)()
            If Not Result.Ok Then
                Result.Message = If(Json("msg") Is Nothing, "读取失败", Json("msg").ToString())
                Return Result
            End If
            If Json("online") IsNot Nothing Then Integer.TryParse(Json("online").ToString(), Result.Online)
            If Json("max") IsNot Nothing Then Integer.TryParse(Json("max").ToString(), Result.Max)
            Dim Names = TryCast(Json("players"), JArray)
            If Names IsNot Nothing Then
                For Each Token In Names
                    Result.Names.Add(Token.ToString())
                Next
            End If
            Dim Ops = TryCast(Json("ops"), JArray)
            If Ops IsNot Nothing Then
                For Each Token In Ops
                    Result.Ops.Add(Token.ToString())
                Next
            End If
        Catch ex As Exception
            Result.Ok = False
            Result.Message = "读取失败：" & ex.Message
        End Try
        Return Result
    End Function

    ''' <summary>
    ''' 执行受支持的管理命令，例如 kick、op、deop。
    ''' </summary>
    Public Function RunCommand(Command As String, Optional PlayerName As String = "") As String
        Try
            Dim Url As String = $"server.php?action=cmd&token={Uri.EscapeDataString(AccessToken)}&c={Uri.EscapeDataString(Command)}"
            If PlayerName <> "" Then Url &= "&p=" & Uri.EscapeDataString(PlayerName)
            Dim Json As JObject = JObject.Parse(CallRaw(Url))
            If Json("ok") IsNot Nothing AndAlso Json("ok").ToObject(Of Boolean)() Then Return ""
            Return If(Json("msg") Is Nothing, "操作失败", Json("msg").ToString())
        Catch ex As Exception
            Return "操作失败：" & ex.Message
        End Try
    End Function

    ''' <summary>
    ''' 列服务器目录。
    ''' </summary>
    Public Function ListFiles(RelativePath As String) As List(Of FileItem)
        Dim Result As New List(Of FileItem)
        Try
            Dim Url As String = $"server.php?action=files&token={Uri.EscapeDataString(AccessToken)}&path={Uri.EscapeDataString(If(RelativePath, ""))}"
            Dim Json As JObject = JObject.Parse(CallRaw(Url))
            If Json("ok") Is Nothing OrElse Not Json("ok").ToObject(Of Boolean)() Then Return Result
            Dim Items = TryCast(Json("items"), JArray)
            If Items IsNot Nothing Then
                For Each Token In Items
                    Dim Obj = TryCast(Token, JObject)
                    If Obj Is Nothing Then Continue For
                    Result.Add(New FileItem With {
                        .Name = If(Obj("name") Is Nothing, "", Obj("name").ToString()),
                        .IsFolder = Obj("dir") IsNot Nothing AndAlso Obj("dir").ToObject(Of Boolean)(),
                        .Size = If(Obj("size") Is Nothing, 0L, Obj("size").ToObject(Of Long)()),
                        .Editable = Obj("editable") IsNot Nothing AndAlso Obj("editable").ToObject(Of Boolean)()})
                Next
            End If
        Catch ex As Exception
            Logger.Warn(ex, "读取服务器目录失败")
        End Try
        Return Result
    End Function

    Public Function ReadFile(RelativePath As String) As String
        Try
            Dim Url As String = $"server.php?action=file&token={Uri.EscapeDataString(AccessToken)}&path={Uri.EscapeDataString(RelativePath)}"
            Dim Json As JObject = JObject.Parse(CallRaw(Url))
            If Json("ok") IsNot Nothing AndAlso Json("ok").ToObject(Of Boolean)() Then
                Return If(Json("content") Is Nothing, "", Json("content").ToString())
            End If
            Hint(If(Json("msg") Is Nothing, "读取文件失败", Json("msg").ToString()), HintType.Red)
            Return ""
        Catch ex As Exception
            Hint("读取文件失败：" & ex.Message, HintType.Red)
            Return ""
        End Try
    End Function

    Public Function WriteFile(RelativePath As String, Content As String) As String
        Try
            Dim Url As String = $"{BaseUrl}/server.php?action=writefile&token={Uri.EscapeDataString(AccessToken)}&path={Uri.EscapeDataString(RelativePath)}"
            NetRequestByClient(Url, Method:=Net.Http.HttpMethod.Put, Content:=Content, ContentType:="application/octet-stream", Timeout:=20000, MakeLog:=False)
            Return ""
        Catch ex As Exception
            Return "保存失败：" & ex.Message
        End Try
    End Function

    Private Function CallRaw(RelativeUrl As String) As String
        Dim Url As String = If(RelativeUrl.StartsWithF("server.php"), BaseUrl & "/" & RelativeUrl, RelativeUrl)
        Return NetRequestByClient(Url, Timeout:=15000, MakeLog:=False)
    End Function

    ''' <summary>
    ''' 探测远端地址的实际在线人数（与开关状态无关，失败时返回空）。
    ''' </summary>
    Public Function PingSelf() As ModServerPing.PingInfo
        Dim Port As Integer = 25565
        Dim Host As String = ModServerBrowser.SplitAddress(ServerAddress, Port)
        Return ModServerPing.Ping(Host, Port, 4000)
    End Function

End Module
