# 本地联调协议 v0（临时开发接口）

## FD05 昵称覆盖规则（2026-10-07）

本节覆盖下文旧 2–12 字及同服重名限制。新创建 normalized_name 必须为字符串，NFKC 后 trim，长度为 2–10 个 Unicode 码点；仅允许 Unicode General_Category=L* 或 Nd。不同账号可同名，按 role_id 区分；不以昵称充当身份。context.defaults.max_name_length=10。NAME_EMPTY/NAME_LENGTH/NAME_CHARACTERS 为确定拒绝；不再新产生 NAME_TAKEN。审核服务尚未接入，此接口只用于开发。

已存在角色不重校验改名；历史 mutation_id 仍优先返回已持久化结果（包括旧 NAME_TAKEN），不得更改历史幂等结果。未提交旧草稿执行新规则。角色容量、所有权、事务和恢复协议不变；不新增正式 profile/世界/比赛能力。

## UI04 开发恢复扩展 recovery_version=1（2026-09-28）

本节覆盖旧角色接口“仅内存/没有恢复”的限制，仍为开发接口。`/character/context`新增`recovery_version=1`、`account_scope`；角色与结果在配置的SQLite中持久保存，会话句柄仍仅内存、有效600秒，重新读取context可取得新句柄。

新创建/进入请求附`recovery_version=1`。幂等键为认证账号、server_id、路径、mutation_id（1..64字符）；不可变业务载荷为server_id/recovery_version/mutation_id及创建的context_version/appearance_id/normalized_name，或进入的role_id。session_handle是临时凭证，不参与业务比较，可换有效句柄重发。旧请求保持旧完整载荷比较；旧未带能力版本的客户端不承诺跨会话恢复。

POST `/character/operation-status` 需Bearer及`server_id,operation(create|enter),mutation_id`，不要求旧session_handle。回显server_id/operation/mutation_id，返回kind=committed及原result（created/entered/rejected），或kind=not_received；401/404/超时均不能解释为未提交。查询与提交共用锁，开发同步实现不返回pending。结果在开发数据库生命周期内保留，不自动裁剪；没有配置持久库时重启恢复不受保证。

角色创建在锁内执行NFKC/trim/ASCII小写键的同服重名检查、容量及外观验证。恢复版要求context_version匹配当前版本；已提交操作先回放历史结果，不因后来上下文变化被拒绝。角色与操作结果一起提交SQLite；数据库写入失败返回503 SAVE_FAILED并回滚内存，不将失败当已提交。nickname目前支持既有基本汉字/ASCII集合，完整Script=Han仍待补，禁止宣称全Unicode验收完成。

客户端日志按认证account_scope/服隔离，写入成功才发送；超时先查原操作，not_received才用原ID/业务字段加新有效句柄重发。2秒间隔自动查询，30秒后仅手动继续；退出/重新登录保留原日志，损坏日志阻止新操作。收到可验证终态并成功清除日志后才应用角色/路由；客户端navigation_id去重仅防本应用重复导航，不裁决战局。新客户端遇未声明恢复能力的旧服务保留读取，禁止创建/进入并明确提示更新服务。

## UI06 只读服务扩展

POST `/lobby/prepare` 和 `/lobby/campaign` 需要Bearer及server_id、role_id、page_instance_id、request_id（后两项非空字符串，最多64字符）。验证角色归属和已完成/已跳过引导；响应回显四项作用域，客户端仅接收当前页面/当前请求。

prepare不创建队列。当前正式匹配尚未接入，返回kind=blocked、code=MODE_LOCKED及真实说明；不能以客户端计时或点击生成ready、ticket或人数。后续真实匹配接入另行扩展契约。

campaign返回kind=ready和campaign，或kind=unavailable及message。活动快照来源为服务端可选CR_CAMPAIGN_SNAPSHOT配置文件，不提供客户端修改接口。没有已审核活动数据时不构造0%、68%或虚假贡献。有效快照包含campaign_id、scope=global、revision、current、target、release_state、next_zone_name、as_of、stages及published_revision；整数在JS安全范围内，target>0，release_state必须是locked/collecting/preparing/published，published必须有正整数published_revision，preparing/published须已达目标；stages包含zone_id/title/state/category。训练接口不修改该快照。该配置适配不代表正式结算贡献服务已完成。

客户端主卡与长卷共用快照，同活动只接受更高revision；切活动替换快照。前台每30秒查询，返回后台/停用中止请求并使旧响应失效。无数据/非法数据明确不可用，不能从进度推导准入。取消准入只取消本页等待，始终不创建或取消队列。

## UI05 运行扩展 v1

### 输入确认扩展 motion_version=2（向后兼容）

新客户端在/training/action中增加motion_version=2、inputs数组，每项为{seq,x,y}。seq为运行实例内连续输入序号，每项代表1/60秒方向意图，不接受客户端位置、伤害或完成结果。单批最多30项，服务端按自身单调时间积累可消费时间（最多0.5秒），只能消费预算内的输入帧；超过1秒无请求暂停并丢弃时间预算。返回input_ack表示消费或明确丢弃到的输入序号。客户端只保留未确认输入，按同一固定步长重演；视觉平滑偏移不写回预测状态。

pause/resume/retry清空时间预算，忽略随带输入；新步骤开始时本批剩余输入丢弃并确认，避免把前一步输入套到新出生点。输入序列必须连续且从input_ack+1开始；动作请求seq的原有幂等规则不变。未带motion_version的旧客户端保留v1行为，新客户端仅在快照motion_version=2时训练，避免新端连旧服务静默退化。此扩展不改变教程版本/已存检查点。

本节覆盖下文旧“仅内存/训练未开放”的限制。测试登录可带64位小写十六进制 `resume_key`（随机开发恢复凭证，本机私有存储），服务器映射稳定 account_id；Bearer仍短期有效，不提交到仓库。不提供正式账号认证。设置 CR_TEST_STATE 后 SQLite 保存角色、教程检查点和提交结果；进程重启会从步骤边界恢复，非逐帧恢复。

训练请求需要 Bearer、server_id、role_id、tutorial_version="1.0"，服务器验证本人归属。`/training/open`带 open_id（同一次打开重试复用）、replay；返回唯一 runtime_id，重复open_id不重置。同角色新打开替换旧运行实例，旧请求409。恢复未知版本返回409，不清空进度。

`/training/action`带 runtime_id、递增seq、command（move/interact/attack/pause/resume/retry）、x/y归一化方向。重复seq同载荷返回原结果，异载荷或旧seq409。服务器单调时间推进，每次最多0.25秒；超过1秒无有效请求则暂停并丢弃离线时间。pause/resume不推进模拟。客户端不得传完成、血量、位置或时间作为权威结果。

2026-10-27客户端恢复补充：单次请求仍为8秒；仅action在无HTTP响应（状态码<=0）的ConnectionError后，间隔0.25秒原样重传一次，保持runtime_id、seq和整个正文不变。等待重传期间停止新输入；进入后台或鉴权失效不继续重传。401、409及其他HTTP业务响应不使用此重传；open、save等请求不套用action策略。两次均失败后使用既有检查点恢复界面。服务端幂等回执与消息字段不变，旧客户端/服务兼容；不得将此策略套用于正式房间战斗消息。

`/training/save`带 mutation_id、runtime_id、expected_revision、kind(checkpoint/finished/skipped)。服务端采用自身训练结果；未通关拒绝finished，skipped不增加已学步骤，完成后不降级。进度与结果在同一SQLite事务提交。`/training/status`带原mutation_id返回committed/result或not_received。客户端先持久化不可变操作到私有文件；超时先查状态，not_received才同载荷重发，30秒未确认显示待确认并禁止新提交。

快照包含step(1..6)、phase、x/y、enemy_x/y、target_x/y、health、identity、alive、task_count、timer、paused、complete、learned_steps、progress_revision；显式训练世界2400×1600，障碍[900,300,220,300]与[1400,900,240,240]，速度260/秒、交互/攻击110、接触伤害55、巡逻危险半径95、追猎者110/秒。这些是开发训练绑定参数。每步边界自动存储，最终重试重计60秒，已完成再次练习replay不清旧完成记录。

仅绑定127.0.0.1:8787，正式架构接口补齐后适配，不作为已确定的生产接口。

- GET /health → 200 {"mode":"local-test","protocol":0}
- GET /policies → 200 {"is_production_document":false,"allow_publish":false,"message":"本地测试不代表同意正式协议。"}
- POST /dev/login，JSON {"acknowledge_test_mode":true} → 200 {"token":随机短期凭证,"expires_in":3600,"mode":"local-test"}；未确认400。
- GET /servers，Authorization: Bearer <token> → 200 {"servers":[{"id":"local-1","name":"本地联调服","status":"api-only"}]}；无效/过期凭证401。

## 角色联调扩展（开发环境）

### UI05 入口与 UI06 大厅扩展

以下 POST 均需有效 Bearer 凭证和 `{server_id,role_id}`，服务端检查归属；无效登录401，非本人角色404。
- `/tutorial/open`：返回 `can_skip=true`、`training_available=false`、`progress_revision`、`completion_kind`、真实 `role`。六步控制器未实现，不能提交 finished。
- `/tutorial/skip`：附 `mutation_id`、`expected_revision`；在锁内检查版本并记录 skipped。重复同 ID 同载荷返回原结果；异载荷409。原 finished 不降级，learned_step_ids 不增加。
- `/tutorial/status`：附原 mutation_id；返回 committed 及结果或 not_received。客户端超时先查原 ID，确认 not_received 才重发原载荷。
- `/lobby/open`：仅 onboarding_state=completed 放行，否则409 tutorial_required；返回角色与 `matching_available=false`。排名/全服进度服务未实现，客户端显示不可用。

仅当前登录及进程内存有效。客户端页面生命周期内保留原提交，未确认期间禁止重复跳过；退出编辑器/服务重启后不承诺恢复。兼容旧角色缺省进度0，跳过后 UI04 的 enter 返回 lobby。

角色数据仅保存在本次测试服务的内存中，服务重启即清除，不代表正式账号或存档。

- `POST /character/context`，携带 Bearer 凭证及 `{server_id}`。返回单角色容量、角色列表、允许外观和短期 `session_handle`；无效服务器为 404，失效凭证为 401。
- `POST /characters`，携带 Bearer 凭证及 `server_id`、`session_handle`、`context_version`、`mutation_id`、`appearance_id`、`normalized_name`。服务端以 `server_id + NFKC、trim、ASCII 小写名字键` 处理唯一性和容量；返回 `created` 或明确拒绝。相同 mutation_id 与完全相同负载幂等，载荷不一致返回 409。
- `POST /character/enter`，携带 Bearer 凭证及 `server_id`、`session_handle`、`role_id`、`mutation_id`。服务端只允许本人当前服务器角色进入；首次测试角色返回 `tutorial`，不会占用战局席位或启动对局。

这是 UI04 的开发联调契约，不能替代 FD1.0、正式登录、内容审核、数据库事务、匹配或 WSS 房间协议。

凭证只在内存，重启失效，不记录请求正文或Token。服务列表不代表可进入房间。无账号奖励、持久化、微信认证或正式协议同意。客户端超时8秒，连点锁，请求退出时取消；仅编辑器编译包含测试入口。

联调修订：/policies返回version=local-test-v1、terms和privacy测试说明正文，保留is_production_document=false与allow_publish=false。/dev/login请求必须附带policy_version=local-test-v1，否则409 policy_version_changed；旧测试入口不再使用。

UI06通知兼容扩展：campaign可附带next_zone_id，与stages内zone_id一致；旧快照缺失该字段仍可显示进度，但不弹展区发布通知。只有release_state=published、正安全整数published_revision且目标阶段state=published才可显示通知；本地已读仅控制显示，不授予奖励或准入。

## UI06 排行预览扩展
POST /lobby/ranking 使用与/lobby/campaign相同的鉴权与请求范围。成功回显范围并返回kind=ready、ranking={rank_board_id,season_id,scope:global,revision,as_of,rows:前三,self:当前角色记录或null}。开发服务读取CR_RANKING_SNAPSHOT（最多4MiB字符、10000行），文件无self，self由服务端在完整rows内按已认证角色ID查找；缺失或非法配置返回kind=unavailable，不能视为空榜。rows包含role_id/name/rank/score；ID唯一、rank正安全整数且非递减、score非负安全整数，同分保留配置顺序；revision非负安全整数。空榜仅在有效rows=[]时成立。无客户端写分接口，正式计分服务尚未接入。60秒前台缓存，手动刷新强制读取；同榜同赛季低revision忽略，新赛季完整替换。旧服务404显示局部失败，不影响核心资料。

UI06向后兼容能力字段：/lobby/open新增features数组，每项{module,enabled,reason}，module为character_outfit/inventory/civilization_codex/notice/settings/global_composite_rank。当前完整模块均未部署，enabled=false，reason为服务端说明；已有大厅排行预览独立，不等于完整榜单。客户端缺字段/未知模块不开放，不能以enabled替代服务端鉴权。旧客户端忽略新增字段。
