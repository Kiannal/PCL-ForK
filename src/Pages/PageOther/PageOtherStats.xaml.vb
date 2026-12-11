' 生涯统计中心：显示累计时长、分版本与分实例时长、世界与 Mod 数量，并可导出分享卡片。
Public Class PageOtherStats
    Inherits MyPageRight

    Private Sub PageOtherStats_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        Static Reloaded As Boolean = False
        If Reloaded Then Return
        Reloaded = True
        AddHandler BtnRefresh.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) RefreshStats()
        AddHandler BtnCard.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) ExportCard()
        RefreshStats()
        '实例列表是异步加载的，未就绪时世界与 Mod 数量会统计成 0，等它就绪后自动再刷一次
        If Not ModStats.InstanceListReady Then WaitInstances()
    End Sub

    ''' <summary>
    ''' 等待实例列表加载完成后重新统计；列表还没开始加载时先触发一次。
    ''' </summary>
    Private Sub WaitInstances()
        RunInUi(
            Sub()
                Try
                    LoaderFolderRun(McInstanceListLoader, McFolderSelected, LoaderFolderRunType.ForceRun, MaxDepth:=1, ExtraPath:="versions\")
                Catch ex As Exception
                    Logger.Warn(ex, "统计时触发实例列表加载失败")
                End Try
            End Sub)
        RunInNewThread(
            Sub()
                For Index = 1 To 60
                    Thread.Sleep(200)
                    If ModStats.InstanceListReady Then
                        RunInUi(AddressOf RefreshStats)
                        Return
                    End If
                Next
            End Sub, "Stats Wait Instances")
    End Sub

    ''' <summary>
    ''' 重新读取统计并刷新界面。
    ''' </summary>
    Public Sub RefreshStats()
        Try
            LabState.Text = "正在统计……"
            PanSummary.Children.Clear()
            PanDetail.Children.Clear()

            AddTile("总游戏时长", ModStats.FormatDuration(ModStats.TotalSeconds))
            AddTile("启动次数", ModStats.Launches.ToString() & " 次")
            AddTile("世界数量", ModStats.CountWorlds().ToString() & " 个")
            AddTile("使用过的 Mod", ModStats.CountMods().ToString() & " 个")
            Dim LastText As String = If(ModStats.LastPlayed = Date.MinValue, "尚未记录", ModStats.LastPlayed.ToLocalTime().ToString("yyyy-MM-dd HH:mm"))
            AddTile("最后游玩", LastText)

            Dim TopPlayed As String = ModStats.TopInstance
            If Not String.IsNullOrEmpty(TopPlayed) Then
                Dim Stat = ModStats.Instances(TopPlayed)
                AddTile($"最常玩（{TopPlayed}）", ModStats.FormatDuration(Stat.Seconds))
            End If

            '分版本
            Dim Versions = ModStats.VersionSeconds
            If Versions.Any() Then
                AddSection("分版本时长")
                For Each Pair In Versions.OrderByDescending(Function(P) P.Value)
                    Dim Launches As Integer = 0
                    ModStats.VersionLaunches.TryGetValue(Pair.Key, Launches)
                    AddRow(Pair.Key, $"{ModStats.FormatDuration(Pair.Value)}，{Launches} 次启动")
                Next
            End If

            '分实例
            Dim Instances = ModStats.Instances
            If Instances.Any() Then
                AddSection("分实例时长")
                For Each Pair In Instances.OrderByDescending(Function(P) P.Value.Seconds)
                    Dim Last As String = If(Pair.Value.LastPlayed = Date.MinValue, "", "，最后 " & Pair.Value.LastPlayed.ToLocalTime().ToString("MM-dd HH:mm"))
                    AddRow(Pair.Key, $"{ModStats.FormatDuration(Pair.Value.Seconds)}，{Pair.Value.Launches} 次{Last}")
                Next
            End If

            If Not Versions.Any() AndAlso Not Instances.Any() Then
                AddHint("还没有游玩记录。启动并玩一会儿游戏后，这里会自动累计。")
            End If

            LabState.Text = "统计完成"
        Catch ex As Exception
            Logger.Warn(ex, "刷新生涯统计失败")
            LabState.Text = "统计失败：" & ex.Message
        End Try
    End Sub

    Private Sub AddTile(Title As String, Value As String)
        Dim Stack As New StackPanel With {.Margin = New Thickness(0, 0, 28, 12)}
        Stack.Children.Add(New TextBlock With {
            .Text = Title, .FontSize = 13,
            .Foreground = TryCast(Application.Current.Resources("ColorBrushGray2"), Brush)})
        Stack.Children.Add(New TextBlock With {
            .Text = If(Value, ""), .FontSize = 20, .Margin = New Thickness(0, 4, 0, 0),
            .Foreground = TryCast(Application.Current.Resources("ColorBrush1"), Brush)})
        PanSummary.Children.Add(Stack)
    End Sub

    Private Sub AddSection(Title As String)
        PanDetail.Children.Add(New TextBlock With {
            .Text = Title, .FontSize = 15, .Margin = New Thickness(0, 14, 0, 8),
            .Foreground = TryCast(Application.Current.Resources("ColorBrush2"), Brush)})
    End Sub

    Private Sub AddRow(Left As String, Right As String)
        Dim Grid As New Grid With {.Margin = New Thickness(0, 3, 0, 3)}
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(200)})
        Grid.ColumnDefinitions.Add(New ColumnDefinition)
        Dim LabLeft As New TextBlock With {
            .Text = Left, .FontSize = 13, .VerticalAlignment = VerticalAlignment.Center,
            .TextTrimming = TextTrimming.CharacterEllipsis,
            .Foreground = TryCast(Application.Current.Resources("ColorBrush1"), Brush)}
        Grid.Children.Add(LabLeft)
        Dim LabRight As New TextBlock With {
            .Text = Right, .FontSize = 13, .VerticalAlignment = VerticalAlignment.Center,
            .Foreground = TryCast(Application.Current.Resources("ColorBrushGray2"), Brush)}
        Grid.SetColumn(LabRight, 1)
        Grid.Children.Add(LabRight)
        PanDetail.Children.Add(Grid)
    End Sub

    Private Sub AddHint(Text As String)
        PanDetail.Children.Add(New TextBlock With {
            .Text = Text, .FontSize = 13, .Margin = New Thickness(0, 8, 0, 0),
            .TextWrapping = TextWrapping.Wrap,
            .Foreground = TryCast(Application.Current.Resources("ColorBrushGray2"), Brush)})
    End Sub

    ''' <summary>
    ''' 生成统计卡片图片，并打开所在目录。
    ''' </summary>
    Private Sub ExportCard()
        Try
            Dim Output As String = ModStats.RenderShareCard()
            If Output Is Nothing Then
                LabState.Text = "生成失败"
                Hint("生成统计卡片失败，详细原因见日志", HintType.Red)
                Return
            End If
            Hint("统计卡片已生成：" & IO.Path.GetFileName(Output), HintType.Green)
            LabState.Text = "已生成卡片"
            StartProcess(Output)
        Catch ex As Exception
            Logger.Warn(ex, "导出统计卡片失败")
            Hint("导出失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

End Class