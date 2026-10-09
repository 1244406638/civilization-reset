# FD21 开发外观 v1

GET /v1/profile/appearance：Bearer在development-main唯一角色；无查询参数。FD00信封data={scope:"development",role_id,player_id,base_avatar_id,slots:{head:null,outfit:"local-initial",back:null},revision,entitlements:["local-initial"]}。只投影FD05已拥有默认权益，不创建新权益。无角色404 ROLE_NOT_FOUND，损坏关联/非法已有配置503 APPEARANCE_UNAVAILABLE。旧角色无appearance_slots/appearance_revision时按已有appearance.outfit_id和版本1投影，GET不写入。

PUT同路径，仅{slots,expected_revision}；严格三个槽位、expected_revision正int32。当前唯一已具备素材和权益的组合为head/back=null、outfit=local-initial；其他配置409 APPEARANCE_INCOMPATIBLE。版本不符409 REVISION_CONFLICT（即使同值也先检查）。首次显式保存将规范slots与appearance_revision=1写进已有角色事务；相同保存不递增版本、不重发权益、不改角色/玩家ID或基础男女外观。业务快照与world_profiles使用现有事务，失败回滚内存且503 SAVE_FAILED。响应为同GET的权威资料，客户端成功后才确认保存。没有新套装时不存在换装视觉变化；不允许据此声称三套服装切换完成。

保留旧appearance.outfit_id与outfit_id兼容开局快照。head/back尚未提供资源不能装备。商店、价格、购买事务及动作预览不在本轮开放；背包入口只展示已有外观权益，非对局背包接口。回退旧版本可能忽略新增appearance_slots字段，部署遵循旧档案备份与恢复要求。
