Imports System.IO
Imports System.Windows
Imports Newtonsoft.Json.Linq

''' <summary>
''' 生涯统计：累计游戏时长、分版本与分实例时长、启动次数、世界与 Mod 数量。
''' 数据落在 %APPDATA%\PCL-ForK\stats.json。
''' </summary>
Public Module ModStats

    Public Class InstanceStat
        Public Property Seconds As Long = 0
        Public Property Launches As Integer = 0
        Public Property LastPlayed As Date = Date.MinValue
    End Class

    Public Class PlayRecord
        Public Property Instance As String = ""
        Public Property Version As String = ""
        Public Property Start As Date = Date.MinValue
        Public Property Seconds As Long = 0
    End Class

    Private ReadOnly LockRoot As New Object
    Private Loaded As Boolean = False

    Private _TotalSeconds As Long = 0
    Private _Launches As Integer = 0
    Private _LastPlayed As Date = Date.MinValue
    Private ReadOnly _VersionSeconds As New Dictionary(Of String, Long)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _VersionLaunches As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _Instances As New Dictionary(Of String, InstanceStat)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _History As New List(Of PlayRecord)
    Private PendingStart As Date = Date.MinValue
    Private PendingInstance As String = Nothing
    Private PendingVersion As String = Nothing

    Private Const HistoryLimit As Integer = 200

    Public ReadOnly Property StatsFolder As String
        Get
            Return Paths.AppDataThenName
        End Get
    End Property

    Private ReadOnly Property StatsFile As String
        Get
            Return Paths.AppDataThenName & "stats.json"
        End Get
    End Property

    ''' <summary>
    ''' 累计游戏总时长，单位为秒。
    ''' </summary>
    Public ReadOnly Property TotalSeconds As Long
        Get
            EnsureLoaded()
            SyncLock LockRoot
                Return _TotalSeconds
            End SyncLock
        End Get
    End Property

    ''' <summary>
    ''' 通过启动器启动游戏的次数。
    ''' </summary>
    Public ReadOnly Property Launches As Integer
        Get
            EnsureLoaded()
            SyncLock LockRoot
                Return _Launches
            End SyncLock
        End Get
    End Property

    Public ReadOnly Property LastPlayed As Date
        Get
            EnsureLoaded()
            SyncLock LockRoot
                Return _LastPlayed
            End SyncLock
        End Get
    End Property

    Public ReadOnly Property VersionSeconds As Dictionary(Of String, Long)
        Get
            EnsureLoaded()
            SyncLock LockRoot
                Return New Dictionary(Of String, Long)(_VersionSeconds, StringComparer.OrdinalIgnoreCase)
            End SyncLock
        End Get
    End Property

    Public ReadOnly Property VersionLaunches As Dictionary(Of String, Integer)
        Get
            EnsureLoaded()
            SyncLock LockRoot
                Return New Dictionary(Of String, Integer)(_VersionLaunches, StringComparer.OrdinalIgnoreCase)
            End SyncLock
        End Get
    End Property

    Public ReadOnly Property Instances As Dictionary(Of String, InstanceStat)
        Get
            EnsureLoaded()
            SyncLock LockRoot
                Dim Copy As New Dictionary(Of String, InstanceStat)(StringComparer.OrdinalIgnoreCase)
                For Each Pair In _Instances
                    Copy(Pair.Key) = New InstanceStat With {
                        .Seconds = Pair.Value.Seconds,
                        .Launches = Pair.Value.Launches,
                        .LastPlayed = Pair.Value.LastPlayed}
                Next
                Return Copy
            End SyncLock
        End Get
    End Property

    Public ReadOnly Property History As List(Of PlayRecord)
        Get
            EnsureLoaded()
            SyncLock LockRoot
                Return _History.Select(Function(R) New PlayRecord With {
                    .Instance = R.Instance, .Version = R.Version, .Start = R.Start, .Seconds = R.Seconds}).ToList()
            End SyncLock
        End Get
    End Property

    ''' <summary>
    ''' 游玩时长最多的实例名，没有记录时返回空字符串。
    ''' </summary>
    Public ReadOnly Property TopInstance As String
        Get
            EnsureLoaded()
            SyncLock LockRoot
                Return _Instances.OrderByDescending(Function(P) P.Value.Seconds).Select(Function(P) P.Key).FirstOrDefault()
            End SyncLock
        End Get
    End Property

    ''' <summary>
    ''' 启动次数最多的实例名。
    ''' </summary>
    Public ReadOnly Property TopLaunchedInstance As String
        Get
            EnsureLoaded()
            SyncLock LockRoot
                Return _Instances.OrderByDescending(Function(P) P.Value.Launches).Select(Function(P) P.Key).FirstOrDefault()
            End SyncLock
        End Get
    End Property

    ''' <summary>
    ''' 读取统计。文件不存在时返回空数据，不抛异常。
    ''' </summary>
    Private Sub EnsureLoaded()
        SyncLock LockRoot
            If Loaded Then Return
            Loaded = True
            Try
                If Not FileUtils.Exists(StatsFile) Then Return
                Dim Root As JObject = JObject.Parse(IO.File.ReadAllText(StatsFile, Global.System.Text.Encoding.UTF8))
                _TotalSeconds = If(Root("totalSeconds") Is Nothing, 0L, Root("totalSeconds").ToObject(Of Long))
                _Launches = If(Root("launches") Is Nothing, 0, Root("launches").ToObject(Of Integer))
                If Root("lastPlayed") IsNot Nothing Then
                    Date.TryParse(Root("lastPlayed").ToString(), _LastPlayed)
                End If
                Dim Versions = TryCast(Root("versions"), JObject)
                If Versions IsNot Nothing Then
                    For Each Prop In Versions.Properties()
                        Dim Obj = TryCast(Prop.Value, JObject)
                        If Obj Is Nothing Then Continue For
                        _VersionSeconds(Prop.Name) = If(Obj("seconds") Is Nothing, 0L, Obj("seconds").ToObject(Of Long))
                        _VersionLaunches(Prop.Name) = If(Obj("launches") Is Nothing, 0, Obj("launches").ToObject(Of Integer))
                    Next
                End If
                Dim InstancesJson = TryCast(Root("instances"), JObject)
                If InstancesJson IsNot Nothing Then
                    For Each Prop In InstancesJson.Properties()
                        Dim Obj = TryCast(Prop.Value, JObject)
                        If Obj Is Nothing Then Continue For
                        Dim Stat As New InstanceStat With {
                            .Seconds = If(Obj("seconds") Is Nothing, 0L, Obj("seconds").ToObject(Of Long)),
                            .Launches = If(Obj("launches") Is Nothing, 0, Obj("launches").ToObject(Of Integer))}
                        If Obj("lastPlayed") IsNot Nothing Then Date.TryParse(Obj("lastPlayed").ToString(), Stat.LastPlayed)
                        _Instances(Prop.Name) = Stat
                    Next
                End If
                Dim HistoryJson = TryCast(Root("history"), JArray)
                If HistoryJson IsNot Nothing Then
                    For Each Token In HistoryJson
                        Dim Obj = TryCast(Token, JObject)
                        If Obj Is Nothing Then Continue For
                        Dim Record As New PlayRecord With {
                            .Instance = If(Obj("instance") Is Nothing, "", Obj("instance").ToString()),
                            .Version = If(Obj("version") Is Nothing, "", Obj("version").ToString()),
                            .Seconds = If(Obj("seconds") Is Nothing, 0L, Obj("seconds").ToObject(Of Long))}
                        If Obj("start") IsNot Nothing Then Date.TryParse(Obj("start").ToString(), Record.Start)
                        _History.Add(Record)
                    Next
                End If
            Catch ex As Exception
                Logger.Warn(ex, "读取生涯统计失败")
            End Try
        End SyncLock
    End Sub

    ''' <summary>
    ''' 游戏进程开始运行时调用，记下本次游玩的起点。
    ''' </summary>
    Public Sub RecordLaunchStart(Instance As McInstance)
        EnsureLoaded()
        SyncLock LockRoot
            PendingStart = Date.UtcNow
            PendingInstance = If(Instance Is Nothing, "", Instance.Name)
            PendingVersion = If(Instance Is Nothing OrElse Instance.Version Is Nothing, "", Instance.Version.Vanilla.ToString())
        End SyncLock
    End Sub

    ''' <summary>
    ''' 游戏进程退出时调用，把本次时长计入总时长、版本与实例。
    ''' </summary>
    Public Sub RecordLaunchEnd()
        EnsureLoaded()
        SyncLock LockRoot
            If PendingStart = Date.MinValue Then Return
            Dim Seconds As Long = Math.Max(0, (Date.UtcNow - PendingStart).TotalSeconds)
            Dim InstanceName As String = If(PendingInstance, "")
            Dim VersionName As String = If(PendingVersion, "")
            PendingStart = Date.MinValue
            '不足一分钟的时长不计，避免误启动污染统计
            If Seconds < 60 Then Return
            _TotalSeconds += Seconds
            _Launches += 1
            _LastPlayed = Date.UtcNow
            If VersionName <> "" Then
                _VersionSeconds(VersionName) = If(_VersionSeconds.ContainsKey(VersionName), _VersionSeconds(VersionName), 0L) + Seconds
                _VersionLaunches(VersionName) = If(_VersionLaunches.ContainsKey(VersionName), _VersionLaunches(VersionName), 0) + 1
            End If
            If InstanceName <> "" Then
                Dim Stat As InstanceStat = Nothing
                If Not _Instances.TryGetValue(InstanceName, Stat) Then
                    Stat = New InstanceStat
                    _Instances(InstanceName) = Stat
                End If
                Stat.Seconds += Seconds
                Stat.Launches += 1
                Stat.LastPlayed = Date.UtcNow
            End If
            _History.Insert(0, New PlayRecord With {
                .Instance = InstanceName, .Version = VersionName,
                .Start = PendingStart, .Seconds = Seconds})
            If _History.Count > HistoryLimit Then _History.RemoveRange(HistoryLimit, _History.Count - HistoryLimit)
        End SyncLock
    End Sub

    ''' <summary>
    ''' 把内存中的统计写回磁盘。
    ''' </summary>
    Public Sub Save()
        EnsureLoaded()
        Try
            SyncLock LockRoot
                Dim Root As New JObject
                Root("version") = 1
                Root("totalSeconds") = _TotalSeconds
                Root("launches") = _Launches
                Root("lastPlayed") = If(_LastPlayed = Date.MinValue, "", _LastPlayed.ToString("o"))
                Dim Versions As New JObject
                For Each Key In _VersionSeconds.Keys
                    Versions(Key) = New JObject From {
                        {"seconds", _VersionSeconds(Key)},
                        {"launches", If(_VersionLaunches.ContainsKey(Key), _VersionLaunches(Key), 0)}}
                Next
                Root("versions") = Versions
                Dim InstancesJson As New JObject
                For Each Pair In _Instances
                    InstancesJson(Pair.Key) = New JObject From {
                        {"seconds", Pair.Value.Seconds},
                        {"launches", Pair.Value.Launches},
                        {"lastPlayed", If(Pair.Value.LastPlayed = Date.MinValue, "", Pair.Value.LastPlayed.ToString("o"))}}
                Next
                Root("instances") = InstancesJson
                Dim HistoryJson As New JArray
                For Each Record In _History
                    HistoryJson.Add(New JObject From {
                        {"instance", Record.Instance}, {"version", Record.Version},
                        {"start", If(Record.Start = Date.MinValue, "", Record.Start.ToString("o"))},
                        {"seconds", Record.Seconds}})
                Next
                Root("history") = HistoryJson
                DirectoryUtils.Create(Paths.AppDataThenName)
                IO.File.WriteAllText(StatsFile, Root.ToString(1), Global.System.Text.Encoding.UTF8)
            End SyncLock
        Catch ex As Exception
            Logger.Warn(ex, "保存生涯统计失败")
        End Try
    End Sub

    ''' <summary>
    ''' 实例列表是否已经加载完成。世界与 Mod 数量依赖实例列表。
    ''' </summary>
    Public ReadOnly Property InstanceListReady As Boolean
        Get
            Return AllInstances().Count > 0
        End Get
    End Property

    ''' <summary>
    ''' 扫描所有实例的存档数量。
    ''' </summary>
    Public Function CountWorlds() As Integer
        Dim Total As Integer = 0
        Try
            For Each Instance In AllInstances()
                Dim SavesFolder As String = Instance.PathIndie & "saves\"
                If Not DirectoryUtils.Exists(SavesFolder) Then Continue For
                For Each Folder In DirectoryUtils.EnumerateDirectories(SavesFolder)
                    If FileUtils.Exists(IO.Path.Combine(Folder, "level.dat")) Then Total += 1
                Next
            Next
        Catch ex As Exception
            Logger.Warn(ex, "统计世界数量失败")
        End Try
        Return Total
    End Function

    ''' <summary>
    ''' 扫描所有实例的 Mod 数量，同名 jar 只算一次。
    ''' </summary>
    Public Function CountMods() As Integer
        Dim Names As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Try
            For Each Instance In AllInstances()
                Dim ModsFolder As String = Instance.PathIndie & "mods\"
                If Not DirectoryUtils.Exists(ModsFolder) Then Continue For
                For Each File In DirectoryUtils.EnumerateFiles(ModsFolder, includeSubDirectories:=True, searchPattern:="*.jar")
                    Names.Add(IO.Path.GetFileName(File))
                Next
            Next
        Catch ex As Exception
            Logger.Warn(ex, "统计 Mod 数量失败")
        End Try
        Return Names.Count
    End Function

    ''' <summary>
    ''' 允许统计扫描的实例列表，忽略隐藏与损坏条目。
    ''' </summary>
    Private Function AllInstances() As List(Of McInstance)
        Dim Result As New List(Of McInstance)
        Try
            If McInstanceList Is Nothing Then Return Result
            For Each Pair In McInstanceList
                If Pair.Key = McInstanceCardType.Error OrElse Pair.Key = McInstanceCardType.Rubbish Then Continue For
                Result.AddRange(Pair.Value)
            Next
        Catch ex As Exception
            Logger.Warn(ex, "枚举实例失败")
        End Try
        Return Result
    End Function

    ''' <summary>
    ''' 把秒数格式化为「x 小时 y 分钟」。
    ''' </summary>
    Public Function FormatDuration(Seconds As Long) As String
        If Seconds < 60 Then Return $"{Seconds} 秒"
        Dim Hours As Long = Seconds \ 3600
        Dim Minutes As Long = (Seconds Mod 3600) \ 60
        If Hours <= 0 Then Return $"{Minutes} 分钟"
        Return $"{Hours} 小时 {Minutes} 分钟"
    End Function

    ''' <summary>
    ''' 渲染一张可分享的生涯统计卡片，返回 PNG 路径。必须在 UI 线程调用。
    ''' </summary>
    Public Function RenderShareCard() As String
        Const Width As Double = 900
        Const Height As Double = 520
        Dim Target As New Imaging.RenderTargetBitmap(Width, Height, 96, 96, Media.PixelFormats.Pbgra32)
        Dim Visual As New Media.DrawingVisual
        Try
            Using Context = Visual.RenderOpen()
                '背景：冷调深色渐变
                Dim Back As New Media.LinearGradientBrush(
                    Media.Color.FromRgb(24, 27, 34), Media.Color.FromRgb(38, 44, 56),
                    New Point(0, 0), New Point(1, 1))
                Context.DrawRectangle(Back, Nothing, New Rect(0, 0, Width, Height))

                '强调色顶条
                Context.DrawRectangle(New Media.SolidColorBrush(Media.Color.FromRgb(77, 107, 254)),
                                      Nothing, New Rect(0, 0, Width, 6))

                Dim TitleFace As New Media.Typeface("Microsoft YaHei UI")
                Dim BrushTitle As New Media.SolidColorBrush(Media.Color.FromRgb(240, 244, 250))
                Dim BrushText As New Media.SolidColorBrush(Media.Color.FromRgb(158, 170, 188))

                DrawText(Context, "PCL-ForK 生涯统计", TitleFace, 34, BrushTitle, 48, 44)
                DrawText(Context, If(LastPlayed = Date.MinValue, "尚无游玩记录", "最后游玩 " & LastPlayed.ToLocalTime().ToString("yyyy-MM-dd HH:mm")),
                         TitleFace, 16, BrushText, 50, 96)

                '四宫格主数据
                Dim Items As New List(Of Tuple(Of String, String)) From {
                    Tuple.Create("总游戏时长", FormatDuration(TotalSeconds)),
                    Tuple.Create("启动次数", Launches.ToString() & " 次"),
                    Tuple.Create("世界数量", CountWorlds().ToString() & " 个"),
                    Tuple.Create("使用过的 Mod", CountMods().ToString() & " 个")}
                For Index = 0 To Items.Count - 1
                    Dim Col As Integer = Index Mod 2
                    Dim Row As Integer = Index \ 2
                    Dim X As Double = 50 + Col * 410
                    Dim Y As Double = 150 + Row * 108
                    Context.DrawRectangle(New Media.SolidColorBrush(Media.Color.FromArgb(28, 255, 255, 255)),
                                          Nothing, New Rect(X, Y, 380, 92))
                    DrawText(Context, Items(Index).Item1, TitleFace, 15, BrushText, X + 20, Y + 16)
                    DrawText(Context, Items(Index).Item2, TitleFace, 26, BrushTitle, X + 20, Y + 42)
                Next

                '最常玩
                Dim Top As String = If(TopInstance, "")
                Dim TopLine As String = If(Top = "", "暂无记录", $"{Top}（{FormatDuration(Instances(Top).Seconds)}，{Instances(Top).Launches} 次）")
                DrawText(Context, "最常玩", TitleFace, 15, BrushText, 50, 380)
                DrawText(Context, TopLine, TitleFace, 20, BrushTitle, 50, 404)

                '版本分布前三条
                Dim VersionText As String = ""
                For Each Pair In VersionSeconds.OrderByDescending(Function(P) P.Value).Take(3)
                    If VersionText <> "" Then VersionText &= "  ·  "
                    VersionText &= $"{Pair.Key} {FormatDuration(Pair.Value)}"
                Next
                If VersionText = "" Then VersionText = "暂无记录"
                DrawText(Context, "版本时长", TitleFace, 15, BrushText, 50, 448)
                DrawText(Context, VersionText, TitleFace, 16, BrushTitle, 50, 472)
            End Using
            Target.Render(Visual)
            DirectoryUtils.Create(PathTemp)
            Dim Output As String = PathTemp & "PCL-ForK 生涯统计.png"
            Dim Encoder As New Imaging.PngBitmapEncoder
            Encoder.Frames.Add(Imaging.BitmapFrame.Create(Target))
            Using Stream = IO.File.Create(Output)
                Encoder.Save(Stream)
            End Using
            Logger.Info($"已生成生涯统计卡片：{Output}")
            Return Output
        Catch ex As Exception
            Logger.Warn(ex, "生成生涯统计卡片失败")
            Return Nothing
        End Try
    End Function

    Private Sub DrawText(Context As Media.DrawingContext, Text As String, Face As Media.Typeface,
                         Size As Double, Brush As Media.Brush, X As Double, Y As Double)
        Dim Formatted As New Media.FormattedText(
            If(Text, ""), Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            Face, Size, Brush, 1.0)
        Formatted.MaxTextWidth = 800
        Formatted.Trimming = TextTrimming.CharacterEllipsis
        Context.DrawText(Formatted, New Point(X, Y))
    End Sub

End Module