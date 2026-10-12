# FD25 内网后台使用

此轮是草稿审核/审计/只读查询工具，非完整正式运营后台。不要配置公网监听；服务固定127.0.0.1。没有默认账号；正式SSO、TLS代理、权限分配审核及撤权热更新待接入（修改身份文件后重启）。

1. 使用已有Python运行 `tools/operations-identity.py --output <仓库外身份JSON路径> --operator <操作员ID> --roles editor`。终端隐藏输入令牌及确认，至少32字符，建议密码管理器生成；只保存SHA256。每个操作员使用不同令牌。六类role见operations-v1；身份文件operators可由受信任运维合并，不经网页修改。
2. 运行 `python -B server/local/operations_server.py --identities <身份JSON路径> --database <独立后台SQLite路径> --port 8795`。
3. 打开 `http://127.0.0.1:8795/`，输入令牌。令牌仅内存保存，退出或刷新后需要重新连接，不进入URL或localStorage。
4. 编辑账号保存草稿并提审；审核账号通过/退回。修改approved草稿会回draft，必须重新审核。后台不会将草稿自动写入游戏配置。
5. 审计账号可分页读取修改/客服查询记录。客服查询需启动参数 `--game-database <既有游戏SQLite路径>`；该连接仅只读，不会新建不存在的游戏库；当前支持正式对局摘要、正式玩家最近100笔钱包流水、指定反馈。未配置则503，未知ID为404，不伪造记录。开发对局与贡献流水查询尚未接入。

服务源码未包含真实身份配置。测试使用隔离数据库和合成令牌，验收后停止，不作为默认常驻后台。

本轮测试：`cd server/local; python -B -m unittest -v test_operations`。无需升级依赖。未部署到公网或修改游戏服务；后续服务器部署必须走 tools/deploy.ps1 并增加后台专用服务/回退支持，不能将此服务直接塞入游戏公开端口。

2026-10-12 新增客服查询类型“玩家贡献与资格”和“世界贡献”。分别输入player_id/world_id；需配置只读游戏库且具备support角色。显示最近100条；世界total_points是全量累计，个人points=null表示未结算，refunded表示贡献资格已退回。旧“贡献流水尚未接入”由此更新。重启使用新版源码的后台服务后可用；本轮没有自动重启既有用户后台。
