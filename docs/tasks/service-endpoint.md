# 统一业务服务地址（2026-10-06）

## 实现前验收
依据README、acceptance-status与local-test-v0既有路由；仅配置HTTP origin，不新增协议字段或认证模式。

- 登录/协议/选服/角色/训练/大厅全部读取同一资源配置，删除页面中的硬编码地址。
- 编辑器默认保持原loopback开发服务；包内地址独立且默认为空，不将资源站当业务API，也不将本机地址带入设备。
- 编辑器允许HTTP loopback或HTTPS；包内只接受非loopback HTTPS。拒绝凭证、query、fragment、非根路径及非法URL；日志/提示不暴露配置正文。
- 配置每次应用会话只加载一次，不在已有Bearer期间热切换服务。缺配置/非法配置不发网络请求，并沿用失败/恢复路径，不把失败当原操作未提交。
- 微信预检检查player地址实际配置和页面旁路，不因删掉硬编码误报ready。认证、域名可达性/合法域名和部署另验。
- 引擎验证地址边界及缺配置请求短路；Python预检覆盖缺失/无效/合法候选与原有loopback旁路。


## 配置与结果
资源配置：client/Assets/Resources/ServiceEndpoint.json。editor_base_url默认http://127.0.0.1:8787；player_base_url留空。填入已确认的业务HTTPS origin（例如https://api.example.com，仅格式示例，不是可用服务），不含路径/query/fragment/凭证。配置改变需重启应用/重新进入播放；不支持带Bearer热切环境。域名合法配置与服务可达性单独验证，静态资源站不能代替业务服务。

已替换五个模块共九处请求构造，非法配置通过原失败回调或受控中文提示短路，不发送请求、不清除未知操作日志。没有修改请求路径/数据协议或服务器。

Python预检2项测试通过（含多组地址与配置场景）；测试使用内存文件系统隔离Windows临时目录ACL。实际wechat_preflight已执行：AppID/SDK/本机启动场景ready，device_endpoint/player_login仍blocked，退出2；本机启动场景设置未纳入此次提交。预检ready只表示格式/静态条件，不证明地址可达或微信后台已配置。

引擎验证未执行：自动审批服务HTTP 403，启动隔离工程的动作未获执行，并非不安全判定；未绕过审批。已准备ServiceEndpointChecks，需审批恢复后执行。无客户端/微信构建、云端部署或真机联调；人工审核待完成。

2026-10-06同步受阻：git add/commit动作同样在执行前被自动审批服务HTTP 403阻断，本轮未暂存、未提交、未推送；未绕过审批。待审批恢复后执行引擎验证和提交/推送/远端核对。

2026-10-06权限恢复后续验：用户要求继续验证。隔离团结ServiceEndpointChecks.Run实际通过，环境/origin校验、安全路由、默认配置加载、角色/训练/大厅非法配置无网络短路断言通过，进程退出0，日志.artifacts/service-endpoint.log无CS错误。已逐文件核对隔离工程与待提交六个UI源码一致。此前审批失败记录为历史，本轮已解除；仍未执行真实HTTPS联调、微信认证、客户端/微信构建或部署，人工审核待完成。
