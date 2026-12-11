Imports System.IO
Imports Newtonsoft.Json.Linq

''' <summary>
''' Mod 配置文件的可视化读取与回写：识别 TOML、JSON、YAML，把每一项摊平成可编辑条目，
''' 并保留原始文本以支持注释与顺序不变的行级替换。
''' </summary>
Public Module ModConfigEditor

    Public Enum ConfigFormat
        Unknown = 0
        Toml = 1
        Json = 2
        Yaml = 3
    End Enum

    Public Enum EntryKind
        BoolKind = 0
        IntKind = 1
        FloatKind = 2
        StringKind = 3
        ArrayKind = 4
        CommentKind = 5
    End Enum

    Public Class ConfigEntry
        Public Property KeyPath As String = ""
        Public Property Kind As EntryKind = EntryKind.StringKind
        Public Property Value As String = ""
        Public Property Comment As String = ""
        Public Property Section As String = ""
        ''' <summary>在原文中的行号，-1 表示无法定位。</summary>
        Public Property LineIndex As Integer = -1
        ''' <summary>该行中等号右侧值的起始列，用于行级替换。</summary>
        Public Property ValueOffset As Integer = -1
    End Class

    Public Class ConfigFile
        Public Property Path As String = ""
        Public Property Format As ConfigFormat = ConfigFormat.Unknown
        Public Property Raw As String = ""
        Public Property Entries As New List(Of ConfigEntry)
        Public Property ParseError As String = ""
        ''' <summary>打开时的快照，用于「恢复默认」与差异对比。</summary>
        Public Property Baseline As New Dictionary(Of String, String)
        Public ReadOnly Property CanVisualize As Boolean
            Get
                Return Format <> ConfigFormat.Unknown AndAlso Entries.Any() AndAlso ParseError = ""
            End Get
        End Property
        Public ReadOnly Property FileName As String
            Get
                Return IO.Path.GetFileName(Path)
            End Get
        End Property
    End Class

    Public Class ConfigCandidate
        Public Property Path As String = ""
        Public Property Format As ConfigFormat = ConfigFormat.Unknown
        Public Property Size As Long = 0
        Public Property Modified As Date = Date.MinValue
        Public Overrides Function ToString() As String
            Return IO.Path.GetFileName(Path)
        End Function
    End Class

    ''' <summary>
    ''' 按扩展名判断配置格式，识别不了的内容再按首字符猜。
    ''' </summary>
    Public Function DetectFormat(Path As String, Optional Sample As String = Nothing) As ConfigFormat
        Select Case IO.Path.GetExtension(Path).ToLowerInvariant()
            Case ".toml", ".tml"
                Return ConfigFormat.Toml
            Case ".json", ".json5", ".jsonc"
                Return ConfigFormat.Json
            Case ".yaml", ".yml"
                Return ConfigFormat.Yaml
        End Select
        If Sample IsNot Nothing Then
            Dim Trimmed As String = Sample.TrimStart()
            If Trimmed.StartsWith("{") OrElse Trimmed.StartsWith("[") Then Return ConfigFormat.Json
            If Trimmed.Contains(" = ") OrElse Trimmed.Contains("=") AndAlso Trimmed.Contains("[") Then Return ConfigFormat.Toml
        End If
        Return ConfigFormat.Unknown
    End Function

    ''' <summary>
    ''' 扫描实例的 config 目录，列出可编辑的配置文件。
    ''' </summary>
    Public Function Scan(Instance As McInstance) As List(Of ConfigCandidate)
        Dim Result As New List(Of ConfigCandidate)
        Try
            If Instance Is Nothing Then Return Result
            Dim Folder As String = Instance.PathIndie & "config\"
            If Not DirectoryUtils.Exists(Folder) Then Return Result
            For Each File In DirectoryUtils.EnumerateFiles(Folder, includeSubDirectories:=True)
                Dim Format As ConfigFormat = DetectFormat(File)
                If Format = ConfigFormat.Unknown Then Continue For
                Dim Info As New IO.FileInfo(File)
                '超大文件不摊平到界面，避免卡顿
                If Info.Length > 4 * 1024 * 1024 Then Continue For
                Result.Add(New ConfigCandidate With {
                    .Path = File, .Format = Format, .Size = Info.Length, .Modified = Info.LastWriteTime})
            Next
            Result = Result.OrderBy(Function(C) C.Path).ToList()
        Catch ex As Exception
            Logger.Warn(ex, "扫描 Mod 配置失败")
        End Try
        Return Result
    End Function

    ''' <summary>
    ''' 读取并解析一个配置文件。
    ''' </summary>
    Public Function Load(Path As String) As ConfigFile
        Dim File As New ConfigFile With {.Path = Path}
        Try
            File.Raw = IO.File.ReadAllText(Path, Global.System.Text.Encoding.UTF8)
            File.Format = DetectFormat(Path, File.Raw)
            Select Case File.Format
                Case ConfigFormat.Toml
                    ParseToml(File)
                Case ConfigFormat.Json
                    ParseJson(File)
                Case ConfigFormat.Yaml
                    ParseYaml(File)
                Case Else
                    File.ParseError = "无法识别的配置格式，仅支持原始文本编辑"
            End Select
            For Each Entry In File.Entries
                File.Baseline(Entry.KeyPath) = Entry.Value
            Next
        Catch ex As Exception
            File.ParseError = ex.Message
            Logger.Warn(ex, $"读取配置文件失败：{Path}")
        End Try
        Return File
    End Function

    ''' <summary>
    ''' TOML：按行解析 section、键值与行内注释，记录值的起始列以便原样回写。
    ''' </summary>
    Private Sub ParseToml(File As ConfigFile)
        Dim Lines As String() = File.Raw.Replace(vbCrLf, vbLf).Split(CChar(vbLf))
        Dim Section As String = ""
        Dim PendingComment As String = ""
        For Index = 0 To Lines.Length - 1
            Dim Line As String = Lines(Index)
            Dim Trimmed As String = Line.Trim()
            If Trimmed = "" Then
                PendingComment = ""
                Continue For
            End If
            If Trimmed.StartsWith("#") Then
                Dim Text As String = Trimmed.TrimStart("#"c).Trim()
                If PendingComment = "" Then PendingComment = Text Else PendingComment &= " " & Text
                Continue For
            End If
            '表头
            If Trimmed.StartsWith("[") AndAlso Trimmed.Contains("]") Then
                Dim Close As Integer = Trimmed.IndexOf("]"c)
                Section = Trimmed.Substring(1, Close - 1).Trim()
                PendingComment = ""
                Continue For
            End If
            '键值
            Dim Eq As Integer = FindAssign(Line)
            If Eq < 0 Then Continue For
            Dim Key As String = Line.Substring(0, Eq).Trim().Trim(""""c)
            Dim RightPart As String = Line.Substring(Eq + 1)
            Dim ValueText As String = RightPart
            Dim InlineComment As String = ""
            Dim CommentAt As Integer = FindInlineComment(RightPart)
            If CommentAt >= 0 Then
                ValueText = RightPart.Substring(0, CommentAt)
                InlineComment = RightPart.Substring(CommentAt).TrimStart("#"c).Trim()
            End If
            ValueText = ValueText.Trim()
            Dim KeyPath As String = If(Section = "", Key, Section & "." & Key)
            Dim Entry As New ConfigEntry With {
                .KeyPath = KeyPath, .Section = Section,
                .Value = ValueText,
                .Comment = If(InlineComment <> "", InlineComment, PendingComment),
                .LineIndex = Index,
                .ValueOffset = Eq + 1 + (RightPart.Length - RightPart.TrimStart().Length)}
            ClassifyEntry(Entry, ValueText)
            File.Entries.Add(Entry)
            PendingComment = ""
        Next
    End Sub

    ''' <summary>
    ''' 找到不在引号内的等号位置。
    ''' </summary>
    Private Function FindAssign(Line As String) As Integer
        Dim InString As Boolean = False
        Dim Quote As Char = " "c
        For Index = 0 To Line.Length - 1
            Dim Ch As Char = Line(Index)
            If InString Then
                If Ch = Quote AndAlso (Index = 0 OrElse Line(Index - 1) <> "\"c) Then InString = False
            ElseIf Ch = """"c OrElse Ch = "'"c Then
                InString = True
                Quote = Ch
            ElseIf Ch = "="c Then
                Return Index
            End If
        Next
        Return -1
    End Function

    ''' <summary>
    ''' 找到不在引号内的 # 位置。
    ''' </summary>
    Private Function FindInlineComment(Text As String) As Integer
        Dim InString As Boolean = False
        Dim Quote As Char = " "c
        For Index = 0 To Text.Length - 1
            Dim Ch As Char = Text(Index)
            If InString Then
                If Ch = Quote AndAlso (Index = 0 OrElse Text(Index - 1) <> "\"c) Then InString = False
            ElseIf Ch = """"c OrElse Ch = "'"c Then
                InString = True
                Quote = Ch
            ElseIf Ch = "#"c Then
                Return Index
            End If
        Next
        Return -1
    End Function

    ''' <summary>
    ''' JSON：用 Newtonsoft 解析，摊平成点分键路径。
    ''' </summary>
    Private Sub ParseJson(File As ConfigFile)
        Dim Root As JToken = JToken.Parse(File.Raw)
        FlattenToken(Root, "", File.Entries, "")
    End Sub

    Private Sub FlattenToken(Token As JToken, Prefix As String, Target As List(Of ConfigEntry), Section As String)
        Dim Obj = TryCast(Token, JObject)
        If Obj IsNot Nothing Then
            For Each Prop In Obj.Properties()
                Dim KeyPath As String = If(Prefix = "", Prop.Name, Prefix & "." & Prop.Name)
                If TypeOf Prop.Value Is JObject Then
                    FlattenToken(Prop.Value, KeyPath, Target, KeyPath)
                Else
                    Dim Entry As New ConfigEntry With {
                        .KeyPath = KeyPath, .Section = Section, .Value = JsonValueText(Prop.Value), .LineIndex = -1}
                    ClassifyEntry(Entry, Entry.Value)
                    Target.Add(Entry)
                End If
            Next
            Return
        End If
        Dim Array = TryCast(Token, JArray)
        If Array IsNot Nothing Then
            For Index = 0 To Array.Count - 1
                Dim KeyPath As String = If(Prefix = "", Index.ToString(), Prefix & "." & Index)
                If TypeOf Array(Index) Is JObject OrElse TypeOf Array(Index) Is JArray Then
                    FlattenToken(Array(Index), KeyPath, Target, Section)
                Else
                    Dim Entry As New ConfigEntry With {
                        .KeyPath = KeyPath, .Section = Section, .Value = JsonValueText(Array(Index)), .LineIndex = -1}
                    ClassifyEntry(Entry, Entry.Value)
                    Target.Add(Entry)
                End If
            Next
        End If
    End Sub

    Private Function JsonValueText(Token As JToken) As String
        If Token.Type = JTokenType.String Then Return Token.ToString()
        If Token.Type = JTokenType.Boolean Then Return If(Token.ToObject(Of Boolean)(), "true", "false")
        If Token.Type = JTokenType.Null Then Return ""
        Return Token.ToString(Newtonsoft.Json.Formatting.None)
    End Function

    ''' <summary>
    ''' YAML：只处理「key: value」的扁平与两级结构，复杂结构交给原始文本模式。
    ''' </summary>
    Private Sub ParseYaml(File As ConfigFile)
        Dim Lines As String() = File.Raw.Replace(vbCrLf, vbLf).Split(CChar(vbLf))
        Dim Section As String = ""
        Dim PendingComment As String = ""
        For Index = 0 To Lines.Length - 1
            Dim Line As String = Lines(Index)
            Dim Trimmed As String = Line.Trim()
            If Trimmed = "" Then
                PendingComment = ""
                Continue For
            End If
            If Trimmed.StartsWith("#") Then
                PendingComment = Trimmed.TrimStart("#"c).Trim()
                Continue For
            End If
            Dim Indent As Integer = Line.Length - Line.TrimStart().Length
            Dim Colon As Integer = Trimmed.IndexOf(":"c)
            If Colon <= 0 Then Continue For
            Dim Key As String = Trimmed.Substring(0, Colon).Trim()
            Dim ValueText As String = Trimmed.Substring(Colon + 1).Trim()
            If ValueText = "" Then
                Section = Key
                PendingComment = ""
                Continue For
            End If
            Dim CommentAt As Integer = ValueText.IndexOf(" #")
            Dim InlineComment As String = ""
            If CommentAt >= 0 Then
                InlineComment = ValueText.Substring(CommentAt + 1).Trim()
                ValueText = ValueText.Substring(0, CommentAt).Trim()
            End If
            Dim KeyPath As String = If(Indent > 0 AndAlso Section <> "", Section & "." & Key, Key)
            Dim Entry As New ConfigEntry With {
                .KeyPath = KeyPath, .Section = If(Indent > 0, Section, ""),
                .Value = ValueText,
                .Comment = If(InlineComment <> "", InlineComment, PendingComment),
                .LineIndex = Index,
                .ValueOffset = Line.IndexOf(":"c) + 1 + (Line.Substring(Line.IndexOf(":"c) + 1).Length - Line.Substring(Line.IndexOf(":"c) + 1).TrimStart().Length)}
            ClassifyEntry(Entry, ValueText)
            File.Entries.Add(Entry)
            PendingComment = ""
        Next
    End Sub

    ''' <summary>
    ''' 依值的字面形状推断控件类型。
    ''' </summary>
    Private Sub ClassifyEntry(Entry As ConfigEntry, Text As String)
        Dim Trimmed As String = If(Text, "").Trim().Trim(""""c)
        If Trimmed.Equals("true", StringComparison.OrdinalIgnoreCase) OrElse Trimmed.Equals("false", StringComparison.OrdinalIgnoreCase) Then
            Entry.Kind = EntryKind.BoolKind
            Entry.Value = If(Trimmed.Equals("true", StringComparison.OrdinalIgnoreCase), "true", "false")
        ElseIf Trimmed.StartsWith("[") OrElse Trimmed.StartsWith("(") Then
            Entry.Kind = EntryKind.ArrayKind
        ElseIf Integer.TryParse(Trimmed, Globalization.NumberStyles.Integer, Globalization.CultureInfo.InvariantCulture, Nothing) Then
            Entry.Kind = EntryKind.IntKind
        ElseIf Double.TryParse(Trimmed, Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture, Nothing) Then
            Entry.Kind = EntryKind.FloatKind
        Else
            Entry.Kind = EntryKind.StringKind
        End If
    End Sub

    ''' <summary>
    ''' 把内存中的条目写回文件。TOML 与 YAML 走行级替换以保留注释；JSON 重新序列化。
    ''' </summary>
    Public Function Save(File As ConfigFile) As String
        Try
            If File Is Nothing Then Return "没有打开的文件"
            Select Case File.Format
                Case ConfigFormat.Toml, ConfigFormat.Yaml
                    Return SaveByLine(File)
                Case ConfigFormat.Json
                    Return SaveJson(File)
                Case Else
                    IO.File.WriteAllText(File.Path, File.Raw, Global.System.Text.Encoding.UTF8)
                    Return Nothing
            End Select
        Catch ex As Exception
            Logger.Warn(ex, "保存配置文件失败")
            Return ex.Message
        End Try
    End Function

    Private Function SaveByLine(File As ConfigFile) As String
        Dim Lines As New List(Of String)(File.Raw.Replace(vbCrLf, vbLf).Split(CChar(vbLf)))
        For Each Entry In File.Entries
            If Entry.LineIndex < 0 OrElse Entry.LineIndex >= Lines.Count Then Continue For
            Dim Original As String = Lines(Entry.LineIndex)
            If File.Format = ConfigFormat.Toml Then
                Dim Eq As Integer = FindAssign(Original)
                If Eq < 0 Then Continue For
                Dim RightPart As String = Original.Substring(Eq + 1)
                Dim CommentAt As Integer = FindInlineComment(RightPart)
                Dim Tail As String = If(CommentAt >= 0, " " & RightPart.Substring(CommentAt), "")
                Lines(Entry.LineIndex) = Original.Substring(0, Eq + 1) & " " & RenderValue(Entry) & Tail
            Else
                Dim Colon As Integer = Original.IndexOf(":"c)
                If Colon < 0 Then Continue For
                Dim RightPart As String = Original.Substring(Colon + 1)
                Dim CommentAt As Integer = RightPart.IndexOf(" #")
                Dim Tail As String = If(CommentAt >= 0, RightPart.Substring(CommentAt), "")
                Lines(Entry.LineIndex) = Original.Substring(0, Colon + 1) & " " & RenderValue(Entry) & Tail
            End If
        Next
        IO.File.WriteAllText(File.Path, String.Join(vbLf, Lines), Global.System.Text.Encoding.UTF8)
        File.Raw = String.Join(vbLf, Lines)
        Return Nothing
    End Function

    Private Function SaveJson(File As ConfigFile) As String
        Dim Root As JToken = JToken.Parse(File.Raw)
        For Each Entry In File.Entries
            SetByPath(Root, Entry.KeyPath, ParseRawValue(Entry))
        Next
        Dim Text As String = Root.ToString(Newtonsoft.Json.Formatting.Indented)
        IO.File.WriteAllText(File.Path, Text, Global.System.Text.Encoding.UTF8)
        File.Raw = Text
        Return Nothing
    End Function

    Private Function ParseRawValue(Entry As ConfigEntry) As JToken
        Select Case Entry.Kind
            Case EntryKind.BoolKind
                Return New JValue(Entry.Value.Equals("true", StringComparison.OrdinalIgnoreCase))
            Case EntryKind.IntKind
                Dim Number As Long
                If Long.TryParse(Entry.Value, Number) Then Return New JValue(Number)
            Case EntryKind.FloatKind
                Dim Number As Double
                If Double.TryParse(Entry.Value, Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture, Number) Then Return New JValue(Number)
            Case EntryKind.ArrayKind
                Try
                    Return JToken.Parse(Entry.Value.Replace("'", """"))
                Catch
                End Try
        End Select
        Return New JValue(Entry.Value)
    End Function

    Private Sub SetByPath(Root As JToken, KeyPath As String, Value As JToken)
        Dim Parts As String() = KeyPath.Split("."c)
        Dim Current As JToken = Root
        For Index = 0 To Parts.Length - 2
            Dim NextToken As JToken = Nothing
            Dim Obj = TryCast(Current, JObject)
            If Obj IsNot Nothing Then
                NextToken = Obj(Parts(Index))
            Else
                Dim Array = TryCast(Current, JArray)
                Dim Position As Integer
                If Array IsNot Nothing AndAlso Integer.TryParse(Parts(Index), Position) AndAlso Position < Array.Count Then
                    NextToken = Array(Position)
                End If
            End If
            If NextToken Is Nothing Then Return
            Current = NextToken
        Next
        Dim LastPart As String = Parts(Parts.Length - 1)
        Dim ParentObj = TryCast(Current, JObject)
        If ParentObj IsNot Nothing Then
            ParentObj(LastPart) = Value
            Return
        End If
        Dim ParentArray = TryCast(Current, JArray)
        Dim LastIndex As Integer
        If ParentArray IsNot Nothing AndAlso Integer.TryParse(LastPart, LastIndex) AndAlso LastIndex < ParentArray.Count Then
            ParentArray(LastIndex) = Value
        End If
    End Sub

    ''' <summary>
    ''' 从注释里猜出这个选项的候选值，用来渲染下拉框。
    ''' 只认带引导词或方括号列表的写法，猜不出来就返回空列表。
    ''' </summary>
    Public Function Candidates(Entry As ConfigEntry) As List(Of String)
        Dim Result As New List(Of String)
        If Entry Is Nothing Then Return Result
        If Entry.Kind = EntryKind.BoolKind OrElse Entry.Kind = EntryKind.ArrayKind Then Return Result
        Dim Comment As String = If(Entry.Comment, "").Trim()
        If Comment.Length < 2 Then Return Result

        Dim Markers As String() = {"可选值", "可选项", "可选", "取值", "允许值", "options", "values", "allowed values", "choices"}
        Dim Body As String = Nothing
        For Each Marker In Markers
            Dim Index As Integer = Comment.IndexOf(Marker, StringComparison.OrdinalIgnoreCase)
            If Index < 0 Then Continue For
            Body = Comment.Substring(Index + Marker.Length)
            Exit For
        Next
        If Body Is Nothing Then
            '没有引导词时，只接受被方括号包住的一段
            Dim Left As Integer = Comment.IndexOfAny({"["c, "("c})
            If Left < 0 Then Return Result
            Dim Right As Integer = Comment.IndexOfAny({"]"c, ")"c}, Left + 1)
            If Right <= Left Then Return Result
            Body = Comment.Substring(Left + 1, Right - Left - 1)
        Else
            Body = Body.TrimStart(":"c, "："c, "="c, " "c, "为"c)
            Dim Left As Integer = Body.IndexOfAny({"["c, "("c})
            If Left >= 0 Then
                Dim Right As Integer = Body.IndexOfAny({"]"c, ")"c}, Left + 1)
                If Right > Left Then Body = Body.Substring(Left + 1, Right - Left - 1)
            End If
        End If

        For Each Token In Body.Split({","c, ";"c, "|"c, "、"c, "/"c})
            Dim Value As String = Token.Trim().Trim(""""c, "'"c, "."c, " "c)
            If Value.Length = 0 OrElse Value.Length > 24 Then Continue For
            If Value.Contains(" ") AndAlso Not Value.Contains("_") Then Continue For
            If Not Result.Any(Function(V) String.Equals(V, Value, StringComparison.OrdinalIgnoreCase)) Then Result.Add(Value)
            If Result.Count >= 12 Then Exit For
        Next
        If Result.Count < 2 Then Result.Clear()
        Return Result
    End Function

    ''' <summary>
    ''' 按条目类型渲染成配置文件里的字面写法。
    ''' </summary>
    Public Function RenderValue(Entry As ConfigEntry) As String
        Select Case Entry.Kind
            Case EntryKind.BoolKind
                Return If(Entry.Value.Equals("true", StringComparison.OrdinalIgnoreCase), "true", "false")
            Case EntryKind.IntKind, EntryKind.FloatKind, EntryKind.ArrayKind
                Return If(Entry.Value, "0")
            Case Else
                Return """" & If(Entry.Value, "").Replace("\", "\\").Replace("""", "\""") & """"
        End Select
    End Function

    ''' <summary>
    ''' 格式检查：返回问题列表，空列表表示没有发现问题。
    ''' </summary>
    Public Function Check(File As ConfigFile) As List(Of String)
        Dim Issues As New List(Of String)
        If File Is Nothing Then
            Issues.Add("没有打开的文件")
            Return Issues
        End If
        If Not String.IsNullOrEmpty(File.ParseError) Then Issues.Add(File.ParseError)
        If File.Format = ConfigFormat.Json Then
            Try
                JToken.Parse(File.Raw)
            Catch ex As Exception
                Issues.Add("JSON 语法错误：" & ex.Message)
            End Try
        End If
        Dim Seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each Entry In File.Entries
            If Not Seen.Add(Entry.KeyPath) Then Issues.Add($"重复的键：{Entry.KeyPath}")
            Select Case Entry.Kind
                Case EntryKind.IntKind
                    Dim Number As Long
                    If Not Long.TryParse(Entry.Value, Number) Then Issues.Add($"{Entry.KeyPath} 不是合法整数：{Entry.Value}")
                Case EntryKind.FloatKind
                    Dim Number As Double
                    If Not Double.TryParse(Entry.Value, Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture, Number) Then
                        Issues.Add($"{Entry.KeyPath} 不是合法小数：{Entry.Value}")
                    End If
                Case EntryKind.BoolKind
                    If Not (Entry.Value.Equals("true", StringComparison.OrdinalIgnoreCase) OrElse Entry.Value.Equals("false", StringComparison.OrdinalIgnoreCase)) Then
                        Issues.Add($"{Entry.KeyPath} 不是合法布尔值：{Entry.Value}")
                    End If
            End Select
        Next
        If File.Entries.Count = 0 AndAlso String.IsNullOrEmpty(File.ParseError) Then Issues.Add("没有解析出任何配置项")
        Return Issues
    End Function

    ''' <summary>
    ''' 把条目恢复到打开时的快照。
    ''' </summary>
    Public Sub ResetToBaseline(File As ConfigFile)
        If File Is Nothing Then Return
        For Each Entry In File.Entries
            Dim Original As String = Nothing
            If File.Baseline.TryGetValue(Entry.KeyPath, Original) Then Entry.Value = Original
        Next
    End Sub

    ''' <summary>
    ''' 列出与基线不同的条目，格式为「键：旧 → 新」。
    ''' </summary>
    Public Function Diff(File As ConfigFile) As List(Of String)
        Dim Result As New List(Of String)
        If File Is Nothing Then Return Result
        For Each Entry In File.Entries
            Dim Original As String = Nothing
            If Not File.Baseline.TryGetValue(Entry.KeyPath, Original) Then Continue For
            If Not String.Equals(Original, Entry.Value, StringComparison.Ordinal) Then
                Result.Add($"{Entry.KeyPath}：{Original} → {Entry.Value}")
            End If
        Next
        Return Result
    End Function

    ''' <summary>
    ''' 备份到临时目录，返回备份路径。
    ''' </summary>
    Public Function Backup(File As ConfigFile) As String
        Try
            If File Is Nothing Then Return Nothing
            DirectoryUtils.Create(PathTemp & "ConfigBackup\")
            Dim Target As String = PathTemp & "ConfigBackup\" & IO.Path.GetFileName(File.Path) & "." & Date.Now.ToString("yyyyMMddHHmmss") & ".bak"
            IO.File.WriteAllText(Target, File.Raw, Global.System.Text.Encoding.UTF8)
            Return Target
        Catch ex As Exception
            Logger.Warn(ex, "备份配置文件失败")
            Return Nothing
        End Try
    End Function

End Module