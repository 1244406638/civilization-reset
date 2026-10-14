# 功能、UI资源与效果图联合验收基线

2026-10-09。用户要求：开发同时遵守两份文档与UI交付资源，每页对应效果图验收，修正布局和文字歪斜；不能只实现功能。人工审核：待审核。

## 本轮验收条件与边界

- 关联《文明重置_开发流程_v1.1.docx》第4节、第5.1节及《文明重置_逆转玩家_00-26功能开发规格_FD1.0_正式版.docx》FD00—09、FD26。
- 为UI01—UI07每个绑定状态记录原图或复用模板、正式功能模块与视觉验收状态。
- 列出旧UI交付与正式规则冲突，不用原稿演示数据覆盖真实业务。
- 记录文字排版的代码风险及需执行的截图验收；没有实际渲染对比的页面不标通过。
- 本轮交付对照基线，不声称已经修复用户报告的全部页面差异；不修改原始素材或运行代码。

## 来源及适用范围

[开发流程v1.1](../requirements/文明重置_开发流程_v1.1.docx)规定需求、接口、原型、美术接入、联调、验收和构建留痕。原型阶段可以占位，但占位不能作为最终视觉验收。

[FD1.0正式版](../requirements/文明重置_逆转玩家_00-26功能开发规格_FD1.0_正式版.docx)确定玩法、参数与服务器权威。[UI资源清单](../ui-reference/UI资源目录清单.md)及原包说明、layout、bindings、SVG和preview确定美术布局与展示。网络协议唯一源仍是tools/protocols；包内TS为适配参考。

有冲突时保留原稿布局/美术，按FD1.0调整规则及文案，并记录偏差；无法判定的视觉取舍标待确认，不把AI改稿标为用户已批准。

## 已确认的规则冲突与处理

|UI|旧交付|正式文档|对应处理|
|---|---|---|---|
|UI03|选服排队、队列取消等模板|FD04首发不增加登录排队，满服返回列表|保留原卡片风格；旧排队模板归档为首发不适用，不开发第二套排队|
|UI04|昵称2—12、重名错误、多角色模板|FD05昵称2—10 Unicode字符，允许重名，UID区分；世界角色唯一规则|更新计数/提示与分支；重名、多角色模板不按旧语义启用|
|UI05|六步训练和旧计数|FD07三组正式教学|保留移动/交互/预警/HUD等视觉组件，重新映射三组步骤；更新后的画面需要新对照截图|
|UI07|示例20秒补位、5秒入场、30秒窗口|FD09收集5秒、加载上限20秒，全部就绪可提前开局|用服务端时间和真实阶段；不得为复刻示例数字伪造倒计时|
|UI07|旧适配器allocated之后取消/离开约束|FD09 waiting可取消，assigned后走离开加载流程，started后为放弃|区分三种操作及确认文案，按当前正式协议映射|
|UI02|协议排版样例|FD03正式协议版本与同意记录|样例只用于测试，不标正式协议；保留阅读器视觉|
|UI06/07|演示进度、排名、人数与昵称|FD08/09真实聚合和票据|布局对齐，数字来源改为真实服务；未知有明确空态，不伪填示例值|

## 已发现的实现风险（不是已确认的全部根因）

|位置|代码证据|视觉风险及待做检查|
|---|---|---|
|BootPage.cs Build text|按rect创建MiddleCenter文字，没有统一使用普通文本节点的SVG baseline_y；UI04图标标题另用font_size×1.15估算|同一页标题、按钮与正文可能垂直偏移；需逐节点与SVG基线比较|
|BootTextSpacing.cs|对顶点追加字距和剪切；调用由letter_spacing_px/skew_x_degrees决定|原稿允许的按钮斜体须保留，不能全局取消；检查换行、缩放、中心支点及二次斜体|
|tools/import_ui05_layout.py|保存rect/size/center/svg，未独立保存baseline_y/text_center_x|训练文字不能假定已精准还原；需追踪运行排版后补齐元数据|
|LobbyBaselineText.cs|根据首字符字形计算基线；首字符为空白时跳过修正|空白前缀、字体回退、混合数字中文、多行需单独渲染验证|
|MatchView/LobbyView|使用独立baseline文字，并对部分居中文字扩大布局宽度|动态长文、按钮字距/原SVG样式与小屏不能仅靠节点存在检查|
|UI07导入器|SUPPORTED仅8套原图布局，绑定共28状态/模板|不等于只有8态能运行，也不等于28态视觉均通过；动态复用必须逐态截图核对|
|紧凑布局|LobbyView.Compact/MatchView.Compact另行排版|原包无独立紧凑效果稿，需形成重排图供审核；不能标与1920原图像素一致|

## 每页统一验收门槛

1. 在1920×1080参考尺寸，以与原图对应的明确测试状态截图；用同一文案/样例数据做视觉比较，再另跑真实接口验证。测试数据不得泄漏为运行默认值。
2. 逐项比较背景裁切、立绘比例与脚底支点、Logo、九宫格边框、按钮位置、文字基线、对齐、字重、字距、行高和允许的倾斜。正文不继承按钮字效。
3. 原图、当前截图、差异说明必须一一关联。记录分辨率、安全区、字体文件、引擎版本、Git提交、状态、资源哈希；截图留.artifacts，不提交构建产物。
4. 动态字段、正式规则文案与抗锯齿差异单独说明，不能借此忽略面板错位、文字越界、拉伸或点击区错位。无法确认的改稿待用户审核。
5. 再验收窄屏/宽屏、安全区、长昵称、未知值、加载/失败/重试、弹窗遮挡、按钮按下/禁用、页面切换及真实功能。小屏需保持同一素材风格和层次，不只缩小整张画布。
6. 结果分为功能验证、参考尺寸视觉、适配视觉、构建、人工验收五项；任意未完成项明确保留。代码/HTTP测试通过不代替视觉通过。

## 执行顺序

先以UI01校准公共字体、基线、按钮字效和缩放；再检查UI02协议、UI03选服卡片、UI04昵称与人物支点；接着处理UI05三组教学重排、UI06大厅、UI07匹配全状态。每页完成截图对照再收口，不扩大“已完成”范围。与正式规则发生变化的画面制作修订对照，不覆盖原始交付稿。

## 全状态追踪表

以下是原包绑定状态清单，不等于实现/验收结果。原图编号来自绑定preview；复用项需同时替换事件、文案、启用条件。全部标为本轮未复验。首发不适用项按上方冲突表另行裁剪，不能为了凑状态数恢复旧规则。

### UI01 → FD01/02

|绑定状态|效果图／模板|本轮视觉结论|
|---|---|---|
|`ready`|[UI01_01_点击进入](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_01_点击进入.png>)|未复验|
|`checking`|[UI01_04_检查资源](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_04_检查资源.png>)|未复验|
|`downloading`|[UI01_02_热更新下载](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_02_热更新下载.png>)|未复验|
|`verifying`|[UI01_05_资源校验](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_05_资源校验.png>)|未复验|
|`activating`|[UI01_06_准备游戏](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_06_准备游戏.png>)|未复验|
|`offline`|[UI01_03_连接失败](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_03_连接失败.png>)|未复验|
|`maintenance`|[UI01_07_维护提示](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_07_维护提示.png>)|未复验|
|`upgrade_required`|[UI01_08_必要更新](<../../client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/preview/UI01_08_必要更新.png>)|未复验|

### UI02 → FD03

|绑定状态|效果图／模板|本轮视觉结论|
|---|---|---|
|`idle`|[UI02_01_首次登录](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_01_首次登录.png>)|未复验|
|`consented`|[UI02_02_协议已勾选](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_02_协议已勾选.png>)|未复验|
|`consent_required`|[UI02_04_请先勾选协议](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_04_请先勾选协议.png>)|未复验|
|`authenticating`|[UI02_03_正在登录](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_03_正在登录.png>)|未复验|
|`success`|[UI02_08_登录成功](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_08_登录成功.png>)|未复验|
|`login_failed`|[UI02_05_登录失败](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_05_登录失败.png>)|未复验|
|`terms`|[UI02_06_用户协议](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_06_用户协议.png>)|未复验|
|`privacy`|[UI02_07_隐私政策](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_07_隐私政策.png>)|未复验|
|`policy_loading`|[UI02_09_协议加载中](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_09_协议加载中.png>)|未复验|
|`policy_failed`|[UI02_10_协议加载失败](<../../client/Assets/UIReference/UI资源/UI02_Login_Consent_v1/preview/UI02_10_协议加载失败.png>)|未复验|

### UI03 → FD04

|绑定状态|效果图／模板|本轮视觉结论|
|---|---|---|
|`recommended`|[UI03_01_推荐服务器](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_01_推荐服务器.png>)|未复验|
|`recent`|[UI03_02_最近登录](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_02_最近登录.png>)|未复验|
|`all`|[UI03_03_全部服务器](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_03_全部服务器.png>)|未复验|
|`maintenance`|[UI03_04_维护提示](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_04_维护提示.png>)|未复验|
|`queue`|[UI03_05_服务器排队](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_05_服务器排队.png>)|未复验|
|`connecting`|[UI03_06_正在连接](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_06_正在连接.png>)|未复验|
|`connect_failed`|[UI03_07_连接失败](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_07_连接失败.png>)|未复验|
|`list_loading`|[UI03_08_列表加载中](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_08_列表加载中.png>)|未复验|
|`list_failed`|[UI03_09_列表加载失败](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_09_列表加载失败.png>)|未复验|
|`recent_empty`|[UI03_10_暂无最近登录](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_10_暂无最近登录.png>)|未复验|
|`queue_cancel`|[UI03_11_取消排队确认](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_11_取消排队确认.png>)|未复验|
|`not_open`|[UI03_12_尚未开服](<../../client/Assets/UIReference/UI资源/UI03_Server_Select_v1/preview/UI03_12_尚未开服.png>)|未复验|
|`list_empty`|`recent_empty`|未复验|
|`offline`|`maintenance`|未复验|
|`queue_reconnecting`|`queue`|未复验|
|`queue_cancelling`|`queue_cancel`|未复验|
|`queue_expired`|`connect_failed`|未复验|
|`queue_error`|`connect_failed`|未复验|
|`entry_ready`|`connecting`|未复验|
|`cancel_failed`|`queue_cancel`|未复验|

### UI04 → FD05/06

|绑定状态|效果图／模板|本轮视觉结论|
|---|---|---|
|`create_female`|[UI04_01_创建角色_女](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_01_创建角色_女.png>)|未复验|
|`create_male`|[UI04_02_创建角色_男](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_02_创建角色_男.png>)|未复验|
|`name_empty`|[UI04_03_请输入昵称](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_03_请输入昵称.png>)|未复验|
|`name_invalid`|[UI04_04_昵称格式错误](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_04_昵称格式错误.png>)|未复验|
|`name_taken`|[UI04_05_昵称已被使用](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_05_昵称已被使用.png>)|未复验|
|`creating`|[UI04_06_正在创建](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_06_正在创建.png>)|未复验|
|`create_failed`|[UI04_07_创建失败](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_07_创建失败.png>)|未复验|
|`select_role`|[UI04_08_已有角色](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_08_已有角色.png>)|未复验|
|`entering`|[UI04_09_进入游戏中](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_09_进入游戏中.png>)|未复验|
|`enter_failed`|[UI04_10_进入失败](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_10_进入失败.png>)|未复验|
|`leave_confirm`|[UI04_11_返回选服确认](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_11_返回选服确认.png>)|未复验|
|`session_expired`|[UI04_12_选服会话过期](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_12_选服会话过期.png>)|未复验|
|`preview_loading`|[UI04_13_立绘加载中](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_13_立绘加载中.png>)|未复验|
|`preview_failed`|[UI04_14_立绘加载失败](<../../client/Assets/UIReference/UI资源/UI04_Character_v1/preview/UI04_14_立绘加载失败.png>)|未复验|
|`create_empty`|`create_female`|未复验|
|`name_focused`|`create_female`|未复验|
|`name_rejected`|`name_invalid`|未复验|
|`name_length`|`name_invalid`|未复验|
|`context_loading`|`preview_loading`|未复验|
|`context_failed`|`session_expired`|未复验|
|`select_multiple`|`select_role`|未复验|
|`create_resolving`|`creating`|未复验|
|`create_unresolved`|`create_failed`|未复验|
|`created`|`entering`|未复验|
|`enter_resolving`|`entering`|未复验|
|`tutorial_entering`|`entering`|未复验|
|`role_limit`|`create_failed`|未复验|
|`role_missing`|`enter_failed`|未复验|

### UI05 → FD07

|绑定状态|效果图／模板|本轮视觉结论|
|---|---|---|
|`welcome`|[UI05_01_引导开始](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_01_引导开始.png>)|未复验|
|`move`|[UI05_02_移动引导](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_02_移动引导.png>)|未复验|
|`interact`|[UI05_03_任务交互](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_03_任务交互.png>)|未复验|
|`role_warning`|[UI05_04_身份互换预警](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_04_身份互换预警.png>)|未复验|
|`attack`|[UI05_05_攻击练习](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_05_攻击练习.png>)|未复验|
|`stone`|[UI05_06_石化反馈](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_06_石化反馈.png>)|未复验|
|`patrol`|[UI05_07_巡逻者避险](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_07_巡逻者避险.png>)|未复验|
|`final`|[UI05_08_终局生存演练](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_08_终局生存演练.png>)|未复验|
|`complete`|[UI05_09_引导完成](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_09_引导完成.png>)|未复验|
|`skip_confirm`|[UI05_10_跳过确认](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_10_跳过确认.png>)|未复验|
|`save_failed`|[UI05_11_进度保存失败](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_11_进度保存失败.png>)|未复验|
|`reconnecting`|[UI05_12_断线恢复](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_12_断线恢复.png>)|未复验|
|`paused`|[UI05_13_暂停训练](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_13_暂停训练.png>)|未复验|
|`retry_step`|[UI05_14_本步重试](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_14_本步重试.png>)|未复验|
|`move_male`|[UI05_15_男角色移动引导](<../../client/Assets/UIReference/UI资源/UI05_Tutorial_v1/preview/UI05_15_男角色移动引导.png>)|未复验|
|`reverse_warning`|`role_warning`|未复验|
|`saving`|`reconnecting`|未复验|
|`lobby_loading`|`reconnecting`|未复验|
|`lobby_failed`|`save_failed`|未复验|
|`restore_failed`|`save_failed`|未复验|
|`leave_saving`|`reconnecting`|未复验|
|`checkpoint_restored`|`patrol`|未复验|
|`skip_saving`|`reconnecting`|未复验|
|`tutorial_loading`|`reconnecting`|未复验|

### UI06 → FD08

|绑定状态|效果图／模板|本轮视觉结论|
|---|---|---|
|`ready`|[UI06_01_游戏大厅_女](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_01_游戏大厅_女.png>)|未复验|
|`ready_male`|[UI06_02_游戏大厅_男](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_02_游戏大厅_男.png>)|未复验|
|`growth`|[UI06_03_文明长卷](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_03_文明长卷.png>)|未复验|
|`unlocked`|[UI06_04_新展区开放](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_04_新展区开放.png>)|未复验|
|`preparing`|[UI06_05_达标待开放](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_05_达标待开放.png>)|未复验|
|`help`|[UI06_06_帮助与补练](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_06_帮助与补练.png>)|未复验|
|`loading`|[UI06_07_大厅加载](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_07_大厅加载.png>)|未复验|
|`load_failed`|[UI06_08_大厅加载失败](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_08_大厅加载失败.png>)|未复验|
|`offline`|[UI06_09_离线资料](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_09_离线资料.png>)|未复验|
|`match_check`|[UI06_10_匹配准入检查](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_10_匹配准入检查.png>)|未复验|
|`match_failed`|[UI06_11_暂不可匹配](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_11_暂不可匹配.png>)|未复验|
|`resume`|[UI06_12_返回未结束对局](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_12_返回未结束对局.png>)|未复验|
|`rank_empty`|[UI06_13_暂无排名](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_13_暂无排名.png>)|未复验|
|`stale`|[UI06_14_进度待刷新](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_14_进度待刷新.png>)|未复验|
|`role_switch`|[UI06_15_切换角色确认](<../../client/Assets/UIReference/UI资源/UI06_Lobby_v1/preview/UI06_15_切换角色确认.png>)|未复验|
|`growth_published`|`growth`|未复验|
|`growth_preparing`|`growth`|未复验|
|`offline_view`|`ready`|未复验|
|`active_match_ready`|`ready`|未复验|
|`progress_unavailable`|`stale`|未复验|
|`rank_failed`|`rank_empty`|未复验|
|`resume_check`|`match_check`|未复验|
|`training_prepare`|`match_check`|未复验|
|`feature_unavailable`|`match_failed`|未复验|
|`help_finished`|`help`|未复验|
|`handoff`|`match_check`|未复验|

### UI07 → FD09

|绑定状态|效果图／模板|本轮视觉结论|
|---|---|---|
|`joining`|[UI07_01_加入匹配](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_01_加入匹配.png>)|未复验|
|`queued`|[UI07_02_匹配等待_女](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_02_匹配等待_女.png>)|未复验|
|`queued_male`|[UI07_03_匹配等待_男](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_03_匹配等待_男.png>)|未复验|
|`filling`|[UI07_04_机器人补位](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_04_机器人补位.png>)|未复验|
|`locked`|[UI07_05_阵容锁定](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_05_阵容锁定.png>)|未复验|
|`loading`|[UI07_06_加载副本](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_06_加载副本.png>)|未复验|
|`syncing`|[UI07_07_等待场景同步](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_07_等待场景同步.png>)|未复验|
|`cancel_confirm`|[UI07_08_取消匹配确认](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_08_取消匹配确认.png>)|未复验|
|`cancelling`|[UI07_09_取消结果确认中](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_09_取消结果确认中.png>)|未复验|
|`cancelled`|[UI07_10_取消成功](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_10_取消成功.png>)|未复验|
|`cancel_race`|[UI07_11_取消时对局已锁定](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_11_取消时对局已锁定.png>)|未复验|
|`reconnecting`|[UI07_12_恢复匹配连接](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_12_恢复匹配连接.png>)|未复验|
|`join_unknown`|[UI07_13_入队结果待确认](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_13_入队结果待确认.png>)|未复验|
|`load_failed`|[UI07_14_入场加载失败](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_14_入场加载失败.png>)|未复验|
|`unavailable`|[UI07_15_匹配暂不可用](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_15_匹配暂不可用.png>)|未复验|
|`help`|[UI07_16_匹配帮助](<../../client/Assets/UIReference/UI资源/UI07_Match_v1/preview/UI07_16_匹配帮助.png>)|未复验|
|`cancel_before_join_known`|`join_unknown`|未复验|
|`asset_verifying`|`loading`|未复验|
|`asset_mounting`|`loading`|未复验|
|`queue_expired`|`unavailable`|未复验|
|`entry_expired`|`unavailable`|未复验|
|`abandon_confirm`|`cancel_confirm`|未复验|
|`abandon_pending`|`cancelling`|未复验|
|`abandon_too_late`|`cancel_race`|未复验|
|`recovery_failed`|`reconnecting`|未复验|
|`handoff`|`syncing`|未复验|
|`returning_lobby`|`cancelled`|未复验|
|`settings`|`queued`|未复验|

## 本轮记录

重新提取两份DOCX正文并核对相关章节；读取七包绑定，列出全部144种状态/模板。检查上述文字实现路径和导入器；没有执行新引擎截图、叠图或逐像素比较，文字问题仍待修复验证。历史截图和测试不能自动继承为本基线通过。


2026-10-09 首轮实际修正：UI01就绪页17处文字基线、原主按钮倾斜支点已校准，动态/预制体及两个渲染尺寸检查通过；见[记录](UI01-typography-calibration.md)。ready仍不标完全视觉通过：字重与宣传语底板差异待处理；其余状态继续待逐图校准。


2026-10-09 UI01检查/下载/校验/激活/断网/维护/必要更新完成本轮桌面布局校准与八态截图输出；对照查看下载、断网及小屏，未标全部人工视觉通过。维护公告改为显示已收到说明，不重试启动。[详细范围与剩余差异](UI01-update-dialog-calibration.md)。


2026-10-09 UI01继续校准：宣传语常规字重按交付PNG适配，渐变按SVG原矩形和透明度；入口独立文字反馈已补。八态/两路径两尺寸/十状态五尺寸/15HTTP回归通过。详见UI01-brand-calibration.md；不等同整页人工验收，紧凑尺寸视觉精修及平台接入仍待完成。


2026-10-09 UI01辅助入口收尾：设置接入已有减少动态能力（仅本次启动）；公告/正式协议缺失明确提示；复用原面板与次按钮，正文可滚动、支持安全区、阻断重复打开及底层入口；帮助页补设置/公告/协议/隐私四入口，紧凑布局同样可达。 隔离团结2022.3.62t16：四辅助入口×三尺寸、八态参考、文字两路径两尺寸、十状态五尺寸、15真实本地HTTP场景全部通过。AI查看最终390设置及此前640公告截图，修复过程中发现并修正安全区换算越界、按钮图层高度归零及美术中心点偏移；最终日志ui01-utility-complete.log无Exception或C#错误。 未执行客户端/微信构建、部署、真机、人工审核或正式发布。正式协议文本/版本、正式公告接口与内容、平台更新器、签名发布配置及资源消费链路仍待接入；UI01不能标为正式热更新全链路完成。紧凑布局无批准原图，属于适配方案待人工审核。 当前核对表见UI01-utility-completion.md。


2026-10-09 UI02收尾：动态/已有预制体共用桌面单行基线校准，状态提示居中、实际字体替代合成粗体；阅读器恢复原参考面板偏移、标题/说明/按钮基线，保持按钮比例、补关闭按钮和网络图标，加载/失败居中展示；短错误不显示多余滚动条，小屏返回字号恢复18，滚动条视觉12/点击区44。登录设置可减少旋转动效，公告为空态，帮助可返回，均不伪造正式资料。SVG粗体与交付PNG表现差异按PNG常规字重适配，人工确认待审核。 最终隔离团结2022.3.62t16通过：10状态×3尺寸、4阅读态×4尺寸、生命周期回归；7个实际本地HTTP场景（冲突、断连、超时、暂停、成功中断、关闭协议后迟到响应、成功单次导航），无激活层级错误或C#错误。最终日志ui02-closure-final.log。AI对照查看原登录失败/协议失败图以及实际桌面错误、正文、协议失败与竖屏正文；保留引擎字体栅格化、开发测试文案及紧凑重排差异，不宣称像素一致。 未执行客户端/微信构建、真机触控/平台授权、部署或人工验收；正式协议正文/版本、正式公告、平台身份交换与跨启动安全凭证存储仍未完成。当前开发版UI02交互可进入下一页联调，不等于正式发布验收。人工修改未发生，人工审核待审核。


2026-10-09 UI03布局收尾：紧凑工具栏、标签、进入及桌面刷新复用原主次按钮且保持比例，背景保留原插画；修复推荐/最近有数据时的错误空态覆盖；缺世界字段不添加前导空格，避免跳过基线校准；滚动条视觉12但触点44；UI03信息窗返回按钮保持比例。AI查看640横屏、390竖屏，卡片状态文字恢复同一基线。 隔离团结2022.3.62t16：8状态×4尺寸及13实际本地HTTP场景通过，含推荐/最近非空切换、1000卡片虚拟列表、拖拽/键盘导航、长文字边界、维护/删除/过期/暂停/返回/准入拒绝及单次UI04路由。最终日志ui03-layout-final.log无Exception或C#错误。 未执行客户端/微信构建、云端部署、真机触控或人工验收。原稿旧登录排队不符合FD04，不实现；正式多服务器目录及跨环境验收不由测试列表替代。紧凑布局无独立批准效果图，视觉方案与桌面完整逐像素校准不标为人工通过。人工修改未发生，人工审核待审核。


2026-10-09 UI03模块复核：补齐紧凑布局设置/公告入口，五个入口均保留44高触点并复用原圆形按钮；修正桌面标题、说明、账号、页脚、已选摘要及标签基线。新增小屏设置/公告/帮助可达、模态阻断、返回保留选择测试。隔离团结2022.3.62t16完成8状态×4尺寸及13实际本地HTTP场景，全部通过，无C#编译错误或异常。AI查看1920桌面、390竖屏、640横屏截图；首次发现顶部长条按钮过扁后修正并重跑。未构建客户端/微信包、未部署、未真机或人工验收；人工修改未发生，人工审核待审核。 详见docs/tasks/UI03-module-completion.md及ui03-module-completion-evidence.json。


2026-10-09 UI03/UI04校准：UI03失败页恢复网络图标、提示及白色重试文案，缺世界字段不留摘要分隔符；UI04紧凑表单复用原按钮、保留露台背景，修正图片中心与文字中心不同的问题。补后台/停用动作与创建/进入/加载请求守卫，缺角色上下文或不可创建时禁止外观/随机名操作。隔离团结UI04恢复回归及8状态×3尺寸、UI03 8状态×4尺寸和13个本地HTTP场景全部通过；最终日志ui03-ui04-final.log无C#错误或异常。AI查看UI03异常、空态、加载、维护/帮助及UI04创建/已有角色/返回确认截图，对照原UI03失败/维护稿；未将部分对照称为全状态逐像素验收。无协议变化或新增依赖，未部署、构建或真机测试，人工修改未发生，人工审核待审核。


2026-10-09 UI04输入与辅助入口：桌面铭牌普通/聚焦/错误状态、小屏对应颜色反馈；昵称完成输入校验且孤立代理项不会在Normalize处抛异常，修改清旧错误，沿用FD05的2–10字规则。设置/公告/帮助改为独立只读弹窗并接入小屏，关闭保留草稿和业务提示；设置说明当前无可调项，公告不伪造正式内容。同步本地立绘缺失保留外观ID，显示占位/重试并阻止新创建，不冒充远程下载或异步资源加载完成。11状态×3尺寸、原角色恢复回归及UI03 8状态×4尺寸/13 HTTP场景通过，AI检查错误/帮助/立绘缺失390竖屏截图。首次测试变量名冲突、第二次测试引用重建前控件导致失败，修复后最终ui04-input-utilities-accepted.log通过且无C#错误或异常。未执行构建、部署、真机IME或人工验收。人工修改未发生，人工审核待审核。


2026-10-09 UI04桌面校准：按原布局基线校准文字与外观标签，恢复左/右对齐，取消不匹配原PNG的合成粗体，补已有角色页当前装扮/新手引导图标与实时值，角色头像跟随外观，修正返回确认/立绘重试按钮文字对比度。修复旧恢复测试被批处理Screen尺寸误导而渲染紧凑页的问题，旧截图不能视作桌面验收。新增11桌面状态截图与断言；11×3紧凑、角色恢复及UI03 8×4/13 HTTP回归通过。AI查看创建、已有角色、返回确认、昵称错误、立绘失败截图并对照原已有角色稿；最终ui04-desktop-final.log无C#错误或异常。未执行客户端构建、完整真人流程、真机或人工审核，人工修改未发生，人工审核待审核。


2026-10-09 Windows开发客户端：增加显式CR_DESKTOP_LOCAL_TEST+Windows DEVELOPMENT_BUILD限定的测试登录/回环地址入口，普通发布与微信条件不变。隔离团结2022.3.62t16 Mono真实构建成功、0错误；实际player发现JSON空profile被默认实例化后误拒新角色，修正为仅接受完全空档案，保留孤立标识/已有角色一致性拒绝。新存档启动→协议→登录→选服→创建→教学跳过→大厅通过；重启已有角色恢复大厅通过。角色恢复回归及空档案/孤立档案测试通过；只读检查两份独立SQLite均只有一个角色、FD07状态skipped。首次角色加载失败、随后验收脚本等待隐藏教学入口超时均保留日志，修正后重跑。隐藏窗口截图黑屏，不计视觉验收；未执行人工点击验收、正式发布构建、微信真机或300秒比赛全链路。独立服务已停止，未部署或改用户8787服务。人工修改未发生，人工审核待审核。


2026-10-09 UI03设置白块修复：用户截图显示右侧操作白块和短文滚动条。PolicyReader在缺PolicyRetry时复用UI03 ListRetry蓝色紧凑按钮，PreserveButton保留源颜色，防止无图时退成白色；打开/配置弹窗显式刷新布局，解决同尺寸长短文切换滚动范围残留。增加按钮素材/透明度、短文无滚动条和长文切回短文回归，以及4尺寸设置截图。隔离团结UI02阅读器4×4与生命周期、UI04桌面11/紧凑11×3及恢复、UI03 8×4和13 HTTP场景通过，无C#编译错误或异常。AI查看1920桌面及390竖屏截图。首次复用主进入按钮缩得过小，改紧凑原资源后重测通过。当前用户项目桌面捕获两次超时（FrameArrived/window capture timed out），没有执行无画面点击，不能宣称真人操作验收或全功能完善。未重新构建Windows/微信包、部署或验收完整比赛。人工修改未发生，人工审核待审核。


2026-10-09 UI05教学弹窗校准：导入器保留原baseline_y/text_center_x并重新生成15态目录；TrainingVisuals按原基线/中心定位，复用普通字重字体与原稿正文颜色，取消合成粗体。紧凑重排关闭桌面基线，返回桌面重建。增加桌面基线、普通字重、小屏基线隔离断言及欢迎/完成/跳过/重试小屏截图。TrainingStatesRender最终通过15态渲染、输入确认、保存轮询/超时、坏快照/日志拒绝、后台恢复及FD07回血/采集/提交/地图竞争测试；生成元数据与全部原节点一致。AI查看欢迎原稿和当前桌面/640小屏、跳过与保存待确认图，首轮粗体差异后改普通字体重测。正文按FD07三组规则替换，背景地图/HUD仍与旧效果图不同，未宣称全UI05视觉或教学实机全程验收。未构建、部署、微信或人工验收；人工修改未发生，人工审核待审核。下一块继续UI05 HUD、阶段提示及地图对照。


2026-10-09 UI05 HUD/三组提示：用户确认上一轮Windows选服布局正常，未据此标创建角色全程通过。阶段、生命、任务、引导、动作和身份文字使用原UI05基线与既有普通字体。G03提示优先检查complete/submitted，不因非collect/submit阶段就默认声称已提交；已完成不再提示继续存活。增加已提交/未提交/完成断言与桌面/640小屏截图。TrainingStatesRender 15状态渲染、FD07回血/采集/提交/地图竞争、输入阻断、保存恢复及坏快照/日志拒绝回归通过；AI查看桌面移动与小屏已提交生存截图，无C#错误或异常。没有构建/部署/真机或人工验收；地图仍开发关卡，动画与完整实时教学仍待核对。人工修改未发生，人工审核待审核。


2026-10-09 UI05地图核对：大地图保持开发世界2400×1600比例，两个障碍与server/local/app.py一致；每帧按最新权威坐标更新玩家/目标，提交或完成隐藏旧目标；尺寸变化重排，Esc关闭地图使用既有暂停确认/resume流程。隔离15态及输入/保存/FD07交互回归通过，新增地图比例、坐标更新、提交后隐藏目标断言与桌面/640截图，保留快开快关等待暂停确认测试。AI查看640地图渲染，原始日志ui05-map-final.log无C#错误/异常。地图仍为开发示意，未替换正式美术/导航，未完成真机、真实键盘Esc、整段实时教学或构建验收；无部署。人工修改未发生，人工审核待审核。


2026-10-09 Windows教学地图专项：新增隔离RunTrainingValidation构建入口，8790服务/独立SQLite、TrainingFlowQA存储和独立输出，不覆盖用户手工创建包。团结Windows开发构建Succeeded errors=0；实际player真实HTTP通过启动/登录/选服/创建/进入教学、地图暂停确认、640窗口比例与输入阻断、关闭恢复、快速开关恢复、跳过保存进入大厅。原始desktop-training-build.log和desktop-training-player.log留.artifacts；专项服务已停止，用户8789环境未改。首条合并写入/启动命令被策略拒绝且未执行，改补丁写入与单独构建后成功。没有真人完整教学、行走手感、300秒比赛或微信验收，不宣称隐藏窗口视觉通过。人工修改未发生，人工审核待审核。

2026-10-09 UI05完整Windows教学：DesktopEntrySmoke新增--cr-full-training与--cr-completed-restore。真实构建包以摇杆指针事件及页面回调走完G01地图/移动/公共节点、G02身份预警/攻击/石化/回血/巡逻避险、G03采集/提交/60秒存活，finished保存进入大厅。独立8790、新SQLite、TrainingFlowQA产品；未修改用户8789环境、服务器规则或时钟。最初三次避敌路线失败（一次存活阶段、两次提交前被追猎者淘汰），保留失败日志；调整自动测试路线后第四次完整通过。最终团结构建Succeeded errors=0，实包完整教学和服务/客户端重启恢复均PASS；SQLite只读核对单角色G03/completed/revision=4。关键TrainingPage/Groups/Compact/TrainingMotion/Joystick源文件与QA副本哈希一致。测试服务已停止。没有人工视觉/手感、300秒比赛、微信真机验收；人工修改未发生，人工审核待审核。

2026-10-09 UI05实包检查点：新增--cr-checkpoint-smoke和--cr-checkpoint-restore。团结构建Succeeded errors=0；实际Windows包正常计时完成G01、推进G02至攻击阶段，暂停保存返回大厅，确认in_progress，再次训练恢复G02/step3/paused/alive/health3。退出客户端并重启独立8790服务后，实际包恢复同组起点PASS。SQLite只读核对单角色G02/in_progress/revision2，未误记completed或skipped。未修改运行时玩法、协议、用户8789环境，测试服务已停止。本轮仅补自动验收工具；网络丢包及响应丢失实包验收、人工视觉手感、微信真机仍未执行。人工修改未发生，人工审核待审核。

2026-10-09 UI05网络故障实包：新增隔离tutorial_network_fault_server.py与--cr-network-smoke。团结Windows构建Succeeded errors=0；真实HTTP第5次训练操作响应断连后，客户端offline、摇杆/交互禁用、显示位置和序号停止，点击恢复检查点恢复G01暂停状态。服务器checkpoint已提交后丢弃保存响应，前两次status响应也断连；客户端保留日志并锁定输入，第3次状态查询恢复大厅并清除日志。故障计数action_dropped=1/save_requests=1/save_dropped=1/status_requests=3/status_dropped=2；SQLite只读确认一条training-save、G01/in_progress，未误完成。独立8790/新数据库，测试服务已停止；无运行时或协议变更，用户8789环境不变。该测试是确定性连接/响应故障注入，不等于真实无线网络或长时断网、微信真机与人工视觉手感验收。人工修改未发生，人工审核待审核。

2026-10-09 UI05待确认保存跨进程：故障工具新增--hold-status，仅由隔离目录release-status文件恢复查询；Windows测试新增--cr-pending-save/--cr-pending-restore。保存响应丢失后退出，确认磁盘日志保留。首次恢复脚本只等自动重试，因日志超过30秒而超时；第二次错误按按钮子文本定位（实际文本为兄弟节点），停止后改用ModalPrimary按钮事件。最终团结构建Succeeded errors=0，真实包重开后在查询失败时保留日志，通过可见主按钮查询，通道恢复后进入大厅并清除日志PASS。总计open_requests=2（均重启前）、save_requests=1、status_requests=19/status_dropped=18；SQLite一条training-save且in_progress，未新建运行或重复保存。初次失败日志保留，不算通过。无运行时代码/协议改动，独立8790服务已停止、用户环境不变。此为自动功能验收，真实弱网、微信、人工视觉手感未执行；人工修改未发生，人工审核待审核。

2026-10-09 UI07 Windows开发包接入：原大厅开发匹配入口及RoomPreviewPage WebSocket连接/接收/移动和动作发送/清理从仅编辑器扩展为UNITY_EDITOR或Windows Development+CR_DESKTOP_LOCAL_TEST，仍由服务端room_preview_available准入；普通发布/微信未开放。沿用原UI07、权威协议和已有地图。独立8790、新SQLite、Node24.16.0/ws8.22.0；团结构建Succeeded errors=0，实际包创建角色并跳过教学后进入大厅，真实waiting显示UI07、取消回大厅、再次申请、有效started及地图玩法快照交接、7秒心跳/新快照持续、确认放弃返回大厅全部通过。首次测试脚本误写MatchEvent导致反射异常，修正为MatchingEvent后重建并使用全新存档通过，失败日志保留。服务器与房间子进程已停止，未改用户8789手工环境。未验收300秒完整实包比赛、动作手感、Boss/机器人AI、微信、正式发布或人工视觉；未部署。人工修改未发生，人工审核待审核。

2026-10-09 UI06开发账本接入：GET /v1/lobby新增可选development_summary，只读本人测试余额、已解锁图鉴ID和最近20条持久结果；pending不显示拟发奖励为到账，读取失败局部不可用。旧正式wallet等字段不变，老客户端兼容。大厅角色资料显示测试币并新增查看测试结算入口，复用UI06弹窗逐条浏览；图鉴显示已解锁ID及正文资源待接提示，不编造故事。角色资料UID/余额原间距过紧，截图复核后上移身份块20px。60项Python测试通过（账本只读/本人隔离/pending与committed/失败不阻断大厅），团结桌面24态x2、小屏13态x2通过；AI检查640角色/结算及1920角色图。Windows构建Succeeded errors=0，真实HTTP大厅摘要及角色/结算/图鉴页面打开通过；实包使用新存档空账本，非零奖励由真实API测试与渲染fixture覆盖，未声称实包整局获奖。独立8790服务已停止，无生产部署或用户数据修改。正式钱包/通知/地图目录/装扮背包/图鉴正文、UI05正式地图动画和全状态人工视觉验收仍未完成。人工修改未发生，人工审核待审核。


2026-10-09 UI06开发结算通知：按FD1.0第24章新增GET /v1/notifications和POST /v1/notifications/{id}/read，读取既有开发结算outbox，独立已读表支持本人隔离、幂等、持久化与失败回滚；读取/已读不再发奖。大厅消息入口接真实HTTP、分页/未读/空态/错误重试，异步离页不重开弹窗。新增大厅可选development_notifications，原正式通知字段保持不可用。62项Python测试通过；团结桌面29态x2、小屏18态x2通过；AI检查桌面未读及640错误态截图。Windows构建Succeeded errors=0，实际包真实HTTP通知打开/关闭/重开通过（新账号空列表；非空与已读由API和渲染fixture覆盖，未声称实包整局入账）。无生产部署；微信真机、非空通知实包点击、人工视觉及代码审核未执行。正式公告/其他通知事件源、地图目录、装扮背包、图鉴正文和UI05正式动画仍未完成。人工修改未发生，人工审核待审核。


2026-10-09 UI06公告功能接入：按FD24实现公告配置读取、时间/构建筛选、优先级与20条分页、账号/版本独立已读及幂等；新版本重新未读，过期不阻断操作，配置错误局部失败。大厅公告与结算通知分开，支持正文分页、空态和重试，纯文本不执行脚本。Windows首轮实际测试发现ServiceEndpoint拒绝查询参数导致公告请求未发出，同时影响此前通知分页；已限定公告/通知路由及cursor/client_build参数修复，补URL校验回归，保留初次失败日志。最终桌面35态x2、小屏24态x2通过；AI检查桌面正文/入口及640正文。Windows构建Succeeded errors=0，真实HTTP非空公告未读→已读→关闭重开保持已读通过，结算通知空态回归通过。服务端86项中83通过、3项房间桥首次因Node环境跳过，指定既有Node后3项补跑全部通过；部署工具5项通过（首次测试期望未包含新增检查，已更新后通过）。部署白名单/备份/回滚/本地及远端测试步骤已纳入公告模块，但未执行远端部署。隔离8790服务已停止，未修改用户服务或数据。运营文案未提供，默认不伪造公告；地图目录、装扮背包、图鉴正文、UI05正式动画及人工/微信验收仍待推进，不能标UI05/UI06全部完成。人工修改未发生，人工审核待审核。


2026-10-09 UI06开发地图详情：扩展generate_map.py从既有map-movement-v1.json生成Python地图摘要，与原TS/RoomMap同源；大厅可选development_map显示M001的72×54格、12房间、17通道和房间桥存活状态，不暴露角色/藏匿坐标，不改变正式maps_available等字段。MapInfoRequested改为地图详情而非图鉴，支持刷新大厅；本地RoomMap的ID/版本/尺寸/房间与通道数不符时在开发匹配申请前拦截，离线/重复申请也先检查。最终准入仍以原服务端为准。52项API与5项部署工具测试通过；生成一致性检查通过；团结桌面39态x2、小屏28态x2通过，AI检查桌面详情和640版本异常截图。Windows隔离构建Succeeded errors=0，实际HTTP地图摘要与本地资源一致、详情打开、注入版本不符后匹配被阻止均PASS。部署白名单/备份/回滚补入生成模块，未远端部署；独立8790服务已停止。无引擎/依赖升级，无新地图或美术。正式多地图目录/关卡美术、装扮背包、图鉴正文、UI05动作和人工/微信验收仍待推进；不标UI05/UI06整体完成。人工修改未发生，人工审核待审核。


2026-10-09 UI06初始外观权益接入：按FD21/FD05新增GET/PUT /v1/profile/appearance，Bearer限定development-main唯一角色，投影已有local-initial权益和head/outfit/back槽位。旧角色只读不迁移，首次显式保存规范槽位与版本；版本冲突/未拥有外观/越权字段拒绝，存储失败内存回滚，重复相同保存不递增版本或发新权益。大厅角色装扮入口可读取/保存当前初始旅装，背包入口明确仅为外观权益，不含对局临时物品；不改基础男女外观。53项API通过，含失败回滚及服务重启恢复；首轮新测试误置于无login辅助方法的类，移至正确测试类后通过。桌面旧库存占位断言与新权益入口冲突，更新为真实权益缺失保护断言；最终桌面44态x2及小屏33态x2通过。AI查看桌面初始装扮与640权益页。首轮Windows读取超时，定位空槽位JSON null在引擎中反序列化为空字符串，修正兼容校验并加真实JSON回归；PUT仍明确发送null。最终Windows构建Succeeded errors=0，实际HTTP读取/PUT保存/权益重新读取PASS。独立8790服务已停止，未修改用户数据或部署远端。仅初始旅装，其他服装目录、三槽位分层素材/骨架动作、商店价格/购买、正式对局库存/图鉴正文仍未完成，不能称完整换装或UI05/UI06验收完成。人工修改未发生，人工审核待审核。


2026-10-09 UI06图鉴目录接入：将FD22已明确的C001–C006名称/文化类别/阶段归档至tools/protocols/codex-catalog-v1.json，由generate_codex.py生成Python目录。新增本人GET /v1/profile/codex及类别筛选，关联已有development_codex，仅投影开发解锁，不读写正式奖励；内容接口只返回元数据与未发布标志，未知条目404，未发布阅读确认409且不写英灵/已读。大厅图鉴从裸ID改为完整六条目录逐条浏览，C006明确文学与后世文化意象；故事卡/视频/来源缺失有明确提示，无杜撰正文。54项API测试通过（账号隔离、筛选、无副作用、未发布ack拒绝及故障），5项部署工具测试与生成一致性检查通过。团结桌面48态x2、小屏37态x2通过；AI查看桌面/640的C006文化标签。Windows构建Succeeded errors=0，实际HTTP六条目录、逐条翻至C006及类别显示PASS；实包新账号未解锁，已解锁由API fixture和渲染覆盖，不声称实包完成比赛解锁。部署白名单/备份/回滚加入生成目录模块，未远端部署；独立8790服务已停止。正文/四卡/视频/来源授权、英灵与剧情回看、正式图鉴解锁仍未完成，不标FD22或UI05/UI06整体完成。无新依赖或引擎升级。人工修改未发生，人工审核待审核。


2026-10-09 UI06账号与退出：按FD1.0第24章和auth-session-v1复用已有会话接口，设置新增账号入口、UID/服务器、二次确认退出、处理中防重复、失败重试；保留训练入口。退出先停止大厅请求和轮询，成功返回登录并清除运行期身份，不删除角色。4项现有认证API回归通过；团结桌面52态×2比例、紧凑41态×2尺寸通过；Windows开发包构建Succeeded/0错误，实际程序经真实HTTP创建角色进入大厅、确认退出、回到登录并验证旧令牌401。AI查看桌面账号、小屏设置和退出处理中截图；人工审核待审核。失败提示与取消为视图自动化验证，未执行真实断网注销故障注入。未部署远端、未验证微信真机；音量/画质/正式平台设置仍未完成。


2026-10-10 UI05阶段指引与复验：对照FD07、tutorial-v1及UI05原素材/效果图，补公共节点、攻击、回血、避险、采集、提交的目标光圈/标签/箭头及大小地图；地图查看前、已提交、淘汰和完成不保留旧目标。血包逐帧位置使用权威target，小屏目标/敌人名称至少16逻辑像素，折叠玩家名与重复石化文字；靠近目标时标签移到脚下，攻击不重复叠敌人标签。未改服务器规则、计时或碰撞。
55项API回归通过；隔离团结TrainingStatesRender的15态、三组扩展、输入/移动确认/地图/保存恢复回归通过；AI查看原效果图、桌面提交和640回血图。新增小屏布局首次出现无快照空引用，已修复并保留失败日志，最终渲染无该异常。Windows构建Succeeded/0错误，真实HTTP完整G01地图移动节点、G02双向预警攻击石化回血避险、G03采集提交60秒生存及保存大厅通过；未加速服务器时钟或跳过。完整流程后仅调整标签避让，最终重新渲染、构建并执行重启恢复检查（结果见证据摘要）。未部署远端，未操作用户既有服务或数据。骨骼动作/换装素材、正式美术碰撞导航和人工手感/微信触控仍未完成；不能标整个UI05已验收。人工审核待审核。


2026-10-10 UI05现有资源补齐：按UI05第9节与32项QA，局部地图改为围绕角色的等比区域并限制世界边界，大小地图复用现有训练背景、叠加真实两处障碍和本人/当前目标，取消将全世界压扁在小方框中。摇杆增加取消事件归零/释放pointer，多指不抢占。未修改服务器几何、判定、计时，不将美术背景当作导航数据。TrainingStatesRender局部区域/投影/摇杆事件及15态和扩展回归PASS，AI复看桌面局部图、640展开图；55项API回归通过。Windows构建Succeeded/0错误，实包完整三组、真实60秒存活、保存大厅PASS；另补身份预警中跳过确认暂停1秒、取消恢复原计时PASS。独立故障服务在保存后两次大厅503、第三次成功，计数open=1/save=1/lobby=3，无重开训练/重复保存。
原始32项检查映射见UI05-document-checklist.md，未覆写资源包原QA。客户端/服务重启恢复结果见证据。无远端部署，未触及用户既有服务或存档。仍未完整符合：骨骼动作/换装/姿态冻结、正式地图碰撞导航、真实设备及人工视觉手感；公开比赛暂停边界、通用导航消费去重仍需专项。人工修改未发生，人工审核待审核，不标UI05整体完全符合。


2026-10-10 UI05工程一致性收口：现有训练几何纳入tools/protocols/tutorial-geometry-v1.json，生成服务器与客户端定义，预测/碰撞/场景/大小地图统一消费；逐点验证与原几何相同，不改变通路和训练规则。障碍补充半透明阻挡范围，保留背景可见。训练返回大厅增加单次消费保护，实包重复回调验证不重载大厅。3项生成/等价测试、55项API、5项部署工具测试通过；团结引擎15态和扩展移动/保存/地图检查通过，AI复看最终移动画面。Windows完整三组、真实60秒存活、保存大厅和重复返回通过；随后仅降低障碍覆盖透明度，最终重渲染、构建Succeeded/0错误，重启服务及最终客户端恢复completed大厅通过。原始日志保留.artifacts/ui05-engine-*，摘要见docs/releases/ui05-engine-completion-evidence.json。未部署远端，未构建微信。正式关卡导航/遮挡、骨骼动作/服装分层及真机人工手感仍未完成，不标UI05整体完全符合。人工修改未发生，人工审核待审核。


2026-10-10 UI07取消恢复：MatchCancelJournal先落盘原票据取消意图，服务地址/服/角色隔离，不含认证或房间令牌；网络未知保留，坏记录/版本/作用域错误拒绝，写入失败不发送取消。页面/进程恢复先查原票据，只有waiting才取消；分配竞争恢复活动，404且无活动明确结束，不自动重排。已观察过的匹配在查询为空时不会重新创建。大厅返回守卫在每次训练/匹配入口重置，避免上轮已返回阻塞下轮。
最终引擎日志ui07-cancel-render-accepted.log：记录重载、不可变票据、角色/地址隔离、损坏/缺版本/未来版本、存储失败及UI07 9态×2尺寸通过。真实HTTP/WebSocket 45项通过（含页面销毁重建恢复取消及已开局取消竞争）；此后仅强化记录缺版本拒绝和禁止覆盖已有记录，最终引擎与实包再次验证。Windows最终构建Succeeded errors=0；实包保存取消意图后退出（未发送DELETE），重启服务及客户端，旧票据404/current空时不重排、清理记录返回；再次匹配取消、再匹配started交接、7秒心跳、确认放弃返回全部通过。初次引擎新文件导入曾出现短暂CS0246，随后完整重跑无该错误，原始日志保留。
本轮复用原UI07资源，无视觉结构改版，不把9态测试说成完整28态验收；未部署远端、未微信构建或真机/人工验收。正式入队operation_id收据、准入/navigation_id、席位revision及完整状态覆盖仍未完成。本记录仅完成原票据取消恢复，不标整个UI07或项目完成。人工修改未发生，人工审核待审核。证据见docs/releases/ui07-cancel-recovery-evidence.json。


2026-10-10 UI07入队回执：新客户端先保存不可变operation_id/source_navigation_id/版本字段，再查询原操作；仅not_received按原ID提交。服务端SQLite先写pending，房间内操作回执恢复RPC丢响应，同操作异负载冲突、同来源不同操作冲突。服务重启不恢复临时房间时返回原票expired或明确MATCH_OPERATION_INTERRUPTED，不重建队列；旧三字段POST兼容，新客户端不降级无幂等请求。页面重复打开守卫、记录作用域/业务哈希/版本校验、存储失败阻断和权威入场/终态清理已接入。此处source_navigation_id是开发入口标识，尚非正式服务器entry_handle。
验证：55项既有API通过（无房间环境；新增房间测试按条件跳过），新增HTTP并发/鉴权/幂等测试单独开启固定Node通过；7项回执故障/重启/存储测试、3项桥接、14项调度、5项部署工具测试通过。隔离团结9态×2尺寸及持久记录检查通过，48项实际HTTP/WebSocket断言通过；Windows构建Succeeded errors=0，实包入队持久化退出、服务/客户端重启恢复原过期票不重排、再次取消/入场/心跳/确认放弃返回通过。初次完整API把房间开关带入依赖无房间环境的旧用例导致1项失败，按环境分组重跑通过；引擎新partial导入初次短暂CS0246，最终渲染/联网/构建无该错误，失败日志保留。
尚未完成：正式entry_handle/服务器导航凭据、全部28态、未知入队期间的返回取消交互、微信及人工验收。未改变UI美术结构，不把自动状态测试等同逐像素视觉验收。人工修改未发生，人工审核待审核。远端部署结果另行追加，不预记成功。


2026-10-10 UI07展示与局内反馈修复：按用户人数/阶段缺失、角色不可见、敌人跳动和扇形方向反馈，对照UI07原始布局补入loading/syncing资源，真实Ticket.queue驱动人数/修订；分配、连接、地图校验/就绪分别驱动锁定/加载/同步，不添加假倒计时或假下载比例。机器人预留席位绑定已有男女初始外观，保留服务器视距/遮挡/藏匿裁剪。NPC在收到快照之间有界插值，预警时直接对齐服务器位置；扇形按世界方向生成，使用既有攻击半径/夹角，玩家前摇方向由服务器下发，人物朝向一并对齐。
验证：98项服务端单元检查通过，3项HTTP综合检查指定固定Python后通过（含50实际连接、攻击/石化/恢复、目标提交/重连/冻结）；首次整组3项超时因未指定测试Python，保留失败日志。10项回执/桥接测试通过。隔离团结53项实际HTTP/WebSocket断言通过，含真实人数、锁定/加载/同步经过和附近角色外观；11态×2尺寸渲染、51项方向/插值/资源断言通过。Windows最终构建Succeeded errors=0；实际包匹配/入场/心跳/确认退出验证记录见evidence。截图复核发现进度条满格宽度越框，改回原稿440宽并复验。测试没有升级引擎或依赖。
边界：当前联网房间只有巡逻者，完整终局Boss和机器人自主行为仍未完成；本轮不能宣称两种Boss均修复、UI07全部状态/正式地图全部效果或完整Demo已验收。人工修改未发生，人工审核待审核；微信未构建/未验收。远端部署另记，不预记成功。依据及摘要见UI07-visible-flow-fixes.md和ui07-visible-flow-evidence.json。


2026-10-10 正式对局HUD统一训练风格：复用UI05独立面板、生命/身份/动作图标、圆形操作按钮和小地图框，替换主要灰色HUD；目标、倒计时、生命、身份、石化/藏匿/交互/冷却沿用服务端状态。局部小地图仅显示实际静态几何和本人位置，不展示其他玩家。保留M001实际场景、键盘/摇杆、左右手布局、详情/观战/结算流程；安全区定位，小屏正文至少16及动作标签18，缩短不可攻击提示，公共任务不显示内部ID。
验证：RoomVisualChecks 71项资源/状态断言通过（求生者、冷却、石化、冻结、断线、详情禁用攻击及按钮边界），1280×720/640×360×左右手×12状态共48张合成截图。AI查看紧凑左右手、常态及1280石化等截图；Windows最终Succeeded errors=0。初次新partial脚本构建缓存出现CS0103，自动重建后成功，保留完整日志。没有执行本轮真人触屏、微信、完整300秒联网比赛或正式美术人工验收；无服务器/协议变更或部署。测试构建使用127.0.0.1:8790回环QA服务地址，不是可独立连接公网的发布包。
本轮按用户“优先补齐”实现共同视觉语言；资源目录仅找到UI01—UI07，专用正式对局效果图未提供，不宣称正式全局UI全部验收。AI实现及自检，人工修改未发生、人工审核待审核。证据见docs/releases/room-hud-alignment-evidence.json。


2026-10-10 正式对局物资显示补齐：用户反馈匹配后看不到记忆碎片。源码已有FD16初始24份×2点及服务端视野过滤；客户端原36像素图标无名称/数量，可能被角色与HUD遮挡。本轮加44像素图标、底圈、角色绘制后的名称/实际数量标签；小地图仅标服务端已下发物品，空闲提示附近记忆份数，不覆盖操作回执或异常。随身记忆明确标注。未变更物品生成数量、视野权限或机器人规则；不能据本地结果排除用户旧构建或公网房间状态差异。
验证：Node物品11项测试通过，覆盖初始数量/总量、可见过滤、0.5秒拾取前后实例、本人+2、远处玩家无泄漏和重放不增发。团结合成渲染72项断言、56张两尺寸/左右手/拾取前后等状态截图通过；AI查看640碎片标签并修正角色遮挡层级。Windows构建Succeeded errors=0。未进行本轮公网房间抓包、真人操作、微信或完整300秒联网验收；无服务端运行代码变更或部署。AI实现与自检，人工修改未发生、人工审核待审核。原始产物保留.artifacts，摘要见docs/releases/room-loot-visibility-evidence.json。


2026-10-12 结算界面收口：复用既有UI06背景、九宫格和按钮，新增RoomResultView，接入胜利/未达成/淘汰/作废/处理中/查询失败，固定刷新与返回入口。pending无预览也能显示处理中；预览不冒充到账，退出失败保留提示。没有修改协议、规则或钱包。38项引擎结果契约断言、16张两尺寸合成截图、8项Node结果及12项Python开发结算回归通过；Windows构建Succeeded errors=0。实际Windows读取既有68分/4测试币胜利结果、重复查询3次、两尺寸渲染及返回大厅通过，余额/图鉴不变；本轮未新跑300秒比赛。
失败与修正：首次隔离工程遗留热更新配置导致资源未就绪，移出配置后复跑，结束后恢复；两轮截图发现底部说明越界，调整后检查。第一次隐藏运行的1280截图为黑图，不算视觉通过，正常窗口复跑得到有效画面。小窗口正文滚动，实际检查滚动到底后的内容与固定按钮。无专用结算效果图，采用现有风格，不称逐像素还原。没有生产部署、微信构建、正式身份联机或人工验收；大字体专项及全套UI视觉仍待后续。人工审核待审核。摘要：docs/releases/result-ui-evidence.json；原始日志与截图留.artifacts。


2026-10-12 图鉴阅读适配完成：CodexPanel按安全区布局，大屏目录/正文双列，小窗口目录/故事切换；标准字号最小16，大字体22，不再整页缩小。文化说明、故事、来源、英灵状态按实际字高滚动，固定刷新和返回；刷新失败清空旧目录/详情/英灵，未拥有或内容不可用不能发起确认。复用UI06素材，协议与服务端未变更。
验证：15项图鉴/结算回归通过，28张两尺寸×标准/大字×四卡/目录/底部/失败合成截图完成，AI复查长文化说明和小窗。首轮自适应排版仍裁切末行且中文粗体显示异常，改用显式字体与计算文本高度、取消粗体后复跑；保留首轮日志。Windows构建Succeeded errors=0；实际HTTP六条目录、C001既有胜利权益/四卡/重复确认/重读、C006文学意象检查通过。实包两尺寸两字号/三滚动位置共12截图与失败截图；临时切换到不可达本机端点验证失败清空，恢复端点重试保留已读。测试入口仅开发QA构建，未注入奖励。隔离热更新配置已恢复。
边界：本轮未新跑300秒对局、未生产部署/微信构建；没有新增插画/视频、未定义局内触发不自动编造，H001正式身份全流程与内容审核发布仍待完成。人工审核待审核。摘要docs/releases/codex-responsive-evidence.json，原始日志截图保留.artifacts。


2026-10-12 玩家愿望页面收口：复用UI06面板/按钮，安全区自适应，小窗标准16像素、大字22像素，正文/长状态可滚动，固定提交与返回。Submit自身增加1—100 Unicode码点、类别、控制字符和孤立代理项校验；同一页面失败保留草稿/操作键，重试沿用键。未改变协议、每日配额或奖励系统。没有增加跨进程草稿持久化。
验证：12项引擎Unicode/校验断言、3项愿望存储/并发/幂等测试通过；两尺寸×两字号×4状态×上下滚动32张合成截图，AI检查并修正首轮计数字体低对比，复跑通过。两次Windows构建均Succeeded errors=0，最终build2实包正常登录隔离8790：无效草稿不创建请求键、不可达本机端点失败保留正文/键、正常重试成功、相同请求重放不重复计次、3条成功后第4条429且草稿保留。只读DB验证3条/3个唯一操作，钱包与流水前后完全相同。实际1280/640超限状态截图已检查。
仅向隔离QA数据库提交生成的测试文字，无生产提交/部署，无新300秒对局或微信构建；愿望审核采纳与版本发布后台仍未完成，关闭页面后的草稿恢复未实现。人工审核待审核。隔离热更新配置已恢复。原始截图/日志留.artifacts，摘要docs/releases/wish-responsive-evidence.json。
2026-10-12 当前抽查发现小屏角色预览/大厅/匹配风格和训练障碍美术缺项，详见 [本轮UI核查](ui-audit-2026-10-12.md)。未达到全部视觉验收通过。

2026-10-12 UI全面核验与补齐：详见 docs/tasks/ui-complete-review.md（项目根相对路径）。本轮新增两张 imagegen 原创训练展台；复用已有蓝白金资源，修复小屏角色/大厅/匹配、排行规则、Boss预警和账号页。未改变权威玩法协议。真实测试、构建和哈希见 docs/releases/ui-complete-review-evidence.json；AI实现与视觉自检，人工修改未发生、人工审核待审核。不能视为微信/生产/全流程人工验收。

2026-10-14 Android横屏：按UI02–UI07现有说明和参考图重新排列登录、选服、角色、大厅、训练和匹配，加入统一DPI/安全区适配。页面测试与APK构建结果见[安卓横屏对齐](android-ui-reference.md)。未执行本轮实体手机全流程或人工视觉验收，不标为全项目全部完成。
