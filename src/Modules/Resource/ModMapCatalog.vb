''' <summary>
''' 内置地图资源条目。
''' </summary>
Public Class MapCatalogItem
    Public Property Name As String
    Public Property Description As String
    Public Property Category As String
    Public Property CategoryName As String
    Public Property Version As String
    Public Property DownloadUrl As String
    Public Property CoverUrl As String
    Public Property ThreadUrl As String
End Class

''' <summary>
''' PCL-ForK 内置地图下载目录（来源：苦力怕论坛 JE 地图版块玩家分享）。
''' </summary>
Public Module ModMapCatalog

    Public ReadOnly Items As IReadOnlyList(Of MapCatalogItem) = New List(Of MapCatalogItem) From {
        New MapCatalogItem With {
            .Name = "伪神的沙盒：异域黎明", .Description = "带恋爱养成与职业系统的奇幻 RPG 冒险地图。可选战士、射手、法师、奇巧者，武器超过 150 种、怪物 100 多种，可单人也可多人游玩。", .Category = "adventure",
            .CategoryName = "冒险地图", .Version = "1.12.2", .DownloadUrl = "https://pan.quark.cn/s/3f70145f8cec",
            .CoverUrl = "https://img.klpz.net/forum/202405/20/215555tel1iiw3egiq9w0i.png", .ThreadUrl = "https://klpbbs.com/thread-136365-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "未来纪事Ⅱ", .Description = "中型冒险 RPG 地图，包含 30 余种武器、200 种敌人和 40 个 BOSS，场景、NPC 与道具丰富，成长曲线平滑。", .Category = "adventure",
            .CategoryName = "冒险地图", .Version = "1.12.2", .DownloadUrl = "https://pan.quark.cn/s/8d8b2e29c255",
            .CoverUrl = "https://img.klpz.net/forum/202509/28/200010q4b57z1r51x5zelc.png", .ThreadUrl = "https://klpbbs.com/thread-166073-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "无尽的旅途", .Description = "西幻题材大型 RPG 地图，含天赋技能树、六种通用战技与法术系统，公测版包含主线前三章与若干支线。", .Category = "adventure",
            .CategoryName = "冒险地图", .Version = "1.7.10", .DownloadUrl = "https://pan.quark.cn/s/9d1f22601109",
            .CoverUrl = "https://img.klpz.net/forum/202602/21/201103c3p6hrkcrwfvvccj.png", .ThreadUrl = "https://klpbbs.com/thread-169373-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "蔚蓝深渊", .Description = "全程水下作战的七关大型 PVE 地图，每关 20 波敌人加 BOSS 战，支持 1–6 人，附带属性升级与法器系统。", .Category = "adventure",
            .CategoryName = "冒险地图", .Version = "1.21.3", .DownloadUrl = "https://pan.baidu.com/s/1ILO981k9ysFmEl9gHcLe1A?pwd=9xbk",
            .CoverUrl = "https://img.klpz.net/forum/202609/25/225322pffhmm4iszr4fknz.png", .ThreadUrl = "https://klpbbs.com/thread-173949-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "潜影枢纽 9.0", .Description = "自由建筑地图，折衷主义风格，想建什么就建什么。新增多个 NPC 藏在地图房屋内，土豪区更新了浮岛和大型中心。", .Category = "building",
            .CategoryName = "建筑地图", .Version = "1.12", .DownloadUrl = "https://pan.huang1111.cn/s/qeex9F3",
            .CoverUrl = "https://img.klpz.net/forum/202612/17/134218ec616g9a90naaz6x.jpg", .ThreadUrl = "https://klpbbs.com/thread-176254-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "机械动力火车地铁", .Description = "机械动力火车和地铁主题休闲地图，可逛地铁站与地铁遗址公园。0.8 版新增变色信标与地铁遗址公园（提取码 1145）。", .Category = "building",
            .CategoryName = "建筑地图", .Version = "1.20.1", .DownloadUrl = "https://www.123865.com/s/89YpTd-NlXO",
            .CoverUrl = "https://img.klpz.net/forum/202410/13/091116jyaguynuo136xyyi.png", .ThreadUrl = "https://klpbbs.com/thread-149737-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "长留阁", .Description = "古风修仙风格主城建筑地图，共七栋建筑，包含长留阁主楼、博览楼、藏宝阁和藏书阁，可自由改造。", .Category = "building",
            .CategoryName = "建筑地图", .Version = "1.16–1.21", .DownloadUrl = "https://pan.baidu.com/s/1x_XgQg6Rt6ru2VuRARYkjg?pwd=jlae",
            .CoverUrl = "https://img.klpz.net/forum/202410/04/040902lj98tb2902bpdzj5.png", .ThreadUrl = "https://klpbbs.com/thread-149242-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "中式城市建筑素材库", .Description = "收录 1920 至 2020 年代近百年中式近现代城市建筑素材，可自由使用和二改，适合搭建自己的中式街景。", .Category = "building",
            .CategoryName = "建筑地图", .Version = "1.21", .DownloadUrl = "http://mc.djyy24.top",
            .CoverUrl = "https://img.klpz.net/forum/202607/21/105028zenfqheiscxf2s9m.png", .ThreadUrl = "https://klpbbs.com/thread-172138-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "跑酷天堂 3", .Description = "100 关高难度跑酷地图，关卡全新且难度整体提高，途中布满上升下降的水流与岩浆陷阱，适合硬核跑酷玩家。", .Category = "parkour",
            .CategoryName = "跑酷地图", .Version = "1.18", .DownloadUrl = "https://pan.baidu.com/s/1IYNQGGcsDxTBEqVLVgmNnw",
            .CoverUrl = "https://img.klpz.net/forum/202207/01/102624f4xa11ia4884z0m8.png", .ThreadUrl = "https://klpbbs.com/thread-47695-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "魔方跑酷", .Description = "在巨大魔方里闯 114 关的纯跑酷地图，没有战斗和剧情，只有跳跃与机关，难度偏高，全程约 1–6 小时。", .Category = "parkour",
            .CategoryName = "跑酷地图", .Version = "1.20–1.21", .DownloadUrl = "https://mc-xiaohe.lanzout.com/ir1rs2zut27g",
            .CoverUrl = "https://www.minebbs.com/styles/default/xenforo/smilies/cute/%E5%BC%80%E6%A3%AE%EF%BC%81.jpg", .ThreadUrl = "https://klpbbs.com/thread-156805-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "螺旋跑酷", .Description = "沿螺旋塔向上攀爬的多主题跑酷地图，每段关卡类型不同，设有检查点保存进度，支持多人游玩。", .Category = "parkour",
            .CategoryName = "跑酷地图", .Version = "1.12", .DownloadUrl = "https://www.minecraftmaps.com/parkour-maps/parkour-spiral",
            .CoverUrl = "https://img.klpz.net/forum/202004/06/090240pjtzxvkd209z244c.png", .ThreadUrl = "https://klpbbs.com/thread-294-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "跑酷+迷宫+过山车", .Description = "含室内跑酷、室外跑酷、迷宫和过山车三部分的冒险地图，从起点一路闯关到终点，玩法说明放在初始点的箱子里。", .Category = "parkour",
            .CategoryName = "跑酷地图", .Version = "1.12.2", .DownloadUrl = "https://wwbsg.lanzouq.com/iImMy3i92obi",
            .CoverUrl = "https://img.klpz.net/forum/202602/10/202407c08lmwqq5h6s9wzl.png", .ThreadUrl = "https://klpbbs.com/thread-168939-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "归家", .Description = "过年回家被老王儿子拦路的剧情解密地图，流程约 40 分钟，解密难度较高，把多种玩法融入剧情推进。", .Category = "puzzle",
            .CategoryName = "解谜地图", .Version = "1.21", .DownloadUrl = "https://wwak.lanzouo.com/iVzGR31sxv2j",
            .CoverUrl = "https://img.klpz.net/forum/202503/09/042940eqqmc8ziqr7dmcsi.png", .ThreadUrl = "https://klpbbs.com/thread-158995-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "彼岸之舞", .Description = "含剧情、解谜与跑酷的大型解密地图重制版，修复大量 Bug、重写剧情并新增 3 个结局，全程约 3 小时。", .Category = "puzzle",
            .CategoryName = "解谜地图", .Version = "1.18.2", .DownloadUrl = "https://pan.quark.cn/s/96523db7a2de",
            .CoverUrl = "https://img.klpz.net/forum/202411/22/214141xpumja75crz56rip.png", .ThreadUrl = "https://klpbbs.com/thread-151482-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "科塔丘实验室 · 第 1 章", .Description = "经典解谜系列《科塔丘实验室》第一章汉化版，扮演测试对象 TS-03，用黏液球解开实验室里一连串烧脑谜题。", .Category = "puzzle",
            .CategoryName = "解谜地图", .Version = "1.21.4", .DownloadUrl = "https://barrierslink.cn/java/the-kitatcho-laboratories-chapter-1/",
            .CoverUrl = "https://img.klpz.net/forum/202606/01/182531z8ct2bldl66cbxc1.png", .ThreadUrl = "https://klpbbs.com/thread-171209-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "我要补作业", .Description = "无厘头剧情解密地图，以补作业为主题，玩法坑爹恶搞，难度中等，支持单人和多人游玩，无需模组与材质包。", .Category = "puzzle",
            .CategoryName = "解谜地图", .Version = "1.20", .DownloadUrl = "https://wwkd.lanzn.com/isQNw28l0jfg",
            .CoverUrl = "https://klpbbs.com/f.png", .ThreadUrl = "https://klpbbs.com/thread-143357-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "互帮互助 · 双人解密", .Description = "双人合作解谜闯关地图，必须两人配合才能通关，全程约 30–60 分钟，包含多个解谜关卡。", .Category = "puzzle",
            .CategoryName = "解谜地图", .Version = "1.21", .DownloadUrl = "https://caiyun.139.com/w/i/2oxwBcSLwYxq7",
            .CoverUrl = "https://img.klpz.net/forum/202507/03/162030tdbu4bbjflpqbfbf.png", .ThreadUrl = "https://klpbbs.com/thread-162179-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "3000 天纯生存生电地图", .Description = "无作弊纯生存养老存档，已建好刷铁机、村民基地、西瓜机、猪人塔等生电机器和大量建筑，物资充足，适合联机继续游玩。", .Category = "survival",
            .CategoryName = "生存地图", .Version = "1.21", .DownloadUrl = "https://pd.qq.com/s/6gz3uk4k0?shareSource=5",
            .CoverUrl = "https://img.klpz.net/forum/202411/02/112341c4908ppjq9xijuz4.jpg", .ThreadUrl = "https://klpbbs.com/thread-150589-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "单人极限生存 2500 天", .Description = "单人极限生存 2500 天存档，保留盾构机等高级装置，其他小机器可进存档自行探索。", .Category = "survival",
            .CategoryName = "生存地图", .Version = "1.21", .DownloadUrl = "https://pd.qq.com/s/erbjh4ry0?shareSource=5",
            .CoverUrl = "https://img.klpz.net/forum/202411/02/120624kc3ij3ri3h4i3id4.jpg", .ThreadUrl = "https://klpbbs.com/thread-150596-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "永恒罗马", .Description = "按 1 格 = 1 米还原公元 5 世纪古罗马城的建筑地图，从纪念碑到街道都逐处搭建，适合游览和截图。", .Category = "survival",
            .CategoryName = "生存地图", .Version = "1.6–1.21", .DownloadUrl = "https://www.123912.com/s/TlNqjv-dprqd",
            .CoverUrl = "https://img.klpz.net/forum/202503/07/183037l572i0zpuvisud29.jpg", .ThreadUrl = "https://klpbbs.com/thread-158913-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "落草", .Description = "大型 RPG 空岛生存地图，在尚星世界探索十余座岛屿，收集上百种道具合成强力武器，挑战大型 BOSS。", .Category = "survival",
            .CategoryName = "生存地图", .Version = "1.12.2", .DownloadUrl = "https://ethapai.lanzoul.com/iSdKO2n9hcyd",
            .CoverUrl = "https://img.klpz.net/forum/202501/28/214458wnhhxw4hsbk4n4gw.png", .ThreadUrl = "https://klpbbs.com/thread-156197-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "小游戏合集 MiniGames", .Description = "收录狼人杀、起床战争、TNTWars、雪崩大战、色盲派对、战桥、击退大战等十余种玩法的多人小游戏合集。", .Category = "minigame",
            .CategoryName = "小游戏", .Version = "1.19–1.21.10", .DownloadUrl = "https://wifi-left.github.io/MC-MiniGames/",
            .CoverUrl = "https://img.klpz.net/forum/202501/31/222701wnhtunanxzvnxe6w.png", .ThreadUrl = "https://klpbbs.com/thread-156510-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "密室杀手 Murder Mystery", .Description = "4 人起玩的警匪博弈小游戏地图：杀手藏在玩家中，平民收集金锭买弓反击，侦探持弓带队追凶。", .Category = "minigame",
            .CategoryName = "小游戏", .Version = "1.21–26.x", .DownloadUrl = "https://github.com/sinsine/Murder_Mystery",
            .CoverUrl = "https://img.klpz.net/forum/202607/03/220432njdzz19dwddkdjkb.png", .ThreadUrl = "https://klpbbs.com/thread-171703-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "风弹排球", .Description = "用风弹当排球对轰的多人小游戏，持球者借固定风弹起跳朝对手发射，被击中者立即出局，2 人即可开玩。", .Category = "minigame",
            .CategoryName = "小游戏", .Version = "1.21.8", .DownloadUrl = "https://barrierslink.cn/java/volley-charge/",
            .CoverUrl = "https://img.klpz.net/forum/202512/22/181659c00kzhh4a20nndmv.png", .ThreadUrl = "https://klpbbs.com/thread-167896-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "MyGo!! 多人 FPS", .Description = "把 Minecraft 变成多人枪战服：团队、爆破、生化等 8 个模式共 63 张地图，可架设服务器开服对战。", .Category = "minigame",
            .CategoryName = "小游戏", .Version = "1.20.1", .DownloadUrl = "https://wwk.lanzoul.com/irqZ5g7qqid",
            .CoverUrl = "https://img.klpz.net/forum/202407/29/030902ifbeppvkkm5mxxq5.jpg", .ThreadUrl = "https://klpbbs.com/thread-141314-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "射击小游戏", .Description = "三难度弹幕射击防御小游戏地图，用发射弹幕的方式击杀冲来的怪物，每次升级需要合理规划加点。", .Category = "minigame",
            .CategoryName = "小游戏", .Version = "1.21", .DownloadUrl = "https://pan.quark.cn/s/09c707ce9baf?pwd=KMCi",
            .CoverUrl = "https://klpbbs.com/f.png", .ThreadUrl = "https://klpbbs.com/thread-171114-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "至死不渝的爱", .Description = "诡异小镇寻肢解谜恐怖地图，帮一名女性找回散落的肢体，收集日记碎片拼出死亡真相，剧情有 7 种结局。", .Category = "horror",
            .CategoryName = "恐怖地图", .Version = "1.8.5", .DownloadUrl = "https://www.123865.com/s/2eBqVv-ZAEg3",
            .CoverUrl = "https://img.klpz.net/forum/202503/01/023306rhckxwskcogxnf0c.jpg", .ThreadUrl = "https://klpbbs.com/thread-158628-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "错误的方式", .Description = "盗梦空间式恐怖解谜地图，流程约半小时，在诡异场景中一路逃避并弄清发生了什么。", .Category = "horror",
            .CategoryName = "恐怖地图", .Version = "1.20.1", .DownloadUrl = "https://www.123865.com/s/2eBqVv-ygEg3",
            .CoverUrl = "https://img.klpz.net/forum/202503/28/163748l9yle5750w00q07e.png", .ThreadUrl = "https://klpbbs.com/thread-159681-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "梦", .Description = "农村夜晚悬疑恐怖冒险地图，单人困难难度，包含自制进度与资源包，可自行调整背景音乐音量。", .Category = "horror",
            .CategoryName = "恐怖地图", .Version = "1.21", .DownloadUrl = "https://pan.baidu.com/s/1RlADjlP2srEd5kwixowWnA",
            .CoverUrl = "https://img.klpz.net/forum/202503/19/220105ak7utxqjk65wikwk.png", .ThreadUrl = "https://klpbbs.com/thread-159392-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "深夜惊魂", .Description = "扮演深夜加班的上班族阿杰，在雨夜回家路上经历一段灵异事件，流程约十分钟，含贴脸图片与音效。", .Category = "horror",
            .CategoryName = "恐怖地图", .Version = "1.12.2", .DownloadUrl = "https://pan.baidu.com/s/1vQRy2rF46aD4mMHhCv50cw",
            .CoverUrl = "https://img.klpz.net/forum/202402/20/013212prkoz9eeumck9j0p.jpg", .ThreadUrl = "https://klpbbs.com/thread-130305-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "Lost -The House-", .Description = "在一栋房子里展开的恐怖解谜与剧情探索，自带材质包，包含恐怖音效、跳吓和闪光效果，建议单人游玩。", .Category = "horror",
            .CategoryName = "恐怖地图", .Version = "1.20", .DownloadUrl = "https://wwz.lanzoum.com/iKNvY15m8ebc",
            .CoverUrl = "https://img.klpz.net/forum/202402/20/115607ad2jzziyijz63qd6.png", .ThreadUrl = "https://klpbbs.com/thread-130361-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "空岛生存", .Description = "原创空岛地图，内含出生岛、怪物房、带宝藏的农田、已激活的下界门与末地门，v1.1 新增类似村庄的结构。", .Category = "skyblock",
            .CategoryName = "空岛生存", .Version = "1.12–1.16", .DownloadUrl = "https://yonggaoya1.118pan.com/o12894",
            .CoverUrl = "https://img.klpz.net/forum/202105/23/132711qylz9e497z4r4n99.png", .ThreadUrl = "https://klpbbs.com/thread-7447-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "空岛生存 Skyblocks", .Description = "11×11 空岛生存，岛上只有 5 个奸商、1 个铁傀儡、1 棵树和 1 个箱子，靠和奸商交易起步。", .Category = "skyblock",
            .CategoryName = "空岛生存", .Version = "1.16.5", .DownloadUrl = "https://github.com/Steve48523MC/-1.16.5-Skyblocks-with-villagers",
            .CoverUrl = "https://img.klpz.net/forum/202608/06/202344h4yn4o51828ym28g.png", .ThreadUrl = "https://klpbbs.com/thread-172722-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "随机空岛", .Description = "主岛上的方块默认每 3 分钟随机更换一次的空岛生存地图，可用指令启动、停止并调整更换延迟。", .Category = "skyblock",
            .CategoryName = "空岛生存", .Version = "1.16–26.x", .DownloadUrl = "https://klpbbs.com/thread-175083-1-1.html",
            .CoverUrl = "https://img.klpz.net/forum/202611/07/230530xaffo05ozrt9i59t.jpg", .ThreadUrl = "https://klpbbs.com/thread-175083-1-1.html"
        },
        New MapCatalogItem With {
            .Name = "自制原版空岛", .Description = "一个小型原版空岛地图，僵尸前有装着末地传送门的箱子，适合快速体验空岛生存。", .Category = "skyblock",
            .CategoryName = "空岛生存", .Version = "1.19–1.21", .DownloadUrl = "https://pan.huang1111.cn/s/QznOGHm",
            .CoverUrl = "https://klpbbs.com/f.png", .ThreadUrl = "https://klpbbs.com/thread-170412-1-1.html"
        }
    }

End Module
