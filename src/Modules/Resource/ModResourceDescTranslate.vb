Imports System.Net.Http
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports Newtonsoft.Json.Linq

''' <summary>
''' 资源（Mod、整合包、资源包、光影等）简介的自动翻译：
''' 英文简介异步翻译为简体中文并持久化缓存，优先使用已配置的 DeepSeek，失败时回退到 MyMemory。
''' </summary>
Public Module ModResourceDescTranslate

    Private ReadOnly CacheLock As New Object
    Private ReadOnly Cache As New Dictionary(Of String, String)(StringComparer.Ordinal)
    Private CacheLoaded As Boolean = False
    Private Dirty As Boolean = False

    Private ReadOnly QueueLock As New Object
    Private ReadOnly PendingCallbacks As New Dictionary(Of String, List(Of Action(Of String)))(StringComparer.Ordinal)
    Private ReadOnly PendingQueue As New Queue(Of String)
    Private ReadOnly PendingSet As New HashSet(Of String)(StringComparer.Ordinal)
    Private WorkerRunning As Boolean = False

    Private QuotaExhausted As Boolean = False
    Private LastMyMemoryTime As Date = Date.MinValue

    Private ReadOnly HttpShared As HttpClient = CreateHttp()

    Private Function CreateHttp() As HttpClient
        Try
            Net.ServicePointManager.DefaultConnectionLimit = 64
            Net.ServicePointManager.Expect100Continue = False
        Catch ex As Exception
        End Try
        Dim Client As New HttpClient
        Client.Timeout = TimeSpan.FromSeconds(30)
        Return Client
    End Function

    Private Function CachePath() As String
        Return PathPure.Value & "Cache\ResourceDescZh.json"
    End Function

    Private Sub EnsureLoaded()
        If CacheLoaded Then Return
        SyncLock CacheLock
            If CacheLoaded Then Return
            CacheLoaded = True
            Try
                Dim Path As String = CachePath()
                If FileUtils.Exists(Path) Then
                    Dim Text As String = FileUtils.TryReadAsString(Path)
                    If Not String.IsNullOrWhiteSpace(Text) Then
                        Dim Obj As JObject = JObject.Parse(Text)
                        For Each Pair As JProperty In Obj.Properties()
                            Dim Value As String = If(Pair.Value Is Nothing, "", Pair.Value.ToString())
                            If Not String.IsNullOrWhiteSpace(Value) Then Cache(Pair.Name) = Value
                        Next
                    End If
                End If
            Catch ex As Exception
                Logger.Warn(ex, "读取资源简介翻译缓存失败")
            End Try
        End SyncLock
    End Sub

    Private Sub SaveCache()
        Try
            Dim Obj As New JObject
            SyncLock CacheLock
                If Not Dirty Then Return
                Dirty = False
                For Each Pair In Cache
                    Obj(Pair.Key) = Pair.Value
                Next
            End SyncLock
            DirectoryUtils.Create(PathPure.Value & "Cache\")
            IO.File.WriteAllText(CachePath(), Obj.ToString(Newtonsoft.Json.Formatting.None), New UTF8Encoding(False))
        Catch ex As Exception
            Logger.Warn(ex, "保存资源简介翻译缓存失败")
        End Try
    End Sub

    ''' <summary>
    ''' 判断文本是否需要翻译为中文（含英文且不含中文）。
    ''' </summary>
    Public Function IsTranslatable(Source As String) As Boolean
        If String.IsNullOrWhiteSpace(Source) Then Return False
        Dim Text As String = Source.Trim()
        If Text.Length < 4 Then Return False
        If Regex.IsMatch(Text, "[一-鿿]") Then Return False
        If Not Regex.IsMatch(Text, "[A-Za-z]") Then Return False
        '纯符号、网址或全是数字/版本号的内容不翻译
        If Text.StartsWithF("http://") OrElse Text.StartsWithF("https://") Then Return False
        Return True
    End Function

    Public Function GetCached(Source As String) As String
        If String.IsNullOrEmpty(Source) Then Return Nothing
        EnsureLoaded()
        SyncLock CacheLock
            Dim Value As String = Nothing
            If Cache.TryGetValue(Source, Value) Then Return Value
        End SyncLock
        Return Nothing
    End Function

    ''' <summary>
    ''' 请求翻译一段简介。命中缓存时立即在 UI 线程回调；否则后台翻译完成后在 UI 线程回调。
    ''' 翻译失败不会回调，界面保持原文。
    ''' </summary>
    Public Sub Request(Source As String, Callback As Action(Of String))
        If Callback Is Nothing OrElse Not IsTranslatable(Source) Then Return
        Dim Cached As String = GetCached(Source)
        If Cached IsNot Nothing Then
            RunInUi(Sub() Callback(Cached))
            Return
        End If
        Dim StartWorker As Boolean = False
        SyncLock QueueLock
            Dim List As List(Of Action(Of String)) = Nothing
            If Not PendingCallbacks.TryGetValue(Source, List) Then
                List = New List(Of Action(Of String))
                PendingCallbacks(Source) = List
            End If
            List.Add(Callback)
            If Not PendingSet.Contains(Source) Then
                PendingSet.Add(Source)
                PendingQueue.Enqueue(Source)
            End If
            If Not WorkerRunning Then
                WorkerRunning = True
                StartWorker = True
            End If
        End SyncLock
        If StartWorker Then
            Task.Run(AddressOf WorkerLoop)
        End If
    End Sub

    Private Sub WorkerLoop()
        While True
            Dim Batch As New List(Of String)
            SyncLock QueueLock
                While PendingQueue.Count > 0 AndAlso Batch.Count < 6
                    Dim Source As String = PendingQueue.Dequeue()
                    PendingSet.Remove(Source)
                    Batch.Add(Source)
                End While
                If Batch.Count = 0 Then
                    WorkerRunning = False
                    Return
                End If
            End SyncLock

            Dim Results As List(Of String) = Nothing
            Try
                Results = TranslateDeepSeekBatch(Batch)
            Catch ex As Exception
                Results = Nothing
            End Try
            If Results Is Nothing OrElse Results.Count <> Batch.Count Then
                Results = New List(Of String)
                For Each Source In Batch
                    Dim Translated As String = Nothing
                    Try
                        Translated = TranslateMyMemory(Source)
                    Catch ex As Exception
                        Translated = Nothing
                    End Try
                    Results.Add(Translated)
                    Thread.Sleep(80)
                Next
            End If

            Dim AnySuccess As Boolean = False
            For i = 0 To Batch.Count - 1
                Dim Source As String = Batch(i)
                Dim Translated As String = If(Results IsNot Nothing AndAlso i < Results.Count, Results(i), Nothing)
                Dim Callbacks As List(Of Action(Of String)) = Nothing
                SyncLock QueueLock
                    If PendingCallbacks.TryGetValue(Source, Callbacks) Then PendingCallbacks.Remove(Source)
                End SyncLock
                Translated = CleanTranslation(Source, Translated)
                If Translated Is Nothing Then Continue For
                SyncLock CacheLock
                    Cache(Source) = Translated
                    Dirty = True
                End SyncLock
                AnySuccess = True
                Dim FinalText As String = Translated
                If Callbacks IsNot Nothing AndAlso Callbacks.Any() Then
                    RunInUi(Sub()
                                For Each Callback In Callbacks
                                    Try
                                        Callback(FinalText)
                                    Catch ex As Exception
                                    End Try
                                Next
                            End Sub)
                End If
            Next
            If AnySuccess Then SaveCache()
        End While
    End Sub

    Private Function CleanTranslation(Source As String, Translated As String) As String
        If String.IsNullOrWhiteSpace(Translated) Then Return Nothing
        Dim Result As String = Translated.Trim()
        If Result.StartsWithF("```") Then
            Result = Regex.Replace(Result, "^```[a-zA-Z]*", "").Trim()
            If Result.EndsWithF("```") Then Result = Result.Substring(0, Result.Length - 3).Trim()
        End If
        If Result.Length < 2 Then Return Nothing
        If String.Equals(Result, Source.Trim(), StringComparison.OrdinalIgnoreCase) Then Return Nothing
        '目标语言应为中文；若完全没有中文则视为翻译失败，避免把英文原样缓存
        If Not Regex.IsMatch(Result, "[一-鿿]") Then Return Nothing
        Return Result
    End Function

    Private Function TranslateDeepSeekBatch(Texts As List(Of String)) As List(Of String)
        Try
            Dim Proxy As String = Settings.Get(Of String)("DeepSeekProxy")
            Dim Key As String = ModAutoTranslate.GetDeepSeekKey()
            If String.IsNullOrWhiteSpace(Proxy) AndAlso String.IsNullOrWhiteSpace(Key) Then Return Nothing
            Dim InputArr As New JArray
            For Each S In Texts
                InputArr.Add(S)
            Next
            Dim Body As New JObject
            Body("model") = "deepseek-chat"
            Body("temperature") = 0
            Body("max_tokens") = 3000
            Dim Messages As New JArray
            Messages.Add(New JObject From {{"role", "system"}, {"content", "你是翻译引擎。把用户给出的 JSON 字符串数组里的每条 Minecraft 资源简介翻译成简体中文。保留 Mod 名称、专有名词与标点，不要添加解释。只输出与输入等长的 JSON 字符串数组。"}})
            Messages.Add(New JObject From {{"role", "user"}, {"content", InputArr.ToString(Newtonsoft.Json.Formatting.None)}})
            Body("messages") = Messages
            Dim Endpoint As String = If(String.IsNullOrWhiteSpace(Proxy), "https://api.deepseek.com/chat/completions", Proxy.Trim())
            Using Req As New HttpRequestMessage(HttpMethod.Post, Endpoint)
                If Not String.IsNullOrWhiteSpace(Key) AndAlso String.IsNullOrWhiteSpace(Proxy) Then Req.Headers.TryAddWithoutValidation("Authorization", "Bearer " & Key.Trim())
                Req.Content = New StringContent(Body.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json")
                Dim SendTask As Task(Of HttpResponseMessage) = HttpShared.SendAsync(Req)
                If Not SendTask.Wait(25000) Then Return Nothing
                Using Resp As HttpResponseMessage = SendTask.Result
                    If Not Resp.IsSuccessStatusCode Then Return Nothing
                    Dim Json As JObject = JObject.Parse(Resp.Content.ReadAsStringAsync().Result)
                    Dim Content As String = Json("choices")?(0)?("message")?("content")?.ToString()?.Trim()
                    If String.IsNullOrWhiteSpace(Content) Then Return Nothing
                    If Content.StartsWithF("```") Then
                        Content = Regex.Replace(Content, "^```[a-zA-Z]*", "").Trim()
                        If Content.EndsWithF("```") Then Content = Content.Substring(0, Content.Length - 3).Trim()
                    End If
                    Dim Arr As JArray = JArray.Parse(Content)
                    If Arr.Count <> Texts.Count Then Return Nothing
                    Dim Result As New List(Of String)
                    For Each Item In Arr
                        Result.Add(If(Item.Type = JTokenType.String, Item.ToString(), ""))
                    Next
                    Return Result
                End Using
            End Using
        Catch ex As Exception
            Logger.Warn(ex, "DeepSeek 批量翻译资源简介失败")
            Return Nothing
        End Try
    End Function

    Private Function TranslateMyMemory(Source As String) As String
        If QuotaExhausted Then Return Nothing
        Dim Parts As New List(Of String)
        Dim Rest As String = Source.Trim()
        While Rest.Length > 450
            Dim Cut As Integer = Rest.LastIndexOf(" "c, 450)
            If Cut < 100 Then Cut = 450
            Parts.Add(Rest.Substring(0, Cut).Trim())
            Rest = Rest.Substring(Cut).TrimStart()
        End While
        If Rest <> "" Then Parts.Add(Rest)
        Dim Builder As New StringBuilder
        For Each Part In Parts
            Dim Piece As String = TranslateMyMemoryChunk(Part)
            If String.IsNullOrWhiteSpace(Piece) Then Return Nothing
            If Builder.Length > 0 Then Builder.Append(" ")
            Builder.Append(Piece.Trim())
        Next
        Return Builder.ToString()
    End Function

    Private Function TranslateMyMemoryChunk(Text As String) As String
        Try
            Dim Wait As Integer = 160 - CInt((Date.Now - LastMyMemoryTime).TotalMilliseconds)
            If Wait > 0 Then Thread.Sleep(Wait)
            LastMyMemoryTime = Date.Now
            Dim Url As String = "https://api.mymemory.translated.net/get?q=" & Uri.EscapeDataString(Text) & "&langpair=en|zh-CN"
            Using Req As New HttpRequestMessage(HttpMethod.Get, Url)
                Req.Headers.TryAddWithoutValidation("User-Agent", ModAutoTranslate.TranslateUserAgent)
                Using Resp As HttpResponseMessage = HttpShared.SendAsync(Req).Result
                    If Not Resp.IsSuccessStatusCode Then Return Nothing
                    Dim Json As String = Resp.Content.ReadAsStringAsync().Result
                    Dim Obj As JObject = JObject.Parse(Json)
                    If Obj("quotaFinished") IsNot Nothing AndAlso Obj("quotaFinished").ToObject(Of Boolean) Then
                        QuotaExhausted = True
                        Return Nothing
                    End If
                    Dim Translated As String = Obj("responseData")?("translatedText")?.ToString()
                    If String.IsNullOrWhiteSpace(Translated) Then Return Nothing
                    If Translated.Contains("MYMEMORY WARNING") OrElse Translated.Contains("INVALID LANGUAGE PAIR") Then
                        QuotaExhausted = True
                        Return Nothing
                    End If
                    Return Translated
                End Using
            End Using
        Catch ex As Exception
            Logger.Warn(ex, "MyMemory 翻译资源简介失败")
            Return Nothing
        End Try
    End Function

End Module
