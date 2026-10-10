# Boss/机器人开发协议

gameplay_version为fd23-boss-bots-development-1，ready精确匹配，两端同步更新；旧客户端不能进入新房间。
Boss普通攻击数值由用户批准为Demo临时值，见FD14-23-boss-bots任务；其他已知数值由FD1规则JSON生成。感知沿用开发视距，不使用隐藏者精确位置追踪。
新增npcs的kind=boss、boss_id及预警字段：range/angle/width、marker_x/marker_y；state为enter/chase/retarget/telegraph/recover/charge_warning/charge/search/break。坐标仍仅在玩家视线与距离范围内发送。boss_phase公开candidate_id、state、scan_warning_ms（无Boss坐标或扫描结果）；decorative_doors为公开静态装饰标识/位置/destroyed，不改变碰撞图。当前正式装饰门清单为空，B003不参与默认Demo随机。
机器人只接受本人的过滤视图，不能读取全图道具、隐藏人物、他人身份/私人目标；每250ms错峰决策，反应300–800ms，操作经Gameplay.input/action校验。机器人标识来源冻结名单，UI必须显示。服务端决定全部命中/淘汰/任务结果。
无运行时大模型调用；固定种子从可用Demo行为候选选择。缺失的正式Boss美术/动画不作为已验收候选宣传。

观战world同步boss_phase/decorative_doors公开展示字段；仍排除目标角色的身份、背包、私人目标、冷却、动作ack和扫描房间计数。
