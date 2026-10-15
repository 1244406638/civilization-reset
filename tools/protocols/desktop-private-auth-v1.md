# 桌面邀请内测认证 v1（实施契约）

用户于2026-10-14确认邀请注册与账号密码。与微信身份隔离；不授予后台或SSH权限。

POST /v1/auth/desktop/register：username、password、invite_code、agreement_version。
POST /v1/auth/desktop/login：username、password、agreement_version。
返回沿用游戏会话信封，已接入桌面内测客户端与部署服务器。agreement_version固定desktop-private-v1，内测说明在登录页展示；会话mode沿用local-test，与微信账号分离。

内测默认：用户名3—32个ASCII字母/数字/下划线，大小写折叠；密码10—128字符不做trim。邀请码随机生成，服务端只保存SHA256，单次使用并设到期时间。注册与邀请消耗事务原子化；账号ID使用独立desktop前缀，不采用客户端提供的账号ID。密码scrypt N=16384/r=8/p=1，16字节随机盐，32字节摘要；验证使用常数时间比较。

认证失败按账号摘要及来源分别限速，5次失败后15分钟重试；未知账号执行同等密码派生。持久化账号和邀请，令牌采用现有游戏会话机制。传输必须先完成加密连接方案与实际公网验证，不以明文密码传输临时上线。

错误：INVALID_ARGUMENT、INVITE_INVALID、ACCOUNT_EXISTS、INVALID_CREDENTIALS、RATE_LIMITED。密码、邀请码和令牌不得进入普通日志。正式政策、找回密码和公开注册不在本次朋友内测范围。


桌面传输：固定IP HTTPS/WSS，随包证书SHA256与有效期校验；Windows资源随包。WSS先建立带严格证书回调的TLS1.2流，验证101/Upgrade/Connection/Accept再交给.NET WebSocket；不携带SSH凭证、不修改系统证书库。服务仍使用封闭内测世界，不声称正式运营验收。

2026-10-14 Android朋友内测复用本契约与相同服务端账号，不新增认证接口。Android与Windows均走IP证书固定验证，微信适配保持原路径。Android平台运行结果需真机验证。

2026-10-15 用户批准开放测试注册：服务配置CR_DESKTOP_OPEN_REGISTRATION=1时invite_code可省略/空/旧值，均不检查或消耗邀请；未启用时保留邀请模式。客户端仅提交账号、密码和原内测说明版本（不冒充正式政策）。按来源最多5次成功注册/15分钟，持久化并发计数，超限RATE_LIMITED；不修改已有账号ID/角色/世界。旧客户端邀请码栏留空可注册。
