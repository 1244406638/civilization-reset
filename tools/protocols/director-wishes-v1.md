# FD23 导演与愿望 v1

导演在房间服务器内运行，无客户端配置入口。选择槽50s→80s规则、110s→140s规则、170s→200s规则、210s→240s Boss；预警前固定结果，20s规则沿用种子，最终附加规则R000。请求上限4，1500ms墙钟超时且游戏时钟越过截止也丢弃。输入严格为map_id、phase、aggregate_population（总存活数）、recent_rule_ids、candidate_ids、budget（计入本次请求后的剩余次数）。输出仅kind=rule|boss、selection_id、reason_code=VARIETY|DENSITY|FALLBACK。非法JSON/额外字段/类型或候选错误全部回退；候选不修改角色身份和奖励。可注入服务端适配器，未配置时零外部请求、完整种子回退。

POST /v1/wishes：Bearer账号会话，Idempotency-Key=32位小写十六进制。请求仅text、category及可选related_entry_id、match_id；category=exhibit|story|item|npc|experience。text去首尾空白后1–100 Unicode码点，拒绝控制字符/孤立代理项。related_entry_id若提供必须为目录中已知ID；match_id若提供只接受账号已有结算记录关联，不信任客户端声明。无客户端时间/状态/奖励参数。按服务器北京时间日期每账号最多3条，唯一操作键跨日期重试不重复消费；相同键不同正文409 IDEMPOTENCY_CONFLICT，超额429 WISH_DAILY_LIMIT。返回wish_id/status=received/remaining_today，不返回其他人的原文。普通日志不记录愿望。

状态迁移仅内部审核流程：received→aggregated→proposed→approved/rejected；approved→released。拒绝跳级，无公开状态修改接口。每次变更保存审计记录，released必须关联非空已发布版本标识；此存储约束不等于内容审核/资源发布系统已完成。

房间host通过CR_DIRECTOR_ENDPOINT（HTTPS、无用户信息/查询/片段）可选连接内部JSON选择网关，CR_DIRECTOR_API_KEY为仓库外环境中的供应方凭证。重定向拒绝、响应最多1024字节，沿用导演AbortSignal。不是微信令牌或玩家会话。未配置默认不联网；本轮未配置真实供应方。既有游戏消息结构与版本保持兼容，选择范围仍为已实现规则/Boss。
