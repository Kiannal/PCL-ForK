Public Class PageOtherLitematic

    Private OnlineMode As Boolean = False
    Private IsFetchingOnline As Boolean = False
    Private ReadOnly FilteredOnline As New List(Of OnlineLitematicItem)
    Private Const MaxDisplayedOnline As Integer = 120

    Public Sub New()
        InitializeComponent()
        AddHandler BtnChoose.Click, Sub(sender, e) ChooseFile()
        AddHandler BtnOpen3D.Click, Sub(sender, e) FrmMain.PageChange(FormMain.PageType.Experiment, FormMain.PageSubType.OtherLitematic3D)
    End Sub
    Private Sub BtnLibFold_Click(sender As Object, e As EventArgs) Handles BtnLibFold.Click
        If PanLibraryBody.Visibility = Visibility.Visible Then
            PanLibraryBody.Visibility = Visibility.Collapsed
            BtnLibFold.Text = "展开"
        Else
            PanLibraryBody.Visibility = Visibility.Visible
            BtnLibFold.Text = "折叠"
        End If
    End Sub

    Private Sub PageOtherLitematic_Enter() Handles Me.PageEnter
        Try
            If PanLibraryScroller IsNot Nothing Then PanLibraryScroller.ScrollToHome()
        Catch ex As Exception
        End Try
    End Sub

    ''' <summary>
    ''' 选择本地投影后在 3D 预览页打开。
    ''' </summary>
    Private Sub ChooseFile()
        Try
            Dim Files As List(Of String) = Dialogs.SelectFile("选择投影文件", False, filter:={({"litematic", "litematic.gz"}, "Litematica 投影")})
            If Files Is Nothing OrElse Files.Count = 0 Then Return
            PageOtherLitematic3D.OpenWith(Files(0))
        Catch ex As Exception
            Logger.Warn(ex, "选择投影文件失败")
        End Try
    End Sub
    Private Sub PageOtherLitematic_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        Try
            If PanLibrary.Children.Count = 0 Then
                If ModLitematicOnline.HasLoaded Then
                    OnlineMode = True
                    ApplyOnlineFilter()
                Else
                    BuildBuiltinLibrary()
                    StartFetchOnline()
                End If
            End If
            PanLibraryScroller.ScrollToHome()
        Catch ex As Exception
            Logger.Warn(ex, "初始化投影下载页失败")
        End Try
    End Sub

    Private Sub StartFetchOnline()
        If IsFetchingOnline Then Return
        IsFetchingOnline = True
        LabLibStatus.Text = "正在从 GitHub 获取在线投影列表……"
        RunInNewThread(
            Sub()
                Dim Success As Boolean = ModLitematicOnline.Fetch()
                RunInUi(
                    Sub()
                        IsFetchingOnline = False
                        If Success Then
                            OnlineMode = True
                            ApplyOnlineFilter()
                        Else
                            OnlineMode = False
                            BuildBuiltinLibrary()
                            LabLibStatus.Text = "在线列表获取失败，显示内置投影：" & ModLitematicOnline.LastError
                        End If
                    End Sub)
            End Sub, "LitematicOnlineFetch")
    End Sub

    Private Sub BuildLibraryRows()
        PanLibrary.Children.Clear()
        If OnlineMode Then ApplyOnlineFilter() Else BuildBuiltinLibrary()
    End Sub

    Private Sub ApplyOnlineFilter()
        If Not OnlineMode Then Return
        Dim Keyword As String = If(TextLibSearch.Text, "").Trim()
        Dim SortTag As String = "name"
        Dim SortItem As MyComboBoxItem = TryCast(ComboLibSort.SelectedItem, MyComboBoxItem)
        If SortItem IsNot Nothing AndAlso SortItem.Tag IsNot Nothing Then SortTag = SortItem.Tag.ToString()
        FilteredOnline.Clear()
        For Each Item In ModLitematicOnline.Items
            If Keyword <> "" AndAlso Not ModLitematicZh.Matches(Keyword, Item.Name, Item.Path, Item.RepoDisplay) Then Continue For
            FilteredOnline.Add(Item)
        Next
        Select Case SortTag
            Case "size" : FilteredOnline.Sort(Function(a, b) b.Size.CompareTo(a.Size))
            Case "repo" : FilteredOnline.Sort(Function(a, b) String.Compare(a.RepoDisplay & a.Name, b.RepoDisplay & b.Name, StringComparison.OrdinalIgnoreCase))
            Case Else : FilteredOnline.Sort(Function(a, b) String.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase))
        End Select
        PanLibrary.Children.Clear()
        Dim ShowCount As Integer = Math.Min(FilteredOnline.Count, MaxDisplayedOnline)
        For i = 0 To ShowCount - 1
            Dim Item = FilteredOnline(i)
            Dim CurrentItem = Item
            Dim TagText As String = String.Join(" · ", ModLitematicZh.Tags(Item.Name, Item.Path))
            Dim MetaText As String = $"{Item.FileName} · {Item.RepoDisplay} · {ModLitematicOnline.FormatSize(Item.Size)}"
            If TagText <> "" Then MetaText = TagText & "　" & MetaText
            PanLibrary.Children.Add(CreateRow(ModLitematicZh.DisplayName(Item.Name, Item.Path), MetaText,
                Sub() DownloadOnlineItem(CurrentItem),
                Sub() OpenOnlineItem(CurrentItem)))
        Next
        LabLibStatus.Text = $"在线投影 {FilteredOnline.Count} 个" & If(FilteredOnline.Count > MaxDisplayedOnline, $"（显示前 {MaxDisplayedOnline} 个）", "") & " · 来自对象存储 · 支持中文搜索"
    End Sub

    Private Sub BuildBuiltinLibrary()
        PanLibrary.Children.Clear()
        For Each Item As LitematicCatalogItem In ModLitematicCatalog.Items
            Dim CurrentItem As LitematicCatalogItem = Item
            PanLibrary.Children.Add(CreateRow(Item.DisplayName,
                String.Join(" · ", New String() {Item.Author, Item.SizeText, Item.Description}.Where(Function(T) Not String.IsNullOrWhiteSpace(T))),
                Sub() DownloadCatalogItem(CurrentItem),
                Sub() OpenCatalogItem(CurrentItem)))
        Next
        If LabLibStatus IsNot Nothing AndAlso String.IsNullOrEmpty(LabLibStatus.Text) Then LabLibStatus.Text = "内置投影"
    End Sub

    ''' <summary>
    ''' 投影库的一行：名称、中文标签与来源信息，右侧下载与打开。
    ''' </summary>
    Private Function CreateRow(TitleText As String, SubText As String, DownloadAction As Action, OpenAction As Action) As Border
        Dim Row As New Border With {
            .Height = 58,
            .CornerRadius = New CornerRadius(8),
            .Background = ThemeSurfaceBrush(),
            .Margin = New Thickness(0, 0, 0, 6),
            .Padding = New Thickness(12, 6, 10, 6)}
        Dim Grid As New Grid
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
        Dim InfoPanel As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center}
        Dim Title As New TextBlock With {.Text = TitleText, .FontSize = 13.5, .FontWeight = FontWeights.Bold, .TextTrimming = TextTrimming.CharacterEllipsis}
        Title.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
        Dim SubLine As New TextBlock With {.Text = SubText, .FontSize = 11, .Margin = New Thickness(0, 3, 0, 0), .TextTrimming = TextTrimming.CharacterEllipsis}
        SubLine.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")
        InfoPanel.Children.Add(Title)
        InfoPanel.Children.Add(SubLine)
        Grid.Children.Add(InfoPanel)

        Dim BtnBar As New StackPanel With {.Orientation = Orientation.Horizontal, .VerticalAlignment = VerticalAlignment.Center}
        Dim BtnDownload As New MyButton With {.Text = "下载", .Height = 28, .MinWidth = 64, .Padding = New Thickness(12, 0, 12, 0), .Margin = New Thickness(8, 0, 0, 0)}
        Dim BtnOpen As New MyButton With {.Text = "打开", .Height = 28, .MinWidth = 64, .Padding = New Thickness(12, 0, 12, 0), .Margin = New Thickness(8, 0, 0, 0), .ColorType = MyButton.ColorState.Highlight}
        AddHandler BtnDownload.Click, Sub(sender, e) DownloadAction()
        AddHandler BtnOpen.Click, Sub(sender, e) OpenAction()
        BtnBar.Children.Add(BtnDownload)
        BtnBar.Children.Add(BtnOpen)
        Grid.SetColumn(BtnBar, 1)
        Grid.Children.Add(BtnBar)
        Row.Child = Grid
        Return Row
    End Function

    Private Sub DownloadOnlineItem(Item As OnlineLitematicItem)
        RunInNewThread(
            Sub()
                Try
                    Dim Target As String = ModLitematicOnline.Download(Item)
                    RunInUi(Sub() Hint("已下载：" & Target, HintType.Green))
                Catch ex As Exception
                    RunInUi(Sub() Hint("下载失败：" & ex.Message, HintType.Red))
                    Logger.Warn(ex, "下载在线投影失败")
                End Try
            End Sub, "LitematicOnlineDownload")
    End Sub

    Private Sub OpenOnlineItem(Item As OnlineLitematicItem)
        RunInNewThread(
            Sub()
                Try
                    Dim Target As String = ModLitematicOnline.Download(Item, IO.Path.Combine(PathTemp, "Litematic"))
                    RunInUi(Sub() PageOtherLitematic3D.OpenWith(Target))
                Catch ex As Exception
                    RunInUi(Sub() Hint("下载失败：" & ex.Message, HintType.Red))
                    Logger.Warn(ex, "打开在线投影失败")
                End Try
            End Sub, "LitematicOnlineOpen")
    End Sub

    Private Sub DownloadCatalogItem(Item As LitematicCatalogItem)
        Try
            Dim Target As String = ModLitematicCatalog.Export(Item)
            Hint("已下载：" & Target, HintType.Green)
        Catch ex As Exception
            Hint("下载失败：" & ex.Message, HintType.Red)
            Logger.Warn(ex, "下载内置投影失败")
        End Try
    End Sub

    Private Sub OpenCatalogItem(Item As LitematicCatalogItem)
        Try
            Dim Target As String = ModLitematicCatalog.ExportToTemp(Item)
            PageOtherLitematic3D.OpenWith(Target)
        Catch ex As Exception
            Hint("下载失败：" & ex.Message, HintType.Red)
            Logger.Warn(ex, "打开内置投影失败")
        End Try
    End Sub

    Private Sub BtnLibRefresh_Click(sender As Object, e As EventArgs) Handles BtnLibRefresh.Click
        ModLitematicOnline.HasLoaded = False
        StartFetchOnline()
    End Sub

    Private Sub BtnLibSearch_Click(sender As Object, e As EventArgs) Handles BtnLibSearch.Click
        If OnlineMode Then
            ApplyOnlineFilter()
        Else
            StartFetchOnline()
        End If
    End Sub

    Private Sub TextLibSearch_TextChanged(sender As Object, e As TextChangedEventArgs) Handles TextLibSearch.TextChanged
        If OnlineMode Then ApplyOnlineFilter()
    End Sub

    Private Sub ComboLibSort_SelectionChanged(sender As Object, e As SelectionChangedEventArgs) Handles ComboLibSort.SelectionChanged
        If OnlineMode Then ApplyOnlineFilter()
    End Sub

End Class
