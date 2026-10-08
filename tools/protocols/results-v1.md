# FD18 权威结果预览

ready gameplay_version=fd18-result-development-1。数值来源fd1-rules-v1.json生成两端。

认证GET /v1/matches/{match_id}/result。仅本人有席位房间可查，外人404，不接受客户端结果输入。返回data:{state:"pending",phase:"round_active"|"awaiting_transaction",next_poll_after_ms:1000,preview:null|{match_id,actor_id,outcome,objective_completed,score,score_breakdown:{victory,objective,public_task,memory,trick},proposed_collection_coin_delta,proposed_codex_unlocks,frozen_tick,digest}}。

gameplay.result_preview仅本人冻结后相同摘要。digest=SHA256固定字段顺序的JSON（不含digest）；冻结重复调用和查询不可改分。当前开发房间没有持久化奖励事务，因此不返回committed、不扣加钱包、不进入正式排行/世界进度。客户端显示结算处理中及未到账提示；proposed字段只是待事务处理金额/权益。服务重启后不可恢复的内存结果暂返回房间不可用，不能伪造aborted退款。

巧妙操作证据：公共节点完成者唯一；巡逻者连续追击达到2秒后，丢失视线并回到巡逻时，本人仍存活，首个有效脱险一次；有效NPC间接淘汰按不同真人受害者去重。计分源只由服务器调用，客户端无上报入口。
