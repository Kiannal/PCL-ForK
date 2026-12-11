' 服务器管理：开服状态、在线玩家（踢出 / 设为管理员）、服务器文本文件编辑。
Public Class PageInstanceServer
    Inherits MyPageRight

    Private CurrentPath As String = ""
    Private EditingPath As String = ""

    Private Sub PageInstanceServer_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        AddHandler BtnServerRefresh.Click, Sub(Snd As Object, Ev As MouseButtonEventArgs) RefreshAll()
        AddHandler BtnServerStart.Click, Sub(Snd As Object, Ev As MouseButtonEventArgs) DoServerAction("start")
        AddHandler BtnServerStop.Click, Sub(Snd As Object, Ev As MouseButtonEventArgs) DoServerAction("stop")
        AddHandler BtnServerRestart.Click, Sub(Snd As Object, Ev As MouseButtonEventArgs) DoServerAction("restart")
        AddHandler BtnServerJoin.Click, Sub(Snd As Object, Ev As MouseButtonEventArgs) JoinServer()
        AddHandler BtnServerCopy.Click, Sub(Snd As Object, Ev As MouseButtonEventArgs) CopyAddress()
        AddHandler BtnFileRoot.Click, Sub(Snd As Object, Ev As MouseButtonEventArgs) LoadFiles("")
        AddHandler BtnFileUp.Click, Sub(Snd As Object, Ev As MouseButtonEventArgs) LoadFiles(ParentPath(CurrentPath))
        AddHandler BtnFileSave.Click, Sub(Snd As Object, Ev As MouseButtonEventArgs) SaveFile()
        AddHandler BtnFileReload.Click, Sub(Snd As Object, Ev As MouseButtonEventArgs) OpenFile(EditingPath)
        RefreshAll()
    End Sub

    Public Sub RefreshAll()
        RefreshStatus()
        RefreshPlayers()
        LoadFiles(CurrentPath)
    End Sub

    Private Sub RefreshStatus()
        LabServerState.Text = "正在读取服务器状态……"
        RunInNewThread(
            Sub()
                Dim State As ModSelfServer.ServerState = ModSelfServer.QueryStatus()
                RunInUi(
                    Sub()
                        If State.Ok Then
                            LabServerState.Text = If(State.Running, "运行中", "已停止") & "　" & State.Address
                            LabServerDetail.Text = $"systemd 状态：{State.StateText}"
                        Else
                            LabServerState.Text = If(State.Message = "", "读取状态失败", State.Message)
                            LabServerDetail.Text = ""
                        End If
                    End Sub)
            End Sub, "InstanceServer Status")
    End Sub

    Private Sub RefreshPlayers()
        PanPlayers.Children.Clear()
        RunInNewThread(
            Sub()
                Dim Info As ModSelfServer.PlayerInfo = ModSelfServer.GetPlayers()
                RunInUi(Sub() RenderPlayers(Info))
            End Sub, "InstanceServer Players")
    End Sub

    Private Sub RenderPlayers(Info As ModSelfServer.PlayerInfo)
        PanPlayers.Children.Clear()
        If Not Info.Ok Then
            PanPlayers.Children.Add(MakeHint(If(Info.Message = "", "读取玩家失败", Info.Message)))
            Return
        End If
        LabPlayersHint.Text = $"在线 {Info.Online}/{Info.Max}　管理员 {Info.Ops.Count} 人"
        If Not Info.Names.Any() Then
            PanPlayers.Children.Add(MakeHint("现在没有玩家在线。"))
            Return
        End If
        For Each PlayerName In Info.Names
            PanPlayers.Children.Add(MakePlayerRow(PlayerName, Info.Ops.Contains(PlayerName, StringComparer.OrdinalIgnoreCase)))
        Next
    End Sub

    Private Function MakePlayerRow(PlayerName As String, IsOp As Boolean) As Border
        Dim Card As New Border With {
            .CornerRadius = New CornerRadius(8),
            .Background = ThemeSurfaceBrush(),
            .Margin = New Thickness(0, 0, 0, 8),
            .Padding = New Thickness(12, 8, 12, 8)}
        Dim Grid As New Grid
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
        Dim Title As New TextBlock With {.Text = PlayerName & If(IsOp, "（管理员）", ""), .FontSize = 13, .VerticalAlignment = VerticalAlignment.Center}
        Title.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
        Grid.Children.Add(Title)
        Dim Bar As New StackPanel With {.Orientation = Orientation.Horizontal}
        Dim BtnKick As New MyButton With {.Text = "踢出", .Height = 28, .MinWidth = 64, .Padding = New Thickness(12, 0, 12, 0)}
        Dim BtnOp As New MyButton With {.Text = If(IsOp, "取消管理员", "设为管理员"), .Height = 28, .MinWidth = 100, .Padding = New Thickness(12, 0, 12, 0), .Margin = New Thickness(8, 0, 0, 0), .ColorType = MyButton.ColorState.Highlight}
        AddHandler BtnKick.Click, Sub(Snd, Ev) RunAdminCommand("kick", PlayerName, "已踢出 " & PlayerName)
        AddHandler BtnOp.Click, Sub(Snd, Ev) RunAdminCommand(If(IsOp, "deop", "op"), PlayerName, If(IsOp, "已取消 " & PlayerName & " 的管理员权限", "已把 " & PlayerName & " 设为管理员"))
        Bar.Children.Add(BtnKick)
        Bar.Children.Add(BtnOp)
        Grid.SetColumn(Bar, 1)
        Grid.Children.Add(Bar)
        Card.Child = Grid
        Return Card
    End Function

    Private Sub RunAdminCommand(Command As String, PlayerName As String, SuccessText As String)
        RunInNewThread(
            Sub()
                Dim ErrorText As String = ModSelfServer.RunCommand(Command, PlayerName)
                RunInUi(
                    Sub()
                        If ErrorText = "" Then
                            Hint(SuccessText, HintType.Green)
                        Else
                            Hint(ErrorText, HintType.Red)
                        End If
                    End Sub)
                RefreshPlayers()
            End Sub, "InstanceServer Command")
    End Sub

    Private Sub DoServerAction(Action As String)
        LabServerState.Text = If(Action = "stop", "正在关闭服务器……", "正在启动服务器……")
        RunInNewThread(
            Sub()
                Dim State As ModSelfServer.ServerState
                Select Case Action
                    Case "start" : State = ModSelfServer.StartServer()
                    Case "stop" : State = ModSelfServer.StopServer()
                    Case Else : State = ModSelfServer.RestartServer()
                End Select
                RunInUi(
                    Sub()
                        Hint(If(State.Message = "", If(State.Ok, "操作完成", "操作失败"), State.Message), If(State.Ok, HintType.Green, HintType.Red))
                        RefreshStatus()
                        RefreshPlayers()
                    End Sub)
            End Sub, "InstanceServer Action")
    End Sub

    Private Sub JoinServer()
        Dim ErrorText As String = ModServerBrowser.JoinServer(ModSelfServer.ServerAddress)
        If ErrorText <> "" Then
            Hint(ErrorText, HintType.Red)
        Else
            Hint("正在启动游戏并进入 " & ModSelfServer.ServerAddress, HintType.Green)
        End If
    End Sub

    Private Sub CopyAddress()
        Try
            Clipboard.SetText(ModSelfServer.ServerAddress)
            Hint("已复制：" & ModSelfServer.ServerAddress, HintType.Green)
        Catch ex As Exception
            Hint("复制失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    Private Sub LoadFiles(RelativePath As String)
        CurrentPath = If(RelativePath, "")
        LabFilePath.Text = "/" & CurrentPath
        PanFiles.Children.Clear()
        RunInNewThread(
            Sub()
                Dim Items As List(Of ModSelfServer.FileItem) = ModSelfServer.ListFiles(CurrentPath)
                RunInUi(
                    Sub()
                        PanFiles.Children.Clear()
                        If Not Items.Any() Then
                            PanFiles.Children.Add(MakeHint("这个目录是空的，或者读取失败了。"))
                            Return
                        End If
                        For Each Item In Items
                            PanFiles.Children.Add(MakeFileRow(Item))
                        Next
                    End Sub)
            End Sub, "InstanceServer Files")
    End Sub

    Private Function MakeFileRow(Item As ModSelfServer.FileItem) As Border
        Dim Card As New Border With {
            .CornerRadius = New CornerRadius(6),
            .Background = ThemeSurfaceBrush(),
            .Margin = New Thickness(0, 0, 0, 6),
            .Padding = New Thickness(10, 6, 10, 6)}
        Dim Grid As New Grid
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
        Dim Info As New TextBlock With {
            .Text = If(Item.IsFolder, "[目录] ", "") & Item.Name & If(Item.IsFolder, "", $"　{FormatSize(Item.Size)}"),
            .FontSize = 12, .VerticalAlignment = VerticalAlignment.Center, .TextTrimming = TextTrimming.CharacterEllipsis}
        Info.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
        Grid.Children.Add(Info)
        If Item.IsFolder Then
            Dim BtnEnter As New MyButton With {.Text = "进入", .Height = 26, .MinWidth = 64, .Padding = New Thickness(10, 0, 10, 0)}
            AddHandler BtnEnter.Click, Sub(S, E) LoadFiles(JoinPath(CurrentPath, Item.Name))
            Grid.SetColumn(BtnEnter, 1)
            Grid.Children.Add(BtnEnter)
        ElseIf Item.Editable Then
            Dim BtnEdit As New MyButton With {.Text = "编辑", .Height = 26, .MinWidth = 64, .Padding = New Thickness(10, 0, 10, 0)}
            AddHandler BtnEdit.Click, Sub(S, E) OpenFile(JoinPath(CurrentPath, Item.Name))
            Grid.SetColumn(BtnEdit, 1)
            Grid.Children.Add(BtnEdit)
        End If
        Card.Child = Grid
        Return Card
    End Function

    Private Sub OpenFile(RelativePath As String)
        If String.IsNullOrWhiteSpace(RelativePath) Then Return
        TextFileContent.IsEnabled = False
        TextFileContent.Text = "正在读取……"
        RunInNewThread(
            Sub()
                Dim Content As String = ModSelfServer.ReadFile(RelativePath)
                RunInUi(
                    Sub()
                        EditingPath = RelativePath
                        LabEditPath.Text = "/" & RelativePath
                        TextFileContent.Text = Content
                        TextFileContent.IsEnabled = True
                        BtnFileSave.IsEnabled = True
                        BtnFileReload.IsEnabled = True
                    End Sub)
            End Sub, "InstanceServer Read")
    End Sub

    Private Sub SaveFile()
        If String.IsNullOrWhiteSpace(EditingPath) Then Return
        Dim Content As String = TextFileContent.Text
        RunInNewThread(
            Sub()
                Dim ErrorText As String = ModSelfServer.WriteFile(EditingPath, Content)
                RunInUi(
                    Sub()
                        If ErrorText = "" Then
                            Hint("已保存 /" & EditingPath, HintType.Green)
                        Else
                            Hint(ErrorText, HintType.Red)
                        End If
                    End Sub)
            End Sub, "InstanceServer Write")
    End Sub

    Private Shared Function JoinPath(Base As String, Name As String) As String
        If String.IsNullOrWhiteSpace(Base) Then Return Name
        Return Base.TrimEnd("/"c) & "/" & Name
    End Function

    Private Shared Function ParentPath(Path As String) As String
        If String.IsNullOrWhiteSpace(Path) Then Return ""
        Dim Index As Integer = Path.TrimEnd("/"c).LastIndexOf("/"c)
        If Index <= 0 Then Return ""
        Return Path.Substring(0, Index)
    End Function

    Private Shared Function FormatSize(Bytes As Long) As String
        If Bytes < 1024 Then Return Bytes & " B"
        If Bytes < 1024 * 1024 Then Return $"{Bytes / 1024.0:0.0} KB"
        Return $"{Bytes / 1048576.0:0.0} MB"
    End Function

    Private Function MakeHint(Text As String) As TextBlock
        Dim Block As New TextBlock With {
            .Text = Text, .FontSize = 12, .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(2, 6, 2, 0)}
        Block.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")
        Return Block
    End Function

End Class
