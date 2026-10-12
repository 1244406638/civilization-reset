# FD10 开发地图及输入扩展

唯一定义源map-movement-v1.json，generate_map.py生成TS数据和客户端Resources/RoomMap.json，禁止手工修改产物。房间按行A–L；每对水平/垂直相邻房间均有中心3格门，共17条连接，存在环路。障碍为空待正式坐标；墙和出生点布局是开发实现，不伪称正式美术地图。

WebSocket认证后先收到snapshot附带map_version和self_id；客户端加载并校验对应RoomMap，ready body新增map_version。缺失返回400 INVALID_ARGUMENT，不符返回409 LOADED_MAP_MISMATCH，旧客户端不能在未加载地图的情况下ready。

输入 {type:move,seq:<正整数>,x:<-1..1>,y:<-1..1>}，只接受这四字段；seq严格递增且不超过安全整数。y向上，客户端不提交坐标、时间或速度。每50ms至多按3600/20单位推进；超过300ms未收到新输入停止，断线/替换/离开清空输入；冻结不再移动。客户端20Hz发送当前方向，含零方向。输入不保存为战斗/奖励结果。

snapshot扩展motion:{self:{actor_id,x,y,ack},visible:[{actor_id,x,y,ack}]}。visible仅8格以内且墙体/障碍视线可达者；self始终可见。机器人只有静态席位位置，尚无AI行为。地图全图仅自身和静态点位；不使用visible作为地图雷达。新客户端拒绝未知map_version，不在不匹配地图上移动。服务器名单保留现有只读信息，不含未授权角色位置。


FD11–13兼容更新：ready另要求gameplay_version=fd11-13-development-1；快照seed不再公开，gameplay及动作协议见room-actions-v1.md。移动受藏匿/石化/前摇/淘汰约束，可见角色同时按规则及藏匿裁剪。


2026-10-10 additive开发装饰门：JSON新增decorative_doors，12个DEV-DOOR坐标由用户批准用于开发地图。kind固定decoration，不参与碰撞；生成器拒绝墙内/保护点重叠与重复ID。原碰撞/出生/连接数据逐字段一致，map_version保持兼容；客户端动态破坏以服务器gameplay.decorative_doors为准。正式坐标待确认。此前“机器人静态”已由FD23自主机器人实现替代。


2026-10-11客户端地图补充（不改网络字段）：全图记忆本局已收到的gameplay.nodes，标为最近已知状态；只消费self.hunt_hint，不推导目标坐标或读取Boss线索，快照超过350ms不显示追猎提示。新对局Gameplay=null清空节点记忆。静态藏匿柜/装饰门与自身屏幕矩形重叠且位于前景时降至35%透明度，仅渲染效果；不改变服务器视线与敌人可见集合，不改变碰撞。

地图生成额外校验：配置障碍必须有限正尺寸且在边界内；不能侵占50出生/48藏匿点脚底或3格门口。用1格网格、每边200单位采样验证点位可达，保守拒绝不连通配置；不替代正式地图导航和人工关卡验收。当前生成产物不变。

2026-10-12 生成校验补充：十二房间中心均作为任务设施候选点检查脚底半径与连通性，拒绝中心被障碍阻挡或封入孤岛。公共任务、调查和提交仍使用既有服务器房间中心规则，不增加协议字段、不改变当前地图或版本。
