# FD04 开发服务器目录与准入

GET /v1/servers，Bearer会话，FD00信封data={last_server_id,last_world_id,servers:[{server_id,world_id,name,region,status,recommended,min_client_build}]}。开发目录仅local-1/development-main，明确名称为开发联调服。旧GET /servers保留旧响应兼容旧工具；新客户端不以旧api-only状态进入。

POST /v1/servers/enter {server_id,client_build}，Bearer；不接受客户端world_id。服务端重读当前目录，normal/busy可进入，full/maintenance/coming_soon拒绝409 SERVER_UNAVAILABLE；未知服404 SERVER_NOT_FOUND，旧版本409 CLIENT_UPGRADE_REQUIRED；配置损坏503 SERVER_CATALOG_UNAVAILABLE，存档失败503 SAVE_FAILED。成功data={server_id,world_id}并持久化account_id对应last_server_id/last_world_id/updated_at。此接口仅服务器准入，不是对局入场或匹配队列；重复调用只更新最近记录，无成长奖励。

CR_SERVER_CONFIG可指定公开JSON文件，仅允许status、min_client_build（正整数）、recommended（bool）；不允许配置任意世界/路由。未配置默认normal/1/true；已配置但损坏失败关闭。bootstrap维护强制目录maintenance。既有/character/context及/characters、/character/enter再次检查开放状态，封堵绕过选服的调用；进入角色前状态变化仍由角色页现有错误恢复处理。已在训练的玩家不因列表full被随意赶出，不实现对局迁移。

开发SQLite成长快照增加可选server_selections字段，旧快照默认空；缺失/不可用最近服提示推荐。正式多服目录、世界成长合并及active_match路由尚未接入，不由本地猜测。
