# 本地联调协议 v0（临时开发接口）

仅绑定127.0.0.1:8787，正式架构接口补齐后适配，不作为已确定的生产接口。

- GET /health → 200 {"mode":"local-test","protocol":0}
- GET /policies → 200 {"is_production_document":false,"allow_publish":false,"message":"本地测试不代表同意正式协议。"}
- POST /dev/login，JSON {"acknowledge_test_mode":true} → 200 {"token":随机短期凭证,"expires_in":3600,"mode":"local-test"}；未确认400。
- GET /servers，Authorization: Bearer <token> → 200 {"servers":[{"id":"local-1","name":"本地联调服","status":"api-only"}]}；无效/过期凭证401。

凭证只在内存，重启失效，不记录请求正文或Token。服务列表不代表可进入房间。无账号奖励、持久化、微信认证或正式协议同意。客户端超时8秒，连点锁，请求退出时取消；仅编辑器编译包含测试入口。

联调修订：/policies返回version=local-test-v1、terms和privacy测试说明正文，保留is_production_document=false与allow_publish=false。/dev/login请求必须附带policy_version=local-test-v1，否则409 policy_version_changed；旧测试入口不再使用。
