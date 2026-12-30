Public Class PageOtherLitematic

    Public Sub New()
        InitializeComponent()
        AddHandler BtnChoose.Click, Sub(sender, e) ChooseFile()
        AddHandler BtnOpen3D.Click, Sub(sender, e) FrmMain.PageChange(FormMain.PageType.Download, FormMain.PageSubType.DownloadLitematic3D)
    End Sub

    Private Sub BtnLibFold_Click(sender As Object, e As EventArgs) Handles BtnLibFold.Click
        If PanLibraryScroller.Visibility = Visibility.Visible Then
            PanLibraryScroller.Visibility = Visibility.Collapsed
            BtnLibFold.Text = "展开"
        Else
            PanLibraryScroller.Visibility = Visibility.Visible
            BtnLibFold.Text = "折叠"
        End If
    End Sub

    Private Sub PageOtherLitematic_Enter() Handles Me.PageEnter
        Try
            If PanLibraryScroller IsNot Nothing Then PanLibraryScroller.ScrollToHome()
        Catch ex As Exception
        End Try
    End Sub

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
            If PanLibrary.Children.Count = 0 Then BuildBuiltinLibrary()
            PanLibraryScroller.ScrollToHome()
        Catch ex As Exception
            Logger.Warn(ex, "初始化投影下载页失败")
        End Try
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
        LabLibStatus.Text = $"内置投影 {ModLitematicCatalog.Items.Count} 个"
    End Sub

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

End Class
