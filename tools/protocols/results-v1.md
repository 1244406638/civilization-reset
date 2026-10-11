# FD18 权威结果预览

ready gameplay_version=fd18-result-development-1。数值来源fd1-rules-v1.json生成两端。

认证GET /v1/matches/{match_id}/result。仅本人有席位房间可查，外人404，不接受客户端结果输入。返回data:{state:"pending",phase:"round_active"|"awaiting_transaction",next_poll_after_ms:1000,preview:null|{match_id,actor_id,outcome,objective_completed,score,score_breakdown:{victory,objective,public_task,memory,trick},proposed_collection_coin_delta,proposed_codex_unlocks,frozen_tick,digest}}。

gameplay.result_preview仅本人冻结后相同摘要。digest=SHA256固定字段顺序的JSON（不含digest）；冻结重复调用和查询不可改分。当前开发房间没有持久化奖励事务，因此不返回committed、不扣加钱包、不进入正式排行/世界进度。客户端显示结算处理中及未到账提示；proposed字段只是待事务处理金额/权益。已持久化的冻结结果重启后仍可查询；未交接的内存结果不可恢复，不能伪造aborted退款。

巧妙操作证据：公共节点完成者唯一；巡逻者连续追击达到2秒后，丢失视线并回到巡逻时，本人仍存活，首个有效脱险一次；有效NPC间接淘汰按不同真人受害者去重。计分源只由服务器调用，客户端无上报入口。


FD18持久化交接兼容扩展：服务端内部stdin/stdout通道发送results.frozen事件，包含match_id、world_id与全体真人previews；API进程事务保存result_inbox后通过results_saved确认，未确认每秒重试。world_id仅支持当前development-main。客户端无写入入口。唯一键(match_id,player_id)，相同摘要幂等、冲突记录至result_inbox_conflicts并拒绝整批修改。

GET结果优先查询认证player_id的持久记录，新增durable:true；房间内存结果durable:false（旧客户端忽略该可选字段）。保持pending/awaiting_transaction及preview，不宣称奖励到账。持久记录在API/房间重启后仍可按原match_id查询；运行中状态和交接尚未落盘时的崩溃仍不能恢复，不伪造aborted。对局列表/客户端重启入口和正式奖励事务待后续接入。


开发结算兼容扩展：内部match.started={event,match_id,world_id,started_ms,players}保存名单和开始时间，重复载荷必须相同；冻结结果与贡献证据存在且名单一致才允许提交开发事务。match.started可重试，确认op=start_saved。仅development-main，正式资格hook未启用。

GET结果新增state=committed、scope=development、result={match_id,outcome,objective_completed,score,score_breakdown,collection_coin_delta:string,codex_unlocked:string[],world_contribution:0,digest}，保留preview/durable:true。pending旧形态不变。旧客户端忽略新增字段继续显示未到账，不会误改钱包；新客户端仅在scope=development且committed时显示测试奖励到账。开发余额/流水/成绩不代表正式钱包/排行。六类账本在同一个SQLite事务提交，match+player唯一；出错重试不重复到账。历史没有match.started的结果不补奖励。

2026-10-11作废补齐验收：仅服务端FormalWorldStore.abort确认不可恢复后，在原事务内写每位开局玩家的零奖励aborted结果与result_aborted发件箱；资格补偿仍match/account唯一。GET沿用已提交事务state=committed、scope=formal，result.outcome=aborted；score及分项/奖励/贡献为0，objective_completed=false代表本局作废不验收。无钱包/图鉴/排行写入，不开放客户端作废入口；重试及重启保持同一结果，拒绝改写已committed正常比赛。自动故障识别/正式客户端完整接入仍未完成。

2026-10-11收尾验收：为本API拥有的嵌入房间保存所有权；仅子进程已退出且输出及待交接事件处理完毕，或API重启确认旧嵌入进程不可恢复时，对仍started的自有正式局作废。不以客户端超时/断线作废、不处理其他节点或无所有权历史局。先保存已有冻结结果再作废余局，DB失败重试。客户端接收正式committed完整结果，aborted零奖励且可返回大厅，不本地改钱包。
