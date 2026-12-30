Imports System.Windows.Media
Imports System.Windows.Media.Imaging
Imports System.Windows.Shapes

''' <summary>
''' 「衣橱」页面左侧抽屉：展示正版账号与已拥有的披风列表。
''' </summary>
Public Class PageWardrobeLeft

    Public Event CapeSelected(CapeId As String)

    Public Sub SetAccount(AccountName As String, CapeCount As Integer)
        LabDrawerAccount.Text = If(String.IsNullOrWhiteSpace(AccountName), "正版账号", AccountName)
        LabDrawerCount.Text = CapeCount & " 件披风"
    End Sub

    Public Sub SetCapes(Capes As List(Of CapeInfo), SelectedId As String)
        PanCapeList.Children.Clear()
        AddRow("", "无披风", "不使用披风", False, SelectedId = "", Cape:=Nothing)
        If Capes IsNot Nothing Then
            For Each Cape As CapeInfo In Capes
                AddRow(Cape.Id, Cape.Name, If(Cape.IsActive, "当前使用中", "已拥有"), Cape.IsActive, SelectedId = Cape.Id, Cape)
            Next
        End If
        LabDrawerEmpty.Visibility = If(Capes IsNot Nothing AndAlso Capes.Count > 0, Visibility.Collapsed, Visibility.Visible)
        LabDrawerCount.Text = If(Capes Is Nothing, 0, Capes.Count) & " 件披风"
    End Sub

    Private Sub AddRow(CapeId As String, Title As String, SubTitle As String, Active As Boolean, Selected As Boolean, Cape As CapeInfo)
        Dim Row As New Border With {
            .CornerRadius = New CornerRadius(9),
            .Padding = New Thickness(7, 4, 7, 4),
            .Margin = New Thickness(0, 0, 0, 4),
            .Cursor = Cursors.Hand,
            .BorderThickness = New Thickness(If(Selected, 1.5, 1))
        }
        Row.SetResourceReference(Border.BackgroundProperty, If(Selected, "ColorBrush8", "ColorBrushTransparent"))
        Row.SetResourceReference(Border.BorderBrushProperty, If(Selected, "ColorBrush3", "ColorBrushGray6"))
        Dim Layout As New Grid
        Layout.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(31)})
        Layout.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Layout.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

        Dim ThumbHost As New Border With {
            .Width = 24, .Height = 32,
            .CornerRadius = New CornerRadius(5),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Center
        }
        ThumbHost.SetResourceReference(Border.BackgroundProperty, "ColorBrush7")
        Dim ThumbImage As Image = If(Cape IsNot Nothing, CreateCapeThumb(Cape), Nothing)
        If ThumbImage IsNot Nothing Then
            ThumbHost.Background = Brushes.Transparent
            ThumbHost.Child = ThumbImage
        Else
            Dim Placeholder As New TextBlock With {
                .Text = If(Cape Is Nothing, "无", "披风"),
                .FontSize = If(Cape Is Nothing, 12, 10),
                .HorizontalAlignment = HorizontalAlignment.Center,
                .VerticalAlignment = VerticalAlignment.Center
            }
            Placeholder.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray3")
            ThumbHost.Child = Placeholder
        End If
        Layout.Children.Add(ThumbHost)

        Dim Texts As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center, .Margin = New Thickness(0, 0, 4, 0)}
        Dim NameLabel As New TextBlock With {
            .Text = Title, .FontSize = 12.5, .FontWeight = FontWeights.SemiBold,
            .TextTrimming = TextTrimming.CharacterEllipsis
        }
        NameLabel.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
        Texts.Children.Add(NameLabel)
        Dim SubLabel As New TextBlock With {
            .Text = SubTitle, .FontSize = 10.5, .Margin = New Thickness(0, 2, 0, 0),
            .TextTrimming = TextTrimming.CharacterEllipsis
        }
        SubLabel.SetResourceReference(TextBlock.ForegroundProperty, If(Active, "ColorBrush3", "ColorBrushGray3"))
        Texts.Children.Add(SubLabel)
        Grid.SetColumn(Texts, 1)
        Layout.Children.Add(Texts)

        If Active Then
            Dim Dot As New Ellipse With {
                .Width = 7, .Height = 7, .VerticalAlignment = VerticalAlignment.Center,
                .HorizontalAlignment = HorizontalAlignment.Right
            }
            Dot.SetResourceReference(Shapes.Shape.FillProperty, "ColorBrush3")
            Grid.SetColumn(Dot, 2)
            Layout.Children.Add(Dot)
        End If

        Row.Child = Layout
        Dim CurrentId As String = CapeId
        AddHandler Row.MouseLeftButtonUp, Sub()
                                              RaiseEvent CapeSelected(CurrentId)
                                          End Sub
        PanCapeList.Children.Add(Row)
    End Sub

    Private Function CreateCapeThumb(Cape As CapeInfo) As Image
        Try
            Dim FilePath As String = ModCape.GetCachedCapeTexturePath(Cape)
            If FilePath = "" Then Return Nothing
            Dim Bmp As New BitmapImage()
            Bmp.BeginInit()
            Bmp.CacheOption = BitmapCacheOption.OnLoad
            Bmp.UriSource = New Uri(FilePath, UriKind.Absolute)
            Bmp.EndInit()
            Bmp.Freeze()
            Dim W As Integer = If(Bmp.PixelWidth > 0, Bmp.PixelWidth, 64)
            Dim H As Integer = If(Bmp.PixelHeight > 0, Bmp.PixelHeight, 32)
            Dim Sx As Double = W / 64.0
            Dim Sy As Double = H / 32.0
            Dim Rect As New Int32Rect(CInt(Math.Round(1 * Sx)), CInt(Math.Round(1 * Sy)),
                                      Math.Max(1, CInt(Math.Round(10 * Sx))), Math.Max(1, CInt(Math.Round(16 * Sy))))
            If Rect.X + Rect.Width > W OrElse Rect.Y + Rect.Height > H Then Return Nothing
            Dim Crop As New CroppedBitmap(Bmp, Rect)
            Crop.Freeze()
            Dim Img As New Image With {.Width = 24, .Height = 32, .Stretch = Stretch.Uniform, .Source = Crop}
            RenderOptions.SetBitmapScalingMode(Img, BitmapScalingMode.NearestNeighbor)
            Return Img
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

End Class
