# 服务器

- api/：登录、档案、匹配票据与持久查询。
- room/：TypeScript 权威房间。50 席位、20 Hz 为文档目标，尚未验证。
- shared/：服务端公共代码。
- database/：PostgreSQL 数据结构与迁移；Redis 用于可重建缓存等用途。
- deploy/：开发、测试环境配置，不保存秘密值。
- tests/：服务端规则、协议、并发与幂等测试。

暂未安装依赖或实现服务；具体框架、版本、命令待技术基线确认。

已增加local/临时本机HTTP联调桩（Python标准库），使用说明见docs/tasks/local-server.md。正式权威房间与数据库仍未实现。

2026-10-07：新增room/round-timeline.ts服务器内部单调时间轴及shared/rules-generated.ts共同规则，依据FD00/26；尚未接入实体模拟、HTTP/WSS或持久化。使用本机已提供的Node 24.19.0运行`node --test server/tests/round-timeline.test.ts`（仓库根目录）。无需npm依赖；这是本机TS执行测试，不是生产Node基线冻结或正式房间部署。完整房间仍待开发。


2026-10-08：room/match-coordinator.ts为FD09单实例内存调度核心，宿主必须鉴权、驱动tick、串行调用并对接权威房间finish。仅内部状态/冻结名单，不签发假的WSS凭证；机器人席位不是机器人行为。与时间轴测试合计21项通过，执行node --test server/tests/match-coordinator.test.ts server/tests/round-timeline.test.ts，本轮实际运行Node24.16.0，无依赖安装。尚未挂到现有Python开发接口或正式运行服务。
