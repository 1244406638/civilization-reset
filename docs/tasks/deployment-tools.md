# 一键部署工具验收（2026-09-24）

依据：README、开发流程 v1.1 第 4/7/8/9 节、cloud-test-server、local-test-v0。

验收条件：
- 服务测试通过才打包；包只包含明确允许的测试服务文件，记录逐文件和压缩包 SHA-256、Git 基线及工作区修改状态。
- SSH 上传、远端校验、解压、远端测试、重启、health 校验依次执行；失败退出并留证据，启动失败恢复旧 app。
- 删除仅限本次上传包及解压目录；保留部署证据和旧 app。远端操作使用固定测试目录和已有 systemd 服务，不扩展公网监听。
- 源码包来自 Git HEAD，排除未提交文件；推送只推已有提交，不自动 add/commit，不强推。
- 日志推送仅上传结构化步骤摘要至同一 SSH 主机，不上传原始服务日志、凭证或登录正文。
- AI 开发前读需求和接口、先写验收；提交前更新需求状态、AI_USAGE、第三方来源及构建记录；人工 Review 和平台构建不可自动宣称通过。

范围：现有 Python 联调服务，无协议变更、无依赖升级。远端必须已按 cloud-test-server 安装同名 systemd 单元，并允许 sudo -n 重启服务。首次主机信任和 SSH 密钥由操作者配置。

待确认：团结/微信正式批处理构建方法、日志平台、正式服务器架构与数据库迁移。当前日志推送定义为 SSH 留档，Git 推送为当前分支已有提交。

状态：实现及本机验证进行中；本任务未实际部署或推送仓库。

本机验收更新：5 项工具测试、2 项 API 测试、PowerShell package 流程通过。远端部署/失败回退、源码归档和推送尚未实测，不计为已通过；人工审核待完成。

部署更新（2026-09-24）：已用 SSH 密钥连接 193.112.177.60，运行编号 `6e38816e972c49ea84bdddd5aac7c38e` 的远端准备、上传、SHA-256 校验、解压、远端 `test_api.py`、systemd 重启与 health 检查、证据摘要上传均返回 0。失败回退和 Git 源码归档/推送尚未实测；客户端/微信构建与人工审核仍待完成。

2026-10-06 角色入口阻塞修复验收：用户截图提示缺少账号恢复字段；本机8787为既有SSH隧道，云端旧app没有recovery_version。先用SQLite backup备份现有数据库，再经tools/deploy.ps1部署当前开发服务；验证health和新测试会话的character/context含account_scope/recovery_version，不创建或修改用户角色。服务重启后需重新登录。


2026-10-06 UI05扩展状态渲染及角色服务部署：新增五类状态×桌面/640小屏共10张真实运行渲染；AI查看小屏发现恢复按钮低对比及busy仍显示旧查询提示，改深色按钮文字、busy不覆盖过期notice，重跑引擎退出0，原回归通过，复看恢复失败截图可读。随后用户报告角色入口缺恢复信息，确认本机8787为SSH隧道、云端旧app缺恢复扩展。先SQLite backup保留原库，再tools/deploy.ps1 deploy -PushLogs，运行e8c2878bba7f4b699eb9c5a7319cd84a本地/远端22项测试及health通过；同一隧道新临时开发会话验证recovery_version=1/account_scope存在，不输出凭证或创建用户角色。首次备份命令引号失败未执行，stdin修正后备份成功。用户需重启播放重新登录；人工游戏入口复验仍待用户反馈。无微信构建，人工代码审核待完成。


2026-10-07 FD01：通过tools/deploy.ps1 -Action deploy -ServerHost 193.112.177.60 -PushLogs更新既有开发服务，运行59d6f6b233aa476a8dc8c0457b82cdf3；24项打包API测试、远端同套测试、health及摘要上传通过，无数据库迁移。新增bootstrap经现有隧道只读复验200。保留previous-app.py回退文件；本轮未注入远端回退故障。无需更改公网监听或资源域名，不表示微信构建/真实匹配完成。


2026-10-07 FD02：既有deploy.ps1部署运行e9f00b3ca1a74b0fbcde60450dd0b509，25项打包API测试本地/远端通过，health和摘要上传通过；未配置CR_CONTENT_MANIFEST_DIR，云端清单明确503，开发bootstrap保持原随包版本。没有上传QA密钥/资源，不等同热更新发布或微信构建。


2026-10-07 FD03：首次8e045c1cc8b5479a9e99119f67a9231b被远端测试秒数断言阻断，未安装；修正测试后55b78c1780784ae9bf603895abec54d9成功，本地/远端29项API测试及health通过，摘要上传成功。实际数据库/var/lib/civilization-reset-test/state.sqlite3已先用SQLite backup留存；初次以home路径做约束未通过，核对实际路径后备份成功。没有DDL，成长快照增加可选agreements字段；旧代码能读但再次保存会省略协议记录。开发会话内存保存，重启需重新登录。


2026-10-07 FD04：部署前备份/var/lib/civilization-reset-test/state.sqlite3；运行ddac12dbd7f5413fba9a5a7db91622f8部署成功，本地/远端31项API测试及health通过。未设置CR_SERVER_CONFIG时沿用单一开发服默认开放目录；匹配仍未开放。新增server_selections为成长快照可选字段，无DDL；旧版本再次保存时会省略该最近记录字段。


2026-10-07 FD05昵称：SQLite backup完成后，tools/deploy.ps1 deploy -PushLogs运行9a4a0e3ba6dd4ec191ce7402dabf72a0成功，本地/远端32项API回归和health通过；无表结构变化。不迁移已有长昵称，不开放匹配。


2026-10-07 FD05世界档案迁移：部署03ceea20fd66436bb3429c16aa97e7f5通过，本地/远端37项API回归、health、摘要上传成功。部署脚本停服后生成私有previous-state.sqlite3，候选LocalServer在停服库执行事务迁移，随后切换代码启动；失败恢复数据库和旧服务。新world_profiles保存世界唯一约束与开发默认权益；旧state保留角色/教学及幂等结果。只读与备份逐字段复核原角色/历史操作未变，未新增云端QA角色。脚本语法/5项工具测试通过，远端失败回退未故障注入验证；如意外SSH中断须核查服务和备份，不能假设已回退。


2026-10-07 FD06：部署d4c7cf7c7b9446f3ba95a6385fbf5457成功，本地/远端39项API回归和health、摘要上传通过；沿用FD05停服备份/迁移检查，无新增数据库结构。旧服务会话因重启失效，编辑器需重新登录；未经认证统一进入返回401信封。正式比赛服务仍未部署。


2026-10-07 FD07进度：部署0bd3e943f8f6446b9adfbbadf5d8800b成功，42项本地/远端API测试、health/摘要上传通过。新增角色快照可选字段fd07_tutorial，无DDL，沿用停服SQLite备份与FD05约束校验。旧训练入口行为不变；无认证新版读取返回401。


2026-10-08 FD07实际训练：tools/deploy.ps1部署2b0e678791a74b3f93817142fcf6c801通过，本地/远端46项API、停服备份和既有迁移检查、health/摘要上传成功；无新DDL。新版客户端默认fd07-v1，旧客户端未传rules_version时仍为legacy-six。新进度不覆盖旧训练记录；已有会话重启失效需重新登录。此次无客户端构建或远端失败回退故障注入。


2026-10-08 开发服务部署6a214b4cc484498fa00bbe5393ea609e通过：本地/远端47项API测试、停服备份与既有迁移检查、health及摘要上传成功，无新增DDL。新客户端需要含training_config的服务，旧客户端可忽略附加字段；此次没有执行客户端构建或远端回退故障注入。


2026-10-08 FD08部署058d2ddc7572470ca14162533f3f0b93成功：最终49项API本地/远端通过（含世界有效/排行失败反向检查），停服SQLite备份/既有迁移检查、health与摘要上传通过；无新DDL。GET聚合为只读，无新增经济/地图/匹配数据。旧接口保留，未执行客户端构建或远端故障回退注入。


开发服部署fcbf924392e442f7bfe7551e2d22f41d通过tools/deploy.ps1完成：固定Node24.16.0（与本机一致）及ws8.22.0按官方SHA-256/SHA-512安装到应用私有目录，未升级引擎或系统Node。本地/远端49项API、房间子进程健康检查、停服SQLite备份/既有迁移、双服务health与证据上传通过。保留不可变房间release、旧app/bridge/config和数据库备份；失败回退流程更新但未做远端故障注入。既有8787 SSH隧道真实WebSocket握手及非法凭证1008拒绝复验通过，未改公网端口/域名/DNS，未新建云端QA角色。服务重启会清除开发登录与临时票据，需要重新登录。


部署d1ef267024d04a1584e8cb742bacb077经tools/deploy.ps1完成，本地/远端49项Python API、固定房间运行时健康、SQLite备份/迁移检查、重启和证据上传通过。没有DDL或公网端口变动，云端地图产物哈希与本机一致，room_available=true。复用Node24.16.0/ws8.22.0，无依赖升级。需要停止播放并重新登录；旧房间临时状态不保留。远端回退故障注入未执行。


2026-10-08 FD11–13：部署白名单增加server/room/gameplay.ts，连同生成规则进入不可变房间release。升级后客户端须支持gameplay_version=fd11-13-development-1并重新登录；临时房间不跨重启保存。无新增数据库DDL、依赖或公网端口。


FD14巡逻者：部署白名单新增room/patrol.ts；ready的gameplay_version必须为fd14-patrol-development-1。node --test server/tests/patrol.test.ts覆盖NPC与路径/淘汰边界。RoomHttpChecks.Run现18项断言，含实际巡逻淘汰；仍仅在.artifacts隔离图形编辑器和18793内存API运行。部署f255c7cb4f494335a68ef33e30f90c9a由tools/deploy.ps1完成：本地/远端各49项Python API、SQLite备份/既有迁移检查、房间健康和摘要上传通过。增加patrol.ts到明确白名单和不可变release，无新依赖、DDL或公网端口。部署时Git基线e36eba7a261feccefc43f44ff6d28894b040c85a且工作区有修改，以清单哈希标记实际内容；重启后需重新登录，临时房间不保留。远端故障回退注入未执行。


FD16：部署白名单增加room/round-items.ts；规则生成器同步RoundContent到TS及C#，不要手改生成文件。node --test server/tests/round-items.test.ts覆盖物资、公共节点与记忆守恒；RoomHttpChecks.Run新增实际记忆拾取/公共任务验证。当前ready需fd16-items-development-1，重启后重新登录。无新依赖、DDL或公网端口。


FD15：部署白名单增加room/objectives.ts；ready升级fd15-objectives-development-1。规则来自fd1-rules-v1.json并生成双端，旧客户端拒绝ready，重启后重新登录。新增objectives.test.ts及objective-http.test.ts，后者仅在.artifacts副本注入快进时钟，线上无时间控制接口。RoomHttpChecks.Run在18793内存API/隔离团结工程验证24项；首次固定等待超时记录保留，最终复跑通过。无新DDL、依赖或公网端口。


FD15部署0a0f9b3d19244a5485f4a71f90217e5e经tools/deploy.ps1完成：本地/远端各49项Python API通过，SQLite备份/既有迁移检查、房间健康与摘要上传通过；远端objectives.ts/gameplay.ts/生成规则哈希匹配。部署基线0853325641429603d84009b5bc99d6cf34cc3066，工作区有修改，实际内容以打包哈希记录；最终文档状态与哈希见fd15-objectives-evidence.json。未执行客户端构建或远端故障回退注入。重启后需要重新登录，临时房间不保留。


FD17：既有host/gameplay/coordinator部署清单内更新，无新模块依赖或DDL。ready需fd17-connection-development-1，旧版拒绝；客户端及服务端同步升级，重启后重新登录。心跳使用WebSocket ping/pong；反向代理需保持控制帧通道。RoomHttpChecks.Run在隔离工程/18793内存API验证同席重连及淘汰后不复活；不在用户主工程运行QA。


FD17验证结果：79项Node回归通过；随后凭证/终态顺序修改相关15项HTTP与匹配复测通过。5项新增生命周期用例覆盖15秒边界、石化/保护/冷却保留、冻结离线及掉落一次；真实HTTP/socket验证6秒无pong断线、重连原actor、退出确认及旧凭证失效。团结隔离工程26项实际客户端断言通过，含重连淘汰角色不复活，淘汰原因截图经AI检查。生成一致性、4项生成器和5项部署工具测试通过。

部署6f364739f5514deda5fb46816d464346由tools/deploy.ps1完成，本地/远端各49项Python API、SQLite备份/既有迁移检查、房间健康及摘要上传通过。远端host/gameplay/生成规则哈希一致；无新DDL/依赖/公网端口。部署Git基线be05c8a2ff7ccc08d6e969049a36b7cb4a039dae且有工作区修改，实际产物按清单哈希记录。没有远端故障回退注入、完整300秒实时比赛、客户端构建或微信验收。人工审核待审核。


FD17有限观战：ready要求fd17-spectating-development-1。服务器仍在既有部署白名单内，无新增模块、DDL、端口或依赖。隔离团结工程同步RoomGameplay/RoomMapView/RoomPreviewPage及RoomHttpChecks，连接独立18793内存API测试切换和停止观战，不使用用户主工程或云端用户数据。


FD17有限观战验证：85项Node回归全部通过（新增6项观战权限/字段过滤/目标失效/不可操控测试）；隔离团结工程30项实际网络断言通过，验证切换和停止镜头，最终截图经AI检查。首次公共任务固定等待检查失败，增加最多3秒状态等待和诊断后复跑通过，原断言未放宽。规则生成一致性、4项生成器与5项部署工具测试通过。

部署e7ef1bb617004b81b8cad0e481930ae9由tools/deploy.ps1完成：本地/远端各49项Python API、SQLite备份/既有迁移检查、房间健康及摘要上传通过；远端host/gameplay哈希与本机一致。基线59f74bc8b9e9215d5f436c6f9c5b890ba655ee8a，部署时工作区有修改，以清单内容哈希标识实际源码。无新依赖、DDL或公网端口；客户端构建、微信、完整300秒及人工验收未执行，远端故障回退注入未执行。人工审核待审核。


FD18结果核心：部署白名单新增room/results.ts；ready为fd18-result-development-1，旧客户端拒绝。未增加DDL或奖励写入，结果API仅pending/preview。RoomHttpChecks.RunResult只可在.artifacts/ui05-visual-check运行，配合.artifacts/fd18-host.mts隔离时钟副本及18793内存API；普通Run不快进时钟，线上无控制时间接口。固定Node/ws/团结版本不升级。


FD18结果核心验证：93项Node测试通过；隔离团结编辑器34项实际HTTP/WebSocket断言通过，包含冻结前空结果、冻结后公共任务4分及重复查询摘要一致。截图经AI检查，五项分数及奖励未到账提示可读；此为开发联调界面，不是正式美术验收。规则生成一致性、4项生成器和5项部署工具测试通过。初次Node参数属性及两次编辑器空预览检查失败已修复，原日志保留；未将失败记录替换为成功。

部署0d3f405af9f84a8381cf6b4e2d8e15de通过tools/deploy.ps1完成，本地和远端各49项Python API测试通过；远端results/gameplay/rules-generated的SHA256与本机一致。Git基线7ff53836a14ad87ab244b5d9ccf54d30bb313ff2，部署源包含本轮未提交修改，以内容哈希标识。无新增依赖或数据库DDL。人工修改未发生，人工审核待审核。钱包/图鉴/排行/贡献事务、重启恢复、aborted补偿未实现；团结构建、微信真机、完整300秒实时及人工验收未执行。证据摘要：docs/releases/fd18-result-core-evidence.json。


FD18持久化交接部署：增加result_inbox.py与test_result_inbox.py到明确白名单，本地/远端打包均运行独立持久化测试。现有state.sqlite3新增result_inbox/result_inbox_conflicts，候选LocalServer在停服备份后创建表；失败沿用SQLite备份还原，同时保留/恢复previous-result_inbox.py。回退到旧版本后不得继续写入新结果，须恢复部署前数据库。协议新增可选durable字段，旧客户端兼容，无ready版本变化；SQLite结果和冲突记录含用户数据，不提交Git。正式奖励和运行中恢复仍未实现。


验证完成：93项Node回归通过；随后扩展真实HTTP/WebSocket测试并单独复跑通过，验证50名真人自动落库、整个API/房间进程重启、同账号重新登录后相同摘要可查，且不伪造运行中房间。7项持久化测试验证十次重复、冲突整批拒绝/唯一异常、注入数据库失败回滚/重试、未知档案/坏摘要、结果隔离及重启认证查询。3项RoomBridge测试通过，新增前两次处理失败后重试成功、确认后停止投递与RPC不阻塞；5项部署工具测试通过，含持久化测试失败禁止打包。

部署3340b0fe53544b93b52a1a7fc8704444通过，本地与远端各49项API及7项持久化测试通过，健康检查/摘要上传成功。只读核验远端新增两表；result_inbox.py、room_bridge.py、host.ts哈希与本机一致。基线5af5e2cf7d79e64dbb79c6137fc49a12ccba7087，部署工作区有本轮修改，实际内容以清单哈希识别。部署摘要的旧database_migration标签仍只写FD05，本轮实际已执行新增两表；工具后续标签已补FD18，原始部署证据不改写。客户端代码本轮未变，未重跑团结编辑器/构建/真机；未执行完整300秒实时、远端失败回退注入或人工审核，人工审核待审核。详见docs/releases/fd18-result-persistence-evidence.json。


FD19部署新增room/contribution.ts、contribution_eligibility.py、rules_generated.py和test_contribution.py白名单；打包与远端均先执行贡献测试。现有SQLite新增contribution_inbox/contribution_eligibility，沿用停服备份和候选迁移；回退同时恢复新模块旧副本与数据库。生成器新增server/local/rules_generated.py，与TS/C#从相同规则源生成。内部冻结交接新增可选contribution，旧结果无证据仍可读；公开API与ready版本不变。正式开局预留hook未启用，开发世界不消耗资格/推进贡献。


验证：100项Node回归通过，新增7项贡献/活动测试，含碰墙零活动、同tick去重、延迟限制、30000ms边界、唯一节点/故事、最高7分及余数分配。真实HTTP/WebSocket用实际移动/提交完成一局，冻结自动保存50名真人证据，开发贡献与资格消费均为0；全服务重启查询摘要一致。6项Python贡献测试含20线程并发资格上限、北京时间跨日、重复/冲突、开发隔离及证据写入故障导致整批回滚；4项生成器、5项部署工具测试通过。

部署bd99f0f58b0a47dba0bda363376eacfe通过：本地和远端各49项API、7项结果持久化、6项贡献测试通过，健康检查及摘要上传成功；只读核验新表contribution_inbox/contribution_eligibility，远端贡献模块/资格模块/结果收件/gameplay哈希与本机一致。基线8db59cffa6a7a52ea38657b3bf7f80abc39ad40e，部署含本轮未提交源码，按清单哈希识别。没有正式开局hook、正式奖励到账或世界累计；未执行团结编辑器、客户端构建、微信、完整300秒实时、远端回退故障注入或人工验收。人工审核待审核。证据见docs/releases/fd19-contribution-core-evidence.json。


FD18开发事务部署新增development_settlement.py/test_development_settlement.py白名单，本地和远端执行结算测试。现有SQLite新增development_starts/results/wallets/wallet_entries/codex/scores/contributions/outbox表；沿用停服备份、候选迁移及失败还原，模块旧副本同步保留/恢复。仅开发账本，不向正式世界写奖励。启动recover只处理有持久开局记录且完整结果的批次，历史缺开局结果保持pending。内部管道增加match.started/start_saved，旧公开preview保留，客户端新增committed开发范围识别。无新依赖/端口/引擎升级。


验证记录：100项Node服务端回归通过；扩展真实HTTP/WebSocket用实际交互完成公共任务、个人目标、胜利带出记忆，测试币至少4入账，并确认50份结果/流水/通知一次写入及重启后结果一致。9项事务测试通过，覆盖重复十次、异常回滚、失败无奖励、图鉴去重、摘要冲突、名单缺失和冷启动补处理；5项部署工具测试通过。

隔离团结编辑器36项真实网络断言通过，包含服务器提交后客户端确认开发到账及淘汰者0币。初次隔离同步重复了Editor脚本导致编译失败，改为可逆禁用隔离副本后重试通过；再次启动executeMethod未进入验收，使用隔离工程延迟启动器复验。截图检查发现顶部及冻结提示遗留“无奖励”文字，已修正；原始失败/启动日志保留，不修改用户主编辑器。此为开发联调界面与时钟快进，不等同客户端构建、完整300秒实时或微信验收。

部署252e812742e64645ad6630d041d0f26c通过：本地和远端各49项API、7项结果持久化、6项贡献及9项事务测试通过（各71项），健康检查与证据上传成功；只读核验8张开发账本表，远端development_settlement/app/room_bridge/host哈希与本机一致。基线309c05008bfefaab3fdd1b38eaad73c639b7eada，部署源含本轮修改，按清单内容哈希留痕。正式世界开局资格阻塞hook、正式经济/排行/世界推进、异常作废补偿及客户端重启结果列表仍未完成；未运行远端回退故障注入、平台构建或人工审核。人工审核待审核。证据摘要docs/releases/fd18-development-settlement-evidence.json。

2026-10-13 M001 v2云端接入：通过tools/deploy.ps1运行df837dd400634ad08f04370f67c007d1，status=passed；数据库备份、远端测试、服务切换与健康检查通过。远端不可变release地图SHA256与本地一致，地图摘要fd10-development-2。经既有8787 SSH隧道临时QA账号验证v1 ready拒绝/v2开局/49机器人/服务器移动/确认放弃返回。首轮QA清理缺confirm_abandon被409正确拒绝，修复后通过，未改服务规则。新Windows包固定连接8787、构建0错误；实际游戏包登录/大厅/取消匹配/重新开局/WebSocket/确认退出返回大厅通过。不是本轮完整300秒、胜利领奖、正式微信或人工视觉验收。未新增第三方资源，未升级依赖；人工审核待审核。

2026-10-13 微信凭证配置：用户提供真实凭证并授权配置。通过tools/deploy.ps1 wechat-config核对既有AppID及systemd配置；使用SSH标准输入写入服务器仓库外专用秘密文件，ubuntu属主、0600权限，未覆盖已有文件。服务器直接请求微信stable_token（force_refresh=false），仅保留成功布尔与错误码0，不输出/持久化返回令牌。凭证校验通过不等于wx.login/code换会话通过；enabled=false、legal_approved=false，正式法律版本和正式世界端到端仍待完成。未重启服务，未构建、未部署新代码、未执行真机登录。聊天中提供过密钥，已建议用户后续重置；Git无密钥、无密钥摘要、无返回令牌。人工审核待审核。

2026-10-13 正式部署请求执行：通过tools/deploy.ps1部署已提交0102793账号隔离修复至既有云端服务；run_id=a8848f2d454b4a40b853c953009526ed，本地分组测试、远端测试、备份/切换/健康检查与摘要上传passed。独立SSH复核app.py SHA256与本地一致，health为local-test且room_available=true。未启用正式环境：微信enabled=false/legal_approved=false，正式目录、昵称审核、签名资源清单配置环境项未设；协议正文仍草稿、首次正式角色链路未完成。无测试成长迁移、无密钥更换；未构建客户端或真实微信登录。不能称正式服上线。人工审核待审核。证据wechat-isolation-deploy-evidence.json。

2026-10-13 用户澄清“个人测试吧，暂时”：当前交付目标调整为个人云端测试，不启用正式发布或把个人测试当作运营主体资料。继续沿用已部署开发身份/测试世界；微信密钥保留，正式协议审核与平台登录开关保持关闭。

2026-10-13 正式首角色代码部署：tools/deploy.ps1 run_id=6c17d674db2c48e6a7eb9be3ee9f6b57成功，本地/远端测试、备份切换、health和摘要上传passed。SSH独立复核app.py与formal_world.py摘要同本地，房间可用。部署代码02c3a7b；仍运行既有local-test宿主，未开启正式目录、法律审核或微信登录开关，不声明正式端到端完成；未更改密钥、未迁移测试档案。客户端正式登录接收/页面路由仍待接入。人工审核待审核。

2026-10-13 正式协议服务部署：tools/deploy.ps1 run_id=118011ee91174f1b9dd93e6b9b31c07b passed，部署基线1d80a61；远端测试/备份/切换/health及摘要上传成功。独立SSH复核wechat_auth.py摘要一致，health200/room_available=true；正式协议接口因禁用配置返回503 PLATFORM_AUTH_UNAVAILABLE符合预期，无秘密输出。未上传/批准草稿正文，未构建或发布微信包，不表示真实正式登录完成。人工审核待审核。

2026-10-13 主流程修复部署：tools/deploy.ps1 run_id=7883591df7674e8e8a4fc7643d746590，Git基线43ab668，status=passed；本地/远端测试、数据库备份、切换、健康检查和证据上传通过。独立SSH校验app.py及当前房间contribution.ts SHA256与本地一致；health为local-test且room_available=true。首轮c0e3d4dbf8de42f98a4f7e57e3893441在本地打包测试停止，原因是无房间服务时测试仍要求进入成功，已补失败关闭断言后重跑；未放宽生产校验。正式微信enabled=false/legal_approved=false，未改密钥或批准草稿，未完成真实微信与签名资源链。测试包装支持部署暂存目录，人工审核待审核。

## 2026-10-13 业务网关与签名资源部署验收条件（实现前）
用户授权补齐HTTPS/WSS与签名资源。复用已持有res.likebing.asia及现有Caddy证书，代理/v1/*、/room和正式训练兼容路径到回环8787，不开放/dev/login和/internal/*，不改变现有内部监听。配置先备份、校验，重载失败回退。分别检查TLS、资源、无授权API拒绝、WSS握手和未授权消息拒绝；服务器侧通过不代替外网通过。签名私钥只保存在仓库外并限制ACL，发布实际MiniGame分组包，逐文件摘要及清单验签通过才启用只读清单目录；版本目录不可覆盖。不批准政策、不打开微信登录开关、不发放正式世界权益。客户端正式配置与编辑器开发配置保持可区分。构建/下载失败及未执行真机测试如实记录。

2026-10-13 业务HTTPS/WSS接入：通过tools/deploy.ps1 -Action business-https部署现有res.likebing.asia的Caddy业务路由，代理/v1/*、/room和训练兼容路径到回环8787；不开放/dev/login或/internal/*，备份位于import目录之外，校验/探测失败回退。原resource-https入口保留既有网关不覆盖。服务器侧证书验证、资源200、无登录服务器列表401、私有路径404、WSS 101及合法authenticate结构的无效凭证1008关闭均实测通过。
客户端player_base_url设置为同一域名，微信单独读取WechatBootstrapConfig，编辑器仍读原BootstrapConfig，预检同步读取微信配置。3项Python测试、隔离WechatClientChecks（含UI04恢复）、小游戏CompilePlayerScripts通过，目标程序集包含WechatBootstrapConfig。没有重新构建完整包或执行真机验收。
外网仍阻断：本机curl与Python TLS均提前断开；HTTP实际302指向dnspod.qcloud.com/static/webblock.html?d=res.likebing.asia，页面标题为备案。这是云平台公网拦截证据，服务器侧通过不代表手机可访问。RSA私钥生成及ACL命令遭自动审批策略拒绝（仅返回blocked by policy，无具体原因），命令未执行；未生成/上传新的签名资源、未启用清单配置。微信enabled/legal_approved仍false，不批准协议、不开放正式世界。原始日志留.artifacts，摘要见gateway-deployment-evidence.json。无新第三方依赖、美术或协议字段变更；AI自检不等于人工审核，人工审核待审核。
