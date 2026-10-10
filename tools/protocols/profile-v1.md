# FD05 世界角色档案开发契约

2026-10-11原文三字段兼容：POST只提交world_id/display_name/base_avatar_id时，服务端按排序后的原始载荷SHA-256派生稳定mutation_id；同账号同世界相同请求可回放结果。显式mutation_id仍支持且保留异载荷冲突保护。客户端可继续使用原操作ID恢复。唯一约束仍是最终防重保障，派生摘要不是账号认证。

2026-10-11创建补充：新角色同事务写入fd07_tutorial={player_id,tutorial_version:fd07-v1,stage_id:G01,status:not_started,revision:0,updated_at:null}。CR_NICKNAME_RULES可指定仓库外JSON `{version,blocked_exact:[],blocked_contains:[]}`；两数组各不超过10000项，每条1–64字符，经NFKC/trim/casefold比较。命中NAME_REJECTED，未配置开发模式仍仅格式校验；损坏/不可读规则503 NAME_REVIEW_UNAVAILABLE，不写幂等终态，原mutation_id可重试。新旧创建入口使用相同审核。空规则配置不等同人工批准正式审核；发布规则由项目提供。

依据 FD1.0 第05章及 FD00 响应信封。本轮实现只支持目录内 development-main 世界、local-1 开发服；不提供任意世界创建。Bearer 开发会话必需；所有读取也校验所有权。正式文本审核未接入，不能作为正式发布接口。

- GET /v1/profile/roles?world_id=development-main：data={world_id,profile,roles}。无角色时 profile=null、roles=[]；不创建空档案。
- GET /v1/profile/roles/{role_id}：data={world_id,profile,role}；非本人或未知角色均404 ROLE_NOT_FOUND。不接受附加查询参数。
- POST /v1/profile/roles：字段仅 world_id,display_name,base_avatar_id,mutation_id，mutation_id为1–64字符。返回data={kind:created,profile,role}或data={kind:rejected,error:{code,retryable:false,outcome_unknown:false}}。业务拒绝也记幂等结果；同账号/世界/操作ID异载荷409 MUTATION_PAYLOAD_MISMATCH；同载荷重发返回原结果。传输/存储失败不记终态，可用原ID重发。
- profile：player_id,world_id,revision,created_at,default_entitlements。角色：role_id,player_id,world_id,display_name,base_avatar_id,appearance={outfit_id},revision,created_at；保留旧开发字段供教学/大厅兼容。仅支持已提供的appearance_female_01/appearance_male_01，两者均可选择；默认权益仅local-initial，无币或奖励。
- 新角色与世界档案、默认权益、旧版教学初始记录、幂等结果在同一次SQLite事务中保存。world_profiles主键(account_id,world_id)，role_id/player_id各自唯一；并发新旧接口不能生成第二个世界角色。
- 原/characters接口继续有效，使用同一创建器和数据库约束。/character/context增加world_id、profile_version=1、profile。旧操作日志路径/幂等结果不变，客户端可先保留旧提交方式以恢复已保存操作。
- 旧数据迁移：local-1映射development-main，角色ID/名称/教学进度保留；新player_id稳定派生自账号和世界，旧created_at未知时null，绝不伪造历史时间。旧档案冲突或损坏则启动失败，保留原state数据；不能清空后继续。新增SQL表在同一迁移事务中落盘。不要降级到不维护world_profiles的旧服务后继续写入；回退须停止服务并恢复部署前SQLite备份。

昵称遵循local-test-v0.md的FD05覆盖规则。500/503与读取失败不得解释为无角色。数据库读写权威仍是开发服务；正式多服共享存储、FD06恢复和审核供应商尚未接通。


2026-10-10补充：中央正式档案后端及同世界共享读取已实现，见formal-integrity-v1.md；开发档案保持原契约。正式身份provision与客户端正式世界页面仍未发布，不把旧开发账号自动转为正式。
