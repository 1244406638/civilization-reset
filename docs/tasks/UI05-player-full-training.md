# UI05 Windows 完整教学验证

实现前验收条件：沿用 FD07-training、tools/protocols/tutorial-v1.md 的既有规则；独立 8790 服务与新 SQLite，实际团结 Windows 开发包从创建角色进入教学。通过摇杆指针事件和既有交互回调完成 G01 地图/节点、G02 预警/攻击/石化/回血/巡逻避险、G03 采集/提交/60秒存活，最后完成保存并进入大厅。不得直接写服务器位置、推进时间或提交完成快照，不使用跳过替代完成。核对持久记录 completed；用户 8789 手工环境不变。

这属于自动功能验收，人工视觉、手感和微信真机仍待验收；不新增玩法或协议。人工审核待审核。

2026-10-09 UI05完整Windows教学：DesktopEntrySmoke新增--cr-full-training与--cr-completed-restore。真实构建包以摇杆指针事件及页面回调走完G01地图/移动/公共节点、G02身份预警/攻击/石化/回血/巡逻避险、G03采集/提交/60秒存活，finished保存进入大厅。独立8790、新SQLite、TrainingFlowQA产品；未修改用户8789环境、服务器规则或时钟。最初三次避敌路线失败（一次存活阶段、两次提交前被追猎者淘汰），保留失败日志；调整自动测试路线后第四次完整通过。最终团结构建Succeeded errors=0，实包完整教学和服务/客户端重启恢复均PASS；SQLite只读核对单角色G03/completed/revision=4。关键TrainingPage/Groups/Compact/TrainingMotion/Joystick源文件与QA副本哈希一致。测试服务已停止。没有人工视觉/手感、300秒比赛、微信真机验收；人工修改未发生，人工审核待审核。
