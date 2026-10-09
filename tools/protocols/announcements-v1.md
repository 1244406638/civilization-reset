# 公告 v1（开发服务实现）

FD24接口；Bearer账号隔离，无需已创建角色，FD00信封。GET /v1/announcements?client_build=1&cursor=...，build为1..2147483647整数，默认1。配置CR_ANNOUNCEMENTS_CONFIG指向UTF-8 JSON数组，未配置返回configured=false与空列表；配置错误503 ANNOUNCEMENTS_UNAVAILABLE。最多200条、文件256KiB；每条严格字段announcement_id（ASCII字母数字_-，1..64）、title（1..80）、body（1..8000）、priority（0..100，越大越优先）、starts_at/ends_at（UTC ISO8601，前闭后开）、min_client_build（正int32）、version（正int32）。ID唯一。正文仅纯文本，链接作为文字，不执行或自动跳转。优先级由运营配置，不编造分类。

返回configured、items（原字段加read）、next_cursor、unread_count。按priority降序、starts_at降序、ID升序；每页20。只返回当前有效且最低build满足的公告。cursor为服务返回的不透明快照摘要与偏移；配置/有效集合/build变化返回409 CURSOR_EXPIRED，客户端刷新首页。未知或重复参数400 INVALID_ARGUMENT。

POST /v1/announcements/{id}/read，{version,client_build}，只接受当前有效且该build可见的相同版本；不存在/不可见404 ANNOUNCEMENT_NOT_FOUND，版本变化409 ANNOUNCEMENT_CHANGED。成功返回announcement_id/version/read:true；重复幂等。announcement_reads(account_id,announcement_id,version)联合主键，写失败503 ANNOUNCEMENTS_UNAVAILABLE；客户端只确认服务端成功，不乐观标读。更新版本重新未读，旧版本行保留。账号来源只取认证；GET不写已读。不自动弹窗、不限制匹配；新增表旧版本忽略。真实运营配置未提供，不代表内容已发布。
