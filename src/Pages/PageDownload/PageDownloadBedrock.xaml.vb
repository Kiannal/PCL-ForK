Imports System.Diagnostics
Imports System.Globalization
Imports System.IO
Imports System.Text
Imports System.Threading
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media
Imports System.Windows.Shapes

Public Class PageDownloadBedrock

    Private Const StoreUri As String = "ms-windows-store://pdp/?ProductId=9NXP44L49SHJ"
    Private Const StoreWebUrl As String = "https://www.xbox.com/zh-cn/games/store/minecraft-java-bedrock-edition-for-pc/9nxp44l49shj"
    Private Const OfficialDownloadUrl As String = "https://www.minecraft.net/zh-hans/download"
    Private Const AndroidUrl As String = "https://play.google.com/store/apps/details?id=com.mojang.minecraftpe"
    Private Const IosUrl As String = "https://apps.apple.com/app/minecraft/id479516143"
    Private Const BdsUrl As String = "https://www.minecraft.net/zh-hans/download/server/bedrock"

    Private _Installed As New ModBedrock.BedrockPackageInfo
    Private _Versions As New List(Of ModBedrock.BedrockVersionInfo)
    Private _LocalVersions As New List(Of ModBedrock.BedrockLocalVersion)
    Private _SelectedVersion As ModBedrock.BedrockVersionInfo
    Private _Busy As Boolean = False
    Private _BusyKind As String = ""
    Private _OperationMode As String = ""
    Private _StoreProcess As Process
    Private _CancelFile As String = ""
    Private _OpResult As String = ""
    Private _OpError As String = ""
    Private _QueryToken As Integer = 0
    Private _VersionToken As Integer = 0
    Private _VersionsLoading As Boolean = False
    Private ReadOnly _LocalRowButtons As New List(Of MyButton)

    Private Sub PageDownloadBedrock_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        PanDetailBack.Visibility = Visibility.Collapsed
        PanBack.Visibility = Visibility.Visible
        BtnDetailAction.Show = False
        PanBack.ScrollToHome()
        RefreshDeviceStatus()
        RefreshStatus()
        LoadVersionList(False)
    End Sub

#Region "版本列表"

    Private Shared Function KeyOfVersion(V As ModBedrock.BedrockVersionInfo) As String
        Return V.RawId & "|" & V.BuildType
    End Function

    Private Shared Function DateShort(Value As String) As String
        If String.IsNullOrWhiteSpace(Value) Then Return ""
        Dim T As String = Value.Trim()
        If T.Length >= 10 Then Return T.Substring(0, 10)
        Return T
    End Function

    Private Shared Function DateDisplay(Value As String, Optional WithTime As Boolean = False) As String
        If String.IsNullOrWhiteSpace(Value) Then Return "未知"
        Dim D As DateTime
        If DateTime.TryParse(Value, CultureInfo.InvariantCulture, DateTimeStyles.None, D) OrElse DateTime.TryParse(Value, D) Then
            If WithTime AndAlso Value.Contains("T") Then Return D.ToString("yyyy'/'MM'/'dd HH':'mm")
            Return D.ToString("yyyy'/'MM'/'dd")
        End If
        Return DateShort(Value)
    End Function

    Private Sub LoadVersionList(Force As Boolean)
        If _VersionsLoading Then Return
        _VersionsLoading = True
        _VersionToken += 1
        Dim Token As Integer = _VersionToken
        UpdateBusyButtons()
        RunInNewThread(Sub()
                           Dim List As List(Of ModBedrock.BedrockVersionInfo) = Nothing
                           Dim ErrMsg As String = Nothing
                           Try
                               List = ModBedrock.FetchVersionList(Force)
                           Catch ex As Exception
                               ErrMsg = ex.Message
                           End Try
                           RunInUi(Sub()
                                       If Token <> _VersionToken Then Return
                                       _VersionsLoading = False
                                       If List IsNot Nothing AndAlso List.Count > 0 Then
                                           _Versions = List
                                           BuildVersionCards()
                                       ElseIf ErrMsg IsNot Nothing Then
                                           BuildVersionErrorCard(ErrMsg)
                                       End If
                                       UpdateBusyButtons()
                                       If ErrMsg IsNot Nothing AndAlso _Versions.Count > 0 Then
                                           Hint("刷新基岩版版本列表失败：" & ErrMsg, HintType.Red)
                                       End If
                                   End Sub)
                       End Sub, "Bedrock Version List Load")
    End Sub

    Private Sub BuildVersionErrorCard(Message As String)
        PanVersionCards.Children.Clear()
        Dim Card As New MyCard With {.Title = "最新版本", .Margin = New Thickness(0, 15, 0, 15)}
        Dim Stack As New StackPanel With {.Margin = New Thickness(20, 44, 18, 14)}
        Dim Lab As New TextBlock With {
            .Text = "加载基岩版版本列表失败：" & Message,
            .FontSize = 12.5,
            .TextWrapping = TextWrapping.Wrap,
            .LineHeight = 19
        }
        Lab.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushRedDark")
        Stack.Children.Add(Lab)
        Dim Btn As New MyButton With {
            .Text = "重新加载",
            .Height = 32,
            .Padding = New Thickness(12, 0, 12, 0),
            .Margin = New Thickness(0, 10, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left
        }
        AddHandler Btn.Click, Sub(s, e) LoadVersionList(True)
        Stack.Children.Add(Btn)
        Card.Children.Add(Stack)
        PanVersionCards.Children.Add(Card)
    End Sub

    Private Sub BuildVersionCards()
        PanVersionCards.Children.Clear()
        If _Versions.Count = 0 Then Return

        Dim LatestGdk As ModBedrock.BedrockVersionInfo = _Versions.FirstOrDefault(Function(V) V.BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase))
        Dim LatestUwp As ModBedrock.BedrockVersionInfo = _Versions.FirstOrDefault(Function(V) V.BuildType.Equals("UWP", StringComparison.OrdinalIgnoreCase))
        Dim Pinned As New List(Of ModBedrock.BedrockVersionInfo)
        Dim PinnedLore As New Dictionary(Of String, String)
        If LatestGdk IsNot Nothing Then
            Pinned.Add(LatestGdk)
            PinnedLore(KeyOfVersion(LatestGdk)) = "最新正式版，发布于 " & DateDisplay(LatestGdk.ReleaseDate, True)
        End If
        If LatestUwp IsNot Nothing AndAlso (LatestGdk Is Nothing OrElse KeyOfVersion(LatestUwp) <> KeyOfVersion(LatestGdk)) Then
            Pinned.Add(LatestUwp)
            PinnedLore(KeyOfVersion(LatestUwp)) = "最新经典版（UWP），发布于 " & DateDisplay(LatestUwp.ReleaseDate, True)
        End If

        If Pinned.Count > 0 Then
            Dim CardInfo As New MyCard With {.Title = "最新版本", .Margin = New Thickness(0, 15, 0, 15)}
            Dim PanInfo As New StackPanel With {
                .Margin = New Thickness(20, MyCard.SwapedHeight, 18, 0),
                .VerticalAlignment = VerticalAlignment.Top,
                .RenderTransform = New TranslateTransform(0, 0)
            }
            CardInfo.Children.Add(PanInfo)
            CardInfo.SwapControl = PanInfo
            CardInfo.SetContentBuilder(Pinned,
                Function(V) CreateBedrockListItem(V, AddressOf VersionSelected, PinnedLore(KeyOfVersion(V))))
            CardInfo.BuildContent()
            PanVersionCards.Children.Add(CardInfo)
        End If

        Dim Groups As New List(Of Tuple(Of String, List(Of ModBedrock.BedrockVersionInfo)))
        Groups.Add(Tuple.Create("正式版", _Versions.Where(Function(V) V.BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase)).ToList()))
        Groups.Add(Tuple.Create("经典版", _Versions.Where(Function(V) V.BuildType.Equals("UWP", StringComparison.OrdinalIgnoreCase)).ToList()))
        For Each Group As Tuple(Of String, List(Of ModBedrock.BedrockVersionInfo)) In Groups
            If Group.Item2.Count = 0 Then Continue For
            Dim Card As New MyCard With {.Title = Group.Item1, .Margin = New Thickness(0, 0, 0, 15)}
            Dim Stack As New StackPanel With {
                .Margin = New Thickness(20, MyCard.SwapedHeight, 18, 0),
                .VerticalAlignment = VerticalAlignment.Top,
                .RenderTransform = New TranslateTransform(0, 0)
            }
            Card.Children.Add(Stack)
            Card.SwapControl = Stack
            Card.SetContentBuilder(Group.Item2, Function(V) CreateBedrockListItem(V, AddressOf VersionSelected, ""))
            Card.IsSwapped = True
            PanVersionCards.Children.Add(Card)
        Next
    End Sub

    Private Function CreateBedrockListItem(V As ModBedrock.BedrockVersionInfo, OnClick As MyListItem.ClickEventHandler, LoreOverride As String) As MyVirtualizingElement(Of MyListItem)
        Return New MyVirtualizingElement(Of MyListItem)(
            Function()
                Dim Item As New MyListItem With {
                    .Logo = PathImage & "Blocks/Grass.png",
                    .SnapsToDevicePixels = True,
                    .Title = V.Version,
                    .Height = 42,
                    .Type = MyListItem.CheckType.Clickable,
                    .Tag = V
                }
                If String.IsNullOrWhiteSpace(LoreOverride) Then
                    Item.Info = DateDisplay(V.ReleaseDate) & " · " & If(V.BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase), "GDK 安装包", "UWP 安装包")
                Else
                    Item.Info = LoreOverride
                End If
                AddHandler Item.Click, OnClick
                Return Item
            End Function) With {.Height = 42}
    End Function

    Private Sub VersionSelected(sender As MyListItem, e As MouseButtonEventArgs)
        If _Busy Then Return
        Dim V As ModBedrock.BedrockVersionInfo = TryCast(sender.Tag, ModBedrock.BedrockVersionInfo)
        If V Is Nothing Then Return
        _SelectedVersion = V
        PanBack.Visibility = Visibility.Collapsed
        PanDetailBack.Visibility = Visibility.Visible
        PanDetailBack.ScrollToHome()
        BtnDetailAction.Show = True
        UpdateDetailView()
    End Sub

    Private Sub BtnDetailBack_Click(sender As Object, e As EventArgs) Handles BtnDetailBack.Click
        If _Busy Then Return
        ShowListView()
    End Sub

    Private Function FindLocal(V As ModBedrock.BedrockVersionInfo) As ModBedrock.BedrockLocalVersion
        If V Is Nothing Then Return Nothing
        Return _LocalVersions.FirstOrDefault(Function(L) L.RawId = V.RawId AndAlso L.BuildType = V.BuildType)
    End Function

    Private Sub UpdateDetailView()
        If PanDetailBack.Visibility <> Visibility.Visible Then Return
        Dim V As ModBedrock.BedrockVersionInfo = _SelectedVersion
        If V Is Nothing Then Return
        Dim IsGdk As Boolean = V.BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase)
        Dim Local As ModBedrock.BedrockLocalVersion = FindLocal(V)
        Dim IsDownloading As Boolean = Local Is Nothing AndAlso IsVersionDownloading(V)
        LabDetailTitle.Text = "Minecraft 基岩版"
        LabDetailSubtitle.Text = "版本 " & V.Version & " · " & If(IsGdk, "GDK 新式安装包", "UWP 经典安装包")
        LabDetailVersion.Text = "Minecraft 基岩版 " & V.Version
        LabDetailType.Text = If(IsGdk, "正式版 · GDK 新式安装包", "正式版 · UWP 经典安装包")
        LabDetailDate.Text = DateDisplay(V.ReleaseDate)
        If Local IsNot Nothing Then
            If Local.Active Then
                LabDetailBadge.Text = "当前已激活"
                LabDetailLocal.Text = "已下载并处于激活状态"
                LabDetailDesc.Text = "该版本已下载到本地，并且是当前系统正在使用的 Minecraft 基岩版，可直接启动游戏。"
                BtnDetailAction.Text = "启动游戏"
            Else
                LabDetailBadge.Text = "已下载"
                LabDetailLocal.Text = "已下载到本地，尚未激活"
                LabDetailDesc.Text = "该版本已下载到本地，点击下方按钮可将其切换为当前使用的版本并启动游戏。"
                BtnDetailAction.Text = "切换并启动"
            End If
            LabDetailSize.Text = If(Local.SizeBytes > 0, FormatBytes(CULng(Local.SizeBytes)), "未知")
            LabDetailPath.Text = If(String.IsNullOrWhiteSpace(Local.FolderPath), ModBedrock.GetVersionsRoot(), Local.FolderPath)
        ElseIf IsDownloading Then
            LabDetailBadge.Text = "下载中"
            LabDetailLocal.Text = "正在后台下载，可在任务管理中查看进度"
            LabDetailDesc.Text = "该版本的下载任务已加入下载列表，可在右上角的下载任务管理中查看进度或取消下载；下载完成后会自动出现在本地版本列表中。"
            LabDetailSize.Text = "约 1～2 GB（以实际下载为准）"
            LabDetailPath.Text = ModBedrock.GetVersionsRoot()
            BtnDetailAction.Text = "正在下载……"
        Else
            LabDetailBadge.Text = "未下载"
            LabDetailLocal.Text = "尚未下载"
            LabDetailDesc.Text = If(IsGdk,
                "GDK 新式安装包会下载到启动器本地版本目录，安装与切换时由系统安装并需要管理员（UAC）确认。",
                "UWP 经典安装包下载并解压到启动器本地版本目录，切换时通过开发人员模式注册，支持多版本之间快速切换。")
            LabDetailSize.Text = "约 1～2 GB（以实际下载为准）"
            LabDetailPath.Text = ModBedrock.GetVersionsRoot()
            BtnDetailAction.Text = "开始下载"
        End If
        BtnDetailAction.IsEnabled = Not _Busy AndAlso Not IsDownloading
        BtnDetailBack.IsEnabled = Not _Busy
    End Sub

#End Region

#Region "安装状态与本地版本列表"

    Public Sub RefreshStatus()
        _QueryToken += 1
        Dim Token As Integer = _QueryToken
        LabInstallStateTitle.Text = "正在检测……"
        LabInstallStateBadge.Text = "检测中"
        RunInNewThread(Sub()
                           Dim Info As ModBedrock.BedrockPackageInfo = ModBedrock.GetInstalled()
                           Dim Locals As List(Of ModBedrock.BedrockLocalVersion) = ModBedrock.GetLocalVersions(Info)
                           RunInUi(Sub()
                                       If Token <> _QueryToken Then Return
                                       ApplyInstallInfo(Info)
                                       ApplyLocalVersions(Locals)
                                   End Sub)
                       End Sub, "Bedrock Query Status")
    End Sub

    Private Sub ApplyInstallInfo(Info As ModBedrock.BedrockPackageInfo)
        _Installed = If(Info, New ModBedrock.BedrockPackageInfo)
        If _Installed.Installed Then
            LabInstallStateTitle.Text = "已安装 Minecraft 基岩版"
            LabInstallStateBadge.Text = If(_Installed.IsLocal, "本地版本", "已安装")
            If _Installed.IsLocal Then
                LabInstallDetail.Text = "版本 " & If(String.IsNullOrWhiteSpace(_Installed.Version), "未知", _Installed.Version) & " · 本地下载版本（由启动器管理）"
                LabInstallMeta.Text = "版本目录：" & ModBedrock.GetVersionsRoot()
            Else
                LabInstallDetail.Text = "版本 " & If(String.IsNullOrWhiteSpace(_Installed.Version), "未知", _Installed.Version) & " · 已通过 Microsoft Store 官方通道安装"
                LabInstallMeta.Text = "官方下载大小约 2.0 GB · 需要 Windows 10（18362 及以上）或 Windows 11 的 64 位系统"
            End If
            BtnInstall.Visibility = Visibility.Collapsed
            BtnLaunch.Visibility = Visibility.Visible
            BtnUpdate.Visibility = If(_Installed.IsLocal, Visibility.Collapsed, Visibility.Visible)
            BtnDataFolder.Visibility = Visibility.Visible
            BtnUninstall.Visibility = If(_Installed.IsLocal, Visibility.Collapsed, Visibility.Visible)
        Else
            LabInstallStateTitle.Text = "未安装 Minecraft 基岩版"
            LabInstallStateBadge.Text = "未安装"
            LabInstallDetail.Text = "点击版本列表中的任意版本即可下载并切换启动，也可以点击右侧按钮通过 Microsoft Store 官方通道安装最新版。"
            LabInstallMeta.Text = "本地下载的版本会显示在下方列表 · 无需预先安装商店版本"
            BtnInstall.Visibility = Visibility.Visible
            BtnLaunch.Visibility = Visibility.Collapsed
            BtnUpdate.Visibility = Visibility.Collapsed
            BtnDataFolder.Visibility = Visibility.Collapsed
            BtnUninstall.Visibility = Visibility.Collapsed
        End If
        UpdateBusyButtons()
    End Sub

    Private Sub RefreshDeviceStatus()
        Try
            Dim V As Version = Environment.OSVersion.Version
            Dim Is64 As Boolean = Environment.Is64BitOperatingSystem
            Dim IsWin11 As Boolean = V.Major >= 10 AndAlso V.Build >= 22000
            Dim IsWin10 As Boolean = V.Major = 10 AndAlso V.Build >= 18362
            Dim OsName As String = If(IsWin11, "Windows 11", If(V.Major = 10, "Windows 10", "Windows " & V.Major & "." & V.Minor))
            If (IsWin11 OrElse IsWin10) AndAlso Is64 Then
                LabDeviceStatus.Text = $"当前设备：{OsName} 64 位 · 满足基岩版系统要求"
                DotDevice.SetResourceReference(Shape.FillProperty, "ColorBrush3")
                LabDeviceStatus.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")
            Else
                Dim Reason As String = If(Is64, "不满足系统版本", "非 64 位")
                LabDeviceStatus.Text = $"当前设备：{OsName}（{Reason}）· 可能无法安装 Windows 版基岩版"
                DotDevice.SetResourceReference(Shape.FillProperty, "ColorBrushRedLight")
                LabDeviceStatus.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushRedDark")
            End If
        Catch ex As Exception
            LabDeviceStatus.Text = "当前设备：无法检测系统信息"
            Logger.Warn(ex, "检测基岩版系统要求失败")
        End Try
    End Sub

    Private Sub UpdateBusyButtons()
        Dim Enable As Boolean = Not _Busy
        BtnInstall.IsEnabled = Enable
        BtnLaunch.IsEnabled = Enable
        BtnUpdate.IsEnabled = Enable
        BtnUninstall.IsEnabled = Enable
        BtnRefresh.IsEnabled = Enable
        BtnRefreshVersions.IsEnabled = Enable AndAlso Not _VersionsLoading
        BtnDataFolder.IsEnabled = Enable
        BtnStore.IsEnabled = Enable
        BtnDetailBack.IsEnabled = Enable
        BtnDetailAction.IsEnabled = Enable AndAlso _SelectedVersion IsNot Nothing
        For Each Btn As MyButton In _LocalRowButtons
            Btn.IsEnabled = Enable
        Next
    End Sub

    Private Sub ApplyLocalVersions(List As List(Of ModBedrock.BedrockLocalVersion))
        _LocalVersions = If(List, New List(Of ModBedrock.BedrockLocalVersion))
        _LocalRowButtons.Clear()
        PanLocalVersions.Children.Clear()
        LabLocalEmpty.Visibility = If(_LocalVersions.Count = 0, Visibility.Visible, Visibility.Collapsed)
        For Each Local As ModBedrock.BedrockLocalVersion In _LocalVersions
            Dim Item As ModBedrock.BedrockLocalVersion = Local
            PanLocalVersions.Children.Add(CreateLocalVersionRow(Item))
        Next
        UpdateDetailView()
    End Sub

    Private Function CreateLocalVersionRow(Local As ModBedrock.BedrockLocalVersion) As Border
        Dim Row As New Border With {
            .CornerRadius = New CornerRadius(10),
            .Padding = New Thickness(12, 9, 12, 9),
            .Margin = New Thickness(0, 0, 0, 8),
            .Background = New SolidColorBrush(Color.FromArgb(10, 22, 119, 255)),
            .BorderThickness = New Thickness(1)
        }
        Row.SetResourceReference(Border.BorderBrushProperty, "ColorBrushGlassBorder")

        Dim Grid As New Grid
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

        Dim Left As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center, .Margin = New Thickness(0, 0, 10, 0)}
        Dim TitlePanel As New StackPanel With {.Orientation = Orientation.Horizontal}
        Dim LabTitle As New TextBlock With {
            .Text = "Minecraft 基岩版 " & Local.Version,
            .FontSize = 13.5,
            .FontWeight = FontWeights.SemiBold,
            .VerticalAlignment = VerticalAlignment.Center
        }
        LabTitle.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
        TitlePanel.Children.Add(LabTitle)
        If Local.Active Then
            Dim Badge As New Border With {
                .CornerRadius = New CornerRadius(7),
                .Background = New SolidColorBrush(Color.FromArgb(22, 22, 119, 255)),
                .Padding = New Thickness(7, 2, 7, 2),
                .Margin = New Thickness(8, 0, 0, 0),
                .VerticalAlignment = VerticalAlignment.Center
            }
            Dim BadgeText As New TextBlock With {.Text = "当前已激活", .FontSize = 10.5}
            BadgeText.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush3")
            Badge.Child = BadgeText
            TitlePanel.Children.Add(Badge)
        End If
        Left.Children.Add(TitlePanel)

        Dim Details As New List(Of String)
        Details.Add(If(Local.BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase), "GDK 安装包", "UWP 安装包"))
        If DateShort(Local.ReleaseDate) <> "" Then Details.Add("发布于 " & DateShort(Local.ReleaseDate))
        If Local.SizeBytes > 0 Then Details.Add(FormatBytes(CULng(Local.SizeBytes)))
        Details.Add("本地版本")
        Dim LabSub As New TextBlock With {
            .Text = String.Join(" · ", Details),
            .FontSize = 11.5,
            .Margin = New Thickness(0, 5, 0, 0),
            .TextWrapping = TextWrapping.Wrap
        }
        LabSub.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray2")
        Left.Children.Add(LabSub)
        Grid.Children.Add(Left)

        Dim Right As New StackPanel With {.Orientation = Orientation.Horizontal, .VerticalAlignment = VerticalAlignment.Center}
        Grid.SetColumn(Right, 1)
        Dim BtnStart As New MyButton With {
            .Text = If(Local.Active, "启动游戏", "切换并启动"),
            .Height = 30,
            .MinWidth = 96,
            .Padding = New Thickness(12, 0, 12, 0),
            .ColorType = If(Local.Active, MyButton.ColorState.Highlight, MyButton.ColorState.Normal),
            .VerticalAlignment = VerticalAlignment.Center
        }
        AddHandler BtnStart.Click, Sub(s, e) StartLocalVersion(Local)
        Dim BtnDelete As New MyButton With {
            .Text = "删除",
            .Height = 30,
            .MinWidth = 66,
            .Padding = New Thickness(10, 0, 10, 0),
            .Margin = New Thickness(8, 0, 0, 0),
            .VerticalAlignment = VerticalAlignment.Center
        }
        AddHandler BtnDelete.Click, Sub(s, e) ConfirmRemoveLocalVersion(Local)
        Right.Children.Add(BtnStart)
        Right.Children.Add(BtnDelete)
        Grid.Children.Add(Right)
        _LocalRowButtons.Add(BtnStart)
        _LocalRowButtons.Add(BtnDelete)
        Row.Child = Grid
        Return Row
    End Function

#End Region

#Region "版本下载与切换"

    Private Shared Function DownloadLoaderName(V As ModBedrock.BedrockVersionInfo) As String
        Return "基岩版 " & V.Version & " 下载"
    End Function

    Private Function IsVersionDownloading(V As ModBedrock.BedrockVersionInfo) As Boolean
        If V Is Nothing Then Return False
        Dim LoaderName As String = DownloadLoaderName(V)
        Return LoaderTaskbar.Any(Function(L) L.Name = LoaderName AndAlso (L.State = LoadState.Loading OrElse L.State = LoadState.Waiting))
    End Function

    Private Sub ShowListView()
        PanDetailBack.Visibility = Visibility.Collapsed
        PanBack.Visibility = Visibility.Visible
        PanBack.ScrollToHome()
        BtnDetailAction.Show = False
        UpdateBusyButtons()
    End Sub

    Private Sub StartVersionDownload(Ver As ModBedrock.BedrockVersionInfo)
        If _Busy OrElse Ver Is Nothing Then Return
        If FindLocal(Ver) IsNot Nothing Then Return
        If IsVersionDownloading(Ver) Then
            Hint("Minecraft 基岩版 " & Ver.Version & " 已在下载任务列表中，可点击右上角下载图标查看进度", HintType.Blue)
            Return
        End If
        Dim IsGdk As Boolean = Ver.BuildType.Equals("GDK", StringComparison.OrdinalIgnoreCase)
        Dim DownloadPath As String = ModBedrock.GetDownloadCachePath(Ver)

        Dim ResolveTask As New LoaderTask(Of Object, List(Of NetFile))("解析 Minecraft 基岩版 " & Ver.Version & " 安装包地址",
            Sub(T)
                Dim Token As CancellationToken = T.CreateCancellationToken()
                ModBedrock.CleanupDownloadCache(Ver)
                If Token.IsCancellationRequested Then Throw New OperationCanceledException(Token)
                Dim Url As String = ModBedrock.GetDownloadUrl(Ver)
                If Token.IsCancellationRequested Then Throw New OperationCanceledException(Token)
                If IO.File.Exists(DownloadPath) Then IO.File.Delete(DownloadPath)
                T.Output = New List(Of NetFile) From {
                    New NetFile({Url}, DownloadPath, New FileChecker With {.MinSize = 1024 * 1024}, True)
                }
            End Sub) With {.Show = False, .ProgressWeight = 1}

        Dim DownloadTask As New LoaderDownload("下载 Minecraft 基岩版 " & Ver.Version & " 安装包", New List(Of NetFile)) With {.ProgressWeight = 85}

        Dim ExtractTask As New LoaderTask(Of Object, Object)(
            If(IsGdk, "整理 Minecraft 基岩版 " & Ver.Version & " 安装包", "解压 Minecraft 基岩版 " & Ver.Version & " 安装包"),
            Sub(T)
                Dim Token As CancellationToken = T.CreateCancellationToken()
                Dim Progress As New ModBedrock.BedrockProgressDelegate(Sub(Stage As String, Pct As Double, Detail As String)
                                                                         Try
                                                                             T.Progress = Math.Max(0, Math.Min(1, Pct / 100.0))
                                                                         Catch
                                                                         End Try
                                                                     End Sub)
                Try
                    ModBedrock.PrepareDownloadedVersion(Ver, DownloadPath, Progress, Token)
                    T.Progress = 1
                Catch ex As OperationCanceledException
                    ' 用户取消，加载器会自行进入取消状态
                    Try
                        ModBedrock.CleanupDownloadCache(Ver)
                    Catch
                    End Try
                End Try
            End Sub) With {.ProgressWeight = 14}

        Dim Loaders As New List(Of LoaderBase) From {ResolveTask, DownloadTask, ExtractTask}
        Dim Loader As New LoaderCombo(Of Object)(DownloadLoaderName(Ver), Loaders)
        AddHandler Loader.OnStateChangedUi,
            Sub(L As LoaderBase, NewState As LoadState, OldState As LoadState)
                If NewState = LoadState.Finished Then
                    Hint("Minecraft 基岩版 " & Ver.Version & " 下载完成！可在「本地版本与已安装」中切换并启动", HintType.Green)
                    RefreshStatus()
                ElseIf NewState = LoadState.Failed Then
                    Dim Msg As String = If(L.Error?.InnerException?.Message, If(L.Error?.Message, "未知错误"))
                    Hint("Minecraft 基岩版 " & Ver.Version & " 下载失败：" & Msg, HintType.Red)
                    RunInNewThread(Sub() ModBedrock.CleanupDownloadCache(Ver), "Bedrock Cleanup")
                    RefreshStatus()
                ElseIf NewState = LoadState.Canceled Then
                    Hint("已取消下载 Minecraft 基岩版 " & Ver.Version, HintType.Blue)
                    RunInNewThread(Sub() ModBedrock.CleanupDownloadCache(Ver), "Bedrock Cleanup")
                    RefreshStatus()
                End If
            End Sub
        Loader.Start(Nothing)
        LoaderTaskbarAdd(Loader)
        FrmMain.BtnExtraDownload.ShowRefresh()
        FrmMain.BtnExtraDownload.Ribble()
        ShowListView()
        Hint("已加入下载任务列表，可点击右上角下载图标查看进度", HintType.Blue)
    End Sub

    Private Sub BtnDetailAction_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnDetailAction.Click
        If _Busy OrElse _SelectedVersion Is Nothing Then Return
        Dim Local As ModBedrock.BedrockLocalVersion = FindLocal(_SelectedVersion)
        If Local IsNot Nothing Then
            StartLocalVersion(Local)
        Else
            StartVersionDownload(_SelectedVersion)
        End If
    End Sub

    Private Sub StartLocalVersion(Local As ModBedrock.BedrockLocalVersion)
        If _Busy OrElse Local Is Nothing Then Return
        If Local.Active Then
            LaunchInstalled()
            Return
        End If
        If ModBedrock.IsGameRunning() Then
            Dim Answer As Integer = MyMsgBox("切换基岩版版本需要先关闭正在运行的 Minecraft，是否继续？", "切换基岩版版本", "取消", "继续")
            If Answer <> 2 Then Return
        End If
        If Local.BuildType.Equals("UWP", StringComparison.OrdinalIgnoreCase) AndAlso Not ModBedrock.CheckDeveloperMode() Then
            Dim Answer As Integer = MyMsgBox("在启动器内切换基岩版版本需要开启 Windows 开发人员模式。" & vbCrLf &
                                             "点击「开启并继续」后系统会弹出管理员（UAC）确认窗口，请选择「是」。",
                                             "需要开发人员模式", "取消", "开启并继续")
            If Answer <> 2 Then Return
            _Busy = True
            _BusyKind = "switch"
            UpdateBusyButtons()
            ShowProgress("正在开启 Windows 开发人员模式……", 0)
            BarProgress.IsIndeterminate = True
            LabProgressPercent.Visibility = Visibility.Collapsed
            BtnCancel.Visibility = Visibility.Collapsed
            RunInNewThread(Sub()
                               Dim Err As String = ModBedrock.EnableDeveloperMode()
                               RunInUi(Sub()
                                           If Err IsNot Nothing Then
                                               _Busy = False
                                               _BusyKind = ""
                                               BarProgress.IsIndeterminate = False
                                               BtnCancel.Visibility = Visibility.Visible
                                               UpdateBusyButtons()
                                               ShowProgressError("开启开发人员模式失败：" & Err)
                                               Return
                                           End If
                                           DoSwitchLocalVersion(Local)
                                       End Sub)
                           End Sub, "Bedrock Enable Developer Mode")
            Return
        End If
        DoSwitchLocalVersion(Local)
    End Sub

    Private Sub DoSwitchLocalVersion(Local As ModBedrock.BedrockLocalVersion)
        _Busy = True
        _BusyKind = "switch"
        UpdateBusyButtons()
        ShowProgress("正在切换到 Minecraft 基岩版 " & Local.Version & "……", 0)
        BarProgress.IsIndeterminate = True
        LabProgressPercent.Visibility = Visibility.Collapsed
        BtnCancel.Visibility = Visibility.Collapsed
        RunInNewThread(Sub()
                           Dim Err As String = Nothing
                           Try
                               If ModBedrock.IsGameRunning() Then ModBedrock.KillRunningGame()
                               Err = ModBedrock.RegisterLocalVersion(Local)
                           Catch ex As Exception
                               Err = ex.Message
                           End Try
                           RunInUi(Sub()
                                       _Busy = False
                                       _BusyKind = ""
                                       BarProgress.IsIndeterminate = False
                                       BtnCancel.Visibility = Visibility.Visible
                                       UpdateBusyButtons()
                                       If Err IsNot Nothing Then
                                           ShowProgressError("切换版本失败：" & Err)
                                       Else
                                           PanProgress.Visibility = Visibility.Collapsed
                                           Dim LaunchErr As String = ModBedrock.Launch()
                                           If LaunchErr Is Nothing Then
                                               Hint("已切换到 Minecraft 基岩版 " & Local.Version & " 并启动游戏", HintType.Green)
                                           Else
                                               Hint("已切换到 " & Local.Version & "，但启动游戏失败：" & LaunchErr, HintType.Red)
                                           End If
                                       End If
                                       RefreshStatus()
                                   End Sub)
                       End Sub, "Bedrock Switch Version")
    End Sub

    Private Sub ConfirmRemoveLocalVersion(Local As ModBedrock.BedrockLocalVersion)
        If _Busy OrElse Local Is Nothing Then Return
        Dim Message As String = "确定要删除本地版本 Minecraft 基岩版 " & Local.Version & " 吗？"
        If Local.Active Then
            Message &= vbCrLf & "该版本当前正在使用，删除会取消其注册并移除本地版本文件（游戏存档会保留）。"
        Else
            Message &= vbCrLf & "会删除启动器下载的该版本文件，之后需要重新下载。"
        End If
        Dim Answer As Integer = MyMsgBox(Message, "删除基岩版版本", "取消", "删除")
        If Answer <> 2 Then Return
        _Busy = True
        _BusyKind = "remove"
        UpdateBusyButtons()
        ShowProgress("正在删除 Minecraft 基岩版 " & Local.Version & "……", 0)
        BarProgress.IsIndeterminate = True
        LabProgressPercent.Visibility = Visibility.Collapsed
        BtnCancel.Visibility = Visibility.Collapsed
        RunInNewThread(Sub()
                           Dim Err As String = ModBedrock.RemoveLocalVersion(Local)
                           RunInUi(Sub()
                                       _Busy = False
                                       _BusyKind = ""
                                       BarProgress.IsIndeterminate = False
                                       BtnCancel.Visibility = Visibility.Visible
                                       UpdateBusyButtons()
                                       If Err Is Nothing Then
                                           PanProgress.Visibility = Visibility.Collapsed
                                           Hint("已删除 Minecraft 基岩版 " & Local.Version, HintType.Green)
                                       Else
                                           ShowProgressError("删除失败：" & Err)
                                       End If
                                       RefreshStatus()
                                   End Sub)
                       End Sub, "Bedrock Remove Local Version")
    End Sub

#End Region

#Region "商店安装与进度"

    Private Sub ShowProgress(Text As String, Percent As Double)
        PanProgress.Visibility = Visibility.Visible
        BarProgress.IsIndeterminate = False
        BarProgress.Value = Percent
        LabProgressPercent.Visibility = Visibility.Visible
        LabProgressPercent.Text = CInt(Math.Round(Percent)) & "%"
        LabProgressState.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
        LabProgressState.Text = Text
        LabProgressDetail.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray3")
        LabProgressDetail.Text = ""
        BtnCancel.Visibility = Visibility.Visible
        BtnCancel.IsEnabled = True
        BtnCancel.Text = "取消"
    End Sub

    Private Sub ShowProgressError(Message As String)
        PanProgress.Visibility = Visibility.Visible
        BarProgress.IsIndeterminate = False
        BarProgress.Value = 0
        LabProgressPercent.Visibility = Visibility.Collapsed
        LabProgressState.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushRedDark")
        LabProgressState.Text = "操作失败"
        LabProgressDetail.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushRedDark")
        LabProgressDetail.Text = If(String.IsNullOrWhiteSpace(Message), "未知错误", Message)
        BtnCancel.Visibility = Visibility.Visible
        BtnCancel.IsEnabled = True
        BtnCancel.Text = "关闭"
    End Sub

    Private Sub BtnInstall_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnInstall.Click
        StartStoreOperation("install")
    End Sub

    Private Sub BtnUpdate_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnUpdate.Click
        If Not _Installed.Installed Then Return
        StartStoreOperation("update")
    End Sub

    Private Sub StartStoreOperation(Mode As String)
        If _Busy Then Return
        _Busy = True
        _BusyKind = "store"
        _OperationMode = Mode
        _OpResult = ""
        _OpError = ""
        Try
            _CancelFile = IO.Path.Combine(PathTemp, "pcl_bedrock_cancel_" & Guid.NewGuid().ToString("N") & ".txt")
            If File.Exists(_CancelFile) Then File.Delete(_CancelFile)
            _StoreProcess = ModBedrock.CreateStoreProcess(Mode, _CancelFile)
            UpdateBusyButtons()
            ShowProgress(If(Mode = "update", "正在检查更新……", "正在连接 Microsoft Store……"), 0)
            _StoreProcess.Start()
            Dim Proc As Process = _StoreProcess
            RunInNewThread(Sub() ReadStoreProcess(Proc), "Bedrock Store Operation")
        Catch ex As Exception
            _Busy = False
            _BusyKind = ""
            UpdateBusyButtons()
            ShowProgressError(ex.Message)
        End Try
    End Sub

    Private Sub ReadStoreProcess(Proc As Process)
        Dim ErrText As String = ""
        Dim ReadError As String = ""
        Try
            Dim ErrTask As System.Threading.Tasks.Task(Of String) = Proc.StandardError.ReadToEndAsync()
            Do
                Dim RawLine As String = Proc.StandardOutput.ReadLine()
                If RawLine Is Nothing Then Exit Do
                Dim Line As String = RawLine.Trim()
                If Line.Length > 0 Then RunInUi(Sub() HandleStoreLine(Line))
            Loop
            Proc.WaitForExit()
            ErrText = ErrTask.Result
        Catch ex As Exception
            ReadError = ex.Message
        End Try
        Dim FinalErr As String = If(ReadError <> "", ReadError, ErrText)
        RunInUi(Sub() HandleStoreExit(FinalErr))
    End Sub

    Private Sub HandleStoreLine(Line As String)
        Dim Parts As String() = Line.Split("|"c)
        Select Case Parts(0)
            Case "START"
                LabProgressState.Text = If(_OperationMode = "update", "正在准备更新……", "正在准备下载……")
            Case "STATUS"
                HandleStoreStatus(Parts)
            Case "DONE"
                _OpResult = "DONE"
                BarProgress.IsIndeterminate = False
                BarProgress.Value = 100
                LabProgressPercent.Visibility = Visibility.Visible
                LabProgressPercent.Text = "100%"
                LabProgressState.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
                LabProgressState.Text = If(_OperationMode = "update", "更新完成", "安装完成")
                LabProgressDetail.Text = ""
            Case "NONE"
                _OpResult = "NONE"
            Case "CANCELLED"
                _OpResult = "CANCELLED"
            Case "ERROR"
                _OpResult = "ERROR"
                _OpError = If(Parts.Length > 1, Parts(1), "Microsoft Store 返回了未知错误")
        End Select
    End Sub

    Private Sub HandleStoreStatus(Parts As String())
        If Parts.Length < 6 Then Return
        Dim State As String = Parts(1)
        Dim Percent As Double = 0
        Double.TryParse(Parts(2), NumberStyles.Float, CultureInfo.InvariantCulture, Percent)
        Dim Bytes As ULong = 0
        Dim Total As ULong = 0
        ULong.TryParse(Parts(3), NumberStyles.Integer, CultureInfo.InvariantCulture, Bytes)
        ULong.TryParse(Parts(4), NumberStyles.Integer, CultureInfo.InvariantCulture, Total)
        Dim ErrText As String = Parts(5)
        Percent = Math.Max(0, Math.Min(100, Percent))
        BarProgress.IsIndeterminate = False
        BarProgress.Value = Percent
        LabProgressPercent.Visibility = Visibility.Visible
        LabProgressPercent.Text = CInt(Math.Round(Percent)) & "%"
        LabProgressDetail.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushGray3")
        Select Case State
            Case "Pending", "Starting"
                LabProgressState.Text = "正在准备……"
                LabProgressDetail.Text = ""
            Case "AcquiringLicense"
                LabProgressState.Text = "正在获取许可……"
                LabProgressDetail.Text = "如弹出 Microsoft 账户登录或购买提示，请按商店提示完成操作。"
            Case "ReadyToDownload"
                LabProgressState.Text = "等待 Microsoft Store 下载队列……"
                LabProgressDetail.Text = ""
            Case "Downloading"
                LabProgressState.Text = "正在下载 Minecraft 基岩版……"
                LabProgressDetail.Text = If(Total > 0, "已下载 " & FormatBytes(Bytes) & " / " & FormatBytes(Total), "")
            Case "RestoringData"
                LabProgressState.Text = "正在恢复数据……"
                LabProgressDetail.Text = ""
            Case "Installing"
                LabProgressState.Text = "正在安装 Minecraft 基岩版……"
                LabProgressDetail.Text = ""
            Case "Paused"
                LabProgressState.Text = "下载已暂停"
                LabProgressDetail.Text = "可以点击「取消」结束操作，稍后重新尝试。"
            Case "PausedLowBattery"
                LabProgressState.Text = "下载已暂停：设备电量较低"
                LabProgressDetail.Text = "请连接电源后重新尝试。"
            Case "PausedWiFiRequired"
                LabProgressState.Text = "下载已暂停：需要连接 Wi-Fi"
                LabProgressDetail.Text = "请连接 Wi-Fi 后重新尝试。"
            Case "PausedWiFiRecommended"
                LabProgressState.Text = "下载已暂停：建议连接 Wi-Fi"
                LabProgressDetail.Text = "可以点击「取消」结束操作，稍后重新尝试。"
            Case "Error"
                LabProgressState.Text = "操作失败"
                LabProgressDetail.Text = If(String.IsNullOrWhiteSpace(ErrText), "Microsoft Store 返回了未知错误", ErrText)
            Case Else
                LabProgressState.Text = "正在处理（" & State & "）……"
                LabProgressDetail.Text = ""
        End Select
    End Sub

    Private Sub HandleStoreExit(ErrText As String)
        If _StoreProcess IsNot Nothing Then
            Try
                _StoreProcess.Dispose()
            Catch
            End Try
            _StoreProcess = Nothing
        End If
        Try
            If _CancelFile <> "" AndAlso File.Exists(_CancelFile) Then File.Delete(_CancelFile)
        Catch
        End Try
        _Busy = False
        _BusyKind = ""
        UpdateBusyButtons()
        Select Case _OpResult
            Case "DONE"
                PanProgress.Visibility = Visibility.Collapsed
                Hint(If(_OperationMode = "update", "Minecraft 基岩版已更新到最新版本", "Minecraft 基岩版安装完成！"), HintType.Green)
                RefreshStatus()
            Case "NONE"
                PanProgress.Visibility = Visibility.Collapsed
                If _OperationMode = "update" Then
                    Hint("当前已是最新版本", HintType.Green)
                Else
                    Hint("Microsoft Store 没有返回可安装的项目，请尝试点击「打开 Microsoft Store」手动获取。", HintType.Red)
                End If
                RefreshStatus()
            Case "CANCELLED"
                PanProgress.Visibility = Visibility.Collapsed
                Hint("已取消操作", HintType.Blue)
                RefreshStatus()
            Case "ERROR"
                ShowProgressError(If(String.IsNullOrWhiteSpace(_OpError), "Microsoft Store 操作失败", _OpError))
            Case Else
                Dim Fallback As String = If(String.IsNullOrWhiteSpace(ErrText), "操作意外结束，未收到 Microsoft Store 的返回结果。", ErrText.Trim())
                ShowProgressError(If(String.IsNullOrWhiteSpace(_OpError), Fallback, _OpError))
        End Select
    End Sub

#End Region

#Region "其他操作与链接"

    Private Function FormatBytes(Value As ULong) As String
        If Value >= 1073741824UL Then Return (Value / 1073741824.0).ToString("0.00", CultureInfo.InvariantCulture) & " GB"
        If Value >= 1048576UL Then Return (Value / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) & " MB"
        If Value >= 1024UL Then Return (Value / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) & " KB"
        Return Value.ToString() & " B"
    End Function

    Private Sub BtnCancel_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnCancel.Click
        If _Busy Then
            If _BusyKind = "store" Then
                LabProgressState.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
                LabProgressState.Text = "正在取消……"
                BtnCancel.IsEnabled = False
                Try
                    File.WriteAllText(_CancelFile, "cancel")
                Catch ex As Exception
                    Logger.Warn(ex, "写入基岩版取消标记失败")
                    BtnCancel.IsEnabled = True
                End Try
            End If
        Else
            PanProgress.Visibility = Visibility.Collapsed
            BtnCancel.Text = "取消"
        End If
    End Sub

    Private Sub LaunchInstalled()
        Dim Err As String = ModBedrock.Launch(If(_Installed.Installed, _Installed.Aumid, Nothing))
        If Err Is Nothing Then
            Hint("正在启动 Minecraft 基岩版……", HintType.Blue)
        Else
            Hint("启动失败：" & Err, HintType.Red)
        End If
    End Sub

    Private Sub BtnLaunch_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnLaunch.Click
        If _Busy Then Return
        LaunchInstalled()
    End Sub

    Private Sub BtnDataFolder_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnDataFolder.Click
        Try
            Dim Folder As String = ModBedrock.GetDataFolder()
            If Not Directory.Exists(Folder) Then
                Hint("未找到基岩版数据目录", HintType.Red)
                Return
            End If
            Process.Start(New ProcessStartInfo("explorer.exe", """" & Folder & """") With {.UseShellExecute = True})
        Catch ex As Exception
            Logger.Warn(ex, "打开基岩版数据目录失败")
            Hint("无法打开数据目录：" & ex.Message, HintType.Red)
        End Try
    End Sub

    Private Sub BtnUninstall_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnUninstall.Click
        If _Busy OrElse Not _Installed.Installed Then Return
        Dim Answer As Integer = MyMsgBox("确定要卸载 Minecraft 基岩版吗？" & vbCrLf &
                                         "卸载会移除游戏本体以及此设备上的基岩版本地数据（包括存档），且无法在 PCL-ForK 中恢复。",
                                         "卸载 Minecraft 基岩版", "取消", "卸载")
        If Answer <> 2 Then Return
        _Busy = True
        _BusyKind = "uninstall"
        UpdateBusyButtons()
        ShowProgress("正在卸载 Minecraft 基岩版……", 0)
        BarProgress.IsIndeterminate = True
        LabProgressPercent.Visibility = Visibility.Collapsed
        BtnCancel.Visibility = Visibility.Collapsed
        Dim FullName As String = _Installed.PackageFullName
        RunInNewThread(Sub()
                           Dim Err As String = ModBedrock.Uninstall(FullName)
                           RunInUi(Sub()
                                       _Busy = False
                                       _BusyKind = ""
                                       UpdateBusyButtons()
                                       BarProgress.IsIndeterminate = False
                                       BtnCancel.Visibility = Visibility.Visible
                                       If Err Is Nothing Then
                                           PanProgress.Visibility = Visibility.Collapsed
                                           Hint("已卸载 Minecraft 基岩版", HintType.Green)
                                       Else
                                           ShowProgressError("卸载失败：" & Err)
                                       End If
                                       RefreshStatus()
                                   End Sub)
                       End Sub, "Bedrock Uninstall")
    End Sub

    Private Sub BtnRefresh_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnRefresh.Click
        RefreshDeviceStatus()
        RefreshStatus()
    End Sub

    Private Sub BtnRefreshVersions_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnRefreshVersions.Click
        If _Busy Then Return
        LoadVersionList(True)
    End Sub

    Private Sub BtnStore_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnStore.Click
        Try
            Logger.Info("正在打开 Microsoft Store 商品页：" & StoreUri)
            StartProcess(New ProcessStartInfo(StoreUri) With {.UseShellExecute = True})
        Catch ex As Exception
            Logger.Warn(ex, "无法打开 Microsoft Store，改为打开网页商店")
            OpenWebsite(StoreWebUrl)
        End Try
    End Sub

    Private Sub BtnCopyStore_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnCopyStore.Click
        CopyLink(StoreWebUrl, "Microsoft Store 网页链接")
    End Sub

    Private Sub BtnSite_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnSite.Click
        OpenWebsite(OfficialDownloadUrl)
    End Sub

    Private Sub BtnAndroid_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnAndroid.Click
        OpenWebsite(AndroidUrl)
    End Sub

    Private Sub BtnIos_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnIos.Click
        OpenWebsite(IosUrl)
    End Sub

    Private Sub BtnBds_Click(sender As Object, e As MouseButtonEventArgs) Handles BtnBds.Click
        OpenWebsite(BdsUrl)
    End Sub

    Private Sub CopyLink(Url As String, Name As String)
        Try
            ClipboardSet(Url, False)
            Hint(Name & "已复制到剪贴板", HintType.Blue)
        Catch ex As Exception
            Logger.Warn(ex, "复制链接失败")
            Hint("复制链接失败，请手动复制：" & Url, HintType.Red)
        End Try
    End Sub

#End Region

End Class
