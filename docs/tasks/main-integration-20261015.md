# main 同步核验（2026-10-15）

用户已同意核验通过后同步 main。验收条件：仅使用 feature/08-local-loop 已提交树；排除原工作区未提交修改；确认 main 祖先关系及无冲突；扫描已提交内容的敏感文件/明显凭证；独立工作目录运行业务、房间、工具及协议生成回归；复用隔离引擎检查当前源码；记录欠项与未运行构建。不得把合并视为正式上线或全功能完成。

起点 b7d4429，main 比当前分支落后244提交。人工代码审核仍待审核，自动检查不代替人工审核。

追加用户要求：构建Windows EXE，使用现有IP/固定证书及邀请账号登录适配；资源随包，不使用本地测试登录编译标记。新增RunDelivery以时间戳目录保留旧包。构建成功后校验产物、启动日志和服务器连通性；未实际执行的完整对局不标已通过。

2026-10-15 main同步及Windows交付：在独立Git工作目录核验b7d4429已提交树；原工作区未提交资源/本机配置未纳入。217项Python业务（显式CR_ROOM_NODE、无跳过）、149项Node房间（显式CR_TEST_PYTHON）、27项工具、6项JS桥接、4项生成一致性及ProjectUiAudit通过。首轮Python缺Node路径跳14项、Node缺Python路径导致1失败4取消，保留日志后修正测试环境全量复跑通过。当前树3408文件、2672文本启发式敏感扫描，5处云密钥模式命中均确认处于SVG嵌入图像Base64中，未发现真实凭证或禁止产物路径；不是正式安全审计。

用户追加要求打EXE，DesktopPrivateBuild新增RunDelivery使用时间戳目录，保留旧包；使用IP证书固定信任和邀请账号登录，未注入本地测试登录宏。团结2022.3.62t16 Windows64 Development构建Succeeded errors=0；增量编译首轮旧依赖图漏MapScenery/LootArt，构建器自动重建依赖图后成功，最终程序集包含当前源码。实际EXE启动、日志无Exception/Error，远端/health 200且证书指纹匹配。computer-use窗口捕获两次超时（FrameArrived timed out/window capture timed out），未执行登录点击/截图验收/300秒对局。产物.artifacts/CivilizationReset-Windows-20261015.zip，不入Git。游戏进程保持打开供用户验证。

未完成项仍以project-audit-20261014.md为准；main同步不代表正式上线、完整文档验收或人工审核完成。人工审核待审核；不部署、不改服务器数据。
