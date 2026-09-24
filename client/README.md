# 客户端

通过团结 Hub 的 2D 模板创建，工程根目录就是本目录。

- 编辑器：团结引擎 1.10.4（用户安装界面确认）。
- 首发平台：微信小游戏。
- 已检测到本机 WeixinMiniGameSupport 模块。
- 初始场景：Assets/Scenes/SampleScene.scene。

已生成并记录 Assets、Packages、ProjectSettings、ProjectVersion.txt 与 packages-lock.json。版本由编辑器生成，未手工伪造。

已加入M1本地原型。打开 SampleScene 并播放即可自动进入启动、角色选择、大厅和本地演练；操作与限制见 ../../docs/tasks/M1-local-prototype.md。用户此前已完成空场景微信构建并进入模拟器，本次新增原型尚未重新构建或真机验证。

建议游戏代码放在 Assets/Game 下，按 Core、UI、Gameplay、Network、Content、Art、Platform、Tests 划分。

## UI素材与效果图

完整七套资源位于 `Assets/UIReference/UI资源`（760个原文件）。在项目窗口展开 UI01–UI07 各文件夹：`preview` 为效果图，`assets` 为可用素材，`source` 为设计源文件；其他说明和布局文件保持原样。SVG、HTML等文件可在系统对应应用中打开。

该目录不在 Resources 下。归档素材不会因此全部进入小游戏包；实际引用资源按构建依赖收集。现有原型仍使用 `Assets/Resources/GameUI` 的19张图片，此次迁移不改变游戏界面。
