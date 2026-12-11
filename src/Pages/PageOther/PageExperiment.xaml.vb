Imports System.IO

''' <summary>
''' 跨世界截屏预览：目录扫描与缩略图解码都放到后台线程，界面只负责逐步填充卡片。
''' </summary>
Public Class PageExperiment
    Inherits MyPageRight

    Private ReadOnly ThumbCache As New Dictionary(Of String, BitmapSource)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly ThumbLock As New Object
    Private ReadOnly JobQueue As New Queue(Of Tuple(Of Image, String))
    Private WorkerRunning As Boolean = False
    Private IsScanning As Boolean = False
    Private LastRefresh As Date = Date.MinValue

    '整个启动器运行期间只提示一次，切换实验子页面不再重复弹
    Private Shared WarningShown As Boolean = False

    Public Sub New()
        InitializeComponent()
        AddHandler Me.IsVisibleChanged,
            Sub()
                If Me.IsVisible Then
                    ShowWarning()
                    RefreshScreenshots(False)
                End If
            End Sub
    End Sub

    Private Sub PageExperiment_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        ShowWarning()
        RefreshScreenshots(False)
    End Sub

    ''' <summary>
    ''' 每次进入实验页都提醒一次，避免功能未完成时被误当成正式功能。
    ''' </summary>
    Private Sub ShowWarning()
        If WarningShown Then Return
        WarningShown = True
        MyMsgBox("实验页面功能均尚未开发完成，使用一切后果自行承担。", "实验功能提示", "我知道了", IsWarn:=True)
    End Sub

    Private Sub BtnRefreshShots_Click() Handles BtnRefreshShots.Click
        RefreshScreenshots(True)
    End Sub

    Private Sub AddShotDirs(Dirs As HashSet(Of String), Root As String)
        Try
            If String.IsNullOrWhiteSpace(Root) Then Return
            Dirs.Add(IO.Path.Combine(Root, "screenshots"))
            Dim Vers As String = IO.Path.Combine(Root, "versions")
            If IO.Directory.Exists(Vers) Then
                For Each VerDir In IO.Directory.GetDirectories(Vers)
                    Dirs.Add(IO.Path.Combine(VerDir, "screenshots"))
                Next
            End If
        Catch ex As Exception
        End Try
    End Sub

    ''' <summary>
    ''' 重新收集截图；扫描与排序在后台完成，界面不再卡在文件枚举与图片解码上。
    ''' </summary>
    Private Sub RefreshScreenshots(Optional Force As Boolean = False)
        If IsScanning Then Return
        If Not Force AndAlso (Date.Now - LastRefresh).TotalSeconds < 5 Then Return
        IsScanning = True
        LastRefresh = Date.Now
        PanShots.Children.Clear()
        LabEmpty.Visibility = Visibility.Collapsed
        LabShotCount.Text = "正在读取截图……"
        Dim Roots As New List(Of String)
        Try
            Dim SettingFolder As String = Settings.Get(Of String)("LaunchFolderSelect")
            If SettingFolder <> "" Then Roots.Add(SettingFolder)
            Roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) & "\.minecraft")
            For Each Folder In McFolderList
                If Folder.Location <> "" Then Roots.Add(Folder.Location)
            Next
        Catch ex As Exception
        End Try
        Roots.Add("D:\Minecraft")
        Roots.Add("C:\Minecraft")
        RunInNewThread(
            Sub()
                Dim Files As New List(Of String)
                Try
                    Dim Dirs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    For Each Root In Roots
                        AddShotDirs(Dirs, Root)
                    Next
                    For Each ShotDir In Dirs
                        Try
                            If IO.Directory.Exists(ShotDir) Then Files.AddRange(IO.Directory.GetFiles(ShotDir, "*.png"))
                        Catch ex As Exception
                        End Try
                    Next
                    Files = Files.Distinct().OrderByDescending(Function(f) IO.File.GetLastWriteTime(f)).ToList()
                Catch ex As Exception
                    Logger.Warn(ex, "扫描截图目录失败")
                End Try
                RunInUi(Sub() RenderScreenshotList(Files))
            End Sub, "Screenshot Scan")
    End Sub

    Private Sub RenderScreenshotList(Files As List(Of String))
        Try
            PanShots.Children.Clear()
            IsScanning = False
            LabShotCount.Text = "共 " & Files.Count & " 张"
            LabEmpty.Visibility = If(Files.Count = 0, Visibility.Visible, Visibility.Collapsed)
            If Files.Count = 0 Then Return
            For Each ShotFile In Files.Take(120)
                Dim Card As New Border With {
                    .Width = 220, .Height = 124, .Margin = New Thickness(0, 0, 12, 12),
                    .CornerRadius = New CornerRadius(10),
                    .Background = ThemeSurfaceBrush(),
                    .ClipToBounds = True,
                    .Cursor = Cursors.Hand}
                Card.Clip = New RectangleGeometry(New Rect(0, 0, 220, 124), 10, 10)
                Dim Img As New Image With {.Stretch = Stretch.UniformToFill, .Margin = New Thickness(0)}
                Card.Child = Img
                Dim CurrentFile As String = ShotFile
                AddHandler Card.MouseLeftButtonUp,
                    Sub()
                        Try
                            Dim Frm As New FrmScreenshotView(CurrentFile)
                            Frm.Show()
                        Catch ex As Exception
                        End Try
                    End Sub
                PanShots.Children.Add(Card)
                EnqueueThumb(Img, CurrentFile)
            Next
        Catch ex As Exception
            IsScanning = False
            Logger.Warn(ex, "渲染截图列表失败")
        End Try
    End Sub

    ''' <summary>
    ''' 让卡片高度贴合截图比例，既不裁切也不留黑边。
    ''' </summary>
    Private Shared Sub FitCardToImage(Host As Image, Source As BitmapSource)
        Try
            If Source Is Nothing OrElse Source.PixelWidth <= 0 OrElse Source.PixelHeight <= 0 Then Return
            Dim Card = TryCast(Host.Parent, Border)
            If Card Is Nothing Then Return
            Const CardWidth As Double = 220
            Dim Height As Double = Math.Round(CardWidth * Source.PixelHeight / Source.PixelWidth)
            If Double.IsNaN(Height) OrElse Height <= 0 Then Return
            Height = Math.Max(96, Math.Min(240, Height))
            Card.Height = Height
            Card.Clip = New RectangleGeometry(New Rect(0, 0, CardWidth, Height), 10, 10)
        Catch ex As Exception
        End Try
    End Sub

    Private Sub EnqueueThumb(Host As Image, FilePath As String)
        Dim Cached As BitmapSource = Nothing
        SyncLock ThumbLock
            If ThumbCache.TryGetValue(FilePath, Cached) Then
                Host.Source = Cached
                Return
            End If
            JobQueue.Enqueue(Tuple.Create(Host, FilePath))
        End SyncLock
        EnsureWorker()
    End Sub

    Private Sub EnsureWorker()
        SyncLock ThumbLock
            If WorkerRunning Then Return
            WorkerRunning = True
        End SyncLock
        RunInNewThread(
            Sub()
                Do
                    Dim Job As Tuple(Of Image, String) = Nothing
                    SyncLock ThumbLock
                        If JobQueue.Count = 0 Then
                            WorkerRunning = False
                            Return
                        End If
                        Job = JobQueue.Dequeue()
                    End SyncLock
                    Try
                        Dim Image As BitmapSource = LoadThumb(Job.Item2)
                        If Image Is Nothing Then Continue Do
                        RunInUi(
                            Sub()
                                Try
                                    Job.Item1.Source = Image
                                    FitCardToImage(Job.Item1, Image)
                                Catch
                                End Try
                            End Sub)
                    Catch ex As Exception
                        Logger.Trace($"加载截图缩略图失败：{Job.Item2}：{ex.Message}")
                    End Try
                Loop
            End Sub, "Screenshot Thumb")
    End Sub

    ''' <summary>
    ''' 只解码成 320px 宽的缩略图，随手丢掉解码器，避免 120 张大图一起占内存。
    ''' </summary>
    Private Function LoadThumb(FilePath As String) As BitmapSource
        Try
            If Not FileUtils.Exists(FilePath) Then Return Nothing
            Dim Bit As New BitmapImage
            Bit.BeginInit()
            Bit.CacheOption = BitmapCacheOption.OnLoad
            Bit.CreateOptions = BitmapCreateOptions.IgnoreColorProfile
            Bit.DecodePixelWidth = 320
            Bit.UriSource = New Uri(FilePath)
            Bit.EndInit()
            Bit.Freeze()
            SyncLock ThumbLock
                If ThumbCache.Count > 300 Then ThumbCache.Clear()
                ThumbCache(FilePath) = Bit
            End SyncLock
            Return Bit
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

End Class
