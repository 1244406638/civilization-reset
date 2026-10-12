# FD25 operations-v1 开发契约

独立回环 HTTP 服务，不挂接公开游戏端口。仅允许受信任本机工具或 SSH 隧道访问；远程反向代理须由后续部署配置提供TLS。服务启动显式指定仓库外身份文件：operators 数组，operator_id、token_sha256、roles；令牌至少32字符，不写日志/数据库/浏览器持久存储。角色 editor/reviewer/publisher/support/operations/auditor。没有默认账号或令牌。

GET /internal/v1/me 返回身份权限；GET /internal/v1/content/drafts 返回最多100条；POST 同地址创建；PUT /internal/v1/content/drafts/{id} 编辑；POST /internal/v1/content/drafts/{id}/submit 提审；POST /internal/v1/proposals/{id}/review 通过或拒绝；GET /internal/v1/audit?after=0 返回100条审计。发布/回滚/补偿在实际适配器未就绪时返回501，不创建成功记录。

修改载荷含 expected_revision（创建为0）、reason（1–200字）。operator_id 可省略，由认证提供；传入值若不一致拒绝。X-Request-ID 为客户端随机标识（1–64字母数字下划线横线），错误不回显输入。创建/编辑增加 content={kind,title,payload}；kind 仅 map/boss/rule/task/codex/spirit/offer/era/announcement/proposal；title 1–80字，payload JSON对象，总请求最大64KiB。草稿允许未完整资料，不执行内容中的任何指令。提审不表示资源验证通过；审核通过也不表示可发布。review增加 decision=approved/rejected。

draft→in_review→approved；拒绝回draft；approved再次编辑回draft。已发布版本不得编辑（预留）。所有修改在同一事务写修订及审计。审计字段 operation_id/operator_id/permission/target_type/target_id/before_hash/after_hash/reason/created_at/request_id。读取审计仅 auditor；内容读取 editor/reviewer/publisher/operations；客服不能读内容草稿。

客服support可GET /internal/v1/matches/{id}读取正式开局摘要、GET /internal/v1/players/{id}/ledgers读取最近100笔正式钱包流水、GET /internal/v1/feedback/{id}读取指定反馈（不返回账号/设备详情）。独立只读游戏数据库必须由启动配置提供；缺配置503、记录不存在404；查询审计只存摘要哈希。贡献流水、开发对局及账号搜索待接入。

此版本不提供真实游戏内容激活、scheduled/released、奖励补偿，避免未经验证改动生产玩法。身份配置和浏览器入口属于开发内网工具，尚未接入正式SSO。

2026-10-12 兼容扩展：support可GET /internal/v1/players/{player_id}/contributions及/internal/v1/worlds/{world_id}/contributions，无查询参数。均返回scope=formal、limit=100、entries，最近入账/预留记录优先。个人记录含match_id、day_key、eligible、refunded、match_state、points（未结算null，已结算取fw_results.world_contribution）；世界记录含match_id、points、started_at_ms、match_state，并返回全量total_points。世界须存在正式档案、开局或阶段配置；无记录为404，存在但无流水为空数组。仅投影所需字段，不输出account_id、贡献evidence或完整结算；成功查询写哈希审计，失败不返回旧结果。不改变既有账本及钱包接口。
