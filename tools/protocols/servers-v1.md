# FD04 开发服务器目录与准入

2026-10-11未结束比赛：GET可附resume_server_id，为当前账号最后准入入口，依据中央正式开局未提交记录或房间桥活动票据查询确认。客户端优先选中并提示回原入口，仍不绕过维护/版本检查。POST切换其他入口前重新查询，存在活动记录返回409 ACTIVE_MATCH_REQUIRES_RETURN且不覆盖最近记录；查询失败503 MATCH_STATUS_UNAVAILABLE，不当作无比赛。该字段仅指入口，不携带客户端可伪造的房间认证；实际房间恢复使用原匹配/重连协议。

2026-10-11目录修正：开发会话保留local-1；wechat-mini会话不展示或准入local-1。CR_FORMAL_SERVERS已配置入口仅向具有对应中央世界档案的账号列出，名称暂用明确服务器ID，状态/最低构建复用当前受控目录配置；未配置正式入口不可通过请求添加。GET目录与POST准入复用同一可见集合，最近记录新增account_id，旧记录缺省按所属账号兼容。正式世界ID仍只由服务器映射解析。

GET /v1/servers，Bearer会话，FD00信封data={last_server_id,last_world_id,servers:[{server_id,world_id,name,region,status,recommended,min_client_build}]}。开发目录仅local-1/development-main，明确名称为开发联调服。旧GET /servers保留旧响应兼容旧工具；新客户端不以旧api-only状态进入。

POST /v1/servers/enter {server_id,client_build}，Bearer；不接受客户端world_id。服务端重读当前目录，normal/busy可进入，full/maintenance/coming_soon拒绝409 SERVER_UNAVAILABLE；未知服404 SERVER_NOT_FOUND，旧版本409 CLIENT_UPGRADE_REQUIRED；配置损坏503 SERVER_CATALOG_UNAVAILABLE，存档失败503 SAVE_FAILED。成功data={server_id,world_id}并持久化account_id对应last_server_id/last_world_id/updated_at。此接口仅服务器准入，不是对局入场或匹配队列；重复调用只更新最近记录，无成长奖励。

CR_SERVER_CONFIG可指定公开JSON文件，仅允许status、min_client_build（正整数）、recommended（bool）；不允许配置任意世界/路由。未配置默认normal/1/true；已配置但损坏失败关闭。bootstrap维护强制目录maintenance。既有/character/context及/characters、/character/enter再次检查开放状态，封堵绕过选服的调用；进入角色前状态变化仍由角色页现有错误恢复处理。已在训练的玩家不因列表full被随意赶出，不实现对局迁移。

开发SQLite成长快照增加可选server_selections字段，旧快照默认空；缺失/不可用最近服提示推荐。已配置正式入口的账号可见目录、同世界中央档案复用及resume_server_id恢复提示已接入；正式客户端角色/大厅适配、生产多机恢复和微信真机验收仍未完成，不由开发接口测试替代。

2026-10-13正式新账号：wechat-mini可看到CR_FORMAL_SERVER_CONFIG受控映射中的入口，即使尚无档案；先准入选服，再创建该世界角色。开发会话仍仅能看到已拥有中央档案的额外正式入口。无档案的最近入口不代表活动对局，resume返回null；不创建空档案。
