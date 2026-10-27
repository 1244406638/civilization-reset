# FD01 bootstrap 开发接入 v1

2026-10-10 准入补充：已认证 POST /v1/match/tickets 与 POST /v1/matches/{match_id}/ready 每次读取维护配置，开启返回 503 SERVER_MAINTENANCE，配置损坏返回 503 BOOTSTRAP_UNAVAILABLE，不转发房间桥。旧票据不能绕过 ready 检查。既有对局查询、离开、重连保持原协议；响应结构不变。

来源FD00/01/26。GET /v1/bootstrap，无认证；请求query为platform/channel/client_build/protocol_version/locale，均必填且不重复，不接受其他字段。当前开发支持platform=tuanjie-editor|tuanjie-player、channel=development、protocol_version=local-test-v0、locale=zh-CN；构建号为1..2147483647。unsupported作为成功响应feature_flags.supported_environment=false，由客户端阻断。

200结构：request_id:string、server_time:UTC ISO、data:{maintenance:{enabled:bool,message:string,estimated_end_at:string},min_client_build:int,recommended_client_build:int,manifest_version:string,feature_flags:{supported_environment:bool,development_environment:bool,bundled_resources_allowed:bool,matching_available:bool},required_agreements:[{id:string,version:string}],server_time:string}。

无预计恢复时间用空串，不编造时间。manifest_version默认local-bundled-v1，只表示现有打包开发资源，不是签名资源清单。required_agreements为现有测试协议local-test-v1，不伪装正式协议。matching_available始终false。客户端只在显式development_environment及bundled_resources_allowed、已知manifest同时成立时允许已有开发登录。

错误结构：request_id/code/message_key/retry_after_ms。400 INVALID_ARGUMENT，503 BOOTSTRAP_UNAVAILABLE（配置缺失/损坏），503 SERVER_MAINTENANCE（旧开发变更入口受维护阻断）。配置文件通过CR_BOOTSTRAP_CONFIG指定，仅读取maintenance/min_client_build/recommended_client_build/manifest_version/bundled_resources_allowed；配置失败不静默回退为开放。未设路径使用安全开发默认值。此路径不含秘密。

客户端8秒超时、失败后1/3秒重试；仅连接故障/408/429/5xx重试，redirect不跟随、未知/畸形响应拒绝进入。重试总共3次，无自动无限循环。时间显示使用服务端时间但本轮不改变系统时钟或竞技时钟。

2026-10-27实现修正：无HTTP响应的本地状态码可能为0或负数，均纳入既有有限重试范围，不只判断0。请求字段、服务端响应、准入与重试预算不变。

兼容：新增/v1/bootstrap，不改旧API响应。新客户端遇旧服务404明确要求同步服务，不离线默认ready；旧客户端仍可用旧开发API但受维护统一阻断。正式最低构建号在bootstrap判定，旧开发认证接口没有构建字段，不宣称已具备正式防旧版绕过能力；正式准入随FD03/06实现。

2026-10-13 正式启动增量：channel=wechat、platform=wechat-minigame、protocol_version=local-test-v0、locale=zh-CN。该协议名是当前通信版本，不表示允许开发身份。正式渠道要求微信配置及批准正文可用，required_agreements来自同一批准配置；拒绝local-test-v1协议及local-bundled-v1清单。development_environment=false、bundled_resources_allowed=false，matching_available仍false（正式完整流程尚未验收）。缺正式资源返回503 CONTENT_MANIFEST_UNAVAILABLE，缺协议沿用PLATFORM_AUTH_*。客户端必须启用签名资源校验后才能进入登录，未知渠道/模式冲突不得回落开发。

2026-10-13 客户端打包配置：UNITY_WEBGL非编辑器只读取WechatBootstrapConfig，不回退开发BootstrapConfig；编辑器和原桌面开发流程继续读取BootstrapConfig。缺失微信配置仍按配置错误停止。网络字段和版本不变。
