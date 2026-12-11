Imports System.Collections.Generic
Imports System.Linq

''' <summary>
''' 配置文件条目汉化：把常见 Mod 的配置项键名、章节名与枚举取值翻成中文。
''' 查不到时返回空字符串，界面继续显示原始键名，不猜语义。
''' </summary>
Public Module ModConfigZh

    Private ReadOnly FileMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"DistantHorizons.toml", "远处地平线"},
        {"entity_texture_features.json", "实体纹理特性（ETF）"},
        {"entity_model_features.json", "实体模型特性（EMF）"},
        {"entityculling.json", "实体剔除"},
        {"dynamic_fps.json", "动态帧率"},
        {"forgeconfigapiport.toml", "Forge 配置 API"},
        {"iris-excluded.json", "Iris 排除列表"},
        {"etf_warnings.json", "ETF 警告记录"},
        {"inventoryprofiles.json", "背包配置"},
        {"villager-trading-config-v2.json", "村民交易配置"},
        {"exampleintegrationHints.json", "集成提示示例"},
        {"client.toml", "客户端"},
        {"common.toml", "通用"},
        {"text.toml", "文本"},
        {"skinlayers.json", "3D 皮肤层"},
        {"sodium-options.json", "Sodium 画质选项"},
        {"sodium-fingerprint.json", "Sodium 指纹缓存"},
        {"voxy-config.json", "Voxy 配置"},
        {"trender.json", "渲染样式"},
        {"transition.json", "迁移设置"},
        {"malilib.json", "MaLiLib 配置"},
        {"options.txt", "游戏选项"},
        {"settings.toml", "设置"},
        {".data.json", "数据缓存"},
        {"config.json", "配置"}
    }

    Private ReadOnly SectionMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"server", "服务端"},
        {"common.lodBuilding", "通用 · LOD 构建"},
        {"common.multiThreading", "通用 · 多线程"},
        {"common.logging", "通用 · 日志"},
        {"common.logging.warning", "通用 · 日志 · 警告"},
        {"common.worldGenerator", "通用 · 世界生成"},
        {"client", "客户端"},
        {"client.advanced.autoUpdater", "客户端 · 高级 · 自动更新"},
        {"client.advanced.debugging", "客户端 · 高级 · 调试"},
        {"client.advanced.debugging.debugWireframe", "客户端 · 高级 · 调试 · 线框"},
        {"client.advanced.debugging.openGl", "客户端 · 高级 · 调试 · OpenGL"},
        {"client.advanced.debugging.exampleConfigScreen", "客户端 · 高级 · 调试 · 配置界面示例"},
        {"client.advanced.debugging.f3Screen", "客户端 · 高级 · 调试 · F3 界面"},
        {"client.advanced.debugging.positionFinderDebugging", "客户端 · 高级 · 调试 · 定位器"},
        {"client.advanced.graphics", "客户端 · 高级 · 画面"},
        {"client.advanced.graphics.culling", "客户端 · 高级 · 画面 · 剔除"},
        {"client.advanced.graphics.texture", "客户端 · 高级 · 画面 · 贴图"},
        {"client.advanced.graphics.noiseTexture", "客户端 · 高级 · 画面 · 噪点"},
        {"client.advanced.graphics.experimental", "客户端 · 高级 · 画面 · 实验性"},
        {"client.advanced.graphics.genericRendering", "客户端 · 高级 · 画面 · 通用渲染"},
        {"client.advanced.graphics.quality", "客户端 · 高级 · 画面 · 画质"},
        {"client.advanced.graphics.fog", "客户端 · 高级 · 画面 · 雾"},
        {"client.advanced.graphics.fog.heightFog", "客户端 · 高级 · 画面 · 雾 · 高度雾"},
        {"client.advanced.multiplayer", "客户端 · 高级 · 多人游戏"}
    }

    Private ReadOnly KeyMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"realTimeUpdateDistanceRadiusInChunks", "实时更新半径（区块）"},
        {"levelKeyPrefix", "存档密钥前缀"},
        {"maxSyncOnLoadRequestDistance", "加载时同步请求最远距离"},
        {"synchronizeOnLoad", "加载时同步"},
        {"serverKey", "服务端密钥"},
        {"maxGenerationRequestDistance", "生成请求最远距离"},
        {"sendLevelKeys", "发送存档密钥"},
        {"serverId", "服务端 ID"},
        {"generationRequestRateLimit", "生成请求速率上限"},
        {"syncOnLoadRateLimit", "加载同步速率上限"},
        {"enableRealTimeUpdates", "启用实时更新"},
        {"globalBandwidthLimit", "总带宽上限"},
        {"playerBandwidthLimit", "单玩家带宽上限"},
        {"enableAdaptiveTransferSpeed", "启用自适应传输速度"},
        {"worldCompression", "世界数据压缩"},
        {"databaseSyncMode", "数据库同步模式"},
        {"dataCompression", "数据传输压缩"},
        {"disableUnchangedChunkCheck", "关闭未变化区块检查"},
        {"numberOfThreads", "线程数"},
        {"threadRunTimeRatio", "线程占用比例"},
        {"threadPriority", "线程优先级"},
        {"logRendererEventToFile", "渲染事件写入日志"},
        {"logWorldGenEventToFile", "世界生成事件写入日志"},
        {"logRendererGLEventToChat", "OpenGL 事件输出到聊天栏"},
        {"globalChatMaxLevel", "聊天栏日志上限级别"},
        {"logWorldGenChunkLoadEventToFile", "区块加载事件写入日志"},
        {"logRendererGLEventToFile", "OpenGL 事件写入日志"},
        {"logNetworkEventToFile", "网络事件写入日志"},
        {"logConnectionConfigChangesToFile", "连接配置改动写入日志"},
        {"globalFileMaxLevel", "文件日志上限级别"},
        {"showExplicitGcDisabledWarning", "提示显式 GC 被关闭"},
        {"showSlowWorldGenSettingWarnings", "提示世界生成参数过慢"},
        {"showUpdateQueueOverloadedChatWarning", "提示更新队列过载"},
        {"logExplicitGcDisabledWarning", "记录显式 GC 警告"},
        {"showLowMemoryWarningOnStartup", "启动时提示内存不足"},
        {"showReplayWarningOnStartup", "启动时提示回放兼容问题"},
        {"showModCompatibilityWarningsOnStartup", "启动时提示 Mod 兼容性"},
        {"showHighVanillaRenderDistanceWarning", "提示原版视距过大"},
        {"showPoolInsufficientMemoryWarning", "提示对象池内存不足"},
        {"logGarbageCollectorWarning", "记录垃圾回收警告"},
        {"showGarbageCollectorWarning", "显示垃圾回收警告"},
        {"showGenerationProgress", "显示生成进度"},
        {"surfaceRegenMaxDistancePercent", "地表重建最远距离（百分比）"},
        {"generationMaxChunkRadius", "生成最大区块半径"},
        {"limitIfServerUnhealthy", "服务端状态不佳时限速"},
        {"generationProgressDisplayIntervalInSeconds", "进度刷新间隔（秒）"},
        {"generationProgressIncludeChunksPerSecond", "进度里显示每秒区块数"},
        {"chunkGeneratorMode", "区块生成模式"},
        {"generatorPlan", "生成方案"},
        {"pauseIfMovingQuickly", "快速移动时暂停"},
        {"generationProgressDisableMessageDisplayTimeInSeconds", "关闭进度的提示停留（秒）"},
        {"generationCenterChunkZ", "生成中心 Z（区块）"},
        {"generationCenterChunkX", "生成中心 X（区块）"},
        {"showDhOptionsButtonInMinecraftUi", "在游戏界面显示设置按钮"},
        {"updateBranch", "更新通道"},
        {"enableAutoUpdater", "启用自动更新"},
        {"enableSilentUpdates", "静默更新"},
        {"lodOnlyMode", "仅渲染 LOD"},
        {"rendererMode", "渲染器模式"},
        {"showOverlappingQuadErrors", "显示重叠面错误"},
        {"logBufferGarbageCollection", "记录缓冲区回收"},
        {"debugRenderingColors", "调试渲染颜色"},
        {"enableWhiteWorld", "白色世界"},
        {"renderWireframe", "线框渲染"},
        {"enableDebugKeybindings", "启用调试快捷键"},
        {"showRenderSectionStatus", "显示渲染区段状态"},
        {"showNetworkSyncOnLoadQueue", "显示加载同步队列"},
        {"showFullDataUpdateStatus", "显示完整数据更新状态"},
        {"showWorldGenQueue", "显示世界生成队列"},
        {"showQuadTreeRenderStatus", "显示四叉树渲染状态"},
        {"enableRendering", "启用渲染"},
        {"overrideVanillaGLLogger", "接管原版 GL 日志"},
        {"glErrorHandlingMode", "GL 错误处理模式"},
        {"onlyLogGlErrorsOnce", "GL 错误只记录一次"},
        {"showRenderThreadTasks", "显示渲染线程任务"},
        {"showQueuedChunkUpdateCount", "显示排队区块更新数"},
        {"showSeparatedObjectPools", "显示分离的对象池"},
        {"showPlayerPos", "显示玩家坐标"},
        {"showCombinedObjectPools", "显示合并的对象池"},
        {"playerPosSectionDetailLevel", "玩家坐标显示精度"},
        {"onlyShowRenderingLevels", "只显示渲染层级"},
        {"showThreadPools", "显示线程池"},
        {"showLevelStatus", "显示层级状态"},
        {"positionFinderEnable", "启用定位器调试"},
        {"positionFinderMinBlockY", "最低方块 Y"},
        {"positionFinderZPos", "Z 坐标"},
        {"positionFinderXPos", "X 坐标"},
        {"positionFinderMaxBlockY", "最高方块 Y"},
        {"positionFinderDetailLevel", "细节层级"},
        {"positionFinderMarginPercent", "边缘余量（百分比）"},
        {"enableAntiAliasing", "启用抗锯齿"},
        {"enableSsao", "启用 SSAO"},
        {"overrideVanillaGraphicsSettings", "覆盖原版画面设置"},
        {"overdrawPrevention", "过度绘制抑制"},
        {"disableShadowPassFrustumCulling", "阴影通道关闭视锥剔除"},
        {"waterSubSurfaceBlockReplacementCsv", "水下替换方块（CSV）"},
        {"ignoredRenderBlockCsv", "忽略渲染的方块（CSV）"},
        {"waterSurfaceBlockReplacementCsv", "水面替换方块（CSV）"},
        {"blocksToIgnore", "忽略的方块"},
        {"disableFrustumCulling", "关闭视锥剔除"},
        {"disableBeaconDistanceCulling", "关闭信标距离剔除"},
        {"tintWithAvoidedBlocks", "用被忽略方块着色"},
        {"enableCaveCulling", "启用洞穴剔除"},
        {"caveCullingHeight", "洞穴剔除高度"},
        {"ignoredRenderCaveBlockCsv", "洞穴剔除忽略方块（CSV）"},
        {"reduceOverdrawWithFastMovement", "快速移动时减少过度绘制"},
        {"blocksDontUseSideTextureCsv", "不用侧面贴图的方块（CSV）"},
        {"maxTexturedLodDetailLevel", "贴图 LOD 最高层级"},
        {"enableTexturedLods", "启用 LOD 贴图"},
        {"blocksDontRenderTextureCsv", "不渲染贴图的方块（CSV）"},
        {"blockTagsDontUseSideTextureCsv", "不用侧面贴图的方块标签（CSV）"},
        {"blocksAlwaysRasterizeTextureCsv", "贴图始终光栅化的方块（CSV）"},
        {"enableNoiseTexture", "启用噪点纹理"},
        {"noiseDropoff", "噪点衰减"},
        {"noiseSteps", "噪点步数"},
        {"noiseIntensity", "噪点强度"},
        {"ignoredDimensionCsv", "忽略的维度（CSV）"},
        {"renderingEngine", "渲染引擎"},
        {"earthCurveRatio", "地球曲率比例"},
        {"dimensionEnabledCloudRenderingCsv", "启用云渲染的维度（CSV）"},
        {"enableCloudRendering", "启用云渲染"},
        {"expandDistantBeacons", "扩展远处信标"},
        {"beaconRenderHeight", "信标渲染高度"},
        {"enableBeaconRendering", "启用信标渲染"},
        {"enableGenericRendering", "启用通用渲染"},
        {"enableMultiLayerClouds", "启用多层云"},
        {"maxHorizontalResolution", "水平分辨率上限"},
        {"ditherDhFade", "远景渐隐抖动"},
        {"useCameraPositionForQualityDropOff", "用相机位置判断降级"},
        {"brightnessMultiplier", "亮度倍数"},
        {"maxZoomQualityIncrease", "放大时画质提升上限"},
        {"lodShading", "LOD 明暗"},
        {"saturationMultiplier", "饱和度倍数"},
        {"verticalQuality", "垂直画质"},
        {"lodChunkRenderDistanceRadius", "LOD 渲染半径（区块）"},
        {"grassSideRendering", "草方块侧面渲染"},
        {"horizontalQuality", "水平画质"},
        {"transparency", "透明处理"},
        {"lodBiomeBlending", "LOD 群系过渡"},
        {"vanillaFadeMode", "原版渐隐模式"},
        {"increaseQualityWhenZoomedIn", "放大时提升画质"},
        {"enableVanillaFog", "启用原版雾"},
        {"farFogMax", "远景雾上限"},
        {"enableDhFog", "启用远景雾"},
        {"farFogStart", "远景雾起点"},
        {"farFogMin", "远景雾下限"},
        {"colorMode", "颜色模式"},
        {"farFogFalloff", "远景雾衰减"},
        {"farFogDensity", "远景雾浓度"},
        {"farFogEnd", "远景雾终点"},
        {"heightFogDirection", "高度雾方向"},
        {"heightFogMin", "高度雾下限"},
        {"heightFogBaseHeight", "高度雾基准高度"},
        {"heightFogMax", "高度雾上限"},
        {"heightFogFalloff", "高度雾衰减"},
        {"heightFogDensity", "高度雾浓度"},
        {"heightFogMixMode", "高度雾混合模式"},
        {"heightFogStart", "高度雾起点"},
        {"heightFogEnd", "高度雾终点"},
        {"serverFolderNameMode", "服务器文件夹命名方式"},
        {"shortTest", "短整数示例"},
        {"mapTest", "映射示例"},
        {"byteTest", "字节示例"},
        {"longTest", "长整数示例"},
        {"listTest", "列表示例"},
        {"boolTest", "布尔示例"},
        {"doubleTest", "双精度示例"},
        {"floatTest", "单精度示例"},
        {"linkableTest", "链接示例"},
        {"intTest", "整数示例"},
        {"stringTest", "字符串示例"},
        {"optifine_limitRandomVariantGapsBy10", "OF 随机变体间隔按 10 计算"},
        {"optifine_allowWeirdSkipsInTrueRandom", "真随机时允许跳号"},
        {"optifine_preventBaseTextureInOptifineDirectory", "阻止 OF 目录下的基础贴图"},
        {"illegalPathSupportMode", "非法路径支持模式"},
        {"enableCustomTextures", "启用自定义纹理"},
        {"enableCustomBlockEntities", "启用自定义方块实体"},
        {"textureUpdateFrequency_V2", "纹理刷新频率"},
        {"enableEmissiveTextures", "启用自发光纹理"},
        {"enableEnchantedTextures", "启用附魔光效纹理"},
        {"enableEmissiveBlockEntities", "启用方块实体自发光"},
        {"emissiveRenderMode", "自发光渲染模式"},
        {"alwaysCheckVanillaEmissiveSuffix", "始终检查原版自发光后缀"},
        {"enableArmorAndTrims", "启用盔甲与纹饰"},
        {"skinFeaturesEnabled", "启用皮肤特性"},
        {"skinTransparencyMode", "皮肤透明模式"},
        {"skinTransparencyInExtraPixels", "外扩像素透明"},
        {"skinFeaturesEnableTransparency", "皮肤启用透明"},
        {"skinFeaturesEnableFullTransparency", "皮肤完整透明"},
        {"tryETFTransparencyForAllSkins", "对所有皮肤尝试透明"},
        {"enableEnemyTeamPlayersSkinFeatures", "敌方玩家皮肤特性"},
        {"enableBlinking", "启用眨眼"},
        {"blinkFrequency", "眨眼频率"},
        {"blinkLength", "眨眼时长"},
        {"advanced_IncreaseCacheSizeModifier", "缓存容量倍数"},
        {"debugLoggingMode", "调试日志模式"},
        {"logTextureDataInitialization", "记录纹理数据初始化"},
        {"hideConfigButton", "隐藏设置按钮"},
        {"stackDebugPrinting", "堆栈调试输出"},
        {"configButtonLoc", "设置按钮位置"},
        {"disableVanillaDirectoryVariantTextures", "关闭原版目录变体贴图"},
        {"use3DSkinLayerPatch", "使用 3D 皮肤层补丁"},
        {"enableFullBodyWardenTextures", "启用监守者全身贴图"},
        {"entityEmissiveOverrides", "实体自发光覆盖"},
        {"propertiesDisabled", "禁用的属性"},
        {"propertyInvertUpdatingOverrides", "属性反向更新覆盖"},
        {"entityRandomOverrides", "实体随机覆盖"},
        {"entityEmissiveBrightOverrides", "实体自发光亮度覆盖"},
        {"entityRenderLayerOverrides", "实体渲染层覆盖"},
        {"entityLightOverrides", "实体光照覆盖"},
        {"allowedCEM", "允许的自定义实体模型"},
        {"logModelCreationData", "记录模型创建数据"},
        {"debugOnRightClick", "右键调试"},
        {"renderModeChoice", "渲染模式"},
        {"vanillaModelHologramRenderMode_2", "原版模型全息渲染"},
        {"modelExportMode", "模型导出模式"},
        {"automaticModelExporting", "自动导出模型"},
        {"attemptPhysicsModPatch_2", "物理 Mod 兼容补丁"},
        {"modelUpdateFrequency", "模型更新频率"},
        {"entityPhysicsModPatchOverrides", "实体物理补丁覆盖"},
        {"entityVanillaHologramOverrides", "原版全息覆盖"},
        {"modelsNamesDisabled", "禁用的模型名"},
        {"allowEBEModConfigModify", "允许 EBE 修改配置"},
        {"animationLODDistance", "动画 LOD 距离"},
        {"retainDetailOnLowFps", "低帧率时保留细节"},
        {"retainDetailOnLargerMobs", "大型生物保留细节"},
        {"animationFrameSkipDuringIrisShadowPass", "Iris 阴影通道跳过动画帧"},
        {"preventFirstPersonHandAnimating", "禁止第一人称手部动画"},
        {"onlyClientPlayerModel", "仅本地玩家模型"},
        {"doubleChestAnimFix", "大箱子动画修复"},
        {"enforceOptifineVariationRequiresDefaultModel", "强制 OF 变体需要默认模型（旧版）"},
        {"enforceOptifineVariationRequiresDefaultModel_v2", "强制 OF 变体需要默认模型"},
        {"resetPlayerModelEachRender", "每次渲染重置玩家模型（旧版）"},
        {"resetPlayerModelEachRender_v2", "每次渲染重置玩家模型"},
        {"onlyDebugRenderOnHover", "只在悬停时调试渲染"},
        {"enforceOptifineSubFoldersVariantOnly", "OF 只认子文件夹变体"},
        {"enforceOptiFineAnimSyntaxLimits", "强制 OF 动画语法限制"},
        {"allowOptifineFallbackProperties", "允许 OF 回退属性"},
        {"showReloadErrorToast", "重载失败时提示"},
        {"armorCopiesAnimationsHack", "盔甲复制动画兼容"},
        {"exportRotations", "导出旋转"},
        {"asmMaths", "使用 ASM 数学"},
        {"logASM", "记录 ASM 日志"},
        {"sulfurCubeBlockAnimatesByDefault", "硫方块默认播放动画"},
        {"parrotShoulderPositionAnimatesByDefault", "鹦鹉肩部位置默认动画"},
        {"configVersion", "配置版本"},
        {"safeMode", "安全模式"},
        {"renderNametagsThroughWalls", "隔墙显示名牌"},
        {"blockEntityWhitelist", "方块实体白名单"},
        {"entityWhitelist", "实体白名单"},
        {"tracingDistance", "追踪距离"},
        {"debugMode", "调试模式"},
        {"sleepDelay", "休眠延迟"},
        {"hitboxLimit", "碰撞箱上限"},
        {"captureRate", "捕获频率"},
        {"tickCulling", "按 tick 剔除"},
        {"tickCullingWhitelist", "tick 剔除白名单"},
        {"disableF3", "关闭 F3 显示"},
        {"skipEntityCulling", "跳过实体剔除"},
        {"skipBlockEntityCulling", "跳过方块实体剔除"},
        {"blockEntityFrustumCulling", "方块实体视锥剔除"},
        {"forceDisplayCulling", "强制展示实体剔除"},
        {"solidLeaves", "树叶视为实心"},
        {"disableConfigWatcher", "关闭配置监视"},
        {"logUntranslatedConfigurationWarnings", "记录未翻译配置警告"},
        {"defaultConfigsPath", "默认配置路径"},
        {"excluded", "排除项"},
        {"ignoredConfigIds", "忽略的配置 ID"},
        {"enableDeveloperMode", "启用开发者模式"},
        {"oneTimeEvents", "一次性事件"},
        {"animationDuration", "动画时长"},
        {"backgroundColor", "背景颜色"},
        {"blurEffect", "模糊效果"},
        {"additionalBlurEffect", "额外模糊效果"},
        {"overrideVanillaBlur", "覆盖原版模糊"},
        {"blurRadius", "模糊半径"},
        {"blurBlacklist", "模糊黑名单"},
        {"inventoryPause", "打开背包时暂停"},
        {"framerateInactive", "非活动时帧率"},
        {"masterVolumeInactive", "非活动时主音量"},
        {"masterVolumeMinimized", "最小化时主音量"},
        {"globalVolumeControl", "全局音量控制"},
        {"roundedShape", "圆角形状"},
        {"centerTitle", "标题居中"},
        {"titleBreak", "标题分隔"},
        {"exactPositioning", "精确定位"},
        {"colorFill", "填充颜色"},
        {"colorStroke", "描边颜色"},
        {"borderCycleTime", "边框循环时长"},
        {"borderWidth", "边框宽度"},
        {"cornerRadius", "圆角半径"},
        {"shadowRadius", "阴影半径"},
        {"shadowOpacity", "阴影不透明度"},
        {"adaptiveColors", "自适应配色"},
        {"arrowScrollFactor", "箭头滚动系数"},
        {"lineWrapping", "自动换行"},
        {"dingSound", "提示音效"},
        {"dingVolume", "提示音音量"},
        {"windowMode", "窗口模式"},
        {"useNewGuiScale", "使用新界面缩放"},
        {"removeTelemetry", "移除遥测"},
        {"emojiShortcodes", "表情快捷码"},
        {"liteNotice", "轻量模式提示"},
        {"forceRtl", "强制从右到左"},
        {"fontScale", "字体缩放"},
        {"scrollbarSize", "滚动条宽度"},
        {"allowShadow", "允许文字阴影"},
        {"fixedResolution", "固定分辨率"},
        {"baseFontSize", "基础字号"},
        {"baselineShift", "基线偏移"},
        {"shadowOffset", "阴影偏移"},
        {"outlineOffset", "描边偏移"},
        {"bitmapOffset", "位图偏移"},
        {"cacheLifespan", "缓存有效期"},
        {"textDirection", "文字方向"},
        {"useTextShadersInWorld", "世界里使用文字着色器"},
        {"defaultFontBehavior", "默认字体行为"},
        {"defaultFontRuleSet", "默认字体规则集"},
        {"useComponentCache", "启用组件缓存"},
        {"allowAsyncLayout", "允许异步排版"},
        {"lineBreakStyle", "断行样式"},
        {"lineBreakWordStyle", "断词样式"},
        {"computeDeviceFontSize", "计算设备字号"},
        {"allowSDFTextIn2D", "2D 允许 SDF 文字"},
        {"tweakExperienceText", "经验文字微调"},
        {"linearMetrics", "线性字宽度量"},
        {"minPixelDensityForSDF", "SDF 最小像素密度"},
        {"linearSamplingA8Atlas", "A8 图集线性采样"},
        {"enableHat", "启用帽子层"},
        {"enableJacket", "启用外套层"},
        {"enableLeftSleeve", "启用左袖"},
        {"enableRightSleeve", "启用右袖"},
        {"enableLeftPants", "启用左裤腿"},
        {"enableRightPants", "启用右裤腿"},
        {"baseVoxelSize", "基础体素尺寸"},
        {"bodyVoxelWidthSize", "身体体素宽度"},
        {"headVoxelSize", "头部体素尺寸"},
        {"renderDistanceLOD", "渲染距离 LOD"},
        {"enableSkulls", "启用头颅模型"},
        {"enableSkullsItems", "启用物品头颅"},
        {"skullVoxelSize", "头颅体素尺寸"},
        {"fastRender", "快速渲染"},
        {"compatibilityMode", "兼容模式"},
        {"irisCompatibilityMode", "Iris 兼容模式"},
        {"applySodiumWorkaround", "应用 Sodium 规避方案"},
        {"firstPersonPixelScaling", "第一人称像素缩放"},
        {"enable_rendering", "启用渲染"},
        {"ingest_enabled", "启用数据接入"},
        {"section_render_distance", "区段渲染距离"},
        {"service_threads", "服务线程数"},
        {"sub_division_size", "子划分尺寸"},
        {"fog_mode", "雾模式"},
        {"dont_use_sodium_builder_threads", "不使用 Sodium 构建线程"},
        {"ssao_mode", "SSAO 模式"},
        {"style", "风格"},
        {"userConsentedToSendCrashReports", "同意发送崩溃报告"},
        {"disableRecipeBookCodes", "关闭配方书代码"},
        {"globalBookmarks", "全局书签"},
        {"ModSettings", "模组设置"},
        {"first_run", "首次运行"},
        {"doPopUpLogging", "弹窗日志输出"},
        {"skipEmptyShaders", "跳过空着色器"}
    }

    ''' <summary>
    ''' 枚举取值的中文写法。查不到就返回空字符串，界面保留原值。
    ''' </summary>
    Private ReadOnly TokenMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"true", "开"},
        {"false", "关"},
        {"none", "无"},
        {"null", "空"},
        {"auto", "自动"},
        {"automatic", "自动"},
        {"manual", "手动"},
        {"default", "默认"},
        {"custom", "自定义"},
        {"all", "全部"},
        {"any", "任意"},
        {"normal", "普通"},
        {"on", "开启"},
        {"off", "关闭"},
        {"enabled", "开启"},
        {"disabled", "关闭"},
        {"ignore", "忽略"},
        {"skip", "跳过"},
        {"fast", "快速"},
        {"average", "平均"},
        {"slow", "缓慢"},
        {"low", "低"},
        {"medium", "中"},
        {"high", "高"},
        {"ultra", "极高"},
        {"min", "最小"},
        {"max", "最大"},
        {"dull", "柔和"},
        {"fancy", "精致"},
        {"vanilla", "原版"},
        {"debug", "调试"},
        {"info", "信息"},
        {"warn", "警告"},
        {"error", "错误"},
        {"trace", "追踪"},
        {"stable", "稳定版"},
        {"beta", "测试版"},
        {"release", "正式版"},
        {"full", "完整"},
        {"partial", "部分"},
        {"empty", "空"},
        {"top_left", "左上"},
        {"top_right", "右上"},
        {"bottom_left", "左下"},
        {"bottom_right", "右下"},
        {"top", "顶部"},
        {"bottom", "底部"},
        {"left", "左侧"},
        {"right", "右侧"},
        {"center", "居中"},
        {"etf_skins_only", "仅 ETF 皮肤"},
        {"always", "总是"},
        {"never", "从不"},
        {"smart", "智能"},
        {"balanced", "均衡"},
        {"quality", "画质优先"},
        {"performance", "性能优先"},
        {"horizontal", "水平"},
        {"vertical", "垂直"},
        {"linear", "线性"},
        {"exponential", "指数"},
        {"smooth", "平滑"},
        {"none_direct", "无"},
        {"up", "向上"},
        {"down", "向下"},
        {"both", "双向"}
    }

    ''' <summary>
    ''' 逐个单词的对照表，用于没收录的键名做拆分翻译。
    ''' </summary>
    Private ReadOnly WordMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"enable", "启用"}, {"enabled", "启用"}, {"disable", "关闭"}, {"disabled", "关闭"},
        {"allow", "允许"}, {"allowed", "允许"}, {"use", "使用"}, {"using", "使用"},
        {"show", "显示"}, {"hide", "隐藏"}, {"log", "记录"}, {"logging", "日志"},
        {"mode", "模式"}, {"type", "类型"}, {"level", "级别"}, {"value", "值"},
        {"size", "大小"}, {"width", "宽度"}, {"height", "高度"}, {"length", "长度"},
        {"radius", "半径"}, {"distance", "距离"}, {"speed", "速度"}, {"rate", "速率"},
        {"time", "时间"}, {"times", "次数"}, {"duration", "时长"}, {"interval", "间隔"},
        {"delay", "延迟"}, {"limit", "上限"}, {"max", "最大"}, {"min", "最小"},
        {"count", "数量"}, {"number", "数量"}, {"index", "序号"}, {"id", "ID"},
        {"color", "颜色"}, {"colors", "颜色"}, {"opacity", "不透明度"}, {"alpha", "透明度"},
        {"shadow", "阴影"}, {"border", "边框"}, {"corner", "圆角"},
        {"background", "背景"}, {"foreground", "前景"}, {"text", "文字"}, {"font", "字体"},
        {"position", "位置"}, {"center", "居中"}, {"left", "左"}, {"right", "右"},
        {"top", "顶部"}, {"bottom", "底部"}, {"start", "起点"}, {"end", "终点"},
        {"smoot", "平滑"}, {"smooth", "平滑"}, {"blur", "模糊"},
        {"sound", "音效"}, {"volume", "音量"}, {"music", "音乐"}, {"animation", "动画"},
        {"render", "渲染"}, {"rendering", "渲染"}, {"draw", "绘制"}, {"light", "光照"},
        {"world", "世界"}, {"chunk", "区块"}, {"chunks", "区块"}, {"block", "方块"},
        {"blocks", "方块"}, {"entity", "实体"}, {"entities", "实体"}, {"player", "玩家"},
        {"players", "玩家"}, {"server", "服务端"}, {"client", "客户端"}, {"network", "网络"},
        {"cache", "缓存"}, {"memory", "内存"}, {"thread", "线程"}, {"threads", "线程"},
        {"update", "更新"}, {"updates", "更新"}, {"refresh", "刷新"}, {"reload", "重新加载"},
        {"config", "配置"}, {"configuration", "配置"}, {"option", "选项"}, {"options", "选项"},
        {"setting", "设置"}, {"settings", "设置"}, {"default", "默认"}, {"custom", "自定义"},
        {"debug", "调试"}, {"warning", "警告"}, {"warnings", "警告"}, {"error", "错误"},
        {"info", "信息"}, {"notice", "提示"}, {"hint", "提示"}, {"message", "消息"},
        {"quality", "画质"}, {"performance", "性能"}, {"advanced", "高级"}, {"generic", "通用"},
        {"horizontal", "水平"}, {"vertical", "垂直"}, {"linear", "线性"}, {"fixed", "固定"},
        {"compatibility", "兼容"}, {"workaround", "规避方案"}, {"patch", "补丁"},
        {"override", "覆盖"}, {"overrides", "覆盖"}, {"blacklist", "黑名单"}, {"whitelist", "白名单"},
        {"ignore", "忽略"}, {"ignored", "忽略"}, {"skip", "跳过"}, {"force", "强制"},
        {"auto", "自动"}, {"automatic", "自动"}, {"manual", "手动"}, {"inactive", "非活动"},
        {"paused", "暂停"}, {"pause", "暂停"}, {"resume", "恢复"}, {"frequency", "频率"},
        {"frame", "帧"}, {"frames", "帧"}, {"framerate", "帧率"}, {"sync", "同步"},
        {"load", "加载"}, {"loading", "加载"}, {"save", "保存"}, {"export", "导出"},
        {"import", "导入"}, {"file", "文件"}, {"files", "文件"}, {"folder", "文件夹"},
        {"path", "路径"}, {"name", "名称"}, {"names", "名称"}, {"list", "列表"},
        {"array", "数组"}, {"map", "映射"}, {"set", "集合"}, {"entry", "条目"},
        {"one", "单"}, {"two", "双"}, {"multi", "多"}, {"layer", "层"}, {"layers", "层"},
        {"body", "身体"}, {"head", "头部"}, {"hat", "帽子"}, {"jacket", "外套"},
        {"sleeve", "袖子"}, {"pants", "裤腿"}, {"skin", "皮肤"}, {"skins", "皮肤"},
        {"voxel", "体素"}, {"item", "物品"}, {"items", "物品"}, {"skull", "头颅"},
        {"skulls", "头颅"}, {"fast", "快速"}, {"slow", "缓慢"}, {"normal", "普通"},
        {"developer", "开发者"}, {"event", "事件"}, {"events", "事件"}, {"first", "第一"},
        {"person", "人称"}, {"pixel", "像素"}, {"pixels", "像素"}, {"density", "密度"},
        {"resolution", "分辨率"}, {"metric", "度量"}, {"metrics", "度量"},
        {"sample", "采样"}, {"sampling", "采样"}, {"atlas", "图集"}, {"shader", "着色器"},
        {"shaders", "着色器"}, {"style", "样式"}, {"theme", "主题"}, {"icon", "图标"},
        {"button", "按钮"}, {"title", "标题"}, {"break", "断行"}, {"wrapping", "换行"},
        {"line", "行"}, {"scroll", "滚动"}, {"scrollbar", "滚动条"}, {"factor", "系数"},
        {"arrow", "箭头"}, {"ding", "提示音"}, {"window", "窗口"}, {"new", "新"},
        {"gui", "界面"}, {"interface", "界面"}, {"screen", "界面"}, {"ui", "界面"},
        {"remove", "移除"}, {"telemetry", "遥测"}, {"emoji", "表情"}, {"shortcode", "快捷码"},
        {"shortcodes", "快捷码"}, {"lite", "轻量"}, {"rtl", "从右到左"},
        {"direction", "方向"}, {"behavior", "行为"}, {"rule", "规则"}, {"component", "组件"},
        {"async", "异步"}, {"layout", "排版"}, {"word", "单词"}, {"compute", "计算"},
        {"device", "设备"}, {"tweak", "微调"}, {"experience", "经验"}, {"anti", "抗"},
        {"aliasing", "锯齿"}, {"baseline", "基线"}, {"shift", "偏移"}, {"outline", "描边"},
        {"bitmap", "位图"}, {"lifespan", "有效期"}, {"service", "服务"}, {"section", "区段"},
        {"division", "划分"}, {"sub", "子"}, {"fog", "雾"}, {"builder", "构建器"},
        {"ingest", "接入"}, {"consent", "同意"}, {"send", "发送"}, {"crash", "崩溃"},
        {"report", "报告"}, {"reports", "报告"}, {"recipe", "配方"}, {"book", "书"},
        {"code", "代码"}, {"codes", "代码"}, {"version", "版本"}, {"user", "用户"},
        {"total", "总数"}, {"current", "当前"},
        {"bookmark", "书签"}, {"bookmarks", "书签"}, {"global", "全局"},
        {"armorer", "盔甲匠"}, {"butcher", "屠夫"}, {"cartographer", "制图师"},
        {"cleric", "牧师"}, {"farmer", "农民"}, {"fisherman", "渔夫"},
        {"fletcher", "制箭师"}, {"leatherworker", "皮匠"}, {"librarian", "图书管理员"},
        {"mason", "石匠"}, {"shepherd", "牧羊人"}, {"toolsmith", "工具匠"},
        {"weaponsmith", "武器匠"}, {"nitwit", "傻子"}, {"run", "运行"},
        {"popup", "弹窗"}, {"euphoria", "Euphoria"}, {"shaderpack", "光影包"}, {"target", "目标"}, {"range", "范围"}
    }

    ''' <summary>
    ''' 把驼峰或下划线命名的键名拆词翻译；翻译命中率过低时返回空字符串，避免拼出看不懂的东西。
    ''' </summary>
    Private Function TranslateWords(Text As String) As String
        If String.IsNullOrWhiteSpace(Text) Then Return ""
        Dim Parts As New List(Of String)
        Dim Current As New Text.StringBuilder
        Dim PreviousWasLower As Boolean = False
        For Each Ch As Char In Text
            If Ch = "_"c OrElse Ch = "-"c OrElse Ch = " "c Then
                If Current.Length > 0 Then
                    Parts.Add(Current.ToString())
                    Current.Clear()
                End If
                PreviousWasLower = False
                Continue For
            End If
            Dim IsUpper As Boolean = Char.IsUpper(Ch)
            If IsUpper AndAlso PreviousWasLower AndAlso Current.Length > 0 Then
                Parts.Add(Current.ToString())
                Current.Clear()
            End If
            If Char.IsDigit(Ch) Then
                If Current.Length > 0 Then
                    Parts.Add(Current.ToString())
                    Current.Clear()
                End If
                Parts.Add(Ch.ToString())
                PreviousWasLower = False
                Continue For
            End If
            Current.Append(Char.ToLowerInvariant(Ch))
            PreviousWasLower = Not IsUpper
        Next
        If Current.Length > 0 Then Parts.Add(Current.ToString())
        If Parts.Count = 0 Then Return ""

        Dim Hits As Integer = 0
        Dim Builder As New Text.StringBuilder
        For Each Part In Parts
            Dim Found As String
            If WordMap.TryGetValue(Part, Found) Then
                Hits += 1
                Builder.Append(Found)
            Else
                Builder.Append(" ").Append(Part).Append(" ")
            End If
        Next
        If Hits * 2 < Parts.Count Then Return ""
        Return Builder.ToString().Trim().Replace("  ", " ")
    End Function

    ''' <summary>
    ''' 配置文件名的中文标题；查不到返回原文件名。
    ''' </summary>
    Public Function FileLabel(PathOrName As String) As String
        If String.IsNullOrWhiteSpace(PathOrName) Then Return ""
        Dim Name As String = IO.Path.GetFileName(PathOrName)
        If Name = "" Then Name = PathOrName
        Dim Prefix As String = ""
        Try
            Dim Folder As String = IO.Path.GetFileName(IO.Path.GetDirectoryName(PathOrName))
            Select Case If(Folder, "").ToLowerInvariant()
                Case "modernui" : Prefix = "现代界面 · "
                Case "voxy" : Prefix = "Voxy · "
                Case "inventoryprofilesnext" : Prefix = "背包配置 · "
                Case "euphoria_patcher" : Prefix = "光影补丁 · "
            End Select
        Catch ex As Exception
            Prefix = ""
        End Try
        Dim Found As String
        If FileMap.TryGetValue(Name, Found) Then Return Prefix & Found
        Return Prefix & Name
    End Function

    ''' <summary>
    ''' 章节名的中文写法；查不到时按单词逐段翻译，仍不行就返回原章节名。
    ''' </summary>
    Public Function SectionLabel(Section As String) As String
        If String.IsNullOrWhiteSpace(Section) Then Return ""
        Dim Found As String
        If SectionMap.TryGetValue(Section, Found) Then Return Found
        Dim Parts As New List(Of String)
        For Each Segment In Section.Split("."c)
            Dim SegmentFound As String
            If SectionMap.TryGetValue(Segment, SegmentFound) Then
                Parts.Add(SegmentFound)
            Else
                Dim Words As String = TranslateWords(Segment)
                Parts.Add(If(Words = "", Segment, Words))
            End If
        Next
        Return String.Join(" · ", Parts)
    End Function

    ''' <summary>
    ''' 配置项的中文名。先按完整路径查，再逐段去掉前缀，最后按末段查或拆词翻译；查不到返回空字符串。
    ''' </summary>
    Public Function KeyLabel(KeyPath As String) As String
        If String.IsNullOrWhiteSpace(KeyPath) Then Return ""
        Dim Text As String = KeyPath.Trim()
        Dim Found As String
        Dim Candidate As String = Text
        Do
            If KeyMap.TryGetValue(Candidate, Found) Then Return Found
            Dim Dot As Integer = Candidate.IndexOf("."c)
            If Dot < 0 Then Exit Do
            Candidate = Candidate.Substring(Dot + 1)
        Loop
        Dim LastDot As Integer = Text.LastIndexOf("."c)
        Dim LastSegment As String = If(LastDot >= 0, Text.Substring(LastDot + 1), Text)
        Return TranslateWords(LastSegment)
    End Function

    ''' <summary>
    ''' 枚举值的中文写法；查不到返回空字符串。
    ''' </summary>
    Public Function ValueLabel(Value As String) As String
        If String.IsNullOrWhiteSpace(Value) Then Return ""
        Dim Text As String = Value.Trim().Trim(""""c)
        Dim Found As String
        If TokenMap.TryGetValue(Text, Found) Then Return Found
        Dim Under As Integer = Text.LastIndexOf("_"c)
        If Under > 0 AndAlso TokenMap.TryGetValue(Text.Substring(Under + 1), Found) Then Return Found
        Return ""
    End Function

End Module
