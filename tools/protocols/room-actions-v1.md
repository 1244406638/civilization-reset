# FD11–13 开发房间动作协议

固定数值统一添加到fd1-rules-v1.json，由generate_rules.py生成两端。客户端不得裁决伤害、进入完成、身份、掉落或奖励。

认证WebSocket新增：

- `{type:"action.interact",seq:1,payload:{target_id:"A-1",phase:"begin"}}`，取消/退出为phase=cancel。
- `{type:"action.attack",seq:2,payload:{role_epoch:1,aim_x:1000,aim_y:0}}`。

seq为独立于move.seq的正安全整数，严格递增；相同/更旧序号不重复执行。payload拒绝多余字段，方向有限且不能零向量。服务器返回`{type:"action.result",seq,code}`，OK为请求获准，非“攻击命中/交互完成”。状态不满足返回业务代码，合法拒绝不关闭连接。客户端通过后续snapshot确定结果；断线不重发未知动作。

snapshot扩展gameplay_version=fd11-13-development-1、gameplay。ready新增必填gameplay_version；旧客户端不可在缺少状态约束时进入新版房间。客户端加载对应支持版本后报告就绪。

gameplay.self包含health/alive/role/role_epoch/attack_enabled_tick/cooldown_remaining_ms/stone_remaining_ms/protection_remaining_ms/hide_state/hide_id/hide_remaining_ms/hide_warning/action_ack/context/pending_attack。context仅当前可执行且最高优先级目标；无有效目标为null。role只对自己下发，房间公开快照移除随机seed，避免推算未来身份。

gameplay.warning只有effective_tick/rule_id/closing_hides（固定于预警，实际关闭列表仅规则R003有效）；没有未来追击者名单。gameplay.rule_id单值；closed_hides只当前规则关闭点。gameplay.visible仅当前有观察权限角色的health/alive/stone/attack表现，无身份或隐藏点。motion.visible也裁掉完全藏匿者，且按R002缩小范围。gameplay.footprints只R001有效、未过期、8格及LOS内位置；gameplay.items同样按可见性过滤，没有全地图物品雷达。

服务器每帧顺序：冻结优先→身份/规则边界→到期攻击（按actor_id排序）→交互完成→状态解锁/移动→足迹/物品过期。受击先取消同帧将完成的交互。攻击期间原地锁方向；身体重叠仍不形成堵门墙。藏匿中移动不自动离开，需取消/退出或服务器超时/规则驱离。断线退出藏匿并取消前摇，但不退冷却。

当前实际交互来源：掉落生命包优先0、藏匿点优先3、故事掉落优先5、其他掉落优先6；提交点/任务物品/公共节点待相应模块提供权威状态，不能从客户端生成。记忆拾取0.5秒；生命包和目标物品按可拾取状态即刻生效。R004暂不可选，Boss搜查和间接击杀外部入口待FD14接入。所有持有物和掉落为单局内存，不入局外背包、不结算奖励。


FD14更新：当前gameplay_version为fd14-patrol-development-1，新增npcs及NPC淘汰原因/间接归因，参见patrol-v1.md；旧版ready不兼容。


FD16增量以round-items-v1.md为准：gameplay_version=fd16-items-development-1，新增公共节点/物资/本人库存/主动丢弃；FD14以来实际顺序为冻结→身份边界→物资生成与权威移动→玩家攻击→NPC命中→仍有效交互完成，公共完成按due及actor_id排序。个人目标优先级待FD15接入。


FD15兼容升级：当前ready版本fd15-objectives-development-1，双方同步更新，旧版本拒绝进入。新增私人目标快照及survey:/submit:交互目标，仍只提交action.interact意图；目标验收后实例状态consumed。详见objectives-v1.md；不改写FD18胜负/持久化结算。


FD17升级：当前ready为fd17-connection-development-1；新增断线/主动退出淘汰与认证重连，详见connection-lifecycle-v1.md。每帧先处理失联宽限超时，再处理移动/战斗；冻结先判离线淘汰再冻结所有操作。断线动作返回DISCONNECTED，不接收权威结果。


FD17观战升级：当前ready=fd17-spectating-development-1，新增spectate命令及独立spectator公开快照，详见spectating-v1.md。观战不改变本人actor、连接宽限或动作权限；旧版ready拒绝。


FD18结果核心：当前ready=fd18-result-development-1。冻结先处理离线淘汰，再记录一次性结果预览，后续动作无效；result_preview仅本人，观战白名单不包含它。详见results-v1.md，当前无正式奖励事务。

2026-10-10显示增量：gameplay.self增加attack_aim_x/attack_aim_y，pending_attack时为服务器锁定的攻击方向，无前摇时为0。只读展示，不接受客户端命中结果；旧客户端忽略，新客户端使用既有规则半径/夹角。

2026-10-10：R003保留每间房至少一个藏匿点。R004加入普通轮候选，生效后每MemoryTrackingIntervalMs采样存活在线story携带者房间（含藏匿），每次替换内部去重集合，空采样清空；规则结束停止采样，最后集合留给本局Boss一次调查。此跨轮保留为用户批准Demo临时规则，最终轮仍R000。线索无玩家ID/坐标，不序列化。旧客户端字段兼容但名称需更新。


2026-10-11客户端按住适配：public/survey/submit/memory按下发begin、松开发cancel；等待begin响应期间保存本地取消意图，响应解除单动作锁后发送，不根据本地计时宣称完成。地图/详情/失焦释放按住；断线清空不重发未知动作。短交互不变，网络字段兼容；无攻击身份不绘制攻击按钮。
