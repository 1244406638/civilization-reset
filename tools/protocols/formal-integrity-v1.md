# FD00/18/19/20 中央正式账本 v1

2026-10-14内测展示扩展：overall同一路径在会话选择development-main（或未选择但已有唯一开发档案）时返回scope=development、score_rule_version=development-best10-v1；仅查询development_results已提交成绩和development_starts开局北京时间周，不读取训练或正式账本。最佳10场排序同FD20，达成顺序按原提交rowid重放且仅三项值变化时更新；历史账本未记录提交时间，updated_at=null，UI显示“内测成绩·实时读取”及generated_at，不伪造时间。正式世界分支不变。
无显式CR_RANKING_SNAPSHOT/CR_CAMPAIGN_SNAPSHOT配置时，大厅预览使用实时内测排行榜和九阶段规划。遗留scope=global表示大厅共享视图，附加data_scope=development明确内测；长卷当前0贡献、后续target=0/release_state=configuration_required、只展示已有M001。此路径不发放贡献、不发布新地图、不创建正式账本。显式配置但损坏时仍报模块不可用，不静默替代。

仅服务器内部接入：FormalWorldStore，同世界各游戏服务器必须调用同一中央存储服务；禁止将各服本地SQLite各自部署后称为共享。单机多个进程可共用同一SQLite路径，跨机器须访问中央服务而非复制文件或网络文件系统。
白名单server_id -> world_id仅由运维配置，development-main禁止进入正式表。档案按account_id+world_id唯一。内部provision由身份/角色服务调用，读及外观更新使用server_id解析世界，revision进行CAS并以operation_id幂等。
可信match.started沿用房间内部事件字段event/match_id/world_id/started_ms/players（真人已认证且加载ready后冻结）；严禁公开HTTP接受该事件。results.frozen沿用权威预览、digest和contribution事实；服务端重算贡献，不信任客户端结果或预览贡献。来源必须为房间可信进程通道。事件版本不变；开发分支仍写旧表。
开始时间来自房间服务器单调时钟映射UTC，资格日、周归属均为Asia/Shanghai。开始原子保存资格，结算不补预留；每天前10次为贡献资格，不是胜利奖励上限。score_rule_version由服务配置，不能由客户端或结算报文指定。
GET /v1/leaderboards/overall?week_key=YYYY-MM-DD&cursor=N&limit=20：会话身份读取选定世界。仅中央正式档案存在且世界已配置时返回正式数据；无配置503 FORMAL_WORLD_UNAVAILABLE，未知档案404 PROFILE_NOT_FOUND，非法参数400。week_key可省略（中央服务器当前周），须星期一；limit1..100，cursor0..99，最多前100名及独立self卡。返回week_key/score_rule_version/updated_at/entries/self/next_cursor。昵称、avatar_summary来自同世界档案，不信任客户端player_id。
存储使用fw_前缀新增表，不迁移开发账本、不自动发布正式世界。回退前停止写入并保留数据库，旧版不得覆盖正式表。

接入补充：`CR_FORMAL_SERVER_CONFIG`指向JSON对象（server_id到world_id）；默认不配置、正式世界关闭。GET /v1/profile/world从会话及已选server_id读取中央档案/钱包/图鉴，不接受查询参数。/v1/servers/enter仅允许白名单且已有中央档案的账号进入；不自动创建正式档案。/v1/match/*在已选正式服务器时取中央角色及世界进入现有认证房间通道；开始持久化确认前不处理正式局输入/推进模拟。结果查询复用GET /v1/matches/{match_id}/result，返回scope=formal；正式开局与冻结通过既有受信任子进程通道投递，不增加公网写入接口。
`provision`仍需要正式身份/角色权威服务调用，不能直接把开发登录账号灌入正式档案。HTTP测试仅使用隔离fixture预置身份，不改变正式上线认证要求。现有客户端页面尚未整体适配正式世界档案字段，不宣称可在现有开发大厅直接完成正式世界上线。

FD20展示补充（2026-10-11）：overall响应增加current_week_key（服务器当前北京时间周）、week_start_at/week_end_at（毫秒，右端为下一周周一不含）、generated_at（本次查询服务器毫秒）。updated_at仍为所选周/规则的最近结算提交毫秒，空榜为null；UI不得拿本机时间冒充更新时间。avatar_summary增加base_avatar_id，沿用当前档案appearance槽位。既有字段兼容；cursor仍为0—99整数偏移，客户端limit=20，self可在100名以外；没有正式成绩时self=null。新增字段均为展示元数据，不改变结算、分数或达成时间。
