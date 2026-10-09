# UI05 待确认保存跨进程恢复

实现前验收：遵循 tutorial-v1 的保存日志/原操作查询约定。独立本地故障服务在checkpoint提交后丢弃响应，并持续拒绝status响应；实际Windows包保留日志并关闭。恢复status通道后重开客户端，必须查询原mutation，清除已确认日志并进入大厅；不能新开训练运行、再次提交save或误标完成。核对独立SQLite和请求计数。只修改验收工具；人工视觉、真实弱网和微信验收仍待完成，人工审核待审核。

2026-10-09 UI05待确认保存跨进程：故障工具新增--hold-status，仅由隔离目录release-status文件恢复查询；Windows测试新增--cr-pending-save/--cr-pending-restore。保存响应丢失后退出，确认磁盘日志保留。首次恢复脚本只等自动重试，因日志超过30秒而超时；第二次错误按按钮子文本定位（实际文本为兄弟节点），停止后改用ModalPrimary按钮事件。最终团结构建Succeeded errors=0，真实包重开后在查询失败时保留日志，通过可见主按钮查询，通道恢复后进入大厅并清除日志PASS。总计open_requests=2（均重启前）、save_requests=1、status_requests=19/status_dropped=18；SQLite一条training-save且in_progress，未新建运行或重复保存。初次失败日志保留，不算通过。无运行时代码/协议改动，独立8790服务已停止、用户环境不变。此为自动功能验收，真实弱网、微信、人工视觉手感未执行；人工修改未发生，人工审核待审核。
