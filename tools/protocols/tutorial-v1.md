# FD07 三组教学进度接口（开发世界）

依据FD1.0第07章，版本fd07-v1。旧/training六步训练保留，不映射为新版已完成。当前开发世界一账号一角色，由Bearer账号解析其development-main档案，客户端不能指定别人的player_id。标准FD00信封。未创建角色返回404 ROLE_NOT_FOUND。

- GET /v1/tutorial：data为记录；尚未创建记录则只读返回not_started/G01/revision=0/updated_at=null，不写入数据库。
- POST /v1/tutorial/start：仅{tutorial_version}。创建或恢复in_progress当前阶段，重复start不加revision。completed/skipped保持原终态；重练应使用独立训练运行实例，不能改写正式记录。
- POST /v1/tutorial/progress：仅{tutorial_version,stage_id,status,expected_revision}。status只允许completed。服务端校验版本、当前stage及revision；G01完成后恢复G02，G02后G03，G03后completed。旧revision409 REVISION_CONFLICT，跨阶段409 STAGE_ORDER_INVALID。重复响应丢失后先GET核对，禁止以新revision自动提交下一阶段。这里仅接收无经济收益教学报告，不接受正式胜负/金币/贡献。
- POST /v1/tutorial/skip：仅{tutorial_version}。not_started/in_progress变skipped；重复skip不改revision，completed不降级为skipped。can_skip=false返回409 SKIP_NOT_ALLOWED。

记录{player_id,tutorial_version,stage_id,status,revision,updated_at}；stage_id表示待进行阶段（completed时为G03），status为not_started/in_progress/completed/skipped。updated_at为服务器UTC时间，revision每次真实变化加1。仅在角色下保存fd07_tutorial，不改旧训练进度、默认权益、经济或正式对局字段。写入失败503 SAVE_FAILED并回滚内存；未知版本409 TUTORIAL_VERSION_UNSUPPORTED，损坏记录503 TUTORIAL_STATE_UNAVAILABLE，不重建空记录。

本轮只实现进度接口/存储，不自动接入旧训练完成回调，不改变FD06当前路由。三组实际地图/回血/提交交互、训练客户端接入、新旧引导切换及设置重练入口待后续；不可标FD07整章验收通过。
