Imports System.Collections.Generic
Imports System.Linq

''' <summary>
''' 投影文件的中文检索：英文文件名靠关键词对照表翻成中文标签，
''' 中文查询再翻回英文词组去匹配，从而让中文也能搜到 GitHub 上的投影。
''' </summary>
Public Module ModLitematicZh

    Private ReadOnly Pairs As New List(Of KeyValuePair(Of String, String())) From {
        New KeyValuePair(Of String, String())("城堡", {"castle", "fortress", "keep", "citadel"}),
        New KeyValuePair(Of String, String())("村庄", {"village", "villa", "town", "settlement"}),
        New KeyValuePair(Of String, String())("房子", {"house", "home", "cottage", "cabin", "hut", "building", "mansion", "manor"}),
        New KeyValuePair(Of String, String())("塔", {"tower", "spire", "pagoda"}),
        New KeyValuePair(Of String, String())("桥", {"bridge"}),
        New KeyValuePair(Of String, String())("农场", {"farm", "field", "crop"}),
        New KeyValuePair(Of String, String())("刷怪塔", {"mob", "spawner", "grinder", "mobfarm", "xp"}),
        New KeyValuePair(Of String, String())("红石", {"redstone", "contraption", "machine", "circuit"}),
        New KeyValuePair(Of String, String())("传送门", {"portal", "netherportal", "gateway"}),
        New KeyValuePair(Of String, String())("下界", {"nether", "hell"}),
        New KeyValuePair(Of String, String())("末地", {"end", "ender", "endcity"}),
        New KeyValuePair(Of String, String())("矿井", {"mine", "mining", "shaft", "quarry"}),
        New KeyValuePair(Of String, String())("地牢", {"dungeon", "crypt"}),
        New KeyValuePair(Of String, String())("神殿", {"temple", "shrine", "ruin"}),
        New KeyValuePair(Of String, String())("金字塔", {"pyramid"}),
        New KeyValuePair(Of String, String())("雕像", {"statue", "figure", "sculpture"}),
        New KeyValuePair(Of String, String())("花园", {"garden", "park", "flower"}),
        New KeyValuePair(Of String, String())("港口", {"harbor", "harbour", "dock", "port", "pier"}),
        New KeyValuePair(Of String, String())("机场", {"airport", "runway"}),
        New KeyValuePair(Of String, String())("车站", {"station", "subway", "metro", "railway", "rail", "train"}),
        New KeyValuePair(Of String, String())("飞船", {"airship", "ship", "boat", "vessel"}),
        New KeyValuePair(Of String, String())("飞机", {"plane", "aircraft", "jet"}),
        New KeyValuePair(Of String, String())("汽车", {"car", "truck", "vehicle"}),
        New KeyValuePair(Of String, String())("树屋", {"treehouse", "tree"}),
        New KeyValuePair(Of String, String())("城墙", {"wall", "rampart"}),
        New KeyValuePair(Of String, String())("城门", {"gate", "gatehouse"}),
        New KeyValuePair(Of String, String())("灯", {"lamp", "light", "lantern"}),
        New KeyValuePair(Of String, String())("钟楼", {"clock", "bell"}),
        New KeyValuePair(Of String, String())("喷泉", {"fountain"}),
        New KeyValuePair(Of String, String())("泳池", {"pool", "swimming"}),
        New KeyValuePair(Of String, String())("图书馆", {"library", "bookshelf"}),
        New KeyValuePair(Of String, String())("商店", {"shop", "store", "market"}),
        New KeyValuePair(Of String, String())("旅馆", {"inn", "hotel", "tavern"}),
        New KeyValuePair(Of String, String())("教堂", {"church", "cathedral", "chapel"}),
        New KeyValuePair(Of String, String())("学校", {"school", "classroom"}),
        New KeyValuePair(Of String, String())("医院", {"hospital"}),
        New KeyValuePair(Of String, String())("体育场", {"stadium", "arena", "court"}),
        New KeyValuePair(Of String, String())("迷宫", {"maze", "labyrinth"}),
        New KeyValuePair(Of String, String())("电梯", {"elevator", "lift"}),
        New KeyValuePair(Of String, String())("自动化", {"auto", "automatic", "afk"}),
        New KeyValuePair(Of String, String())("机器", {"machine", "device", "engine"}),
        New KeyValuePair(Of String, String())("跑道", {"track", "course"}),
        New KeyValuePair(Of String, String())("气球", {"balloon", "blimp"}),
        New KeyValuePair(Of String, String())("太空", {"space", "spaceship", "rocket", "moon"}),
        New KeyValuePair(Of String, String())("水下", {"underwater", "ocean", "sea", "aquatic"}),
        New KeyValuePair(Of String, String())("现代", {"modern", "contemporary"}),
        New KeyValuePair(Of String, String())("中世纪", {"medieval", "gothic"}),
        New KeyValuePair(Of String, String())("日式", {"japanese", "torii", "zen"}),
        New KeyValuePair(Of String, String())("中式", {"chinese", "asian"}),
        New KeyValuePair(Of String, String())("欧式", {"european", "victorian"}),
        New KeyValuePair(Of String, String())("田园", {"rustic", "cottagecore", "cozy"}),
        New KeyValuePair(Of String, String())("赛博", {"cyber", "futuristic", "neon"}),
        New KeyValuePair(Of String, String())("迷你", {"mini", "tiny", "small", "micro"}),
        New KeyValuePair(Of String, String())("大型", {"large", "big", "huge", "mega"}),
        New KeyValuePair(Of String, String())("高楼", {"skyscraper", "highrise"}),
        New KeyValuePair(Of String, String())("出生点", {"spawn", "lobby"}),
        New KeyValuePair(Of String, String())("监狱", {"prison", "jail"}),
        New KeyValuePair(Of String, String())("基地", {"base", "outpost", "camp"}),
        New KeyValuePair(Of String, String())("墓地", {"grave", "cemetery", "tomb"}),
        New KeyValuePair(Of String, String())("日本", {"japan", "japanese"}),
        New KeyValuePair(Of String, String())("中国", {"china", "chinese"}),
        New KeyValuePair(Of String, String())("生存", {"survival", "starter"})
    }

    ''' <summary>
    ''' 名称里能识别出的中文标签，用于列表展示与中文检索。
    ''' </summary>
    Public Function Tags(Name As String, Optional Extra As String = "") As List(Of String)
        Dim Result As New List(Of String)
        Dim Haystack As String = (If(Name, "") & " " & If(Extra, "")).ToLowerInvariant()
        For Each Pair In Pairs
            For Each Token In Pair.Value
                If Haystack.Contains(Token) Then
                    If Not Result.Contains(Pair.Key) Then Result.Add(Pair.Key)
                    Exit For
                End If
            Next
            If Result.Count >= 5 Then Exit For
        Next
        Return Result
    End Function

    Private Function HasChinese(Text As String) As Boolean
        For Each Ch As Char In Text
            If AscW(Ch) >= &H4E00 AndAlso AscW(Ch) <= &H9FFF Then Return True
        Next
        Return False
    End Function

    ''' <summary>
    ''' 把中文查询展开成需要匹配的英文词组；不含中文时返回空列表。
    ''' </summary>
    Public Function Expand(Query As String) As List(Of String)
        Dim Result As New List(Of String)
        Dim Text As String = If(Query, "").Trim()
        If Text.Length = 0 OrElse Not HasChinese(Text) Then Return Result
        For Each Pair In Pairs
            If Text.Contains(Pair.Key) OrElse Pair.Key.Contains(Text) Then
                For Each Token In Pair.Value
                    If Not Result.Contains(Token) Then Result.Add(Token)
                Next
            End If
        Next
        Return Result
    End Function

    ''' <summary>
    ''' 判断一条投影是否命中查询：先按原文匹配，再把中文查询展开成英文词组匹配。
    ''' </summary>
    Public Function Matches(Query As String, ParamArray Fields As String()) As Boolean
        Dim Text As String = If(Query, "").Trim()
        If Text.Length = 0 Then Return True
        Dim Haystack As New Text.StringBuilder
        For Each Field In Fields
            If Not String.IsNullOrEmpty(Field) Then Haystack.Append(Field).Append(" "c)
        Next
        Dim All As String = Haystack.ToString()
        If All.IndexOf(Text, StringComparison.OrdinalIgnoreCase) >= 0 Then Return True
        '中文标签本身也参与匹配（例如名称里含 castle，就能用「城堡」搜到）
        For Each Tag In Tags(All)
            If Tag.Contains(Text) OrElse Text.Contains(Tag) Then Return True
        Next
        For Each Token In Expand(Text)
            If All.IndexOf(Token, StringComparison.OrdinalIgnoreCase) >= 0 Then Return True
        Next
        Return False
    End Function


    Private ReadOnly WordMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"castle", "城堡"}, {"fortress", "要塞"}, {"keep", "主楼"}, {"citadel", "堡垒"},
        {"village", "村庄"}, {"villa", "别墅"}, {"town", "小镇"}, {"settlement", "聚落"},
        {"house", "房屋"}, {"home", "住宅"}, {"cottage", "小屋"}, {"cabin", "木屋"},
        {"hut", "棚屋"}, {"building", "建筑"}, {"mansion", "豪宅"}, {"manor", "庄园"},
        {"tower", "塔"}, {"spire", "尖塔"}, {"pagoda", "塔楼"}, {"bridge", "桥"},
        {"farm", "农场"}, {"field", "田地"}, {"crop", "作物"}, {"mob", "刷怪"},
        {"spawner", "刷怪笼"}, {"grinder", "刷怪机"}, {"mobfarm", "刷怪场"}, {"xp", "经验"},
        {"redstone", "红石"}, {"contraption", "机械装置"}, {"machine", "机器"}, {"circuit", "电路"},
        {"portal", "传送门"}, {"netherportal", "下界传送门"}, {"gateway", "通道"}, {"nether", "下界"},
        {"hell", "地狱"}, {"end", "末地"}, {"ender", "末地"}, {"endcity", "末地城"},
        {"mine", "矿井"}, {"mining", "采掘"}, {"shaft", "竖井"}, {"quarry", "采石场"},
        {"dungeon", "地牢"}, {"crypt", "墓穴"}, {"temple", "神庙"}, {"shrine", "神龛"},
        {"ruin", "废墟"}, {"pyramid", "金字塔"}, {"statue", "雕像"}, {"figure", "人像"},
        {"sculpture", "雕塑"}, {"garden", "花园"}, {"park", "公园"}, {"flower", "花圃"},
        {"harbor", "港口"}, {"harbour", "港口"}, {"dock", "码头"}, {"port", "港"},
        {"pier", "栈桥"}, {"airport", "机场"}, {"runway", "跑道"}, {"station", "车站"},
        {"subway", "地铁"}, {"metro", "地铁"}, {"railway", "铁路"}, {"rail", "轨道"},
        {"train", "列车"}, {"airship", "飞艇"}, {"ship", "船"}, {"boat", "小船"},
        {"vessel", "船只"}, {"plane", "飞机"}, {"aircraft", "飞机"}, {"jet", "喷气机"},
        {"car", "汽车"}, {"truck", "卡车"}, {"treehouse", "树屋"}, {"tree", "树"},
        {"wall", "城墙"}, {"rampart", "壁垒"}, {"gate", "城门"}, {"gatehouse", "城门楼"},
        {"lamp", "灯"}, {"light", "照明"}, {"lantern", "灯笼"}, {"clock", "钟楼"},
        {"bell", "钟"}, {"fountain", "喷泉"}, {"pool", "泳池"}, {"swimming", "游泳"},
        {"library", "图书馆"}, {"bookshelf", "书架"}, {"shop", "商店"}, {"store", "商店"},
        {"market", "市场"}, {"inn", "旅店"}, {"hotel", "旅馆"}, {"tavern", "酒馆"},
        {"church", "教堂"}, {"cathedral", "大教堂"}, {"chapel", "礼拜堂"}, {"school", "学校"},
        {"classroom", "教室"}, {"hospital", "医院"}, {"stadium", "体育馆"}, {"arena", "竞技场"},
        {"court", "球场"}, {"maze", "迷宫"}, {"labyrinth", "迷宫"}, {"elevator", "电梯"},
        {"lift", "升降机"}, {"auto", "自动"}, {"automatic", "自动"}, {"afk", "挂机"},
        {"device", "装置"}, {"engine", "引擎"}, {"track", "赛道"}, {"course", "赛道"},
        {"balloon", "气球"}, {"blimp", "飞艇"}, {"space", "太空"}, {"spaceship", "飞船"},
        {"rocket", "火箭"}, {"moon", "月球"}, {"underwater", "水下"}, {"ocean", "海洋"},
        {"sea", "海洋"}, {"aquatic", "水上"}, {"modern", "现代"}, {"contemporary", "现代"},
        {"medieval", "中世纪"}, {"gothic", "哥特"}, {"japanese", "日式"}, {"torii", "鸟居"},
        {"zen", "禅意"}, {"chinese", "中式"}, {"asian", "东方"}, {"european", "欧式"},
        {"victorian", "维多利亚"}, {"rustic", "田园"}, {"cozy", "温馨"}, {"cyber", "赛博"},
        {"futuristic", "未来"}, {"neon", "霓虹"}, {"mini", "迷你"}, {"tiny", "微型"},
        {"small", "小型"}, {"micro", "微型"}, {"large", "大型"}, {"big", "大型"},
        {"huge", "巨型"}, {"mega", "巨型"}, {"skyscraper", "摩天楼"}, {"highrise", "高层"},
        {"spawn", "出生点"}, {"lobby", "大厅"}, {"prison", "监狱"}, {"jail", "监狱"},
        {"base", "基地"}, {"outpost", "前哨"}, {"camp", "营地"}, {"grave", "墓地"},
        {"cemetery", "墓园"}, {"tomb", "陵墓"}, {"survival", "生存"}, {"starter", "起步"},
        {"city", "城市"}, {"street", "街道"}, {"road", "道路"}, {"square", "广场"},
        {"plaza", "广场"}, {"kitchen", "厨房"}, {"bedroom", "卧室"}, {"storage", "仓库"},
        {"warehouse", "仓库"}, {"workshop", "工坊"}, {"forge", "锻炉"}, {"furnace", "熔炉"},
        {"smelter", "冶炼厂"}, {"brewery", "酿造"}, {"enchanting", "附魔"}, {"enchant", "附魔"},
        {"creeper", "苦力怕"}, {"zombie", "僵尸"}, {"skeleton", "骷髅"}, {"villager", "村民"},
        {"iron", "铁"}, {"gold", "金"}, {"diamond", "钻石"}, {"obsidian", "黑曜石"},
        {"wood", "木质"}, {"stone", "石质"}, {"brick", "砖砌"}, {"glass", "玻璃"},
        {"netherrack", "下界岩"}, {"simple", "简单"}, {"design", "设计"}, {"sky", "天空"},
        {"island", "岛屿"}, {"floating", "浮空"}, {"platform", "平台"}, {"hub", "枢纽"},
        {"beast", "野兽"}, {"epic", "史诗"}, {"bad", "简陋"}, {"good", "精美"},
        {"dark", "暗色"}, {"beacon", "信标"}, {"wizard", "巫师"}, {"desert", "沙漠"},
        {"snow", "雪地"}, {"jungle", "丛林"}, {"waterfall", "瀑布"}, {"hill", "山丘"},
        {"mountain", "山"}, {"valley", "山谷"}, {"coast", "海岸"}, {"path", "小径"},
        {"fort", "堡垒"}, {"bunker", "掩体"}, {"tunnel", "隧道"}, {"stairs", "楼梯"},
        {"room", "房间"}, {"hall", "大厅"}, {"roof", "屋顶"}, {"window", "窗户"},
        {"door", "门"}, {"floor", "地板"}, {"decor", "装饰"}, {"sample", "示例"},
        {"demo", "示例"}, {"test", "测试"}, {"example", "示例"}, {"final", "最终版"},
        {"beta", "测试版"}, {"alpha", "内测版"}, {"fix", "修复"}, {"updated", "已更新"},
        {"new", "新版"}, {"old", "旧版"}, {"v", "版本"}
    }

    ''' <summary>
    ''' 把英文文件名翻成中文名；翻译命中不足一半时返回空字符串，界面保留原名。
    ''' </summary>
    Public Function Translate(Text As String) As String
        If String.IsNullOrWhiteSpace(Text) Then Return ""
        Dim Words As List(Of String) = SplitWords(Text)
        If Words.Count = 0 Then Return ""
        Dim Builder As New Text.StringBuilder
        Dim Hits As Integer = 0
        Dim Total As Integer = 0
        Dim LastWasVersion As Boolean = False
        For Each Word In Words
            If IsVersionToken(Word) Then
                If LastWasVersion Then
                    Builder.Append("."c)
                ElseIf Builder.Length > 0 Then
                    Builder.Append(" "c)
                End If
                Builder.Append(Word)
                LastWasVersion = True
                Continue For
            End If
            LastWasVersion = False
            Total += 1
            Dim Cn As String = ""
            If WordMap.TryGetValue(Word, Cn) Then
                Hits += 1
                Builder.Append(Cn)
            Else
                If Builder.Length > 0 Then Builder.Append(" "c)
                Builder.Append(Word)
            End If
        Next
        If Total = 0 Then Return ""
        If Hits * 2 < Total Then Return ""
        Return Builder.ToString().Trim()
    End Function

    ''' <summary>
    ''' 列表里显示用的名称：优先中文，翻不出来就用原名。
    ''' </summary>
    Public Function DisplayName(Name As String, Optional Path As String = "") As String
        Dim Result As String = Translate(Name)
        If Result <> "" Then Return Result
        If Not String.IsNullOrWhiteSpace(Path) Then
            Result = Translate(IO.Path.GetFileNameWithoutExtension(Path))
            If Result <> "" Then Return Result
        End If
        Return If(Name, IO.Path.GetFileNameWithoutExtension(Path))
    End Function

    Private Function IsVersionToken(Word As String) As Boolean
        If Word.Length = 0 Then Return False
        Dim Start As Integer = 0
        If (Word(0) = "v"c OrElse Word(0) = "V"c) AndAlso Word.Length > 1 AndAlso Char.IsDigit(Word(1)) Then Start = 1
        If Start >= Word.Length Then Return False
        If Not Char.IsDigit(Word(Start)) Then Return False
        For Index = Start To Word.Length - 1
            If Not Char.IsDigit(Word(Index)) AndAlso Not Char.IsLetter(Word(Index)) Then Return False
        Next
        Return True
    End Function

    Private Function SplitWords(Text As String) As List(Of String)
        Dim Result As New List(Of String)
        Dim Current As New Text.StringBuilder
        Dim PreviousLower As Boolean = False
        For Each Ch As Char In Text
            If Char.IsLetterOrDigit(Ch) Then
                Dim Upper As Boolean = Char.IsUpper(Ch)
                If Upper AndAlso PreviousLower AndAlso Current.Length > 0 Then
                    Result.Add(Current.ToString())
                    Current.Clear()
                End If
                If Char.IsDigit(Ch) AndAlso Current.Length >= 2 AndAlso Not Char.IsDigit(Current(Current.Length - 1)) Then
                    Result.Add(Current.ToString())
                    Current.Clear()
                End If
                Current.Append(Ch)
                PreviousLower = Not Upper
            Else
                If Current.Length > 0 Then
                    Result.Add(Current.ToString())
                    Current.Clear()
                End If
                PreviousLower = False
            End If
        Next
        If Current.Length > 0 Then Result.Add(Current.ToString())
        Return Result
    End Function


End Module
