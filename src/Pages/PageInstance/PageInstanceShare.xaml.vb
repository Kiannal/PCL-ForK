' 实例远程分享：把当前实例整理成清单并生成邀请链接，也可以凭邀请码在本地重建。
Public Class PageInstanceShare
    Inherits MyPageRight

    Private CurrentPack As ModInstanceShare.PackManifest = Nothing

    Private Sub PageInstanceShare_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        Static Reloaded As Boolean = False
        If Reloaded Then Return
        Reloaded = True
        AddHandler BtnCreate.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) CreateShare()
        AddHandler BtnCopy.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs)
                                      Try
                                          Clipboard.SetText(TextLink.Text)
                                          LabState.Text = "链接已复制到剪贴板"
                                      Catch ex As Exception
                                          Logger.Warn(ex, "复制链接失败")
                                          LabState.Text = "复制失败，请手动选中文本复制"
                                      End Try
                                  End Sub
        AddHandler BtnFetch.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) FetchShare()
        ComboExpire.SelectedIndex = 1
        RefreshPack()
    End Sub

    ''' <summary>
    ''' 后台整理当前实例的清单并展示。
    ''' </summary>
    Private Sub RefreshPack()
        Try
            PanPack.Children.Clear()
            PanResult.Visibility = Visibility.Collapsed
            If PageInstanceLeft.Instance Is Nothing Then
                LabState.Text = "没有选择版本"
                Return
            End If
            LabState.Text = "正在整理实例内容……"
            Dim Instance As McInstance = PageInstanceLeft.Instance
            RunInNewThread(
                Sub()
                    Dim Pack As ModInstanceShare.PackManifest = ModInstanceShare.BuildPack(Instance)
                    RunInUi(
                        Sub()
                            CurrentPack = Pack
                            ShowPack(Pack)
                        End Sub)
                End Sub, "Instance Share Build")
        Catch ex As Exception
            Logger.Warn(ex, "整理分享清单失败")
            LabState.Text = "整理失败：" & ex.Message
        End Try
    End Sub

    Private Sub ShowPack(Pack As ModInstanceShare.PackManifest)
        PanPack.Children.Clear()
        Dim Downloadable As Integer = Pack.Mods.Where(Function(F) F.Url <> "").Count()
        AddLine("实例名称", Pack.Name)
        AddLine("Minecraft", Pack.Minecraft)
        AddLine("加载器", Pack.Loader & If(Pack.LoaderVersion = "", "", " " & Pack.LoaderVersion))
        AddLine("Mod", $"{Pack.Mods.Count} 个，其中 {Downloadable} 个可直接从公开源下载")
        AddLine("资源包", Pack.ResourcePacks.Count.ToString() & " 个")
        AddLine("光影包", Pack.ShaderPacks.Count.ToString() & " 个")
        If Downloadable < Pack.Mods.Count Then
            AddLine("提示", $"有 {Pack.Mods.Count - Downloadable} 个 Mod 查不到公开地址，接收方需要自行补齐")
        End If
        LabState.Text = "实例内容已整理完成，可以生成邀请链接"
    End Sub

    Private Sub AddLine(Left As String, Right As String)
        Dim Grid As New Grid With {.Margin = New Thickness(0, 3, 0, 3)}
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(120)})
        Grid.ColumnDefinitions.Add(New ColumnDefinition)
        Dim LabLeft As New TextBlock With {
            .Text = Left, .FontSize = 13,
            .Foreground = TryCast(Application.Current.Resources("ColorBrushGray2"), Brush)}
        Grid.Children.Add(LabLeft)
        Dim LabRight As New TextBlock With {
            .Text = If(Right, ""), .FontSize = 13, .TextWrapping = TextWrapping.Wrap,
            .Foreground = TryCast(Application.Current.Resources("ColorBrush1"), Brush)}
        Grid.SetColumn(LabRight, 1)
        Grid.Children.Add(LabRight)
        PanPack.Children.Add(Grid)
    End Sub

    ''' <summary>
    ''' 上传清单并生成邀请链接。
    ''' </summary>
    Private Sub CreateShare()
        Try
            If CurrentPack Is Nothing Then
                LabState.Text = "请先等待实例内容整理完成"
                Return
            End If
            If CurrentPack.Mods.Count = 0 AndAlso CurrentPack.ResourcePacks.Count = 0 AndAlso CurrentPack.ShaderPacks.Count = 0 Then
                LabState.Text = "这个实例里没有可分享的 Mod 或资源包"
                Return
            End If
            Dim Options As New ModInstanceShare.ShareOptions
            Dim Item = TryCast(ComboExpire.SelectedItem, MyComboBoxItem)
            If Item IsNot Nothing Then Integer.TryParse(Item.Tag.ToString(), Options.ExpireDays)
            Options.Writable = CheckWritable.Checked

            BtnCreate.IsEnabled = False
            LabState.Text = "正在上传邀请……"
            Dim Pack As ModInstanceShare.PackManifest = CurrentPack
            RunInNewThread(
                Sub()
                    Dim Result As ModInstanceShare.ShareResult = ModInstanceShare.CreateShare(Pack, Options)
                    RunInUi(
                        Sub()
                            BtnCreate.IsEnabled = True
                            If Result.Success Then
                                TextLink.Text = Result.Url
                                PanResult.Visibility = Visibility.Visible
                                LabState.Text = "邀请已生成，有效期 " & If(Options.ExpireDays = 0, "永久", Options.ExpireDays & " 天") &
                                    If(Options.Writable, "，对方可以修改", "，对方只读")
                            Else
                                PanResult.Visibility = Visibility.Collapsed
                                LabState.Text = "生成失败：" & Result.Message
                            End If
                        End Sub)
                End Sub, "Instance Share Upload")
        Catch ex As Exception
            Logger.Warn(ex, "生成邀请失败")
            BtnCreate.IsEnabled = True
            LabState.Text = "生成失败：" & ex.Message
        End Try
    End Sub

    ''' <summary>
    ''' 读取邀请码对应的清单，并把能下载的部分建到本地。
    ''' </summary>
    Private Sub FetchShare()
        Try
            Dim Code As String = ModInstanceShare.NormalizeCode(TextCode.Text)
            If Code = "" Then
                LabState.Text = "请先填写邀请码"
                Return
            End If
            BtnFetch.IsEnabled = False
            LabState.Text = "正在读取邀请……"
            RunInNewThread(
                Sub()
                    Dim Writable As Boolean = False
                    Dim ExpireAt As Date = Date.MinValue
                    Dim Pack As ModInstanceShare.PackManifest = ModInstanceShare.FetchShare(Code, Writable, ExpireAt)
                    RunInUi(
                        Sub()
                            BtnFetch.IsEnabled = True
                            If Pack Is Nothing Then
                                LabState.Text = "邀请无效或已过期"
                                Return
                            End If
                            RestorePack(Pack, Writable, ExpireAt)
                        End Sub)
                End Sub, "Instance Share Fetch")
        Catch ex As Exception
            Logger.Warn(ex, "读取邀请失败")
            BtnFetch.IsEnabled = True
            LabState.Text = "读取失败：" & ex.Message
        End Try
    End Sub

    Private Sub RestorePack(Pack As ModInstanceShare.PackManifest, Writable As Boolean, ExpireAt As Date)
        Try
            Dim TargetName As String = Pack.Name
            If String.IsNullOrWhiteSpace(TargetName) Then TargetName = "分享实例"
            TargetName = TargetName.Trim()
            If DirectoryUtils.Exists(McFolderSelected & "versions\" & TargetName & "\") Then
                TargetName = TargetName & " - " & Date.Now.ToString("MMddHHmm")
            End If
            Dim Missing As New List(Of String)
            Dim Loader As LoaderCombo(Of String) = ModInstanceShare.RestorePack(Pack, TargetName, Missing)
            Dim Summary As String = $"邀请来自 {Pack.Name}（MC {Pack.Minecraft}）" &
                If(Writable, "，可编辑", "，只读") &
                If(ExpireAt = Date.MinValue, "", $"，{ExpireAt.ToLocalTime():yyyy-MM-dd} 过期")
            If Loader Is Nothing Then
                LabState.Text = Summary & vbCrLf &
                    $"清单里没有可直接下载的文件，{Missing.Count} 个 Mod 需要手动补齐"
                Return
            End If
            Loader.Start()
            LoaderTaskbarAdd(Loader)
            FrmMain.BtnExtraDownload.ShowRefresh()
            FrmMain.BtnExtraDownload.Ribble()
            LabState.Text = Summary & vbCrLf &
                $"正在把 Mod 下载到实例「{TargetName}」，另有 {Missing.Count} 个需自行补齐" & vbCrLf &
                "游戏本体与加载器请到下载页安装同一个版本"
        Catch ex As Exception
            Logger.Warn(ex, "重建分享实例失败")
            LabState.Text = "重建失败：" & ex.Message
        End Try
    End Sub

End Class