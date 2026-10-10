# FD22 图鉴元数据与开发解锁 v1

GET /v1/profile/codex：Bearer当前development-main唯一角色，FD00信封。可选category=MYTH|RELIC|LITERATURE|ORIGINAL，不传全部；目录目前6项单页，next_cursor=null，不接受其他/重复参数。返回scope=development、catalog_version、items=[{entry_id,title,category,era_id,unlocked,story_available:false}]、next_cursor。unlocked仅查询本人development_codex，不代表正式胜利解锁。GET无写入，未知/缺失正式能力不伪装为正式解锁。无角色404 ROLE_NOT_FOUND，档案关联/数据库失败503 CODEX_UNAVAILABLE。

GET /v1/content/codex/{entry_id}：认证必需，仅返回已定义元数据与story_available:false、sources_available:false、media:[]，不把需求名称当故事正文。未知ID404 CODEX_NOT_FOUND，无查询参数。POST /v1/profile/codex/{entry_id}/ack：已知ID且仅{content_version:非空字符串}仍返回409 CONTENT_NOT_PUBLISHED，因为未发布任何可阅读版本；不写已读/英灵或奖励。未知ID404，非法载荷400。正式内容发布后必须扩展内容版本与人工来源审核，本轮不实现英灵发放或剧情触发。

catalog元数据由codex-catalog-v1.json生成，目录名称、类别、阶段来自FD1.0第22章；旧大厅development_summary保持兼容，新增接口不改既有账本。

2026-10-10客户端消费扩展：接受服务端story_available布尔值；仅unlocked且story_available为true，并存在可信video binding时显示视频入口。当前开发服务仍返回false，不新增权益、不发放奖励；正式发布元数据另行验收。
