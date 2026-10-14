# FD07 三组教学进度接口（开发世界）

## 方向危险提示扩展（2026-10-14）
显示补充：idle/recover也显示浅色扇形作为训练范围教学，telegraph才高亮并进行锁定预警；idle方向跟随敌人对玩家的方向，telegraph/recover保持锁定。常显范围不代表每帧攻击，不改变伤害时刻。
`/training/open`可传`danger_version:1`（仅fd07-v1），缺省0保持旧接触危险逻辑。运行实例绑定此版本；action/open版本不符返回409 VERSION_CHANGED；未知版本拒绝。save/status旧日志不要求该字段。新客户端遇到未回传版本1的服务停止训练并提示更新。
新快照附加danger_version、danger_phase（idle/telegraph/recover）、danger_timer、danger_aim_x/y、danger_radius、danger_degrees。方向采用训练坐标（y向下），在telegraph开始时锁定；圆心为enemy_x/y，前摇及恢复不移动敌人。G02避险半径95，G03半径55，角度100°、前摇0.8秒、恢复1.2秒（Demo临时配置，训练单位不是正式格）。服务器仅前摇结束检查距离、角度及墙体遮挡，暂停冻结计时，重试清空。客户端不能提交伤害或攻击结果。

依据FD1.0第07章，版本fd07-v1。旧/training六步训练保留，不映射为新版已完成。当前开发世界一账号一角色，由Bearer账号解析其development-main档案，客户端不能指定别人的player_id。标准FD00信封。未创建角色返回404 ROLE_NOT_FOUND。

- GET /v1/tutorial：data为记录；尚未创建记录则只读返回not_started/G01/revision=0/updated_at=null，不写入数据库。
- POST /v1/tutorial/start：仅{tutorial_version}。创建或恢复in_progress当前阶段，重复start不加revision。completed/skipped保持原终态；重练应使用独立训练运行实例，不能改写正式记录。
- POST /v1/tutorial/progress：仅{tutorial_version,stage_id,status,expected_revision}。status只允许completed。服务端校验版本、当前stage及revision；G01完成后恢复G02，G02后G03，G03后completed。旧revision409 REVISION_CONFLICT，跨阶段409 STAGE_ORDER_INVALID。重复响应丢失后先GET核对，禁止以新revision自动提交下一阶段。这里仅接收无经济收益教学报告，不接受正式胜负/金币/贡献。
- POST /v1/tutorial/skip：仅{tutorial_version}。not_started/in_progress变skipped；重复skip不改revision，completed不降级为skipped。can_skip=false返回409 SKIP_NOT_ALLOWED。

记录{player_id,tutorial_version,stage_id,status,revision,updated_at}；stage_id表示待进行阶段（completed时为G03），status为not_started/in_progress/completed/skipped。updated_at为服务器UTC时间，revision每次真实变化加1。仅在角色下保存fd07_tutorial，不改旧训练进度、默认权益、经济或正式对局字段。写入失败503 SAVE_FAILED并回滚内存；未知版本409 TUTORIAL_VERSION_UNSUPPORTED，损坏记录503 TUTORIAL_STATE_UNAVAILABLE，不重建空记录。

本轮只实现进度接口/存储，不自动接入旧训练完成回调，不改变FD06当前路由。三组实际地图/回血/提交交互、训练客户端接入、新旧引导切换及设置重练入口待后续；不可标FD07整章验收通过。

## 2026-10-08 实际训练扩展

覆盖上一段“尚未接入”的当轮状态：/training/*请求可携带rules_version=fd07-v1（tutorial_version仍为1.0，旧日志兼容）；未带字段继续旧六步。新版snapshot增加rules_version、stage_id、map_opened、submitted。新增map意图，仅表明玩家实际打开地图；交互仍由服务端位置判定。运行实例绑定规则版本，混用409 VERSION_CHANGED。新客户端只播放fd07-v1快照。

内部仍用step1–6承载既有场景资源，显示与持久检查点为G01(step1–2)、G02(step3–5)、G03(step6)。G01先打开地图再到达目标，公共节点交互后完成。G02石化结束进入heal，接近血包并interact才恢复生命，再避开危险完成。G03 phase=collect→submit→survive，采集不等于提交，只有提交后存活到60秒开发演练结束才完成。仅整组完成推进fd07_tutorial，未完成组重新open从组起点恢复。旧learned_steps/training_step不改变。

自动组保存与角色快照同事务；progress_revision继续作为保存并发版本，fd07_tutorial.revision校验运行中外部进度变化。completed/skipped再次练习自动replay，不覆写历史FD07终态。保存skipped与finished分别记录，checkpoint不授予完成。新FD07记录存在时，FD06与大厅准入按其状态判断，否则兼容旧引导。原保存日志按原载荷恢复。

新版保存receipt.completion_kind为in_progress/completed/skipped；大厅role.onboarding_completion_kind投影新版状态，旧存档字段本身不修改。地图intent清空移动时间预算；客户端关闭地图须等待暂停确认后发resume。

## 配置扩展
GET /v1/tutorial及start/progress/skip成功data附加training_config；原记录字段不变，附加配置不写入角色。新版/training快照也包含同源配置。配置字段：rules_version=fd07-v1、motion_version=2、stage_ids=[G01,G02,G03]、move_speed=260、identity_warning_seconds=15、stone_seconds=2、survival_seconds=60。均为既有开发训练常量，非正式比赛参数。客户端只接受支持的配置组合，否则停止训练并提示版本不兼容；旧客户端忽略附加字段，legacy-six快照不变。设置入口未完成组恢复原组，终态重练保留历史状态。

## 几何唯一来源（2026-10-10）
既有开发几何转入tutorial-geometry-v1.json，由generate_tutorial_geometry.py生成两端常量和可行走判定。坐标、边界、半径、障碍均与旧版本相同；场景/地图/预测共同读取。无网络字段变化，新旧服务兼容，不增加碰撞或改动通路。未来改变几何须另行更新兼容版本与双方测试，不能只改图片。

正式世界增量：wechat-mini绑定已选择的受控server/world和本人角色。FD07标准接口、/tutorial/open及/training/*仅允许fd07-v1；训练状态存中央角色，回执与引导同一事务，零经济收益，旧开发世界不变。正式/v1/lobby使用同一页面展示字段，scope=formal；不把正式结果/钱包写入开发账本。正式角色后的客户端路由复用既有训练/大厅/房间页面。
