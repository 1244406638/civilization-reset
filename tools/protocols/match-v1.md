# FD09 匹配契约与内部调度

依据FD1.0第09章。预定HTTP：POST /v1/match/tickets {map_id,content_version,protocol_version}；GET/DELETE /v1/match/tickets/{ticket_id}；POST /v1/matches/{match_id}/ready {实际加载版本}；POST /v1/matches/{match_id}/leave {reason}。本轮不实现这些公网路由，不返回假的wss_endpoint/room_ticket。凭证短期且禁止日志，后续接真实通道时定义。

内部MatchCoordinator仅接受已认证/准入的服务器输入：playerId、worldId、mapId、clientCompatibility、protocolVersion、rulesVersion、contentVersion、appearance（服务端外观快照）。pool键覆盖全部6个兼容维度，playerId不允许双占。幂等相同池重复create回原票；不同池已有活动票ACTIVE_MATCH_EXISTS。新申请不信任客户端提供玩家身份或资格；接口适配层须先完成鉴权和资源准入。

服务端tick每次先推进时间边界，不能用客户端时间。waiting从池第一张有效票开始5秒收集，最多50真人，超额进入后续批次。分配状态assigned，markLoading进入loading，ready携带准确地图/规则/协议/内容版本进入ready。全部剩余真人ready立即开始；加载20秒边界先到则剔除未就绪票为expired，0就绪取消房间，有就绪补足50席并started。真人与机器人显式isBot。

waiting取消为cancelled；已分配cancel返回MATCH_ALREADY_ASSIGNED，leave在开局前移除；开局后leave记录abandoned但冻结名单不变，disconnect不改变席位。服务器finish结束后才释放活动占用。内部种子由服务器生成。公开快照为拷贝，不包含凭证。金额、贡献资格和对局伤害/胜负不由调度器裁决。时间单位毫秒，内部deadline不是UTC字段，HTTP适配后应转为协议时间。
