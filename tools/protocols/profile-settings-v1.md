# FD24 账号设置 v1

依据FD1.0第24章。本契约定义工程字段，不新增玩法。沿用FD00信封与FD03 Bearer会话认证。

GET /v1/profile/settings：data={settings:object,revision:int}。无记录返回settings={}、revision=0，GET不写库。设置按认证账号隔离，跨世界共享，不接受账号或角色覆盖参数；不接受查询参数。

PATCH /v1/profile/settings：JSON严格为{changed_fields:object,expected_revision:int}。changed_fields须含1至6个以下字段，其他字段拒绝：
- music_volume、effects_volume：有限数值0至1（布尔值不是数值）。
- vibration：布尔值。设备不支持时客户端禁用；保存偏好不代表设备已执行振动。
- quality：low / standard / high。
- text_size：standard / large。
- control_layout：default / left_handed。
expected_revision为0至2147483647整数。校验完整通过并且版本相符才原子合并；其余字段保留。不改变值不递增版本，有变化递增1。达到最大版本不可写入，返回503。

成功返回合并后settings及revision；400 INVALID_ARGUMENT，401沿用会话错误，409 VERSION_CONFLICT，503 SETTINGS_UNAVAILABLE。失败不返回其他账号数据。不接受null删除字段、NaN/Infinity或额外顶层字段。

初始偏好值在需求中未指定，因此字段允许尚未保存；客户端继续使用当前本机配置，不能把空对象解释为静音。后续客户端：本机修改立即生效，停止修改1秒后合并提交；云端失败不回滚本机体验；冲突重新GET，只合并此次实际改动字段，自动重试最多一次。此客户端策略本轮尚未实现。

存储：新增account_settings(account_id主键,revision,body JSON)，不修改角色/成长快照。旧服务回滚忽略新增表；新版本兼容既有无记录账号。客户端旧版无变化。

2026-10-10实现进度：客户端ProfileSettingsSync/ProfileSettingsClient已实现上文1秒合并、409单次重试、GET/PATCH认证接入与账号隔离待提交恢复；线格式不变。大厅偏好面板已接入，具体效果范围与剩余项见docs/tasks/FD24-client-sync.md。
