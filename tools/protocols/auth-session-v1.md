# FD03 开发会话扩展

2026-10-11微信服务端适配：配置CR_WECHAT_AUTH_CONFIG指向仓库外JSON；enabled=true、appid、secret_file、agreement_versions(terms/privacy)、legal_approved=true齐全才允许mini-session。平台凭证仅发送固定api.weixin.qq.com/sns/jscode2session；8秒超时、16KiB响应限制、不跟随重定向、不自动重放code。成功返回既有FD00信封/会话字段，mode=wechat-mini，account_id为appid+openid域分隔摘要，绝不返回openid/session_key。client_build低于bootstrap要求拒绝；协议版本不一致409 AGREEMENT_REQUIRED。未配置503 PLATFORM_AUTH_UNAVAILABLE，配置损坏503 PLATFORM_AUTH_CONFIG_INVALID，上游不可用503 PLATFORM_AUTH_UPSTREAM_UNAVAILABLE，无效code401 PLATFORM_CODE_INVALID。正式协议文件与客户端接入另行验收，默认禁用。

2026-10-11加法兼容：开发登录/刷新增加account_state=active、required_action=select_server、agreement_versions（服务端已保存版本）、active_match=null、match_status_available=false。后两项明确表示登录接口不查询比赛，不表示确认无比赛；实际选服/角色/比赛恢复仍通过对应权威接口。已有运行期会话回登录页先刷新验证，再进入选服；失败不自动调用/dev/login。不持久化令牌，不宣称跨进程恢复。

唯一接口源；沿用/dev/login明确开发身份和local-test-v0旧字段token/mode/account_id，新增session_id/access_token/refresh_token/expires_in=900/refresh_expires_in=604800。同resume_key映射同账号，新登录撤销该账号之前的访问及刷新权限。无resume_key的旧测试调用仍是独立临时账号。访问令牌和刷新令牌均随机opaque值；服务端刷新索引仅存SHA-256摘要，开发服务内存保存，重启失效。

POST /v1/auth/refresh {refresh_token:string}，FD00成功信封request_id/server_time/data，data为上述会话字段。刷新原子轮换刷新令牌，重放/过期返回401 SESSION_EXPIRED；账号已建立其他会话返回401 SESSION_REPLACED。刷新不延长会话的7天绝对上限。已签发访问令牌在同会话内可用至原900秒期限，避免正在处理的请求因正常刷新瞬时失效；换账号会话/退出立即全部撤销。客户端只使用新访问令牌。

DELETE /v1/auth/session，Bearer当前访问令牌，撤销所属会话，返回data:{logged_out:true}；同会话重复退出幂等。替换后的旧会话不能注销新会话。未知凭证401 SESSION_EXPIRED。POST /v1/account/agreements，Bearer及{agreement_versions:{terms:"local-test-v1",privacy:"local-test-v1"}}，仅保存当前明确测试文本版本的确认，不保存客户端额外载荷；缺失或其他版本409 AGREEMENT_REQUIRED。同版本可重复保存。测试协议不作为正式法律文件。

POST /v1/auth/mini-session 当前返回503 PLATFORM_AUTH_UNAVAILABLE，不能用任意code生成真实身份。登录/刷新受bootstrap维护阻断。新接口错误统一request_id/code/message_key/retry_after_ms；旧业务接口保留error字段并在会话被替换时返回SESSION_REPLACED。所有认证相关请求禁止记录令牌、平台凭据或完整协议载荷。

客户端访问凭证在运行期共享，刷新最早在剩余60秒发起；失败保留明确失效状态并回登录，不自动创建新身份或重复提交业务意图。凭证不写PlayerPrefs/资源文件。跨播放/程序重启安全存储与正式平台适配另行接入。开发服务协议记录随现有SQLite状态持久化；session数据不入成长快照。

2026-10-13模式隔离：有效wechat-mini会话访问当前仅开发实现的/v1/profile/roles（含详情）、/character/*、/characters、/training/*、/tutorial/*、/lobby/*、/v1/tutorial（及start/progress/skip）返回503 FORMAL_WORLD_UNAVAILABLE（旧接口使用error，新接口使用code）。拒绝发生于开发档案读取/写入之前。正式角色接口实现前不可用，不回退开发世界。失效会话维持401。开发会话行为不变。

正式首角色增量：wechat-mini选择受控正式服务器后，/v1/profile/roles及详情不再落入开发处理器；GET按所选世界返回profile及roles（首次为空），POST接受world_id/display_name/base_avatar_id及可选mutation_id，返回kind=created或existing、role、profile。同账号世界重复请求返回既有记录，不覆盖昵称/外观/权益。角色ID未知或他人角色404 ROLE_NOT_FOUND，世界不匹配404 WORLD_NOT_FOUND，未选正式服503 FORMAL_WORLD_UNAVAILABLE，正式昵称审核未配置503 NAME_REVIEW_UNAVAILABLE。旧角色和训练入口隔离保持。

GET /v1/auth/policies 无认证读取已批准的正式协议，FD00信封data={agreement_versions:{terms,privacy},terms:string,privacy:string}。CR_WECHAT_AUTH_CONFIG增加documents:{terms:绝对文件路径,privacy:绝对文件路径}，只读UTF-8文本，非空、单文件最多64KiB、拒绝符号链接；未启用或缺文件拒绝503 PLATFORM_AUTH_UNAVAILABLE/PLATFORM_AUTH_CONFIG_INVALID。mini-session同样要求完整正文，不能只批准版本号却没有可阅读内容。配置路径、秘密和平台身份不得出现在返回中。客户端每次重试重新获取code，不自动重放code；运行期正式会话刷新维持wechat-mini模式。

UI04客户端适配：选服成功信封中的world_id用于GET roles查询；不读取旧开发context或操作日志。POST创建返回未知时先GET确认同世界唯一档案，确认有角色后采用服务器档案，不要求昵称与本次输入相等（并发创建可能先提交其他有效昵称）。本轮不改变服务端契约。
