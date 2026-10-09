# 第三方资源记录

用户提供的 UI 资源来自 D:/ui/UI资源，实际导入清单位于 ui-reference/import-map.json；原说明和布局存于 ui-reference。素材权利与生成来源以用户原交付资料为准，尚未独立完成版权核验。导入时保持原PNG，不将效果图、参考地图当作生产地图或骨骼动画。

中文字体：Noto Sans SC，来源 https://github.com/google/fonts/tree/main/ofl/notosanssc ，采用 SIL Open Font License 1.1，许可证见 licenses/NotoSansSC-OFL.txt。本项目将可变字体固定为400字重，并仅保留当前代码文案及基础ASCII字符，产物 PrototypeChinese.ttf；新增文案时应重新生成字形子集。

UI05训练新增运行素材复用用户交付UI05_Tutorial_v1/assets原图；未生成替代人物。新增文案通过tools/build_ui_font.py重建400字重子集，沿用上述许可。Python SQLite为标准库，无新增运行第三方依赖。

UI05状态布局元数据来源为同一用户交付包的layout_ui05.json，经tools/import_ui05_layout.py转换供运行时绑定；新增Logo/图标/主次按钮仍来自该包assets目录。preview只用于QA对照，不作为运行画面。

团结引擎模板所带 Unity 包按 Packages 清单及各自许可证使用，未修改供应商代码。微信 SDK 为用户构建阶段引入的 v0.1.32，其使用与发布许可需遵循供应商条款。

完整原始交付归档于 client/Assets/UIReference（760个文件，593,441,392字节），来源 D:/ui；逐文件校验清单见 ui-reference/full-archive-manifest.json。保留原始说明及源文件，位于工程Assets中供查看，实际构建按资源引用收集。

UI02运行素材来自已归档UI02_Login_Consent_v1/assets，按layout_ui02.json选取PNG复制至Resources/UI02；使用说明中的协议排版样例未作为正式法律内容使用。

UI03运行素材按归档UI03_Server_Select_v1/layout_ui03.json选取，原PNG复制至Resources/UI03，未使用整页效果图作为界面。

UI03补充Noto Sans SC的700与900静态字重子集，分别为PrototypeChineseBold.ttf与PrototypeChineseHeavy.ttf，沿用docs/licenses/NotoSansSC-OFL.txt许可与原字体来源。
# 云端测试部署补充（2026-09-24）

使用服务器已有 Python 3.12 标准库、systemd 和本机 OpenSSH；未引入、下载或捆绑新的第三方依赖或素材。

## 部署工具（2026-09-24）
新增脚本使用 Python 标准库、PowerShell、Git、OpenSSH 及服务器现有 tar/sha256sum/flock/systemd；无新增下载、捆绑依赖或素材。
# UI05 和 UI06 入口资源复用

本轮仅从已归档 UI05/06 美术包复制 bg_tutorial_museum.png、bg_lobby_museum.png，沿用包内制作来源记录及既有 UI04 公共组件和字体。未引入新依赖；素材来源记录不代表新增授权确认。

2026-09-24：输入确认v2修复未增加第三方依赖、素材或授权项；复用现有团结/Unity API及Python标准库。

2026-09-24 UI05交互修订仅复用现有PNG和Noto Sans SC字体，重新生成文字子集；没有引入动画素材或新第三方依赖。

2026-09-24 保存恢复修订未引入新依赖或图片，仍使用Unity API、现有UI05资源与Noto Sans SC文字子集。

2026-09-24 紧凑布局仅复用UI05现有图形、Unity UI及原中文字体，无新增依赖或美术素材。

2026-09-24 微信构建预检仅使用Python标准库并读取已有SDK配置，不下载或升级依赖。

2026-09-24 UI06资源来源：用户提供D:/ui/UI资源/UI06_Lobby_v1/assets的56张PNG及layout_ui06.json；导入独立素材，未导入preview整图作为页面。沿用包内asset_manifest.json记载的UI04复用与生成/原生组件来源，未新增授权声明。继续使用既有Noto Sans SC字体并重建子集。哈希留档.artifacts/ui06-asset-hashes.json。

2026-09-25：继续复用用户UI06 PNG/SVG布局与既有OFL Noto Sans SC字体，生成400/700两个静态子集。使用既有FontTools工具环境，未升级引擎或核心依赖；没有新下载素材。

2026-09-25：大厅新使用notofonts/noto-cjk官方Sans/OTF/SimplifiedChinese/NotoSansCJKsc-Regular.otf及Bold.otf（https://github.com/notofonts/noto-cjk/tree/main/Sans/OTF/SimplifiedChinese），OFL 1.1许可证随包保存在client/Assets/ThirdParty/NotoCJK/OFL.txt。通过FontTools生成子集，保留基本CJK用于动态角色名；源与输出哈希.artifacts/ui06-font-evidence.json。未改引擎依赖。

2026-09-25 UI06连接状态修订复用既有UI06离线/长卷/发布弹窗素材与Noto CJK字体，无新增第三方资产或依赖。

2026-09-25 排行预览复用现有UI06面板/长卷条目与字体，无新增资产或第三方依赖。

2026-09-28 UI07视图基础：复用用户已归档UI07包的布局/SVG/PNG与既有Noto CJK字体；24张引用图片中17张复用UI06、7张复制到UI07。未下载新素材或新增依赖，未升级引擎。来源仍为用户提供设计包，其中入口插画原包标为AI生成；本批没有重新生成图像。资源SHA-256见.artifacts/ui07-asset-hashes.json，第三方授权状态沿用既有记录，人工审核待完成。

2026-09-28 历史欠项续做：UI04恢复与UI06紧凑布局只使用既有UI资源、Noto CJK字体及Python/.NET/Unity内置库，无新素材下载、第三方依赖或引擎版本变化。人工审核待完成。


2026-09-28 UI03续做：复用既有用户UI03素材、Noto CJK字体与Unity UGUI组件，无新增第三方素材/依赖，无引擎升级。人工审核待完成。


2026-09-28 UI02生命周期：仅使用现有UI02资源与Unity内置网络/UGUI组件，无新第三方素材或依赖，无引擎升级。人工审核待完成。

2026-09-28 UI02阅读/紧凑布局复用用户既有UI02面板、Noto CJK字体和Unity UGUI；无新素材下载、依赖或引擎升级，人工审核待完成。

资源托管新增Ubuntu发行版Caddy软件包，仅安装在用户服务器。官方文档：https://caddyserver.com/docs/automatic-https 与 https://caddyserver.com/docs/caddyfile/directives/file_server 。未复制第三方源码或证书私钥到仓库。

2026-09-28 UI04紧凑表单：复用既有UI04、Noto CJK和Unity UI/键盘API，无新第三方素材、依赖或引擎升级；人工审核待完成。

2026-09-28 UI01状态视图使用既有Noto CJK、UI01资源和Unity UGUI，无新增素材下载/依赖或引擎升级，人工审核待完成。

2026-09-28 GitHub补同步沿用既有资源来源与许可证，无新下载或依赖升级；本机路径插件不纳入提交。

2026-10-06 服务地址统一只使用Unity/.NET/Python内置功能，无新增资源或依赖，无引擎升级。人工审核待完成。


2026-10-06 UI07紧凑视图：复用现有UnityEngine.UI、项目字体与UI07资源，未新增外部素材、库或版本升级；新增代码由AI辅助生成，人工审核待完成。


2026-10-06 TLS诊断复用系统curl、SSH、tcpdump及已有Python ssl；未安装依赖或引入第三方代码/素材。


2026-10-06 下载复核仅使用已有curl/SSH/Python工具和既有导出文件；未新增依赖、素材或第三方代码。


2026-10-06 新导出资源同步：沿用项目既有引擎/SDK产物，未新增素材或升级依赖。


2026-10-06 UI05日志修复复用System.IO及Unity JsonUtility；无新增第三方代码、素材或依赖升级。


2026-10-06 UI05 HTTP恢复测试仅使用Python标准库和既有本地服务，无第三方依赖/素材变化。


2026-10-06 强杀恢复测试仅新增Python标准库multiprocessing测试驱动，无第三方依赖变化。


2026-10-06 六步HTTP测试复用Python标准库和既有开发服务，无新增第三方依赖/素材。


2026-10-06 UI05入口锁修复沿用既有引擎API及标准库，无新增第三方依赖/素材。


2026-10-06 快照校验与前后台修复复用Unity/标准库；无新增外部代码、素材或依赖升级。


2026-10-06 UI05等待状态依据已有ui05_bindings，复用现有素材，无新增第三方来源或依赖升级。


2026-10-06 扩展渲染和开发服务更新沿用既有依赖/素材，无新增第三方来源。


2026-10-06 UI01光段使用原生UI几何和既有字体，无新增外部素材/依赖。


2026-10-06 UI01运行素材复制自项目既有 client/Assets/UIReference/UI资源/UI01_Boot_Update_v1/assets，8张底板/按钮/进度PNG；未使用preview整图，来源授权沿用原素材记录，无新增第三方依赖。


2026-10-06 UI01收尾复用已有素材、字体与引擎，无新增第三方来源或依赖升级。

UI01动效使用既有Unity UI，无新增第三方素材/依赖。

UI02十态补齐复用已纳入项目的UI02按钮/面板/字体，指示器使用原生UI几何，无新增第三方来源或依赖升级。

UI02反馈复用checkbox_attention及既有按下反馈组件，无新增第三方来源。


2026-10-06 UI02边界修复：阅读窗每次打开恢复返回/重试标签，切换协议清旧错误路由；取消关闭旧错误弹窗。缺失协议时显式用户协议链接覆盖先前隐私选择，重试保留原种类；空白正文/版本判为无效。独立预览增加返回与重试意图控件。新增错误→正文标签、取消清模态、协议类型选择断言；十态三尺寸和阅读器/生命周期回归通过，日志ui02-boundaries.log退出0。未进行HTTP、平台或真机测试；之前HTTP故障注入命令自动审批拒绝仍未解决，不能将组件检查当真实网络验收。无新增第三方素材、协议或部署。人工审核待审核。

2026-10-06 UI02入口与超时补齐：停用组件的Handle/Login/LoadPolicy拒绝操作；timeout和timed out（忽略大小写）统一映射TIMEOUT，401优先AUTH_EXPIRED，其余NETWORK。新增停用勾选/请求及错误分类断言。隔离团结引擎LoginModuleChecks.Run退出0，生命周期、阅读器、十态三尺寸回归均PASS；日志.artifacts/ui02-entry-guards.log。未执行真实HTTP故障注入、微信SDK、真机或平台构建；不等同正式登录验收。未修改协议或部署，未新增第三方资源。AI自检完成，人工审核待审核。此前blocked by policy仅表示策略拒绝，不能据此认定由自动审批造成。

2026-10-06 UI02真实HTTP验收完成：新增tools/LoginHttpChecks.cs，仅允许隔离QA工程运行，独立QA持久化目录及127.0.0.1:18789故障服务。真实UnityWebRequest的409、截断响应、8秒超时、成功500ms展示与单次UI03路由四例PASS，重复点击仅一次登录请求；引擎退出0。日志.artifacts/ui02-http.log，故障注入Curl18/28及退出取消42为预期。此前HTTP策略阻断本轮未再出现。未连接云端、未部署或平台构建，正式协议/认证和微信真机仍待完成；HTTP故障服务不等同真实后端验收。AI实现及自检，人工审核待审核，无新增第三方素材或依赖。

2026-10-06 UI02中断HTTP验收：扩展LoginHttpChecks为七例，新增延迟登录期间pause/resume（清锁与同意、旧响应不改账号/不路由、恢复重读不自动登录）、成功500ms期间停用（不改账号/不路由）、协议重读期间关闭（响应仅缓存、不重开/不同意）。连同409/断连/8秒超时/成功路由全部PASS，团结隔离PlayMode退出0，日志.artifacts/ui02-http-interruption.log。真实回环HTTP，系统生命周期通知由测试注入，不等同手机切后台或平台授权验收。本轮无需运行时代码修改；正式协议、认证接口、微信真机仍待补，未部署/平台构建。AI自检完成，人工审核待审核；无新增第三方来源。

2026-10-06 UI03开发板块补齐：加载帮助/返回、维护等状态说明模态、错误跨标签保留、focus/pause联合守卫、停用与单次路由保护、竖屏单列、选择摘要及按钮反馈。修复渲染发现的弹窗层级问题并加断言。ServerListChecks八态四尺寸32图/千项滚动通过；ServerHttpChecks真实回环八例通过；共用阅读窗UI02回归通过，三次最终引擎退出0。详情docs/tasks/UI03-module.md。无正式推荐历史/准入排队契约，不标生产完成；未部署/平台构建/手机真机验收。复用项目UI03及共用阅读器素材，无新增第三方依赖。AI实现自检，人工审核待审核。

2026-10-06 UI03输入动效补齐：说明/帮助模态将焦点移至返回，关闭恢复有效原焦点并校验复用卡片身份；Esc/SystemBack先关模态再返回登录。120ms淡入、spinner每秒一圈、ReduceMotion属性直接显示/固定指示，后台/停用不推进。ServerListChecks八态四尺寸及焦点/时间/后台断言通过，退出0；ServerHttpChecks九例含播放模式焦点、连续返回、迟到响应通过，退出0。首轮非播放焦点断言因测试未注册EventSystem失败，修复测试初始化；播放测试曾重复创建EventSystem，改为复用后最终无重复警告。ReduceMotion为组件配置接口，尚非全局设置页。真实Esc硬件输入/真机未验收。无协议变更/部署/平台构建/新增第三方来源。AI实现自检，人工审核待审核。

2026-10-06 UI03卡片补齐：复用既有marker_selected独立选中勾号；虚拟列表方向键跨可见窗口自动滚动并将焦点绑定目标ID，Enter只触发当前卡片选择，首尾钳制。ServerListChecks新增千项列表双列/单列20步导航、提交前ID快照、首尾边界、勾号断言，八态四尺寸完整回归退出0，日志.artifacts/ui03-keyboard-final.log。首轮测试错误地比较提交后已复用卡片ID，已改为事件前ID；渲染夹具重置选择时同步提示后复跑通过。AI查看390竖屏勾号，硬件键盘/手机触控未验收。本轮不改协议/部署，无新增第三方素材依赖；AI自检完成，人工审核待审核。

2026-10-06 UI03收尾：按ui03_bindings加入有效开发列表接收后单调30秒上限，过期进入被拦截并要求显式刷新（不虚构服务端expires_at）；超时单独文案。卡片80ms按下、100ms选中视觉、ReduceMotion即时、停用和身份复用清旧反馈。ServerListChecks八态四尺寸/千项输入回归退出0；ServerHttpChecks十二例包含断连/8秒超时后重试、过期拦截与刷新、已有生命周期路由，以及PlayMode卡片图像/勾号时间断言全部通过，退出0。日志ui03-closeout.log和ui03-closeout-http-final.log。过期测试注入本地接收时间，不声称等待真实30秒；HTTP使用本机故障服务。无正式协议或云端部署变更，无平台构建/硬件输入真机验收。无新增第三方资源，AI自检完成，人工审核待审核。

2026-10-06 UI03普通按钮动效完成：新增ServerActionButton，对UI03运行实例的普通Button保留事件/导航/样式后升级，紧凑按钮直接创建专用类型；80ms按压、快按释放不残留、ReduceMotion即时、后台/停用取消。界面八态四尺寸及全按钮类型覆盖退出0（ui03-actions-final.log）；HTTP十二例及既有UI03预制体实例的按压时序/键盘Submit事件保留/单次UI04路由退出0（ui03-actions-prefab.log）。首次新脚本导入有临时CS错误，最终重跑无CS错误。未修改UI01/UI02实现，未新增第三方来源或依赖。AI自检完成，人工审核待审核；未平台构建/部署/硬件真机验收。前述普通按钮80ms欠项已关闭；正式推荐历史/准入排队、全局设置公告内容、正式列表版本有效期与真机仍待补。

2026-10-07 修复用户截图UI02 Login activity激活/停用期间调整层级错误：LoginPage的RefreshLayout及LayoutForSize对停用组件立即返回，保留请求清理及状态复位。LoginHttpChecks改用实际登录预制体并捕获while activating or deactivating引擎日志作为失败；七项HTTP路径含成功切页/成功期间停用均PASS，ui02-disable-hierarchy.log退出0无对应错误。LoginModuleChecks生命周期/阅读器/十态三尺寸回归PASS，ui02-disable-regression.log退出0。历史ui02-http及interruption日志确有同错，原测试仅业务断言未捕获，纠正此前无运行错误的推断。未进行用户当前编辑器实机操作、微信构建或部署；人工审核待审核。无新增第三方来源。


2026-10-07 Demo临时规则草案仅引用用户提供5.1及仓库既有UI05/UI07说明和训练实现，无新增第三方素材、代码或依赖。


2026-10-07 来源新增：用户提供《文明重置_逆转玩家_00-26功能开发规格_FD1.0_正式版.docx》，原文标注2026-09-15、FD1.0，归档到docs/requirements。作为用户需求资料使用，不代表其中未来文化内容和美术资产已获第三方授权。无新增软件依赖。


2026-10-07 FD00规则与时间轴：依据用户已有两份需求文档，无新增第三方代码、素材或依赖。Node 24.19.0/Python使用本机已提供运行时，仅用于本机验证；未升级项目引擎或生产依赖。


2026-10-07 FD01启动：依据用户FD1.0/流程v1.1，复用UI01素材、UnityWebRequest及Python标准库，无新增第三方代码/素材/软件依赖。AI编写接口、客户端、测试；人工修改未发生，人工审核待审核。


2026-10-07 FD02：依据用户FD1.0/流程v1.1，使用引擎已有UnityWebRequest、.NET密码学/文件API、Python标准库，无新增第三方包、素材或引擎升级。RSA测试密钥仅在内存创建，不是发布密钥；人工审核待审核。


2026-10-07 FD03：AI依据用户FD1.0/流程v1.1编写开发会话与验证，复用UnityWebRequest、Python标准库及SQLite，无新增外部依赖/素材、无引擎升级。正式认证提供方未接入；人工审核待审核。


2026-10-07 FD04：依据用户FD1.0与流程v1.1编写，复用既有UI03资源/UnityWebRequest/Python标准库与SQLite，无新第三方依赖、素材或引擎升级。人工审核待审核。


2026-10-07 FD05昵称：依据用户FD1.0和流程v1.1，使用既有Python unicodedata与.NET CharUnicodeInfo/NormalizationForm，无新依赖、素材或引擎升级。人工审核待审核。


2026-10-07 FD05世界档案：依据用户FD1.0/流程v1.1，复用Python SQLite/标准库、UnityWebRequest及既有UI04资源，无新第三方代码、素材、依赖或引擎版本。人工审核待审核。


2026-10-07 FD06：依据用户流程v1.1/FD1.0实现，复用Python标准库、UnityWebRequest和既有角色/教学页面，无新第三方素材、依赖或引擎升级。人工审核待审核。


2026-10-07 FD07进度基础：依据用户流程v1.1和FD1.0，复用Python/SQLite、UnityWebRequest、现有会话，无新增依赖、素材或引擎升级。人工审核待审核。


2026-10-08 FD07训练：复用已归档UI05/UI06素材和现有引擎/标准库，无新增外部素材、代码或依赖。需求源为两份用户提供的正式文档；新增训练/测试代码由AI生成自检，人工审核待审核。


2026-10-08 FD07配置/设置：复用UI06帮助模态美术布局作为训练设置面板，无新增素材、依赖或外部源码。配置与界面由AI按已归档用户需求实现并自检，人工审核待审核。


2026-10-08 FD08：复用UI06角色信息布局和既有Python/团结依赖，无新增第三方代码、素材或依赖。聚合与测试代码由AI生成并自检；人工审核待审核。


2026-10-08 FD09：仅使用既有Node标准库node:crypto、node:test与assert，未引入依赖或素材。调度器与测试由AI基于FD1.0第09章编写；外部参考源码无新增，人工审核待审核。


2026-10-08 FD09房间：新增ws8.22.0（MIT，https://github.com/websockets/ws），通过pnpm锁定版本/完整性，禁用可选原生扩展与安装脚本；许可证留存docs/licenses/ws-8.22.0-LICENSE.txt。Node24.16.0官方Linux x64归档来源https://nodejs.org/dist/v24.16.0/，SHA256=d804845d34eddc21dc1092b519d643ef40b1f58ec5dec5c22b1f4bd8fabde6c9；随归档保留Node及所含组件LICENSE。用途为新增房间子进程运行时，与本机既有版本一致；无新美术素材、无引擎升级。其余接入代码AI生成并自检，人工审核待审核。


2026-10-08 FD10：地图几何、移动及测试由AI依据FD1.0第10章实现；仅Unity内置矩形绘制和既有中文字体，无新增图片/第三方库。沿用Node24.16.0及ws8.22.0，没有引擎/依赖升级。开发房间名、点位及空障碍配置不是已确认最终关卡；人工审核待审核。


2026-10-08 FD11–13：依据仓库已归档FD1.0第11–13章实现房间玩法与客户端，无新增第三方依赖或美术素材；复用Node24.16.0/ws8.22.0及现有团结引擎，不升级核心依赖。


2026-10-08 FD14巡逻者：依据已归档FD1.0第13/14/26章实现，无新增第三方算法包/素材/模型；使用现有Node/ws/团结版本。图形标记和扇形由程序绘制，非正式Boss美术。


2026-10-08 FD16：按已归档FD1.0第11/15/16章实现公共节点/局内物资，没有新增第三方依赖、模型或美术；遗物命名沿规格原创玩法物品，不标为真实出土文物。沿用固定Node/ws/团结版本。


2026-10-08 FD15：按已归档FD1.0第15章实现，无新增第三方依赖、模型、素材或引擎升级；复用现有角色头像，目标地图标记由程序绘制。


2026-10-08 FD17：按项目归档FD1.0第17章实现，复用现有ws控制帧及ClientWebSocket，无新增库、素材、模型或引擎升级。


2026-10-08 FD17有限观战：沿用项目地图渲染、既有ws/团结版本，无新增第三方依赖、素材或模型。


2026-10-08 FD18结果核心：计分规则来自归档FD1.0第18章，沿用Node内置SHA256及既有ws/团结版本；无新增第三方依赖、素材或模型。

FD18持久化交接仅使用现有Python标准库sqlite3/threading/queue和既有Node/ws，无新增第三方代码、素材或依赖；按归档FD1.0第18章实现。

FD19使用现有Node/Python标准库及既有SQLite，无新增第三方依赖、素材或模型决策。需求来源为用户提供并归档的FD1.0第19章。

FD18开发结算使用现有Python标准库/SQLite和团结UnityWebRequest，无新增第三方代码、依赖、素材；依据用户提供FD1.0第18/19章。


2026-10-09 对局表现复用项目已有用户UI05素材：sprite_male/female/sentry、摇杆、生命/物品/状态图标。无新增外部素材、图片生成、第三方依赖或引擎升级；原素材来源与使用权记录不变。


2026-10-09 对局朝向/生命条/交互高亮继续复用现有UI05图标与精灵，地面细节由现有GUI几何绘制；无新外部素材、依赖或生成图片。


2026-10-09 对局显示插值使用现有Unity数学/时间API及开发地图，不引入依赖、外部代码、素材或模型。


2026-10-09 UI07运行接入复用用户既有UI07/UI06布局、图片及字体；没有新增外部素材、依赖或协议来源。


2026-10-09 UI资源盘点只引用项目已有用户交付UI01—UI07；未新增外部素材、依赖或生成图片。原包提示词／来源记录保留，盘点不构成新增授权证明。


2026-10-09 视觉联合基线仅引用用户既有两份需求DOCX及UI01—07资源，无新增第三方依赖、字体或美术。


2026-10-09 UI01文字校准复用原包SVG基线及项目既有LobbyChineseRegular/Bold字体，未引入外部素材、字体或依赖。


2026-10-09 UI01新增运行引用divider_gold、icon_download、icon_network、progress_marker四张PNG，均与用户原包逐字节一致。图标圆底为原生UI几何，无外部素材/字体/依赖新增。


2026-10-09 UI01品牌校准继续使用项目已有UI01原包SVG/PNG及LobbyChineseRegular/Bold字体；无新增第三方资源、依赖或生成美术。原包来源及权利状态沿用现有记录。


2026-10-09 UI01紧凑高度修复复用现有资源，无新增第三方素材或依赖，来源及权利状态沿用原记录。


2026-10-09 UI01辅助弹窗复用已有panel_dialog、btn_secondary及LobbyChineseRegular；无新增美术、字体、第三方依赖。原资源来源与权利状态沿用现有记录。


2026-10-09 UI02紧凑登录复用已有UI02原包背景、panel_celestial、btn_compact/secondary和现有字体，无新增依赖/第三方素材，来源与权利状态沿用已有记录。


2026-10-09 UI02收尾继续复用原UI02图标、按钮、面板与现有字体；无新增第三方素材/依赖，权利状态沿用已有记录。


2026-10-09 UI03卡片文字修复未引入任何第三方素材或依赖，沿用已有资源和字体。


2026-10-09 UI03布局继续使用既有UI03主次按钮、背景、卡片与现有字体，没有引入新美术/字体/第三方依赖；来源与权利状态沿用现有记录。
