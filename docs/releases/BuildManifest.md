# 构建记录模板

当前没有可运行构建。

每次交付记录：日期、Git 提交、团结引擎版本、平台 SDK、目标平台、客户端构建号、服务器版本、协议版本、规则版本、内容版本与哈希、数据库迁移版本、构建产物位置、测试结果、已知问题和回退步骤。
# 2026-09-24 云端开发接口部署

源代码基线 a67aa9d 的 server/local/app.py、test_api.py；新增部署单元见 server/deploy/civilization-reset-test.service。Ubuntu 24.04 / Python 3.12.3，协议 local-test-v0（policy local-test-v1），无数据库迁移。服务 enabled/active，仅回环监听；2 项云端集成测试及本机 SSH 隧道 smoke 检查通过。未执行客户端构建、微信构建、编辑器点击或负载测试。回退步骤见 docs/tasks/cloud-test-server.md。

## 2026-09-24 一键部署工具本机验证
5 项工具测试通过（首次受临时目录权限限制，授权重跑通过），现有 2 项 API 测试通过，PowerShell package 流程通过。证据位于 .artifacts/1dadd192ad0d4739beb7d71d5c566384/evidence.json，含版本与哈希，仅本机保存。实际云端部署、回退、源码 ZIP、Git 推送、日志推送及客户端/微信构建未执行；人工审核待完成。全仓 diff 检查发现已有客户端 meta 尾随空白，未修改。

## 2026-09-24 云端测试接口部署（运行 6e38816e972c49ea84bdddd5aac7c38e）

Git 基线 `a67aa9d2a9a781fe00db4550197d127c8f43ad7c`，工作区有未提交修改；引擎为团结 1.10.4，协议 local-test-v0，规则/数据库迁移不适用，客户端和微信构建未执行。包内 app.py SHA-256 为 `1cb8a3adc0e1e34f31c60d45ece8b528f23cda084c3b42cccbcf8e4539fe9f5c`，test_api.py 为 `9c61f588ccf5adabcdf417a2c75109105e41203c29e8bd0d5195e9a2f6874fa5`，压缩包为 `961e4a571b7d7dffd780180425bb6f835fabb44b7e0fa50091d938a0454262dc`。SSH 上传、远端哈希校验、解压、2 项远端接口测试、服务重启、health 检查及脱敏证据摘要上传均通过。证据本机路径为 `.artifacts/6e38816e972c49ea84bdddd5aac7c38e/evidence.json`，远端副本位于同次 deploy-runs 目录。回退失败路径和客户端构建未测试，人工审核待完成。
# 2026-09-24 UI04 角色联调更新

测试服务新增 character context、创建和进入端点，协议扩展记录于 tools/protocols/local-test-v0.md。云端 systemd 测试服务已重启，仍仅回环监听；远端 smoke 通过 context、create、enter 并返回 tutorial。角色仅存服务进程内存。客户端 C# 编译通过；编辑器交互、UI04 视觉、微信构建、数据库和 WSS 未执行。
# 2026-09-24 UI04 显示与输入修订

本轮仅客户端修改；使用团结自带编译器、实际 UnityEngine/UI 引用，含 UNITY_EDITOR 编译通过。未生成客户端或微信构建，未完成编辑器视觉/交互验收；未部署服务端。内容见 docs/tasks/UI04-character-flow.md。
# 2026-09-24 UI05 入口与大厅联调

协议 local-test-v0 增加 tutorial/open、skip、status、lobby/open。本机4项API集成测试与 UNITY_EDITOR 客户端编译通过；六步训练、编辑器视觉、微信构建均未完成。部署结果以本次 tools/deploy.ps1 证据为准。

## 2026-09-24 UI05 六步训练部署

15态视觉修订：新增状态布局绑定，原版主次按钮、徽章、九宫格面板与阶段提示。团结独立验证工程执行TrainingStatesRender，15张1920×1080截图位于.artifacts/ui05-states/，日志.artifacts/ui05-states.log；同时运行运动保护检查。未修改服务端/协议，不涉及部署、微信构建或骨骼制作。

移动优化追加：表现层即时预测/校正及F3性能诊断；协议与服务端未修改，无部署。独立团结工程验证即时响应、松手停止、暂停、碰撞、领先上限、失联冻结、检查点重置、校正，并加入长帧失联边界。结果以.artifacts/ui05-motion-check.log最终运行记录为准；未做真实动作链路帧率测试，无微信构建。动画骨骼依然缺失。

后续UI与显示刷新修订：团结1.10.4独立临时工程实际编译并渲染1920×1080任务交互和暂停状态；Graphic组件依赖、HTTP在途输入许可、暂停输入阻断检查通过。证据.artifacts/ui05-render.log和ui05-*-check.png；无服务器改动，无客户端发布/微信构建，未做实时网络帧率基准。临时验证项目不提交。

后续客户端修复：危险范围缺少CanvasRenderer导致的运行异常已修正创建顺序与组件依赖；使用团结自带C#编译器、实际UnityEngine/UI引用编译通过。未运行编辑器画面验收、未生成微信构建；此修复无需服务端部署。

运行757d35f46e0e4e548fa7ec3d113dff36已通过打包、10项本机和10项远端测试、哈希校验、重启、health与证据上传。哈希及Git脏工作区基线见.artifacts/757d35f46e0e4e548fa7ec3d113dff36/evidence.json。协议为local-test-v0的UI05 runtime v1扩展，教程版本1.0；新SQLite开发存档表state由启动时创建，systemd StateDirectory为/var/lib/civilization-reset-test。不涉及正式数据库迁移。云端smoke验证新测试角色存档、重登查询，服务active。

客户端仅独立C#编译，团结版本保持1.10.4；未生成客户端/微信构建，未完成引擎视觉/输入实测。回退服务代码使用该deploy-runs内previous-app.py；SQLite文件应保留，旧代码不读取新存档。人工审核待完成。

最终权限修订部署为eb60b5903a56436e8e105a10cd40e05c：补充can_skip服务端拒绝测试与整数修订号校验，10项本机/远端测试及health再次通过。最终服务端哈希见.artifacts/eb60b5903a56436e8e105a10cd40e05c/evidence.json；SQLite存档跨本次部署保留。

2026-09-24 输入确认v2部署：652eedd6199d4e59baf8f7cf13f31455，13项本地/远端回归、哈希校验、服务重启与health成功，证据.artifacts/652eedd6199d4e59baf8f7cf13f31455/evidence.json。云端smoke确认motion_version=2、6输入移动26px、原请求幂等、时间预算限速和暂停。教程版本仍1.0，SQLite保留，无数据库迁移。旧客户端不带motion_version仍兼容；新客户端遇旧服务停止训练，回退服务时客户端需同步回退。
团结1.10.4独立工程编译/移动延迟测试/15种状态渲染通过，日志.artifacts/ui05-motion-v2.log；不是客户端构建、微信构建或真人性能验收。下一步优先实际走停转向复核，再处理角色行走资产及地图遮挡/碰撞。

2026-09-24 UI05交互批次：团结1.10.4独立工程编译、移动回归、交互110边界/身份与键盘共用许可/暂停请求在途/跳过模态/石化输入阻断、触点尺寸及15状态渲染通过，.artifacts/ui05-interaction.log。检查03-interact提示与图标位置。仅客户端源代码/字体子集更新，没有服务器变化或部署；未构建微信包，未做手机触控验收。用户已确认上一版移动不再卡顿。

2026-09-24 保存恢复批次：独立团结1.10.4工程编译通过，无最终编译错误；保存查询策略（2秒间隔、忙碌/后台/认证限制、30秒边界、旧日志年龄、pending/未知结果不重发、异常JSON）与实际等待提示检查通过。原移动/交互回归和15状态渲染通过，日志.artifacts/ui05-save-recovery.log；查看11-save_failed.png确认30秒说明及查询入口无溢出。未执行真实网络断线/强杀恢复和手机测试；不涉及服务端变更或部署，未生成客户端/微信构建。

2026-09-24 UI05紧凑布局：根据安全区物理尺寸及移动设备DPI估计逻辑尺寸，参考正文缩放后不足约17px时切换紧凑HUD。折叠小地图/次要文字，生命步骤和任务压为两行；正文16、按钮18逻辑像素，暂停/跳过44高，复用原摇杆/动作输入组件。弹窗重排标题、说明及操作，尺寸切换清零摇杆并恢复桌面布局。未改变协议、碰撞或服务器。
验收：独立团结1.10.4编译、原移动/交互/保存策略回归、15参考状态、640×360交互/暂停/保存待确认/恢复渲染、844×390左右40px安全边距模拟通过，日志.artifacts/ui05-compact.log；查看compact-save_failed.png及compact-safe-844.png。测试相机初次未同步画布的截图已纠正并重新生成。DPI为估算，真实微信平台逻辑尺寸、多指、刘海设备及竖屏未验收；未发布客户端/微信包。

2026-09-24 微信构建准备：运行tools/wechat_preflight.py，报告.artifacts/wechat-preflight.json。SDK依赖存在，阻塞为AppID空、业务接口loopback、包内登录占位、构建首场景SampleScene。引擎WeixinMiniGameSupport存在。微信导出/客户端构建/上传/真机预览均未执行，旧client/Builds/WeChat未覆盖。用户确认暂无AppID与HTTPS域名。

2026-09-24 UI06大厅：LobbyView/TutorialEntryPage绑定新独立资源；团结独立工程编译与9状态渲染、样例数值防泄漏、模态阻断、训练路由事件检查通过，.artifacts/ui06-lobby.log及ui06-states目录。素材哈希.artifacts/ui06-asset-hashes.json。本批仅客户端，不涉及服务器部署/客户端包/微信构建；正式大厅服务、手机验收未完成。

2026-09-25 UI06字体与只读服务：独立团结1.10.4编译和11状态渲染通过（.artifacts/ui06-final-render.log），检查真实700字体、模态阻断、匹配检查/取消/重试、活动非法值与旧版本拒绝、322px完整进度比例、主卡和长卷共用快照。实际查看female、growth、admission_failed、campaign截图。14项API回归与本地package通过，证据.artifacts/c1d0e06d8ebb46b2a799e6b6f15341a1/evidence.json。首次验证新增文件导入有临时编译错误，随后加载页测试断言与编辑模式清理问题已修正；最终日志无编译错误/异常。云端部署被自动审批拒绝，尚未上传/重启；未生成客户端或微信发布包。真实弱网/真人点击全链路、手机、人工审核仍待完成。

2026-09-25 CJK字体/位置修订：独立团结1.10.4工程通过1920×1080、1248×702各11状态渲染与现有大厅行为检查，日志.artifacts/ui06-cjk-layout.log无编译错误或异常；已查看缩放主画面。新增两个OTF约22.4MB，微信字体分包/包体检查未执行。用户当前编辑器/真机人工验收待完成，无服务器、HTTPS部署或客户端发布包。源/输出字体哈希见.artifacts/ui06-font-evidence.json。

2026-09-25 UI06连接/进度状态批次：客户端补离线资料保留、关闭弹窗仍禁用匹配/训练、持续同步时间和手动重连、最多3次1/2/4秒自动重试、前台恢复重读核心、后台请求代次失效；进度保留旧值并标识过期/手动重试；筹备与发布区分、通知等待模态关闭及按角色/活动/展区/发布版本去重。本地已读不授予权限。独立团结1.10.4两尺寸各15场景与逻辑断言通过，日志.artifacts/ui06-state-completion-final.log。真实网络断线/后台切换、手机及人工验收未执行；没有云端部署和客户端构建。逐项缺口见UI06-completeness-audit.md。

2026-09-25 UI06排行预览批次：新增/lobby/ranking开发只读接口，服务端从CR_RANKING_SNAPSHOT完整快照提取前三和认证角色self；无配置显示unavailable，不伪造空榜。客户端加入loading/failed/empty/unlisted/self、同分服务顺序、60秒缓存/手动刷新、赛季替换与旧修订拒绝；复用长卷组件显示明确标注的大厅排行预览，不作为完整榜单模块。15项API测试、两尺寸各20场景引擎回归通过，日志.artifacts/ui06-ranking-final.log。正式积分与结算数据源、完整榜单、云端部署和真人网络验收仍待完成。

## 2026-09-25 UI06 开发服务部署
用户明确批准上传到 193.112.177.60 并重启开发服务。通过 tools/deploy.ps1 -Action deploy -ServerHost 193.112.177.60 -PushLogs 完成部署，运行编号 0bafaa87d2df4b8c8c96d3afa785c516。本地与远端各 15 项 API 测试通过，包 SHA-256 校验、服务重启、健康检查、证据摘要上传均成功。app.py SHA-256 为 e161bde975bd9f5c8dd34636492f4dc6503fcf50670f2ba1bb3e99aa88d01f65，与此前本地验证包一致。原始记录保存在 .artifacts/0bafaa87d2df4b8c8c96d3afa785c516/。未配置真实排行数据、未实现正式计分或完整排行页；客户端/微信构建与人工验收未执行，代码人工审核待完成。未推送 Git。

2026-09-25 自动连接配置完成：用户授权配置自动连接。新增 tools/keep-cloud-test-connected.ps1，当前用户 Startup/CivilizationReset-CloudTunnel.lnk 登录启动隐藏 PowerShell，使用已有 SSH 密钥、严格主机校验及 BatchMode；每 10 秒重试，15 秒保活、3 次失败断开，互斥防重复，端口占用等待。实测关闭此前手动建立的 SSH 隧道后，后台进程自动建立新隧道，health 返回 local-test/protocol 0。当前连接已恢复。未执行整机重启验收，人工代码审核待完成；无新第三方依赖，无服务器修改或密码保存。停用方法：在 Win+R 输入 shell:startup，删除 CivilizationReset-CloudTunnel 快捷方式；下次登录不再自动启动。脚本依赖当前工程路径，移动工程需更新快捷方式。

2026-09-25 用户截图文字偏移修复：LobbyBaselineText 按 fontSize*pixelsPerUnit 请求并读取实际栅格字形，以相同 pixelsPerUnit 换算 SVG 基线；原字号查询在 CanvasScaler 下可能失败而跳过校正。LobbyRenderChecks 改为实际 Canvas.scaleFactor，20 状态×2 尺寸通过，日志 .artifacts/ui06-baseline-canvas.log；查看 female-scaled.png 确认按钮文案回到按钮内、左卡标题与说明分离、右标题不再被地图遮挡。用户编辑器实际画面仍待重启播放验收。无协议或服务器变更，无新增依赖；人工代码审核待完成。

2026-09-25 排行空引用回归：用户截图定位 TutorialEntryPage.FetchRanking 初始 SetRanking 调用。加入视图缺失时拒绝发请求、返回时视图失效丢弃并允许重试、Update 重建热重载丢失的大厅视图；移除只赋值未使用 confirm 字段。隔离引擎 missing-view 回归通过，20状态×2尺寸渲染通过，日志 .artifacts/ui06-ranking-null.log。实际编辑器热重载人工验收未执行，代码待人工审核。无协议、服务端或第三方依赖变更。

2026-09-25 UI06 准入等待生命周期：独立 admissionRequest/admissionGeneration/admissionBusy；取消不再污染核心资料、排行和进度代次。8秒超时显示真实未入队说明且可重试，重复请求拒绝，后台/停用/核心恢复中止原检查。未接UI07队列、ready句柄、原局恢复，服务器仍明确MODE_LOCKED。隔离引擎取消隔离/重复请求/缺失视图断言和20状态×2尺寸渲染通过，日志 .artifacts/ui06-admission-lifecycle.log；真实弱网与人工点击验收未执行，代码待审核。无服务器或协议变化，无新增第三方依赖。用户确认UI07资源目录已存在，本批未制作UI07页面。

2026-09-25 UI06 功能开关接入：lobby/open新增6个模块能力及独立原因；客户端每次核心快照重建能力，缺字段保守不可用，服务enabled但客户端无路由也不跳空页。15项API测试通过（含客户端伪造功能开关不生效），隔离引擎20状态×2尺寸通过（含关闭原因、缺字段、未实现路由断言），日志.artifacts/ui06-features.log。各完整模块本身仍未实现。本批仅本地验证，未部署云端，人工审核/真机验收未执行。无新增依赖或素材。

2026-09-28 UI07视图基础：输入为“根据文档开发下一步”，依据UI06对接清单、UI07说明/布局/参考契约与local-test-v0，先记录验收和缺失正式协议。AI产物：MatchView/MatchSeats、独立编辑器预览、布局导入器、8套生成布局和7张既有素材副本、引擎行为/渲染检查及任务文档；未新增网络接口。团结1.10.4隔离编译与9情形×两尺寸检查通过，18张截图，最终进程退出0；原始日志.artifacts/ui07-view-final.log。人工修改/审核未发生，待审核。首次沙箱引擎未产生日志，终止本次挂起进程后在许可环境重新验证；未修改用户正在运行的主工程进程。正式匹配/恢复、客户端与微信构建、真机及人工验收未执行；无部署/提交/推送。Git基线、输入摘要、输出及文档哈希见.artifacts/ui07-view-evidence.json。

2026-09-28 历史欠项续做：用户要求“之前的步骤有什么没有完成的也要继续完成”。先复核UI01–UI07和平台记录，将旧路由/内存状态纠正并建立docs/tasks/remaining-work.md。AI修改UI04账号/服隔离草稿、带哈希的不可变操作日志、状态查询与30秒自动恢复限制、页面代次/后台请求清理、返回确认遮罩/输入焦点、应用内导航去重；开发协议recovery_version=1及服务端原子重名/存储失败回滚；UI06新增按逻辑像素排列的紧凑大厅与可滚动模态，复用原事件与离线许可。19项API/模拟测试通过；团结1.10.4 UI04恢复逻辑与4张渲染、UI06小屏14张/桌面40张、UI07回归18张通过，最终退出0。日志：.artifacts/character-recovery-api.log、previous-steps-final.log、ui04-recovery-final.log、ui06-compact-final.log。初次Python临时目录被沙箱ACL拒绝，隔离引擎首次缺UI04布局和新脚本导入短暂报错，补齐后最终验证通过；不把初次失败标成功。微信实际预检AppID/SDK ready，地址/包内登录/启动场景blocked，无构建。新恢复服务尚未部署云端，新客户端遇旧服务禁止创建/进入，需同步更新服务。未执行真实断包/真人完整流程/手机/客户端或微信构建、云端部署、Git提交推送；人工修改和代码审核未发生，待审核。Git基线、输入摘要、文件/日志/截图哈希记录.artifacts/previous-steps-evidence.json。


2026-09-28 UI03续做：用户输入“继续实现吧”，依据UI03说明、local-test-v0与历史欠项先记录验收。AI产物：ServerListCatalog、ServerListView、ServerCardButton、ServerSelectPage.Layout及页面接入、ServerListChecks、任务/欠项文档。虚拟两列列表、异常响应/状态许可、失效选择提示、生命周期和安全区紧凑布局已实现。隔离引擎ServerListChecks.Run逻辑断言及6状态×3尺寸渲染通过，18张截图，最终退出0，日志.artifacts/ui03-list-final.log；初次脚本导入临时编译错误保留在ui03-list.log，最终复跑无CS错误。未修改协议/服务端，未执行网络故障端到端、真机、客户端/微信构建、部署或Git提交推送。人工修改/审核未发生，待审核。Git基线、输入摘要及源码/文档/日志/截图哈希见.artifacts/ui03-list-evidence.json。


2026-09-28 UI02生命周期续做：输入为“那继续补齐”。依据UI02第5/6/8节与现有开发协议，先写docs/tasks/UI02-lifecycle.md验收。AI修改LoginPage模态事件入口和LocalApiTest请求代次、后台/停用失效、恢复重读并清同意、重复登录/路由保护、会话字段验证及409协议更新提示。工具LoginLifecycleChecks在隔离团结引擎中验证模态隔离、关闭保留同意、重复请求、旧代次拒绝、后台/停用与非法会话，通过，进程退出0；日志.artifacts/ui02-lifecycle.log无CS编译错误。没有修改服务端或协议，没有新增依赖。未执行真实HTTP断包/409端到端、微信认证、手机适配验收、客户端构建、部署、Git提交推送；人工修改/审核未发生，待审核。Git基线与文件哈希见.artifacts/ui02-lifecycle-evidence.json。


2026-09-28 UI02阅读/小屏续做：用户要求“继续补齐没完成的”。按UI02第6/10节先记录验收，再实现PolicyReader普通文本滚动、文档位置/版本隔离、失败重试及LoginPage.Layout紧凑安全区布局；修改LoginPage和LocalApiTest传递既有测试协议版本并复用状态，未改网络协议或服务端。LoginReaderChecks及登录生命周期回归通过，4状态×4尺寸16张渲染；最终.artifacts/ui02-reader-verified.log无CS错误，退出0。首次新脚本导入临时编译错误留存ui02-reader.log，不标为初次无错误。未执行真机/真实HTTP/正式认证/客户端或微信构建/部署/Git提交推送。人工修改/审核未发生，待审核。基线及源码、文档、日志、截图哈希见.artifacts/ui02-reader-evidence.json。

2026-09-28 资源HTTPS实际部署完成：用户明确授权，tools/deploy.ps1新增resource-https入口（限定既有主机），调用tools/resource-https.sh。安装Ubuntu仓库Caddy，原配置备份/etc/caddy/Caddyfile.before-resources，新增resources.d/civilization-reset.caddy；静态根/srv/civilization-reset-res，仅health.txt公开，无业务反代。证书签发成功，Caddy自动管理续期（尚未经历实际续期周期）。公网curl默认验证证书成功，health.txt=200、HTTP=308、根目录=404；原8787 health正常。首次运行尾部CRLF导致非零退出，修正为Base64传输后重复执行成功。日志.artifacts/resource-https-setup.log与resource-https-final.log；未上传游戏包、未修改微信后台、未核实备案，未完成微信真机验收。人工审核待完成。


2026-09-28 UI04小屏续做：输入“那你继续”，依据UI04第5/6/8节与local-test-v0先写验收。AI产物CharacterPage.Compact、CharacterPage布局/完成输入事件接入、CharacterCompactChecks及文档。复用原InputField、草稿和业务逻辑；紧凑滚动表单、角色摘要、锁定与返回确认，已知原生键盘区域避让。隔离团结8状态×3尺寸24张紧凑渲染及既有CharacterRecoveryChecks（4张）通过；最终.artifacts/ui04-compact-final.log无CS错误，进程退出0。初次导入临时报错留存在ui04-compact.log。未执行真实IME/键盘/触控/DPI、微信SDK编辑浮层、真实HTTP、客户端/微信构建、部署、Git提交推送。未修改服务端或协议，无新增依赖。人工修改/审核未发生，待审核。基线与文件哈希见.artifacts/ui04-compact-evidence.json。


2026-09-28 UI01及文档补齐：用户要求“那你补一下”，依据UI01说明/绑定先记录验收。新增BootStatusPage宿主快照视图、八状态、已知/未知进度、进入与动作锁、retry_after_ms、缓存帮助、滚动说明与安全区紧凑布局；BootPage运行时接入本地ready入口。测试fixture不进入正常业务状态，不新增网络协议。未接真实更新服务/平台更新/超时重试与资源缓存校验；非ready高保真装配及动效仍待补齐。创建acceptance-status统一清单，修正旧UI05测试范围、AppID、资源HTTPS与业务HTTPS记录。

隔离团结BootStateChecks.Run通过：8状态×3尺寸24张截图，进度/快照隔离/操作锁/重试等待/帮助遮挡/触点/长文案滚动断言；最终日志.artifacts/ui01-states-verified.log无CS错误，进程退出0。首次新脚本导入临时报错且长文案测试样本不足以溢出桌面导致断言失败，增加测试样本后复跑通过，原日志ui01-states.log保留。未运行实际下载/真实更新/HTTP故障/真机/客户端与微信构建/部署/Git提交推送；人工修改/审核未发生，待审核。Git基线与源码/文档/日志/截图哈希见.artifacts/ui01-states-evidence.json。

2026-09-28 已上传本次WeChat导出的2个远程资源至res.likebing.asia根目录，文件名/哈希见.artifacts/wechat-resource-upload.log；远端SHA256与本地一致。开发工具导入client/Builds/WeChat/minigame。未提交微信代码包，未执行真机验收；手机登录仍待适配。


2026-09-28 GitHub补同步：用户明确要求补推此前累计修改，并持续在每轮检查后提交推送。按文件清单检查UI01–UI07客户端、运行资源/场景、开发服务/协议、工具及文档；排除本机插件依赖、微信账号/构建配置、编辑器生成日志和缓存。敏感模式扫描未发现明显密钥，无单文件超过90 MiB。提交前复跑19项API测试与5项部署工具单测全部通过；首次沙箱临时目录权限失败，正常权限复跑通过，日志.artifacts/github-sync-api.log与github-sync-tools.log。此前各模块引擎记录按原批次保留，本轮未重新生成客户端或微信构建，也未部署服务。人工审核仍待完成。用户授权与持续同步约定写入AGENTS.md；推送提交号与远端校验由最终交付报告提供。


2026-10-06 统一服务地址：用户要求按下一步执行。依据既有local-test-v0，先写service-endpoint.md验收；AI新增ServiceEndpoint及无秘密资源配置，替换登录/选服/角色/训练/大厅九处URL，增加非法配置短路；更新微信预检与两项Python测试，新增引擎ServiceEndpointChecks。Python测试通过，实际预检设备地址/登录blocked（退出2）；本机启动场景ready，不提交该本机设置。首次临时目录测试遭ACL失败，改为内存文件系统测试生产解析逻辑后通过。启动隔离引擎遭自动审批服务HTTP 403，动作未执行，不宣称C#编译/引擎通过。无部署、客户端/微信构建或真机测试；人工修改/审核未发生，待审核。同步范围限本轮明确文件；哈希见docs/releases/service-endpoint-evidence.json。

2026-10-06同步受阻：git add/commit动作同样在执行前被自动审批服务HTTP 403阻断，本轮未暂存、未提交、未推送；未绕过审批。待审批恢复后执行引擎验证和提交/推送/远端核对。

2026-10-06权限恢复后续验：用户要求继续验证。隔离团结ServiceEndpointChecks.Run实际通过，环境/origin校验、安全路由、默认配置加载、角色/训练/大厅非法配置无网络短路断言通过，进程退出0，日志.artifacts/service-endpoint.log无CS错误。已逐文件核对隔离工程与待提交六个UI源码一致。此前审批失败记录为历史，本轮已解除；仍未执行真实HTTPS联调、微信认证、客户端/微信构建或部署，人工审核待完成。


2026-10-06：完成UI07独立紧凑视图，折叠席位格/立绘，保留权威快照、未知占位、取消许可与模态事件；预览支持尺寸切换，调用方通过SetViewport提供安全区。隔离引擎MatchCompactChecks.Run通过9状态×3尺寸（27张）及原桌面9状态×2尺寸（18张），取消重复意图、锁定失效、长文案滚动、字号/触点、尺寸恢复检查通过；最终日志.artifacts/ui07-compact-final.log无CS错误、退出0。初次测试因500字未超出竖屏高度而滚动断言失败，改为2000字后通过。人工目视审核待完成；AI抽查取消弹窗与竖屏补齐页。未执行微信构建、真实匹配网络、手机触控、完整28状态/34工程用例，正式协议仍待确认。 本批为隔离编辑器验证，不是客户端平台构建；源码及日志哈希见ui07-compact-evidence.json。


2026-10-06 网络诊断：服务器公网与同机临时SSH转发HTTPS各200，Windows/OpenSSL公网直连失败；未执行引擎、平台构建或业务回归（本批仅诊断/文档）。不计公网/微信验收通过。


2026-10-06 资源下载复核：用户提供浏览器health.txt成功截图并要求继续。读取现有game.js引用的两份br资源，服务器通过公网HTTPS完整下载并计算SHA256，与本地导出逐项一致：数据包75484298字节，SHA256 a42f5552d22afba5c7ef7b3efbbc389fcf218078b61952c1ac78fd040b906eca；代码包5204662字节，SHA256 388970268c9257d7cb0d3ec142e204178586b288731aa45145703207313a4e5c。数据包HEAD 200、长度匹配、CORS *。未重新上传或修改生成导出包。此为服务器侧HTTPS完整下载与本地文件对照，不是微信客户端加载或手机验收。
当前源码wechat_preflight实际执行：AppID/SDK/boot_scene ready，device_endpoint/player_login blocked；未执行新构建。旧导出包含UnityPlugin 1.2.91配置，既往customVersion异常尚无新的开发者工具日志可验证，不推断已解决，不升级SDK。下一步需开发者工具加载现有包观察资源与插件错误；正式手机业务链路另需认证契约和业务HTTPS接通。人工审核待完成。


2026-10-06 新导出补传完成：通过tools/deploy.ps1 resource-upload上传487810f42e286002数据包与eb2e0e10a01eac25代码包，远端SHA256校验均OK，服务器侧HTTPS HEAD均200，长度81535807/5208336与本地一致。旧资源保留。Windows直连新资源仍curl35握手失败，与用户开发者工具截图的TLS错误一致；未标记微信启动成功。截图已有插件初始化/wasm编译日志，本次未显示此前customVersion错误，但不视为插件全量验收。未执行构建，使用用户新导出；人工审核待完成。原始日志.artifacts/wechat-resource-refresh.log不提交。


2026-10-06 UI05恢复日志修复：先完整解析并验证候选日志，再赋给活动journal；新增运行ID、操作ID及保存类型校验，保留原文件和有效payload。此前无效候选可能在校验异常后仍留在活动journal，现已消除该路径。隔离团结TrainingStatesRender.Run退出0，新日志校验、原移动/保存策略及状态渲染回归通过；日志.artifacts/ui05-journal-check.log。未进行真实网络/强杀/手机验收，未构建微信包或部署服务。人工修改/审核未发生，待审核。


2026-10-06 本地HTTP恢复闭环：新增两项真实loopback HTTP+临时SQLite测试，覆盖登录/创建/训练、丢弃保存回执后的有序服务重启与重登、原ID结果查询/幂等重发、不同负载冲突、旧令牌/跨账号拒绝、跳过进大厅、重放检查点保存后不降级，以及未发送保存遇重启后not_received/旧runtime拒绝/重新打开。全部21项API及权威模拟回归通过，日志.artifacts/ui05-http-recovery.log。最初编辑脚本因Windows默认GBK读取失败，未修改测试文件，当次仅跑旧19项；显式补丁后实际跑21项通过。未改运行时代码/协议，无需部署；没有执行Unity窗口六步连续操作、真实丢包、进程强杀或手机测试，完成态防降级仍由既有合成权威状态测试覆盖，不宣称完整端到端验收。人工审核待完成。


2026-10-06 UI05进程强杀验证：新增test_training_process.py，spawn独立服务进程与随机loopback端口，复用两条HTTP恢复契约；在已提交和未发送保存场景强制kill测试自建进程，等待退出并以同一临时SQLite重启。验证原结果恢复、重复提交幂等、旧令牌失效、跨账号拒绝、重放状态保留及旧运行失效。全部23项测试通过，日志.artifacts/ui05-process-recovery.log。只强杀测试进程，未触碰用户服务/存档；未模拟事务写入中断电、Unity客户端强杀或真机，不标完整六步窗口验收。无运行时/协议修改，无部署、引擎或平台构建；人工审核待完成。


2026-10-06 六步HTTP连续闭环完成：新增单一连续场景，以v2输入帧和动作依次完成移动、拾取、15秒预警、攻击/反向预警/石化、绕行巡逻及60秒终局，服务端返回learned_steps=1..6及complete。没有注入位置/生命/完成结果；仅测试注入加速单调时钟。随后finished保存、服务重启/重登、原ID查询与幂等重发、大厅准入、重放检查点不降级全部通过。24项API/模拟/服务强杀回归通过；首次脚本在通关后仍等待路径点导致失败，修正测试终止条件后重跑通过。日志.artifacts/ui05-full-flow.log和ui05-full-flow-final.log。本步骤完成范围为开发协议的六步HTTP闭环；Unity窗口连续操作、客户端强杀和真机仍待验收。无运行时/协议修改、无部署或构建。人工审核待完成。


2026-10-06 UI05坏日志入口锁完成：读取失败置recoveryBlocked，恢复检查点按钮禁用，OpenRuntime及Save入口同步拒绝；返回角色出口保留。隔离引擎实际执行Initialize坏JSON路径，验证无活动journal、OpenRuntime同步退出/无请求、恢复按钮禁用和文件原样保留。原日志校验、移动、保存策略、交互及15状态渲染通过；.artifacts/ui05-entry-lock.log退出0，无CS错误。此前仅隔离日志赋值仍允许从错误页开启新训练，本次补齐该入口。未部署/构建/真机，人工审核待完成。


2026-10-06 全量欠项复核与UI05健壮性：用户要求补全部欠项；异步询问FD1.0/架构v4.2及正式契约本地路径，当前未收到。修复训练响应坏JSON/空对象/非法范围/NaN快照导致异常或污染；失败保持旧快照并离线冻结。修复focus/pause交错覆盖前台状态，后台禁止打开/保存，后台已确认保存保留日志，前台按原ID继续查询。隔离团结TrainingStatesRender.Run正常快照/异常/生命周期/后台回执/坏日志入口及原移动/交互/保存策略/15状态渲染均通过，退出0，无CS错误。更新acceptance-status总清单及资源/预检过时记录。未执行真实网络、Unity窗口全流程、平台构建或手机；无协议变更和部署；人工审核待完成。


2026-10-06 按已有绑定补UI05五类提示：保存中、退出保存、跳过保存、训练加载与恢复失败，按真实busy/journal/kind覆盖复用模板文案；等待按钮禁用，坏日志不开放恢复。隔离引擎逐项断言标题与按钮，原快照/生命周期/日志/移动/保存策略及15状态渲染回归通过，日志.artifacts/ui05-waiting-states.log退出0。新增状态为组件断言，未逐一导出新增截图，不宣称完整24态或真机验收。用户明确后续补正式规格，本轮无接口扩展、无部署/平台构建；人工审核待完成。


2026-10-06 UI05扩展状态渲染及角色服务部署：新增五类状态×桌面/640小屏共10张真实运行渲染；AI查看小屏发现恢复按钮低对比及busy仍显示旧查询提示，改深色按钮文字、busy不覆盖过期notice，重跑引擎退出0，原回归通过，复看恢复失败截图可读。随后用户报告角色入口缺恢复信息，确认本机8787为SSH隧道、云端旧app缺恢复扩展。先SQLite backup保留原库，再tools/deploy.ps1 deploy -PushLogs，运行e8c2878bba7f4b699eb9c5a7319cd84a本地/远端22项测试及health通过；同一隧道新临时开发会话验证recovery_version=1/account_scope存在，不输出凭证或创建用户角色。首次备份命令引号失败未执行，stdin修正后备份成功。用户需重启播放重新登录；人工游戏入口复验仍待用户反馈。无微信构建，人工代码审核待完成。


2026-10-06 UI01不确定进度完成：checking/未知总量下载显示裁切移动光段，不改变快照或伪造百分比，帮助页隐藏；已知进度/校验/激活行为保持原规则。隔离引擎验证两个时刻位移、未知进度、进入锁、帮助隐藏及八状态三尺寸渲染，退出0；AI查看640检查态截图。正式更新服务、下载缓存、超时重试服务接入及非ready美术装配仍待完成，未验收手机/平台更新，人工审核待完成。


2026-10-06 UI01客户端视图整板块：复用原始UI01素材新增异常/更新底板、主次按钮及Filled进度条，保留背景品牌层，桌面与小屏适配；新增独立UI01开发预览（八状态、尺寸、未知总量、请求等待、意图记录，不联网）。隔离团结BootStateChecks.Run退出0：八状态×三尺寸，快照隔离、进度边界/未知光段、帮助阻断、重试等待、全部状态请求锁、素材/Filled断言及预览创建销毁通过。AI查看桌面断线、640检查态及390竖屏断线截图。正式下载/校验/缓存、实际超时重试、平台更新与真机未验收；不是正式热更新完成。无协议变化、部署、平台构建或新增外部依赖；人工审核待审核。


2026-10-06 UI01收尾：版本快照显示、B/KB/MB资源大小、桌面710×205更新区域、减少动态开关与1.2秒往返光段已补齐。修复独立预览未执行BootPage布局导致超宽背景黑边；预览/测试现在复用运行布局刷新。BootStateChecks八状态×五尺寸（含2340/2400超宽与48边距）通过，新增版本/单位/减少动态/安全范围/长文滚动保持检查，退出0；AI复看超宽校验图，黑边已消除。BootEntryChecks在隔离引擎播放模式调用真实按钮绑定，维护阻断、ready转UI02、连点仅一个登录页通过，退出0。未运行服务请求或平台构建。Windows computer-use窗口恢复失败（failed to activate captured window），真实编辑器鼠标点击未验收；真机/性能/压缩与人工视觉审核仍待完成。现有素材/客户端逻辑可独立完成的本轮项已落地；正式版本/下载/校验/缓存/平台服务及真实超时重试待契约。装饰淡入/弹窗缩放/进度缓动为参考建议，本轮未增加，保留直接状态切换；不宣称逐像素复刻。人工审核：待审核。


2026-10-06 UI01轻量动效：补250ms首屏淡入、150ms遮罩、180ms面板0.97→1、150ms下载填充追随；回退立即钳制，不超过真实进度；减少动态直接终态。按钮按下文字下移2px、释放/离开/禁用恢复，原SpriteSwap保留。小屏版本页脚原与底板重叠，本轮缩短面板留出独立页脚。八状态×五尺寸回归退出0，新增进度插值/回退/减少动态、按下/释放/禁用回调断言通过；编辑模式不自动触发OnDisable，测试修正为反射调用生命周期后通过。首轮资源导入出现临时CS0246，最终ui01-motion-verified.log无CS错误并PASS。AI逐态查看桌面/640小屏总览（16张），未发现主要内容与按钮重叠；不是逐像素参考稿一致认证。用户截图已证明UI01→UI02真实操作成功；其他真实鼠标、真机、性能及服务接入仍未验收。无协议变更、部署或平台构建。人工审核待审核。


2026-10-06 UI02客户端开发板块：补登录等待/分阶段提示/旋转指示与后台入口锁，成功500ms展示后以原代次再次校验并只跳转一次；本地网络/超时/失效/未知失败映射受控弹窗，取消返回、受限/不支持提供帮助；409清旧测试同意，协议加载/失败可关闭、重试，配置错误不永久停留加载。focus与pause联合判断避免提前恢复。保留正式协议不可用保护，不新增正式接口。新增十状态独立预览，数据明确测试、不联网；修复忙碌按钮淡化、旋转指示压字、小屏提示对比度、失败弹窗尺寸、短正文多余滚动条及重试白字。复用既有返回/重试素材。LoginModuleChecks.Run十状态×三尺寸、原四阅读态×四尺寸及生命周期回归通过，退出0；覆盖等待阻断、返回/取消/帮助、阅读位置/版本、暂停与失焦交错、重试对比度。AI查看十态桌面/小屏总览及最终竖屏失败图。500ms真实HTTP成功导航、HTTP409/断包/超时、微信SDK与真机未执行；未部署或平台构建。人工审核待审核。


2026-10-06 UI02反馈收尾：未勾选登录应用既有checkbox_attention及小屏橙色提示，重新勾选/重载清提醒；UI02动态/预制体按钮与阅读器返回/重试、紧凑按钮增加2px文字按下/释放反馈，登录独立LoginLabel显式绑定。LoginModuleChecks新增attention素材与真实登录标签按下/恢复断言，十态三尺寸及原阅读器/生命周期回归退出0。AI逐项查看十态390竖屏及单独协议失败图，无主要按钮/正文遮挡。实际HTTP故障注入脚本创建并启动命令被自动审批拒绝，原因仅blocked by policy，脚本未创建、HTTP成功/409/断连/超时测试未运行；没有绕过拒绝。实际预览鼠标仍未验收。无协议/服务部署/平台构建变更。人工审核待审核。
