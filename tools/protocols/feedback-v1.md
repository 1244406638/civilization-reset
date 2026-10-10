# FD24 feedback v1

工程契约依据FD24及FD26。新增兼容接口，不改变既有设置协议。
POST /v1/feedback，Bearer认证。Idempotency-Key必填32位小写十六进制，同账号隔离。
JSON恰含category、text、match_id、error_id、client_build、device_summary。
category: login / performance / match / non_payment / content / other，分别对应登录/卡顿/对局异常/支付外问题/内容/其他。
text: 非空白1–500 Unicode码点；拒绝孤立代理字符及非换行制表符的控制字符。客户端计数同口径。
match_id/error_id: null或1–128位[A-Za-z0-9_-]；只是用户报告线索，不作为权威比赛归属证据。大厅当前没有明确上下文，发送null。
client_build: 1–2147483647整数。device_summary恰含platform、os，字符串1–128字符；不含设备唯一标识、用户名、令牌或自动日志。
成功200 FD00信封data={feedback_id:32hex,status:"received",scope:"development"}，表示开发服务已接收，不代表客服已处理。
同账号同键同规范化载荷返回原编号；不同载荷409 IDEMPOTENCY_CONFLICT。400 INVALID_ARGUMENT、401既有会话错误、503 FEEDBACK_UNAVAILABLE。无查询参数。拒绝多余字段、明显Bearer/令牌赋值文本以及当前认证凭证原文，不回显载荷。
存储独立feedback表，新增表可被旧服务忽略；提交原子落库后返回。开发服务现有请求锁及SQLite唯一键保护重复提交。正式后台处理/保留期限待配置，不新增已确认客服承诺。
