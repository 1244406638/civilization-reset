# FD22 图鉴元数据与开发解锁 v1

## 2026-10-11 扩展（覆盖下方旧的未发布开发草稿行为）

列表支持 category、cursor（非负数字偏移）、limit（1–100，默认20），重复或未知参数400。scope=development|formal；正式读取当前所选服务器的世界档案/fw_codex，微信会话无正式世界不回落开发。items增加read；next_cursor字符串或null。

内容由codex-catalog-v1.json生成，增加content_version、review_state、category_note、sources[{title,url}]、cards[{title,speaker,text}]（恰好四张）、unlocked/read。media为空表示没有可选视频，全部关键内容在卡片中；客户端没有视频时不阻塞阅读或奖励。开发草稿可预览，review_state=pending不代表人工审核完成。正式内容仅CR_CODEX_PUBLISHED_VERSIONS JSON数组显式包含 entry_id:content_version 时可读卡片和确认，该配置只能由运营审核发布流程提供，默认空。

POST阅读确认必须本人拥有、版本完全相符、内容可用，分别返回CODEX_LOCKED / CONTENT_VERSION_CHANGED / CONTENT_NOT_PUBLISHED；按world+player+entry+version唯一持久化，不发金币或图鉴。

GET /v1/profile/spirits 返回items[{spirit_id,name,unlocked,era_open,codex_owned,category_acknowledged,combat_effects:[]}]。H001只查询正式fw_codex C006、fw_era_opened E005和当前版本阅读确认，开发记录不可替代。

POST /v1/profile/story-triggers/{trigger_id}/ack 请求{trigger_version}，当前仅定义 codex-C001…codex-C006 对应条目回看记录，版本等于content_version；本人拥有和内容发布校验后按世界/玩家/触发/版本幂等保存。内容返回trigger_id/trigger_version/trigger_read供跨设备恢复。尚无已确认的局内触发时机，因此不自动弹出局内故事，不把该接口当作危险让位实现。

GET /v1/profile/codex：Bearer当前development-main唯一角色，FD00信封。可选category=MYTH|RELIC|LITERATURE|ORIGINAL，不传全部；目录目前6项单页，next_cursor=null，不接受其他/重复参数。返回scope=development、catalog_version、items=[{entry_id,title,category,era_id,unlocked,story_available:false}]、next_cursor。unlocked仅查询本人development_codex，不代表正式胜利解锁。GET无写入，未知/缺失正式能力不伪装为正式解锁。无角色404 ROLE_NOT_FOUND，档案关联/数据库失败503 CODEX_UNAVAILABLE。

GET /v1/content/codex/{entry_id}：认证必需，仅返回已定义元数据与story_available:false、sources_available:false、media:[]，不把需求名称当故事正文。未知ID404 CODEX_NOT_FOUND，无查询参数。POST /v1/profile/codex/{entry_id}/ack：已知ID且仅{content_version:非空字符串}仍返回409 CONTENT_NOT_PUBLISHED，因为未发布任何可阅读版本；不写已读/英灵或奖励。未知ID404，非法载荷400。正式内容发布后必须扩展内容版本与人工来源审核，本轮不实现英灵发放或剧情触发。

catalog元数据由codex-catalog-v1.json生成，目录名称、类别、阶段来自FD1.0第22章；旧大厅development_summary保持兼容，新增接口不改既有账本。

2026-10-10客户端消费扩展：接受服务端story_available布尔值；仅unlocked且story_available为true，并存在可信video binding时显示视频入口。当前开发服务仍返回false，不新增权益、不发放奖励；正式发布元数据另行验收。
