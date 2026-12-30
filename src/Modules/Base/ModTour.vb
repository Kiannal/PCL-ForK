Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports System.Windows.Media.Animation
Imports System.Windows.Media.Effects
Imports System.Windows.Shapes
Imports System.Windows.Input
Imports System.Windows.Threading

''' <summary>
''' 新手教程：带高亮挖空的引导遮罩、玻璃说明卡片与分步进度。
''' 可在「工具 → 关于」中重新打开，首次进入启动器时也会自动播放。
''' </summary>
Public Module ModTour

    Private Class TourStep
        Public Title As String
        Public ContentText As String
        Public Navigate As Action
        Public GetTarget As Func(Of FrameworkElement)
    End Class

    Private Const CardWidth As Double = 408
    Private Const EdgeMargin As Double = 18
    Private Const TargetGap As Double = 24

    Private Overlay As Grid
    Private MaskPath As Path
    Private HoleStroke As Border
    Private Card As Border
    Private LabTitle As TextBlock
    Private LabContent As TextBlock
    Private LabStep As TextBlock
    Private PanDots As StackPanel
    Private Dots As New List(Of Border)
    Private BtnPrev As MyButton
    Private BtnNext As MyButton
    Private BtnClose As MyButton
    Private Steps As New List(Of TourStep)
    Private Index As Integer
    Private IsActive As Boolean
    Private PollTimer As DispatcherTimer
    Private PollTicks As Integer
    Private StableTicks As Integer
    Private LastLayoutKey As String = ""

    Public Sub Start()
        Try
            If IsActive OrElse FrmMain Is Nothing OrElse Not FrmMain.IsLoaded Then Return
            If FrmMain.PanBack Is Nothing Then Return
            BuildSteps()
            If Steps.Count = 0 Then Return
            Index = 0
            BuildOverlay()
            IsActive = True
            AddHandler FrmMain.PreviewKeyDown, AddressOf OnKeyDown
            AddHandler FrmMain.PanBack.SizeChanged, AddressOf OnSizeChanged
            ShowStep()
        Catch ex As Exception
            Logger.Error(ex, "启动新手教程失败", LogBehavior.Toast)
            Close()
        End Try
    End Sub

    Public Sub Close()
        If Not IsActive Then Return
        IsActive = False
        Try
            RemoveHandler FrmMain.PreviewKeyDown, AddressOf OnKeyDown
            RemoveHandler FrmMain.PanBack.SizeChanged, AddressOf OnSizeChanged
        Catch ex As Exception
        End Try
        StopPolling()
        Try
            If Overlay IsNot Nothing AndAlso FrmMain.PanBack.Children.Contains(Overlay) Then FrmMain.PanBack.Children.Remove(Overlay)
        Catch ex As Exception
        End Try
        Overlay = Nothing
        Dots.Clear()
    End Sub

#Region "步骤"

    Private Sub BuildSteps()
        Steps.Clear()
        Dots.Clear()

        Steps.Add(New TourStep With {
            .Title = "欢迎使用 PCL-ForK",
            .ContentText = "这是一款基于 PCL2 深度定制的 Minecraft Java 版启动器。" & vbCrLf & vbCrLf &
                           "接下来用十几步带你快速认识界面与常用功能。随时可以按 Esc 或点「跳过教程」退出，之后也能在「工具 → 关于」里重新打开这份教程。",
            .Navigate = Sub() Navigate(FormMain.PageType.Launch),
            .GetTarget = Nothing})

        Steps.Add(New TourStep With {
            .Title = "左侧图标导航",
            .ContentText = "左边悬浮的圆角栏是全局导航：启动、下载、联机、设置、工具和 AI 助手。" & vbCrLf & vbCrLf &
                           "使用正版账号登录后会多出「衣橱」；「实验」里放着截屏预览与 Mod 开发。点击图标即可切换模块，具体子功能在右侧抽屉中选择。",
            .Navigate = Sub() Navigate(FormMain.PageType.Launch),
            .GetTarget = AddressOf GetRailTarget})

        Steps.Add(New TourStep With {
            .Title = "启动游戏",
            .ContentText = "启动页中央是控制台卡片：" & vbCrLf &
                           "· 顶部可切换正版 / 离线 / LittleSkin 登录方式，并显示当前账号" & vbCrLf &
                           "· 中间显示当前游戏版本，点「切换」管理多个版本；齿轮进入版本设置" & vbCrLf &
                           "· 点击「启动游戏」开始启动，首次启动会自动补齐缺失文件" & vbCrLf & vbCrLf &
                           "启动进度与日志会显示在页面中。",
            .Navigate = Sub() Navigate(FormMain.PageType.Launch),
            .GetTarget = AddressOf GetLaunchTarget})

        Steps.Add(New TourStep With {
            .Title = "下载与资源",
            .ContentText = "「原版游戏」可以安装原版、Forge、Fabric、NeoForge 等版本，「基岩版」可以直接下载各正式版本、在任务列表中查看进度并切换启动。" & vbCrLf & vbCrLf &
                           "「社区资源」支持 Mod、整合包、皮肤库、数据包、地图、资源包、光影包，以及投影下载与 3D 预览。资源支持搜索筛选与一键安装，并会自动处理部分前置 Mod。",
            .Navigate = Sub() Navigate(FormMain.PageType.Download, FormMain.PageSubType.DownloadInstall),
            .GetTarget = AddressOf GetDrawerTarget})

        Steps.Add(New TourStep With {
            .Title = "联机",
            .ContentText = "联机页集成了陶瓦联机（EasyTier P2P 组网）：" & vbCrLf &
                           "· 创建房间：自动启动当前实例，按游戏内提示对局域网开放，把邀请码发给朋友" & vbCrLf &
                           "· 加入房间：输入朋友的邀请码即可加入，在游戏多人列表进入「陶瓦联机大厅」" & vbCrLf & vbCrLf &
                           "无需公网 IP；高级设置里还可以配置自定义节点和节点测速。",
            .Navigate = Sub() Navigate(FormMain.PageType.Link),
            .GetTarget = AddressOf GetDrawerTarget})

        Steps.Add(New TourStep With {
            .Title = "设置",
            .ContentText = "设置页分为三类：" & vbCrLf &
                           "· 启动：Java、内存、窗口尺寸、皮肤与高级参数" & vbCrLf &
                           "· 个性化：主题、液态玻璃透明度、背景图片 / 视频、模糊与背景音乐" & vbCrLf &
                           "· 其他：下载源与线程、更新、缓存、设置导入导出与问题反馈",
            .Navigate = Sub() Navigate(FormMain.PageType.Setup, FormMain.PageSubType.SetupLaunch),
            .GetTarget = AddressOf GetDrawerTarget})

        If McInstanceSelected IsNot Nothing Then
            Steps.Add(New TourStep With {
                .Title = "版本设置（进阶）",
                .ContentText = "点击启动页的齿轮可以进入版本设置，精细管理单个实例：" & vbCrLf & vbCrLf &
                               "设置与配置编辑、修改、Mod 管理、资源包 / 光影包 / 数据包、文件浏览、自动汉化、种子地图、导出以及上传 / 下载。",
                .Navigate = Sub() OpenInstanceSetup(),
                .GetTarget = AddressOf GetDrawerTarget})
        End If

        Steps.Add(New TourStep With {
            .Title = "工具页",
            .ContentText = "工具页包含：" & vbCrLf &
                           "· 帮助：常见问题与使用说明" & vbCrLf &
                           "· 关于：版本信息、鸣谢与重新打开本教程" & vbCrLf &
                           "· 百宝箱：自定义直链下载、清理垃圾、内存优化、反作弊与性能、小玩意" & vbCrLf &
                           "· 生涯统计：查看游戏时长并生成分享卡片",
            .Navigate = Sub() Navigate(FormMain.PageType.Other, FormMain.PageSubType.OtherHelp),
            .GetTarget = AddressOf GetDrawerTarget})

        Steps.Add(New TourStep With {
            .Title = "AI 助手",
            .ContentText = "AI 助手支持直接对话，也可以输入「打开皮肤库」「打开投影」「打开种子地图」「打开百宝箱」等指令快速跳转到对应功能。" & vbCrLf & vbCrLf &
                           "对话会在本次运行期间保留，点「清空」可以重新开始。",
            .Navigate = Sub() Navigate(FormMain.PageType.AI),
            .GetTarget = AddressOf GetAITarget})

        If ModCape.IsOfficialLogin() Then
            Steps.Add(New TourStep With {
                .Title = "衣橱（正版专属）",
                .ContentText = "使用正版账号登录后，左侧导航会多出「衣橱」：" & vbCrLf &
                               "· 左侧选择已拥有的披风，即可使用或卸下" & vbCrLf &
                               "· 右侧可以切换「披风 / 鞘翅」预览，拖动模型旋转查看，双击复位视角" & vbCrLf & vbCrLf &
                               "切换披风后重新进入服务器或重启游戏即可生效。",
                .Navigate = Sub() Navigate(FormMain.PageType.Wardrobe),
                .GetTarget = AddressOf GetDrawerTarget})
        End If

        Steps.Add(New TourStep With {
            .Title = "实验功能",
            .ContentText = "「实验」页放一些实验中或面向开发者的功能：" & vbCrLf &
                           "· 截屏预览：汇总所有实例的 Minecraft 截图，可在启动器内直接查看" & vbCrLf &
                           "· Mod 开发：一键生成 Forge / NeoForge / Fabric 项目模板" & vbCrLf & vbCrLf &
                           "这些功能仍在完善中，遇到问题欢迎反馈。",
            .Navigate = Sub() Navigate(FormMain.PageType.Experiment),
            .GetTarget = AddressOf GetDrawerTarget})

        Steps.Add(New TourStep With {
            .Title = "开始使用吧",
            .ContentText = "教程到这里就结束了。首次启动时的欢迎页只会出现一次，之后会直接进入启动器。" & vbCrLf & vbCrLf &
                           "这份教程可以随时在「工具 → 关于 → 新手教程」重新打开；按 Esc 也能退出。祝你游戏愉快！",
            .Navigate = Sub() Navigate(FormMain.PageType.Launch),
            .GetTarget = Nothing})
    End Sub

    Private Sub Navigate(Page As FormMain.PageType, Optional SubType As FormMain.PageSubType = FormMain.PageSubType.Default)
        Try
            FrmMain.PageChange(New FormMain.PageStackData With {.Page = Page}, SubType)
        Catch ex As Exception
            Logger.Warn(ex, "向导切换页面失败")
        End Try
    End Sub

    Private Sub OpenInstanceSetup()
        Try
            If McInstanceSelected Is Nothing Then Return
            McInstanceSelected.Load()
            PageInstanceLeft.Instance = McInstanceSelected
            FrmMain.PageChange(New FormMain.PageStackData With {.Page = FormMain.PageType.InstanceSetup}, 0)
        Catch ex As Exception
            Logger.Warn(ex, "向导打开版本设置失败")
        End Try
    End Sub

    Private Function GetRailTarget() As FrameworkElement
        Return FrmMain.PanRail
    End Function

    Private Function GetDrawerTarget() As FrameworkElement
        Return FrmMain.PanLeft
    End Function

    Private Function GetLaunchTarget() As FrameworkElement
        If FrmLaunchLeft IsNot Nothing AndAlso FrmLaunchLeft.PanCard IsNot Nothing AndAlso FrmLaunchLeft.PanCard.IsVisible Then Return FrmLaunchLeft.PanCard
        Return FrmMain.PanMainRight
    End Function

    Private Function GetAITarget() As FrameworkElement
        Return FrmMain.BtnTitleSelectAI
    End Function

#End Region

#Region "界面"

    Private Function GetBrush(Name As String, Fallback As Color) As Brush
        Dim Result As Brush = Nothing
        Try
            Result = TryCast(System.Windows.Application.Current.TryFindResource(Name), Brush)
        Catch ex As Exception
        End Try
        Return If(Result, New SolidColorBrush(Fallback))
    End Function

    Private Sub BuildOverlay()
        Overlay = New Grid With {.Background = Brushes.Transparent, .ClipToBounds = True}

        ' 拦截下层点击的透明层
        Overlay.Children.Add(New Rectangle With {.Fill = Brushes.Transparent})

        ' 暗色遮罩（挖出目标区域）
        MaskPath = New Path With {.Fill = New SolidColorBrush(Color.FromArgb(158, 8, 12, 20)), .IsHitTestVisible = False}
        Overlay.Children.Add(MaskPath)

        ' 目标区域高亮边框
        HoleStroke = New Border With {
            .BorderBrush = GetBrush("ColorBrush3", Color.FromRgb(59, 130, 246)),
            .BorderThickness = New Thickness(2),
            .CornerRadius = New CornerRadius(14),
            .IsHitTestVisible = False,
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Visibility = Visibility.Collapsed,
            .Effect = New DropShadowEffect With {.Color = Color.FromRgb(59, 130, 246), .BlurRadius = 18, .ShadowDepth = 0, .Opacity = 0.55}}
        Overlay.Children.Add(HoleStroke)

        ' 左上角 Esc 提示
        Dim EscBadge As New Border With {
            .Background = GetBrush("ColorBrush3", Color.FromRgb(59, 130, 246)),
            .CornerRadius = New CornerRadius(5),
            .Padding = New Thickness(6, 2, 6, 2),
            .VerticalAlignment = VerticalAlignment.Center}
        EscBadge.Child = New TextBlock With {
            .Text = "Esc",
            .FontSize = 10.5,
            .FontWeight = FontWeights.Bold,
            .Foreground = Brushes.White}
        Dim EscStack As New StackPanel With {.Orientation = Orientation.Horizontal, .VerticalAlignment = VerticalAlignment.Center}
        EscStack.Children.Add(EscBadge)
        EscStack.Children.Add(New TextBlock With {
            .Text = "退出教程",
            .FontSize = 12,
            .Margin = New Thickness(7, 0, 0, 0),
            .Foreground = GetBrush("ColorBrushGray2", Color.FromRgb(90, 98, 112)),
            .VerticalAlignment = VerticalAlignment.Center})
        Dim EscChip As New Border With {
            .Background = New SolidColorBrush(Color.FromArgb(246, 255, 255, 255)),
            .BorderBrush = GetBrush("ColorBrushGlassBorder", Color.FromArgb(115, 255, 255, 255)),
            .BorderThickness = New Thickness(1),
            .CornerRadius = New CornerRadius(10),
            .Padding = New Thickness(8, 6, 11, 6),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Bottom,
            .Margin = New Thickness(18, 0, 0, 18),
            .IsHitTestVisible = False,
            .Effect = New DropShadowEffect With {.BlurRadius = 14, .ShadowDepth = 3, .Direction = 270, .Color = Color.FromRgb(31, 39, 51), .Opacity = 0.12}}
        EscChip.Child = EscStack
        Overlay.Children.Add(EscChip)

        ' 说明卡片
        Card = New Border With {
            .Width = CardWidth,
            .Background = New SolidColorBrush(Color.FromArgb(250, 255, 255, 255)),
            .BorderBrush = GetBrush("ColorBrushGlassBorder", Color.FromArgb(115, 255, 255, 255)),
            .BorderThickness = New Thickness(1),
            .CornerRadius = New CornerRadius(14),
            .Padding = New Thickness(22, 18, 22, 18),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top,
            .Effect = New DropShadowEffect With {.BlurRadius = 30, .ShadowDepth = 8, .Direction = 270, .Color = Color.FromRgb(31, 39, 51), .Opacity = 0.18}}
        Dim Panel As New StackPanel
        Dim Head As New Grid
        Head.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
        Head.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Dim StepStack As New StackPanel With {.Orientation = Orientation.Horizontal, .VerticalAlignment = VerticalAlignment.Center}
        StepStack.Children.Add(New Border With {
            .Width = 3, .Height = 14, .CornerRadius = New CornerRadius(1.5),
            .Background = GetBrush("ColorBrush3", Color.FromRgb(59, 130, 246)),
            .VerticalAlignment = VerticalAlignment.Center})
        LabStep = New TextBlock With {
            .FontSize = 12,
            .Margin = New Thickness(8, 0, 0, 0),
            .VerticalAlignment = VerticalAlignment.Center,
            .Foreground = GetBrush("ColorBrushGray3", Color.FromRgb(122, 130, 142))}
        StepStack.Children.Add(LabStep)
        Grid.SetColumn(StepStack, 0)
        Head.Children.Add(StepStack)
        PanDots = New StackPanel With {
            .Orientation = Orientation.Horizontal,
            .HorizontalAlignment = HorizontalAlignment.Right,
            .VerticalAlignment = VerticalAlignment.Center}
        Grid.SetColumn(PanDots, 1)
        Head.Children.Add(PanDots)
        LabTitle = New TextBlock With {
            .FontSize = 20,
            .FontWeight = FontWeights.SemiBold,
            .Foreground = GetBrush("ColorBrush1", Color.FromRgb(31, 39, 51)),
            .Margin = New Thickness(0, 12, 0, 8)}
        LabContent = New TextBlock With {
            .FontSize = 13,
            .LineHeight = 22,
            .TextWrapping = TextWrapping.Wrap,
            .Foreground = GetBrush("ColorBrushGray2", Color.FromRgb(90, 98, 112))}
        Dim BtnBar As New Grid With {.Margin = New Thickness(0, 18, 0, 0)}
        BtnBar.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        BtnBar.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
        BtnClose = New MyButton With {.Text = "跳过教程", .Height = 32, .Padding = New Thickness(12, 0, 12, 0), .TextFontSize = 12.5, .HorizontalAlignment = HorizontalAlignment.Left}
        BtnPrev = New MyButton With {.Text = "上一步", .Height = 32, .MinWidth = 78, .Padding = New Thickness(14, 0, 14, 0), .TextFontSize = 12.5, .Margin = New Thickness(0, 0, 8, 0)}
        BtnNext = New MyButton With {.Text = "下一步", .Height = 32, .MinWidth = 92, .Padding = New Thickness(18, 0, 18, 0), .TextFontSize = 12.5, .TextFontWeight = FontWeights.SemiBold, .ColorType = MyButton.ColorState.Primary}
        AddHandler BtnPrev.Click, Sub(sender, e) MoveStep(-1)
        AddHandler BtnNext.Click, Sub(sender, e) MoveStep(1)
        AddHandler BtnClose.Click, Sub(sender, e) Close()
        Grid.SetColumn(BtnClose, 0)
        BtnBar.Children.Add(BtnClose)
        Dim RightBar As New StackPanel With {.Orientation = Orientation.Horizontal, .HorizontalAlignment = HorizontalAlignment.Right}
        RightBar.Children.Add(BtnPrev)
        RightBar.Children.Add(BtnNext)
        Grid.SetColumn(RightBar, 1)
        BtnBar.Children.Add(RightBar)
        Panel.Children.Add(Head)
        Panel.Children.Add(LabTitle)
        Panel.Children.Add(LabContent)
        Panel.Children.Add(BtnBar)
        Card.Child = Panel
        Overlay.Children.Add(Card)

        FrmMain.PanBack.Children.Add(Overlay)
        BuildDots()
    End Sub

    Private Sub BuildDots()
        If PanDots Is Nothing Then Return
        PanDots.Children.Clear()
        Dots.Clear()
        For i = 0 To Steps.Count - 1
            Dim Dot As New Border With {
                .Height = 6,
                .Width = 6,
                .CornerRadius = New CornerRadius(3),
                .Margin = New Thickness(4, 0, 0, 0),
                .VerticalAlignment = VerticalAlignment.Center}
            Dot.SetResourceReference(Border.BackgroundProperty, "ColorBrushGray5")
            PanDots.Children.Add(Dot)
            Dots.Add(Dot)
        Next
    End Sub

    Private Sub UpdateDots()
        For i = 0 To Dots.Count - 1
            Dim Dot As Border = Dots(i)
            If i = Index Then
                Dot.Width = 18
                Dot.CornerRadius = New CornerRadius(3)
                Dot.SetResourceReference(Border.BackgroundProperty, "ColorBrush3")
            Else
                Dot.Width = 6
                Dot.SetResourceReference(Border.BackgroundProperty, "ColorBrushGray5")
            End If
        Next
    End Sub

    Private Sub ShowStep()
        If Not IsActive OrElse Index < 0 OrElse Index >= Steps.Count Then Return
        Dim CurrentStep As TourStep = Steps(Index)
        LabStep.Text = $"新手教程 · {Index + 1} / {Steps.Count}"
        LabTitle.Text = CurrentStep.Title
        LabContent.Text = CurrentStep.ContentText
        BtnPrev.IsEnabled = Index > 0
        BtnNext.Text = If(Index = Steps.Count - 1, "完成", "下一步")
        BtnClose.Visibility = If(Index = Steps.Count - 1, Visibility.Collapsed, Visibility.Visible)
        UpdateDots()
        Card.BeginAnimation(UIElement.OpacityProperty, New DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) With {
            .EasingFunction = New QuadraticEase With {.EasingMode = EasingMode.EaseOut}})

        If CurrentStep.Navigate IsNot Nothing Then CurrentStep.Navigate()
        StartPolling(CurrentStep.GetTarget)
    End Sub

    Private Sub MoveStep(Delta As Integer)
        If Not IsActive Then Return
        Dim NewIndex As Integer = Index + Delta
        If NewIndex < 0 Then Return
        If NewIndex >= Steps.Count Then
            Close()
            Return
        End If
        Index = NewIndex
        ShowStep()
    End Sub

#End Region

#Region "定位"

    Private Sub StartPolling(GetTarget As Func(Of FrameworkElement))
        StopPolling()
        LastLayoutKey = ""
        StableTicks = 0
        PollTicks = 0
        If PollTimer Is Nothing Then
            PollTimer = New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(50)}
            AddHandler PollTimer.Tick, AddressOf OnPollTick
        End If
        PollTimer.Start()
        TryPositionStep(GetTarget, False)
    End Sub

    Private Sub StopPolling()
        If PollTimer IsNot Nothing Then PollTimer.Stop()
        PollTicks = 0
        StableTicks = 0
        LastLayoutKey = ""
    End Sub

    Private Sub OnPollTick(sender As Object, e As EventArgs)
        If Not IsActive OrElse Index < 0 OrElse Index >= Steps.Count Then
            StopPolling()
            Return
        End If
        PollTicks += 1
        Dim GetTarget As Func(Of FrameworkElement) = Steps(Index).GetTarget
        Dim Placed As Boolean = TryPositionStep(GetTarget, PollTicks >= 30)
        If Placed AndAlso StableTicks >= 3 Then StopPolling()
        If PollTicks >= 30 Then StopPolling()
    End Sub

    Private Function TryPositionStep(GetTarget As Func(Of FrameworkElement), AllowFallback As Boolean) As Boolean
        If Overlay Is Nothing Then Return True
        Dim Width As Double = FrmMain.PanBack.ActualWidth
        Dim Height As Double = FrmMain.PanBack.ActualHeight
        If Width <= 0 OrElse Height <= 0 Then Return False

        Dim Target As FrameworkElement = Nothing
        If GetTarget IsNot Nothing Then
            Try
                Target = GetTarget()
            Catch ex As Exception
            End Try
        End If
        Dim HasTarget As Boolean = Target IsNot Nothing AndAlso Target.IsVisible AndAlso Target.ActualWidth > 1 AndAlso Target.ActualHeight > 1

        If GetTarget IsNot Nothing AndAlso Not HasTarget Then
            If AllowFallback Then
                ApplyCenterLayout(Width, Height)
                Return True
            End If
            Return False
        End If

        Card.Measure(New Size(CardWidth, Double.PositiveInfinity))
        Dim CardHeight As Double = Math.Max(170, Card.DesiredSize.Height)

        If Not HasTarget Then
            ApplyCenterLayout(Width, Height, CardHeight)
            Return True
        End If

        Dim Bounds As Rect
        Try
            Bounds = Target.TransformToAncestor(FrmMain.PanBack).TransformBounds(New Rect(0, 0, Target.ActualWidth, Target.ActualHeight))
        Catch ex As Exception
            If AllowFallback Then ApplyCenterLayout(Width, Height, CardHeight)
            Return AllowFallback
        End Try

        Dim HoleX As Double = Math.Max(4, Bounds.X - 8)
        Dim HoleY As Double = Math.Max(4, Bounds.Y - 8)
        Dim HoleRight As Double = Math.Min(Width - 4, Bounds.Right + 8)
        Dim HoleBottom As Double = Math.Min(Height - 4, Bounds.Bottom + 8)
        Dim Hole As New Rect(HoleX, HoleY, Math.Max(4, HoleRight - HoleX), Math.Max(4, HoleBottom - HoleY))

        HoleStroke.Visibility = Visibility.Visible
        HoleStroke.Margin = New Thickness(Hole.X, Hole.Y, 0, 0)
        HoleStroke.Width = Hole.Width
        HoleStroke.Height = Hole.Height
        MaskPath.Data = New CombinedGeometry(GeometryCombineMode.Exclude,
                                             New RectangleGeometry(New Rect(0, 0, Width, Height)),
                                             New RectangleGeometry(Hole, 14, 14))

        Dim CardX As Double, CardY As Double
        Dim RightX As Double = Hole.Right + TargetGap
        Dim LeftX As Double = Hole.X - CardWidth - TargetGap
        Dim BelowY As Double = Hole.Bottom + TargetGap
        Dim AboveY As Double = Hole.Y - CardHeight - TargetGap

        If RightX + CardWidth <= Width - EdgeMargin Then
            CardX = RightX
            CardY = Hole.Y + (Hole.Height - CardHeight) / 2
        ElseIf LeftX >= EdgeMargin Then
            CardX = LeftX
            CardY = Hole.Y + (Hole.Height - CardHeight) / 2
        ElseIf BelowY + CardHeight <= Height - EdgeMargin Then
            CardY = BelowY
            CardX = Hole.X + (Hole.Width - CardWidth) / 2
        ElseIf AboveY >= EdgeMargin Then
            CardY = AboveY
            CardX = Hole.X + (Hole.Width - CardWidth) / 2
        Else
            CardX = Width - CardWidth - EdgeMargin
            CardY = Height - CardHeight - EdgeMargin
        End If

        CardX = Math.Max(EdgeMargin, Math.Min(Width - CardWidth - EdgeMargin, CardX))
        CardY = Math.Max(EdgeMargin, Math.Min(Height - CardHeight - EdgeMargin, CardY))
        If CardX < 190 Then CardY = Math.Max(CardY, 76)
        CardY = Math.Min(CardY, Height - CardHeight - EdgeMargin)
        Card.Margin = New Thickness(CardX, CardY, 0, 0)

        Dim Key As String = $"{Hole.X:0},{Hole.Y:0},{Hole.Width:0},{Hole.Height:0},{CardX:0},{CardY:0},{Width:0},{Height:0}"
        If Key = LastLayoutKey Then
            StableTicks += 1
        Else
            LastLayoutKey = Key
            StableTicks = 0
        End If
        Return True
    End Function

    Private Sub ApplyCenterLayout(Width As Double, Height As Double, Optional CardHeight As Double = -1)
        HoleStroke.Visibility = Visibility.Collapsed
        MaskPath.Data = New RectangleGeometry(New Rect(0, 0, Width, Height))
        If CardHeight < 0 Then
            Card.Measure(New Size(CardWidth, Double.PositiveInfinity))
            CardHeight = Math.Max(170, Card.DesiredSize.Height)
        End If
        Dim CardX As Double = Math.Max(EdgeMargin, (Width - CardWidth) / 2)
        Dim CardY As Double = Math.Max(EdgeMargin, (Height - CardHeight) / 2)
        Card.Margin = New Thickness(CardX, CardY, 0, 0)
        LastLayoutKey = $"center,{Width:0},{Height:0},{CardHeight:0}"
        StableTicks = 99
    End Sub

    Private Sub OnSizeChanged(sender As Object, e As SizeChangedEventArgs)
        If Not IsActive OrElse Index < 0 OrElse Index >= Steps.Count Then Return
        TryPositionStep(Steps(Index).GetTarget, False)
    End Sub

    Private Sub OnKeyDown(sender As Object, e As KeyEventArgs)
        If Not IsActive Then Return
        Select Case e.Key
            Case Key.Escape
                e.Handled = True
                Close()
            Case Key.Right, Key.Down, Key.Enter
                e.Handled = True
                MoveStep(1)
            Case Key.Left, Key.Up
                e.Handled = True
                MoveStep(-1)
        End Select
    End Sub

#End Region

End Module
