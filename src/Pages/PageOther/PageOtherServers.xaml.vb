' 服务器浏览器：本地收藏列表 + SLP 探测在线人数与延迟 + 一键加入。
Public Class PageOtherServers
    Inherits MyPageRight

    Private Sub PageOtherServers_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        AddHandler BtnAddServer.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) AddServer()
        AddHandler BtnPingAll.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) PingAllServers()
        RefreshServers()
    End Sub

    Public Sub RefreshServers()
        Try
            PanServers.Children.Clear()
            Dim List As List(Of ModServerBrowser.ServerItem) = ModServerBrowser.ServerList
            If Not List.Any() Then
                PanServers.Children.Add(MakeHint("列表是空的，在上面填地址后点「添加」。"))
                Return
            End If
            For Each Item In List
                PanServers.Children.Add(MakeServerRow(Item))
            Next
            LabServerState.Text = $"共 {List.Count} 个服务器"
        Catch ex As Exception
            Logger.Warn(ex, "刷新服务器列表失败")
            LabServerState.Text = "刷新失败：" & ex.Message
        End Try
    End Sub

    Private Function MakeHint(Text As String) As TextBlock
        Dim Block As New TextBlock With {
            .Text = Text, .FontSize = 12, .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(2, 8, 2, 0)}
        Block.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")
        Return Block
    End Function

    ''' <summary>
    ''' 一行服务器：名称/地址、状态、加入与删除。
    ''' </summary>
    Private Function MakeServerRow(Item As ModServerBrowser.ServerItem) As Border
        Dim Card As New Border With {
            .CornerRadius = New CornerRadius(8),
            .Background = ThemeSurfaceBrush(),
            .Margin = New Thickness(0, 0, 0, 8),
            .Padding = New Thickness(12, 10, 12, 10)}
        Dim Grid As New Grid
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

        Dim Info As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center}
        Dim Title As New TextBlock With {.Text = Item.Name, .FontSize = 13, .FontWeight = FontWeights.Bold, .TextTrimming = TextTrimming.CharacterEllipsis}
        Title.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
        Info.Children.Add(Title)

        Dim Meta As New TextBlock With {.Text = Item.Address & If(Item.Note = "", "", "　" & Item.Note), .FontSize = 11, .Margin = New Thickness(0, 3, 0, 0), .TextTrimming = TextTrimming.CharacterEllipsis}
        Meta.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")
        Info.Children.Add(Meta)

        Dim Status As New TextBlock With {.Text = "未探测", .FontSize = 11, .Margin = New Thickness(0, 3, 0, 0), .TextTrimming = TextTrimming.CharacterEllipsis}
        Status.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")
        Info.Children.Add(Status)
        Grid.Children.Add(Info)

        Dim BtnBar As New StackPanel With {.Orientation = Orientation.Horizontal, .VerticalAlignment = VerticalAlignment.Center}
        Dim BtnJoin As New MyButton With {.Text = "加入", .Height = 28, .MinWidth = 64, .Padding = New Thickness(12, 0, 12, 0), .ColorType = MyButton.ColorState.Highlight}
        Dim BtnPing As New MyButton With {.Text = "探测", .Height = 28, .MinWidth = 64, .Padding = New Thickness(12, 0, 12, 0), .Margin = New Thickness(8, 0, 0, 0)}
        Dim BtnRemove As New MyButton With {.Text = "删除", .Height = 28, .MinWidth = 64, .Padding = New Thickness(12, 0, 12, 0), .Margin = New Thickness(8, 0, 0, 0)}
        AddHandler BtnJoin.Click, Sub(Sender2, E2) JoinServer(Item)
        AddHandler BtnPing.Click, Sub(Sender2, E2) PingOne(Item, Status)
        AddHandler BtnRemove.Click, Sub(Sender2, E2)
                                        ModServerBrowser.RemoveServer(Item.Address)
                                        RefreshServers()
                                    End Sub
        BtnBar.Children.Add(BtnJoin)
        BtnBar.Children.Add(BtnPing)
        BtnBar.Children.Add(BtnRemove)
        Grid.SetColumn(BtnBar, 1)
        Grid.Children.Add(BtnBar)

        Card.Child = Grid
        Return Card
    End Function

    Private Sub AddServer()
        Try
            Dim ErrorText As String = ModServerBrowser.AddServer(If(TextServerName.Text, ""), If(TextServerAddress.Text, ""))
            If ErrorText <> "" Then
                Hint(ErrorText, HintType.Red)
                Return
            End If
            TextServerName.Text = ""
            TextServerAddress.Text = ""
            RefreshServers()
            Hint("已添加到服务器列表", HintType.Green)
        Catch ex As Exception
            Logger.Warn(ex, "添加服务器失败")
            Hint("添加失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    Private Sub PingAllServers()
        If IsPinging Then Return
        IsPinging = True
        LabServerState.Text = "正在探测全部服务器……"
        RunInNewThread(
            Sub()
                Try
                    Dim Results As Dictionary(Of String, ModServerPing.PingInfo) = ModServerBrowser.PingAllServers()
                    RunInUi(
                        Sub()
                            IsPinging = False
                            LabServerState.Text = $"探测完成，共 {Results.Count} 个"
                            RefreshServers()
                            ApplyPingResults(Results)
                        End Sub)
                Catch ex As Exception
                    Logger.Warn(ex, "探测全部服务器失败")
                    RunInUi(Sub()
                                IsPinging = False
                                LabServerState.Text = "探测失败：" & ex.Message
                            End Sub)
                End Try
            End Sub, "Server Ping All")
    End Sub

    Private IsPinging As Boolean = False
    Private LastResults As Dictionary(Of String, ModServerPing.PingInfo) = Nothing

    ''' <summary>
    ''' 把最近一次探测结果写回界面（重新渲染后调用）。
    ''' </summary>
    Private Sub ApplyPingResults(Results As Dictionary(Of String, ModServerPing.PingInfo))
        LastResults = Results
        Dim Index As Integer = 0
        For Each CardChild In PanServers.Children
            Dim Card = TryCast(CardChild, Border)
            If Card Is Nothing Then Continue For
            Dim List As List(Of ModServerBrowser.ServerItem) = ModServerBrowser.ServerList
            If Index >= List.Count Then Exit For
            Dim Status As TextBlock = FindStatusBlock(Card)
            If Status IsNot Nothing Then UpdateStatusText(Status, List(Index).Address)
            Index += 1
        Next
    End Sub

    Private Function FindStatusBlock(Card As Border) As TextBlock
        Try
            Dim Grid = TryCast(Card.Child, Grid)
            If Grid Is Nothing Then Return Nothing
            Dim Panel = TryCast(Grid.Children(0), StackPanel)
            If Panel Is Nothing OrElse Panel.Children.Count < 3 Then Return Nothing
            Return TryCast(Panel.Children(2), TextBlock)
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    Private Function FormatStatus(Info As ModServerPing.PingInfo) As String
        Dim Players As String
        If Info.PlayersOnline >= 0 AndAlso Info.PlayersMax > 0 Then
            Players = $"在线 {Info.PlayersOnline}/{Info.PlayersMax}"
        Else
            Players = "在线（人数未知）"
        End If
        Return $"{Players} · {Info.LatencyMs} ms · {Info.VersionName}" & If(String.IsNullOrWhiteSpace(Info.Motd), "", " · " & Info.Motd)
    End Function

    Private Sub UpdateStatusText(Status As TextBlock, Address As String)
        If LastResults IsNot Nothing AndAlso LastResults.ContainsKey(Address) Then
            Dim Info = LastResults(Address)
            If Info.Success Then
                Status.Text = FormatStatus(Info)
                Status.Foreground = New SolidColorBrush(Color.FromRgb(90, 190, 120))
            Else
                Status.Text = "离线：" & If(Info.ErrorText = "", "无响应", Info.ErrorText)
                Status.Foreground = New SolidColorBrush(Color.FromRgb(220, 110, 110))
            End If
        End If
    End Sub

    Private Sub PingOne(Item As ModServerBrowser.ServerItem, Status As TextBlock)
        Status.Text = "探测中……"
        RunInNewThread(
            Sub()
                Dim Port As Integer = 25565
                Dim Host As String = ModServerBrowser.SplitAddress(Item.Address, Port)
                Dim Info As ModServerPing.PingInfo = ModServerPing.Ping(Host, Port)
                RunInUi(
                    Sub()
                        If Info.Success Then
                            Status.Text = FormatStatus(Info)
                            Status.Foreground = New SolidColorBrush(Color.FromRgb(90, 190, 120))
                        Else
                            Status.Text = "离线：" & If(Info.ErrorText = "", "无响应", Info.ErrorText)
                            Status.Foreground = New SolidColorBrush(Color.FromRgb(220, 110, 110))
                        End If
                    End Sub)
            End Sub, "Server Ping One")
    End Sub

    Private Sub JoinServer(Item As ModServerBrowser.ServerItem)
        Dim ErrorText As String = ModServerBrowser.JoinServer(Item.Address)
        If ErrorText <> "" Then
            Hint(ErrorText, HintType.Red)
        Else
            Hint("正在启动游戏并进入 " & Item.Address, HintType.Green)
        End If
    End Sub

End Class
