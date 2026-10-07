# 文明重置：逆转玩家

已实现 M1 本地客户端原型：启动、外观选择、大厅、移动与藏匿、300秒演练和结算。进入 client 的 SampleScene 点击播放即可启动；正式联网玩法仍待开发。详见 docs/tasks/M1-local-prototype.md。

2026-09-28：新增 UI07 匹配视图基础，可从团结编辑器菜单 `Civilization Reset > UI07 开发预览` 查看。该入口使用明确标注的测试数据；大厅正式匹配仍未开放。范围与验证见 docs/tasks/UI07-view-foundation.md。

历史欠项汇总与当前状态见 `docs/tasks/remaining-work.md`。已补UI04开发操作恢复/会话草稿和UI06紧凑大厅；当前开发服务已同步部署角色恢复、bootstrap和FD03会话扩展。AppID已配置，HTTPS地址、正式登录和微信验收仍待完成。

GitHub 私有仓库：https://github.com/1244406638/civilization-reset

## 目录

- `client/`：团结引擎客户端（C#）。
- `server/`：HTTP 业务接口、TypeScript 权威房间、数据库和部署。
- `tools/`：统一协议、代码生成、开发启动、构建和压测。
- `docs/`：需求、架构、任务、决策和交付记录。
- 未来按需增加 `admin/`：管理后台界面，通过服务器受控接口操作。

## 当前待确定

2026-10-07：用户要求从头按《开发流程v1.1》与FD1.0逐模块开发，见[执行清单](docs/tasks/fd1-development-plan.md)。FD00新增共同规则生成和服务器时间轴，尚未接入实际房间；FD01开发启动接口与UI01真实检查已接通并部署测试服务，见[FD01记录](docs/tasks/FD01-bootstrap.md)；FD02签名清单/下载/缓存基础已完成组件验证与开发接口部署，见[FD02记录](docs/tasks/FD02-content.md)，正式资源消费及微信适配待完成。FD03编辑器会话刷新/替换/退出已接入并部署，见[FD03记录](docs/tasks/FD03-auth.md)。FD04开发选服/最近记录/实时准入已接入并部署，见[FD04记录](docs/tasks/FD04-servers.md)。旧训练和本地原型不等同正式比赛规则。

1. 引擎已选团结 1.10.4，首发微信小游戏；平台 SDK 配置与构建验证待完成。
2. FD1.0功能规格已于2026-10-07收到并归档，见[接收与差异复核](docs/tasks/fd1-intake-audit.md)。独立架构接口数据规范v4.2尚未收到；FD26已提供架构和通信基线，后续落实到tools/protocols。

GitHub 私有仓库已完成首次推送，远程 main 与本地提交已核对一致。

## 起步流程

1. 已通过团结 Hub 在 `client/` 创建 2D 工程；下一步保存工程并验证微信构建，提交 Assets（含 .meta）、Packages、ProjectSettings。
2. 确认服务器依赖版本并初始化，不凭空指定未经验证的版本。
3. 在 `tools/protocols/` 定义协议，生成两端类型；具体格式待架构文档确认。
4. 实现连接、进房、移动、倒计时、结算的最小双端链路。
5. 验证客户端构建和服务器测试，记录真实结果后提交审查。

分支建议：main 保存稳定版本，develop 用于集成，feature/模块号-功能名 用于功能，release/版本号 用于候选构建。

环境启动、测试与构建命令尚未实现，后续初始化时补充。不要将目录骨架当作已完成实现。


FD05已对齐开发角色昵称2–10字/允许重名，见[记录](docs/tasks/FD05-nickname.md)。FD05世界档案与FD06统一恢复尚未完成。


FD05开发世界角色档案、唯一约束及默认初始装扮权益已接入并迁移开发服旧角色，见[世界档案记录](docs/tasks/FD05-profiles.md)。下一步FD06统一进入恢复；正式内容审核和真实匹配仍未完成。


FD06开发统一进入已接通并部署：校验版本/归属，恢复当前教学或大厅，失败保留角色，见[记录](docs/tasks/FD06-entry.md)。正式比赛重连/结算恢复尚未完成，下一步按序对齐FD07三组教学。


FD07已补三组教学独立进度接口/存储与客户端适配层，见[记录](docs/tasks/FD07-progress.md)；实际训练仍为旧六步，地图/回血/提交与三组界面接入尚未完成。
