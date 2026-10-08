# FD14 巡逻者开发协议

gameplay_version升级fd14-patrol-development-1，ready沿用版本精确匹配，旧客户端无法就绪。固定参数由fd1-rules-v1.json生成。

gameplay新增npcs数组：id、kind=patrol、x/y、state、aim_x/aim_y、telegraph_remaining_ms。仅发给自身8格（视野收缩按0.8）且视线可达的接收者；没有target_id、线索列表、路径、隐藏者坐标。客户端渲染预警扇形，不计算伤害。

actor.eliminated私有事件增加reason=patrol、source_id；attacker_id只有最后有效玩家伤害距NPC命中不超过4秒时才填写，否则空串。没有额外生命包，剩余库存按原实例ID掉落。此事件不是持久化奖励或目标完成。

内部AI输入只包含可感知的非隐藏存活玩家、公开足迹和静态地图。失去视线仅保留最后感知点，不读取持续坐标。初始临时路线为开发地图各房间中心，3个起点均分；正式关卡配置待确认。未定义攻击声范围故暂不使用声音线索；没有模型决策。
