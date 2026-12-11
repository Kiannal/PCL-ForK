Public Class PageExperimentLeft

    Public PageID As FormMain.PageSubType = FormMain.PageSubType.Default

    Public Sub New()
        InitializeComponent()
    End Sub

    Private Sub PageCheck(sender As FrameworkElement, e As RouteEventArgs) Handles ItemScreenshot.Check, ItemModdev.Check
        If IsSyncing Then Return
        If sender.Tag IsNot Nothing Then
            PageID = CType(Val(sender.Tag), FormMain.PageSubType)
            Dim Target As MyPageRight = PageGet(PageID)
            AniStop("FrmMain PageChangeRight")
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
                    FrmMain.PageRight.Opacity = 1
                    FrmMain.PageRight.PageOnEnter()
                End Sub, 30, True)
            }, "PageLeft PageChange")
        End If
    End Sub

    ''' <summary>
    ''' 解析这次要显示的实验子页面：优先用调用方指定的，其次用左栏上次选中的，最后兜底截屏预览。
    ''' </summary>
    Private Function ResolveId(ID As FormMain.PageSubType) As Integer
        Dim Requested As Integer = CInt(ID)
        If Requested = 0 OrElse Requested = 7 Then Return Requested
        Dim Last As Integer = CInt(PageID)
        If Last = 7 Then Return Last
        Return 0
    End Function

    ''' <summary>
    ''' 让左栏勾选状态与右侧实际页面保持一致，避免切回来时左右对不上。
    ''' </summary>
    Private IsSyncing As Boolean = False

    Private Sub SyncChecks(Target As Integer)
        If IsSyncing Then Return
        IsSyncing = True
        Try
            If ItemScreenshot.Checked <> (Target = 0) Then ItemScreenshot.SetChecked(Target = 0, False, False)
            If ItemModdev.Checked <> (Target = 7) Then ItemModdev.SetChecked(Target = 7, False, False)
        Catch ex As Exception
            Logger.Warn(ex, "同步实验页导航状态失败")
        Finally
            IsSyncing = False
        End Try
    End Sub

    Public Function PageGet(Optional ID As FormMain.PageSubType = FormMain.PageSubType.Default) As MyPageRight
        Dim Target As Integer = ResolveId(ID)
        PageID = CType(Target, FormMain.PageSubType)
        SyncChecks(Target)
        Select Case Target
            Case 7
                If FrmOtherModdev Is Nothing Then FrmOtherModdev = New PageOtherModdev
                Return FrmOtherModdev
            Case Else
                If FrmExperiment Is Nothing Then FrmExperiment = New PageExperiment
                Return FrmExperiment
        End Select
    End Function

End Class
