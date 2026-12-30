Imports System.Windows.Media
Imports System.Windows.Media.Animation
Imports System.Windows.Media.Imaging

''' <summary>
''' 「衣橱」页面：展示并切换正版账号拥有的披风，支持披风与鞘翅两种 3D 预览。
''' </summary>
Public Class PageWardrobe

    Private Const DefaultViewYaw As Double = 200
    Private Const DefaultViewPitch As Double = 0
    Private Capes As New List(Of CapeInfo)
    Private SelectedId As String = ""
    Private IsElytraMode As Boolean = False
    Private IsBusy As Boolean = False
    Private IsRefreshing As Boolean = False
    Private SkinLoading As Boolean = False
    Private DrawerHooked As Boolean = False

    Private SkinImage As BitmapImage = Nothing
    Private SkinSlim As Boolean = False
    Private DefaultElytraImage As BitmapImage = Nothing
    Private CapeImageCache As New Dictionary(Of String, BitmapImage)
    Private TextureDownloading As New HashSet(Of String)

    Private Dragging As Boolean = False
    Private DragX As Double = 0
    Private DragY As Double = 0

    '切换披风 / 鞘翅时的展示过渡动画
    Private PreviewScale As ScaleTransform
    Private PreviewShift As TranslateTransform
    Private PreviewSwitchToken As Integer = 0

    Public Sub New()
        InitializeComponent()
    End Sub

    Private Sub PageWardrobe_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        Try
            If FrmWardrobeLeft IsNot Nothing AndAlso Not DrawerHooked Then
                AddHandler FrmWardrobeLeft.CapeSelected, AddressOf OnDrawerCapeSelected
                DrawerHooked = True
            End If
            Dragging = False
            ModSkinPreview.Clear(ViewWardrobe)
            If Not ModCape.IsOfficialLogin() Then
                ShowNotLoggedIn()
                Return
            End If
            Capes = ModCape.GetCachedCapes()
            SelectedId = ""
            ApplyCapeList(True)
            LoadSkinAsync()
            RefreshFromServer(False)
        Catch ex As Exception
            Logger.Warn(ex, "加载衣橱页面失败")
        End Try
    End Sub

    Private Sub ShowNotLoggedIn()
        ModSkinPreview.Clear(ViewWardrobe)
        LabAccount.Text = "未登录正版账号"
        LabCapeTitle.Text = "未登录"
        LabCapeState.Text = "不可用"
        LabCapeMeta.Text = "衣橱仅向已登录正版 Minecraft 账号的玩家开放"
        LabCapeDesc.Text = "请先在启动页使用正版（微软）账号登录，登录后即可在这里更换已拥有的披风并预览鞘翅效果。"
        LabStatus.Text = ""
        BtnEquip.IsEnabled = False
        BtnUnequip.IsEnabled = False
        BtnRefresh.IsEnabled = False
        If FrmWardrobeLeft IsNot Nothing Then
            FrmWardrobeLeft.SetAccount("未登录", 0)
            FrmWardrobeLeft.SetCapes(New List(Of CapeInfo), "")
        End If
    End Sub

    Private Sub ApplyCapeList(Initialize As Boolean)
        If Not ModCape.IsOfficialLogin() Then
            ShowNotLoggedIn()
            Return
        End If
        Dim AccountName As String = ModCape.GetAccountName()
        LabAccount.Text = "正版账号 · " & If(AccountName = "", "已登录", AccountName)
        Dim ActiveCape As CapeInfo = Capes.FirstOrDefault(Function(c) c.IsActive)
        If Initialize Then
            SelectedId = If(ActiveCape IsNot Nothing, ActiveCape.Id, "")
        ElseIf SelectedId <> "" AndAlso Not Capes.Any(Function(c) c.Id = SelectedId) Then
            SelectedId = If(ActiveCape IsNot Nothing, ActiveCape.Id, "")
        End If
        If FrmWardrobeLeft IsNot Nothing Then
            FrmWardrobeLeft.SetAccount(AccountName, Capes.Count)
            FrmWardrobeLeft.SetCapes(Capes, SelectedId)
        End If
        EnsureTexturesAsync()
        UpdateDetails()
        UpdatePreview()
    End Sub

    Private Sub OnDrawerCapeSelected(CapeId As String)
        If IsBusy Then Return
        Dim NewId As String = If(CapeId, "")
        If NewId = SelectedId Then Return
        SelectedId = NewId
        If FrmWardrobeLeft IsNot Nothing Then FrmWardrobeLeft.SetCapes(Capes, SelectedId)
        UpdateDetails()
        UpdatePreview(True)
    End Sub

    Private Sub UpdateDetails()
        If Not ModCape.IsOfficialLogin() Then
            ShowNotLoggedIn()
            Return
        End If
        Dim Cape As CapeInfo = Capes.FirstOrDefault(Function(c) c.Id = SelectedId)
        Dim AnyActive As Boolean = Capes.Any(Function(c) c.IsActive)
        If Cape Is Nothing Then
            LabCapeTitle.Text = "无披风"
            LabCapeState.Text = "未装备"
            LabCapeState.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray3")
            LabCapeMeta.Text = "来源：Mojang 正版账号"
            LabCapeDesc.Text = "当前选择不佩戴披风。已经装备披风时，可以点击「卸下披风」恢复为无披风状态。"
        Else
            LabCapeTitle.Text = Cape.Name
            LabCapeState.Text = If(Cape.IsActive, "当前使用中", "未装备")
            LabCapeState.SetResourceReference(TextBlock.ForegroundProperty, If(Cape.IsActive, "ColorBrush3", "ColorBrushGray3"))
            LabCapeMeta.Text = "来源：Mojang 正版账号" & If(Cape.AliasName <> "" AndAlso Cape.AliasName <> Cape.Name, " · " & Cape.AliasName, "")
            If Cape.IsActive Then
                LabCapeDesc.Text = "这件披风正在使用中。进入服务器或重新启动游戏后即可看到效果；切换到「鞘翅」预览可以查看它装备在鞘翅上的样子。"
            Else
                LabCapeDesc.Text = "已拥有这件披风。点击「使用此披风」后，进入游戏即可看到效果；切换到「鞘翅」预览可以查看它装备在鞘翅上的样子。"
            End If
        End If
        BtnEquip.Text = If(Cape IsNot Nothing AndAlso Cape.IsActive, "正在使用", "使用此披风")
        BtnEquip.IsEnabled = Cape IsNot Nothing AndAlso Not Cape.IsActive AndAlso Not IsBusy
        BtnUnequip.IsEnabled = AnyActive AndAlso Not IsBusy
        BtnRefresh.IsEnabled = Not IsRefreshing
    End Sub

    Private Sub UpdatePreview(Optional Animate As Boolean = False)
        If Not ModCape.IsOfficialLogin() OrElse SkinImage Is Nothing Then
            StopPreviewSwitchAnimation()
            ModSkinPreview.Clear(ViewWardrobe)
            Return
        End If
        If Animate AndAlso IsLoaded Then
            PlayPreviewSwitchAnimation()
            Return
        End If
        StopPreviewSwitchAnimation()
        UpdatePreviewCore()
    End Sub

    Private Sub UpdatePreviewCore()
        If Not ModCape.IsOfficialLogin() OrElse SkinImage Is Nothing Then
            ModSkinPreview.Clear(ViewWardrobe)
            Return
        End If
        Dim Yaw As Double = DefaultViewYaw
        Dim Pitch As Double = DefaultViewPitch
        If ModSkinPreview.YawRotation IsNot Nothing Then Yaw = ModSkinPreview.YawRotation.Angle
        If ModSkinPreview.PitchRotation IsNot Nothing Then Pitch = ModSkinPreview.PitchRotation.Angle
        Dim Cape As CapeInfo = Capes.FirstOrDefault(Function(c) c.Id = SelectedId)
        Dim CapeImage As BitmapImage = Nothing
        If Cape IsNot Nothing Then
            CapeImage = GetCapeImage(Cape)
            If CapeImage Is Nothing Then EnsureTexturesAsync()
        End If
        Dim DefaultElytra As BitmapImage = Nothing
        If IsElytraMode Then DefaultElytra = GetDefaultElytraImage()
        Try
            ModSkinPreview.ShowSkin(SkinImage, SkinSlim, ViewWardrobe, CapeImage, IsElytraMode, DefaultElytra, Yaw, Pitch)
        Catch ex As Exception
            Logger.Warn(ex, "刷新衣橱预览失败")
        End Try
    End Sub

    Private Sub EnsurePreviewTransforms()
        If PreviewScale IsNot Nothing AndAlso PreviewShift IsNot Nothing Then Return
        ViewWardrobe.RenderTransformOrigin = New Point(0.5, 0.5)
        PreviewScale = New ScaleTransform(1, 1)
        PreviewShift = New TranslateTransform(0, 0)
        Dim Group As New TransformGroup
        Group.Children.Add(PreviewScale)
        Group.Children.Add(PreviewShift)
        ViewWardrobe.RenderTransform = Group
    End Sub

    Private Sub StopPreviewSwitchAnimation()
        PreviewSwitchToken += 1
        If ViewWardrobe Is Nothing Then Return
        ViewWardrobe.BeginAnimation(UIElement.OpacityProperty, Nothing)
        If PreviewScale IsNot Nothing Then
            PreviewScale.BeginAnimation(ScaleTransform.ScaleXProperty, Nothing)
            PreviewScale.BeginAnimation(ScaleTransform.ScaleYProperty, Nothing)
            PreviewScale.ScaleX = 1
            PreviewScale.ScaleY = 1
        End If
        If PreviewShift IsNot Nothing Then
            PreviewShift.BeginAnimation(TranslateTransform.YProperty, Nothing)
            PreviewShift.Y = 0
        End If
        ViewWardrobe.Opacity = 1
    End Sub

    ''' <summary>
    ''' 切换披风或预览模式时：旧模型快速缩小淡出，新模型带回弹地放大淡入。
    ''' </summary>
    Private Sub PlayPreviewSwitchAnimation()
        EnsurePreviewTransforms()
        PreviewSwitchToken += 1
        Dim Token As Integer = PreviewSwitchToken
        Dim StartOpacity As Double = ViewWardrobe.Opacity
        Dim StartScale As Double = PreviewScale.ScaleX
        Dim StartShift As Double = PreviewShift.Y
        If StartScale <= 0.01 Then StartScale = 1

        ViewWardrobe.BeginAnimation(UIElement.OpacityProperty, Nothing)
        PreviewScale.BeginAnimation(ScaleTransform.ScaleXProperty, Nothing)
        PreviewScale.BeginAnimation(ScaleTransform.ScaleYProperty, Nothing)
        PreviewShift.BeginAnimation(TranslateTransform.YProperty, Nothing)

        Dim OutTime As New Duration(TimeSpan.FromMilliseconds(85))
        Dim EaseIn As New QuadraticEase With {.EasingMode = EasingMode.EaseIn}
        Dim FadeOut As New DoubleAnimation(StartOpacity, 0, OutTime) With {.EasingFunction = EaseIn}
        Dim ScaleOut As New DoubleAnimation(StartScale, 0.92, OutTime) With {.EasingFunction = EaseIn}
        Dim ShiftOut As New DoubleAnimation(StartShift, 5, OutTime) With {.EasingFunction = EaseIn}

        AddHandler FadeOut.Completed,
            Sub(sender As Object, e As EventArgs)
                If Token <> PreviewSwitchToken OrElse Not IsLoaded Then Return
                UpdatePreviewCore()
                PreviewScale.BeginAnimation(ScaleTransform.ScaleXProperty, Nothing)
                PreviewScale.BeginAnimation(ScaleTransform.ScaleYProperty, Nothing)
                PreviewShift.BeginAnimation(TranslateTransform.YProperty, Nothing)
                PreviewScale.ScaleX = 0.92
                PreviewScale.ScaleY = 0.92
                PreviewShift.Y = 5
                ViewWardrobe.Opacity = 0

                Dim InTime As New Duration(TimeSpan.FromMilliseconds(280))
                Dim FadeIn As New DoubleAnimation(0, 1, New Duration(TimeSpan.FromMilliseconds(210))) With {
                    .EasingFunction = New QuadraticEase With {.EasingMode = EasingMode.EaseOut}}
                Dim ScaleIn As New DoubleAnimation(0.92, 1, InTime) With {
                    .EasingFunction = New BackEase With {.Amplitude = 0.14, .EasingMode = EasingMode.EaseOut}}
                Dim ShiftIn As New DoubleAnimation(5, 0, InTime) With {
                    .EasingFunction = New QuadraticEase With {.EasingMode = EasingMode.EaseOut}}
                ViewWardrobe.BeginAnimation(UIElement.OpacityProperty, FadeIn)
                PreviewScale.BeginAnimation(ScaleTransform.ScaleXProperty, ScaleIn)
                PreviewScale.BeginAnimation(ScaleTransform.ScaleYProperty, ScaleIn)
                PreviewShift.BeginAnimation(TranslateTransform.YProperty, ShiftIn)
            End Sub

        ViewWardrobe.BeginAnimation(UIElement.OpacityProperty, FadeOut)
        PreviewScale.BeginAnimation(ScaleTransform.ScaleXProperty, ScaleOut)
        PreviewScale.BeginAnimation(ScaleTransform.ScaleYProperty, ScaleOut)
        PreviewShift.BeginAnimation(TranslateTransform.YProperty, ShiftOut)
    End Sub

    Private Function LoadBitmap(FilePath As String) As BitmapImage
        Dim Image As New BitmapImage()
        Image.BeginInit()
        Image.CacheOption = BitmapCacheOption.OnLoad
        Image.UriSource = New Uri(FilePath, UriKind.Absolute)
        Image.EndInit()
        Image.Freeze()
        Return Image
    End Function

    Private Function GetCapeImage(Cape As CapeInfo) As BitmapImage
        If Cape Is Nothing Then Return Nothing
        Dim Cached As BitmapImage = Nothing
        If CapeImageCache.TryGetValue(Cape.Id, Cached) Then Return Cached
        Dim FilePath As String = ModCape.GetCachedCapeTexturePath(Cape)
        If FilePath = "" Then Return Nothing
        Try
            Dim Bmp As BitmapImage = LoadBitmap(FilePath)
            CapeImageCache(Cape.Id) = Bmp
            Return Bmp
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    Private Function GetDefaultElytraImage() As BitmapImage
        If DefaultElytraImage IsNot Nothing Then Return DefaultElytraImage
        Try
            DefaultElytraImage = LoadBitmap(PathImage & "Skins/Elytra.png")
        Catch ex As Exception
            Logger.Warn(ex, "加载原版鞘翅贴图失败")
        End Try
        Return DefaultElytraImage
    End Function

    Private Sub EnsureTexturesAsync()
        Dim Pending As New List(Of CapeInfo)
        For Each Cape As CapeInfo In Capes
            If String.IsNullOrWhiteSpace(Cape.Url) Then Continue For
            If ModCape.GetCachedCapeTexturePath(Cape) <> "" Then Continue For
            If TextureDownloading.Contains(Cape.Id) Then Continue For
            TextureDownloading.Add(Cape.Id)
            Pending.Add(Cape)
        Next
        If Pending.Count = 0 Then Return
        RunInNewThread(Sub()
                           For Each Cape As CapeInfo In Pending
                               Try
                                   ModCape.DownloadCapeTexture(Cape)
                               Catch ex As Exception
                                   Logger.Warn(ex, "下载披风贴图失败：" & Cape.Name)
                               End Try
                           Next
                           RunInUi(Sub()
                                       For Each Cape As CapeInfo In Pending
                                           TextureDownloading.Remove(Cape.Id)
                                       Next
                                       If Not ModCape.IsOfficialLogin() Then Return
                                       If FrmWardrobeLeft IsNot Nothing Then FrmWardrobeLeft.SetCapes(Capes, SelectedId)
                                       UpdatePreviewCore()
                                   End Sub)
                       End Sub, "Wardrobe Cape Textures")
    End Sub

    Private Sub LoadSkinAsync()
        If SkinLoading Then Return
        SkinLoading = True
        RunInNewThread(Sub()
                           Dim Slim As Boolean = False
                           Dim SkinPath As String = ""
                           Try
                               SkinPath = ModCape.GetOfficialSkinPath(Slim)
                           Catch ex As Exception
                               Logger.Warn(ex, "获取正版皮肤失败")
                           End Try
                           RunInUi(Sub()
                                       SkinLoading = False
                                       If SkinPath = "" Then Return
                                       Try
                                           SkinImage = LoadBitmap(SkinPath)
                                           SkinSlim = Slim
                                           UpdatePreview()
                                       Catch ex As Exception
                                           Logger.Warn(ex, "加载衣橱皮肤预览失败")
                                       End Try
                                   End Sub)
                       End Sub, "Wardrobe Skin")
    End Sub

    Private Sub RefreshFromServer(ShowSuccessHint As Boolean)
        If IsRefreshing Then Return
        If Not ModCape.IsOfficialLogin() Then
            ShowNotLoggedIn()
            If FrmMain IsNot Nothing Then FrmMain.RefreshWardrobeRailVisibility()
            Return
        End If
        IsRefreshing = True
        If ShowSuccessHint Then
            LabStatus.Text = "正在刷新披风列表……"
        End If
        BtnRefresh.IsEnabled = False
        RunInNewThread(Sub()
                           Dim NewCapes As List(Of CapeInfo) = Nothing
                           Dim Err As String = Nothing
                           Try
                               NewCapes = ModCape.FetchProfile()
                           Catch ex As Exception
                               Err = ex.Message
                           End Try
                           RunInUi(Sub()
                                       IsRefreshing = False
                                       If Not ModCape.IsOfficialLogin() Then
                                           ShowNotLoggedIn()
                                           If FrmMain IsNot Nothing Then FrmMain.RefreshWardrobeRailVisibility()
                                           Return
                                       End If
                                       If NewCapes IsNot Nothing Then
                                           Capes = NewCapes
                                           LabStatus.Text = "披风列表已更新"
                                           If ShowSuccessHint Then Hint("已刷新披风列表！", HintType.Green)
                                           ApplyCapeList(False)
                                       Else
                                           LabStatus.Text = "刷新失败：" & If(Err, "未知错误")
                                           If ShowSuccessHint Then Hint("刷新披风列表失败：" & If(Err, "未知错误"), HintType.Red)
                                           UpdateDetails()
                                       End If
                                   End Sub)
                       End Sub, "Wardrobe Refresh")
    End Sub

    Private Sub ApplyCape(CapeId As String)
        If IsBusy Then Return
        If Not ModCape.IsOfficialLogin() Then
            ShowNotLoggedIn()
            If FrmMain IsNot Nothing Then FrmMain.RefreshWardrobeRailVisibility()
            Return
        End If
        IsBusy = True
        LabStatus.Text = "正在更改披风……"
        Hint("正在更改披风……")
        UpdateDetails()
        Dim TargetId As String = If(CapeId, "")
        RunInNewThread(Sub()
                           Dim Err As String = ModCape.SetActiveCape(TargetId)
                           RunInUi(Sub()
                                       IsBusy = False
                                       If Err IsNot Nothing Then
                                           LabStatus.Text = "更改失败：" & Err
                                           Hint("更改披风失败：" & Err, HintType.Red)
                                       Else
                                           For Each Cape As CapeInfo In Capes
                                               Cape.IsActive = TargetId <> "" AndAlso Cape.Id = TargetId
                                           Next
                                           Dim ActiveCape As CapeInfo = Capes.FirstOrDefault(Function(c) c.IsActive)
                                           LabStatus.Text = If(TargetId = "", "已卸下披风", "已更换为「" & If(ActiveCape IsNot Nothing, ActiveCape.Name, "所选披风") & "」")
                                           Hint("更改披风成功！", HintType.Green)
                                           If FrmWardrobeLeft IsNot Nothing Then FrmWardrobeLeft.SetCapes(Capes, SelectedId)
                                           UpdateDetails()
                                           UpdatePreview()
                                       End If
                                       UpdateDetails()
                                   End Sub)
                       End Sub, "Wardrobe Cape Change")
    End Sub

    Private Sub BtnRefresh_Click() Handles BtnRefresh.Click
        RefreshFromServer(True)
    End Sub

    Private Sub BtnEquip_Click() Handles BtnEquip.Click
        If SelectedId = "" Then
            Hint("请先在左侧选择一件披风", HintType.Red)
            Return
        End If
        ApplyCape(SelectedId)
    End Sub

    Private Sub BtnUnequip_Click() Handles BtnUnequip.Click
        If Not Capes.Any(Function(c) c.IsActive) Then
            Hint("当前没有装备披风")
            Return
        End If
        ApplyCape("")
    End Sub

    Private Sub BtnModeCape_Click(sender As Object, e As MouseButtonEventArgs)
        SetMode(False)
    End Sub

    Private Sub BtnModeElytra_Click(sender As Object, e As MouseButtonEventArgs)
        SetMode(True)
    End Sub

    Private Sub SetMode(Elytra As Boolean)
        If IsElytraMode = Elytra Then Return
        IsElytraMode = Elytra
        ThumbMode.HorizontalAlignment = If(Elytra, HorizontalAlignment.Right, HorizontalAlignment.Left)
        If Elytra Then
            LabModeCape.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")
            LabModeElytra.Foreground = Brushes.White
        Else
            LabModeCape.Foreground = Brushes.White
            LabModeElytra.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")
        End If
        UpdatePreview(True)
    End Sub

    Private Sub ViewWardrobe_MouseLeftButtonDown(sender As Object, e As MouseButtonEventArgs)
        If e.ClickCount >= 2 Then
            Dragging = False
            ModSkinPreview.ResetRotation(DefaultViewYaw, DefaultViewPitch)
            e.Handled = True
            Return
        End If
        Dragging = True
        DragX = e.GetPosition(ViewWardrobe).X
        DragY = e.GetPosition(ViewWardrobe).Y
        ViewWardrobe.CaptureMouse()
        e.Handled = True
    End Sub

    Private Sub ViewWardrobe_MouseMove(sender As Object, e As MouseEventArgs)
        If Not Dragging Then Return
        If e.LeftButton <> MouseButtonState.Pressed Then
            EndWardrobeDrag()
            Return
        End If
        Dim NowX As Double = e.GetPosition(ViewWardrobe).X
        Dim NowY As Double = e.GetPosition(ViewWardrobe).Y
        ModSkinPreview.RotateBy(NowX - DragX, NowY - DragY)
        DragX = NowX
        DragY = NowY
        e.Handled = True
    End Sub

    Private Sub ViewWardrobe_MouseLeftButtonUp(sender As Object, e As MouseButtonEventArgs)
        If Not Dragging Then Return
        EndWardrobeDrag()
        e.Handled = True
    End Sub

    Private Sub ViewWardrobe_LostMouseCapture(sender As Object, e As MouseEventArgs)
        Dragging = False
    End Sub

    Private Sub EndWardrobeDrag()
        Dragging = False
        If ViewWardrobe.IsMouseCaptured Then ViewWardrobe.ReleaseMouseCapture()
    End Sub

End Class
