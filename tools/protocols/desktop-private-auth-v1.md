# 桌面邀请内测认证 v1（实施契约）

用户于2026-10-14确认邀请注册与账号密码。与微信身份隔离；不授予后台或SSH权限。

拟接入 POST /v1/auth/desktop/register：username、password、invite_code、agreement_version。
拟接入 POST /v1/auth/desktop/login：username、password、agreement_version。
返回沿用游戏会话信封；接口接入和客户端消费尚未完成，不视为已上线。

内测默认：用户名3—32个ASCII字母/数字/下划线，大小写折叠；密码10—128字符不做trim。邀请码随机生成，服务端只保存SHA256，单次使用并设到期时间。注册与邀请消耗事务原子化；账号ID使用独立desktop前缀，不采用客户端提供的账号ID。密码scrypt N=16384/r=8/p=1，16字节随机盐，32字节摘要；验证使用常数时间比较。

认证失败按账号摘要及来源分别限速，5次失败后15分钟重试；未知账号执行同等密码派生。持久化账号和邀请，令牌采用现有游戏会话机制。传输必须先完成加密连接方案与实际公网验证，不以明文密码传输临时上线。

错误：INVALID_ARGUMENT、INVITE_INVALID、ACCOUNT_EXISTS、INVALID_CREDENTIALS、RATE_LIMITED。密码、邀请码和令牌不得进入普通日志。正式政策、找回密码和公开注册不在本次朋友内测范围。
