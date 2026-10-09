# UI05 实包中途保存与恢复

实现前验收条件：依据 FD07-training 与 tools/protocols/tutorial-v1.md，独立 8790 服务/新 SQLite。实际 Windows 开发包完成 G01，并推进 G02 至攻击阶段；暂停、保存返回大厅，确认状态为 in_progress。再次进入训练必须恢复 G02 起点（step=3），不能从 G01 重来，也不能误标 completed/skipped。退出客户端并重启服务后，再次验证 G02 起点恢复。全程正常服务器时间、摇杆输入和已有页面操作，不直接写进度。

本轮验证主动中途保存及进程重启恢复；网络丢包、保存响应丢失、人工视觉手感及微信真机不包含在本轮实包验收。人工审核待审核。

2026-10-09 UI05实包检查点：新增--cr-checkpoint-smoke和--cr-checkpoint-restore。团结构建Succeeded errors=0；实际Windows包正常计时完成G01、推进G02至攻击阶段，暂停保存返回大厅，确认in_progress，再次训练恢复G02/step3/paused/alive/health3。退出客户端并重启独立8790服务后，实际包恢复同组起点PASS。SQLite只读核对单角色G02/in_progress/revision2，未误记completed或skipped。未修改运行时玩法、协议、用户8789环境，测试服务已停止。本轮仅补自动验收工具；网络丢包及响应丢失实包验收、人工视觉手感、微信真机仍未执行。人工修改未发生，人工审核待审核。
