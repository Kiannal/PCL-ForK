Imports System.Windows.Markup

''' <summary>
''' 方案 B 的窄图标轨按钮：42×42，圆角 10，选中时浅蓝底 + 左侧 3px 主色指示条。
''' 与 MyRadioButton 保持同一套 API（Checked / SetChecked / Check 事件 / Tag / Text），便于直接替换。
''' </summary>
Public Class MyRailButton

    Public Uuid As Integer = GetUuid()
    Public Event Check(sender As Object, raiseByMouse As Boolean)

    '自定义属性
    Public Property Logo As String
        Get
            If ShapeLogo.Data Is Nothing Then Return ""
            Return ShapeLogo.Data.ToString
        End Get
        Set(value As String)
            If String.IsNullOrWhiteSpace(value) Then
                ShapeLogo.Data = Nothing
            Else
                ShapeLogo.Data = (New GeometryConverter).ConvertFromString(value)
            End If
        End Set
    End Property
    Private _LogoScale As Double = 1
    Public Property LogoScale() As Double
        Get
            Return _LogoScale
        End Get
        Set(value As Double)
            _LogoScale = value
            If Not IsNothing(ShapeLogo) Then ShapeLogo.RenderTransform = New ScaleTransform With {.ScaleX = LogoScale, .ScaleY = LogoScale}
        End Set
    End Property
    Private _Text As String = ""
    Public Property Text As String
        Get
            Return _Text
        End Get
        Set(value As String)
            _Text = value
            ToolTip = value
        End Set
    End Property

    Private _Checked As Boolean = False '是否选中
    Public Property Checked As Boolean
        Get
            Return _Checked
        End Get
        Set(value As Boolean)
            SetChecked(value, False, True)
        End Set
    End Property
    ''' <summary>
    ''' 手动设置 Checked 属性。
    ''' </summary>
    ''' <param name="value">新的 Checked 属性。</param>
    ''' <param name="raiseByMouse">是否由用户引发。</param>
    ''' <param name="anime">是否执行动画。</param>
    Public Sub SetChecked(value As Boolean, raiseByMouse As Boolean, anime As Boolean)
        Try
            '自定义属性基础
            Dim IsChanged As Boolean = False
            If _Checked <> value Then
                _Checked = value
                IsChanged = True
            End If

            '保证只有一个单选框选中
            If Parent Is Nothing Then Return
            Dim RadioboxList As New List(Of MyRailButton)
            Dim CheckedCount As Integer = 0
            For Each Control In CType(Parent, Object).Children
                If TypeOf Control Is MyRailButton Then
                    RadioboxList.Add(Control)
                    If Control.Checked Then CheckedCount += 1
                End If
            Next
            If RadioboxList.Count = 0 Then Return
            Select Case CheckedCount
                Case 0
                    RadioboxList(0).Checked = True
                Case Is > 1
                    If Me.Checked Then
                        For Each Control As MyRailButton In RadioboxList
                            If Control.Checked AndAlso Not Control.Equals(Me) Then Control.Checked = False
                        Next
                    Else
                        Dim FirstChecked = False
                        For Each Control As MyRailButton In RadioboxList
                            If Control.Checked Then
                                If FirstChecked Then
                                    Control.Checked = False
                                Else
                                    FirstChecked = True
                                End If
                            End If
                        Next
                    End If
            End Select

            '更改动画
            If Not IsChanged Then Return
            RefreshColor(Nothing, anime)

            '触发事件
            If Checked Then RaiseEvent Check(Me, raiseByMouse)
            RaiseCustomEvent()
        Catch ex As Exception
            Logger.Error(ex, "图标轨按钮勾选改变错误", LogBehavior.Toast)
        End Try
    End Sub

    '点击事件
    Public Event PreviewClick(sender As Object, e As RouteEventArgs)
    Private IsMouseDown As Boolean = False
    Private Sub Radiobox_MouseUp() Handles Me.MouseLeftButtonUp
        If Checked Then Return
        If Not IsMouseDown Then Return
        Logger.Info($"按下导航图标：{Text}")
        IsMouseDown = False
        Dim e As New RouteEventArgs(True)
        RaiseEvent PreviewClick(Me, e)
        If e.Handled Then Return
        SetChecked(True, True, True)
    End Sub
    Private Sub Radiobox_MouseDown() Handles Me.MouseLeftButtonDown
        If Checked Then Return
        IsMouseDown = True
        RefreshColor()
    End Sub
    Private Sub Radiobox_MouseLeave() Handles Me.MouseLeave
        IsMouseDown = False
    End Sub

    '动画
    Private Const AnimationTimeOfMouseIn As Integer = 90
    Private Const AnimationTimeOfMouseOut As Integer = 150
    Private Const AnimationTimeOfCheck As Integer = 140
    Private Sub RefreshColor(Optional obj = Nothing, Optional e = Nothing) Handles Me.MouseEnter, Me.MouseLeave, Me.Loaded, Me.IsEnabledChanged
        Try
            Dim WantChecked As Boolean = Checked AndAlso IsEnabled
            Dim WantHover As Boolean = IsMouseOver AndAlso Not Checked AndAlso IsEnabled AndAlso Not IsMouseDown
            Dim WantPressed As Boolean = IsMouseDown AndAlso Not Checked AndAlso IsEnabled
            If IsLoaded AndAlso AniControlEnabled = 0 AndAlso Not False.Equals(e) Then
                Dim Time As Integer = If(WantChecked, AnimationTimeOfCheck, If(WantHover OrElse WantPressed, AnimationTimeOfMouseIn, AnimationTimeOfMouseOut))
                Dim BgKey As String = If(WantChecked, "ColorBrush8", If(WantPressed, "ColorBrush7", If(WantHover, "ColorBrushGray7", "ColorBrushTransparent")))
                Dim FgKey As String = If(WantChecked, "ColorBrush3", If(WantHover OrElse WantPressed, "ColorBrush2", "ColorBrushGray2"))
                AniStart({
                    AaColor(PanColor, Border.BackgroundProperty, BgKey, Time),
                    AaColor(ShapeLogo, Shapes.Path.FillProperty, FgKey, Time),
                    AaOpacity(RectIndicator, If(WantChecked, 1, 0) - RectIndicator.Opacity, AnimationTimeOfCheck)
                }, "MyRailButton Color " & Uuid)
            Else
                AniStop("MyRailButton Color " & Uuid)
                PanColor.SetResourceReference(Border.BackgroundProperty, If(WantChecked, "ColorBrush8", If(WantPressed, "ColorBrush7", If(WantHover, "ColorBrushGray7", "ColorBrushTransparent"))))
                ShapeLogo.SetResourceReference(Shapes.Path.FillProperty, If(WantChecked, "ColorBrush3", If(WantHover OrElse WantPressed, "ColorBrush2", "ColorBrushGray2")))
                RectIndicator.Opacity = If(WantChecked, 1, 0)
            End If
        Catch ex As Exception
            Logger.Warn(ex, "刷新图标轨按钮颜色出错")
        End Try
    End Sub

End Class
