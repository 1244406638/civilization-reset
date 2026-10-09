# UI05 网络故障实包验收

实现前验收：依据 tutorial-v1.md 的运行恢复与保存日志约定，独立8790、新SQLite和Windows QA产品；注入一次训练连接中断，验证offline后输入关闭、显示位置停止、恢复检查点重新从本组开始。另在服务器已提交checkpoint后丢弃HTTP响应，并丢弃前两次状态查询响应；客户端须保留原日志、停止操作，随后查询原操作进入大厅，服务器仅保存一次，不能误标completed/skipped。故障只在专用测试Handler内注入，不修改生产协议、模拟时钟或用户环境。

不等于真实无线网络、微信真机、人工视觉手感验收。人工审核待审核。

2026-10-09 UI05网络故障实包：新增隔离tutorial_network_fault_server.py与--cr-network-smoke。团结Windows构建Succeeded errors=0；真实HTTP第5次训练操作响应断连后，客户端offline、摇杆/交互禁用、显示位置和序号停止，点击恢复检查点恢复G01暂停状态。服务器checkpoint已提交后丢弃保存响应，前两次status响应也断连；客户端保留日志并锁定输入，第3次状态查询恢复大厅并清除日志。故障计数action_dropped=1/save_requests=1/save_dropped=1/status_requests=3/status_dropped=2；SQLite只读确认一条training-save、G01/in_progress，未误完成。独立8790/新数据库，测试服务已停止；无运行时或协议变更，用户8789环境不变。该测试是确定性连接/响应故障注入，不等于真实无线网络或长时断网、微信真机与人工视觉手感验收。人工修改未发生，人工审核待审核。
