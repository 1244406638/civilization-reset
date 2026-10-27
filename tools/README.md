# 工具

2026-10-27网络恢复检查：隔离工程Assets/Editor复制TrainingNetworkChecks.cs和既有TrainingMotionChecks.cs，执行TrainingNetworkChecks.Run，使用本机TCP故障注入验证7种训练重传路径（含真实8秒超时）；不连接玩家账号，不修改服务数据。BootstrapHttpChecks.Run使用专用空场景，以-batchmode -nographics执行，覆盖16种启动HTTP/断网/恢复场景。桌面包附加--cr-network-trace时只输出脱敏路由组、状态和耗时；不用此参数时只记录连接错误。禁止将凭证、完整请求或响应加入诊断。

FD25：`operations-identity.py`创建仓库外凭证哈希配置；后台启动/权限/测试见 `docs/tasks/FD25-admin-runbook.md`。无默认账号，不纳入当前公开游戏服务部署包。

FD05昵称审核：CR_NICKNAME_RULES指向仓库外只读JSON，结构见tools/examples/nickname-rules.example.json（仅结构示例，不是正式词库，不自动部署）。精确词和包含词均NFKC/trim/casefold；配置损坏失败关闭、原创建操作ID可重试。没有配置时开发服务只做格式检查，不能作为正式内容审核。新角色显式保存G01新手初始记录；旧完成存档在新记录未启动时沿用旧路由。角色回归使用CharacterRecoveryChecks.Run；基础外观公平性用gameplay.test.ts和movement.test.ts的服务器行为检查。

微信配置准备：`./tools/deploy.ps1 -Action wechat-config -ServerHost 193.112.177.60`从本机小游戏配置提取唯一AppID，在既有服务准备禁用配置及systemd路径；不生成、传输或重置AppSecret，已有配置不覆盖。服务器秘密另存`/etc/civilization-reset/wechat-appsecret`，ubuntu可读0600，不入Git/发布包。需真实密钥、已确认法律版本及客户端平台接入后再启用。`test_wechat_auth.py`已加入统一部署测试、源码白名单与回退备份；测试不访问真实微信。

Windows教学地图专项：隔离工程复制DesktopDevelopmentBuild到Assets/Editor、DesktopEntrySmoke到Assets/Game后，以-executeMethod DesktopDevelopmentBuild.RunTrainingValidation构建。该方法只在.artifacts工程可执行，使用8790回环地址、TrainingFlowQA产品存储及desktop-training-check输出，不覆盖用户desktop-entry包。独立LocalServer使用独立SQLite；运行包时传--cr-entry-smoke --cr-map-smoke，验证真实HTTP地图暂停/恢复和窗口缩放，再跳过进入大厅。此自动验证不代表真人完整教学验收。

- protocols/：协议定义唯一来源；格式待架构规范确认。
- codegen/：从协议生成客户端 C# 和服务器 TypeScript 类型。
- dev/：开发环境检查和启动。
- build/：构建、版本清单和交付打包。
- loadtest/：机器人与独立连接压测。

上述规划目录部分仍为占位；现已提供以下工具。

## FD00规则生成与验证

`python -B tools/codegen/generate_rules.py`从`tools/protocols/fd1-rules-v1.json`生成C#/TypeScript共同定义；`--check`只检查，不写文件。生成文件不可手改。`python -B tools/tests/test_rules_codegen.py`验证生成一致性及非法配置；`node --test server/tests/round-timeline.test.ts`使用已提供Node 24运行服务器时间轴测试，不安装或升级依赖。隔离团结工程复制生成C#到Assets/Game/Network及`tools/RulesBaselineChecks.cs`到Assets/Editor，执行`RulesBaselineChecks.Run`。仅内部规则/编译验证，不代替客户端构建或联机验收。

## UI07 视图资源与验证

历史欠项回归入口：服务端在 `server/local` 运行 `python -B -m unittest -v test_api`；`tools/CharacterRecoveryChecks.cs`、`tools/LobbyCompactChecks.cs`与既有LobbyRenderChecks/MatchRenderChecks放入隔离工程Assets/Editor，同步当前客户端源码/资源后执行 `PreviousStepsChecks.Run`。可单独执行 `CharacterRecoveryChecks.Run` 或 `LobbyCompactChecks.Run`。这些检查使用fixture与隔离文件，不连接云端；UI04检查输出 `ui04-recovery`，小屏输出 `ui06-compact`。不要在用户正在使用的主工程中运行批量测试。

使用既有 Python 运行 `python -B tools/import_ui07_layout.py`，从已归档UI07资源生成8套支持布局；按SHA-256复用相同UI06图片，仅复制新增素材，不导入效果图。输出位于 `client/Assets/Resources/UI07`，生成文件不要手改，修改导入器后重新生成。

`tools/MatchRenderChecks.cs` 是团结编辑器检查入口。将其放入隔离验证工程的 `Assets/Editor`，同步本项目 `Assets/Game/UI`、所需Resources（UI06、UI07及GameUI字体）和纹理导入器；使用原有引擎版本以 `-batchmode -quit -projectPath <隔离工程> -executeMethod MatchRenderChecks.Run -logFile <日志>` 执行。截图输出到隔离工程上一级的 `ui07-states`；仅验证视图与事件，不联网、不构建发布包。主工程的 `Civilization Reset > UI07 开发预览` 菜单用于人工查看，测试数据不连接大厅。

## 一键流程

在仓库根目录 PowerShell 执行，需要 Python 3、Git、OpenSSH。默认优先使用本机 Codex 附带 Python，也可传 `-Python <解释器路径>`。

```powershell
# 测试、打包、压缩、生成证据
./tools/deploy.ps1 -Action package
# 测试、打包、压缩、上传、校验、解压、远端测试、重启、健康检查、清理、日志推送
./tools/deploy.ps1 -Action deploy -ServerHost <服务器IP> -PushLogs
# Git HEAD 的源码 ZIP，不包含未提交文件
./tools/deploy.ps1 -Action source
# 当前分支已有提交推送到 origin 同名分支，不自动提交、不强推
./tools/deploy.ps1 -Action push
```

部署使用固定 ubuntu 用户、`/home/ubuntu/civilization-reset-test` 及已安装的同名 systemd 服务，需要已配置的 SSH 密钥、known_hosts，以及 sudo -n 重启该服务的权限。远端依赖系统 python3、tar、sha256sum、flock，不安装新依赖。首次安装和正式房间服务不在本工具范围。

服务包仅包含 app.py、test_api.py，测试和打包使用同一文件快照；失败立即中止。远端锁阻止同时部署，健康检查失败恢复旧 app 后重启，回退失败也返回失败。SSH 中断后需核对实际服务状态，不能凭客户端超时认定已回退。

删除只清理本次远端压缩包与 stage 目录、本次成功部署的本机运输包；保留本机 `.artifacts/<run-id>/` 证据、源码快照和原始日志，以及远端 `deploy-runs/<run-id>/previous-app.py` 回退文件。上传中断或进程强制终止可能残留本次包，需人工核对后清理。不提供删除工程或整个服务的命令。

evidence.json 记录 Git 提交、脏工作区、文档哈希、引擎版本、协议、文件和包 SHA-256、时间、步骤退出码、未执行客户端构建和待人工审核状态。服务包来自工作区，以哈希为准；源码 ZIP 来自 HEAD。

`-PushLogs` 只通过 SSH 上传结构化摘要至本次远端目录，不上传原始日志或凭证；失败整体返回失败。本机摘要包含日志上传结果，远端副本不包含上传自身的结果。原始输出仅保存在本机 .log。

AI 开发遵循 AGENTS.md，提交前人工维护需求状态、AI_USAGE、THIRD_PARTY_NOTICES 和 BuildManifest；文档哈希用于追溯，不代表内容已经审核。微信构建入口、平台版本及正式日志平台仍待确认。

测试：`python -B tools/tests/test_deploy.py`。启动本机服务用 start-local-server.ps1；隧道用 connect-cloud-test.ps1。验收见 docs/tasks/deployment-tools.md。

## 微信构建准备检查
运行 `python tools/wechat_preflight.py` 生成 `.artifacts/wechat-preflight.json`。检查AppID格式、SDK依赖、loopback地址、登录占位和启用首场景；不执行构建、不输出平台标识/密钥。退出码2表示存在阻塞，0仍需人工审核和真实构建。详见docs/tasks/wechat-build-readiness.md。


## UI03列表回归
将 ServerListChecks.cs 复制到隔离团结工程 Assets/Editor，并同步当前客户端UI代码和UI03/GameUI资源；以 `-batchmode -quit -executeMethod ServerListChecks.Run` 执行。覆盖数据/选择校验、1000项虚拟滚动、防拖动误选、状态与生命周期，以及6状态×3尺寸渲染。截图输出调用工作目录下 `.artifacts/ui03-list/`；不代表手机或网络端到端验收。


## UI02登录生命周期回归
将LoginLifecycleChecks.cs放入隔离工程Assets/Editor，同步当前UI代码与UI02/GameUI资源，以 `-batchmode -quit -executeMethod LoginLifecycleChecks.Run` 执行。检查模态、重复操作、请求代次、后台/停用和会话校验，不发送认证请求，不代替真实网络端到端。


## UI02协议阅读与适配回归
隔离工程同步UI02/GameUI资源与UI代码，将LoginReaderChecks.cs和LoginLifecycleChecks.cs放入Assets/Editor，执行 `-batchmode -quit -executeMethod LoginReaderChecks.Run`。检查阅读状态、模态、字号/触点、桌面恢复及登录生命周期，渲染4状态×4尺寸至隔离工程同级ui02-reader目录；不替代真机或真实认证验收。

资源HTTPS配置：./tools/deploy.ps1 -Action resource-https -ServerHost 193.112.177.60。仅配置已授权res.likebing.asia静态站，不上传构建或代理业务API；证据见docs/tasks/https-setup.md。


## UI04紧凑角色页回归
隔离工程同步当前UI源码及UI04/GameUI资源，将CharacterCompactChecks.cs和CharacterRecoveryChecks.cs置于Assets/Editor，运行 `-batchmode -quit -executeMethod CharacterCompactChecks.Run`。执行恢复回归、8状态×3尺寸渲染与输入/模态/键盘视口模拟；输出隔离工程同级ui04-compact和ui04-recovery目录，不等于真机键盘或网络验收。


## UI01状态视图验证
隔离工程同步UI源码及UI01/GameUI资源，将BootStateChecks.cs放入Assets/Editor，执行 `-batchmode -quit -executeMethod BootStateChecks.Run`。验证八状态视图、进度边界、事件锁和3尺寸渲染，输出隔离工程同级ui01-states目录。fixture不代表真实下载服务或平台更新验收。

微信资源上传：./tools/deploy.ps1 -Action resource-upload -ServerHost 193.112.177.60，读取当前导出game.js的两项哈希，上传对应br资源并校验SHA256；不上传小游戏代码包。


## 业务服务地址配置
见docs/tasks/service-endpoint.md；Resources/ServiceEndpoint.json分别配置编辑器和player origin。运行 `python -B tools/tests/test_wechat_preflight.py` 检查预检逻辑；隔离引擎导入ServiceEndpointChecks.cs后以 `-executeMethod ServiceEndpointChecks.Run` 验证地址与无网络短路。2026-10-06权限恢复后，引擎检查实际通过。


## UI07紧凑匹配视图回归
隔离工程同步UI源码和UI07/GameUI资源，将MatchRenderChecks.cs和MatchCompactChecks.cs置于Assets/Editor，执行 `-batchmode -quit -executeMethod MatchCompactChecks.Run`。输出同级ui07-compact（27张）与ui07-states（18张）。编辑器UI07开发预览可切换桌面、640×360、844×390安全区与390×844；不发送网络请求。


## UI05服务进程强杀恢复
运行 `python -B -m unittest discover -s server/local -p "test*.py" -v` 包含独立spawn服务强杀恢复测试。仅kill测试自己创建的进程，使用随机loopback端口和临时SQLite；不等于Unity客户端强杀或事务中断电测试。


### UI01客户端视图验收
团结菜单 `Civilization Reset → UI01 开发预览` 使用独立预览场景，可切换八状态、三尺寸、未知下载总量与请求等待；操作只记录意图、不联网。`BootStateChecks.Run` 需在隔离工程同时放入客户端UI源码、BootViewPreview编辑器脚本及Resources素材；检查八状态×三尺寸、帮助/请求锁和进度裁切并导出截图。不是平台构建或真实更新服务测试。


UI01收尾检查：BootStateChecks.Run覆盖八状态×五尺寸、安全范围、版本、资源大小和减少动态；BootEntryChecks.Run在隔离工程播放模式验证真实按钮到UI02的单次跳转，命令须使用-batchmode且不加-quit（测试自行Exit）。独立预览提供减少动态开关，测试数据不连接服务。


UI02验收：`Civilization Reset → UI02 开发预览`提供十状态和三尺寸，不连接认证服务、不保存同意记录。隔离团结工程执行`LoginModuleChecks.Run`，需客户端UI源码、Resources及LoginReaderChecks/LoginLifecycleChecks；导出ui02-module十态三尺寸并回归阅读器和生命周期。真实SDK/HTTP网络时序验收仍单独记录。


## FD01启动HTTP检查
隔离工程同步客户端UI源码、Resources/BootstrapConfig.json与UI01/UI02资源，复制tools/BootstrapHttpChecks.cs到Assets/Editor，以不带-quit的批处理执行BootstrapHttpChecks.Run。测试自建127.0.0.1:18791故障服务，15项用例结束自行退出；不在用户主工程运行。BootStateChecks.Run现覆盖10态×5尺寸；BootEntryChecks的状态路由部分是脱离网络控制器的视图夹具，真实启动由BootstrapHttpChecks覆盖。服务端新增测试随test_api.py打包部署。


## FD02资源验证

`tools/ContentChecks.cs`复制到隔离工程Assets/Editor，`client/Assets/Game/Content`复制到Assets/Game/Content，用既有团结版本执行`-batchmode -executeMethod ContentChecks.Run`（不加-quit，PlayMode测试结束自行退出）。日志指定`.artifacts/fd02-verified.log`，缓存QA目录位于`.artifacts/fd02-cache-*`。测试只连127.0.0.1:18792，临时RSA私钥不落盘；真实资源发布另行配置，不能拿QA字节当游戏包。Python回归：`python -B -m unittest discover -s server/local -p "test*.py"`。协议见`protocols/content-manifest-v1.md`。


## FD03会话验证

`python -B -m unittest discover -s server/local -p "test*.py"`验证服务端。隔离团结工程复制当前UI源码与`LoginHttpChecks.cs`/`AuthHttpChecks.cs`到Assets/Editor：原登录回归执行`LoginHttpChecks.Run`；真实服务联调先以`LocalServer(("127.0.0.1",18793))`启动独立内存服务，再执行`AuthHttpChecks.Run`。两者使用-batchmode，不加-quit，测试自行退出。Auth创建唯一QA身份/角色，只连18793；服务不得使用用户数据库。自动续期截止时间由测试反射注入，HTTP及UI路由真实运行，非真机后台验证。


## FD04选服验证

隔离团结工程同步UI源码及`ServerHttpChecks.cs`/`ServerListChecks.cs`：前者`-batchmode -executeMethod ServerHttpChecks.Run`覆盖13种真实回环HTTP场景并自行退出；后者`-batchmode -quit -executeMethod ServerListChecks.Run`验证推荐/最近规则及8态×4尺寸，截图`.artifacts/ui03-list`。FD03的`AuthHttpChecks.Run`已扩展到20项真实API断言（18793独立内存服务），增加从推荐页准入到UI04及最近记录校验。Python回归现33项。均不等同正式服/微信构建。


FD05昵称验证：python -B -m unittest discover -s server/local -p "test*.py"（34项）；隔离团结工程同步CharacterPage.cs、CharacterPage.Compact.cs及Assets/Editor/CharacterRecoveryChecks.cs，以-batchmode -quit -executeMethod CharacterRecoveryChecks.Run执行，覆盖Unicode/NFKC/长度/计数和既有角色恢复。原始日志、4状态图片保留.artifacts，非客户端构建。


FD05世界档案：test_api.py最终37项覆盖新REST、并发新旧创建、事务中途失败、旧存档迁移/冲突、陈旧写者保护；另test_training_process.py 2项。CharacterRecoveryChecks新增世界档案校验与UID渲染；AuthHttpChecks实际开发API验证为23项断言。deploy.ps1增加停服后备份previous-state.sqlite3（0600），候选服务先迁移真实库；迁移/健康失败恢复备份。固定数据库/var/lib/civilization-reset-test/state.sqlite3，不适用于其他部署布局。不得把备份或原始日志提交Git。


FD06：服务端unittest discover共41项，打包test_api.py共39项。AuthHttpChecks.Run在独立18793 Python服务验证28项（含故障18794端点、FD06训练/大厅恢复）；CharacterRecoveryChecks.Run增加统一恢复作用域和路由校验。测试使用隔离团结工程，不是客户端构建或微信验收。


FD07进度：Python unittest discover共44项，打包test_api.py共42项；AuthHttpChecks.Run扩展到35项真实API断言（独立18793服务和隔离团结工程），需同步TutorialProgressClient.cs与.meta。进度适配层尚未挂入旧训练流程；测试通过不表示三组交互或构建验收完成。


FD07实际训练：unittest discover现48项；部署包test_api.py为46项。隔离团结工程同步TrainingPage*.cs（含Groups与meta）、TutorialEntryPage及TrainingStatesRender.cs/AuthHttpChecks.cs；TrainingStatesRender.Run使用-batchmode -quit，新增回血/采集/提交桌面和640渲染及地图快速关闭断言；AuthHttpChecks.Run连接18793独立内存服务，不加-quit，自行退出，现40项断言。截图与原始日志保留.artifacts，不提交。


FD07配置/设置验证：Python discover现49项（test_api.py47项+进程2项）。隔离团结工程执行TrainingStatesRender.Run及LobbyCompactChecks.Run（-batchmode -quit），后者9态×2尺寸含设置在线/离线按钮。AuthHttpChecks.Run连接独立18793服务，44项真实API断言，自行退出。同步TutorialProgressClient.cs、TrainingPage.cs、LobbyView.cs和相应测试；配置不兼容测试为注入异常快照，非修改实际服务参数。


FD08聚合验证：Python discover51项（test_api.py49项+独立进程2项）；AuthHttpChecks.Run在隔离团结工程对18793独立API验证48项断言，LobbyCompactChecks.Run覆盖9态×2尺寸。同步TutorialEntryPage.cs、LobbyView.cs及测试脚本。原始日志fd08-http.log、fd08-render.log和截图位于.artifacts；不代表客户端构建。


FD09内部调度验证：node --test server/tests/match-coordinator.test.ts server/tests/round-timeline.test.ts（21项）；Python tools/codegen/generate_rules.py --check及tools/tests/test_rules_codegen.py（3项）。隔离团结工程同步生成RulesGenerated.cs和RulesBaselineChecks.cs，执行-batchmode -quit -executeMethod RulesBaselineChecks.Run。日志fd09-matching-tests.log/fd09-rules-engine.log留在.artifacts。本轮未改变Python接口或部署入口，不执行无关服务部署，不表示公网匹配可用。


## FD09房间联调增量

旧版“两文件/无新增依赖”范围由本段扩展：deploy.ps1现按deploy.py的明确FILES清单打包Python桥接、TS房间/生成规则、package.json/锁文件及固定运行时安装器。远端私有runtime安装Node24.16.0，房间不可变release安装ws8.22.0；仅loopback监听，由现有API代理/room，沿用SSH隧道，无公网端口新增。下载按固定官方摘要校验，不使用latest，不安装可选原生扩展。Python服务通过同目录room-config.json启动子进程（非秘密配置，不入库）；源码开发可设置CR_ROOM_NODE到固定Node程序。未配置时房间不可用。

本机在server目录以pnpm11.25.0 install --frozen-lockfile --ignore-scripts恢复依赖；node --test server/tests/*.test.ts，真实HTTP测试需CR_TEST_PYTHON指定Python程序。CR_ROOM_NODE指定Node后运行server/local/test_room_bridge.py。团结隔离工程使用RoomHttpChecks.Run，需18793独立内存QA API启用房间子进程，不连接用户数据库；9项断言验证实际ClientWebSocket。正式玩法、完整构建、微信与公网WSS仍另行验收。


FD10：python -B tools/codegen/generate_map.py生成，--check只验证。node --test server/tests/movement.test.ts验证地图/移动；room-http.test.ts扩展真实方向输入与重连位置。部署清单增加movement.ts和map-generated.ts。团结RoomHttpChecks现12项断言并截图，需要独立图形编辑器（隐藏窗口、不加-batchmode），帧末截图在batchmode会等待，不标失败为通过。QA API仍为18793内存库；同步RoomMapView.cs/RoomPreviewPage.cs及Resources/RoomMap.json，禁止在用户主工程跑QA。


2026-10-08 FD11–13：部署白名单增加server/room/gameplay.ts，连同生成规则进入不可变房间release。升级后客户端须支持gameplay_version=fd11-13-development-1并重新登录；临时房间不跨重启保存。无新增数据库DDL、依赖或公网端口。


FD14巡逻者：部署白名单新增room/patrol.ts；ready的gameplay_version必须为fd14-patrol-development-1。node --test server/tests/patrol.test.ts覆盖NPC与路径/淘汰边界。RoomHttpChecks.Run现18项断言，含实际巡逻淘汰；仍仅在.artifacts隔离图形编辑器和18793内存API运行。部署f255c7cb4f494335a68ef33e30f90c9a由tools/deploy.ps1完成：本地/远端各49项Python API、SQLite备份/既有迁移检查、房间健康和摘要上传通过。增加patrol.ts到明确白名单和不可变release，无新依赖、DDL或公网端口。部署时Git基线e36eba7a261feccefc43f44ff6d28894b040c85a且工作区有修改，以清单哈希标记实际内容；重启后需重新登录，临时房间不保留。远端故障回退注入未执行。


FD16：部署白名单增加room/round-items.ts；规则生成器同步RoundContent到TS及C#，不要手改生成文件。node --test server/tests/round-items.test.ts覆盖物资、公共节点与记忆守恒；RoomHttpChecks.Run新增实际记忆拾取/公共任务验证。当前ready需fd16-items-development-1，重启后重新登录。无新依赖、DDL或公网端口。


FD15：部署白名单增加room/objectives.ts；ready升级fd15-objectives-development-1。规则来自fd1-rules-v1.json并生成双端，旧客户端拒绝ready，重启后重新登录。新增objectives.test.ts及objective-http.test.ts，后者仅在.artifacts副本注入快进时钟，线上无时间控制接口。RoomHttpChecks.Run在18793内存API/隔离团结工程验证24项；首次固定等待超时记录保留，最终复跑通过。无新DDL、依赖或公网端口。


FD17：既有host/gameplay/coordinator部署清单内更新，无新模块依赖或DDL。ready需fd17-connection-development-1，旧版拒绝；客户端及服务端同步升级，重启后重新登录。心跳使用WebSocket ping/pong；反向代理需保持控制帧通道。RoomHttpChecks.Run在隔离工程/18793内存API验证同席重连及淘汰后不复活；不在用户主工程运行QA。


FD17有限观战：ready要求fd17-spectating-development-1。服务器仍在既有部署白名单内，无新增模块、DDL、端口或依赖。隔离团结工程同步RoomGameplay/RoomMapView/RoomPreviewPage及RoomHttpChecks，连接独立18793内存API测试切换和停止观战，不使用用户主工程或云端用户数据。


FD18结果核心：部署白名单新增room/results.ts；ready为fd18-result-development-1，旧客户端拒绝。未增加DDL或奖励写入，结果API仅pending/preview。RoomHttpChecks.RunResult只可在.artifacts/ui05-visual-check运行，配合.artifacts/fd18-host.mts隔离时钟副本及18793内存API；普通Run不快进时钟，线上无控制时间接口。固定Node/ws/团结版本不升级。


FD18持久化交接部署：增加result_inbox.py与test_result_inbox.py到明确白名单，本地/远端打包均运行独立持久化测试。现有state.sqlite3新增result_inbox/result_inbox_conflicts，候选LocalServer在停服备份后创建表；失败沿用SQLite备份还原，同时保留/恢复previous-result_inbox.py。回退到旧版本后不得继续写入新结果，须恢复部署前数据库。协议新增可选durable字段，旧客户端兼容，无ready版本变化；SQLite结果和冲突记录含用户数据，不提交Git。正式奖励和运行中恢复仍未实现。


FD19部署新增room/contribution.ts、contribution_eligibility.py、rules_generated.py和test_contribution.py白名单；打包与远端均先执行贡献测试。现有SQLite新增contribution_inbox/contribution_eligibility，沿用停服备份和候选迁移；回退同时恢复新模块旧副本与数据库。生成器新增server/local/rules_generated.py，与TS/C#从相同规则源生成。内部冻结交接新增可选contribution，旧结果无证据仍可读；公开API与ready版本不变。正式开局预留hook未启用，开发世界不消耗资格/推进贡献。


FD18开发事务部署新增development_settlement.py/test_development_settlement.py白名单，本地和远端执行结算测试。现有SQLite新增development_starts/results/wallets/wallet_entries/codex/scores/contributions/outbox表；沿用停服备份、候选迁移及失败还原，模块旧副本同步保留/恢复。仅开发账本，不向正式世界写奖励。启动recover只处理有持久开局记录且完整结果的批次，历史缺开局结果保持pending。内部管道增加match.started/start_saved，旧公开preview保留，客户端新增committed开发范围识别。无新依赖/端口/引擎升级。


Windows开发包（仅隔离验收）：在.artifacts下已有可用的团结QA工程中同步client/Assets/Game运行时代码、所需Resources和BootstrapConfig；将DesktopDevelopmentBuild.cs放Assets/Editor，DesktopEntrySmoke.cs放Assets/Game。只在该副本将ServiceEndpoint.editor_base_url设为独立本地服务（本轮127.0.0.1:8789），player_base_url保持为空。独立LocalServer必须使用独立SQLite，不能借用真实用户存档。使用既有2022.3.62t16引擎的-batchmode -projectPath <副本> -executeMethod DesktopDevelopmentBuild.Run -logFile <日志>构建；构建方法自行退出，不加-quit。输出副本上级desktop-entry/CivilizationResetQA.exe；公司/产品名为QA专用。工具修改副本的构建设置，不应复制进主工程运行。
运行exe带--cr-entry-smoke会自动驱动测试协议、创建/恢复和允许的教学跳过，退出码0/PASS表示HTTP链路完成，非人工验收；不带参数可手工操作开发登录。构建宏CR_DESKTOP_LOCAL_TEST仅配合Windows Development有效，正式包不应添加该宏或测试驱动。自动截图在隐藏窗口可能黑屏，必须单独视觉验收；本轮黑屏未判通过。UI07开发匹配等仍有编辑器专用入口，本轮没有扩展它们，不代表整个游戏已可在Windows包比赛。

UI05完整教学：使用RunTrainingValidation隔离构建和8790独立LocalServer，必须新建SQLite文件；运行参数`--cr-entry-smoke --cr-full-training`，脚本通过摇杆指针事件及页面既有操作走完三组训练，不跳过、不修改快照、不加速时钟。死亡、超时、未实际完成教学或大厅未确认completed均不算通过。服务和客户端都退出后，用同一SQLite重启服务，再运行`--cr-entry-smoke --cr-completed-restore`验证直接恢复大厅及completed状态。不要对真实玩家数据库执行自动验收。

UI05检查点专项：新建独立SQLite，使用同一RunTrainingValidation开发包运行`--cr-entry-smoke --cr-checkpoint-smoke`，验证G01完成、G02中途保存回大厅和再次训练恢复。退出客户端并重启服务（保留该SQLite），运行`--cr-entry-smoke --cr-checkpoint-restore`核对G02起点。专用日志以ENTRY CHECKPOINT PASS或ENTRY CHECKPOINT RESTORE PASS为成功；错误路由至大厅或不符合组起点均失败。此专项不执行跳过，不覆盖全三组和网络断开测试。

UI05网络专项：使用RunTrainingValidation隔离开发包。以Python -B运行`tools/tutorial_network_fault_server.py .artifacts/<全新目录>`，仅监听127.0.0.1:8790并新建独立SQLite；拒绝已存在目录或.artifacts外目录。客户端参数`--cr-entry-smoke --cr-network-smoke`，期望ENTRY NETWORK PASS。工具在第5次训练action响应断连、首次已提交save响应丢失、前两次status响应断连；保存计数与查询计数留在指定目录fault-counts.json，不记录令牌。需再只读核对SQLite单条training-save及in_progress；结束后停止自己启动的服务。不能对真实存档或正式服务注入故障。

UI05跨进程待确认：故障工具加`--hold-status`，首次客户端用`--cr-entry-smoke --cr-pending-save`，退出后保留QA目录pending-journal-path.txt及其指向的日志；同服务同存档重开客户端用`--cr-entry-smoke --cr-pending-restore`。确认查询仍被丢弃且日志保留后，在该隔离服务输出目录创建空文件release-status，允许查询返回。超过30秒的日志需要手动查询，脚本每2秒触发已有ModalPrimary按钮，90秒超时。应有ENTRY PENDING RESTORE PASS、原日志清除、save_requests仍为1且open_requests不增加。所有路径记录和存档仅留.artifacts/QA产品，不提交。

Windows房间联调：RunTrainingValidation构建时同步RoomPreviewPage与TutorialEntryPage最新代码。独立8790 LocalServer须通过CR_ROOM_NODE指向既有Node24.16.0、CR_ROOM_SCRIPT指向server/room/host.ts启用房间桥，使用新SQLite及现有ws8.22.0。运行`--cr-entry-smoke --cr-room-smoke`验证UI07真实排队/取消/再次匹配/started交接/心跳/确认放弃。该专项跳过教学以到达大厅，不替代完整教学验收。结束后清理本轮API及其房间子进程；不操作用户现有服务。仅Windows开发包且CR_DESKTOP_LOCAL_TEST宏启用，正式包和微信仍走原平台边界。


UI06开发通知迁移：服务启动自动创建development_notification_reads（match_id/player_id联合主键），不修改奖励/outbox。旧版本忽略此新增表；回退时保留表以保留已读状态。按部署流程备份SQLite后升级；本轮只在隔离8790验收，未部署。协议见tools/protocols/notifications-v1.md。


UI06公告：CR_ANNOUNCEMENTS_CONFIG为可选UTF-8 JSON数组文件，字段/限制见tools/protocols/announcements-v1.md，未配置不伪造内容。新announcement_reads按账号、公告ID、版本持久已读；服务自动建表，回退保留。deploy.py白名单已含announcements.py/test_announcements.py，并加入升级备份/回滚和部署前测试；本轮未部署。实包专项--cr-entry-smoke --cr-announcement-smoke须用独立8790测试配置，详见docs/tasks/UI06-announcements.md。


地图生成工具tools/codegen/generate_map.py现在同时生成server/local/map_summary_generated.py；修改协议后运行生成并用--check验证。部署白名单已包含该模块，勿手改生成文件。Windows专项--cr-entry-smoke --cr-lobby-map-smoke验证真实大厅摘要/地图详情及客户端版本不符拦截；使用隔离8790服务和TrainingFlowQA产品，不修改用户存档。


初始外观接口沿用现有app.py部署入口，无新运行模块；PUT保存会在已有角色事务写appearance_slots/appearance_revision，升级前备份SQLite，回退遵循档案备份恢复规则。--cr-entry-smoke --cr-appearance-smoke用于独立8790/TrainingFlowQA的真实GET/PUT/权益重读；不表示已实现其他服装或购买。协议见tools/protocols/appearance-v1.md。


FD22元数据唯一来源tools/protocols/codex-catalog-v1.json；运行tools/codegen/generate_codex.py生成，--check检查一致性。生成的codex_catalog_generated.py已纳入部署白名单/回滚，无新存储迁移；不手工改生成文件。--cr-entry-smoke --cr-codex-smoke验证独立8790实包六条目录与C006文化类别，不代表正文/媒体/英灵已完成。

UI06账号注销验收：隔离DesktopDevelopmentBuild.RunTrainingValidation构建后，配套127.0.0.1:8790开发服务，运行Windows程序参数 `--cr-entry-smoke --cr-logout-smoke`；确认返回登录、清空运行期身份及旧令牌401。测试账号/SQLite及原始日志只保留在.artifacts。

FD24设置存储：设置PYTHONPATH=server/local后运行 `python -B -m unittest test_profile_settings test_api`。协议见tools/protocols/profile-settings-v1.md，部署入口已包含设置模块及独立测试；本轮尚未实际部署。客户端设置效果与保存队列另行验收。

UI05保存后大厅故障验收：隔离8790启动 `python -B tools/tutorial_network_fault_server.py .artifacts/<新目录> --lobby-after-save`，Windows QA程序运行 `--cr-entry-smoke --cr-skip-cancel-smoke`。应先验证预警中取消跳过，再在一次保存后两次大厅503、第三次恢复；fault-counts应open=1/save=1/lobby=3。该模式不注入旧训练action/save丢响应，原--hold-status保持原义。禁止使用玩家真实数据库。

UI05几何生成：`python tools/codegen/generate_tutorial_geometry.py`；提交前运行同命令追加`--check`。源为tools/protocols/tutorial-geometry-v1.json，两端生成文件禁止手改。部署白名单已包含tutorial_geometry_generated.py。

UI07取消恢复验证：隔离工程运行MatchRenderChecks.Run验证持久记录与9态；RoomHttpChecks.Run连接独立18793服务验证页面重建。Windows RunTrainingValidation构建后，独立8790/SQLite运行`--cr-entry-smoke --cr-room-cancel-stage`保存取消意图并退出；重启该测试服务保留SQLite，再运行`--cr-entry-smoke --cr-room-cancel-restore --cr-room-smoke`验证进程恢复不重排及完整匹配返回。不得对用户正式服务/存档运行故障注入。

UI07入队回执：部署新增match_operations.py及同名测试，SQLite新增match_operations表（角色+operation主键、角色+navigation唯一）。无令牌落库；工具在停服后备份原存档，启动由应用初始化兼容表，旧表不删除。固定Node下运行test_match_operations.py，真实API新用例单独开启CR_ROOM_NODE，旧无房间环境用例保持原环境。Windows同一独立SQLite用`--cr-entry-smoke --cr-room-join-stage`后重启测试服务，再运行`--cr-entry-smoke --cr-room-join-restore --cr-room-smoke`。不可在用户存档注入故障。新客户端需要支持/v1/match/operations的业务服务，不自动降级旧POST。


FD14/23验收：`tools/tests/boss_bot_fixture.py`仅启动18794隔离服务，以.artifacts复制房间宿主和文件时钟做加速验收；不向开发服务加入时钟API。隔离引擎运行`BossBotHttpChecks.Run`检查机器人移动、终局入场/扫描/冻结。`RoomVisualChecks.Run`输出Boss冲锋/搜查/破门标记的合成截图（不代表三套正式美术）。Windows隔离构建运行`--cr-entry-smoke --cr-room-smoke --cr-full-room-smoke`在8790真实时间服务跑完整300秒并验证终局与权威结果；原`--cr-room-smoke`短流程不变。


Boss动画检查：tools/inspect_boss_atlases.py只读PNG alpha生成UV/脚底元数据，使用已有Pillow/NumPy，不编辑像素。隔离工程同步BossAnimations、BossAnimation/RoomMapView与PrototypeAssetImporter，将BossAnimationChecks.cs放入Editor并执行BossAnimationChecks.Run，验证24帧资源及状态/朝向/暂停/失联；RoomVisualChecks.Run复验局内两尺寸。帧0/1待机、2/3行走、4/5普攻、6/7专属动作，网络协议未改。


开发装饰门：修改tools/protocols/map-movement-v1.json后运行generate_map.py及tools/tests/test_decorative_map.py；门必须为非碰撞装饰并避开保护点。BossAnimationChecks包含门淡出/暂停/重连断言，RoomVisualChecks包含完整/破坏两态与两尺寸。

2026-10-10反馈模块：部署白名单新增feedback.py/test_feedback.py，随设置等模块一起备份/安装/回退；本机及远端执行反馈测试。客户端FeedbackHttpChecks使用隔离工程与18797回环QA服务，验证实际持久化及丢回执重试，不用于用户账号。


FD02发布：在.artifacts内隔离工程将ContentReleaseBuild.cs放入Assets/Editor，按目标平台切换后以-executeMethod ContentReleaseBuild.Run -contentReleaseConfig <外部配置路径>执行；配置参照tools/examples/content-release.example.json，输出目录必须全新。RSA私钥XML仅放受控外部目录，禁止提交/上传私钥。输出资源、签名清单和公钥，按清单URL部署文件；服务端CR_CONTENT_MANIFEST_DIR包含不可变历史清单。将公钥及API/CDN HTTPS origins填入content-client.example.json，作为目标客户端Resources/ContentConfig.json构建，禁止使用QA回环配置上线。

entry/lobby/map分组自动生成；optional支持asset_paths资源包或file视频，配合客户端bindings(kind/key/resource_id/asset_key/format)接入已有权益。ContentBaseBuild.Run仅在隔离工程执行，临时移出受管Resources、构建Windows基础包并finally恢复，检查BuildReport无受管资产泄漏；异常残留Assets/ContentBuildExcluded时先人工核对恢复，不重跑覆盖。微信基础包需使用平台构建工具单独验证。

ContentReleaseChecks.Run与ContentRuntimeChecks.Run使用临时内存密钥，分别验证真实发布包与运行时。RoomHttpChecks.RunContent需要隔离签名服务18793/资源18794；ContentRuntimeChecks占用18793，不得并行。BootstrapHttpChecks/ContentChecks回归移走隔离工程QA ContentConfig并在结束后恢复。test_content_update_bridge.cjs只验证模拟SDK行为，不替代真机。

FD03：AuthHttpChecks.RunSession在隔离工程、独立18793开发API验证会话恢复及登录页实际路由；使用随包模式，不带QA ContentConfig。原Run综合测试保留大厅/训练覆盖，本轮大厅设置旧断言失败不计通过。

FD06：SessionRecoveryHttpChecks.Run在.artifacts/ui05-visual-check隔离团结工程、独立18795开发API验证统一进入原票据/actor、页面重建和原票据丢失返回。随包资源模式运行，QA签名ContentConfig临时移出后必须恢复。room-http.test.ts验证进入查询不撤销凭据；objective-http.test.ts使用隔离时钟验证结算与服务重启恢复。部署前清除本机CR_ROOM_NODE/CR_ROOM_SCRIPT测试覆盖，勿让打包目录使用本机默认相对host路径。

FD19世界配置：CR_WORLD_ERA_CONFIG可指定仓库外world_id到{revision,eras}的JSON，须对应CR_FORMAL_SERVER_CONFIG中的世界。服务启动时验证并持久化，运营改变内容必须提高revision；低版本保留已持久配置。测试例tools/examples/world-eras.test.example.json不可直接当正式配置。缺少正式累计门槛、审核发布与地图/故事清单时保持未配置，不自动启用世界。WorldProgressChecks.Run在隔离工程验证9阶段和三页UI；原始日志/图仅存.artifacts。


FD20：将WeeklyRankingChecks.cs复制至隔离QA项目Assets/Editor，连同现有RoomVisualRunner，使用团结引擎-executeMethod WeeklyRankingChecks.Run（图形模式）执行9项DTO/URL检查及8张合成画面采集。仅允许.artifacts/ui05-visual-check项目，不调用真实排行榜接口；产物不提交。服务端验证：在server/local执行python -m unittest test_formal_world test_development_settlement test_result_inbox test_api，CR_ROOM_NODE指向已配置Node。


FD21：server/local运行python -m unittest test_cosmetics test_api test_formal_world test_development_settlement（房间测试需CR_ROOM_NODE）。隔离QA工程导入tools/WardrobeChecks.cs，图形模式执行WardrobeChecks.Run采集22张合成画面、6项契约检查，RunCompact补2张640×360。不要在主工程运行。商店配置见examples/cosmetics.demo.example.json，CR_COSMETIC_CATALOG为外部JSON文件路径；默认仅开发世界3套20币，正式目录为空。已发布同offer版本内容不可改变，更新须递增版本；下架active=false保留权益。替换资产仍需重新构建/验证，当前asset_id白名单仅三套。

FD23：CR_DIRECTOR_ENDPOINT可选HTTPS内部选择网关，CR_DIRECTOR_API_KEY仅放服务器环境，不提交仓库。未配置时采用种子回退，不影响基本对局。愿望存储模块已加入部署与回滚；不提供客户端审核/发布权限。

FD24账号删除：CR_ACCOUNT_DELETION_POLICY指向仓库外政策配置，结构见tools/protocols/account-deletion-policy.schema.json；无默认政策，未配置禁用申请。/policies隐私与申请说明同源；本轮不部署政策，不执行档案删除。申请/通知模块已加入测试、部署和回滚。

装扮网络故障验收：`wardrobe_fault_proxy.py --mode-file .artifacts/shop-network-mode.txt`仅监听127.0.0.1:8790并转发127.0.0.1:8791的隔离QA API；不支持WebSocket，不部署生产。模式healthy正常、drop_purchase在购买提交后断开响应并拒绝资料GET、fail_refresh保留写入响应但拒绝后续资料GET、reads_fail持续拒绝资料GET。只用于DesktopEntrySmoke的--cr-shop-network-smoke，需隔离余额至少20币/未拥有20币商品fixture。结束后恢复healthy并停代理，恢复原隔离API端口。代理不记录请求头/载荷。

Windows完整胜利验收：隔离QA工程同时复制DesktopEntrySmoke.cs及DesktopVictoryPilot.cs至Assets/Game，以RunFlowValidation构建，使用独立8790开发API/SQLite。参数`--cr-entry-smoke --cr-room-smoke --cr-victory-smoke --cr-flow-captures`运行正常300秒、49机器人，发送普通移动/交互意图；随机目标/危险可导致失败，不保证每局胜利，不修改服务器权威状态。必须正数胜利奖励并与大厅余额核对才输出通过。成功写入构建目录victory-receipt.json（测试产物勿提交）；重启同一隔离服务和客户端后用`--cr-entry-smoke --cr-victory-restore --cr-flow-captures`验证钱包、结果和通知。仅开发包宏启用，不复制到正式工程，不以此替代微信或人工视觉验收。

故事带出验收：仅在独立8790 QA数据库使用`node tools/qa_story_companions.mjs`准备8个新测试账号，然后Windows包传`--cr-entry-smoke --cr-room-smoke --cr-victory-smoke --cr-story-smoke --cr-story-companions --cr-codex-owned --cr-flow-captures`。通过.artifacts/story-companions握手先排8个普通客户端，主窗口第9席，剩余41机器人；不改出生/权威状态，辅助客户端仅加载和保持连接。这是受控自动化测试，不称真人实战。等待原对局正常结束再开始新轮，避免恢复尚在进行的房间。两次胜利后核对同一QA档案C001唯一权益和各自账本；重启服务/客户端用`--cr-entry-smoke --cr-codex-owned --cr-story-restore --cr-flow-captures`验证既有victory-receipt、图鉴与之前已保存阅读状态。票据/令牌只在辅助进程内存，不输出或提交。随机对局仍可失败，不能把工具启动记为通过。

O001受控追猎验收：node tools/qa_hunt_fixture.mts --prepare只在.artifacts/hunt-fixture/生成host.mts；隔离8790 API以CR_ROOM_SCRIPT指向该副本。种子搜索确保第2个非机器人席位追猎第1个席位，并用独立Gameplay验证分配，实际房间仍正常计时/伤害/奖励。运行node tools/qa_story_companions.mjs --hunt，再用Windows参数--cr-entry-smoke --cr-room-smoke --cr-victory-smoke --cr-hunt-smoke --cr-story-companions --cr-flow-captures；仅准备1个静止协议目标客户端，Windows第2席，48机器人。必须保留固定种子fixture标记，不称随机实战；O001未分配/转换/未验收/未胜利均失败。结束撤掉CR_ROOM_SCRIPT覆盖，恢复普通隔离API，再用--cr-entry-smoke --cr-victory-restore核对持久结果。不得部署fixture host或在用户服务执行。

胜利收入消费验收：先只读核对独立QA钱包由实际结算累计且未消费，victory-receipt.json应与当前余额一致。用--cr-entry-smoke --cr-purchase-smoke --cr-earned-purchase --cr-flow-captures，要求可买20币且余款不足第二件；购买/重复/不足/穿戴/重开后输出earned-purchase-receipt.json。服务与客户端重启后用--cr-entry-smoke --cr-purchase-restore --cr-earned-purchase --cr-room-smoke --cr-flow-captures，核对消费回执及新房间快照。消费后旧victory-receipt余额是历史值，不能再用旧--cr-victory-restore断言当前余额；勿改写历史收入证据。未带--cr-earned-purchase的旧60→40资金fixture仍保留。

UI全面核验：仅在 `.artifacts/ui05-visual-check` 中复制当前客户端源、资源及 tools/*Checks.cs 到 Editor 目录（RoomVisualRunner 等依赖一并复制）。`UICompleteReview.Run` 批处理运行启动至大厅/训练/长卷；`UICompleteReview.Match` 图形 Play Mode 运行匹配。`SettingsVisualChecks.Run` 图形 Play Mode 采集设置/政策/反馈 28 状态。使用隔离数据、禁用隔离热更新配置并在结束后恢复，禁止在主工程/真实账号中执行测试。原始图片不提交，证据摘要入库。

微信正式协议：wechat-auth配置的documents.terms/privacy指向仓库外UTF-8文本文件；版本/审核及两份正文全部就绪才可换码。GET /v1/auth/policies只输出文本与版本。tools/examples/wechat-auth.draft.json为禁用模板，不自动批准；微信客户端登录桥需在真实微信构建验证，不以Node模拟或Windows编译替代。

正式微信启动：客户端配置结构见examples/bootstrap-wechat-client.example.json。仅模板，不覆盖现有BootstrapConfig或启用生产。微信包使用wechat渠道；服务端CR_BOOTSTRAP_CONFIG的manifest_version必须指向已发布签名清单，CR_CONTENT_MANIFEST_DIR与客户端ContentConfig信任配置配套；微信批准协议正文完整后才返回正式启动信息。现行local-test-v0是协议兼容标识，身份仍为wechat-mini。未完成角色/训练/大厅正式路由前不可把此检查通过当作全流程可用。

正式角色检查：隔离工程Assets/Editor放入FormalCharacterNetworkChecks.cs，执行FormalCharacterNetworkChecks.Run，使用随机回环端口和虚构凭证，验证真实UnityWebRequest创建响应丢失恢复及连点；不会访问生产账号。WechatClientChecks.Run包含正式角色数据校验及旧CharacterRecoveryChecks回归。测试需隔离ContentConfig以使用随包UI资源，结束恢复；不代表微信包实测。

正式主流程联调：tools/tests/formal-flow-fixture.py仅绑定127.0.0.1:18797，使用平台换码mock、临时SQLite和已发布世界fixture，禁止部署。CR_ROOM_NODE指向固定Node。隔离团结工程复制FormalFlowHttpChecks.cs与DesktopVictoryPilot.cs到Editor后执行FormalFlowHttpChecks.Run；使用真实UI操作入口和正常300秒时钟，不写入战斗结果。禁用隔离ContentConfig后必须恢复。WechatTransportCompile.Run只编译已安装小游戏目标的托管程序集，不代表平台构建；tools/tests/wechat-room.test.cjs检查桥接回调，不代表真实微信连接。

微信完整构建：将WechatDevelopmentBuild.cs放入隔离工程Assets/Editor，使用既有锁定WXSDK和引擎，以-buildTarget WeixinMiniGame -executeMethod WechatDevelopmentBuild.Run运行。当前验证使用SDK 0.1.32的原样副本放入隔离Assets/WX-WASM-SDK-V2，同时复制其中WebGLTemplates/WXTemplate2022TJ到隔离Assets/WebGLTemplates；不修改/升级主工程依赖。输出固定为隔离工程旁wechat-build-check；已有输出先归档，工具不会覆盖。IL2CPP和SDK导出后检查四个CR桥接函数；Validate可只检查已生成framework。该工具生成Development验收包，引用资源域名不代表上传，正式渠道/地址/签名配置仍需wechat_preflight.py检查及平台实测。不要把隔离ContentConfig或本机测试配置当正式配置发布。

业务网关：tools/deploy.ps1 -Action business-https -ServerHost 193.112.177.60，复用res.likebing.asia及已有证书，不启用正式认证。仅代理业务/房间/训练兼容路径，开发登录和内部后台返回404。配置备份在/etc/caddy下（不在通配import目录）；校验或探测失败恢复。resource-https不覆盖已有站点。gateway_probe.py默认从当前机器检测公网，--connect-address 127.0.0.1仅用于服务器本机，仍校验域名证书；输出不含令牌，不创建账号/房间。两侧结果须分别记录。微信构建读取WechatBootstrapConfig，编辑器保留BootstrapConfig；签名ContentConfig缺失仍不能正式登录。

微信导出文件检查：python tools/wechat_package_check.py <导出根目录>；核对minigame项目/AppID/桥接及webgl哈希命名资源和未压缩长度，输出SHA256。测试tools/tests/test_wechat_package_check.py。成功仅代表本地文件完整性，不代表CDN、平台认证或运行验收。2026-10-13实际交付及preview记录见docs/releases/wechat-package-delivery-evidence.json。

新微信包上传：./tools/deploy.ps1 -Action resource-upload -ServerHost 193.112.177.60 -ResourceBuildPath client/Builds/WeChat-20261013-current。参数省略仍用原WeChat目录。支持txt/br数据，缺失或双格式歧义在上传前失败；不删除旧CDN资源。回归tools/tests/test-resource-upload.ps1，外部命令全部mock。

桌面朋友内测：deploy.ps1 desktop-https配置固定IP的加密入口，desktop-config配置持久账号目录；正常deploy包含账号模块及测试。隔离工程使用DesktopPrivateBuild.Run构建Windows包，RunValidation仅加入DesktopPrivateSmoke验收驱动，凭证通过仓库外CR_DESKTOP_QA_CREDENTIALS文件提供。邀请码和密码不随包分发。TLS证书轮换需同步公开指纹并重新构建客户端。

Android内测：菜单Civilization Reset/Android/生成朋友内测 APK；批处理入口CivilizationReset.EditorTools.AndroidPrivateBuild.Build。可选CR_ANDROID_TOOLCHAIN指定本机SDK/OpenJDK/NDK目录，不把绝对路径或签名私钥写入项目。当前机器工具链位于.artifacts/android-toolchain，构建工具和APK不提交Git。
