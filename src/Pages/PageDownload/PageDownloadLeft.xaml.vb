Public Class PageDownloadLeft
    Implements IRefreshable

#Region "页面切换"

    ''' <summary>
    ''' 当前页面的编号。
    ''' </summary>
    Public PageID As FormMain.PageSubType = FormMain.PageSubType.DownloadInstall

    '隐藏 MC 下载
    Public Sub New()
        InitializeComponent()
        If Not RestrictMcDownload Then Return
        ItemInstall.Visibility = Visibility.Collapsed
        ItemBedrock.Visibility = Visibility.Collapsed
        LabResource.Visibility = Visibility.Collapsed
        PageID = FormMain.PageSubType.DownloadMod
        ItemMod.Checked = True
    End Sub

    ''' <summary>
    ''' 勾选事件改变页面。
    ''' </summary>
    Private Sub PageCheck(sender As FrameworkElement, e As RouteEventArgs) Handles ItemLitematicDownload.Check, ItemLitematic3D.Check, ItemMap.Check, ItemInstall.Check, ItemBedrock.Check, ItemMod.Check, ItemPack.Check, ItemSkin.Check, ItemResourcePack.Check, ItemShader.Check, ItemDataPack.Check
        '尚未初始化控件属性时，sender.Tag 为 Nothing，会导致切换到页面 0
        '若使用 IsLoaded，则会导致模拟点击不被执行（模拟点击切换页面时，控件的 IsLoaded 为 False）
        If sender.Tag IsNot Nothing Then PageChange(Val(sender.Tag))
    End Sub

    Public Function PageGet(Optional ID As FormMain.PageSubType = -1)
        If ID = -1 Then ID = PageID
        Select Case ID
            Case FormMain.PageSubType.DownloadInstall
                If FrmDownloadInstall Is Nothing Then FrmDownloadInstall = New PageDownloadInstall
                Return FrmDownloadInstall
            Case FormMain.PageSubType.DownloadMod
                If FrmDownloadMod Is Nothing Then FrmDownloadMod = New PageDownloadMod
                Return FrmDownloadMod
            Case FormMain.PageSubType.DownloadPack
                If FrmDownloadPack Is Nothing Then FrmDownloadPack = New PageDownloadPack
                Return FrmDownloadPack
            Case FormMain.PageSubType.DownloadResourcePack
                If FrmDownloadResourcePack Is Nothing Then FrmDownloadResourcePack = New PageDownloadResourcePack
                Return FrmDownloadResourcePack
            Case FormMain.PageSubType.DownloadShader
                If FrmDownloadShader Is Nothing Then FrmDownloadShader = New PageDownloadShader
                Return FrmDownloadShader
            Case FormMain.PageSubType.DownloadDataPack
                If FrmDownloadDataPack Is Nothing Then FrmDownloadDataPack = New PageDownloadDataPack
                Return FrmDownloadDataPack
            Case FormMain.PageSubType.DownloadMap
                ModMain.PclSourceType = "map"
                If FrmDownloadMap Is Nothing Then FrmDownloadMap = New PageDownloadMap
                Return FrmDownloadMap
            Case FormMain.PageSubType.DownloadSkin
                If FrmOtherSkin Is Nothing Then FrmOtherSkin = New PageOtherSkin
                Return FrmOtherSkin
            Case FormMain.PageSubType.DownloadBedrock
                If FrmDownloadBedrock Is Nothing Then FrmDownloadBedrock = New PageDownloadBedrock
                Return FrmDownloadBedrock
            Case FormMain.PageSubType.DownloadLitematic
                If FrmOtherLitematic Is Nothing Then FrmOtherLitematic = New PageOtherLitematic
                Return FrmOtherLitematic
            Case FormMain.PageSubType.DownloadLitematic3D
                If FrmOtherLitematic3D Is Nothing Then FrmOtherLitematic3D = New PageOtherLitematic3D
                Return FrmOtherLitematic3D
            Case FormMain.PageSubType.DownloadUpload
                If FrmDownloadUpload Is Nothing Then FrmDownloadUpload = New PageDownloadUpload
                Return FrmDownloadUpload
            Case Else
                Throw New Exception("未知的下载子页面种类：" & ID)
        End Select
    End Function

    ''' <summary>
    ''' 切换现有页面。
    ''' </summary>
    Public Sub PageChange(ID As FormMain.PageSubType)
        If PageID = ID Then Return
        AniControlEnabled += 1
        Try
            PageChangeRun(PageGet(ID))
            PageID = ID
        Catch ex As Exception
            Logger.Error(ex, $"切换分页面失败（ID {ID}）")
        Finally
            AniControlEnabled -= 1
        End Try
    End Sub
    Private Shared Sub PageChangeRun(Target As MyPageRight)
        AniStop("FrmMain PageChangeRight") '停止主页面的右页面切换动画，防止它与本动画一起触发多次 PageOnEnter
        If Target.Parent IsNot Nothing Then Target.SetValue(ContentPresenter.ContentProperty, Nothing)
        FrmMain.PageRight = Target
        CType(FrmMain.PanMainRight.Child, MyPageRight).PageOnExit()
        AniStart({
            AaCode(
            Sub()
                CType(FrmMain.PanMainRight.Child, MyPageRight).PageOnForceExit()
                FrmMain.PanMainRight.Child = FrmMain.PageRight
                FrmMain.PageRight.Opacity = 0
            End Sub, 130),
            AaCode(
            Sub()
                '延迟触发页面通用动画，以使得在 Loaded 事件中加载的控件得以处理
                FrmMain.PageRight.Opacity = 1
                FrmMain.PageRight.PageOnEnter()
            End Sub, 30, True)
        }, "PageLeft PageChange")
    End Sub

#End Region

    '强制刷新
    Public Sub Refresh_Click(sender As Object, e As EventArgs) '由边栏按钮匿名调用
        Refresh(Val(sender.Tag))
    End Sub
    Public Sub Refresh() Implements IRefreshable.Refresh
        Refresh(FrmMain.PageCurrentSub)
    End Sub
    Public Sub Refresh(SubType As FormMain.PageSubType)
        ResourceProject.Cache.Clear()
        ResourceVersion.ProjectFilesCache.Clear()
        Select Case SubType
            Case FormMain.PageSubType.DownloadInstall
                DlClientListLoader.Start(IsForceRestart:=True)
                DlOptiFineListLoader.Start(IsForceRestart:=True)
                DlForgeListLoader.Start(IsForceRestart:=True)
                DlNeoForgeListLoader.Start(IsForceRestart:=True)
                DlLiteLoaderListLoader.Start(IsForceRestart:=True)
                DlFabricListLoader.Start(IsForceRestart:=True)
                DlFabricApiLoader.Start(IsForceRestart:=True)
                DlOptiFabricLoader.Start(IsForceRestart:=True)
                ItemInstall.Checked = True
            Case FormMain.PageSubType.DownloadMod
                If FrmDownloadMod IsNot Nothing Then
                    FrmDownloadMod.Content.Storage = New ResourceSearcher.SearchResult
                    FrmDownloadMod.Content.Page = 0
                    FrmDownloadMod.PageLoaderRestart()
                End If
                ItemMod.Checked = True
            Case FormMain.PageSubType.DownloadPack
                If FrmDownloadPack IsNot Nothing Then
                    FrmDownloadPack.Content.Storage = New ResourceSearcher.SearchResult
                    FrmDownloadPack.Content.Page = 0
                    FrmDownloadPack.PageLoaderRestart()
                End If
                ItemPack.Checked = True
            Case FormMain.PageSubType.DownloadResourcePack
                If FrmDownloadResourcePack IsNot Nothing Then
                    FrmDownloadResourcePack.Content.Storage = New ResourceSearcher.SearchResult
                    FrmDownloadResourcePack.Content.Page = 0
                    FrmDownloadResourcePack.PageLoaderRestart()
                End If
                ItemResourcePack.Checked = True
            Case FormMain.PageSubType.DownloadShader
                If FrmDownloadShader IsNot Nothing Then
                    FrmDownloadShader.Content.Storage = New ResourceSearcher.SearchResult
                    FrmDownloadShader.Content.Page = 0
                    FrmDownloadShader.PageLoaderRestart()
                End If
                ItemShader.Checked = True
            Case FormMain.PageSubType.DownloadDataPack
                If FrmDownloadDataPack IsNot Nothing Then
                    FrmDownloadDataPack.Content.Storage = New ResourceSearcher.SearchResult
                    FrmDownloadDataPack.Content.Page = 0
                    FrmDownloadDataPack.PageLoaderRestart()
                End If
                ItemDataPack.Checked = True
            Case FormMain.PageSubType.DownloadSkin
                ItemSkin.Checked = True
            Case FormMain.PageSubType.DownloadBedrock
                If FrmDownloadBedrock IsNot Nothing Then FrmDownloadBedrock.RefreshStatus()
                ItemBedrock.Checked = True
        End Select
        Hint("正在刷新……", Log:=False)
    End Sub

    '点击返回
    Private Sub ItemInstall_Click(sender As Object, e As MouseButtonEventArgs) Handles ItemInstall.Click
        If Not ItemInstall.Checked Then Return
        FrmDownloadInstall.ExitSelectPage()
    End Sub



    Private Function GetInnerText(Root As DependencyObject) As String
        Try
            Dim TB As System.Windows.Controls.TextBox = FindInnerTextbox(Root)
            If TB IsNot Nothing Then Return If(TB.Text, "")
        Catch
        End Try
        Return ""
    End Function

    Private Function FindInnerTextbox(Root As DependencyObject) As System.Windows.Controls.TextBox
        If Root Is Nothing Then Return Nothing
        Dim Self As System.Windows.Controls.TextBox = TryCast(Root, System.Windows.Controls.TextBox)
        If Self IsNot Nothing Then Return Self
        Dim Count As Integer = 0
        Try
            Count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(Root)
        Catch
            Return Nothing
        End Try
        For I As Integer = 0 To Count - 1
            Dim R As System.Windows.Controls.TextBox = FindInnerTextbox(System.Windows.Media.VisualTreeHelper.GetChild(Root, I))
            If R IsNot Nothing Then Return R
        Next
        Return Nothing
    End Function

    Private Function UploadFile(Type As String, Name As String, Desc As String, FilePath As String) As String
        Dim Boundary As String = "----PCLForK" & Guid.NewGuid().ToString("N")
        Dim Enc As Text.Encoding = Text.Encoding.UTF8
        Using MS As New IO.MemoryStream()
            Dim Fields As New List(Of KeyValuePair(Of String, String)) From {
                New KeyValuePair(Of String, String)("type", Type),
                New KeyValuePair(Of String, String)("name", Name),
                New KeyValuePair(Of String, String)("desc", Desc)
            }
            For Each KV As KeyValuePair(Of String, String) In Fields
                Dim Part As String = "--" & Boundary & vbCrLf & "Content-Disposition: form-data; name=""" & KV.Key & """" & vbCrLf & vbCrLf & KV.Value & vbCrLf
                Dim PB As Byte() = Enc.GetBytes(Part)
                MS.Write(PB, 0, PB.Length)
            Next
            Dim FileName As String = IO.Path.GetFileName(FilePath)
            Dim Head As String = "--" & Boundary & vbCrLf & "Content-Disposition: form-data; name=""file""; filename=""" & FileName & """" & vbCrLf & "Content-Type: application/octet-stream" & vbCrLf & vbCrLf
            Dim HB As Byte() = Enc.GetBytes(Head)
            MS.Write(HB, 0, HB.Length)
            Dim FB As Byte() = IO.File.ReadAllBytes(FilePath)
            MS.Write(FB, 0, FB.Length)
            Dim Tail As Byte() = Enc.GetBytes(vbCrLf & "--" & Boundary & "--" & vbCrLf)
            MS.Write(Tail, 0, Tail.Length)

            Dim Req As Net.HttpWebRequest = CType(Net.WebRequest.Create(ModMain.PclUrl("MkXol2Aes9ZiCLLWagSy0W8frtZjC6TfYwizkipd84Y+H+yPKg==")), Net.HttpWebRequest)
            Req.Method = "POST"
            Req.ContentType = "multipart/form-data; boundary=" & Boundary
            Req.ContentLength = MS.Length
            Req.Proxy = Nothing
            Req.UserAgent = "PCL-ForK"
            Req.Timeout = 900000
            Req.ReadWriteTimeout = 900000
            MS.Position = 0
            Using RS As IO.Stream = Req.GetRequestStream()
                MS.CopyTo(RS)
            End Using
            Using Resp As Net.WebResponse = Req.GetResponse()
                Using SR As New IO.StreamReader(Resp.GetResponseStream(), Text.Encoding.UTF8)
                    Return SR.ReadToEnd()
                End Using
            End Using
        End Using
    End Function








End Class
