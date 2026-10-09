# 开发结算通知 v1

FD24开发范围：Bearer对应development-main唯一角色，FD00信封。GET /v1/notifications 可带cursor（上页返回的正整数接收序号，不传取最新），每页20条，倒序；未知参数/非法cursor为400 INVALID_ARGUMENT。返回{scope:"development",items:[{notification_id,type:"development.result_committed",match_id,collection_coin_delta,score,read}],unread_count,next_cursor}。notification_id使用已提交对局match_id；只读本人outbox，不通过查询创建奖励。next_cursor=null表示本页结束，unread_count为本人所有未读，不只当前页。

POST /v1/notifications/{id}/read，仅{}，归属正确且存在才幂等写已读；返回{notification_id,read:true,unread_count}。未知或别人ID统一404 NOTIFICATION_NOT_FOUND，无角色404 ROLE_NOT_FOUND，损坏档案503 PROFILE_UNAVAILABLE，存储失败503 NOTIFICATION_UNAVAILABLE。新增development_notification_reads(match_id,player_id)主键；独立于development_outbox及奖励事务。旧客户端/旧数据无已读行即未读，不删除通知或补发奖励；回退旧服务忽略新表，未升级引擎/依赖。

大厅聚合增加可选development_notifications（同GET第一页数据加available:true；失败仅available:false/scope）。正式unread_count/notifications_available保留原值，避免旧客户端把开发通知当正式事件。公告、展区、愿望、反馈来源未接时不伪造通知。
