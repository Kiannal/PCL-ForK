Imports System.IO
Imports Newtonsoft.Json.Linq

''' <summary>
''' 内置服务器浏览器：收藏列表保存在本地，探测走 SLP，不向任何第三方上报。
''' </summary>
Public Module ModServerBrowser

    Public Class ServerItem
        Public Property Name As String = ""
        Public Property Address As String = ""
        Public Property Note As String = ""
        Public Property Added As Date = Date.MinValue
        Public Overrides Function ToString() As String
            Return If(Name = "", Address, Name)
        End Function
    End Class

    Private ReadOnly LockRoot As New Object
    Private Loaded As Boolean = False
    Private ReadOnly _Servers As New List(Of ServerItem)

    Private ReadOnly Property StoreFile As String
        Get
            Return Paths.AppDataThenName & "servers.json"
        End Get
    End Property

    Public ReadOnly Property ServerList As List(Of ServerItem)
        Get
            EnsureLoaded()
            SyncLock LockRoot
                Return _Servers.Select(Function(S) New ServerItem With {.Name = S.Name, .Address = S.Address, .Note = S.Note, .Added = S.Added}).ToList()
            End SyncLock
        End Get
    End Property

    Private Sub EnsureLoaded()
        SyncLock LockRoot
            If Loaded Then Return
            Loaded = True
            Try
                If FileUtils.Exists(StoreFile) Then
                    Dim Root As JObject = JObject.Parse(IO.File.ReadAllText(StoreFile, Global.System.Text.Encoding.UTF8))
                    Dim Array = TryCast(Root("servers"), JArray)
                    If Array IsNot Nothing Then
                        For Each Token In Array
                            Dim Obj = TryCast(Token, JObject)
                            If Obj Is Nothing Then Continue For
                            Dim Item As New ServerItem With {
                                .Name = If(Obj("name") Is Nothing, "", Obj("name").ToString()),
                                .Address = If(Obj("address") Is Nothing, "", Obj("address").ToString()),
                                .Note = If(Obj("note") Is Nothing, "", Obj("note").ToString())}
                            If Obj("added") IsNot Nothing Then Date.TryParse(Obj("added").ToString(), Item.Added)
                            If Item.Address <> "" Then _Servers.Add(Item)
                        Next
                    End If
                End If
            Catch ex As Exception
                Logger.Warn(ex, "读取服务器列表失败")
            End Try
            '旧版本存档（结构不同）升级时补入示例条目
            Dim StoreVersion As Integer = 1
            Try
                If FileUtils.Exists(StoreFile) Then
                    Dim Head As JObject = JObject.Parse(IO.File.ReadAllText(StoreFile, Global.System.Text.Encoding.UTF8))
                    If Head("version") IsNot Nothing Then Integer.TryParse(Head("version").ToString(), StoreVersion)
                End If
            Catch
            End Try
            If StoreVersion < 2 OrElse _Servers.Count = 0 Then SeedDefaults()
        End SyncLock
    End Sub

    ''' <summary>
    ''' 首次使用时给几个示例条目，用户可随时删除。
    ''' </summary>
    Private Sub SeedDefaults()
        AddSeed("我的服务器", "189.105.65.219:25565", "PCL-ForK 开服测试服")
        AddSeed("Hypixel", "mc.hypixel.net:25565", "国际大型小游戏服务器")
        AddSeed("2b2t", "2b2t.org:25565", "无政府服，进入前请自行评估")
        SaveList()
    End Sub

    Private Sub AddSeed(Name As String, Address As String, Note As String)
        If Not _Servers.Any(Function(S) String.Equals(S.Address, Address, StringComparison.OrdinalIgnoreCase)) Then
            _Servers.Add(New ServerItem With {.Name = Name, .Address = Address, .Note = Note, .Added = Date.Now})
        End If
    End Sub

    Private Sub SaveList()
        Try
            SyncLock LockRoot
                Dim Array As New JArray
                For Each Item In _Servers
                    Array.Add(New JObject From {
                        {"name", Item.Name}, {"address", Item.Address}, {"note", Item.Note},
                        {"added", If(Item.Added = Date.MinValue, "", Item.Added.ToString("o"))}})
                Next
                Dim Root As New JObject From {{"version", 2}, {"servers", Array}}
                DirectoryUtils.Create(Path.GetDirectoryName(StoreFile))
                IO.File.WriteAllText(StoreFile, Root.ToString(1), Global.System.Text.Encoding.UTF8)
            End SyncLock
        Catch ex As Exception
            Logger.Warn(ex, "保存服务器列表失败")
        End Try
    End Sub

    Public Function AddServer(Name As String, Address As String, Optional Note As String = "") As String
        EnsureLoaded()
        Address = NormalizeAddress(Address)
        If Address = "" Then Return "地址不能为空"
        SyncLock LockRoot
            If _Servers.Any(Function(S) String.Equals(S.Address, Address, StringComparison.OrdinalIgnoreCase)) Then Return "这个地址已经在列表里了"
            _Servers.Add(New ServerItem With {.Name = If(Name.Trim = "", Address, Name.Trim), .Address = Address, .Note = Note, .Added = Date.Now})
        End SyncLock
        SaveList()
        Return ""
    End Function

    Public Sub RemoveServer(Address As String)
        EnsureLoaded()
        SyncLock LockRoot
            _Servers.RemoveAll(Function(S) String.Equals(S.Address, Address, StringComparison.OrdinalIgnoreCase))
        End SyncLock
        SaveList()
    End Sub

    ''' <summary>
    ''' 补全默认端口并去掉多余空格。
    ''' </summary>
    Public Function NormalizeAddress(Address As String) As String
        If String.IsNullOrWhiteSpace(Address) Then Return ""
        Dim Text As String = Address.Trim()
        If Not Text.Contains(":") Then Text &= ":25565"
        Return Text
    End Function

    Public Function SplitAddress(Address As String, ByRef Port As Integer) As String
        Port = 25565
        Dim Text As String = NormalizeAddress(Address)
        If Text = "" Then Return ""
        Dim Parts As String() = Text.Split(":"c)
        If Parts.Length >= 2 Then
            Dim Parsed As Integer
            If Integer.TryParse(Parts(Parts.Length - 1), Parsed) Then
                Port = Parsed
                Return String.Join(":", Parts.Take(Parts.Length - 1))
            End If
        End If
        Return Text
    End Function

    ''' <summary>
    ''' 并行探测全部收藏服务器（最多 4 个并发），返回 地址 → 结果。
    ''' </summary>
    Public Function PingAllServers(Optional TimeoutMs As Integer = 4000) As Dictionary(Of String, ModServerPing.PingInfo)
        Dim Result As New Dictionary(Of String, ModServerPing.PingInfo)(StringComparer.OrdinalIgnoreCase)
        Dim List As List(Of ServerItem) = ServerList
        Dim LockResult As New Object
        Dim Options As New Threading.Tasks.ParallelOptions With {.MaxDegreeOfParallelism = 4}
        Threading.Tasks.Parallel.ForEach(List, Options,
            Sub(Item)
                Dim Port As Integer = 25565
                Dim Host As String = SplitAddress(Item.Address, Port)
                Dim Info As ModServerPing.PingInfo = ModServerPing.Ping(Host, Port, TimeoutMs)
                SyncLock LockResult
                    Result(Item.Address) = Info
                End SyncLock
            End Sub)
        Return Result
    End Function

    ''' <summary>
    ''' 一键加入：把地址写进当前实例的「启动时进入服务器」，然后启动游戏。
    ''' </summary>
    Public Function JoinServer(Address As String) As String
        If McInstanceSelected Is Nothing Then Return "请先在启动页选择一个版本"
        Dim Text As String = NormalizeAddress(Address)
        If Text = "" Then Return "地址不能为空"
        Try
            Settings.Set("VersionServerEnter", Text, McInstanceSelected)
            Logger.Info($"已设置启动后进入服务器：{Text}")
            McLaunchStart()
            Return ""
        Catch ex As Exception
            Logger.Warn(ex, "加入服务器失败")
            Return ex.Message
        End Try
    End Function

End Module