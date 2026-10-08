# FD17 连接生命周期

ready gameplay_version=fd17-connection-development-1，旧版拒绝ready。心跳采用WebSocket控制帧：服务端每2秒发含随机挑战的ping，只接受当前连接对应pong，6秒无有效响应记断线并关闭。失联15秒宽限从服务器记录时刻起，不由客户端上传。

POST /v1/matches/{match_id}/reconnect 请求{}，认证沿既有会话与世界角色。data保留ticket_id/status/match_id/room_ticket/room_endpoint，增加actor_id/match_state/protocol_version/content_version/wss_endpoint（相对同源/room；本地编辑器通过现有隧道ws连接，正式wss尚待部署）。历史已结束或新局替换后拒绝重连。死者可重连读取自身淘汰状态，不能操作或复活。

POST .../leave：reason及可选confirm_abandon=true；正式开局存活且未冻结时缺少确认返回ABANDON_CONFIRMATION_REQUIRED。确认立即淘汰并释放活动票据，非普通断线。已淘汰/加载阶段无需确认。

gameplay.self新增connection_state（online/disconnected）、reconnect_remaining_ms、elimination_reason。原因player_attack/patrol/abandoned/disconnect_timeout/offline_at_freeze。目标accepted保留；断线/主动放弃不产生玩家击杀归因。服务端冻结后不再改变比赛结果。个人网络信息不发其他角色。

换局后历史票据读取返回inactive（已退出/结束保留abandoned/finished），不发凭证；曾签发的旧局凭证认证时再次检查活动票据归属，不能替换新局连接。


FD17观战升级：当前ready=fd17-spectating-development-1，新增spectate命令及独立spectator公开快照，详见spectating-v1.md。观战不改变本人actor、连接宽限或动作权限；旧版ready拒绝。
