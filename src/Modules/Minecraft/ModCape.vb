Imports Newtonsoft.Json.Linq
Imports System.Net
Imports System.Net.Http

Public Class CapeInfo
    Public Property Id As String = ""
    Public Property AliasName As String = ""
    Public Property Name As String = ""
    Public Property Url As String = ""
    Public Property IsActive As Boolean = False
End Class

''' <summary>
''' 正版账号披风相关逻辑：登录状态判断、披风列表获取、切换披风与贴图缓存。
''' </summary>
Public Module ModCape

    Public Const ProfileUrl As String = "https://api.minecraftservices.com/minecraft/profile"
    Public Const CapeActiveUrl As String = "https://api.minecraftservices.com/minecraft/profile/capes/active"

    Public ReadOnly CapeNameMap As New Dictionary(Of String, String) From {
        {"Migrator", "迁移者披风"}, {"MapMaker", "Realms 地图制作者披风"}, {"Moderator", "Mojira 管理员披风"},
        {"Translator-Chinese", "Crowdin 中文翻译者披风"}, {"Translator", "Crowdin 翻译者披风"}, {"Cobalt", "Cobalt 披风"},
        {"Vanilla", "原版披风"}, {"Minecon2011", "Minecon 2011 参与者披风"}, {"Minecon2012", "Minecon 2012 参与者披风"},
        {"Minecon2013", "Minecon 2013 参与者披风"}, {"Minecon2015", "Minecon 2015 参与者披风"}, {"Minecon2016", "Minecon 2016 参与者披风"},
        {"Cherry Blossom", "樱花披风"}, {"15th Anniversary", "15 周年纪念披风"}, {"Purple Heart", "紫色心形披风"},
        {"Follower's", "追随者披风"}, {"MCC 15th Year", "MCC 15 周年披风"}, {"Minecraft Experience", "村民救援披风"},
        {"Mojang Office", "Mojang 办公室披风"}, {"Home", "家园披风"}, {"Menace", "入侵披风"}, {"Yearn", "渴望披风"},
        {"Common", "普通披风"}, {"Pan", "薄煎饼披风"}, {"Founder's", "创始人披风"}, {"Copper", "铜披风"},
        {"Zombie Horse", "僵尸马披风"}, {"Builder", "建造者披风"}, {"Crafter", "工匠披风"}, {"Aurora", "极光披风"}
    }

    ''' <summary>
    ''' 当前是否已登录正版（微软）Minecraft 账号。
    ''' </summary>
    Public Function IsOfficialLogin() As Boolean
        Try
            If Settings.Get(Of McLoginType)("LoginType") <> McLoginType.Ms Then Return False
            Return Settings.Get(Of String)("CacheMsV2Access") <> "" AndAlso
                   Settings.Get(Of String)("CacheMsV2OAuthRefresh") <> "" AndAlso
                   Settings.Get(Of String)("CacheMsV2Uuid") <> "" AndAlso
                   Settings.Get(Of String)("CacheMsV2Name") <> ""
        Catch ex As Exception
            Return False
        End Try
    End Function

    ''' <summary>
    ''' 正版账号信息变化时通知主窗体刷新衣橱入口的显示状态。
    ''' </summary>
    Public Sub NotifyAccountChanged()
        RunInUi(Sub()
                    Try
                        If FrmMain IsNot Nothing Then FrmMain.RefreshWardrobeRailVisibility()
                    Catch ex As Exception
                    End Try
                End Sub)
    End Sub

    Public Function GetAccountName() As String
        Try
            Return Settings.Get(Of String)("CacheMsV2Name")
        Catch ex As Exception
            Return ""
        End Try
    End Function

    Public Function GetCachedProfile() As JObject
        Try
            Dim Raw As String = Settings.Get(Of String)("CacheMsV2ProfileJson")
            If String.IsNullOrWhiteSpace(Raw) Then Return Nothing
            Return Raw.DeserializeJson()
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    Public Function GetCapeDisplayName(AliasKey As String, Optional Fallback As String = "") As String
        If Not String.IsNullOrWhiteSpace(AliasKey) Then
            Dim Mapped As String = Nothing
            If CapeNameMap.TryGetValue(AliasKey, Mapped) Then Return Mapped
            Return AliasKey
        End If
        If Not String.IsNullOrWhiteSpace(Fallback) Then Return Fallback
        Return "披风"
    End Function

    Public Function ParseCapes(Profile As JObject) As List(Of CapeInfo)
        Dim Result As New List(Of CapeInfo)
        If Profile Is Nothing Then Return Result
        Try
            Dim CapesToken As JToken = Profile("capes")
            If CapesToken Is Nothing OrElse TypeOf CapesToken IsNot JArray Then Return Result
            For Each Token As JToken In CType(CapesToken, JArray)
                Dim Obj As JObject = TryCast(Token, JObject)
                If Obj Is Nothing Then Continue For
                Dim Id As String = If(Obj("id")?.ToString(), "")
                If Id = "" Then Continue For
                Dim AliasName As String = If(Obj("alias")?.ToString(), "")
                Result.Add(New CapeInfo With {
                    .Id = Id,
                    .AliasName = AliasName,
                    .Name = GetCapeDisplayName(AliasName, If(Obj("name")?.ToString(), "")),
                    .Url = If(Obj("url")?.ToString(), "").Replace("http://", "https://"),
                    .IsActive = String.Equals(If(Obj("state")?.ToString(), ""), "ACTIVE", StringComparison.OrdinalIgnoreCase)
                })
            Next
        Catch ex As Exception
            Logger.Warn(ex, "解析披风列表失败")
        End Try
        Return Result
    End Function

    Public Function GetCachedCapes() As List(Of CapeInfo)
        Return ParseCapes(GetCachedProfile())
    End Function

    Public Function GetProfileSkinSlim() As Boolean
        Try
            Dim Profile As JObject = GetCachedProfile()
            If Profile Is Nothing Then Return False
            Dim SkinsToken As JToken = Profile("skins")
            If SkinsToken Is Nothing OrElse TypeOf SkinsToken IsNot JArray Then Return False
            For Each Token As JToken In CType(SkinsToken, JArray)
                Dim Obj As JObject = TryCast(Token, JObject)
                If Obj Is Nothing Then Continue For
                If String.Equals(If(Obj("state")?.ToString(), ""), "ACTIVE", StringComparison.OrdinalIgnoreCase) Then
                    Dim SkinVariant As String = If(Obj("variant")?.ToString(), "")
                    Return String.Equals(SkinVariant, "SLIM", StringComparison.OrdinalIgnoreCase)
                End If
            Next
        Catch ex As Exception
        End Try
        Return False
    End Function

    Private Function EnsureAccessToken(ForceRefresh As Boolean) As String
        If Not ForceRefresh Then
            Dim Token As String = Settings.Get(Of String)("CacheMsV2Access")
            If Token <> "" Then Return Token
        End If
        Try
            McLoginMsLoader.WaitForExit(PageLoginMsSkin.GetLoginData(), IsForceRestart:=True)
        Catch ex As Exception
            Logger.Warn(ex, "刷新正版登录信息失败")
        End Try
        If McLoginMsLoader.State = LoadState.Finished Then
            If McLoginMsLoader.Output.AccessToken <> "" Then Return McLoginMsLoader.Output.AccessToken
        End If
        Throw New Exception("正版账号登录已失效，请重新登录")
    End Function

    Private Sub SaveProfile(Profile As JObject)
        If Profile Is Nothing Then Return
        Try
            Dim Raw As String = Profile.ToString(Newtonsoft.Json.Formatting.None)
            Settings.Set("CacheMsV2ProfileJson", Raw)
            If McLoginMsLoader.State = LoadState.Finished Then
                McLoginMsLoader.Output.ProfileJson = Raw
            End If
        Catch ex As Exception
            Logger.Warn(ex, "保存正版档案失败")
        End Try
    End Sub

    Private Sub ApplyProfileIdentity(Profile As JObject)
        Try
            Dim NewUuid As String = If(Profile("id")?.ToString(), "")
            Dim NewName As String = If(Profile("name")?.ToString(), "")
            If NewUuid <> "" AndAlso NewUuid <> Settings.Get(Of String)("CacheMsV2Uuid") Then Settings.Set("CacheMsV2Uuid", NewUuid)
            If NewName <> "" AndAlso NewName <> Settings.Get(Of String)("CacheMsV2Name") Then Settings.Set("CacheMsV2Name", NewName)
        Catch ex As Exception
        End Try
    End Sub

    ''' <summary>
    ''' 从 Mojang 获取最新的正版档案与披风列表（阻塞调用，请在后台线程使用）。
    ''' </summary>
    Public Function FetchProfile() As List(Of CapeInfo)
        Dim Token As String = EnsureAccessToken(False)
        Dim Result As String = Nothing
        Dim Retried As Boolean = False
Retry:
        Try
            Result = NetRequestByClient(ProfileUrl, HttpMethod.Get, Headers:={{"Authorization", "Bearer " & Token}}, RequireJson:=True, Timeout:=20000)
        Catch ex As Exception
            If TypeOf ex Is HttpRequestCodeException AndAlso CType(ex, HttpRequestCodeException).StatusCode = HttpStatusCode.Unauthorized AndAlso Not Retried Then
                Retried = True
                Token = EnsureAccessToken(True)
                GoTo Retry
            End If
            Throw
        End Try
        Dim Json As JObject = Result.DeserializeJson()
        If Json Is Nothing Then Throw New Exception("正版档案返回为空")
        SaveProfile(Json)
        ApplyProfileIdentity(Json)
        Return ParseCapes(Json)
    End Function

    Private Sub UpdateCachedActiveCape(CapeId As String)
        Try
            Dim Profile As JObject = GetCachedProfile()
            If Profile Is Nothing Then Return
            Dim CapesToken As JToken = Profile("capes")
            If CapesToken IsNot Nothing AndAlso TypeOf CapesToken Is JArray Then
                For Each Token As JToken In CType(CapesToken, JArray)
                    Dim Obj As JObject = TryCast(Token, JObject)
                    If Obj Is Nothing Then Continue For
                    Dim IsTarget As Boolean = CapeId <> "" AndAlso String.Equals(If(Obj("id")?.ToString(), ""), CapeId, StringComparison.Ordinal)
                    Obj("state") = If(IsTarget, "ACTIVE", "INACTIVE")
                Next
            End If
            SaveProfile(Profile)
        Catch ex As Exception
            Logger.Warn(ex, "更新本地披风状态失败")
        End Try
    End Sub

    ''' <summary>
    ''' 设置当前使用的披风；CapeId 为空表示卸下披风。返回 Nothing 表示成功，否则为错误信息（阻塞调用）。
    ''' </summary>
    Public Function SetActiveCape(CapeId As String) As String
        Dim Token As String = ""
        Try
            Token = EnsureAccessToken(False)
        Catch ex As Exception
            Return ex.Message
        End Try
        Dim Retried As Boolean = False
        Dim Method As HttpMethod = If(String.IsNullOrEmpty(CapeId), HttpMethod.Delete, HttpMethod.Put)
        Dim Content As Object = If(String.IsNullOrEmpty(CapeId), Nothing, New JObject(New JProperty("capeId", CapeId)).ToString(Newtonsoft.Json.Formatting.None))
Retry:
        Try
            Dim Raw As String = NetRequestByClient(CapeActiveUrl, Method, Content, "application/json", "*/*", 20000,
                                                   Headers:={{"Authorization", "Bearer " & Token}})
            If Not String.IsNullOrWhiteSpace(Raw) AndAlso (Raw.Contains("""errorMessage""") OrElse Raw.Contains("""error""")) Then
                Try
                    Dim Obj As JObject = Raw.DeserializeJson()
                    Dim Msg As String = If(Obj("errorMessage")?.ToString(), If(Obj("error")?.ToString(), ""))
                    If Msg <> "" Then Return Msg
                Catch ex As Exception
                End Try
                Return "更改披风失败"
            End If
            UpdateCachedActiveCape(CapeId)
            Return Nothing
        Catch ex As Exception
            If TypeOf ex Is HttpRequestCodeException Then
                Dim ReqEx As HttpRequestCodeException = CType(ex, HttpRequestCodeException)
                If ReqEx.StatusCode = HttpStatusCode.Unauthorized AndAlso Not Retried Then
                    Retried = True
                    Try
                        Token = EnsureAccessToken(True)
                    Catch innerEx As Exception
                        Return innerEx.Message
                    End Try
                    GoTo Retry
                End If
                If ReqEx.StatusCode = HttpStatusCode.BadRequest OrElse ReqEx.StatusCode = HttpStatusCode.Forbidden Then
                    Try
                        If Not String.IsNullOrWhiteSpace(ReqEx.Response) Then
                            Dim Obj As JObject = ReqEx.Response.DeserializeJson()
                            Dim Msg As String = If(Obj("errorMessage")?.ToString(), If(Obj("error")?.ToString(), ""))
                            If Msg <> "" Then Return Msg
                        End If
                    Catch innerEx As Exception
                    End Try
                End If
            End If
            If ex.IsBadNetwork Then Return "连接 Mojang 服务器超时，请稍后再试"
            Logger.Warn(ex, "更改披风失败")
            Return "更改披风失败：" & ex.Message
        End Try
    End Function

    Public Function GetCapeCachePath(Cape As CapeInfo) As String
        If Cape Is Nothing OrElse String.IsNullOrWhiteSpace(Cape.Url) Then Return ""
        Dim Url As String = Cape.Url.Replace("http://", "https://")
        Return PathTemp & "Cache\Cape\" & Url.GetStableHashCode() & ".png"
    End Function

    Public Function GetCachedCapeTexturePath(Cape As CapeInfo) As String
        Dim FilePath As String = GetCapeCachePath(Cape)
        If FilePath <> "" AndAlso FileUtils.Exists(FilePath) Then Return FilePath
        Return ""
    End Function

    ''' <summary>
    ''' 下载披风贴图到本地缓存并返回路径（阻塞调用，请在后台线程使用）。
    ''' </summary>
    Public Function DownloadCapeTexture(Cape As CapeInfo) As String
        If Cape Is Nothing OrElse String.IsNullOrWhiteSpace(Cape.Url) Then Return ""
        Dim FilePath As String = GetCapeCachePath(Cape)
        If FilePath = "" Then Return ""
        If FileUtils.Exists(FilePath) Then Return FilePath
        DirectoryUtils.Create(PathTemp & "Cache\Cape\")
        Dim TempPath As String = FilePath & ".PCLDownloading"
        Try
            NetDownloadByClient(Cape.Url.Replace("http://", "https://"), TempPath)
            If FileUtils.Exists(TempPath) Then FileUtils.Move(TempPath, FilePath)
        Catch ex As Exception
            FileUtils.Delete(TempPath)
            Throw
        End Try
        Return FilePath
    End Function

    ''' <summary>
    ''' 获取当前正版账号的皮肤贴图路径，并判断是否为 Slim 模型（阻塞调用）。
    ''' </summary>
    Public Function GetOfficialSkinPath(ByRef IsSlim As Boolean) As String
        IsSlim = False
        Dim Name As String = Settings.Get(Of String)("CacheMsV2Name")
        Dim Uuid As String = Settings.Get(Of String)("CacheMsV2Uuid")
        Dim Fallback As String = PathImage & "Skins/" & McSkinSex(McLoginLegacyUuid(Name)) & ".png"
        Dim Result As String = Fallback
        Try
            If Uuid <> "" Then
                Dim Address As String = McSkinGetAddress(Uuid, "Ms")
                Result = McSkinDownload(Address)
            End If
        Catch ex As Exception
            Logger.Info("获取正版皮肤失败，使用默认皮肤：" & ex.Message)
        End Try
        Try
            If Not Result.StartsWithF("pack://") AndAlso IO.File.Exists(Result) Then
                Using Bmp As New System.Drawing.Bitmap(Result)
                    If Bmp.Width = 64 AndAlso Bmp.Height = 64 AndAlso Bmp.GetPixel(54, 20).A = 0 Then
                        IsSlim = True
                    End If
                End Using
            End If
        Catch ex As Exception
        End Try
        If Not IsSlim Then IsSlim = GetProfileSkinSlim()
        Return Result
    End Function

End Module
