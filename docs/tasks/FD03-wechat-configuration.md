# FD03 微信服务端配置

2026-10-11 实现前验收：依据用户03登录规格及auth-session-v1。增加固定微信官方HTTPS换码适配器、外部只读配置/秘密文件、有限超时与响应大小、不跟随重定向、不打印上游响应/请求URL。缺少AppSecret或已审核协议配置时关闭平台登录，拒绝用开发身份替代。平台openid仅用于带appid域的稳定账号摘要，不返回session_key。新会话复用900秒/7天和同账号唯一规则，模式与测试身份区分。

用户确认目前没有AppSecret；当前浏览器无已登录微信后台。准备禁用配置，不生成或重置微信凭据，不发布未经审核协议。平台调用用隔离模拟验证，真实微信换码与客户端平台按钮仍需后续实际平台验收。人工审核待审核。

实现：server/local/wechat_auth.py读取CR_WECHAT_AUTH_CONFIG；固定官方HTTPS、8秒超时、16KiB上限、禁用代理继承与重定向、异常仅返回安全错误码。session_key不持久化/不返回，账号摘要按appid隔离。mini-session保存确切协议版本、签发微信模式会话，刷新保持模式、旧会话被替换；现有开发身份不改成微信身份。配置secret_file必须绝对路径，Linux秘密文件不得授予组/其他人读取权限。

已执行tools/deploy.ps1 -Action wechat-config：创建/etc/civilization-reset/wechat-auth.json（ubuntu所有、0600）、固定systemd配置路径，读取项目既有AppID；enabled=false、secret_present=false、legal_approved=false。不覆盖已有配置，不创建秘密值。修改该配置不代表正式登录可用了，客户端平台按钮/完整平台路由、安全跨启动凭据和正式法律正文仍需后续接入。

验证：64项（3项适配器+61项API）通过，无跳过；5项部署工具测试通过。覆盖配置缺失/禁用/协议未确认、固定地址/超时/响应大小、无效code、错误不含上游敏感信息、唯一账号及刷新模式、协议拒绝发生在调用平台之前。首次工具测试的预期步骤未包含新增测试，更新预期后通过。所有换码成功场景使用隔离mock，未声称真实微信登录成功。本轮不改客户端、不构建、不进行微信真机验收。

外部参考入口：https://developers.weixin.qq.com/minigame/dev/api-backend/open-api/login/auth.code2Session.html 。本轮网页读取失败，未声称完整核对当前平台限制；实际官方返回与平台资格仍须真实凭据验收。无新增第三方依赖或代码复制。

2026-10-11 微信配置准备：新增固定官方HTTPS换码适配与外部配置、协议版本守卫、模式隔离会话；准备服务器禁用配置和已有AppID。用户无AppSecret，未生成/重置密钥，未启用平台登录；客户端平台按钮、安全跨启动恢复和正式法律文本仍待。64项Python及5项部署工具测试通过；真实换码用mock，未做客户端/微信构建。部署34e921640bff4123a0f5fead6893c939通过远端测试、健康检查及摘要上传，远端确认PLATFORM_AUTH_UNAVAILABLE。人工修改未发生、人工审核待审核。详见docs/tasks/FD03-wechat-configuration.md。
