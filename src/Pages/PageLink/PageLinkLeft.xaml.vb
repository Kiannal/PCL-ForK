''' <summary>
''' 「联机」页面左侧抽屉：展示当前房间状态与联机小贴士，由 PageLinkMain 同步更新。
''' </summary>
Public Class PageLinkLeft

    Public Sub SetLinkState(Status As String, Title As String, Desc As String,
                            Optional Host As String = "", Optional Code As String = "", Optional Count As Integer = 0)
        LabStatus.Text = Status
        LabRoomTitle.Text = Title
        LabRoomDesc.Text = Desc
        Dim ShowInfo As Boolean = Code.Length > 0
        PanRoomInfo.Visibility = If(ShowInfo, Visibility.Visible, Visibility.Collapsed)
        If ShowInfo Then
            LabHost.Text = If(String.IsNullOrWhiteSpace(Host), "房主", Host)
            LabCount.Text = Math.Max(1, Count) & " 人"
            LabCode.Text = Code
        End If
    End Sub

End Class
