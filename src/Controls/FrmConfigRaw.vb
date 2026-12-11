Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media

''' <summary>
''' 配置文件的原始文本编辑器：用于无法摊平成控件的格式。
''' </summary>
Public Class FrmConfigRaw
    Inherits Window

    Private ReadOnly Target As ModConfigEditor.ConfigFile
    Private ReadOnly Editor As New MyTextBox

    Public Sub New(File As ModConfigEditor.ConfigFile)
        Me.Target = File
        Title = "原始文本编辑 - " & File.FileName
        Width = 880
        Height = 640
        WindowStartupLocation = WindowStartupLocation.CenterOwner
        Background = TryCast(Application.Current.Resources("ColorBrushBg0"), Brush)
        FontFamily = New FontFamily("Microsoft YaHei UI, Segoe UI Variable, Segoe UI")
        BuildUi()
    End Sub

    Private Sub BuildUi()
        Dim Root As New Grid With {.Margin = New Thickness(20)}
        Root.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
        Root.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(1, GridUnitType.Star)})
        Root.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})

        Root.Children.Add(New TextBlock With {
            .Text = Target.Path, .FontSize = 13, .TextTrimming = TextTrimming.CharacterEllipsis,
            .Margin = New Thickness(0, 0, 0, 12),
            .Foreground = TryCast(Application.Current.Resources("ColorBrushGray2"), Brush)})

        Editor.Text = Target.Raw
        Editor.FontFamily = New FontFamily("Consolas, Cascadia Mono, Courier New")
        Editor.FontSize = 13
        Editor.AcceptsReturn = True
        Editor.AcceptsTab = True
        Editor.VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        Editor.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
        Editor.TextWrapping = TextWrapping.NoWrap
        Grid.SetRow(Editor, 1)
        Root.Children.Add(Editor)

        Dim Foot As New StackPanel With {
            .Orientation = Orientation.Horizontal,
            .HorizontalAlignment = HorizontalAlignment.Right,
            .Margin = New Thickness(0, 12, 0, 0)}
        Dim BtnCancel As New MyButton With {.Text = "取消", .MinWidth = 88}
        Dim BtnSave As New MyButton With {.Text = "保存", .MinWidth = 88, .Margin = New Thickness(12, 0, 0, 0), .ColorType = MyButton.ColorState.Highlight}
        AddHandler BtnCancel.Click, Sub(Sender As Object, E As MouseButtonEventArgs) DialogResult = False
        AddHandler BtnSave.Click, Sub(Sender As Object, E As MouseButtonEventArgs)
                                      Try
                                          IO.File.WriteAllText(Target.Path, Editor.Text, Global.System.Text.Encoding.UTF8)
                                          Logger.Info($"已通过原始文本模式保存配置：{Target.Path}")
                                          DialogResult = True
                                      Catch ex As Exception
                                          Logger.Warn(ex, "原始文本保存失败")
                                          Hint("保存失败：" & ex.Message, HintType.Red)
                                      End Try
                                  End Sub
        Foot.Children.Add(BtnCancel)
        Foot.Children.Add(BtnSave)
        Grid.SetRow(Foot, 2)
        Root.Children.Add(Foot)

        Content = Root
    End Sub

End Class