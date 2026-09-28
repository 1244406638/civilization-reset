# 云端测试接口与 SSH 隧道

验收条件：云端原有 API 测试通过；systemd 服务以普通用户运行并仅监听 127.0.0.1:8787；本机 SSH 转发后 health、测试登录、授权选服通过，未授权返回 401、旧协议返回 409；客户端地址维持不变。实际编辑器点击与微信构建单独验收。

沿用 tools/protocols/local-test-v0.md，不变更响应或引入正式认证。云端部署仅用于开发，列表仍显示“本地联调服”。凭证仅在服务内存，重启失效。密码不入库。

部署位置：/home/ubuntu/civilization-reset-test；服务名：civilization-reset-test。采用系统 Python，无新增第三方包。SSH 隧道连接本机 127.0.0.1:8787 与远端同名端口，不开放公网 HTTP。

状态（2026-09-24）：已部署，systemd 为 enabled/active，确认仅监听 127.0.0.1:8787。云端 Python 3.12.3 执行 test_api.py：2 项测试通过。本机经 SSH 隧道验证 health、policies、登录、授权列表通过，未授权 401、旧协议 409 均通过，未打印凭证。

本次隧道已建立，断线或重启电脑后需要重新连接：`./tools/connect-cloud-test.ps1 -ServerHost <服务器IP>`。密码在 SSH 提示时输入。端口占用时脚本拒绝启动，不自动终止其他进程。隧道断开后客户端请求应失败，不会自动切换到本地服务。

客户端验收：停止播放后重新运行 UI02，查看测试协议、勾选、登录、显示服务器列表。当前显示名称仍为“本地联调服”，“暂未开放”仍保留；云端部署不代表准入和角色功能完成。编辑器点击、微信构建、重启整机验证和负载测试未执行。

回退：在云端执行 `sudo systemctl disable --now civilization-reset-test`，关闭 SSH 隧道后可重新启动原本机服务。不删除部署文件或现有工程数据。

2026-09-25 登录故障排查：本机 8787 无监听，SSH 隧道未运行。已恢复隐藏窗口 SSH 转发，health 和 policies GET 成功；未代替用户勾选协议，编辑器实际登录待用户重试。未改服务器监听或开放公网端口。

自动连接验收条件：当前 Windows 用户登录后隐藏启动；使用已有 SSH 密钥与 known_hosts，禁止密码交互；断线后 10 秒重试；8787 被占用时等待，不关闭其他进程；互斥防重复运行。实际重启整机测试单独标记。

2026-09-25 自动连接配置完成：用户授权配置自动连接。新增 tools/keep-cloud-test-connected.ps1，当前用户 Startup/CivilizationReset-CloudTunnel.lnk 登录启动隐藏 PowerShell，使用已有 SSH 密钥、严格主机校验及 BatchMode；每 10 秒重试，15 秒保活、3 次失败断开，互斥防重复，端口占用等待。实测关闭此前手动建立的 SSH 隧道后，后台进程自动建立新隧道，health 返回 local-test/protocol 0。当前连接已恢复。未执行整机重启验收，人工代码审核待完成；无新第三方依赖，无服务器修改或密码保存。停用方法：在 Win+R 输入 shell:startup，删除 CivilizationReset-CloudTunnel 快捷方式；下次登录不再自动启动。脚本依赖当前工程路径，移动工程需更新快捷方式。
