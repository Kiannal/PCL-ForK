' Mod 配置可视化编辑器：把 TOML / JSON / YAML 摊平成可编辑控件，并支持格式检查与改动对比。
Public Class PageInstanceConfig
    Inherits MyPageRight

    Private Current As ModConfigEditor.ConfigFile = Nothing
    Private ReadOnly Controls As New Dictionary(Of String, FrameworkElement)(StringComparer.OrdinalIgnoreCase)

    Private Sub PageInstanceConfig_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        Static Reloaded As Boolean = False
        If Reloaded Then Return
        Reloaded = True
        AddHandler BtnSave.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) SaveCurrent()
        AddHandler BtnReload.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs)
                                        If Current IsNot Nothing Then OpenFile(Current.Path)
                                    End Sub
        AddHandler BtnReset.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) ResetCurrent()
        AddHandler BtnCheck.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) CheckCurrent()
        AddHandler BtnDiff.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) ShowDiff()
        AddHandler BtnRaw.Click, Sub(Sender2 As Object, E2 As MouseButtonEventArgs) ShowRaw()
        RefreshFiles()
    End Sub

    ''' <summary>
    ''' 列出当前实例的可编辑配置文件。
    ''' </summary>
    Public Sub RefreshFiles()
        Try
            PanFiles.Children.Clear()
            PanItems.Children.Clear()
            Controls.Clear()
            Current = Nothing
            If PageInstanceLeft.Instance Is Nothing Then
                LabState.Text = "没有选择版本"
                Return
            End If
            Dim Files As List(Of ModConfigEditor.ConfigCandidate) = ModConfigEditor.Scan(PageInstanceLeft.Instance)
            If Not Files.Any() Then
                LabState.Text = "该版本没有可识别的配置文件"
                PanFiles.Children.Add(New TextBlock With {
                    .Text = "config 目录里没有 TOML / JSON / YAML 文件。",
                    .FontSize = 13, .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(4, 6, 4, 0),
                    .Foreground = TryCast(Application.Current.Resources("ColorBrushGray2"), Brush)})
                Return
            End If
            For Each Candidate In Files
                Dim FileName As String = IO.Path.GetFileName(Candidate.Path)
                Dim Item As New MyListItem With {
                    .Title = ModConfigZh.FileLabel(Candidate.Path),
                    .Info = FileName & "　" & FormatName(Candidate.Format) & "　" & FormatSize(Candidate.Size),
                    .Type = MyListItem.CheckType.RadioBox,
                    .Height = 42,
                    .Margin = New Thickness(0, 0, 0, 2),
                    .Tag = Candidate.Path}
                AddHandler Item.Click, Sub(Sender2 As Object, E2 As EventArgs) OpenFile(Candidate.Path)
                PanFiles.Children.Add(Item)
            Next
            LabState.Text = $"发现 {Files.Count} 个配置文件"
        Catch ex As Exception
            Logger.Warn(ex, "扫描配置文件失败")
            LabState.Text = "扫描失败：" & ex.Message
        End Try
    End Sub

    Private Function FormatName(Format As ModConfigEditor.ConfigFormat) As String
        Select Case Format
            Case ModConfigEditor.ConfigFormat.Toml : Return "TOML"
            Case ModConfigEditor.ConfigFormat.Json : Return "JSON"
            Case ModConfigEditor.ConfigFormat.Yaml : Return "YAML"
            Case Else : Return "未知"
        End Select
    End Function

    Private Function FormatSize(Bytes As Long) As String
        If Bytes < 1024 Then Return Bytes & " B"
        Return $"{Bytes / 1024:0.0} KB"
    End Function

    ''' <summary>
    ''' 打开一个配置文件并渲染条目。
    ''' </summary>
    Public Sub OpenFile(Path As String)
        Try
            LabState.Text = "正在解析 " & IO.Path.GetFileName(Path) & " ……"
            PanItems.Children.Clear()
            Controls.Clear()
            Current = ModConfigEditor.Load(Path)
            If Not String.IsNullOrEmpty(Current.ParseError) Then
                LabState.Text = Current.ParseError & "，可用「原始文本」查看原文"
                Return
            End If
            If Not Current.CanVisualize Then
                LabState.Text = "该文件无法摊平成控件，请用「原始文本」编辑"
                Return
            End If

            Dim LastSection As String = Nothing
            For Each Entry In Current.Entries
                If Entry.Section <> LastSection AndAlso Entry.Section <> "" Then
                    PanItems.Children.Add(New TextBlock With {
                        .Text = "[" & ModConfigZh.SectionLabel(Entry.Section) & "]", .FontSize = 14,
                        .Margin = New Thickness(0, 14, 0, 6),
                        .Foreground = TryCast(Application.Current.Resources("ColorBrush2"), Brush)})
                    LastSection = Entry.Section
                End If
                PanItems.Children.Add(BuildEntryRow(Entry))
            Next
            LabState.Text = $"{ModConfigZh.FileLabel(IO.Path.GetFileName(Path))}：{Current.Entries.Count} 个选项"
        Catch ex As Exception
            Logger.Warn(ex, "打开配置文件失败")
            LabState.Text = "打开失败：" & ex.Message
        End Try
    End Sub

    ''' <summary>
    ''' 按条目类型生成一行控件，值改动直接写回条目对象。
    ''' </summary>
    Private Function BuildEntryRow(Entry As ModConfigEditor.ConfigEntry) As FrameworkElement
        Dim Card As New StackPanel With {.Margin = New Thickness(0, 0, 0, 10)}
        Dim Grid As New Grid
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(250)})
        Grid.ColumnDefinitions.Add(New ColumnDefinition)
        Grid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(190)})

        Dim KeyPanel As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center}
        Dim KeyLabel As String = ModConfigZh.KeyLabel(Entry.KeyPath)
        If KeyLabel = "" Then
            KeyPanel.Children.Add(New TextBlock With {
                .Text = Entry.KeyPath, .FontSize = 13,
                .TextTrimming = TextTrimming.CharacterEllipsis, .ToolTip = Entry.KeyPath,
                .Foreground = TryCast(Application.Current.Resources("ColorBrush1"), Brush)})
        Else
            KeyPanel.Children.Add(New TextBlock With {
                .Text = KeyLabel, .FontSize = 13,
                .TextTrimming = TextTrimming.CharacterEllipsis, .ToolTip = KeyLabel,
                .Foreground = TryCast(Application.Current.Resources("ColorBrush1"), Brush)})
            KeyPanel.Children.Add(New TextBlock With {
                .Text = Entry.KeyPath, .FontSize = 12, .Margin = New Thickness(0, 2, 0, 0),
                .TextTrimming = TextTrimming.CharacterEllipsis, .ToolTip = Entry.KeyPath,
                .Foreground = TryCast(Application.Current.Resources("ColorBrushGray2"), Brush)})
        End If
        Grid.Children.Add(KeyPanel)

        Dim Editor As New Grid
        Grid.SetColumn(Editor, 1)
        Grid.Children.Add(Editor)

        Dim Candidates As List(Of String) = ModConfigEditor.Candidates(Entry)
        Select Case Entry.Kind
            Case ModConfigEditor.EntryKind.BoolKind
                Dim Check As New MyCheckBox With {
                    .Text = "", .Height = 22, .VerticalAlignment = VerticalAlignment.Center,
                    .Checked = Entry.Value.Equals("true", StringComparison.OrdinalIgnoreCase)}
                AddHandler Check.Change, Sub(Sender2 As Object, User As Boolean)
                                             Entry.Value = If(Check.Checked, "true", "false")
                                         End Sub
                Editor.Children.Add(Check)
                Controls(Entry.KeyPath) = Check
            Case Else
                If Candidates.Count >= 2 Then
                    '注释里列了可选值，用下拉框代替输入框
                    Dim Combo As New MyComboBox With {
                        .Height = 30, .VerticalAlignment = VerticalAlignment.Center,
                        .Margin = New Thickness(0, 0, 12, 0)}
                    For Each Candidate In Candidates
                        Dim CandidateLabel As String = ModConfigZh.ValueLabel(Candidate)
                        Dim Content As String = If(CandidateLabel = "", Candidate, CandidateLabel & "（" & Candidate & "）")
                        Combo.Items.Add(New MyComboBoxItem With {.Content = Content, .Tag = Candidate})
                    Next
                    Dim CurrentIndex As Integer = Candidates.FindIndex(
                        Function(V) String.Equals(V, Entry.Value.Trim(""""c), StringComparison.OrdinalIgnoreCase))
                    Combo.SelectedIndex = If(CurrentIndex >= 0, CurrentIndex, 0)
                    If CurrentIndex < 0 Then Entry.Value = Candidates(0)
                    AddHandler Combo.SelectionChanged, Sub(Sender2 As Object, E2 As SelectionChangedEventArgs)
                                                           Dim Item = TryCast(Combo.SelectedItem, MyComboBoxItem)
                                                           If Item IsNot Nothing Then Entry.Value = Item.Tag.ToString()
                                                       End Sub
                    Editor.Children.Add(Combo)
                    Controls(Entry.KeyPath) = Combo
                Else
                    Dim Box As New MyTextBox With {
                        .Text = Entry.Value, .Height = 30, .VerticalAlignment = VerticalAlignment.Center,
                        .Margin = New Thickness(0, 0, 12, 0)}
                    AddHandler Box.TextChanged, Sub(Sender2 As Object, E2 As TextChangedEventArgs)
                                                    Entry.Value = Box.Text
                                                End Sub
                    Editor.Children.Add(Box)
                    Controls(Entry.KeyPath) = Box
                End If
        End Select

        Dim HintPanel As New StackPanel With {
            .VerticalAlignment = VerticalAlignment.Center, .Margin = New Thickness(12, 0, 0, 0)}
        Dim ValueLabel As String = ModConfigZh.ValueLabel(Entry.Value)
        If ValueLabel <> "" Then
            HintPanel.Children.Add(New TextBlock With {
                .Text = "当前值：" & ValueLabel, .FontSize = 12,
                .TextTrimming = TextTrimming.CharacterEllipsis,
                .ToolTip = ValueLabel,
                .Foreground = TryCast(Application.Current.Resources("ColorBrush2"), Brush)})
        End If
        If Entry.Comment <> "" Then
            HintPanel.Children.Add(New TextBlock With {
                .Text = Entry.Comment, .FontSize = 12,
                .Margin = If(ValueLabel = "", New Thickness(0), New Thickness(0, 2, 0, 0)),
                .TextTrimming = TextTrimming.CharacterEllipsis, .ToolTip = Entry.Comment,
                .Foreground = TryCast(Application.Current.Resources("ColorBrushGray2"), Brush)})
        End If
        Grid.SetColumn(HintPanel, 2)
        Grid.Children.Add(HintPanel)

        Card.Children.Add(Grid)
        Return Card
    End Function

    ''' <summary>
    ''' 把控件里的值提交回文件并保存，保存前自动备份。
    ''' </summary>
    Private Sub SaveCurrent()
        If Current Is Nothing Then
            LabState.Text = "没有打开的文件"
            Return
        End If
        Try
            Dim BackupPath As String = ModConfigEditor.Backup(Current)
            Dim ErrorText As String = ModConfigEditor.Save(Current)
            If ErrorText IsNot Nothing Then
                LabState.Text = "保存失败：" & ErrorText
                Hint("保存失败：" & ErrorText, HintType.Red)
                Return
            End If
            LabState.Text = "已保存" & If(BackupPath Is Nothing, "", "，备份在 " & IO.Path.GetFileName(BackupPath))
            Hint("配置已保存", HintType.Green)
        Catch ex As Exception
            Logger.Warn(ex, "保存配置失败")
            LabState.Text = "保存失败：" & ex.Message
        End Try
    End Sub

    ''' <summary>
    ''' 恢复到打开时的值。
    ''' </summary>
    Private Sub ResetCurrent()
        If Current Is Nothing Then Return
        ModConfigEditor.ResetToBaseline(Current)
        For Each Entry In Current.Entries
            Dim Control As FrameworkElement = Nothing
            If Not Controls.TryGetValue(Entry.KeyPath, Control) Then Continue For
            If TypeOf Control Is MyCheckBox Then
                CType(Control, MyCheckBox).Checked = Entry.Value.Equals("true", StringComparison.OrdinalIgnoreCase)
            ElseIf TypeOf Control Is MyTextBox Then
                CType(Control, MyTextBox).Text = Entry.Value
            ElseIf TypeOf Control Is MyComboBox Then
                Dim Combo As MyComboBox = CType(Control, MyComboBox)
                For Index = 0 To Combo.Items.Count - 1
                    Dim Item = TryCast(Combo.Items(Index), MyComboBoxItem)
                    If Item IsNot Nothing AndAlso String.Equals(Item.Tag.ToString(), Entry.Value, StringComparison.OrdinalIgnoreCase) Then
                        Combo.SelectedIndex = Index
                        Exit For
                    End If
                Next
            End If
        Next
        LabState.Text = "已恢复到打开时的值，记得点保存"
        Hint("已恢复默认值", HintType.Blue)
    End Sub

    ''' <summary>
    ''' 检查格式问题。
    ''' </summary>
    Private Sub CheckCurrent()
        If Current Is Nothing Then Return
        Dim Issues As List(Of String) = ModConfigEditor.Check(Current)
        If Not Issues.Any() Then
            LabState.Text = "格式检查通过，没有发现问题"
            Hint("格式检查通过", HintType.Green)
            Return
        End If
        LabState.Text = "发现 " & Issues.Count & " 个问题：" & vbCrLf & String.Join(vbCrLf, Issues.Take(8))
    End Sub

    ''' <summary>
    ''' 列出与打开时不同的条目。
    ''' </summary>
    Private Sub ShowDiff()
        If Current Is Nothing Then Return
        Dim Changes As List(Of String) = ModConfigEditor.Diff(Current)
        If Not Changes.Any() Then
            LabState.Text = "没有改动"
            Hint("没有检测到改动", HintType.Blue)
            Return
        End If
        LabState.Text = "共 " & Changes.Count & " 处改动：" & vbCrLf & String.Join(vbCrLf, Changes.Take(10))
    End Sub

    ''' <summary>
    ''' 用原始文本模式编辑，适用于无法摊平的格式。
    ''' </summary>
    Private Sub ShowRaw()
        If Current Is Nothing Then
            LabState.Text = "没有打开的文件"
            Return
        End If
        Try
            Dim Frm As New FrmConfigRaw(Current)
            Frm.Owner = FrmMain
            If Frm.ShowDialog() = True Then OpenFile(Current.Path)
        Catch ex As Exception
            Logger.Warn(ex, "打开原始文本编辑器失败")
            LabState.Text = "打开失败：" & ex.Message
        End Try
    End Sub

End Class