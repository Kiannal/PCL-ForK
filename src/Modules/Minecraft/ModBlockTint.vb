Imports System.Windows.Media

''' <summary>
''' 方块着色规则：草、树叶、水等在原版里靠群系与方块着色器上色，
''' 投影文件里没有群系信息，这里给一套平原默认色，避免渲染出来发灰。
''' </summary>
Public Module ModBlockTint

    Private Function ShortName(BlockName As String) As String
        Dim Name As String = If(BlockName, "").ToLowerInvariant()
        Dim Colon As Integer = Name.IndexOf(":"c)
        If Colon >= 0 Then Name = Name.Substring(Colon + 1)
        Dim Bracket As Integer = Name.IndexOf("["c)
        If Bracket >= 0 Then Name = Name.Substring(0, Bracket)
        Return Name
    End Function

    ''' <summary>
    ''' 该方块是否需要整体染色。
    ''' </summary>
    Public Function HasTint(BlockName As String) As Boolean
        Dim Name As String = ShortName(BlockName)
        If Name.EndsWith("_leaves") Then Return True
        Select Case Name
            Case "grass_block", "short_grass", "grass", "tall_grass", "fern", "large_fern", "potted_fern",
                 "sugar_cane", "vine", "lily_pad", "water", "flowing_water", "mangrove_roots",
                 "azalea_leaves", "flowering_azalea_leaves"
                Return True
        End Select
        Return False
    End Function

    ''' <summary>
    ''' 染色用的乘法系数（1 表示不改变贴图）。
    ''' </summary>
    Public Function GetTint(BlockName As String) As Color
        Dim Name As String = ShortName(BlockName)
        Select Case Name
            Case "grass_block", "short_grass", "grass", "tall_grass", "fern", "large_fern", "potted_fern"
                Return Color.FromRgb(143, 189, 89)
            Case "sugar_cane"
                Return Color.FromRgb(148, 192, 102)
            Case "vine"
                Return Color.FromRgb(110, 160, 80)
            Case "lily_pad"
                Return Color.FromRgb(110, 156, 76)
            Case "water", "flowing_water"
                Return Color.FromRgb(74, 118, 226)
            Case "birch_leaves"
                Return Color.FromRgb(128, 167, 109)
            Case "spruce_leaves"
                Return Color.FromRgb(97, 153, 97)
            Case "acacia_leaves"
                Return Color.FromRgb(122, 158, 62)
            Case "dark_oak_leaves"
                Return Color.FromRgb(90, 143, 72)
            Case "mangrove_leaves", "azalea_leaves", "flowering_azalea_leaves"
                Return Color.FromRgb(104, 155, 74)
            Case "jungle_leaves", "oak_leaves", "cherry_leaves"
                Return Color.FromRgb(97, 155, 74)
        End Select
        Return Color.FromRgb(255, 255, 255)
    End Function

    ''' <summary>
    ''' 该方块的透明度（1 表示完全遮光）。
    ''' </summary>
    Public Function GetAlpha(BlockName As String) As Double
        Dim Name As String = ShortName(BlockName)
        Select Case Name
            Case "water", "flowing_water"
                Return 0.78
            Case "ice"
                Return 0.86
            Case "frosted_ice"
                Return 0.7
            Case "slime_block"
                Return 0.72
            Case "honey_block"
                Return 0.85
        End Select
        '玻璃的框与气泡本来就画在贴图 alpha 里，再压一层整体透明度会把边框也弄虚
        Return 1.0
    End Function


    Private Function ShortTexture(TexturePath As String) As String
        Dim Name As String = If(TexturePath, "").ToLowerInvariant()
        Dim Slash As Integer = Name.LastIndexOf("/"c)
        If Slash >= 0 Then Name = Name.Substring(Slash + 1)
        If Name.EndsWith(".png") Then Name = Name.Substring(0, Name.Length - 4)
        Return Name
    End Function

    ''' <summary>
    ''' 按贴图名判断是否需要染色：草方块只染顶面与侧边叠加层，泥土那面保持原色。
    ''' </summary>
    Public Function HasTextureTint(TexturePath As String) As Boolean
        Dim Name As String = ShortTexture(TexturePath)
        If Name.EndsWith("_leaves") Then Return True
        Select Case Name
            Case "grass_block_top", "grass_block_side_overlay", "short_grass", "tall_grass", "fern",
                 "large_fern", "sugar_cane", "vine", "lily_pad", "water_still", "water_flow", "water_overlay"
                Return True
        End Select
        Return False
    End Function

    ''' <summary>
    ''' 按贴图名取染色系数。
    ''' </summary>
    Public Function GetTextureTint(TexturePath As String) As Color
        Dim Name As String = ShortTexture(TexturePath)
        Select Case Name
            Case "grass_block_top", "grass_block_side_overlay", "short_grass", "tall_grass", "fern", "large_fern"
                Return Color.FromRgb(143, 189, 89)
            Case "sugar_cane"
                Return Color.FromRgb(148, 192, 102)
            Case "vine", "lily_pad"
                Return Color.FromRgb(110, 156, 76)
            Case "water_still", "water_flow", "water_overlay"
                Return Color.FromRgb(74, 118, 226)
            Case "birch_leaves"
                Return Color.FromRgb(128, 167, 109)
            Case "spruce_leaves"
                Return Color.FromRgb(97, 153, 97)
            Case "acacia_leaves"
                Return Color.FromRgb(122, 158, 62)
            Case "dark_oak_leaves"
                Return Color.FromRgb(90, 143, 72)
        End Select
        Return Color.FromRgb(255, 255, 255)
    End Function

End Module
