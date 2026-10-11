# FD21 开发外观 v1

GET /v1/profile/appearance：Bearer在development-main唯一角色；无查询参数。FD00信封data={scope:"development",role_id,player_id,base_avatar_id,slots:{head:null,outfit:"local-initial",back:null},revision,entitlements:["local-initial"]}。只投影FD05已拥有默认权益，不创建新权益。无角色404 ROLE_NOT_FOUND，损坏关联/非法已有配置503 APPEARANCE_UNAVAILABLE。旧角色无appearance_slots/appearance_revision时按已有appearance.outfit_id和版本1投影，GET不写入。

PUT同路径，仅{slots,expected_revision}；严格三个槽位、expected_revision正int32。当前唯一已具备素材和权益的组合为head/back=null、outfit=local-initial；其他配置409 APPEARANCE_INCOMPATIBLE。版本不符409 REVISION_CONFLICT（即使同值也先检查）。首次显式保存将规范slots与appearance_revision=1写进已有角色事务；相同保存不递增版本、不重发权益、不改角色/玩家ID或基础男女外观。业务快照与world_profiles使用现有事务，失败回滚内存且503 SAVE_FAILED。响应为同GET的权威资料，客户端成功后才确认保存。没有新套装时不存在换装视觉变化；不允许据此声称三套服装切换完成。

保留旧appearance.outfit_id与outfit_id兼容开局快照。head/back尚未提供资源不能装备。商店、价格、购买事务及动作预览不在本轮开放；背包入口只展示已有外观权益，非对局背包接口。回退旧版本可能忽略新增appearance_slots字段，部署遵循旧档案备份与恢复要求。

## FD21 2026-10-11 增量（覆盖上述商店未开放状态）

用户授权三套AI生成Demo外观与临时价格：star-atlas / bronze-watch / frost-rover，outfit槽，各20收藏币。默认仅development-main使用开发账本，正式世界默认空目录。CR_COSMETIC_CATALOG可指向外部JSON（world_id→商品数组），启动时严格校验；asset_id仅允许已随包提供的三套，不允许动态下载任意地址或加载未知渲染资源。替换商品需更新offer_version，不得悄悄修改相同版本价格；已购记录保存原商品描述，删除或下架目录不删除权益。

GET /v1/shop/offers?cursor=0&limit=20：Bearer当前选择世界（开发账号未选服可读取其development-main唯一角色），cursor非负整数、limit=1..20。data={scope,display_name,player_id,collection_coin:string,items:[{offer_id,offer_version:int,item_id,name,slot,price:string,base_avatars:array,asset_id,active,owned}],next_cursor:int|null}。正式登录不能落入开发账本。

POST /v1/shop/purchases仅{offer_id,offer_version}，拒绝客户端price/player/world等字段。事务BEGIN IMMEDIATE先检查商品与版本，再检查已有权益、兼容与钱包，扣款/权益/唯一(scope,player,item)流水一并提交；返回{entitlement,collection_coin,transaction_id}。重复请求返回ALREADY_OWNED、不再次扣款。其他业务错误OFFER_CHANGED / INSUFFICIENT_BALANCE / APPEARANCE_INCOMPATIBLE；未知钱包503，不当成0。客户端超时必须刷新核对，不能自行增权益或减币。

GET/PUT /v1/profile/appearance保持原请求格式，增加owned_items（购买时冻结的商品描述），entitlements含已购权益；正式分支scope=formal。已保存新外观使用持久化cosmetic_appearance版本；expected_revision先校验，同值保存不增版本。三个槽位全量提交，只有已拥有且匹配槽位/基础外观的内容可装备；head/back目前允许null。旧初始装扮路径兼容。对局入队从权威装扮构造既有appearance快照，之后不回写已有票据/房间；不新增任何战斗属性。

资产为三视图2D挂点Demo，并非完整骨骼蒙皮。当前动作库与碰撞复用；生产骨架与分层遮挡质量仍需独立验收。回滚旧程序会忽略cosmetic_*表且无法展示新装扮，须保留数据库和资产，不能据此删除权益。
