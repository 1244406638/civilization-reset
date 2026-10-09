# UI07 Windows 开发包匹配接入

实现前验收：依据 UI07-runtime-integration、FD09-room-integration 与 tools/protocols/match-v1.md，沿用已有UI07资源、HTTP票据和WebSocket权威房间。仅对 Windows Development + CR_DESKTOP_LOCAL_TEST 开启编辑器已有开发匹配传输，大厅仍要求服务器room_preview_available。普通发布包与微信不自动开放该入口。

独立8790服务、新SQLite、固定Node24.16.0及现有ws8.22.0，真实Windows构建验证：大厅发起匹配、原UI07出现、waiting取消并返回大厅；再次匹配、权威started快照和合法地图/玩法到达后交接、连接保持超过心跳宽限、明确确认放弃后返回大厅。不得伪造匹配或本地开局。本轮不声称300秒完整比赛、Boss/机器人AI、微信或人工视觉手感完成，人工审核待审核。

2026-10-09 UI07 Windows开发包接入：原大厅开发匹配入口及RoomPreviewPage WebSocket连接/接收/移动和动作发送/清理从仅编辑器扩展为UNITY_EDITOR或Windows Development+CR_DESKTOP_LOCAL_TEST，仍由服务端room_preview_available准入；普通发布/微信未开放。沿用原UI07、权威协议和已有地图。独立8790、新SQLite、Node24.16.0/ws8.22.0；团结构建Succeeded errors=0，实际包创建角色并跳过教学后进入大厅，真实waiting显示UI07、取消回大厅、再次申请、有效started及地图玩法快照交接、7秒心跳/新快照持续、确认放弃返回大厅全部通过。首次测试脚本误写MatchEvent导致反射异常，修正为MatchingEvent后重建并使用全新存档通过，失败日志保留。服务器与房间子进程已停止，未改用户8789手工环境。未验收300秒完整实包比赛、动作手感、Boss/机器人AI、微信、正式发布或人工视觉；未部署。人工修改未发生，人工审核待审核。
