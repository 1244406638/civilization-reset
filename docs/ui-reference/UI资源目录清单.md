# UI资源目录清单

盘点日期：2026-10-09。范围：client/Assets/UIReference/UI资源 下七个原始交付包。保留原文件与目录，不移动、不修改素材。

验收条件：逐包列出全部非 .meta 文件；每张运行素材记录用途和尺寸；区分预览、源稿、布局、绑定、契约与测试；核对JSON/SVG/PNG及原始SHA清单。人工审核：待审核。

## 阅读方式

- assets：独立运行素材；文字、人数、计时应由代码叠加。
- preview：整页状态效果图及组件一览，用于对照，不作为整张运行界面。
- source：SVG装配稿、原生矢量组件、生成原图／人物参考。SVG可能嵌入PNG，不能等同可编辑人物分层。
- layout_uiNN.json：坐标、层级、文字基线、触点、锚点等装配依据。
- uiNN_bindings.json：状态、事件、显示字段和恢复约束。模板数可能多于效果图数。
- docs：接口样例、TypeScript适配契约、制作提示词和参考纯函数。正式协议仍以 tools/protocols 为唯一来源；包内契约需映射和核对，不能直接当已部署API。
- qa：交付时静态检查及待执行工程用例；不代表当前客户端通过了对应验收。
- HTML：本地静态状态图片查看器，不是可联网游戏。
- asset_manifest：PNG目录、尺寸、用途、Alpha、切片参数；SHA256SUMS用于原包完整性核对。
- Unity .meta 单独计数，不混入原始交付数量。

## 总览

|页面|交付文件数（不含.meta）|assets PNG|preview图片|绑定状态/模板|
|---|---:|---:|---:|---:|
|UI01 启动与热更新|91|32|10|8|
|UI02 登录与协议|77|33|11|10|
|UI03 服务器选择|106|48|13|20|
|UI04 角色创建与选择|106|45|15|28|
|UI05 新手教学|145|60|16|24|
|UI06 游戏大厅|125|56|16|26|
|UI07 匹配与入场|110|48|17|28|

共760个交付文件、322张独立素材PNG。重复复用资源按各包分别计数，不代表唯一图片数量。

## 资源边界与工程接入

UI01—03沿用双人主视觉；UI04提供独立男女大立绘与原始动作设定参考；UI05另有小角色站姿、石化材质和巡逻者静态图；UI06—07继续复用大立绘。不能把“大立绘已提供”理解为“行走、攻击、换装骨骼已提供”。

本目录未包含 .fbx、.anim、.controller、.prefab、.psd 或 .spine 文件。已目视核对 UI04 的 approved_motion_reference.png：包含男女站姿、各六幅侧视走路示意和石化设定；这是一张带背景与标注的动作设定图片，并非拆好透明边缘、统一支点的运行序列帧，UI05场景背景没有完整地图碰撞、遮挡分层或导航数据。具体以原包源文件说明为准。

工程已有 BootView、LoginView、ServerListView、CharacterPage、TrainingPage/TrainingVisuals、LobbyView 和 MatchView；原包只是参考源，实际运行从 Resources 和页面代码装配。UI07已有真实开发匹配接入记录，见 [运行接入记录](../tasks/UI07-runtime-integration.md)。本轮为资源盘点，没有逐状态复验运行时覆盖率，不能据文件存在断言全部状态接入完成。

后续应按每页 bindings 的全部状态和 qa 功能验收逐项映射，而不只还原第一张效果图；接口样例里的昵称、百分比、人数、倒计时都不能直接当真实数据。

## UI01 启动与热更新

启动就绪、下载、检查、校验、激活、断网、维护、强制更新；按钮四个家族及其状态。

目录：`UI01_Boot_Update_v1`。Unity元数据：97个。

**全部状态／模板**：`ready`、`checking`、`downloading`、`verifying`、`activating`、`offline`、`maintenance`、`upgrade_required`。

|文件|用途|尺寸／补充|
|---|---|---|
|[asset_manifest.csv](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/asset_manifest.csv>)|素材清单与导入参数||
|[asset_manifest.json](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/asset_manifest.json>)|素材清单与导入参数||
|[assets/badge_ready.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/badge_ready.png>)|就绪状态底板（无字）|520×88，RGBA|
|[assets/bg_key_visual.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/bg_key_visual.png>)|主视觉底图（含双人插画）|1672×941，RGB|
|[assets/btn_compact_normal.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/btn_compact_normal.png>)|翼片确认按钮／常态（无字）|648×166，RGBA|
|[assets/btn_compact_pressed.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/btn_compact_pressed.png>)|翼片确认按钮／按压构图（无字）|648×166，RGBA|
|[assets/btn_icon_disabled.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/btn_icon_disabled.png>)|机芯功能按钮／禁用透明度（无字）|192×192，RGBA|
|[assets/btn_icon_normal.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/btn_icon_normal.png>)|机芯功能按钮／常态（无字）|192×192，RGBA|
|[assets/btn_icon_pressed.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/btn_icon_pressed.png>)|机芯功能按钮／按压构图（无字）|192×192，RGBA|
|[assets/btn_primary_disabled.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/btn_primary_disabled.png>)|星盘主按钮／禁用透明度（无字）|1280×492，RGBA|
|[assets/btn_primary_normal.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/btn_primary_normal.png>)|星盘主按钮／常态（无字）|1280×492，RGBA|
|[assets/btn_primary_pressed.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/btn_primary_pressed.png>)|星盘主按钮／按压构图（无字）|1280×492，RGBA|
|[assets/btn_secondary_normal.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/btn_secondary_normal.png>)|轻翼次按钮／常态（无字）|648×144，RGBA|
|[assets/btn_secondary_pressed.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/btn_secondary_pressed.png>)|轻翼次按钮／按压构图（无字）|648×144，RGBA|
|[assets/divider_gold.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/divider_gold.png>)|金色分隔线|1000×20，RGBA|
|[assets/icon_arrow.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_arrow.png>)|前进图标／白色可着色|128×128，RGBA|
|[assets/icon_check.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_check.png>)|完成图标／白色可着色|128×128，RGBA|
|[assets/icon_close.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_close.png>)|关闭图标／白色可着色|128×128，RGBA|
|[assets/icon_compass.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_compass.png>)|金色罗盘|128×128，RGBA|
|[assets/icon_download.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_download.png>)|下载图标／白色可着色|128×128，RGBA|
|[assets/icon_help.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_help.png>)|帮助图标／白色可着色|128×128，RGBA|
|[assets/icon_network.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_network.png>)|网络图标／白色可着色|128×128，RGBA|
|[assets/icon_notice.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_notice.png>)|公告图标／白色可着色|128×128，RGBA|
|[assets/icon_retry.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_retry.png>)|重试图标／白色可着色|128×128，RGBA|
|[assets/icon_settings.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_settings.png>)|设置图标／白色可着色|128×128，RGBA|
|[assets/icon_warning.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/icon_warning.png>)|警告图标／白色可着色|128×128，RGBA|
|[assets/logo_game.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/logo_game.png>)|品牌 Logo|1509×719，RGBA|
|[assets/panel_dialog.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/panel_dialog.png>)|异常弹窗底板（无字）|1620×840，RGBA|
|[assets/panel_update.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/panel_update.png>)|更新信息底板（无字）|1420×410，RGBA|
|[assets/progress_fill.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/progress_fill.png>)|进度条填充（按宽度裁切）|1268×44，RGBA|
|[assets/progress_marker.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/progress_marker.png>)|进度光标|80×80，RGBA|
|[assets/progress_track.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/progress_track.png>)|进度条轨道|1268×44，RGBA|
|[assets/scrim_footer.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/scrim_footer.png>)|底部可读性渐变|16×256，RGBA|
|[assets/scrim_modal.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets/scrim_modal.png>)|弹窗遮罩／48%|64×64，RGBA|
|[docs/制作提示词.json](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/docs/制作提示词.json>)|美术制作输入与来源记录||
|[docs/按钮使用说明.md](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/docs/按钮使用说明.md>)|按钮使用说明说明／数据||
|[docs/按钮改版制作提示词.json](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/docs/按钮改版制作提示词.json>)|美术制作输入与来源记录||
|[layout_ui01.json](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/layout_ui01.json>)|页面布局、坐标与点击区域||
|[preview/UI01_01_点击进入.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_01_点击进入.png>)|状态效果图／组件展示：UI01_01_点击进入|1920×1080，RGBA|
|[preview/UI01_02_热更新下载.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_02_热更新下载.png>)|状态效果图／组件展示：UI01_02_热更新下载|1920×1080，RGBA|
|[preview/UI01_03_连接失败.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_03_连接失败.png>)|状态效果图／组件展示：UI01_03_连接失败|1920×1080，RGBA|
|[preview/UI01_04_检查资源.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_04_检查资源.png>)|状态效果图／组件展示：UI01_04_检查资源|1920×1080，RGBA|
|[preview/UI01_05_资源校验.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_05_资源校验.png>)|状态效果图／组件展示：UI01_05_资源校验|1920×1080，RGBA|
|[preview/UI01_06_准备游戏.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_06_准备游戏.png>)|状态效果图／组件展示：UI01_06_准备游戏|1920×1080，RGBA|
|[preview/UI01_07_维护提示.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_07_维护提示.png>)|状态效果图／组件展示：UI01_07_维护提示|1920×1080，RGBA|
|[preview/UI01_08_必要更新.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_08_必要更新.png>)|状态效果图／组件展示：UI01_08_必要更新|1920×1080，RGBA|
|[preview/UI01_09_组件拆分预览.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_09_组件拆分预览.png>)|状态效果图／组件展示：UI01_09_组件拆分预览|1920×1710，RGBA|
|[preview/UI01_10_按钮设计.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_10_按钮设计.png>)|状态效果图／组件展示：UI01_10_按钮设计|1600×1040，RGBA|
|[qa/asset_alpha_report.json](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/qa/asset_alpha_report.json>)|交付时检查记录／工程待验收清单||
|[qa/验收记录.md](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/qa/验收记录.md>)|交付时检查记录／工程待验收清单||
|[SHA256SUMS.txt](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/SHA256SUMS.txt>)|原交付文件哈希清单||
|[source/badge_ready.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/badge_ready.svg>)|独立矢量组件／栅格装配SVG||
|[source/btn_compact_normal.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/btn_compact_normal.svg>)|独立矢量组件／栅格装配SVG||
|[source/btn_compact_pressed.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/btn_compact_pressed.svg>)|独立矢量组件／栅格装配SVG||
|[source/btn_icon_disabled.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/btn_icon_disabled.svg>)|独立矢量组件／栅格装配SVG||
|[source/btn_icon_normal.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/btn_icon_normal.svg>)|独立矢量组件／栅格装配SVG||
|[source/btn_icon_pressed.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/btn_icon_pressed.svg>)|独立矢量组件／栅格装配SVG||
|[source/btn_primary_disabled.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/btn_primary_disabled.svg>)|独立矢量组件／栅格装配SVG||
|[source/btn_primary_normal.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/btn_primary_normal.svg>)|独立矢量组件／栅格装配SVG||
|[source/btn_primary_pressed.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/btn_primary_pressed.svg>)|独立矢量组件／栅格装配SVG||
|[source/btn_secondary_normal.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/btn_secondary_normal.svg>)|独立矢量组件／栅格装配SVG||
|[source/btn_secondary_pressed.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/btn_secondary_pressed.svg>)|独立矢量组件／栅格装配SVG||
|[source/divider_gold.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/divider_gold.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_arrow.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_arrow.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_check.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_check.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_close.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_close.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_compass.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_compass.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_download.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_download.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_help.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_help.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_network.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_network.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_notice.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_notice.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_retry.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_retry.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_settings.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_settings.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_warning.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/icon_warning.svg>)|独立矢量组件／栅格装配SVG||
|[source/panel_dialog.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/panel_dialog.svg>)|独立矢量组件／栅格装配SVG||
|[source/panel_update.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/panel_update.svg>)|独立矢量组件／栅格装配SVG||
|[source/progress_fill.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/progress_fill.svg>)|独立矢量组件／栅格装配SVG||
|[source/progress_marker.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/progress_marker.svg>)|独立矢量组件／栅格装配SVG||
|[source/progress_track.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/progress_track.svg>)|独立矢量组件／栅格装配SVG||
|[source/raster_buttons/compact_original.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/raster_buttons/compact_original.png>)|原始栅格图／人物或动作参考（非骨骼）|2061×763，RGBA|
|[source/raster_buttons/crop_export.json](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/raster_buttons/crop_export.json>)|crop_export说明／数据||
|[source/raster_buttons/primary_original.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/raster_buttons/primary_original.png>)|原始栅格图／人物或动作参考（非骨骼）|1930×815，RGBA|
|[source/raster_buttons/secondary_original.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/raster_buttons/secondary_original.png>)|原始栅格图／人物或动作参考（非骨骼）|2065×761，RGBA|
|[source/raster_buttons/utility_original.png](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/raster_buttons/utility_original.png>)|原始栅格图／人物或动作参考（非骨骼）|1254×1254，RGBA|
|[source/scrim_footer.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/scrim_footer.svg>)|独立矢量组件／栅格装配SVG||
|[source/scrim_modal.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/scrim_modal.svg>)|独立矢量组件／栅格装配SVG||
|[source/UI01_layout.svg](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/UI01_layout.svg>)|页面装配SVG||
|[source/按钮源文件说明.md](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/source/按钮源文件说明.md>)|按钮源文件说明说明／数据||
|[ui01_bindings.json](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/ui01_bindings.json>)|状态、事件与显示字段绑定||
|[UI01_使用说明.md](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/UI01_使用说明.md>)|UI01_使用说明说明／数据||
|[UI01_页面预览.html](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/UI01_页面预览.html>)|静态状态图查看器||

## UI02 登录与协议

登录及协议阅读器、复选框、滚动条；协议正文只是排版样例，不能作为正式发布文本。

目录：`UI02_Login_Consent_v1`。Unity元数据：83个。

**全部状态／模板**：`idle`、`consented`、`consent_required`、`authenticating`、`success`、`login_failed`、`terms`、`privacy`、`policy_loading`、`policy_failed`。

|文件|用途|尺寸／补充|
|---|---|---|
|[asset_manifest.csv](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/asset_manifest.csv>)|素材清单与导入参数||
|[asset_manifest.json](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/asset_manifest.json>)|素材清单与导入参数||
|[assets/bg_key_visual.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/bg_key_visual.png>)|主视觉底图（含双人插画）|1672×941，RGB|
|[assets/btn_compact_normal.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/btn_compact_normal.png>)|翼片确认按钮／常态（无字）|648×166，RGBA|
|[assets/btn_compact_pressed.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/btn_compact_pressed.png>)|翼片确认按钮／按压构图（无字）|648×166，RGBA|
|[assets/btn_icon_disabled.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/btn_icon_disabled.png>)|机芯功能按钮／禁用透明度（无字）|192×192，RGBA|
|[assets/btn_icon_normal.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/btn_icon_normal.png>)|机芯功能按钮／常态（无字）|192×192，RGBA|
|[assets/btn_icon_pressed.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/btn_icon_pressed.png>)|机芯功能按钮／按压构图（无字）|192×192，RGBA|
|[assets/btn_primary_disabled.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/btn_primary_disabled.png>)|星盘主按钮／禁用透明度（无字）|1280×492，RGBA|
|[assets/btn_primary_normal.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/btn_primary_normal.png>)|星盘主按钮／常态（无字）|1280×492，RGBA|
|[assets/btn_primary_pressed.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/btn_primary_pressed.png>)|星盘主按钮／按压构图（无字）|1280×492，RGBA|
|[assets/btn_secondary_normal.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/btn_secondary_normal.png>)|轻翼次按钮／常态（无字）|648×144，RGBA|
|[assets/btn_secondary_pressed.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/btn_secondary_pressed.png>)|轻翼次按钮／按压构图（无字）|648×144，RGBA|
|[assets/checkbox_attention.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/checkbox_attention.png>)|协议勾选／提醒|80×80，RGBA|
|[assets/checkbox_checked.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/checkbox_checked.png>)|协议勾选／已选|80×80，RGBA|
|[assets/checkbox_unchecked.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/checkbox_unchecked.png>)|协议勾选／未选|80×80，RGBA|
|[assets/divider_gold.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/divider_gold.png>)|金色分隔线|1000×20，RGBA|
|[assets/icon_account.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_account.png>)|账号图标／白色可着色|128×128，RGBA|
|[assets/icon_arrow.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_arrow.png>)|前进图标／白色可着色|128×128，RGBA|
|[assets/icon_back.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_back.png>)|返回图标／白色可着色|128×128，RGBA|
|[assets/icon_check.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_check.png>)|完成图标／白色可着色|128×128，RGBA|
|[assets/icon_close.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_close.png>)|关闭图标／白色可着色|128×128，RGBA|
|[assets/icon_help.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_help.png>)|帮助图标／白色可着色|128×128，RGBA|
|[assets/icon_network.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_network.png>)|网络图标／白色可着色|128×128，RGBA|
|[assets/icon_notice.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_notice.png>)|公告图标／白色可着色|128×128，RGBA|
|[assets/icon_retry.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_retry.png>)|重试图标／白色可着色|128×128，RGBA|
|[assets/icon_settings.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_settings.png>)|设置图标／白色可着色|128×128，RGBA|
|[assets/icon_warning.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/icon_warning.png>)|警告图标／白色可着色|128×128，RGBA|
|[assets/logo_game.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/logo_game.png>)|品牌 Logo|1509×719，RGBA|
|[assets/panel_celestial.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/panel_celestial.png>)|白金蓝晶面板／登录与协议共用|1612×731，RGBA|
|[assets/scrim_footer.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/scrim_footer.png>)|底部可读性渐变|16×256，RGBA|
|[assets/scrim_modal.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/scrim_modal.png>)|弹窗遮罩／48%|64×64，RGBA|
|[assets/scroll_thumb.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/scroll_thumb.png>)|协议滚动滑块|16×256，RGBA|
|[assets/scroll_track.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/scroll_track.png>)|协议滚动轨道|16×768，RGBA|
|[assets/spinner.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/assets/spinner.png>)|等待旋转图标／静态首帧|128×128，RGBA|
|[docs/制作提示词.json](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/docs/制作提示词.json>)|美术制作输入与来源记录||
|[docs/协议排版样例.json](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/docs/协议排版样例.json>)|协议排版样例说明／数据||
|[layout_ui02.json](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/layout_ui02.json>)|页面布局、坐标与点击区域||
|[preview/UI02_01_首次登录.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_01_首次登录.png>)|状态效果图／组件展示：UI02_01_首次登录|1920×1080，RGBA|
|[preview/UI02_02_协议已勾选.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_02_协议已勾选.png>)|状态效果图／组件展示：UI02_02_协议已勾选|1920×1080，RGBA|
|[preview/UI02_03_正在登录.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_03_正在登录.png>)|状态效果图／组件展示：UI02_03_正在登录|1920×1080，RGBA|
|[preview/UI02_04_请先勾选协议.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_04_请先勾选协议.png>)|状态效果图／组件展示：UI02_04_请先勾选协议|1920×1080，RGBA|
|[preview/UI02_05_登录失败.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_05_登录失败.png>)|状态效果图／组件展示：UI02_05_登录失败|1920×1080，RGBA|
|[preview/UI02_06_用户协议.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_06_用户协议.png>)|状态效果图／组件展示：UI02_06_用户协议|1920×1080，RGBA|
|[preview/UI02_07_隐私政策.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_07_隐私政策.png>)|状态效果图／组件展示：UI02_07_隐私政策|1920×1080，RGBA|
|[preview/UI02_08_登录成功.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_08_登录成功.png>)|状态效果图／组件展示：UI02_08_登录成功|1920×1080，RGBA|
|[preview/UI02_09_协议加载中.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_09_协议加载中.png>)|状态效果图／组件展示：UI02_09_协议加载中|1920×1080，RGBA|
|[preview/UI02_10_协议加载失败.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_10_协议加载失败.png>)|状态效果图／组件展示：UI02_10_协议加载失败|1920×1080，RGBA|
|[preview/UI02_11_组件拆分预览.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_11_组件拆分预览.png>)|状态效果图／组件展示：UI02_11_组件拆分预览|1920×1900，RGBA|
|[qa/功能验收清单.json](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/qa/功能验收清单.json>)|交付时检查记录／工程待验收清单||
|[qa/静态资源检查.json](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/qa/静态资源检查.json>)|交付时检查记录／工程待验收清单||
|[qa/验收记录.md](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/qa/验收记录.md>)|交付时检查记录／工程待验收清单||
|[SHA256SUMS.txt](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/SHA256SUMS.txt>)|原交付文件哈希清单||
|[source/checkbox_attention.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/checkbox_attention.svg>)|独立矢量组件／栅格装配SVG||
|[source/checkbox_checked.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/checkbox_checked.svg>)|独立矢量组件／栅格装配SVG||
|[source/checkbox_unchecked.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/checkbox_unchecked.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_account.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/icon_account.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_back.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/icon_back.svg>)|独立矢量组件／栅格装配SVG||
|[source/raster/panel_celestial_original.png](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/raster/panel_celestial_original.png>)|原始栅格图／人物或动作参考（非骨骼）|1635×962，RGBA|
|[source/scroll_thumb.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/scroll_thumb.svg>)|独立矢量组件／栅格装配SVG||
|[source/scroll_track.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/scroll_track.svg>)|独立矢量组件／栅格装配SVG||
|[source/spinner.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/spinner.svg>)|独立矢量组件／栅格装配SVG||
|[source/UI02_01_首次登录.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_01_首次登录.svg>)|页面装配SVG||
|[source/UI02_02_协议已勾选.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_02_协议已勾选.svg>)|页面装配SVG||
|[source/UI02_03_正在登录.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_03_正在登录.svg>)|页面装配SVG||
|[source/UI02_04_请先勾选协议.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_04_请先勾选协议.svg>)|页面装配SVG||
|[source/UI02_05_登录失败.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_05_登录失败.svg>)|页面装配SVG||
|[source/UI02_06_用户协议.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_06_用户协议.svg>)|页面装配SVG||
|[source/UI02_07_隐私政策.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_07_隐私政策.svg>)|页面装配SVG||
|[source/UI02_08_登录成功.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_08_登录成功.svg>)|页面装配SVG||
|[source/UI02_09_协议加载中.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_09_协议加载中.svg>)|页面装配SVG||
|[source/UI02_10_协议加载失败.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_10_协议加载失败.svg>)|页面装配SVG||
|[source/UI02_layout.svg](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/UI02_layout.svg>)|页面装配SVG||
|[source/源文件说明.md](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/source/源文件说明.md>)|源文件说明说明／数据||
|[ui02_bindings.json](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/ui02_bindings.json>)|状态、事件与显示字段绑定||
|[UI02_使用说明.md](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/UI02_使用说明.md>)|UI02_使用说明说明／数据||
|[UI02_页面预览.html](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/UI02_页面预览.html>)|静态状态图查看器||

## UI03 服务器选择

推荐／最近／全部服务器、维护、排队与取消、连接失败；服务器卡片和六类状态图标。选服排队与UI07比赛匹配是不同流程。

目录：`UI03_Server_Select_v1`。Unity元数据：112个。

**全部状态／模板**：`recommended`、`recent`、`all`、`maintenance`、`queue`、`connecting`、`connect_failed`、`list_loading`、`list_failed`、`recent_empty`、`queue_cancel`、`not_open`、`list_empty`、`offline`、`queue_reconnecting`、`queue_cancelling`、`queue_expired`、`queue_error`、`entry_ready`、`cancel_failed`。

|文件|用途|尺寸／补充|
|---|---|---|
|[asset_manifest.csv](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/asset_manifest.csv>)|素材清单与导入参数||
|[asset_manifest.json](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/asset_manifest.json>)|素材清单与导入参数||
|[assets/bg_key_visual.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/bg_key_visual.png>)|主视觉底图（含双人插画）|1672×941，RGB|
|[assets/btn_compact_normal.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/btn_compact_normal.png>)|翼片确认按钮／常态（无字）|648×166，RGBA|
|[assets/btn_compact_pressed.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/btn_compact_pressed.png>)|翼片确认按钮／按压构图（无字）|648×166，RGBA|
|[assets/btn_icon_disabled.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/btn_icon_disabled.png>)|机芯功能按钮／禁用透明度（无字）|192×192，RGBA|
|[assets/btn_icon_normal.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/btn_icon_normal.png>)|机芯功能按钮／常态（无字）|192×192，RGBA|
|[assets/btn_icon_pressed.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/btn_icon_pressed.png>)|机芯功能按钮／按压构图（无字）|192×192，RGBA|
|[assets/btn_primary_disabled.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/btn_primary_disabled.png>)|星盘主按钮／禁用透明度（无字）|1280×492，RGBA|
|[assets/btn_primary_normal.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/btn_primary_normal.png>)|星盘主按钮／常态（无字）|1280×492，RGBA|
|[assets/btn_primary_pressed.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/btn_primary_pressed.png>)|星盘主按钮／按压构图（无字）|1280×492，RGBA|
|[assets/btn_secondary_normal.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/btn_secondary_normal.png>)|轻翼次按钮／常态（无字）|648×144，RGBA|
|[assets/btn_secondary_pressed.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/btn_secondary_pressed.png>)|轻翼次按钮／按压构图（无字）|648×144，RGBA|
|[assets/divider_gold.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/divider_gold.png>)|金色分隔线|1000×20，RGBA|
|[assets/icon_account.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_account.png>)|账号图标／白色可着色|128×128，RGBA|
|[assets/icon_arrow.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_arrow.png>)|前进图标／白色可着色|128×128，RGBA|
|[assets/icon_back.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_back.png>)|返回图标／白色可着色|128×128，RGBA|
|[assets/icon_check.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_check.png>)|完成图标／白色可着色|128×128，RGBA|
|[assets/icon_chevron_down.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_chevron_down.png>)|列表向下图标／白色可着色|128×128，RGBA|
|[assets/icon_clock.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_clock.png>)|时钟图标／白色可着色|128×128，RGBA|
|[assets/icon_close.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_close.png>)|关闭图标／白色可着色|128×128，RGBA|
|[assets/icon_compass.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_compass.png>)|选择服务器图标／白色可着色|128×128，RGBA|
|[assets/icon_help.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_help.png>)|帮助图标／白色可着色|128×128，RGBA|
|[assets/icon_history.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_history.png>)|最近登录图标／白色可着色|128×128，RGBA|
|[assets/icon_maintenance.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_maintenance.png>)|维护图标／白色可着色|128×128，RGBA|
|[assets/icon_network.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_network.png>)|网络图标／白色可着色|128×128，RGBA|
|[assets/icon_notice.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_notice.png>)|公告图标／白色可着色|128×128，RGBA|
|[assets/icon_queue.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_queue.png>)|队列图标／白色可着色|128×128，RGBA|
|[assets/icon_retry.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_retry.png>)|重试图标／白色可着色|128×128，RGBA|
|[assets/icon_server.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_server.png>)|服务器组图标／白色可着色|128×128，RGBA|
|[assets/icon_settings.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_settings.png>)|设置图标／白色可着色|128×128，RGBA|
|[assets/icon_warning.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/icon_warning.png>)|警告图标／白色可着色|128×128，RGBA|
|[assets/logo_game.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/logo_game.png>)|品牌 Logo|1509×719，RGBA|
|[assets/marker_selected.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/marker_selected.png>)|蓝金已选标记|96×96，RGBA|
|[assets/panel_celestial.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/panel_celestial.png>)|白金蓝晶面板／选服与弹窗共用|1612×731，RGBA|
|[assets/scrim_footer.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/scrim_footer.png>)|底部可读性渐变|16×256，RGBA|
|[assets/scrim_modal.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/scrim_modal.png>)|弹窗遮罩／48%|64×64，RGBA|
|[assets/scroll_thumb.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/scroll_thumb.png>)|列表滚动滑块|16×256，RGBA|
|[assets/scroll_track.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/scroll_track.png>)|列表滚动轨道|16×768，RGBA|
|[assets/server_card_disabled.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/server_card_disabled.png>)|服务器铭牌／维护与待开放|840×217，RGBA|
|[assets/server_card_normal.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/server_card_normal.png>)|服务器铭牌／常态（无字）|840×217，RGBA|
|[assets/server_card_pressed.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/server_card_pressed.png>)|服务器铭牌／按下|840×217，RGBA|
|[assets/server_card_selected.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/server_card_selected.png>)|服务器铭牌／选中蓝金描边|840×217，RGBA|
|[assets/spinner.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/spinner.png>)|等待旋转图标／静态首帧|128×128，RGBA|
|[assets/status_busy.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/status_busy.png>)|服务器状态／busy|48×48，RGBA|
|[assets/status_maintenance.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/status_maintenance.png>)|服务器状态／maintenance|48×48，RGBA|
|[assets/status_not_open.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/status_not_open.png>)|服务器状态／not_open|48×48，RGBA|
|[assets/status_offline.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/status_offline.png>)|服务器状态／offline|48×48，RGBA|
|[assets/status_open.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/status_open.png>)|服务器状态／open|48×48，RGBA|
|[assets/status_queue.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/assets/status_queue.png>)|服务器状态／queue|48×48，RGBA|
|[docs/server_list.schema.json](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/docs/server_list.schema.json>)|server_list.schema说明／数据||
|[docs/ui03_contracts.ts](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/docs/ui03_contracts.ts>)|业务适配接口类型参考（非服务实现）||
|[docs/制作提示词.json](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/docs/制作提示词.json>)|美术制作输入与来源记录||
|[docs/接口样例.json](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/docs/接口样例.json>)|接口样例说明／数据||
|[docs/选服演示数据.json](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/docs/选服演示数据.json>)|选服演示数据说明／数据||
|[layout_ui03.json](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/layout_ui03.json>)|页面布局、坐标与点击区域||
|[preview/UI03_01_推荐服务器.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_01_推荐服务器.png>)|状态效果图／组件展示：UI03_01_推荐服务器|1920×1080，RGBA|
|[preview/UI03_02_最近登录.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_02_最近登录.png>)|状态效果图／组件展示：UI03_02_最近登录|1920×1080，RGBA|
|[preview/UI03_03_全部服务器.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_03_全部服务器.png>)|状态效果图／组件展示：UI03_03_全部服务器|1920×1080，RGBA|
|[preview/UI03_04_维护提示.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_04_维护提示.png>)|状态效果图／组件展示：UI03_04_维护提示|1920×1080，RGBA|
|[preview/UI03_05_服务器排队.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_05_服务器排队.png>)|状态效果图／组件展示：UI03_05_服务器排队|1920×1080，RGBA|
|[preview/UI03_06_正在连接.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_06_正在连接.png>)|状态效果图／组件展示：UI03_06_正在连接|1920×1080，RGBA|
|[preview/UI03_07_连接失败.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_07_连接失败.png>)|状态效果图／组件展示：UI03_07_连接失败|1920×1080，RGBA|
|[preview/UI03_08_列表加载中.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_08_列表加载中.png>)|状态效果图／组件展示：UI03_08_列表加载中|1920×1080，RGBA|
|[preview/UI03_09_列表加载失败.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_09_列表加载失败.png>)|状态效果图／组件展示：UI03_09_列表加载失败|1920×1080，RGBA|
|[preview/UI03_10_暂无最近登录.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_10_暂无最近登录.png>)|状态效果图／组件展示：UI03_10_暂无最近登录|1920×1080，RGBA|
|[preview/UI03_11_取消排队确认.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_11_取消排队确认.png>)|状态效果图／组件展示：UI03_11_取消排队确认|1920×1080，RGBA|
|[preview/UI03_12_尚未开服.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_12_尚未开服.png>)|状态效果图／组件展示：UI03_12_尚未开服|1920×1080，RGBA|
|[preview/UI03_13_组件拆分预览.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_13_组件拆分预览.png>)|状态效果图／组件展示：UI03_13_组件拆分预览|1920×2470，RGBA|
|[qa/功能验收清单.json](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/qa/功能验收清单.json>)|交付时检查记录／工程待验收清单||
|[qa/静态资源检查.json](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/qa/静态资源检查.json>)|交付时检查记录／工程待验收清单||
|[qa/验收记录.md](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/qa/验收记录.md>)|交付时检查记录／工程待验收清单||
|[SHA256SUMS.txt](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/SHA256SUMS.txt>)|原交付文件哈希清单||
|[source/icon_chevron_down.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/icon_chevron_down.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_clock.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/icon_clock.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_compass.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/icon_compass.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_history.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/icon_history.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_maintenance.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/icon_maintenance.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_queue.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/icon_queue.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_server.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/icon_server.svg>)|独立矢量组件／栅格装配SVG||
|[source/marker_selected.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/marker_selected.svg>)|独立矢量组件／栅格装配SVG||
|[source/raster/server_card_original.png](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/raster/server_card_original.png>)|原始栅格图／人物或动作参考（非骨骼）|2172×724，RGBA|
|[source/server_card_selection_overlay.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/server_card_selection_overlay.svg>)|独立矢量组件／栅格装配SVG||
|[source/status_busy.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/status_busy.svg>)|独立矢量组件／栅格装配SVG||
|[source/status_maintenance.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/status_maintenance.svg>)|独立矢量组件／栅格装配SVG||
|[source/status_not_open.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/status_not_open.svg>)|独立矢量组件／栅格装配SVG||
|[source/status_offline.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/status_offline.svg>)|独立矢量组件／栅格装配SVG||
|[source/status_open.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/status_open.svg>)|独立矢量组件／栅格装配SVG||
|[source/status_queue.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/status_queue.svg>)|独立矢量组件／栅格装配SVG||
|[source/UI03_01_推荐服务器.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_01_推荐服务器.svg>)|页面装配SVG||
|[source/UI03_02_最近登录.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_02_最近登录.svg>)|页面装配SVG||
|[source/UI03_03_全部服务器.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_03_全部服务器.svg>)|页面装配SVG||
|[source/UI03_04_维护提示.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_04_维护提示.svg>)|页面装配SVG||
|[source/UI03_05_服务器排队.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_05_服务器排队.svg>)|页面装配SVG||
|[source/UI03_06_正在连接.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_06_正在连接.svg>)|页面装配SVG||
|[source/UI03_07_连接失败.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_07_连接失败.svg>)|页面装配SVG||
|[source/UI03_08_列表加载中.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_08_列表加载中.svg>)|页面装配SVG||
|[source/UI03_09_列表加载失败.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_09_列表加载失败.svg>)|页面装配SVG||
|[source/UI03_10_暂无最近登录.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_10_暂无最近登录.svg>)|页面装配SVG||
|[source/UI03_11_取消排队确认.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_11_取消排队确认.svg>)|页面装配SVG||
|[source/UI03_12_尚未开服.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_12_尚未开服.svg>)|页面装配SVG||
|[source/UI03_layout.svg](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/UI03_layout.svg>)|页面装配SVG||
|[source/源文件说明.md](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/source/源文件说明.md>)|源文件说明说明／数据||
|[ui03_bindings.json](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/ui03_bindings.json>)|状态、事件与显示字段绑定||
|[UI03_使用说明.md](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/UI03_使用说明.md>)|UI03_使用说明说明／数据||
|[UI03_页面预览.html](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/UI03_页面预览.html>)|静态状态图查看器||

## UI04 角色创建与选择

男女透明大立绘、头像、独立背景、输入框、随机昵称和创建／恢复流程。角色绑定约定不是已交付骨骼。

目录：`UI04_Character_v1`。Unity元数据：112个。

**全部状态／模板**：`create_female`、`create_male`、`name_empty`、`name_invalid`、`name_taken`、`creating`、`create_failed`、`select_role`、`entering`、`enter_failed`、`leave_confirm`、`session_expired`、`preview_loading`、`preview_failed`、`create_empty`、`name_focused`、`name_rejected`、`name_length`、`context_loading`、`context_failed`、`select_multiple`、`create_resolving`、`create_unresolved`、`created`、`enter_resolving`、`tutorial_entering`、`role_limit`、`role_missing`。

|文件|用途|尺寸／补充|
|---|---|---|
|[asset_manifest.csv](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/asset_manifest.csv>)|素材清单与导入参数||
|[asset_manifest.json](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/asset_manifest.json>)|素材清单与导入参数||
|[assets/bg_character_terrace.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/bg_character_terrace.png>)|角色页空场景背景／无人物|1672×941，RGB|
|[assets/btn_compact_normal.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/btn_compact_normal.png>)|翼片确认按钮／常态（无字）|648×166，RGBA|
|[assets/btn_compact_pressed.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/btn_compact_pressed.png>)|翼片确认按钮／按压构图（无字）|648×166，RGBA|
|[assets/btn_icon_disabled.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/btn_icon_disabled.png>)|机芯功能按钮／禁用透明度（无字）|192×192，RGBA|
|[assets/btn_icon_normal.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/btn_icon_normal.png>)|机芯功能按钮／常态（无字）|192×192，RGBA|
|[assets/btn_icon_pressed.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/btn_icon_pressed.png>)|机芯功能按钮／按压构图（无字）|192×192，RGBA|
|[assets/btn_primary_disabled.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/btn_primary_disabled.png>)|星盘主按钮／禁用透明度（无字）|1280×492，RGBA|
|[assets/btn_primary_normal.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/btn_primary_normal.png>)|星盘主按钮／常态（无字）|1280×492，RGBA|
|[assets/btn_primary_pressed.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/btn_primary_pressed.png>)|星盘主按钮／按压构图（无字）|1280×492，RGBA|
|[assets/btn_secondary_normal.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/btn_secondary_normal.png>)|轻翼次按钮／常态（无字）|648×144，RGBA|
|[assets/btn_secondary_pressed.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/btn_secondary_pressed.png>)|轻翼次按钮／按压构图（无字）|648×144，RGBA|
|[assets/icon_account.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_account.png>)|账号图标／白色可着色|128×128，RGBA|
|[assets/icon_arrow.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_arrow.png>)|前进图标／白色可着色|128×128，RGBA|
|[assets/icon_back.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_back.png>)|返回图标／白色可着色|128×128，RGBA|
|[assets/icon_book.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_book.png>)|新手引导图标／白色可着色|128×128，RGBA|
|[assets/icon_check.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_check.png>)|完成图标／白色可着色|128×128，RGBA|
|[assets/icon_close.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_close.png>)|关闭图标／白色可着色|128×128，RGBA|
|[assets/icon_dice.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_dice.png>)|随机昵称图标／白色可着色|128×128，RGBA|
|[assets/icon_edit.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_edit.png>)|昵称编辑图标／白色可着色|128×128，RGBA|
|[assets/icon_female.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_female.png>)|女角色图标／白色可着色|128×128，RGBA|
|[assets/icon_hanger.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_hanger.png>)|装扮图标／白色可着色|128×128，RGBA|
|[assets/icon_help.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_help.png>)|帮助图标／白色可着色|128×128，RGBA|
|[assets/icon_male.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_male.png>)|男角色图标／白色可着色|128×128，RGBA|
|[assets/icon_network.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_network.png>)|网络图标／白色可着色|128×128，RGBA|
|[assets/icon_notice.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_notice.png>)|公告图标／白色可着色|128×128，RGBA|
|[assets/icon_retry.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_retry.png>)|重试图标／白色可着色|128×128，RGBA|
|[assets/icon_settings.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_settings.png>)|设置图标／白色可着色|128×128，RGBA|
|[assets/icon_user_add.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_user_add.png>)|创建角色图标／白色可着色|128×128，RGBA|
|[assets/icon_warning.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/icon_warning.png>)|警告图标／白色可着色|128×128，RGBA|
|[assets/logo_game.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/logo_game.png>)|品牌 Logo|1509×719，RGBA|
|[assets/marker_selected.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/marker_selected.png>)|蓝金已选标记|96×96，RGBA|
|[assets/panel_celestial.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/panel_celestial.png>)|白金蓝晶面板／角色与弹窗共用|1612×731，RGBA|
|[assets/plaque_error.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/plaque_error.png>)|昵称输入铭牌／校验错误|840×217，RGBA|
|[assets/plaque_focus.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/plaque_focus.png>)|昵称输入铭牌／聚焦|840×217，RGBA|
|[assets/plaque_normal.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/plaque_normal.png>)|白金信息铭牌／输入与角色卡片|840×217，RGBA|
|[assets/plaque_pressed.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/plaque_pressed.png>)|白金信息铭牌／按下|840×217，RGBA|
|[assets/plaque_selected.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/plaque_selected.png>)|白金信息铭牌／选中|840×217，RGBA|
|[assets/portrait_female.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/portrait_female.png>)|黄衣白帽女角色／界面站立立绘|1024×1536，RGBA|
|[assets/portrait_male.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/portrait_male.png>)|灰白外套男角色／界面站立立绘|1024×1536，RGBA|
|[assets/portrait_stage.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/portrait_stage.png>)|角色脚底光环与投影／UI装饰|960×228，RGBA|
|[assets/portrait_thumb_female.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/portrait_thumb_female.png>)|女角色头像／立绘局部裁切|192×192，RGBA|
|[assets/portrait_thumb_male.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/portrait_thumb_male.png>)|男角色头像／立绘局部裁切|192×192，RGBA|
|[assets/scrim_footer.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/scrim_footer.png>)|底部可读性渐变|16×256，RGBA|
|[assets/scrim_modal.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/scrim_modal.png>)|弹窗遮罩／48%|64×64，RGBA|
|[assets/spinner.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/assets/spinner.png>)|等待旋转图标／静态首帧|128×128，RGBA|
|[docs/nickname_rules.js](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/docs/nickname_rules.js>)|纯逻辑规则参考（非运行时权威服务）||
|[docs/ui04_contracts.ts](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/docs/ui04_contracts.ts>)|业务适配接口类型参考（非服务实现）||
|[docs/制作提示词.json](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/docs/制作提示词.json>)|美术制作输入与来源记录||
|[docs/接口与页面样例.json](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/docs/接口与页面样例.json>)|接口与页面样例说明／数据||
|[docs/角色资源绑定.json](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/docs/角色资源绑定.json>)|角色资源绑定说明／数据||
|[layout_ui04.json](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/layout_ui04.json>)|页面布局、坐标与点击区域||
|[preview/UI04_01_创建角色_女.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_01_创建角色_女.png>)|状态效果图／组件展示：UI04_01_创建角色_女|1920×1080，RGBA|
|[preview/UI04_02_创建角色_男.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_02_创建角色_男.png>)|状态效果图／组件展示：UI04_02_创建角色_男|1920×1080，RGBA|
|[preview/UI04_03_请输入昵称.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_03_请输入昵称.png>)|状态效果图／组件展示：UI04_03_请输入昵称|1920×1080，RGBA|
|[preview/UI04_04_昵称格式错误.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_04_昵称格式错误.png>)|状态效果图／组件展示：UI04_04_昵称格式错误|1920×1080，RGBA|
|[preview/UI04_05_昵称已被使用.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_05_昵称已被使用.png>)|状态效果图／组件展示：UI04_05_昵称已被使用|1920×1080，RGBA|
|[preview/UI04_06_正在创建.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_06_正在创建.png>)|状态效果图／组件展示：UI04_06_正在创建|1920×1080，RGBA|
|[preview/UI04_07_创建失败.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_07_创建失败.png>)|状态效果图／组件展示：UI04_07_创建失败|1920×1080，RGBA|
|[preview/UI04_08_已有角色.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_08_已有角色.png>)|状态效果图／组件展示：UI04_08_已有角色|1920×1080，RGBA|
|[preview/UI04_09_进入游戏中.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_09_进入游戏中.png>)|状态效果图／组件展示：UI04_09_进入游戏中|1920×1080，RGBA|
|[preview/UI04_10_进入失败.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_10_进入失败.png>)|状态效果图／组件展示：UI04_10_进入失败|1920×1080，RGBA|
|[preview/UI04_11_返回选服确认.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_11_返回选服确认.png>)|状态效果图／组件展示：UI04_11_返回选服确认|1920×1080，RGBA|
|[preview/UI04_12_选服会话过期.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_12_选服会话过期.png>)|状态效果图／组件展示：UI04_12_选服会话过期|1920×1080，RGBA|
|[preview/UI04_13_立绘加载中.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_13_立绘加载中.png>)|状态效果图／组件展示：UI04_13_立绘加载中|1920×1080，RGBA|
|[preview/UI04_14_立绘加载失败.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_14_立绘加载失败.png>)|状态效果图／组件展示：UI04_14_立绘加载失败|1920×1080，RGBA|
|[preview/UI04_15_组件拆分预览.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_15_组件拆分预览.png>)|状态效果图／组件展示：UI04_15_组件拆分预览|1920×2470，RGBA|
|[qa/nickname_cases.cjs](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/qa/nickname_cases.cjs>)|参考规则测试脚本||
|[qa/功能验收清单.json](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/qa/功能验收清单.json>)|交付时检查记录／工程待验收清单||
|[qa/昵称本地校验.json](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/qa/昵称本地校验.json>)|交付时检查记录／工程待验收清单||
|[qa/静态资源检查.json](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/qa/静态资源检查.json>)|交付时检查记录／工程待验收清单||
|[qa/验收记录.md](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/qa/验收记录.md>)|交付时检查记录／工程待验收清单||
|[SHA256SUMS.txt](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/SHA256SUMS.txt>)|原交付文件哈希清单||
|[source/icon_book.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/icon_book.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_dice.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/icon_dice.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_edit.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/icon_edit.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_female.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/icon_female.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_hanger.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/icon_hanger.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_male.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/icon_male.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_user_add.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/icon_user_add.svg>)|独立矢量组件／栅格装配SVG||
|[source/plaque_error_overlay.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/plaque_error_overlay.svg>)|独立矢量组件／栅格装配SVG||
|[source/plaque_focus_overlay.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/plaque_focus_overlay.svg>)|独立矢量组件／栅格装配SVG||
|[source/portrait_stage.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/portrait_stage.svg>)|独立矢量组件／栅格装配SVG||
|[source/raster/approved_character_female.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/raster/approved_character_female.png>)|原始栅格图／人物或动作参考（非骨骼）|1672×941，RGBA|
|[source/raster/approved_character_male.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/raster/approved_character_male.png>)|原始栅格图／人物或动作参考（非骨骼）|1672×941，RGBA|
|[source/raster/approved_motion_reference.png](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/raster/approved_motion_reference.png>)|原始栅格图／人物或动作参考（非骨骼）|1672×941，RGBA|
|[source/UI04_01_创建角色_女.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_01_创建角色_女.svg>)|页面装配SVG||
|[source/UI04_02_创建角色_男.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_02_创建角色_男.svg>)|页面装配SVG||
|[source/UI04_03_请输入昵称.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_03_请输入昵称.svg>)|页面装配SVG||
|[source/UI04_04_昵称格式错误.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_04_昵称格式错误.svg>)|页面装配SVG||
|[source/UI04_05_昵称已被使用.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_05_昵称已被使用.svg>)|页面装配SVG||
|[source/UI04_06_正在创建.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_06_正在创建.svg>)|页面装配SVG||
|[source/UI04_07_创建失败.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_07_创建失败.svg>)|页面装配SVG||
|[source/UI04_08_已有角色.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_08_已有角色.svg>)|页面装配SVG||
|[source/UI04_09_进入游戏中.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_09_进入游戏中.svg>)|页面装配SVG||
|[source/UI04_10_进入失败.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_10_进入失败.svg>)|页面装配SVG||
|[source/UI04_11_返回选服确认.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_11_返回选服确认.svg>)|页面装配SVG||
|[source/UI04_12_选服会话过期.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_12_选服会话过期.svg>)|页面装配SVG||
|[source/UI04_13_立绘加载中.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_13_立绘加载中.svg>)|页面装配SVG||
|[source/UI04_14_立绘加载失败.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_14_立绘加载失败.svg>)|页面装配SVG||
|[source/UI04_layout.svg](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/UI04_layout.svg>)|页面装配SVG||
|[source/源文件说明.md](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/source/源文件说明.md>)|源文件说明说明／数据||
|[ui04_bindings.json](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/ui04_bindings.json>)|状态、事件与显示字段绑定||
|[UI04_使用说明.md](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/UI04_使用说明.md>)|UI04_使用说明说明／数据||
|[UI04_页面预览.html](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/UI04_页面预览.html>)|静态状态图查看器||

## UI05 新手教学

六步教学与保存恢复；局内男女站姿、女性石化示意、巡逻者、摇杆、攻击／交互按钮、生命格、任务HUD、碎片和掉落袋。

目录：`UI05_Tutorial_v1`。Unity元数据：151个。

**全部状态／模板**：`welcome`、`move`、`interact`、`role_warning`、`attack`、`stone`、`patrol`、`final`、`complete`、`skip_confirm`、`save_failed`、`reconnecting`、`paused`、`retry_step`、`move_male`、`reverse_warning`、`saving`、`lobby_loading`、`lobby_failed`、`restore_failed`、`leave_saving`、`checkpoint_restored`、`skip_saving`、`tutorial_loading`。

|文件|用途|尺寸／补充|
|---|---|---|
|[asset_manifest.csv](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/asset_manifest.csv>)|素材清单与导入参数||
|[asset_manifest.json](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/asset_manifest.json>)|素材清单与导入参数||
|[assets/action_ring_normal.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/action_ring_normal.png>)|菱形晶环操作按钮／常态|256×256，RGBA|
|[assets/action_ring_pressed.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/action_ring_pressed.png>)|菱形晶环操作按钮／按下|256×256，RGBA|
|[assets/bg_tutorial_museum.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/bg_tutorial_museum.png>)|博物馆局部视野／无角色无UI|1672×941，RGB|
|[assets/btn_compact_normal.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/btn_compact_normal.png>)|翼片确认按钮／常态（无字）|648×166，RGBA|
|[assets/btn_compact_pressed.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/btn_compact_pressed.png>)|翼片确认按钮／按压构图（无字）|648×166，RGBA|
|[assets/btn_icon_disabled.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/btn_icon_disabled.png>)|机芯功能按钮／禁用透明度（无字）|192×192，RGBA|
|[assets/btn_icon_normal.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/btn_icon_normal.png>)|机芯功能按钮／常态（无字）|192×192，RGBA|
|[assets/btn_icon_pressed.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/btn_icon_pressed.png>)|机芯功能按钮／按压构图（无字）|192×192，RGBA|
|[assets/btn_primary_disabled.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/btn_primary_disabled.png>)|星盘主按钮／禁用透明度（无字）|1280×492，RGBA|
|[assets/btn_primary_normal.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/btn_primary_normal.png>)|星盘主按钮／常态（无字）|1280×492，RGBA|
|[assets/btn_primary_pressed.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/btn_primary_pressed.png>)|星盘主按钮／按压构图（无字）|1280×492，RGBA|
|[assets/btn_secondary_normal.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/btn_secondary_normal.png>)|轻翼次按钮／常态（无字）|648×144，RGBA|
|[assets/btn_secondary_pressed.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/btn_secondary_pressed.png>)|轻翼次按钮／按压构图（无字）|648×144，RGBA|
|[assets/guide_arrow.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/guide_arrow.png>)|引导方向箭头／可旋转|240×80，RGBA|
|[assets/health_empty.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/health_empty.png>)|生命格／已损失|64×80，RGBA|
|[assets/health_full.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/health_full.png>)|生命格／充足|64×80，RGBA|
|[assets/hud_player.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/hud_player.png>)|玩家状态底板|580×160，RGBA|
|[assets/hud_step.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/hud_step.png>)|引导步骤底板|680×114，RGBA|
|[assets/hud_task.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/hud_task.png>)|任务追踪底板|480×224，RGBA|
|[assets/icon_attack.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_attack.png>)|攻击图标／独立白色线稿|128×128，RGBA|
|[assets/icon_back.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_back.png>)|返回图标／白色可着色|128×128，RGBA|
|[assets/icon_box.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_box.png>)|任务物品图标／独立白色线稿|128×128，RGBA|
|[assets/icon_check.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_check.png>)|完成图标／白色可着色|128×128，RGBA|
|[assets/icon_close.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_close.png>)|关闭图标／白色可着色|128×128，RGBA|
|[assets/icon_exit.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_exit.png>)|离开图标／独立白色线稿|128×128，RGBA|
|[assets/icon_hand.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_hand.png>)|交互图标／独立白色线稿|128×128，RGBA|
|[assets/icon_health.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_health.png>)|血包图标／独立白色线稿|128×128，RGBA|
|[assets/icon_help.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_help.png>)|帮助图标／白色可着色|128×128，RGBA|
|[assets/icon_hourglass.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_hourglass.png>)|倒计时图标／独立白色线稿|128×128，RGBA|
|[assets/icon_move.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_move.png>)|移动图标／独立白色线稿|128×128，RGBA|
|[assets/icon_pause.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_pause.png>)|暂停图标／独立白色线稿|128×128，RGBA|
|[assets/icon_retry.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_retry.png>)|重试图标／白色可着色|128×128，RGBA|
|[assets/icon_settings.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_settings.png>)|设置图标／白色可着色|128×128，RGBA|
|[assets/icon_shield.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_shield.png>)|防守图标／独立白色线稿|128×128，RGBA|
|[assets/icon_skull.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_skull.png>)|Boss致命攻击图标／独立白色线稿|128×128，RGBA|
|[assets/icon_swap.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_swap.png>)|身份互换图标／独立白色线稿|128×128，RGBA|
|[assets/icon_target.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_target.png>)|目标图标／独立白色线稿|128×128，RGBA|
|[assets/icon_warning.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/icon_warning.png>)|警告图标／白色可着色|128×128，RGBA|
|[assets/joystick_base.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/joystick_base.png>)|星盘摇杆底座／半透明|300×300，RGBA|
|[assets/joystick_knob.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/joystick_knob.png>)|摇杆活动柄／独立导出|136×136，RGBA|
|[assets/logo_game.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/logo_game.png>)|品牌 Logo|1509×719，RGBA|
|[assets/loot_pouch.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/loot_pouch.png>)|掉落奖励袋／演练道具|128×144，RGBA|
|[assets/marker_selected.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/marker_selected.png>)|蓝金已选标记|96×96，RGBA|
|[assets/memory_fragment.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/memory_fragment.png>)|记忆碎片／教学任务物品|128×144，RGBA|
|[assets/minimap_frame.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/minimap_frame.png>)|小地图框|250×250，RGBA|
|[assets/panel_celestial.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/panel_celestial.png>)|白金蓝晶面板／角色与弹窗共用|1612×731，RGBA|
|[assets/plaque_normal.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/plaque_normal.png>)|白金信息铭牌／输入与角色卡片|840×217，RGBA|
|[assets/plaque_selected.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/plaque_selected.png>)|白金信息铭牌／选中|840×217，RGBA|
|[assets/scrim_footer.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/scrim_footer.png>)|底部可读性渐变|16×256，RGBA|
|[assets/scrim_modal.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/scrim_modal.png>)|弹窗遮罩／48%|64×64，RGBA|
|[assets/spinner.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/spinner.png>)|等待旋转图标／静态首帧|128×128，RGBA|
|[assets/sprite_female.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/sprite_female.png>)|女角色／局内站姿参考|603×998，RGBA|
|[assets/sprite_male.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/sprite_male.png>)|男角色／局内站姿参考|500×944，RGBA|
|[assets/sprite_sentry.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/sprite_sentry.png>)|巡逻者／教学投影参考|1115×1209，RGBA|
|[assets/sprite_stone.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/sprite_stone.png>)|女角色石化／材质示意|816×1354，RGBA|
|[assets/status_petrified.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/status_petrified.png>)|石化状态徽记|160×160，RGBA|
|[assets/target_ring.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/target_ring.png>)|移动目标／场景投影|300×160，RGBA|
|[assets/threat_edge.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/threat_edge.png>)|危险接近／屏幕边缘标记|184×184，RGBA|
|[assets/tutorial_callout.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/tutorial_callout.png>)|底部单步引导面板|980×194，RGBA|
|[assets/warning_banner.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/assets/warning_banner.png>)|身份／终局预警横幅|730×142，RGBA|
|[docs/tutorial_rules.js](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/docs/tutorial_rules.js>)|纯逻辑规则参考（非运行时权威服务）||
|[docs/ui05_contracts.ts](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/docs/ui05_contracts.ts>)|业务适配接口类型参考（非服务实现）||
|[docs/制作提示词.json](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/docs/制作提示词.json>)|美术制作输入与来源记录||
|[docs/接口与页面样例.json](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/docs/接口与页面样例.json>)|接口与页面样例说明／数据||
|[layout_ui05.json](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/layout_ui05.json>)|页面布局、坐标与点击区域||
|[preview/UI05_01_引导开始.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_01_引导开始.png>)|状态效果图／组件展示：UI05_01_引导开始|1920×1080，RGBA|
|[preview/UI05_02_移动引导.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_02_移动引导.png>)|状态效果图／组件展示：UI05_02_移动引导|1920×1080，RGBA|
|[preview/UI05_03_任务交互.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_03_任务交互.png>)|状态效果图／组件展示：UI05_03_任务交互|1920×1080，RGBA|
|[preview/UI05_04_身份互换预警.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_04_身份互换预警.png>)|状态效果图／组件展示：UI05_04_身份互换预警|1920×1080，RGBA|
|[preview/UI05_05_攻击练习.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_05_攻击练习.png>)|状态效果图／组件展示：UI05_05_攻击练习|1920×1080，RGBA|
|[preview/UI05_06_石化反馈.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_06_石化反馈.png>)|状态效果图／组件展示：UI05_06_石化反馈|1920×1080，RGBA|
|[preview/UI05_07_巡逻者避险.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_07_巡逻者避险.png>)|状态效果图／组件展示：UI05_07_巡逻者避险|1920×1080，RGBA|
|[preview/UI05_08_终局生存演练.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_08_终局生存演练.png>)|状态效果图／组件展示：UI05_08_终局生存演练|1920×1080，RGBA|
|[preview/UI05_09_引导完成.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_09_引导完成.png>)|状态效果图／组件展示：UI05_09_引导完成|1920×1080，RGBA|
|[preview/UI05_10_跳过确认.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_10_跳过确认.png>)|状态效果图／组件展示：UI05_10_跳过确认|1920×1080，RGBA|
|[preview/UI05_11_进度保存失败.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_11_进度保存失败.png>)|状态效果图／组件展示：UI05_11_进度保存失败|1920×1080，RGBA|
|[preview/UI05_12_断线恢复.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_12_断线恢复.png>)|状态效果图／组件展示：UI05_12_断线恢复|1920×1080，RGBA|
|[preview/UI05_13_暂停训练.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_13_暂停训练.png>)|状态效果图／组件展示：UI05_13_暂停训练|1920×1080，RGBA|
|[preview/UI05_14_本步重试.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_14_本步重试.png>)|状态效果图／组件展示：UI05_14_本步重试|1920×1080，RGBA|
|[preview/UI05_15_男角色移动引导.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_15_男角色移动引导.png>)|状态效果图／组件展示：UI05_15_男角色移动引导|1920×1080，RGBA|
|[preview/UI05_16_组件拆分预览.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_16_组件拆分预览.png>)|状态效果图／组件展示：UI05_16_组件拆分预览|1920×3005，RGBA|
|[qa/rule_cases.cjs](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/qa/rule_cases.cjs>)|参考规则测试脚本||
|[qa/功能验收清单.json](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/qa/功能验收清单.json>)|交付时检查记录／工程待验收清单||
|[qa/规则本地校验.json](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/qa/规则本地校验.json>)|交付时检查记录／工程待验收清单||
|[qa/静态资源检查.json](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/qa/静态资源检查.json>)|交付时检查记录／工程待验收清单||
|[qa/验收记录.md](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/qa/验收记录.md>)|交付时检查记录／工程待验收清单||
|[SHA256SUMS.txt](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/SHA256SUMS.txt>)|原交付文件哈希清单||
|[source/action_ring_normal.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/action_ring_normal.svg>)|独立矢量组件／栅格装配SVG||
|[source/action_ring_pressed.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/action_ring_pressed.svg>)|独立矢量组件／栅格装配SVG||
|[source/guide_arrow.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/guide_arrow.svg>)|独立矢量组件／栅格装配SVG||
|[source/health_empty.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/health_empty.svg>)|独立矢量组件／栅格装配SVG||
|[source/health_full.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/health_full.svg>)|独立矢量组件／栅格装配SVG||
|[source/hud_player.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/hud_player.svg>)|独立矢量组件／栅格装配SVG||
|[source/hud_step.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/hud_step.svg>)|独立矢量组件／栅格装配SVG||
|[source/hud_task.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/hud_task.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_attack.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_attack.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_box.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_box.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_exit.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_exit.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_hand.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_hand.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_health.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_health.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_hourglass.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_hourglass.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_move.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_move.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_pause.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_pause.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_shield.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_shield.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_skull.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_skull.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_swap.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_swap.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_target.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/icon_target.svg>)|独立矢量组件／栅格装配SVG||
|[source/joystick_base.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/joystick_base.svg>)|独立矢量组件／栅格装配SVG||
|[source/joystick_knob.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/joystick_knob.svg>)|独立矢量组件／栅格装配SVG||
|[source/loot_pouch.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/loot_pouch.svg>)|独立矢量组件／栅格装配SVG||
|[source/memory_fragment.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/memory_fragment.svg>)|独立矢量组件／栅格装配SVG||
|[source/minimap_frame.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/minimap_frame.svg>)|独立矢量组件／栅格装配SVG||
|[source/raster/background_source.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/raster/background_source.png>)|原始栅格图／人物或动作参考（非骨骼）|1672×941，RGB|
|[source/raster/female_source.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/raster/female_source.png>)|原始栅格图／人物或动作参考（非骨骼）|1024×1536，RGBA|
|[source/raster/male_source.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/raster/male_source.png>)|原始栅格图／人物或动作参考（非骨骼）|1024×1536，RGBA|
|[source/raster/sentry_source.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/raster/sentry_source.png>)|原始栅格图／人物或动作参考（非骨骼）|1254×1254，RGBA|
|[source/raster/stone_source.png](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/raster/stone_source.png>)|原始栅格图／人物或动作参考（非骨骼）|1024×1536，RGBA|
|[source/status_petrified.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/status_petrified.svg>)|独立矢量组件／栅格装配SVG||
|[source/target_ring.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/target_ring.svg>)|独立矢量组件／栅格装配SVG||
|[source/threat_edge.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/threat_edge.svg>)|独立矢量组件／栅格装配SVG||
|[source/tutorial_callout.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/tutorial_callout.svg>)|独立矢量组件／栅格装配SVG||
|[source/UI05_01_引导开始.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_01_引导开始.svg>)|页面装配SVG||
|[source/UI05_02_移动引导.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_02_移动引导.svg>)|页面装配SVG||
|[source/UI05_03_任务交互.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_03_任务交互.svg>)|页面装配SVG||
|[source/UI05_04_身份互换预警.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_04_身份互换预警.svg>)|页面装配SVG||
|[source/UI05_05_攻击练习.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_05_攻击练习.svg>)|页面装配SVG||
|[source/UI05_06_石化反馈.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_06_石化反馈.svg>)|页面装配SVG||
|[source/UI05_07_巡逻者避险.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_07_巡逻者避险.svg>)|页面装配SVG||
|[source/UI05_08_终局生存演练.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_08_终局生存演练.svg>)|页面装配SVG||
|[source/UI05_09_引导完成.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_09_引导完成.svg>)|页面装配SVG||
|[source/UI05_10_跳过确认.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_10_跳过确认.svg>)|页面装配SVG||
|[source/UI05_11_进度保存失败.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_11_进度保存失败.svg>)|页面装配SVG||
|[source/UI05_12_断线恢复.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_12_断线恢复.svg>)|页面装配SVG||
|[source/UI05_13_暂停训练.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_13_暂停训练.svg>)|页面装配SVG||
|[source/UI05_14_本步重试.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_14_本步重试.svg>)|页面装配SVG||
|[source/UI05_15_男角色移动引导.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_15_男角色移动引导.svg>)|页面装配SVG||
|[source/UI05_layout.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/UI05_layout.svg>)|页面装配SVG||
|[source/warning_banner.svg](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/warning_banner.svg>)|独立矢量组件／栅格装配SVG||
|[source/源文件说明.md](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/source/源文件说明.md>)|源文件说明说明／数据||
|[tutorial_config.json](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/tutorial_config.json>)|六步教学配置与正式规则边界||
|[ui05_bindings.json](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/ui05_bindings.json>)|状态、事件与显示字段绑定||
|[UI05_使用说明.md](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/UI05_使用说明.md>)|UI05_使用说明说明／数据||
|[UI05_页面预览.html](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/UI05_页面预览.html>)|静态状态图查看器||

## UI06 游戏大厅

男女大厅、文明长卷、全服进度、排行卡、副本缩略图、装扮／背包／图鉴／排名入口。入口图标不代表对应子模块的完整页面包。

目录：`UI06_Lobby_v1`。Unity元数据：131个。

**全部状态／模板**：`ready`、`ready_male`、`growth`、`unlocked`、`preparing`、`help`、`loading`、`load_failed`、`offline`、`match_check`、`match_failed`、`resume`、`rank_empty`、`stale`、`role_switch`、`growth_published`、`growth_preparing`、`offline_view`、`active_match_ready`、`progress_unavailable`、`rank_failed`、`resume_check`、`training_prepare`、`feature_unavailable`、`help_finished`、`handoff`。

|文件|用途|尺寸／补充|
|---|---|---|
|[asset_manifest.csv](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/asset_manifest.csv>)|素材清单与导入参数||
|[asset_manifest.json](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/asset_manifest.json>)|素材清单与导入参数||
|[assets/badge_mode.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/badge_mode.png>)|人数标签底板／文字独立|170×62，RGBA|
|[assets/bg_lobby_museum.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/bg_lobby_museum.png>)|文明博物馆背景／无人物无UI|1672×941，RGB|
|[assets/btn_compact_normal.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/btn_compact_normal.png>)|翼片确认按钮／常态（无字）|648×166，RGBA|
|[assets/btn_compact_pressed.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/btn_compact_pressed.png>)|翼片确认按钮／按压构图（无字）|648×166，RGBA|
|[assets/btn_icon_disabled.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/btn_icon_disabled.png>)|机芯功能按钮／禁用透明度（无字）|192×192，RGBA|
|[assets/btn_icon_normal.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/btn_icon_normal.png>)|机芯功能按钮／常态（无字）|192×192，RGBA|
|[assets/btn_icon_pressed.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/btn_icon_pressed.png>)|机芯功能按钮／按压构图（无字）|192×192，RGBA|
|[assets/btn_primary_disabled.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/btn_primary_disabled.png>)|星盘主按钮／禁用透明度（无字）|1280×492，RGBA|
|[assets/btn_primary_normal.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/btn_primary_normal.png>)|星盘主按钮／常态（无字）|1280×492，RGBA|
|[assets/btn_primary_pressed.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/btn_primary_pressed.png>)|星盘主按钮／按压构图（无字）|1280×492，RGBA|
|[assets/btn_secondary_normal.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/btn_secondary_normal.png>)|轻翼次按钮／常态（无字）|648×144，RGBA|
|[assets/btn_secondary_pressed.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/btn_secondary_pressed.png>)|轻翼次按钮／按压构图（无字）|648×144，RGBA|
|[assets/card_global.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/card_global.png>)|全服解锁卡／象牙金边|400×340，RGBA|
|[assets/card_rank.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/card_rank.png>)|综合排行卡／象牙金边|400×282，RGBA|
|[assets/era_row.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/era_row.png>)|文明阶段条目／象牙金边|864×108，RGBA|
|[assets/icon_account.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_account.png>)|账号图标／白色可着色|128×128，RGBA|
|[assets/icon_arrow.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_arrow.png>)|前进图标／白色可着色|128×128，RGBA|
|[assets/icon_arrow_right.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_arrow_right.png>)|前往图标／白色线稿|128×128，RGBA|
|[assets/icon_back.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_back.png>)|返回图标／白色可着色|128×128，RGBA|
|[assets/icon_bag.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_bag.png>)|背包图标／白色线稿|128×128，RGBA|
|[assets/icon_book.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_book.png>)|新手引导图标／白色可着色|128×128，RGBA|
|[assets/icon_check.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_check.png>)|完成图标／白色可着色|128×128，RGBA|
|[assets/icon_close.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_close.png>)|关闭图标／白色可着色|128×128，RGBA|
|[assets/icon_globe.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_globe.png>)|全服图标／白色线稿|128×128，RGBA|
|[assets/icon_hanger.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_hanger.png>)|装扮图标／白色可着色|128×128，RGBA|
|[assets/icon_help.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_help.png>)|帮助图标／白色可着色|128×128，RGBA|
|[assets/icon_lock.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_lock.png>)|锁定图标／白色线稿|128×128，RGBA|
|[assets/icon_map.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_map.png>)|副本图标／白色线稿|128×128，RGBA|
|[assets/icon_network.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_network.png>)|网络图标／白色线稿|128×128，RGBA|
|[assets/icon_notice.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_notice.png>)|公告图标／白色可着色|128×128，RGBA|
|[assets/icon_rank.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_rank.png>)|综合排行图标／白色线稿|128×128，RGBA|
|[assets/icon_retry.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_retry.png>)|重试图标／白色可着色|128×128，RGBA|
|[assets/icon_settings.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_settings.png>)|设置图标／白色可着色|128×128，RGBA|
|[assets/icon_shield.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_shield.png>)|存活图标／白色线稿|128×128，RGBA|
|[assets/icon_task.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_task.png>)|任务图标／白色线稿|128×128，RGBA|
|[assets/icon_training.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_training.png>)|新手训练图标／白色线稿|128×128，RGBA|
|[assets/icon_warning.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/icon_warning.png>)|警告图标／白色可着色|128×128，RGBA|
|[assets/logo_game.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/logo_game.png>)|品牌 Logo|1509×719，RGBA|
|[assets/map_frame.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/map_frame.png>)|副本缩略图装饰边框|582×254，RGBA|
|[assets/map_museum_thumb.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/map_museum_thumb.png>)|第32件展品场景缩略图|1132×480，RGB|
|[assets/marker_selected.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/marker_selected.png>)|蓝金已选标记|96×96，RGBA|
|[assets/notice_ribbon.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/notice_ribbon.png>)|提示飘带／文字独立|508×110，RGBA|
|[assets/panel_celestial.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/panel_celestial.png>)|白金蓝晶面板／角色与弹窗共用|1612×731，RGBA|
|[assets/plaque_normal.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/plaque_normal.png>)|白金信息铭牌／输入与角色卡片|840×217，RGBA|
|[assets/plaque_selected.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/plaque_selected.png>)|白金信息铭牌／选中|840×217，RGBA|
|[assets/portrait_female.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/portrait_female.png>)|黄衣白帽女角色／界面站立立绘|1024×1536，RGBA|
|[assets/portrait_male.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/portrait_male.png>)|灰白外套男角色／界面站立立绘|1024×1536，RGBA|
|[assets/portrait_stage.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/portrait_stage.png>)|角色脚底光环与投影／UI装饰|960×228，RGBA|
|[assets/portrait_thumb_female.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/portrait_thumb_female.png>)|女角色头像／立绘局部裁切|192×192，RGBA|
|[assets/portrait_thumb_male.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/portrait_thumb_male.png>)|男角色头像／立绘局部裁切|192×192，RGBA|
|[assets/progress_fill.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/progress_fill.png>)|全服进度填充／水平裁切|322×14，RGBA|
|[assets/progress_track.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/progress_track.png>)|全服进度槽|340×28，RGBA|
|[assets/rank_medal.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/rank_medal.png>)|贡献荣誉章|96×110，RGBA|
|[assets/scrim_footer.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/scrim_footer.png>)|底部可读性渐变|16×256，RGBA|
|[assets/scrim_modal.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/scrim_modal.png>)|弹窗遮罩／48%|64×64，RGBA|
|[assets/spinner.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/assets/spinner.png>)|等待旋转图标／静态首帧|128×128，RGBA|
|[docs/lobby_rules.js](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/docs/lobby_rules.js>)|纯逻辑规则参考（非运行时权威服务）||
|[docs/ui06_contracts.ts](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/docs/ui06_contracts.ts>)|业务适配接口类型参考（非服务实现）||
|[docs/制作提示词.json](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/docs/制作提示词.json>)|美术制作输入与来源记录||
|[docs/接口与页面样例.json](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/docs/接口与页面样例.json>)|接口与页面样例说明／数据||
|[layout_ui06.json](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/layout_ui06.json>)|页面布局、坐标与点击区域||
|[preview/UI06_01_游戏大厅_女.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_01_游戏大厅_女.png>)|状态效果图／组件展示：UI06_01_游戏大厅_女|1920×1080，RGBA|
|[preview/UI06_02_游戏大厅_男.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_02_游戏大厅_男.png>)|状态效果图／组件展示：UI06_02_游戏大厅_男|1920×1080，RGBA|
|[preview/UI06_03_文明长卷.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_03_文明长卷.png>)|状态效果图／组件展示：UI06_03_文明长卷|1920×1080，RGBA|
|[preview/UI06_04_新展区开放.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_04_新展区开放.png>)|状态效果图／组件展示：UI06_04_新展区开放|1920×1080，RGBA|
|[preview/UI06_05_达标待开放.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_05_达标待开放.png>)|状态效果图／组件展示：UI06_05_达标待开放|1920×1080，RGBA|
|[preview/UI06_06_帮助与补练.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_06_帮助与补练.png>)|状态效果图／组件展示：UI06_06_帮助与补练|1920×1080，RGBA|
|[preview/UI06_07_大厅加载.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_07_大厅加载.png>)|状态效果图／组件展示：UI06_07_大厅加载|1920×1080，RGBA|
|[preview/UI06_08_大厅加载失败.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_08_大厅加载失败.png>)|状态效果图／组件展示：UI06_08_大厅加载失败|1920×1080，RGBA|
|[preview/UI06_09_离线资料.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_09_离线资料.png>)|状态效果图／组件展示：UI06_09_离线资料|1920×1080，RGBA|
|[preview/UI06_10_匹配准入检查.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_10_匹配准入检查.png>)|状态效果图／组件展示：UI06_10_匹配准入检查|1920×1080，RGBA|
|[preview/UI06_11_暂不可匹配.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_11_暂不可匹配.png>)|状态效果图／组件展示：UI06_11_暂不可匹配|1920×1080，RGBA|
|[preview/UI06_12_返回未结束对局.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_12_返回未结束对局.png>)|状态效果图／组件展示：UI06_12_返回未结束对局|1920×1080，RGBA|
|[preview/UI06_13_暂无排名.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_13_暂无排名.png>)|状态效果图／组件展示：UI06_13_暂无排名|1920×1080，RGBA|
|[preview/UI06_14_进度待刷新.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_14_进度待刷新.png>)|状态效果图／组件展示：UI06_14_进度待刷新|1920×1080，RGBA|
|[preview/UI06_15_切换角色确认.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_15_切换角色确认.png>)|状态效果图／组件展示：UI06_15_切换角色确认|1920×1080，RGBA|
|[preview/UI06_16_组件拆分预览.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_16_组件拆分预览.png>)|状态效果图／组件展示：UI06_16_组件拆分预览|1920×2817，RGBA|
|[qa/rule_cases.cjs](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/qa/rule_cases.cjs>)|参考规则测试脚本||
|[qa/功能验收清单.json](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/qa/功能验收清单.json>)|交付时检查记录／工程待验收清单||
|[qa/规则本地校验.json](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/qa/规则本地校验.json>)|交付时检查记录／工程待验收清单||
|[qa/静态资源检查.json](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/qa/静态资源检查.json>)|交付时检查记录／工程待验收清单||
|[qa/验收记录.md](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/qa/验收记录.md>)|交付时检查记录／工程待验收清单||
|[SHA256SUMS.txt](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/SHA256SUMS.txt>)|原交付文件哈希清单||
|[source/badge_mode.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/badge_mode.svg>)|独立矢量组件／栅格装配SVG||
|[source/card_global.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/card_global.svg>)|独立矢量组件／栅格装配SVG||
|[source/card_rank.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/card_rank.svg>)|独立矢量组件／栅格装配SVG||
|[source/era_row.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/era_row.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_arrow_right.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/icon_arrow_right.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_bag.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/icon_bag.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_globe.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/icon_globe.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_lock.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/icon_lock.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_map.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/icon_map.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_network.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/icon_network.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_rank.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/icon_rank.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_shield.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/icon_shield.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_task.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/icon_task.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_training.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/icon_training.svg>)|独立矢量组件／栅格装配SVG||
|[source/map_frame.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/map_frame.svg>)|独立矢量组件／栅格装配SVG||
|[source/notice_ribbon.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/notice_ribbon.svg>)|独立矢量组件／栅格装配SVG||
|[source/progress_fill.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/progress_fill.svg>)|独立矢量组件／栅格装配SVG||
|[source/progress_track.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/progress_track.svg>)|独立矢量组件／栅格装配SVG||
|[source/rank_medal.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/rank_medal.svg>)|独立矢量组件／栅格装配SVG||
|[source/raster/background_source.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/raster/background_source.png>)|原始栅格图／人物或动作参考（非骨骼）|1672×941，RGB|
|[source/raster/map_museum_reference.png](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/raster/map_museum_reference.png>)|原始栅格图／人物或动作参考（非骨骼）|1672×941，RGB|
|[source/UI06_01_游戏大厅_女.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_01_游戏大厅_女.svg>)|页面装配SVG||
|[source/UI06_02_游戏大厅_男.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_02_游戏大厅_男.svg>)|页面装配SVG||
|[source/UI06_03_文明长卷.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_03_文明长卷.svg>)|页面装配SVG||
|[source/UI06_04_新展区开放.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_04_新展区开放.svg>)|页面装配SVG||
|[source/UI06_05_达标待开放.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_05_达标待开放.svg>)|页面装配SVG||
|[source/UI06_06_帮助与补练.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_06_帮助与补练.svg>)|页面装配SVG||
|[source/UI06_07_大厅加载.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_07_大厅加载.svg>)|页面装配SVG||
|[source/UI06_08_大厅加载失败.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_08_大厅加载失败.svg>)|页面装配SVG||
|[source/UI06_09_离线资料.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_09_离线资料.svg>)|页面装配SVG||
|[source/UI06_10_匹配准入检查.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_10_匹配准入检查.svg>)|页面装配SVG||
|[source/UI06_11_暂不可匹配.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_11_暂不可匹配.svg>)|页面装配SVG||
|[source/UI06_12_返回未结束对局.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_12_返回未结束对局.svg>)|页面装配SVG||
|[source/UI06_13_暂无排名.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_13_暂无排名.svg>)|页面装配SVG||
|[source/UI06_14_进度待刷新.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_14_进度待刷新.svg>)|页面装配SVG||
|[source/UI06_15_切换角色确认.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_15_切换角色确认.svg>)|页面装配SVG||
|[source/UI06_layout.svg](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/source/UI06_layout.svg>)|页面装配SVG||
|[ui06_bindings.json](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/ui06_bindings.json>)|状态、事件与显示字段绑定||
|[UI06_使用说明.md](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/UI06_使用说明.md>)|UI06_使用说明说明／数据||
|[UI06_页面预览.html](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/UI06_页面预览.html>)|静态状态图查看器||

## UI07 匹配与入场

独立星盘入口、柔光、50席位网格、真人／机器人／空位图标；入队、补位、锁定、加载、同步、取消竞争、恢复和帮助。

目录：`UI07_Match_v1`。Unity元数据：116个。

**全部状态／模板**：`joining`、`queued`、`queued_male`、`filling`、`locked`、`loading`、`syncing`、`cancel_confirm`、`cancelling`、`cancelled`、`cancel_race`、`reconnecting`、`join_unknown`、`load_failed`、`unavailable`、`help`、`cancel_before_join_known`、`asset_verifying`、`asset_mounting`、`queue_expired`、`entry_expired`、`abandon_confirm`、`abandon_pending`、`abandon_too_late`、`recovery_failed`、`handoff`、`returning_lobby`、`settings`。

|文件|用途|尺寸／补充|
|---|---|---|
|[asset_manifest.csv](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/asset_manifest.csv>)|素材清单与导入参数||
|[asset_manifest.json](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/asset_manifest.json>)|素材清单与导入参数||
|[assets/bg_lobby_museum.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/bg_lobby_museum.png>)|文明博物馆背景／无人物无UI|1672×941，RGB|
|[assets/btn_compact_normal.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/btn_compact_normal.png>)|翼片确认按钮／常态（无字）|648×166，RGBA|
|[assets/btn_compact_pressed.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/btn_compact_pressed.png>)|翼片确认按钮／按压构图（无字）|648×166，RGBA|
|[assets/btn_icon_disabled.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/btn_icon_disabled.png>)|机芯功能按钮／禁用透明度（无字）|192×192，RGBA|
|[assets/btn_icon_normal.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/btn_icon_normal.png>)|机芯功能按钮／常态（无字）|192×192，RGBA|
|[assets/btn_icon_pressed.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/btn_icon_pressed.png>)|机芯功能按钮／按压构图（无字）|192×192，RGBA|
|[assets/btn_primary_disabled.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/btn_primary_disabled.png>)|星盘主按钮／禁用透明度（无字）|1280×492，RGBA|
|[assets/btn_primary_normal.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/btn_primary_normal.png>)|星盘主按钮／常态（无字）|1280×492，RGBA|
|[assets/btn_primary_pressed.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/btn_primary_pressed.png>)|星盘主按钮／按压构图（无字）|1280×492，RGBA|
|[assets/btn_secondary_normal.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/btn_secondary_normal.png>)|轻翼次按钮／常态（无字）|648×144，RGBA|
|[assets/btn_secondary_pressed.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/btn_secondary_pressed.png>)|轻翼次按钮／按压构图（无字）|648×144，RGBA|
|[assets/icon_back.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_back.png>)|返回图标／白色可着色|128×128，RGBA|
|[assets/icon_bot.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_bot.png>)|补位机器人图标|128×128，RGBA|
|[assets/icon_check.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_check.png>)|完成图标／白色可着色|128×128，RGBA|
|[assets/icon_clock.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_clock.png>)|等待时间图标|128×128，RGBA|
|[assets/icon_close.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_close.png>)|关闭图标／白色可着色|128×128，RGBA|
|[assets/icon_download.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_download.png>)|场景加载图标|128×128，RGBA|
|[assets/icon_help.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_help.png>)|帮助图标／白色可着色|128×128，RGBA|
|[assets/icon_link.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_link.png>)|连接同步图标|128×128，RGBA|
|[assets/icon_lock.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_lock.png>)|锁定图标／白色线稿|128×128，RGBA|
|[assets/icon_map.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_map.png>)|副本图标／白色线稿|128×128，RGBA|
|[assets/icon_network.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_network.png>)|网络图标／白色线稿|128×128，RGBA|
|[assets/icon_players.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_players.png>)|匹配人数图标|128×128，RGBA|
|[assets/icon_retry.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_retry.png>)|重试图标／白色可着色|128×128，RGBA|
|[assets/icon_settings.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_settings.png>)|设置图标／白色可着色|128×128，RGBA|
|[assets/icon_shield.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_shield.png>)|存活图标／白色线稿|128×128，RGBA|
|[assets/icon_task.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_task.png>)|任务图标／白色线稿|128×128，RGBA|
|[assets/icon_warning.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/icon_warning.png>)|警告图标／白色可着色|128×128，RGBA|
|[assets/logo_game.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/logo_game.png>)|品牌 Logo|1509×719，RGBA|
|[assets/marker_selected.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/marker_selected.png>)|蓝金已选标记|96×96，RGBA|
|[assets/match_portal.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/match_portal.png>)|匹配星盘入口／独立透明插画|1254×1254，RGBA|
|[assets/notice_ribbon.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/notice_ribbon.png>)|提示飘带／文字独立|508×110，RGBA|
|[assets/panel_celestial.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/panel_celestial.png>)|白金蓝晶面板／角色与弹窗共用|1612×731，RGBA|
|[assets/phase_badge.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/phase_badge.png>)|匹配阶段标签／无字|260×74，RGBA|
|[assets/plaque_normal.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/plaque_normal.png>)|白金信息铭牌／输入与角色卡片|840×217，RGBA|
|[assets/portal_glow.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/portal_glow.png>)|星盘内层柔光／可单独关闭|700×700，RGBA|
|[assets/portrait_female.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/portrait_female.png>)|黄衣白帽女角色／界面站立立绘|1024×1536，RGBA|
|[assets/portrait_male.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/portrait_male.png>)|灰白外套男角色／界面站立立绘|1024×1536，RGBA|
|[assets/portrait_stage.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/portrait_stage.png>)|角色脚底光环与投影／UI装饰|960×228，RGBA|
|[assets/progress_fill.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/progress_fill.png>)|全服进度填充／水平裁切|322×14，RGBA|
|[assets/progress_track.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/progress_track.png>)|全服进度槽|340×28，RGBA|
|[assets/scrim_footer.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/scrim_footer.png>)|底部可读性渐变|16×256，RGBA|
|[assets/scrim_modal.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/scrim_modal.png>)|弹窗遮罩／48%|64×64，RGBA|
|[assets/seat_bot.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/seat_bot.png>)|机器人席位／方头双眼|32×32，RGBA|
|[assets/seat_empty.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/seat_empty.png>)|空位／短横|32×32，RGBA|
|[assets/seat_grid_frame.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/seat_grid_frame.png>)|50席位展示底板／10列5行|510×168，RGBA|
|[assets/seat_human.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/seat_human.png>)|真人席位／圆头人形|32×32，RGBA|
|[assets/spinner.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/assets/spinner.png>)|等待旋转图标／静态首帧|128×128，RGBA|
|[docs/match_rules.js](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/docs/match_rules.js>)|纯逻辑规则参考（非运行时权威服务）||
|[docs/ui07_contracts.ts](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/docs/ui07_contracts.ts>)|业务适配接口类型参考（非服务实现）||
|[docs/制作提示词.json](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/docs/制作提示词.json>)|美术制作输入与来源记录||
|[docs/接口与页面样例.json](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/docs/接口与页面样例.json>)|接口与页面样例说明／数据||
|[layout_ui07.json](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/layout_ui07.json>)|页面布局、坐标与点击区域||
|[preview/UI07_01_加入匹配.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_01_加入匹配.png>)|状态效果图／组件展示：UI07_01_加入匹配|1920×1080，RGBA|
|[preview/UI07_02_匹配等待_女.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_02_匹配等待_女.png>)|状态效果图／组件展示：UI07_02_匹配等待_女|1920×1080，RGBA|
|[preview/UI07_03_匹配等待_男.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_03_匹配等待_男.png>)|状态效果图／组件展示：UI07_03_匹配等待_男|1920×1080，RGBA|
|[preview/UI07_04_机器人补位.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_04_机器人补位.png>)|状态效果图／组件展示：UI07_04_机器人补位|1920×1080，RGBA|
|[preview/UI07_05_阵容锁定.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_05_阵容锁定.png>)|状态效果图／组件展示：UI07_05_阵容锁定|1920×1080，RGBA|
|[preview/UI07_06_加载副本.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_06_加载副本.png>)|状态效果图／组件展示：UI07_06_加载副本|1920×1080，RGBA|
|[preview/UI07_07_等待场景同步.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_07_等待场景同步.png>)|状态效果图／组件展示：UI07_07_等待场景同步|1920×1080，RGBA|
|[preview/UI07_08_取消匹配确认.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_08_取消匹配确认.png>)|状态效果图／组件展示：UI07_08_取消匹配确认|1920×1080，RGBA|
|[preview/UI07_09_取消结果确认中.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_09_取消结果确认中.png>)|状态效果图／组件展示：UI07_09_取消结果确认中|1920×1080，RGBA|
|[preview/UI07_10_取消成功.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_10_取消成功.png>)|状态效果图／组件展示：UI07_10_取消成功|1920×1080，RGBA|
|[preview/UI07_11_取消时对局已锁定.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_11_取消时对局已锁定.png>)|状态效果图／组件展示：UI07_11_取消时对局已锁定|1920×1080，RGBA|
|[preview/UI07_12_恢复匹配连接.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_12_恢复匹配连接.png>)|状态效果图／组件展示：UI07_12_恢复匹配连接|1920×1080，RGBA|
|[preview/UI07_13_入队结果待确认.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_13_入队结果待确认.png>)|状态效果图／组件展示：UI07_13_入队结果待确认|1920×1080，RGBA|
|[preview/UI07_14_入场加载失败.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_14_入场加载失败.png>)|状态效果图／组件展示：UI07_14_入场加载失败|1920×1080，RGBA|
|[preview/UI07_15_匹配暂不可用.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_15_匹配暂不可用.png>)|状态效果图／组件展示：UI07_15_匹配暂不可用|1920×1080，RGBA|
|[preview/UI07_16_匹配帮助.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_16_匹配帮助.png>)|状态效果图／组件展示：UI07_16_匹配帮助|1920×1080，RGBA|
|[preview/UI07_17_组件拆分预览.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_17_组件拆分预览.png>)|状态效果图／组件展示：UI07_17_组件拆分预览|1920×2441，RGBA|
|[qa/rule_cases.cjs](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/qa/rule_cases.cjs>)|参考规则测试脚本||
|[qa/功能验收清单.json](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/qa/功能验收清单.json>)|交付时检查记录／工程待验收清单||
|[qa/规则本地校验.json](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/qa/规则本地校验.json>)|交付时检查记录／工程待验收清单||
|[qa/静态资源检查.json](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/qa/静态资源检查.json>)|交付时检查记录／工程待验收清单||
|[qa/验收记录.md](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/qa/验收记录.md>)|交付时检查记录／工程待验收清单||
|[SHA256SUMS.txt](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/SHA256SUMS.txt>)|原交付文件哈希清单||
|[source/icon_bot.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/icon_bot.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_clock.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/icon_clock.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_download.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/icon_download.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_link.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/icon_link.svg>)|独立矢量组件／栅格装配SVG||
|[source/icon_players.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/icon_players.svg>)|独立矢量组件／栅格装配SVG||
|[source/phase_badge.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/phase_badge.svg>)|独立矢量组件／栅格装配SVG||
|[source/portal_glow.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/portal_glow.svg>)|独立矢量组件／栅格装配SVG||
|[source/raster/portal_source.png](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/raster/portal_source.png>)|原始栅格图／人物或动作参考（非骨骼）|1254×1254，RGBA|
|[source/seat_bot.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/seat_bot.svg>)|独立矢量组件／栅格装配SVG||
|[source/seat_empty.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/seat_empty.svg>)|独立矢量组件／栅格装配SVG||
|[source/seat_grid_frame.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/seat_grid_frame.svg>)|独立矢量组件／栅格装配SVG||
|[source/seat_human.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/seat_human.svg>)|独立矢量组件／栅格装配SVG||
|[source/UI07_01_加入匹配.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_01_加入匹配.svg>)|页面装配SVG||
|[source/UI07_02_匹配等待_女.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_02_匹配等待_女.svg>)|页面装配SVG||
|[source/UI07_03_匹配等待_男.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_03_匹配等待_男.svg>)|页面装配SVG||
|[source/UI07_04_机器人补位.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_04_机器人补位.svg>)|页面装配SVG||
|[source/UI07_05_阵容锁定.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_05_阵容锁定.svg>)|页面装配SVG||
|[source/UI07_06_加载副本.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_06_加载副本.svg>)|页面装配SVG||
|[source/UI07_07_等待场景同步.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_07_等待场景同步.svg>)|页面装配SVG||
|[source/UI07_08_取消匹配确认.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_08_取消匹配确认.svg>)|页面装配SVG||
|[source/UI07_09_取消结果确认中.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_09_取消结果确认中.svg>)|页面装配SVG||
|[source/UI07_10_取消成功.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_10_取消成功.svg>)|页面装配SVG||
|[source/UI07_11_取消时对局已锁定.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_11_取消时对局已锁定.svg>)|页面装配SVG||
|[source/UI07_12_恢复匹配连接.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_12_恢复匹配连接.svg>)|页面装配SVG||
|[source/UI07_13_入队结果待确认.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_13_入队结果待确认.svg>)|页面装配SVG||
|[source/UI07_14_入场加载失败.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_14_入场加载失败.svg>)|页面装配SVG||
|[source/UI07_15_匹配暂不可用.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_15_匹配暂不可用.svg>)|页面装配SVG||
|[source/UI07_16_匹配帮助.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_16_匹配帮助.svg>)|页面装配SVG||
|[source/UI07_layout.svg](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/source/UI07_layout.svg>)|页面装配SVG||
|[ui07_bindings.json](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/ui07_bindings.json>)|状态、事件与显示字段绑定||
|[UI07_使用说明.md](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/UI07_使用说明.md>)|UI07_使用说明说明／数据||
|[UI07_页面预览.html](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/UI07_页面预览.html>)|静态状态图查看器||

## 本轮静态核对

JSON解析、SVG XML解析、PNG完整解码：共 706 个文件，异常 0 项。

|原包|SHA匹配|缺失|不一致|
|---|---:|---:|---:|
|UI01_Boot_Update_v1|90|0|0|
|UI02_Login_Consent_v1|76|0|0|
|UI03_Server_Select_v1|105|0|0|
|UI04_Character_v1|105|0|0|
|UI05_Tutorial_v1|144|0|0|
|UI06_Lobby_v1|124|0|0|
|UI07_Match_v1|109|0|0|

以上是本轮重新执行的文件检查；未执行引擎构建、实际联网、手机触控或性能验收。未把原包历史QA结果重新标记为本轮通过。
