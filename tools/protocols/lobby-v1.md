# FD08 开发大厅聚合协议

GET /v1/lobby，无查询参数，Bearer解析development-main唯一角色，FD00信封。无角色404 ROLE_NOT_FOUND、关联损坏503 PROFILE_UNAVAILABLE、未开始教学409 TUTORIAL_REQUIRED；已开始FD07允许暂停返回大厅。只读且不创建匹配票据。

data：server_id、profile（开发角色展示快照含role_id/player_id/world_id/revision）、wallet:null、wallet_available:false、selected_map_id:null、available_maps:[]、maps_available:false、world_summary:{kind:ready|unavailable,campaign?,message?}、leaderboard_summary:{kind:ready|unavailable,ranking?,message?}、unread_count:null、notifications_available:false、pending_results:[]、results_available:false、match_status_available:false、match_access:{allowed:false,world_eligible_remaining:null,block_reason:MATCH_SERVICE_UNAVAILABLE}。未知数组/null均配available标志，不表示确认没有结算或余额为0。无钱包时不能购买，贡献额度未知不会被冒充为0或当作禁赛原因。

兼容客户端训练/导航附加can_skip、training_available、progress_revision、features、matching_available=false。profile中onboarding_completion_kind投影新版进度状态，不修改存档。世界/排行使用CR_CAMPAIGN_SNAPSHOT和CR_RANKING_SNAPSHOT既有只读配置/验证与大小限制；各自失败仅kind=unavailable，排行self由认证角色计算，不能由查询指定。旧/lobby/*保留。

客户端校验profile.role_id/world_id、server_id、profile.revision以及当前开发版matching_available/match_access.allowed=false，未知新能力不自动开放。初次聚合后30秒分别刷新世界与排行，前台恢复重读聚合；该轮不实现未提供的结算事件源。


FD09兼容扩展：room_preview_available为房间子进程存活标志，编辑器可进入非计奖房间联调；正式matching_available和match_access.allowed仍false。此标志不代表正式资源、玩法或胜负服务就绪。

开发账本增量：可选development_summary={available,scope:"development",balance:string,codex_ids:string[],results:[{match_id,state:"pending"|"committed",outcome,score,collection_coin_delta:string}]}。只查询Bearer所属player_id；结果按持久化接收顺序倒序，最多20条，未提交结果delta为"0"且必须显示待确认，不展示拟发奖励为到账。余额无账本行表示已确认尚无开发入账、返回"0"，不创建钱包。失败只返回available=false/scope，其他模块仍可用。旧wallet/wallet_available等正式字段保持不变，旧客户端忽略新增字段；新客户端仅消费scope=development且字段有效的摘要。角色返回大厅与前台恢复刷新摘要，读取不标已读、不写奖励或正式进度。图鉴ID仅表示已持久化解锁，不凭空提供故事内容。


开发通知增量：可选development_notifications，第一分页及available标志，详见notifications-v1.md。正式unread_count与notifications_available不变；不可用不阻断大厅。


开发地图增量：可选development_map={scope:"development",map_id,map_version,width,height,columns,rows,room_count,link_count,room_preview_available}；数字来源于map-movement-v1.json生成，不读取客户端参数。单位沿用FD10（1000单位=1格），只提供静态摘要，无角色或隐藏位置。桥存活只代表可以尝试联调，最终准入仍由原匹配接口决定。正式selected_map_id/available_maps/maps_available保持原值。旧客户端忽略字段，新客户端不存在字段时保留旧准入流程；存在且与本地RoomMap资源不符时停止申请并显示版本不符。


2026-10-11 刷新消费约定：保留所有字段和正式能力关闭状态。客户端进入/前台恢复/对局返回立即读取聚合；前台停留30秒重查 development_summary 与 development_notifications，有待确认开发结算时2秒重查。两者从同一响应更新，不产生已读或领奖写入。独立刷新失败将钱包显示为未知，不重置角色/匹配连接；通知分页或弹窗操作期间延后应用，退出/后台/核心重载取消旧请求。文明/排行刷新失败不触发核心大厅重载，401仍按会话失效处理。此为轮询补偿，不宣称已实现服务器推送结算事件。

正式世界增量：wechat-mini绑定已选择的受控server/world和本人角色。FD07标准接口、/tutorial/open及/training/*仅允许fd07-v1；训练状态存中央角色，回执与引导同一事务，零经济收益，旧开发世界不变。正式/v1/lobby使用同一页面展示字段，scope=formal；不把正式结果/钱包写入开发账本。正式角色后的客户端路由复用既有训练/大厅/房间页面。
