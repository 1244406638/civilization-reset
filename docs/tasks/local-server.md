# 本地服务器联调

临时开发接口定义：tools/protocols/local-test-v0.md。Python标准库，无外部依赖，仅监听127.0.0.1:8787。

启动：`python server/local/app.py`，或 `./tools/start-local-server.ps1 -Python <python可执行文件>`。停止：服务器终端Ctrl+C。测试：`python server/local/test_api.py`。

本机Python：C:/Users/12444/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe。

团结中停止播放、等待编译，然后运行UI02_Login场景。点击左上“点击测试本地服务器”。成功显示测试登录通过及已取得服务器列表；停止服务后再点可验证连接失败与重试。凭证仅在请求期间内存使用，不保存、不打印。

测试入口仅UNITY_EDITOR编译包含，不进入微信包。独立开发登录不代表正式协议同意、微信授权或正式认证，不能用于生产。当前只验证HTTP链路，不包含选服页面、进房、移动同步、权威结算或持久化。GET /policies明确不可发布，未替换正式协议内容。

验证：两个API集成测试覆盖未授权访问、显式测试确认、登录→服务器列表、会话过期、非正式协议标记、未知路由；均通过。编辑器端代码编译通过。本机/health响应通过。尚未实际在编辑器点击、手机或微信端验证。

后续：客户端连通确认→UI03列表与选择→房间协议和权威逻辑。当前Python服务是临时联调桩，不替代文档规划的TypeScript权威房间。部署正式服务时需实现正式协议内容、微信认证、HTTPS配置和协议兼容适配，不能只把此测试服务公开到公网。
