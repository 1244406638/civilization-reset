# FD25 operations-v1 开发契约

独立回环 HTTP 服务，不挂接公开游戏端口。仅允许受信任本机工具或 SSH 隧道访问；远程反向代理须由后续部署配置提供TLS。服务启动显式指定仓库外身份文件：operators 数组，operator_id、token_sha256、roles；令牌至少32字符，不写日志/数据库/浏览器持久存储。角色 editor/reviewer/publisher/support/operations/auditor。没有默认账号或令牌。

GET /internal/v1/me 返回身份权限；GET /internal/v1/content/drafts 返回最多100条；POST 同地址创建；PUT /internal/v1/content/drafts/{id} 编辑；POST /internal/v1/content/drafts/{id}/submit 提审；POST /internal/v1/proposals/{id}/review 通过或拒绝；GET /internal/v1/audit?after=0 返回100条审计。发布/回滚/补偿在实际适配器未就绪时返回501，不创建成功记录。

修改载荷含 expected_revision（创建为0）、reason（1–200字）。operator_id 可省略，由认证提供；传入值若不一致拒绝。X-Request-ID 为客户端随机标识（1–64字母数字下划线横线），错误不回显输入。创建/编辑增加 content={kind,title,payload}；kind 仅 map/boss/rule/task/codex/spirit/offer/era/announcement/proposal；title 1–80字，payload JSON对象，总请求最大64KiB。草稿允许未完整资料，不执行内容中的任何指令。提审不表示资源验证通过；审核通过也不表示可发布。review增加 decision=approved/rejected。

draft→in_review→approved；拒绝回draft；approved再次编辑回draft。已发布版本不得编辑（预留）。所有修改在同一事务写修订及审计。审计字段 operation_id/operator_id/permission/target_type/target_id/before_hash/after_hash/reason/created_at/request_id。读取审计仅 auditor；内容读取 editor/reviewer/publisher/operations；客服不能读内容草稿。

客服support可GET /internal/v1/matches/{id}读取正式开局摘要、GET /internal/v1/players/{id}/ledgers读取最近100笔正式钱包流水、GET /internal/v1/feedback/{id}读取指定反馈（不返回账号/设备详情）。独立只读游戏数据库必须由启动配置提供；缺配置503、记录不存在404；查询审计只存摘要哈希。贡献流水、开发对局及账号搜索待接入。

此版本不提供真实游戏内容激活、scheduled/released、奖励补偿，避免未经验证改动生产玩法。身份配置和浏览器入口属于开发内网工具，尚未接入正式SSO。

2026-10-12 兼容扩展：support可GET /internal/v1/players/{player_id}/contributions及/internal/v1/worlds/{world_id}/contributions，无查询参数。均返回scope=formal、limit=100、entries，最近入账/预留记录优先。个人记录含match_id、day_key、eligible、refunded、match_state、points（未结算null，已结算取fw_results.world_contribution）；世界记录含match_id、points、started_at_ms、match_state，并返回全量total_points。世界须存在正式档案、开局或阶段配置；无记录为404，存在但无流水为空数组。仅投影所需字段，不输出account_id、贡献evidence或完整结算；成功查询写哈希审计，失败不返回旧结果。不改变既有账本及钱包接口。

愿望聚合兼容扩展：GET /internal/v1/wishes/summary?from=YYYY-MM-DD&to=YYYY-MM-DD；仅editor/reviewer/operations，两个参数各一次且必填，合法公历日期、首尾包含、最多31天。按提交时记录的北京时间day分组，返回from_day/to_day/timezone=Asia/Shanghai/total/entries[{day,category,status,count}]，排序day/category/status升序，无记录返回0和空数组。仅读取现有游戏库；未配置503、存储/不合法历史分类状态503；不输出原文、账号或实例ID。访问审计permission=wish_summary，正文只存统计哈希与区间。统计不代表状态迁移或内容采纳，不提供模型调用/奖励/发布副作用。

账号定位兼容扩展：support GET /internal/v1/accounts/{account_id}/profiles或GET /internal/v1/players/{player_id}/profile，无查询参数，ID为1—128位字母数字下划线横线且精确匹配。返回scope=formal、entries[{world_id,player_id,display_name,revision}]、limit=100、truncated；账号按world/player排序、玩家最多1条，未知404。只返回最小档案投影；账号查询审计target_id使用SHA256，不保存原账号，玩家查询审计保留player_id。无身份系统状态推断、无密码/令牌查询，完整私有body不得返回。

草稿预检：POST /internal/v1/content/drafts/{id}/validate，载荷仅expected_revision/reason/operator_id?，身份editor/reviewer/publisher/operations；返回draft_id/revision/structural_valid/errors[]/release_ready=false/release_blockers[]。不变更草稿修订/状态，写内容哈希审计。map payload为tools/protocols/map-movement-v1.json源结构，仅支持当前M001固定拓扑/常量；obstacles最多256、decorative_doors最多48，复用generate_map导航/保护点检查。codex payload为codex-catalog-v1.json中的单条entry；精确字段、既定ID类别/阶段、非空说明、四张卡、来源字符串列表；来源缺失阻止结构通过。其他类型返回VALIDATOR_UNAVAILABLE。通过结构不等于资源校验、文化审核、版本兼容或发布；这些独立列为阻塞项。部署缺少仓库校验工具返回VALIDATOR_UNAVAILABLE，不执行任意命令或读取用户传入路径。

预检扩展：announcement payload为announcements-v1单条公告，复用运行时列表校验；offer payload为appearance-v1单条商品，复用运行时目录结构校验（不连接数据库），商品版本历史和资源兼容另列未验证。rule payload为完整fd1-rules-v1.json，JSON类型和值必须与当前实现一致，差异返回UNSUPPORTED_RULE_CONFIGURATION；不允许草稿重新定义规则。以上均不发布、不调奖励，release_ready=false。Boss/task/spirit/era/proposal仍未提供独立结构预检。

商品历史预检：validate可选world_id（1—128位字母数字下划线横线，仅offer可传），查询当前配置游戏数据库的cosmetic_catalog_versions；按指定世界和offer_id比较最高版本，复用运行时规则：低版本或同版本非active字段改变为OFFER_VERSION_CONFLICT，active可单独变更。返回world_id/version_history_checked；缺world或游戏库或历史表保留OFFER_VERSION_HISTORY_NOT_VERIFIED，版本通过只移除此项，release_ready仍false。历史结果是本次快照，不代替发布时重校验。
