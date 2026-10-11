# Boss/机器人开发协议

gameplay_version为fd23-boss-bots-development-1，ready精确匹配，两端同步更新；旧客户端不能进入新房间。
Boss普通攻击数值由用户批准为Demo临时值，见FD14-23-boss-bots任务；其他已知数值由FD1规则JSON生成。感知沿用开发视距，不使用隐藏者精确位置追踪。
新增npcs的kind=boss、boss_id及预警字段：range/angle/width、marker_x/marker_y；state为enter/chase/retarget/telegraph/recover/charge_warning/charge/search/break。坐标仍仅在玩家视线与距离范围内发送。boss_phase公开candidate_id、state、scan_warning_ms（无Boss坐标或扫描结果）；decorative_doors为公开静态装饰标识/位置/destroyed，不改变碰撞图。2026-10-10用户批准开发地图测试门：map-movement-v1.json定义12个DEV-DOOR门位，B003加入开发随机候选；正式门位仍待确认。字段/碰撞结构未变，保持现有gameplay_version兼容，旧客户端可能只显示装饰条，需更新客户端以显示新门美术。
机器人只接受本人的过滤视图，不能读取全图道具、隐藏人物、他人身份/私人目标；每250ms错峰决策，反应300–800ms，操作经Gameplay.input/action校验。机器人标识来源冻结名单，UI必须显示。服务端决定全部命中/淘汰/任务结果。
无运行时大模型调用；固定种子从可用Demo行为候选选择。缺失的正式Boss美术/动画不作为已验收候选宣传。

观战world同步boss_phase/decorative_doors公开展示字段；仍排除目标角色的身份、背包、私人目标、冷却、动作ack和扫描房间计数。

2026-10-11：FD23可选导演适配器已接入host，默认仍为离线确定性选择；四次请求预算及严格输出见director-wishes-v1.md。机器人保持不调用模型。
