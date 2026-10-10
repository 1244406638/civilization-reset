# FD06 开发统一进入

POST /v1/sessions/enter，Bearer 会话；JSON仅包含 server_id、role_id、client_build（正整数）、manifest_version、protocol_version（非空字符串）。使用FD00 data/error信封；只读恢复，无奖励、席位或默认权益写入，重试重新查询当前状态，不回放过时路由。

认证后校验目录准入、本人角色、角色世界/档案关联、最低构建（bootstrap与目录取较高）、协议local-test-v0及当前manifest。版本不兼容返回200 data.entry_state=update_required，附required_client_build/manifest_version/protocol_version，不返回玩家快照。其他错误：401会话失效/被替换，404 SERVER_NOT_FOUND/ROLE_NOT_FOUND，409 SERVER_UNAVAILABLE，503 PROFILE_UNAVAILABLE/BOOTSTRAP_UNAVAILABLE。

成功data：entry_state=tutorial|lobby、profile_revision、player_snapshot={role_id,player_id,world_id,display_name,appearance,coins:null,wallet_available:false,codex_summary:null,codex_available:false}、tutorial_state={state,checkpoint_id,revision}、selected_server={server_id,world_id}、active_match:null、pending_results:[]、match_status_available:false、results_available:false、matching_available:false。未知比赛/结算服务以显式可用性标记表达，null/[]不表示已确认无比赛/无结算。不得据此开放匹配。

当前只接开发教学/大厅；引导state=not_started|in_progress进入tutorial，completed进入lobby。未知状态或档案关联异常返回503，不创建空档案或清理旧角色。钱包未接入，不能展示0余额。正式reconnect/result/席位冲突检测尚待比赛服务，不能假造actor_id或宣称正式对局恢复已完成。

客户端从随包BootstrapConfig提交真实构建/协议/清单值；只接收当前请求且角色、player、世界、服务器一致、profile_revision>0、路由与教学状态一致的恢复结果。失败/更新要求保留角色与页面，允许重试或返回。已有旧enter操作日志仍先确认提交终态，再调用新接口刷新路由；新开发进入不创建旧enter日志。profile_version=0旧服务仅保留既有兼容路径，不表示FD06支持。


2026-10-10资源版本恢复：客户端提交实际运行时manifest_version。当前发布版本变化时，认证角色若存在活动比赛，且其原不可变清单content_version/protocol_version/rules_version与权威票据一致，可沿用旧资源进入恢复；最低构建仍强制检查。update_required可附previous_match_absent=true，仅在权威票据查询确认无比赛或终态时返回，客户端才可释放对应endpoint/server/role作用域pin并重启更新。查询失败、断网或未知状态不视作无比赛，不解锁。原版本清单必须保留到引用结束。

2026-10-11 FD06恢复扩展（覆盖上方开发占位响应）：可选recovery_match_id为客户端本次未完成恢复的比赛UUID，仅为查询提示，服务器验证归属，不能赋予席位。active_match包含ticket_id/status/match_id/actor_id/world_id/版本及alive，不含房间凭据。waiting/assigned/loading/ready或started且alive走reconnect；淘汰玩家可回大厅并重新匹配。仅recovery_match_id对应已结束比赛走result，返回recovery_match_id；历史pending_results不改路由。比赛查询不可用503 MATCH_STATUS_UNAVAILABLE；跨世界席位409 ACTIVE_MATCH_CONFLICT；不会创建空档案或匹配。钱包、图鉴、结算从现有开发账本读取，读取失败null及available=false。matching_available仍false（正式发布准入未开放），match_status_available=true表示此次查询确定。客户端恢复只读原票据，原票据消失明确回大厅，不自动入新队列。
内部room entry RPC仅只读席位/生存状态，可指定同账号比赛；不得发放或撤销WebSocket凭据。原比赛结果已持久化时可在房间内存销毁后查询，但房间状态未知仍不开放新匹配。

正式目录中已有中央角色记录可按同一契约恢复（必须已有role_id及引导检查点，不自动造角色或补档案）；中央仍记录started而房间服务无对应席位时返回MATCH_STATUS_UNAVAILABLE，不能当作已结束。微信身份不能通过此接口进入development-main。正式未查看结果摘要来自现有中央outbox；正式已读接口尚未接入。
