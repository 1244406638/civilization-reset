# FD09 匹配契约与内部调度

## 开发房间接入扩展（2026-10-08）

认证方式沿用 Bearer 会话，身份只从世界角色获得。GET /v1/match/current 返回当前票或 null；POST /v1/match/tickets 接受 map_id=M001、content_version=local-bundled-v1、protocol_version=local-test-v0。GET/DELETE /v1/match/tickets/{id} 查询/取消；POST /v1/matches/{id}/ready 接受 map_id/protocol_version/content_version/rules_version=fd1-baseline-1；POST 同路径 /leave 接受 reason 字符串。未知/越权票不泄漏信息。

返回 ticket_id/status/match_id、UTC毫秒created_at/deadline_at；已分配时有 room_ticket（30秒、单次消费，每次查询轮换）、room_endpoint=/room。客户端只能将配置的API同源http/https改为ws/wss；明文仅限编辑器loopback。WebSocket首包 {type:authenticate,room_ticket}，服务端返回 {type:snapshot,room,timeline}，之后200ms一次快照，服务器50ms推进。未鉴权5秒断开；就绪须已连接；重连凭证通过认证API重新获取。禁止客户端时间和权威状态写入。room字段沿用内部只读快照但不公开ticket列表；timeline未开始为null。300秒frozen仅代表时间冻结，不包含尚未实现的胜负/奖励。

Python认证API通过私有stdin/stdout RPC连接Node子进程，不开放控制端口。/room仅转发到子进程loopback监听；没有可用子进程时503。重启丢失临时票据时明确TICKET_NOT_FOUND，不恢复本地分数。大厅增加room_preview_available；正式matching_available保持false，不把开发房间称为完整可玩比赛。既有旧客户端忽略新增字段。

核心阶段记录（20e5193）：依据FD1.0第09章预定HTTP创建/查询/取消票据、就绪与离开；该阶段仅内部调度，不返回假的连接地址或凭证。后续实现的开发房间接口和限制以上方“开发房间接入扩展”为准；正式资源加载与完整比赛仍未验收。

内部MatchCoordinator仅接受已认证/准入的服务器输入：playerId、worldId、mapId、clientCompatibility、protocolVersion、rulesVersion、contentVersion、appearance（服务端外观快照）。pool键覆盖全部6个兼容维度，playerId不允许双占。幂等相同池重复create回原票；不同池已有活动票ACTIVE_MATCH_EXISTS。新申请不信任客户端提供玩家身份或资格；接口适配层须先完成鉴权和资源准入。

服务端tick每次先推进时间边界，不能用客户端时间。waiting从池第一张有效票开始5秒收集，最多50真人，超额进入后续批次。分配状态assigned，markLoading进入loading，ready携带准确地图/规则/协议/内容版本进入ready。全部剩余真人ready立即开始；加载20秒边界先到则剔除未就绪票为expired，0就绪取消房间，有就绪补足50席并started。真人与机器人显式isBot。

waiting取消为cancelled；已分配cancel返回MATCH_ALREADY_ASSIGNED，leave在开局前移除；开局后leave记录abandoned但冻结名单不变，disconnect不改变席位。服务器finish结束后才释放活动占用。内部种子由服务器生成。公开快照为拷贝，不包含凭证。金额、贡献资格和对局伤害/胜负不由调度器裁决。时间单位毫秒，内部deadline不是UTC字段，HTTP适配后应转为协议时间。


FD10增量：ready新增必填map_version=fd10-development-1，缺字段400、不匹配409 LOADED_MAP_MISMATCH。WebSocket方向输入与过滤位置快照见map-movement-v1.md。旧客户端不能在未加载地图时就绪。


FD11–13兼容更新：ready另要求gameplay_version=fd11-13-development-1；快照seed不再公开，gameplay及动作协议见room-actions-v1.md。移动受藏匿/石化/前摇/淘汰约束，可见角色同时按规则及藏匿裁剪。

2026-10-10客户端恢复补充（HTTP结构不变）：本地取消记录v1只含version/scope/ticket；scope由服务地址+已认证角色所属服/角色组成，不存token/room_ticket。取消前持久化，恢复优先GET原票，仅waiting可DELETE；404再GET current，明确为空则结束，不重排，不同票据不可沿用旧取消意图。未知结果保留原记录，终态/已分配权威响应后清除。旧客户端不受新增本地文件影响。该记录不是服务端operation_id收据，也不提供正式入队幂等操作查询。

## 入队回执扩展（2026-10-10）
新POST /v1/match/tickets在原三字段外同时提供operation_id/source_navigation_id（32位小写hex）。GET /v1/match/operations/{operation_id}返回data={operation_id,state,code,ticket,retry_after_ms}，state为not_received/pending/committed/rejected；ticket仅committed有值，需服务器重新签发连接凭据。POST新格式也返回该结构。操作身份从认证世界角色取，业务比较包含世界、map/content/protocol/source_navigation_id；昵称、凭据不参与。相同ID异负载409 OPERATION_CONFLICT；同角色同source_navigation_id不同ID409 NAVIGATION_CONSUMED。记录无限期保留于开发SQLite（后续保留策略需明确），不存room_ticket。
服务先持久pending再调用房间create_operation，房间按player+operation保存业务hash和原ticket。查询pending按同房间实例查询/重试原操作，无法确认保持pending；实例已更换明确rejected/MATCH_OPERATION_INTERRUPTED。committed的临时票已不存在时返回原ticket_id/status=expired，绝不重新创建。旧三字段POST不变；新客户端遇旧服务404/不兼容结构停止并提示，不退回旧入队。HTTP字段无自动生成类型；两端显式适配并同步测试。

2026-10-10展示扩展：Ticket.queue为本候选{candidate_id,revision,capacity,human_slots,bot_slots,phase,can_cancel}，无候选时null；修订仅在该实例候选人数/阶段变化时增加。waiting只计本批最多50真人；分配时服务端创建真实预留席位并以初始男女外观填充机器人，加载超时剔除后重新补足，started冻结名单。客户端不得用全服排队数代替本场人数。旧客户端忽略queue。

2026-10-10加法兼容：内部票据回执增加content_version/protocol_version/rules_version，取开局池冻结值，用于认证恢复。签名模式新票据取已发布清单content_version，不把manifest_version当内容版本；原房间ready仍校验原池。


2026-10-11复核：加载阶段离开立即重建预留名单和queue人数，未就绪者仍等待至既有deadline；仅started名单冻结。票据可连接时加法返回wss_endpoint="/room"，与room_endpoint相同，客户端仍仅可按配置API同源推导WebSocket地址（生产HTTPS对应WSS）。旧room_endpoint保留，不改变30秒单次room_ticket；只读entry不签发凭证/地址。
