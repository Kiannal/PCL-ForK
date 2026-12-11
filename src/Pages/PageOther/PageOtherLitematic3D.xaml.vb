Imports System.Windows.Media.Media3D

''' <summary>
''' 3D 预览页：单独承载投影的 3D 视口、层级切换与截图导出。
''' </summary>
Public Class PageOtherLitematic3D

    Private Info As ModLitematic.LitematicInfo = Nothing
    Private Yaw As Double = 40
    Private Pitch As Double = 28
    Private Distance As Double = 120

    Private IsDragging As Boolean = False
    Private LastMousePoint As Point
    Private IsLoading As Boolean = False
    Private IsFillingLayer As Boolean = False
    Private SceneLayer As Integer = -1

    ''' <summary>
    ''' 由投影库页移交的待加载文件，页面打开后自动载入。
    ''' </summary>
    Public Shared PendingPath As String = ""

    Public Shared Sub OpenWith(FilePath As String)
        PendingPath = FilePath
        Try
            FrmMain.PageChange(FormMain.PageType.Experiment, FormMain.PageSubType.OtherLitematic3D)
        Catch ex As Exception
            Logger.Warn(ex, "打开 3D 预览页失败")
        End Try
    End Sub

    Public Sub New()
        InitializeComponent()
        AddHandler BtnChoose.Click, Sub(sender, e) ChooseFile()
        AddHandler BtnReload.Click, Sub(sender, e)
                                        If Info IsNot Nothing Then LoadFile(Info.FilePath)
                                    End Sub
        AddHandler BtnResetView.Click, Sub(sender, e) ResetView()
        AddHandler PanViewport.MouseLeftButtonDown, Sub(sender, e)
                                                        IsDragging = True
                                                        LastMousePoint = e.GetPosition(PanViewport)
                                                        PanViewport.CaptureMouse()
                                                    End Sub
        AddHandler PanViewport.MouseLeftButtonUp, Sub(sender, e)
                                                      IsDragging = False
                                                      PanViewport.ReleaseMouseCapture()
                                                  End Sub
        AddHandler PanViewport.MouseMove, Sub(sender, e)
                                              If Not IsDragging Then Return
                                              Dim CurrentPoint As Point = e.GetPosition(PanViewport)
                                              Yaw -= (CurrentPoint.X - LastMousePoint.X) * 0.4
                                              Pitch += (CurrentPoint.Y - LastMousePoint.Y) * 0.4
                                              If Pitch > 89 Then Pitch = 89
                                              If Pitch < -89 Then Pitch = -89
                                              LastMousePoint = CurrentPoint
                                              UpdateCamera()
                                          End Sub
        AddHandler PanViewport.MouseWheel, Sub(sender, e)
                                               Dim Factor As Double = If(e.Delta > 0, 0.85, 1.18)
                                               Distance *= Factor
                                               If Distance < 8 Then Distance = 8
                                               If Distance > 5000 Then Distance = 5000
                                               UpdateCamera()
                                           End Sub
    End Sub

    Private Sub PageOtherLitematic3D_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        Try
            If PendingPath <> "" AndAlso FileUtils.Exists(PendingPath) Then
                Dim Target As String = PendingPath
                PendingPath = ""
                LoadFile(Target)
            ElseIf Info Is Nothing AndAlso Viewport.Children.Count = 0 Then
                ResetView()
            End If
        Catch ex As Exception
            Logger.Warn(ex, "初始化 3D 预览页失败")
        End Try
    End Sub

    Private Class MeshBuilder
        Public ReadOnly Positions As New List(Of Point3D)
        Public ReadOnly Normals As New List(Of Vector3D)
        Public ReadOnly Indices As New List(Of Integer)
        Public ReadOnly TextureCoordinates As New List(Of Point)
        Public Sub AddFace(X As Integer, Y As Integer, Z As Integer, Direction As Integer, UV As Point())
            Dim Corners As Point3D()
            Dim Normal As Vector3D
            Select Case Direction
                Case 0 '上
                    Corners = {New Point3D(X, Y + 1, Z), New Point3D(X, Y + 1, Z + 1), New Point3D(X + 1, Y + 1, Z + 1), New Point3D(X + 1, Y + 1, Z)}
                    Normal = New Vector3D(0, 1, 0)
                Case 1 '下
                    Corners = {New Point3D(X, Y, Z), New Point3D(X + 1, Y, Z), New Point3D(X + 1, Y, Z + 1), New Point3D(X, Y, Z + 1)}
                    Normal = New Vector3D(0, -1, 0)
                Case 2 '北
                    Corners = {New Point3D(X, Y, Z), New Point3D(X, Y + 1, Z), New Point3D(X + 1, Y + 1, Z), New Point3D(X + 1, Y, Z)}
                    Normal = New Vector3D(0, 0, -1)
                Case 3 '南
                    Corners = {New Point3D(X, Y, Z + 1), New Point3D(X + 1, Y, Z + 1), New Point3D(X + 1, Y + 1, Z + 1), New Point3D(X, Y + 1, Z + 1)}
                    Normal = New Vector3D(0, 0, 1)
                Case 4 '西
                    Corners = {New Point3D(X, Y, Z), New Point3D(X, Y, Z + 1), New Point3D(X, Y + 1, Z + 1), New Point3D(X, Y + 1, Z)}
                    Normal = New Vector3D(-1, 0, 0)
                Case Else '东
                    Corners = {New Point3D(X + 1, Y, Z), New Point3D(X + 1, Y + 1, Z), New Point3D(X + 1, Y + 1, Z + 1), New Point3D(X + 1, Y, Z + 1)}
                    Normal = New Vector3D(1, 0, 0)
            End Select
            Dim BaseIndex As Integer = Positions.Count
            For i = 0 To 3
                Positions.Add(Corners(i))
                Normals.Add(Normal)
                TextureCoordinates.Add(UV(i))
            Next
            Indices.Add(BaseIndex) : Indices.Add(BaseIndex + 1) : Indices.Add(BaseIndex + 2)
            Indices.Add(BaseIndex) : Indices.Add(BaseIndex + 2) : Indices.Add(BaseIndex + 3)
        End Sub
        Public Sub AddBoxFace(PX As Integer, PY As Integer, PZ As Integer, Box As BlockBox, Direction As Integer, UV As Point())
            Dim Corners As Point3D()
            Dim X0 As Double = PX + Box.X0, X1 As Double = PX + Box.X1
            Dim Y0 As Double = PY + Box.Y0, Y1 As Double = PY + Box.Y1
            Dim Z0 As Double = PZ + Box.Z0, Z1 As Double = PZ + Box.Z1
            Dim Normal As Vector3D
            Select Case Direction
                Case 0
                    Corners = {New Point3D(X0, Y1, Z0), New Point3D(X0, Y1, Z1), New Point3D(X1, Y1, Z1), New Point3D(X1, Y1, Z0)}
                    Normal = New Vector3D(0, 1, 0)
                Case 1
                    Corners = {New Point3D(X0, Y0, Z0), New Point3D(X1, Y0, Z0), New Point3D(X1, Y0, Z1), New Point3D(X0, Y0, Z1)}
                    Normal = New Vector3D(0, -1, 0)
                Case 2
                    Corners = {New Point3D(X0, Y0, Z0), New Point3D(X0, Y1, Z0), New Point3D(X1, Y1, Z0), New Point3D(X1, Y0, Z0)}
                    Normal = New Vector3D(0, 0, -1)
                Case 3
                    Corners = {New Point3D(X0, Y0, Z1), New Point3D(X1, Y0, Z1), New Point3D(X1, Y1, Z1), New Point3D(X0, Y1, Z1)}
                    Normal = New Vector3D(0, 0, 1)
                Case 4
                    Corners = {New Point3D(X0, Y0, Z0), New Point3D(X0, Y0, Z1), New Point3D(X0, Y1, Z1), New Point3D(X0, Y1, Z0)}
                    Normal = New Vector3D(-1, 0, 0)
                Case Else
                    Corners = {New Point3D(X1, Y0, Z0), New Point3D(X1, Y1, Z0), New Point3D(X1, Y1, Z1), New Point3D(X1, Y0, Z1)}
                    Normal = New Vector3D(1, 0, 0)
            End Select
            If Box.RotX <> 0 OrElse Box.RotY <> 0 OrElse Box.RotZ <> 0 Then
                Dim OriginPoint As New Point3D(PX + Box.RotOriginX, PY + Box.RotOriginY, PZ + Box.RotOriginZ)
                For i = 0 To 3
                    Corners(i) = RotatePoint(Corners(i), OriginPoint, Box.RotX, Box.RotY, Box.RotZ)
                Next
                Normal = RotateVector(Normal, Box.RotX, Box.RotY, Box.RotZ)
            End If
            Dim BaseIndex As Integer = Positions.Count
            For i = 0 To 3
                Positions.Add(Corners(i))
                Normals.Add(Normal)
                TextureCoordinates.Add(UV(i))
            Next
            Indices.Add(BaseIndex) : Indices.Add(BaseIndex + 1) : Indices.Add(BaseIndex + 2)
            Indices.Add(BaseIndex) : Indices.Add(BaseIndex + 2) : Indices.Add(BaseIndex + 3)
        End Sub
        Private Shared Function RotatePoint(P As Point3D, Origin As Point3D, RX As Double, RY As Double, RZ As Double) As Point3D
            Dim X As Double = P.X - Origin.X, Y As Double = P.Y - Origin.Y, Z As Double = P.Z - Origin.Z
            If RX <> 0 Then
                Dim Rad As Double = RX * Math.PI / 180
                Dim C As Double = Math.Cos(Rad), S As Double = Math.Sin(Rad)
                Dim NewY As Double = Y * C - Z * S
                Dim NewZ As Double = Y * S + Z * C
                Y = NewY : Z = NewZ
            End If
            If RY <> 0 Then
                Dim Rad As Double = RY * Math.PI / 180
                Dim C As Double = Math.Cos(Rad), S As Double = Math.Sin(Rad)
                Dim NewX As Double = X * C + Z * S
                Dim NewZ As Double = -X * S + Z * C
                X = NewX : Z = NewZ
            End If
            If RZ <> 0 Then
                Dim Rad As Double = RZ * Math.PI / 180
                Dim C As Double = Math.Cos(Rad), S As Double = Math.Sin(Rad)
                Dim NewX As Double = X * C - Y * S
                Dim NewY As Double = X * S + Y * C
                X = NewX : Y = NewY
            End If
            Return New Point3D(X + Origin.X, Y + Origin.Y, Z + Origin.Z)
        End Function
        Private Shared Function RotateVector(V As Vector3D, RX As Double, RY As Double, RZ As Double) As Vector3D
            Dim P As Point3D = RotatePoint(New Point3D(V.X, V.Y, V.Z), New Point3D(0, 0, 0), RX, RY, RZ)
            Return New Vector3D(P.X, P.Y, P.Z)
        End Function
    End Class
    Private Sub ChooseFile()
        Try
            Dim Files As List(Of String) = Dialogs.SelectFile("选择投影文件", False, filter:={({"litematic", "litematic.gz"}, "Litematica 投影")})
            If Files Is Nothing OrElse Files.Count = 0 Then Return
            LoadFile(Files(0))
        Catch ex As Exception
            Logger.Warn(ex, "选择投影文件失败")
        End Try
    End Sub

    Private Sub LoadFile(FilePath As String)
        ModMinecraftTextures.ResetTextureCaches()
        ModBlockModel.ResetModelCache()
        If IsLoading Then Return
        If Not FileUtils.Exists(FilePath) Then
            Hint("文件不存在", HintType.Red)
            Return
        End If
        IsLoading = True
        BtnChoose.IsEnabled = False
        LabFile.Text = FilePath
        LabStatus.Text = "正在解析投影文件……"
        LabEmpty.Visibility = Visibility.Collapsed
        RunInNewThread(
            Sub()
                Dim Result As ModLitematic.LitematicInfo = Nothing
                Dim ErrorText As String = Nothing
                Dim TextureReady As Boolean = False
                Try
                    TextureReady = ModMinecraftTextures.Initialize()
                    Result = ModLitematic.Load(FilePath)
                Catch ex As Exception
                    ErrorText = ex.Message
                End Try
                RunInUi(
                    Sub()
                        IsLoading = False
                        BtnChoose.IsEnabled = True
                        If Result Is Nothing Then
                            LabStatus.Text = "解析失败：" & ErrorText
                            Hint("解析投影失败：" & ErrorText, HintType.Red)
                            Return
                        End If
                        Info = Result
                        SceneLayer = -1
                        ShowInfo(Result, TextureReady)
                        Try
                            BuildScene(Result, SceneLayer)
                            LabStatus.Text = $"左键拖拽旋转 · 滚轮缩放 · 采样步长 {Result.SampleStep}" & If(TextureReady, " · 已使用 Minecraft 材质", " · 未找到材质，使用纯色")
                        Catch ex As Exception
                            Logger.Warn(ex, "构建 3D 场景失败")
                            LabStatus.Text = "构建 3D 场景失败：" & ex.Message
                        End Try
                    End Sub)
            End Sub, "LitematicLoad")
    End Sub
    Private Sub ShowInfo(Data As ModLitematic.LitematicInfo, TextureReady As Boolean)
        Dim SizeText As String = $"{Data.EnclosingX}×{Data.EnclosingY}×{Data.EnclosingZ}"
        Dim Text As String = $"名称：{Data.Name}" & vbCrLf &
            $"尺寸：{SizeText}（方块）  结构方块数：{Data.TotalBlocks}  体积：{Data.TotalVolume}  区域数：{Data.RegionCount}" & vbCrLf &
            $"采样：每 {Data.SampleStep} 格取 1 个（预览网格 {Data.GridX}×{Data.GridY}×{Data.GridZ}，方块种类 {Data.PaletteNames.Count - 1}，材质：{If(TextureReady, "Minecraft 原版材质", "纯色（未找到资源文件）")}）"
        If Not String.IsNullOrWhiteSpace(Data.Author) Then Text &= vbCrLf & "作者：" & Data.Author
        If Not String.IsNullOrWhiteSpace(Data.Description) Then Text &= vbCrLf & "描述：" & Data.Description
        LabInfo.Text = Text

        IsFillingLayer = True
        Try
            ComboLayer.Items.Clear()
            ComboLayer.Items.Add(New MyComboBoxItem With {.Content = "全部层级", .Tag = -1, .IsSelected = True})
            For Y = 0 To Data.GridY - 1
                ComboLayer.Items.Add(New MyComboBoxItem With {.Content = $"第 {Y} 层", .Tag = Y})
            Next
        Finally
            IsFillingLayer = False
        End Try
    End Sub

    Private Function IsSeeThroughBlock(BlockName As String) As Boolean
        If String.IsNullOrEmpty(BlockName) Then Return False
        Dim Name As String = BlockName.ToLowerInvariant()
        If Name.Contains(":") Then Name = Name.Substring(Name.IndexOf(":"c) + 1)
        If Name.Contains("[") Then Name = Name.Substring(0, Name.IndexOf("["c))
        If Name = "water" OrElse Name = "flowing_water" OrElse Name = "lava" OrElse Name = "flowing_lava" Then Return True
        For Each Key As String In {"glass", "ice", "slime_block", "honey_block", "barrier"}
            If Name.Contains(Key) Then Return True
        Next
        Return False
    End Function

    Private Function NeighborOpaqueAt(X As Integer, Y As Integer, Z As Integer, Direction As Integer) As Boolean
        Return NeighborBlocksFace(X, Y, Z, Direction, -1)
    End Function

    ''' <summary>
    ''' 判断某个方向的面是否该被邻居挡住：不透明邻居挡住全部，同种透明方块（水/玻璃）互相挡住共面。
    ''' </summary>
    Private Function NeighborBlocksFace(X As Integer, Y As Integer, Z As Integer, Direction As Integer, SelfId As Integer) As Boolean
        Dim NeighborId As Integer
        Select Case Direction
            Case 0 : NeighborId = GetNeighborId(X, Y + 1, Z)
            Case 1 : NeighborId = GetNeighborId(X, Y - 1, Z)
            Case 2 : NeighborId = GetNeighborId(X, Y, Z - 1)
            Case 3 : NeighborId = GetNeighborId(X, Y, Z + 1)
            Case 4 : NeighborId = GetNeighborId(X - 1, Y, Z)
            Case Else : NeighborId = GetNeighborId(X + 1, Y, Z)
        End Select
        If NeighborId <= 0 Then Return False
        If NeighborId < CurrentOpaque.Length AndAlso CurrentOpaque(NeighborId) Then Return True
        If SelfId > 0 AndAlso NeighborId = SelfId AndAlso NeighborId < CurrentSeeThrough.Length AndAlso CurrentSeeThrough(NeighborId) Then Return True
        Return False
    End Function

    Private CurrentVoxels As Integer(,,) = Nothing
    Private CurrentOpaque As Boolean() = Nothing
    Private CurrentSeeThrough As Boolean() = Nothing
    Private CurrentGridX As Integer, CurrentGridY As Integer, CurrentGridZ As Integer
    Private CurrentLayer As Integer = -1

    Private Function GetNeighborId(X As Integer, Y As Integer, Z As Integer) As Integer
        If CurrentLayer >= 0 AndAlso Y <> CurrentLayer Then Return 0
        If X < 0 OrElse Y < 0 OrElse Z < 0 OrElse X >= CurrentGridX OrElse Y >= CurrentGridY OrElse Z >= CurrentGridZ Then Return 0
        Return CurrentVoxels(X, Y, Z)
    End Function

    Private Function IsLiquidBlock(BlockName As String) As Boolean
        If String.IsNullOrEmpty(BlockName) Then Return False
        Dim Name As String = BlockName.ToLowerInvariant()
        If Name.Contains(":") Then Name = Name.Substring(Name.IndexOf(":"c) + 1)
        If Name.Contains("[") Then Name = Name.Substring(0, Name.IndexOf("["c))
        Return Name = "water" OrElse Name = "flowing_water" OrElse Name = "lava" OrElse Name = "flowing_lava"
    End Function

    Private Function GetFaceUV(Direction As Integer, Optional Rect As Double() = Nothing) As Point()
        Dim Base As Point()
        Select Case Direction
            Case 0, 1 '上下
                Base = {New Point(0, 0), New Point(0, 1), New Point(1, 1), New Point(1, 0)}
            Case 2, 3 '南北
                Base = {New Point(0, 1), New Point(0, 0), New Point(1, 0), New Point(1, 1)}
            Case Else '东西
                Base = {New Point(0, 1), New Point(1, 1), New Point(1, 0), New Point(0, 0)}
        End Select
        If Rect Is Nothing OrElse Rect.Length < 4 Then Return Base
        Dim Result(3) As Point
        For i = 0 To 3
            Result(i) = New Point(Rect(0) + (Rect(2) - Rect(0)) * Base(i).X,
                                  Rect(1) + (Rect(3) - Rect(1)) * Base(i).Y)
        Next
        Return Result
    End Function

    Private Sub BuildScene(Data As ModLitematic.LitematicInfo, LayerFilter As Integer)
        Viewport.Children.Clear()
        Dim Models(Data.PaletteNames.Count - 1) As BlockRenderModel
        Dim Opaque(Data.PaletteNames.Count - 1) As Boolean
        Dim SeeThrough(Data.PaletteNames.Count - 1) As Boolean
        For i = 1 To Data.PaletteNames.Count - 1
            Dim StateText As String = If(i < Data.PaletteStates.Count, Data.PaletteStates(i), "")
            Models(i) = ModBlockModel.GetModel(Data.PaletteNames(i), StateText)
            Opaque(i) = Models(i) IsNot Nothing AndAlso Models(i).IsFullCube AndAlso Not IsTransparentPalette(Data.PaletteNames(i))
            SeeThrough(i) = IsSeeThroughBlock(Data.PaletteNames(i))
        Next
        Try
            Dim ModelReport As New Text.StringBuilder
            For i = 1 To Data.PaletteNames.Count - 1
                Dim M As BlockRenderModel = Models(i)
                Dim FaceTextures As Integer = 0
                If M IsNot Nothing AndAlso M.Boxes IsNot Nothing Then
                    For Each B In M.Boxes
                        For D = 0 To 5
                            If B.FacePresent(D) Then FaceTextures += 1
                        Next
                    Next
                End If
                ModelReport.AppendLine(Data.PaletteNames(i) & " | " & If(i < Data.PaletteStates.Count, Data.PaletteStates(i), "") &
                                       " | boxes=" & If(M Is Nothing OrElse M.Boxes Is Nothing, 0, M.Boxes.Count) &
                                       " | full=" & If(M Is Nothing, False, M.IsFullCube) & " | faces=" & FaceTextures)
            Next
            Logger.Info("投影模型列表：" & vbCrLf & ModelReport.ToString())
        Catch ex As Exception
        End Try
        Dim Builders As New Dictionary(Of String, MeshBuilder)
        Dim GridX As Integer = Data.GridX
        Dim GridY As Integer = Data.GridY
        Dim GridZ As Integer = Data.GridZ
        Dim Voxels As Integer(,,) = Data.Voxels
        CurrentVoxels = Voxels
        CurrentOpaque = Opaque
        CurrentSeeThrough = SeeThrough
        CurrentGridX = GridX
        CurrentGridY = GridY
        CurrentGridZ = GridZ
        CurrentLayer = LayerFilter
        Dim OffsetX As Integer = CInt(GridX / 2.0)
        Dim OffsetY As Integer = CInt(GridY / 2.0)
        Dim OffsetZ As Integer = CInt(GridZ / 2.0)
        Dim GetId As Func(Of Integer, Integer, Integer, Integer) =
            Function(VX As Integer, VY As Integer, VZ As Integer) As Integer
                If LayerFilter >= 0 AndAlso VY <> LayerFilter Then Return 0
                If VX < 0 OrElse VY < 0 OrElse VZ < 0 OrElse VX >= GridX OrElse VY >= GridY OrElse VZ >= GridZ Then Return 0
                Return Voxels(VX, VY, VZ)
            End Function
        Dim AddFace As Action(Of Integer, Integer, Integer, String, Integer, Double()) =
            Sub(PX As Integer, PY As Integer, PZ As Integer, TexturePath As String, Direction As Integer, UvRect As Double())
                Dim Id As Integer = Voxels(PX + OffsetX, PY + OffsetY, PZ + OffsetZ)
                Dim Key As String
                If Not String.IsNullOrEmpty(TexturePath) Then
                    Key = "tex:" & TexturePath & "#" & Id.ToString()
                Else
                    Key = "color:" & Id.ToString()
                End If
                Dim Builder As MeshBuilder = Nothing
                If Not Builders.TryGetValue(Key, Builder) Then
                    Builder = New MeshBuilder
                    Builders(Key) = Builder
                End If
                Builder.AddFace(PX, PY, PZ, Direction, GetFaceUV(Direction, UvRect))
            End Sub
        For X = 0 To GridX - 1
            For Y = 0 To GridY - 1
                If LayerFilter >= 0 AndAlso Y <> LayerFilter Then Continue For
                For Z = 0 To GridZ - 1
                    Dim Id As Integer = Voxels(X, Y, Z)
                    If Id <= 0 Then Continue For
                    Dim Model As BlockRenderModel = If(Id < Models.Length, Models(Id), Nothing)
                    If Model Is Nothing OrElse Model.Boxes Is Nothing OrElse Model.Boxes.Count = 0 Then
                        Model = New BlockRenderModel
                        Model.IsFullCube = True
                    End If
                    Dim PX As Integer = X - OffsetX
                    Dim PY As Integer = Y - OffsetY
                    Dim PZ As Integer = Z - OffsetZ
                    Dim IsLiquidSurface As Boolean = IsLiquidBlock(Data.PaletteNames(Id))
                    If Model.IsFullCube Then
                        Dim Box As BlockBox = If(Model.Boxes.Count > 0, Model.Boxes(0), Nothing)
                        If IsLiquidSurface Then
                            '水与岩浆的顶面在原版里低一格高度，画满整格看着像实心块
                            Dim LiquidBox As New BlockBox With {.X0 = 0, .Y0 = 0, .Z0 = 0, .X1 = 1, .Y1 = 0.875, .Z1 = 1}
                            If Box IsNot Nothing Then
                                For Direction = 0 To 5
                                    LiquidBox.Faces(Direction) = Box.Faces(Direction)
                                    LiquidBox.FaceUv(Direction) = Box.FaceUv(Direction)
                                    LiquidBox.FacePresent(Direction) = Box.FacePresent(Direction)
                                Next
                            End If
                            For Direction = 0 To 5
                                If NeighborBlocksFace(X, Y, Z, Direction, Id) Then Continue For
                                Dim Key As String = If(String.IsNullOrEmpty(LiquidBox.Faces(Direction)), "color:" & Id.ToString(),
                                                       "tex:" & LiquidBox.Faces(Direction) & "#" & Id.ToString())
                                Dim Builder As MeshBuilder = Nothing
                                If Not Builders.TryGetValue(Key, Builder) Then
                                    Builder = New MeshBuilder
                                    Builders(Key) = Builder
                                End If
                                Builder.AddBoxFace(PX, PY, PZ, LiquidBox, Direction, GetFaceUV(Direction, LiquidBox.FaceUv(Direction)))
                            Next
                        Else
                            For Direction = 0 To 5
                                If NeighborBlocksFace(X, Y, Z, Direction, Id) Then Continue For
                                Dim TexturePath As String = If(Box Is Nothing, Nothing, Box.Faces(Direction))
                                Dim UvRect As Double() = If(Box Is Nothing, Nothing, Box.FaceUv(Direction))
                                AddFace(PX, PY, PZ, TexturePath, Direction, UvRect)
                            Next
                        End If
                    Else
                        For Each Box As BlockBox In Model.Boxes
                            For Direction = 0 To 5
                                If Not Box.FacePresent(Direction) Then Continue For
                                '复杂模型同样跳过被不透明邻居挡住的面，减少内部面与厚度错误的观感
                                If Box.X0 <= 0.001 AndAlso Box.Y0 <= 0.001 AndAlso Box.Z0 <= 0.001 AndAlso
                                   Box.X1 >= 0.999 AndAlso Box.Y1 >= 0.999 AndAlso Box.Z1 >= 0.999 AndAlso
                                   NeighborOpaqueAt(X, Y, Z, Direction) Then Continue For
                                Dim Key As String
                                If Not String.IsNullOrEmpty(Box.Faces(Direction)) Then
                                    Key = "tex:" & Box.Faces(Direction) & "#" & Id.ToString()
                                Else
                                    Key = "color:" & Id.ToString()
                                End If
                                Dim Builder As MeshBuilder = Nothing
                                If Not Builders.TryGetValue(Key, Builder) Then
                                    Builder = New MeshBuilder
                                    Builders(Key) = Builder
                                End If
                                Builder.AddBoxFace(PX, PY, PZ, Box, Direction, GetFaceUV(Direction, Box.FaceUv(Direction)))
                            Next
                        Next
                    End If
                Next
            Next
        Next

        Dim Group As New Model3DGroup
        Group.Children.Add(New AmbientLight(Color.FromRgb(178, 178, 178)))
        Group.Children.Add(New DirectionalLight(Color.FromRgb(226, 226, 226), New Vector3D(-1.0, -1.6, -0.8)))
        Group.Children.Add(New DirectionalLight(Color.FromRgb(86, 86, 92), New Vector3D(1.0, 0.6, 1.0)))
        Dim TransparentModels As New List(Of GeometryModel3D)
        Dim TransparentDepth As New List(Of Double)
        For Each Pair In Builders
            Dim Builder As MeshBuilder = Pair.Value
            If Builder.Positions.Count = 0 Then Continue For
            Dim Mesh As New MeshGeometry3D With {
                .Positions = New Point3DCollection(Builder.Positions),
                .Normals = New Vector3DCollection(Builder.Normals),
                .TextureCoordinates = New PointCollection(Builder.TextureCoordinates),
                .TriangleIndices = New Int32Collection(Builder.Indices)}
            Dim Material As Material
            If Pair.Key.StartsWithF("tex:") Then
                Dim Body As String = Pair.Key.Substring(4)
                Dim Hash As Integer = Body.LastIndexOf("#"c)
                Dim PaletteId As Integer = -1
                Dim TexturePath As String = Body
                If Hash > 0 Then
                    TexturePath = Body.Substring(0, Hash)
                    Integer.TryParse(Body.Substring(Hash + 1), PaletteId)
                End If
                Dim Image As BitmapSource = ModMinecraftTextures.GetTextureImage(TexturePath)
                If Image IsNot Nothing Then
                    Dim Tint As System.Windows.Media.Color = System.Windows.Media.Color.FromRgb(255, 255, 255)
                    Dim Alpha As Double = 1.0
                    If ModBlockTint.HasTextureTint(TexturePath) Then Tint = ModBlockTint.GetTextureTint(TexturePath)
                    If PaletteId > 0 AndAlso PaletteId < Data.PaletteNames.Count Then
                        If ModBlockTint.HasTint(Data.PaletteNames(PaletteId)) AndAlso Not ModBlockTint.HasTextureTint(TexturePath) Then
                            Tint = ModBlockTint.GetTint(Data.PaletteNames(PaletteId))
                        End If
                        Alpha = ModBlockTint.GetAlpha(Data.PaletteNames(PaletteId))
                    End If
                    If Tint.R <> 255 OrElse Tint.G <> 255 OrElse Tint.B <> 255 Then Image = TintImage(Image, Tint)
                    Dim Brush As New ImageBrush(Image) With {.Stretch = Stretch.Fill, .TileMode = TileMode.None, .Opacity = Alpha}
                    RenderOptions.SetBitmapScalingMode(Brush, BitmapScalingMode.NearestNeighbor)
                    Material = New DiffuseMaterial(Brush)
                Else
                    Dim MissingColor As System.Windows.Media.Color = System.Windows.Media.Color.FromRgb(150, 150, 155)
                    If PaletteId > 0 AndAlso PaletteId < Data.PaletteColors.Count Then
                        Dim PaletteDrawing As System.Drawing.Color = Data.PaletteColors(PaletteId)
                        MissingColor = System.Windows.Media.Color.FromArgb(PaletteDrawing.A, PaletteDrawing.R, PaletteDrawing.G, PaletteDrawing.B)
                    End If
                    Material = New DiffuseMaterial(New SolidColorBrush(MissingColor))
                End If
            Else
                Dim Id As Integer = Val(Pair.Key.Substring("color:".Length))
                Dim ColorValue As System.Windows.Media.Color = System.Windows.Media.Color.FromRgb(150, 150, 155)
                If Id >= 0 AndAlso Id < Data.PaletteColors.Count Then
                    Dim DrawingColor As System.Drawing.Color = Data.PaletteColors(Id)
                    ColorValue = System.Windows.Media.Color.FromArgb(DrawingColor.A, DrawingColor.R, DrawingColor.G, DrawingColor.B)
                    If Id < Data.PaletteNames.Count AndAlso ModBlockTint.HasTint(Data.PaletteNames(Id)) Then
                        Dim T As System.Windows.Media.Color = ModBlockTint.GetTint(Data.PaletteNames(Id))
                        ColorValue = System.Windows.Media.Color.FromRgb(
                            CByte(Math.Min(255, ColorValue.R * T.R / 255)),
                            CByte(Math.Min(255, ColorValue.G * T.G / 255)),
                            CByte(Math.Min(255, ColorValue.B * T.B / 255)))
                    End If
                End If
                Material = New DiffuseMaterial(New SolidColorBrush(ColorValue))
            End If
            Dim Model As New GeometryModel3D(Mesh, Material) With {.BackMaterial = Material}
            If IsTransparentBuilder(Pair.Key) Then
                TransparentModels.Add(Model)
                Dim Depth As Double = 0
                For Each P As Point3D In Builder.Positions
                    Depth += P.X + P.Z - P.Y
                Next
                TransparentDepth.Add(Depth / Math.Max(1, Builder.Positions.Count))
            Else
                Group.Children.Add(Model)
            End If
        Next
        '透明部分统一排在不透明之后，并按由远到近追加，减少玻璃与水互相遮挡的错位
        For Index = 0 To TransparentModels.Count - 1
            Dim BestIndex As Integer = Index
            For Probe = Index + 1 To TransparentModels.Count - 1
                If TransparentDepth(Probe) < TransparentDepth(BestIndex) Then BestIndex = Probe
            Next
            If BestIndex <> Index Then
                Dim SwapModel As GeometryModel3D = TransparentModels(Index)
                TransparentModels(Index) = TransparentModels(BestIndex)
                TransparentModels(BestIndex) = SwapModel
                Dim SwapDepth As Double = TransparentDepth(Index)
                TransparentDepth(Index) = TransparentDepth(BestIndex)
                TransparentDepth(BestIndex) = SwapDepth
            End If
        Next
        For Each Model In TransparentModels
            Group.Children.Add(Model)
        Next
        RenderOptions.SetBitmapScalingMode(Viewport, BitmapScalingMode.NearestNeighbor)
        Viewport.Children.Add(New ModelVisual3D With {.Content = Group})
        Try
            ModMinecraftTextures.TrimCaches(512, 1024)
            ModMemoryOptimize.TrimIdle()
        Catch ex As Exception
        End Try
        ResetView()
    End Sub

    Private Function IsTransparentPalette(BlockName As String) As Boolean
        Dim Name As String = BlockName
        If Name.Contains(":") Then Name = Name.Substring(Name.IndexOf(":"c) + 1)
        Name = Name.ToLower()
        For Each Word As String In {"glass", "water", "ice", "leaves", "pane", "slab", "stairs", "wall", "fence", "door",
                                    "trapdoor", "carpet", "rail", "torch", "flower", "sapling", "button", "lever", "sign",
                                    "banner", "chest", "hopper", "piston", "repeater", "comparator", "ladder", "vine",
                                    "snow", "scaffolding", "campfire", "lantern", "chain", "bars", "path", "farmland",
                                    "grass", "coral", "kelp", "seagrass", "cactus", "bamboo", "candle", "cake"}
            If Name.Contains(Word) Then Return True
        Next
        Return False
    End Function

    Private Shared ReadOnly TintCache As New Dictionary(Of String, BitmapSource)

    ''' <summary>
    ''' 按乘法给贴图上色，结果缓存，避免同一张图反复计算。
    ''' </summary>
    Private Shared Function TintImage(Base As BitmapSource, Tint As System.Windows.Media.Color) As BitmapSource
        Dim Key As String = Base.GetHashCode().ToString() & "|" & Tint.R & "," & Tint.G & "," & Tint.B
        SyncLock TintCache
            Dim Cached As BitmapSource = Nothing
            If TintCache.TryGetValue(Key, Cached) Then Return Cached
        End SyncLock
        Try
            Dim Source As New FormatConvertedBitmap(Base, PixelFormats.Bgra32, Nothing, 0)
            Dim W As Integer = Source.PixelWidth, H As Integer = Source.PixelHeight
            Dim Pixels(W * H - 1) As Integer
            Source.CopyPixels(Pixels, W * 4, 0)
            Dim FR As Double = Tint.R / 255.0, FG As Double = Tint.G / 255.0, FB As Double = Tint.B / 255.0
            For i = 0 To Pixels.Length - 1
                Dim Value As Integer = Pixels(i)
                Dim B As Integer = Value And &HFF
                Dim G As Integer = (Value >> 8) And &HFF
                Dim R As Integer = (Value >> 16) And &HFF
                Dim A As Integer = (Value >> 24) And &HFF
                B = Math.Min(255, CInt(B * FB))
                G = Math.Min(255, CInt(G * FG))
                R = Math.Min(255, CInt(R * FR))
                Pixels(i) = B Or (G << 8) Or (R << 16) Or (A << 24)
            Next
            Dim Result As New WriteableBitmap(W, H, 96, 96, PixelFormats.Bgra32, Nothing)
            Result.WritePixels(New Int32Rect(0, 0, W, H), Pixels, W * 4, 0)
            Result.Freeze()
            SyncLock TintCache
                If TintCache.Count > 256 Then TintCache.Clear()
                TintCache(Key) = Result
            End SyncLock
            Return Result
        Catch ex As Exception
            Logger.Warn(ex, "给方块贴图染色失败")
            Return Base
        End Try
    End Function

    ''' <summary>
    ''' 把当前 3D 视图导出成 PNG 并打开。
    ''' </summary>
    Private Sub BtnShot_Click() Handles BtnShot.Click
        Try
            If Info Is Nothing Then
                Hint("先载入一个投影文件再截图", HintType.Red)
                Return
            End If
            Dim W As Integer = CInt(PanViewport.ActualWidth)
            Dim H As Integer = CInt(PanViewport.ActualHeight)
            If W <= 0 OrElse H <= 0 Then
                Hint("预览区域还没准备好", HintType.Red)
                Return
            End If
            Dim Bitmap As New RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32)
            Bitmap.Render(PanViewport)
            Bitmap.Freeze()
            DirectoryUtils.Create(PathTemp)
            Dim Target As String = PathTemp & "Litematic " & Date.Now.ToString("HHmmss") & ".png"
            Dim Encoder As New PngBitmapEncoder()
            Encoder.Frames.Add(BitmapFrame.Create(Bitmap))
            Using Stream As New System.IO.FileStream(Target, System.IO.FileMode.Create, System.IO.FileAccess.Write)
                Encoder.Save(Stream)
            End Using
            Hint("截图已保存：" & IO.Path.GetFileName(Target), HintType.Green)
            StartProcess(Target)
        Catch ex As Exception
            Logger.Warn(ex, "导出投影截图失败")
            Hint("导出失败：" & ex.Message, HintType.Red)
        End Try
    End Sub

    Private Function IsTransparentBuilder(Key As String) As Boolean
        Try
            If Key.StartsWithF("tex:") Then
                Dim Body As String = Key.Substring(4)
                Dim Hash As Integer = Body.LastIndexOf("#"c)
                If Hash > 0 Then
                    Dim PaletteId As Integer
                    If Integer.TryParse(Body.Substring(Hash + 1), PaletteId) AndAlso PaletteId >= 0 AndAlso PaletteId < Info.PaletteNames.Count Then
                        Return ModBlockTint.GetAlpha(Info.PaletteNames(PaletteId)) < 0.999 OrElse IsSeeThroughBlock(Info.PaletteNames(PaletteId))
                    End If
                End If
                Return False
            End If
            If Key.StartsWithF("color:") Then
                Dim PaletteId As Integer = Val(Key.Substring("color:".Length))
                If PaletteId >= 0 AndAlso PaletteId < Info.PaletteNames.Count Then
                    Return IsSeeThroughBlock(Info.PaletteNames(PaletteId))
                End If
            End If
            Return False
        Catch ex As Exception
            Return False
        End Try
    End Function

    Private Sub ResetView()
        Yaw = 40
        Pitch = 28
        If Info Is Nothing Then
            Distance = 120
        Else
            Distance = Math.Max(30, Math.Max(Math.Max(Info.GridX, Info.GridY), Info.GridZ) * 1.8)
        End If
        UpdateCamera()
    End Sub

    Private Sub UpdateCamera()
        If Info Is Nothing Then Return
        Dim Camera As New PerspectiveCamera With {
            .FieldOfView = 50,
            .NearPlaneDistance = 0.5,
            .FarPlaneDistance = 10000}
        Dim RadYaw As Double = Yaw * Math.PI / 180
        Dim RadPitch As Double = Pitch * Math.PI / 180
        Dim Target As New Point3D(0, 0, 0)
        Dim Position As New Point3D(
            Target.X + Distance * Math.Cos(RadPitch) * Math.Sin(RadYaw),
            Target.Y + Distance * Math.Sin(RadPitch),
            Target.Z + Distance * Math.Cos(RadPitch) * Math.Cos(RadYaw))
        Camera.Position = Position
        Camera.LookDirection = New Vector3D(Target.X - Position.X, Target.Y - Position.Y, Target.Z - Position.Z)
        Camera.UpDirection = New Vector3D(0, 1, 0)
        Viewport.Camera = Camera
    End Sub

    Private Sub ComboLayer_SelectionChanged(sender As Object, e As SelectionChangedEventArgs) Handles ComboLayer.SelectionChanged
        If IsFillingLayer OrElse Info Is Nothing Then Return
        Dim Item As MyComboBoxItem = TryCast(ComboLayer.SelectedItem, MyComboBoxItem)
        If Item Is Nothing OrElse Item.Tag Is Nothing Then Return
        SceneLayer = CInt(Item.Tag)
        Try
            BuildScene(Info, SceneLayer)
            LabStatus.Text = If(SceneLayer < 0, "显示全部层级", $"仅显示第 {SceneLayer} 层") & " · 左键拖拽旋转 · 滚轮缩放"
        Catch ex As Exception
            Logger.Warn(ex, "切换显示层级失败")
        End Try
    End Sub

End Class
