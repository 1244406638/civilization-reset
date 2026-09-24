# 服务器

- api/：登录、档案、匹配票据与持久查询。
- room/：TypeScript 权威房间。50 席位、20 Hz 为文档目标，尚未验证。
- shared/：服务端公共代码。
- database/：PostgreSQL 数据结构与迁移；Redis 用于可重建缓存等用途。
- deploy/：开发、测试环境配置，不保存秘密值。
- tests/：服务端规则、协议、并发与幂等测试。

暂未安装依赖或实现服务；具体框架、版本、命令待技术基线确认。

已增加local/临时本机HTTP联调桩（Python标准库），使用说明见docs/tasks/local-server.md。正式权威房间与数据库仍未实现。
