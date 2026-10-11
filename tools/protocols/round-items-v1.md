# FD16 局内物品与公共任务协议

gameplay_version=fd16-items-development-1；ready必须匹配。公共节点和固定参数定义于fd1-rules-v1.json并生成两端。

action.interact复用，target_id可为公共节点Qxxx或可拾取实例；phase=begin/cancel。公共任务2秒，记忆0.5秒，其余立即拾取。新增action.drop：{type:"action.drop",seq:正递增整数,payload:{instance_id:"本人持有实例"}}。客户端不能指定物品种类、数量、坐标或权威结果；只允许丢弃目标/故事实物，受控状态拒绝。实例4秒本人捡回锁，别人可立即拾取。

gameplay.self新增interaction_kind/interaction_remaining_ms，memory及items（id、kind、variant）仅本人。gameplay.nodes含可见节点id/room/name/x/y/completed/reserved；gameplay.public_progress是本局0–100完成度，不是全服进度。items含可见实例id/kind/variant/amount/x/y/remaining_ms，无他人背包。

节点完成服务器写一次并发事务；按due、actor_id排序，后完成者获得public.already_completed事件。public.completed全局事件只有节点ID和完成度；4点记忆只记获胜者，不暴露他人库存。产物instance_id按房间种子和独立命名空间生成，全局不复用。ground/carried/dropped/expired账本为服务器内部数据，客户端不回写。

临时开发地图锚点按房间与生成地图合法位置确定；不引入未审核展示模板。FD15个人目标尚未分配，物品按普通掉落优先级，后续目标模块提高匹配物品/调查节点优先级。结算/图鉴权益未接。


内部实例账本包含match_id、实例ID/种类/变体/数量、state、owner、position、spawn_tick/expire_tick及pickup_lock_actor_id/pickup_lock_until_tick。记忆/生命拾取消耗地面实例并转入随身数值/生命，不保留可重复拾取的实例。账本不向客户端公开；未实现局外settled事务。


FD15兼容升级：当前ready版本fd15-objectives-development-1，双方同步更新，旧版本拒绝进入。新增私人目标快照及survey:/submit:交互目标，仍只提交action.interact意图；目标验收后实例状态consumed。详见objectives-v1.md；不改写FD18胜负/持久化结算。

2026-10-11 FD16本轮实现前验收：公共任务一次性/真人保留/88点记忆守恒/满血不耗血包/重复图鉴权益。补充异常掉落位置兜底：合法原点保留；否则从当前地图出生点、藏匿点及房间中心的合法锚点中按欧氏距离、x、y确定最近点。无有限坐标时以地图中心作确定性参考。这是现有开发地图锚点回退，不声称连续平面全局最近点求解；后续正式地图地面锚点待接入。实例ID/数量/锁定期限不改变，死亡与主动丢弃共用。M002独立物资/三种已审核盲盒展示模板未接入，不能标整章完成。
