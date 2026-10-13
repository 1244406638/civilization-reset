# FD19内部贡献协议

依据FD1.0第19章；本轮先实现内部核心，不开放正式世界或宣称FD19整章完成。

验收：开局认证加载真人名单是唯一统计范围；按实际服务端tick确认移动/有效交互累计至少30000ms，同tick不重复、碰墙/零输入/断线/观战/机器人不计；两个房间或一个公共节点才有效。冻结不再改证据。

资格模块：SQLite原子预留账号北京时间每日前10次正式开局，match+account幂等；重复载荷冲突拒绝；测试世界不消耗，未开始/未就绪拒绝；资格耗尽返回false而非禁赛。正式开局hook尚未启用，不能到结算补预留。

贡献：资格与有效真人交集E；无胜利者为0；唯一公共节点进度T上限100、胜者唯一故事实例S上限2，C=1+floor(T/25)+S。权重1+节点数+2胜利+2故事数，最大余数分配，actor_id升序解同余，个人总和等于C。

实际开发房间在冻结交接中附带内部证据及测试世界不计正式贡献的预览，并与FD18结果同事务保存，不发客户端隐私字段。旧交接无字段仍兼容。奖励/正式资格接入、累计世界进度、阶段发布门槛和客户端展示待后续。构建、真机、人工审核不虚报。

内部results.frozen新增可选contribution={scope:"development",facts:[{actor_id,active_ms,rooms,public_nodes,story_instances,victory}],calculation:{total,allocations}}。不更改公开result预览或digest；额外证据按固定JSON摘要保存在contribution_inbox，以match_id唯一，冲突整批拒绝，不覆盖已存记录。客户端不能提交资格、活动秒数、节点或贡献。


2026-10-10补充：正式中央账本分支已在可信match.started/results.frozen通道接入资格预留与贡献重算；默认正式世界关闭。细节见formal-integrity-v1.md，旧开发分支仍为0贡献。

2026-10-11世界查询：GET /v1/worlds/{world_id}，须有效会话及该世界档案，返回data对象：world_id,total_points,current_era_id,eras[],next_threshold（未配置/全部开放为null）,content_state（collecting/preparing/configuration_required/complete）,revision,updated_at；增加opened_maps、next_story_preview、recent_contributions[{match_id,points}]。eras每项era_id/title/threshold（null表示待运营配置）/released/map_ids/story_preview/state。状态published不可因配置回滚撤销。
配置CR_WORLD_ERA_CONFIG为仓库外JSON，world_id映射{revision,eras}。必须含E000—E008顺序；E000门槛0且已发布，后续已配置累计门槛严格递增；null之后不得再有数值。仅可信运营配置标记released，不接受客户端发布请求。相同revision不同内容拒绝、较低revision沿用持久配置。配置版本与开放事件持久化；不回写或重算既有贡献。测试例仅E001=5000，其余待定。

2026-10-13 联调修正：`active_ms` 交接字段为非负整数毫秒。房间内单调时钟保留小数累计，冻结交接时统一向下取整并限制到300000；不能逐帧向上取整或把29999.x毫秒认定为满足30秒资格。验收增加真实小数时钟序列与冻结重复读取。
