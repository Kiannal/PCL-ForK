Imports System.Windows.Media
Imports System.Windows.Media.Imaging
Imports System.Windows.Media.Media3D

Public Module ModSkinPreview

    Public Const PitchLimit As Double = 85
    Public YawRotation As AxisAngleRotation3D = Nothing
    Public PitchRotation As AxisAngleRotation3D = Nothing

    Public Sub Clear(Target As Viewport3D)
        Target.Children.Clear()
        YawRotation = Nothing
        PitchRotation = Nothing
    End Sub

    ''' <summary>
    ''' 按屏幕位移旋转模型：水平拖动绕世界 Y 轴旋转，垂直拖动绕屏幕水平轴俯仰。
    ''' </summary>
    Public Sub RotateBy(DX As Double, DY As Double)
        If YawRotation Is Nothing OrElse PitchRotation Is Nothing Then Return
        YawRotation.Angle = NormalizeYaw(YawRotation.Angle + DX * 0.5)
        PitchRotation.Angle = Math.Max(-PitchLimit, Math.Min(PitchLimit, PitchRotation.Angle + DY * 0.5))
    End Sub

    ''' <summary>
    ''' 重置预览视角。
    ''' </summary>
    Public Sub ResetRotation(Optional Yaw As Double = -20, Optional Pitch As Double = 0)
        If YawRotation Is Nothing OrElse PitchRotation Is Nothing Then Return
        YawRotation.Angle = NormalizeYaw(Yaw)
        PitchRotation.Angle = Math.Max(-PitchLimit, Math.Min(PitchLimit, Pitch))
    End Sub

    Private Function NormalizeYaw(Angle As Double) As Double
        Dim Result As Double = ((Angle + 180) Mod 360 + 360) Mod 360 - 180
        If Result = -180 AndAlso Angle > 0 Then Result = 180
        Return Result
    End Function

    Public Sub ShowSkin(Image As BitmapImage, Slim As Boolean, Target As Viewport3D,
                        Optional Cape As BitmapImage = Nothing, Optional ShowElytra As Boolean = False,
                        Optional DefaultElytra As BitmapImage = Nothing, Optional InitialYaw As Double = -20, Optional InitialPitch As Double = 0)
        Target.Children.Clear()
        Try
            Dim TexW As Integer = If(Image.PixelWidth > 0, Image.PixelWidth, 64)
            Dim TexH As Integer = If(Image.PixelHeight > 0, Image.PixelHeight, 64)
            Dim Texture As BitmapImage = MakeSharpTexture(Image)
            Dim Group As New Model3DGroup
            Group.Children.Add(New AmbientLight(Color.FromRgb(200, 200, 205)))
            Group.Children.Add(New DirectionalLight(Colors.White, New Vector3D(-0.5, -0.7, -0.9)))
            Group.Children.Add(New DirectionalLight(Color.FromRgb(80, 80, 90), New Vector3D(0.6, 0.3, 0.6)))

            Dim IsLegacy As Boolean = Image.PixelHeight <= 32
            Dim ArmW As Double = If(Slim AndAlso Not IsLegacy, 3.0, 4.0)
            Dim ArmX As Double = 4.0 + ArmW / 2.0

            AddBox(Group, Texture, TexW, TexH, 0, 28, 0, 8, 8, 8,
                   New Rect(8, 8, 8, 8), New Rect(24, 8, 8, 8), New Rect(16, 8, 8, 8), New Rect(0, 8, 8, 8), New Rect(8, 0, 8, 8), New Rect(16, 0, 8, 8))
            AddBox(Group, Texture, TexW, TexH, 0, 18, 0, 8, 12, 4,
                   New Rect(20, 20, 8, 12), New Rect(32, 20, 8, 12), New Rect(16, 20, 4, 12), New Rect(28, 20, 4, 12), New Rect(20, 16, 8, 4), New Rect(28, 16, 8, 4))
            If Slim AndAlso Not IsLegacy Then
                AddBox(Group, Texture, TexW, TexH, ArmX, 18, 0, ArmW, 12, 4,
                       New Rect(44, 20, 3, 12), New Rect(51, 20, 3, 12), New Rect(40, 20, 4, 12), New Rect(47, 20, 4, 12), New Rect(44, 16, 3, 4), New Rect(47, 16, 3, 4))
            Else
                AddBox(Group, Texture, TexW, TexH, ArmX, 18, 0, ArmW, 12, 4,
                       New Rect(44, 20, 4, 12), New Rect(52, 20, 4, 12), New Rect(40, 20, 4, 12), New Rect(48, 20, 4, 12), New Rect(44, 16, 4, 4), New Rect(48, 16, 4, 4))
            End If
            If IsLegacy Then
                AddBox(Group, Texture, TexW, TexH, -ArmX, 18, 0, ArmW, 12, 4,
                       New Rect(44, 20, 4, 12), New Rect(52, 20, 4, 12), New Rect(40, 20, 4, 12), New Rect(48, 20, 4, 12), New Rect(44, 16, 4, 4), New Rect(48, 16, 4, 4))
                AddBox(Group, Texture, TexW, TexH, 2, 6, 0, 4, 12, 4,
                       New Rect(4, 20, 4, 12), New Rect(12, 20, 4, 12), New Rect(0, 20, 4, 12), New Rect(8, 20, 4, 12), New Rect(4, 16, 4, 4), New Rect(8, 16, 4, 4))
                AddBox(Group, Texture, TexW, TexH, -2, 6, 0, 4, 12, 4,
                       New Rect(4, 20, 4, 12), New Rect(12, 20, 4, 12), New Rect(0, 20, 4, 12), New Rect(8, 20, 4, 12), New Rect(4, 16, 4, 4), New Rect(8, 16, 4, 4))
            Else
                If Slim Then
                    AddBox(Group, Texture, TexW, TexH, -ArmX, 18, 0, ArmW, 12, 4,
                           New Rect(36, 52, 3, 12), New Rect(43, 52, 3, 12), New Rect(32, 52, 4, 12), New Rect(39, 52, 4, 12), New Rect(36, 48, 3, 4), New Rect(39, 48, 3, 4))
                Else
                    AddBox(Group, Texture, TexW, TexH, -ArmX, 18, 0, ArmW, 12, 4,
                           New Rect(36, 52, 4, 12), New Rect(44, 52, 4, 12), New Rect(32, 52, 4, 12), New Rect(40, 52, 4, 12), New Rect(36, 48, 4, 4), New Rect(40, 48, 4, 4))
                End If
                AddBox(Group, Texture, TexW, TexH, 2, 6, 0, 4, 12, 4,
                       New Rect(4, 20, 4, 12), New Rect(12, 20, 4, 12), New Rect(0, 20, 4, 12), New Rect(8, 20, 4, 12), New Rect(4, 16, 4, 4), New Rect(8, 16, 4, 4))
                AddBox(Group, Texture, TexW, TexH, -2, 6, 0, 4, 12, 4,
                       New Rect(20, 52, 4, 12), New Rect(28, 52, 4, 12), New Rect(16, 52, 4, 12), New Rect(24, 52, 4, 12), New Rect(20, 48, 4, 4), New Rect(24, 48, 4, 4))
            End If

            '披风 / 鞘翅模型
            If ShowElytra Then
                Dim WingTex As BitmapImage = Nothing
                If Cape IsNot Nothing AndAlso HasElytraPixels(Cape) Then
                    WingTex = Cape
                ElseIf DefaultElytra IsNot Nothing Then
                    WingTex = DefaultElytra
                ElseIf Cape IsNot Nothing Then
                    WingTex = Cape
                End If
                If WingTex IsNot Nothing Then
                    Dim WingW As Integer = If(WingTex.PixelWidth > 0, WingTex.PixelWidth, 64)
                    Dim WingH As Integer = If(WingTex.PixelHeight > 0, WingTex.PixelHeight, 32)
                    AddElytra(Group, MakeSharpTexture(WingTex), WingW, WingH)
                End If
            ElseIf Cape IsNot Nothing Then
                Dim CapeW As Integer = If(Cape.PixelWidth > 0, Cape.PixelWidth, 64)
                Dim CapeH As Integer = If(Cape.PixelHeight > 0, Cape.PixelHeight, 32)
                AddCape(Group, MakeSharpTexture(Cape), CapeW, CapeH)
            End If

            YawRotation = New AxisAngleRotation3D(New Vector3D(0, 1, 0), NormalizeYaw(InitialYaw))
            PitchRotation = New AxisAngleRotation3D(New Vector3D(1, 0, 0), Math.Max(-PitchLimit, Math.Min(PitchLimit, InitialPitch)))
            Dim Transforms As New Transform3DGroup
            '先绕模型竖直轴偏航，再绕屏幕水平轴俯仰，最后把模型中心移到原点，避免侧看时上下拖动变成侧翻
            Transforms.Children.Add(New RotateTransform3D(YawRotation) With {.CenterX = 0, .CenterY = 16, .CenterZ = 0})
            Transforms.Children.Add(New RotateTransform3D(PitchRotation) With {.CenterX = 0, .CenterY = 16, .CenterZ = 0})
            Transforms.Children.Add(New TranslateTransform3D(0, -16, 0))
            Group.Transform = Transforms

            Target.Children.Add(New ModelVisual3D With {.Content = Group})
            Target.Camera = New PerspectiveCamera(New Point3D(0, 0, 64), New Vector3D(0, 0, -64), New Vector3D(0, 1, 0), 30)
        Catch ex As Exception
            Logger.Warn(ex, "生成皮肤预览失败")
        End Try
    End Sub

    Private Function MakeSharpTexture(Source As BitmapImage) As BitmapImage
        Try
            If Source.UriSource Is Nothing Then Return Source
            Dim Path As String = Source.UriSource.LocalPath
            If Path <> "" AndAlso IO.File.Exists(Path) Then
                Using Src As New System.Drawing.Bitmap(Path)
                    Return UpscaleTexture(Src)
                End Using
            End If
            If Source.UriSource.IsAbsoluteUri AndAlso Source.UriSource.Scheme = "pack" Then
                Dim ResourceStream As System.Windows.Resources.StreamResourceInfo = System.Windows.Application.GetResourceStream(Source.UriSource)
                If ResourceStream IsNot Nothing AndAlso ResourceStream.Stream IsNot Nothing Then
                    Using Src As New System.Drawing.Bitmap(ResourceStream.Stream)
                        Return UpscaleTexture(Src)
                    End Using
                End If
            End If
            Return Source
        Catch ex As Exception
            Return Source
        End Try
    End Function

    Private Function UpscaleTexture(Src As System.Drawing.Bitmap) As BitmapImage
        Dim W As Integer = Src.Width * 16
        Dim H As Integer = Src.Height * 16
        Using Dst As New System.Drawing.Bitmap(W, H)
            Using G As System.Drawing.Graphics = System.Drawing.Graphics.FromImage(Dst)
                G.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor
                G.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half
                G.DrawImage(Src, 0, 0, W, H)
            End Using
            Using Ms As New IO.MemoryStream
                Dst.Save(Ms, System.Drawing.Imaging.ImageFormat.Png)
                Ms.Position = 0
                Dim Result As New BitmapImage
                Result.BeginInit()
                Result.CacheOption = BitmapCacheOption.OnLoad
                Result.StreamSource = Ms
                Result.EndInit()
                Result.Freeze()
                Return Result
            End Using
        End Using
    End Function

    Private Sub AddBox(Group As Model3DGroup, Image As BitmapImage, TexW As Integer, TexH As Integer, X As Double, Y As Double, Z As Double,
                       W As Double, H As Double, D As Double,
                       Front As Rect, Back As Rect, Right As Rect, Left As Rect, Top As Rect, Bottom As Rect,
                       Optional FlipU As Boolean = False)
        Dim Hx As Double = W / 2, Hy As Double = H / 2, Hz As Double = D / 2
        AddFace(Group, Image, TexW, TexH,
                New Point3D(X - Hx, Y - Hy, Z + Hz), New Point3D(X + Hx, Y - Hy, Z + Hz),
                New Point3D(X + Hx, Y + Hy, Z + Hz), New Point3D(X - Hx, Y + Hy, Z + Hz), Front, FlipU)
        AddFace(Group, Image, TexW, TexH,
                New Point3D(X + Hx, Y - Hy, Z - Hz), New Point3D(X - Hx, Y - Hy, Z - Hz),
                New Point3D(X - Hx, Y + Hy, Z - Hz), New Point3D(X + Hx, Y + Hy, Z - Hz), Back, FlipU)
        AddFace(Group, Image, TexW, TexH,
                New Point3D(X + Hx, Y - Hy, Z - Hz), New Point3D(X + Hx, Y - Hy, Z + Hz),
                New Point3D(X + Hx, Y + Hy, Z + Hz), New Point3D(X + Hx, Y + Hy, Z - Hz), Right, FlipU)
        AddFace(Group, Image, TexW, TexH,
                New Point3D(X - Hx, Y - Hy, Z + Hz), New Point3D(X - Hx, Y - Hy, Z - Hz),
                New Point3D(X - Hx, Y + Hy, Z - Hz), New Point3D(X - Hx, Y + Hy, Z + Hz), Left, FlipU)
        AddFace(Group, Image, TexW, TexH,
                New Point3D(X - Hx, Y + Hy, Z + Hz), New Point3D(X + Hx, Y + Hy, Z + Hz),
                New Point3D(X + Hx, Y + Hy, Z - Hz), New Point3D(X - Hx, Y + Hy, Z - Hz), Top, FlipU)
        AddFace(Group, Image, TexW, TexH,
                New Point3D(X - Hx, Y - Hy, Z - Hz), New Point3D(X + Hx, Y - Hy, Z - Hz),
                New Point3D(X + Hx, Y - Hy, Z + Hz), New Point3D(X - Hx, Y - Hy, Z + Hz), Bottom, FlipU)
    End Sub

    Private Sub AddCape(Group As Model3DGroup, Image As BitmapImage, TexW As Integer, TexH As Integer)
        Dim Sx As Double = If(TexW > 0, TexW / 64.0, 1.0)
        Dim Sy As Double = If(TexH > 0, TexH / 32.0, 1.0)
        Dim Segments As Integer = 8
        Dim HalfWidth As Double = 5.0
        Dim TopY As Double = 24.0
        Dim CapeHeight As Double = 16.0
        Dim Thickness As Double = 1.0
        '披风从肩部自然向后垂落：顶部贴近背部，越往下摆越向后弯
        Dim InnerZ As Func(Of Double, Double) = Function(T As Double) -2.0 - 0.2 * T - 1.9 * T * T
        Dim OuterZ As Func(Of Double, Double) = Function(T As Double) InnerZ(T) - Thickness
        Dim YAt As Func(Of Double, Double) = Function(T As Double) TopY - CapeHeight * T
        Dim SegmentHeight As Double = CapeHeight / Segments

        For I As Integer = 0 To Segments - 1
            Dim T0 As Double = I / CDbl(Segments)
            Dim T1 As Double = (I + 1) / CDbl(Segments)
            Dim Y0 As Double = YAt(T0), Y1 As Double = YAt(T1)
            Dim ZI0 As Double = InnerZ(T0), ZI1 As Double = InnerZ(T1)
            Dim ZO0 As Double = OuterZ(T0), ZO1 As Double = OuterZ(T1)
            Dim V0 As Double = 1 + CapeHeight * T0
            Dim Outer As Rect = ScaleUv(New Rect(1, V0, 10, SegmentHeight), Sx, Sy)
            Dim Inner As Rect = ScaleUv(New Rect(12, V0, 10, SegmentHeight), Sx, Sy)
            Dim SidePos As Rect = ScaleUv(New Rect(0, V0, 1, SegmentHeight), Sx, Sy)
            Dim SideNeg As Rect = ScaleUv(New Rect(11, V0, 1, SegmentHeight), Sx, Sy)

            '外侧面（从背后可见）
            AddFace(Group, Image, TexW, TexH,
                    New Point3D(HalfWidth, Y1, ZO1), New Point3D(-HalfWidth, Y1, ZO1),
                    New Point3D(-HalfWidth, Y0, ZO0), New Point3D(HalfWidth, Y0, ZO0), Outer)
            '内侧面（贴近身体的一侧）
            AddFace(Group, Image, TexW, TexH,
                    New Point3D(-HalfWidth, Y1, ZI1), New Point3D(HalfWidth, Y1, ZI1),
                    New Point3D(HalfWidth, Y0, ZI0), New Point3D(-HalfWidth, Y0, ZI0), Inner)
            '右侧面（x+）
            AddFace(Group, Image, TexW, TexH,
                    New Point3D(HalfWidth, Y1, ZO1), New Point3D(HalfWidth, Y1, ZI1),
                    New Point3D(HalfWidth, Y0, ZI0), New Point3D(HalfWidth, Y0, ZO0), SidePos)
            '左侧面（x-）
            AddFace(Group, Image, TexW, TexH,
                    New Point3D(-HalfWidth, Y1, ZI1), New Point3D(-HalfWidth, Y1, ZO1),
                    New Point3D(-HalfWidth, Y0, ZO0), New Point3D(-HalfWidth, Y0, ZI0), SideNeg)
        Next

        '上下封口
        Dim TopRect As Rect = ScaleUv(New Rect(1, 0, 10, 1), Sx, Sy)
        Dim BottomRect As Rect = ScaleUv(New Rect(11, 0, 10, 1), Sx, Sy)
        AddFace(Group, Image, TexW, TexH,
                New Point3D(-HalfWidth, TopY, InnerZ(0)), New Point3D(HalfWidth, TopY, InnerZ(0)),
                New Point3D(HalfWidth, TopY, OuterZ(0)), New Point3D(-HalfWidth, TopY, OuterZ(0)), TopRect)
        Dim BottomY As Double = TopY - CapeHeight
        AddFace(Group, Image, TexW, TexH,
                New Point3D(-HalfWidth, BottomY, OuterZ(1)), New Point3D(HalfWidth, BottomY, OuterZ(1)),
                New Point3D(HalfWidth, BottomY, InnerZ(1)), New Point3D(-HalfWidth, BottomY, InnerZ(1)), BottomRect)
    End Sub

    Private Sub AddElytra(Group As Model3DGroup, Image As BitmapImage, TexW As Integer, TexH As Integer)
        Dim Sx As Double = If(TexW > 0, TexW / 64.0, 1.0)
        Dim Sy As Double = If(TexH > 0, TexH / 32.0, 1.0)
        Dim Outer As Rect = ScaleUv(New Rect(36, 2, 10, 20), Sx, Sy)
        Dim Inner As Rect = ScaleUv(New Rect(24, 2, 10, 20), Sx, Sy)
        Dim SideA As Rect = ScaleUv(New Rect(22, 2, 2, 20), Sx, Sy)
        Dim SideB As Rect = ScaleUv(New Rect(34, 2, 2, 20), Sx, Sy)
        Dim Top As Rect = ScaleUv(New Rect(24, 0, 10, 2), Sx, Sy)
        Dim Bottom As Rect = ScaleUv(New Rect(34, 0, 10, 2), Sx, Sy)
        AddWing(Group, Image, TexW, TexH, -5, -10, -1, 12, 22, 4, Inner, Outer, SideB, SideA, Top, Bottom, 15, 5, False)
        AddWing(Group, Image, TexW, TexH, 5, -10, -1, 12, 22, 4, Inner, Outer, SideA, SideB, Top, Bottom, -15, -5, True)
    End Sub

    Private Sub AddWing(Group As Model3DGroup, Image As BitmapImage, TexW As Integer, TexH As Integer,
                        X As Double, Y As Double, Z As Double, W As Double, H As Double, D As Double,
                        Front As Rect, Back As Rect, Right As Rect, Left As Rect, Top As Rect, Bottom As Rect,
                        ZAngle As Double, PivotX As Double, FlipU As Boolean)
        Dim WingGroup As New Model3DGroup
        AddBox(WingGroup, Image, TexW, TexH, X, Y, Z, W, H, D, Front, Back, Right, Left, Top, Bottom, FlipU)
        Dim Transforms As New Transform3DGroup
        '与原版一致：先绕 X 轴前倾 15°，再绕 Z 轴展开，最后平移到肩部
        Transforms.Children.Add(New RotateTransform3D(New AxisAngleRotation3D(New Vector3D(1, 0, 0), 15)))
        Transforms.Children.Add(New RotateTransform3D(New AxisAngleRotation3D(New Vector3D(0, 0, 1), ZAngle)))
        Transforms.Children.Add(New TranslateTransform3D(PivotX, 24, -0.125))
        WingGroup.Transform = Transforms
        Group.Children.Add(WingGroup)
    End Sub

    Private Function ScaleUv(R As Rect, Sx As Double, Sy As Double) As Rect
        Return New Rect(R.X * Sx, R.Y * Sy, R.Width * Sx, R.Height * Sy)
    End Function

    Private Function HasElytraPixels(Image As BitmapImage) As Boolean
        Try
            If Image Is Nothing OrElse Image.UriSource Is Nothing Then Return True
            Dim Path As String = Image.UriSource.LocalPath
            If Path = "" OrElse Not IO.File.Exists(Path) Then Return True
            Using Bmp As New System.Drawing.Bitmap(Path)
                Dim X0 As Integer = Math.Max(0, CInt(Math.Floor(22 * Bmp.Width / 64.0)))
                Dim X1 As Integer = Math.Min(Bmp.Width - 1, CInt(Math.Ceiling(47 * Bmp.Width / 64.0)))
                Dim Y1 As Integer = Math.Min(Bmp.Height - 1, CInt(Math.Ceiling(23 * Bmp.Height / 32.0)))
                For Y As Integer = 0 To Y1
                    For X As Integer = X0 To X1
                        If Bmp.GetPixel(X, Y).A > 20 Then Return True
                    Next
                Next
            End Using
            Return False
        Catch ex As Exception
            Return True
        End Try
    End Function

    Private Sub AddFace(Group As Model3DGroup, Image As BitmapImage, TexW As Integer, TexH As Integer,
                        P1 As Point3D, P2 As Point3D, P3 As Point3D, P4 As Point3D, Uv As Rect, Optional FlipU As Boolean = False)
        Dim W As Double = If(TexW > 0, TexW, 64)
        Dim H As Double = If(TexH > 0, TexH, 64)
        Dim U As Double = Uv.X / W
        Dim V As Double = Uv.Y / H
        Dim S As Double = Uv.Width / W
        Dim T As Double = Uv.Height / H
        Dim Brush As New ImageBrush(Image) With {
            .Viewbox = New Rect(U, V, S, T),
            .ViewboxUnits = BrushMappingMode.RelativeToBoundingBox,
            .Viewport = New Rect(0, 0, 1, 1),
            .ViewportUnits = BrushMappingMode.RelativeToBoundingBox,
            .Stretch = Stretch.Fill}
        Dim Mat As New DiffuseMaterial(Brush)
        Dim Mesh As New MeshGeometry3D
        Mesh.Positions.Add(P1)
        Mesh.Positions.Add(P2)
        Mesh.Positions.Add(P3)
        Mesh.Positions.Add(P4)
        If FlipU Then
            Mesh.TextureCoordinates.Add(New Point(1, 1))
            Mesh.TextureCoordinates.Add(New Point(0, 1))
            Mesh.TextureCoordinates.Add(New Point(0, 0))
            Mesh.TextureCoordinates.Add(New Point(1, 0))
        Else
            Mesh.TextureCoordinates.Add(New Point(0, 1))
            Mesh.TextureCoordinates.Add(New Point(1, 1))
            Mesh.TextureCoordinates.Add(New Point(1, 0))
            Mesh.TextureCoordinates.Add(New Point(0, 0))
        End If
        Mesh.TriangleIndices.Add(0)
        Mesh.TriangleIndices.Add(1)
        Mesh.TriangleIndices.Add(2)
        Mesh.TriangleIndices.Add(0)
        Mesh.TriangleIndices.Add(2)
        Mesh.TriangleIndices.Add(3)
        Group.Children.Add(New GeometryModel3D(Mesh, Mat) With {.BackMaterial = Mat})
    End Sub

End Module
