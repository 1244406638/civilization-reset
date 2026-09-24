# 客户端

通过团结 Hub 的 2D 模板创建，工程根目录就是本目录。

- 编辑器：团结引擎 1.10.4（用户安装界面确认）。
- 首发平台：微信小游戏。
- 已检测到本机 WeixinMiniGameSupport 模块。
- 初始场景：Assets/Scenes/SampleScene.scene。

已生成 Assets、Packages/manifest.json 和 ProjectSettings。首次检查时尚未看到 ProjectVersion.txt 和 packages-lock.json；后续保存或关闭编辑器后再检查引擎生成的版本与依赖锁文件，不手工伪造。

当前仅有模板工程，尚未完成微信构建和真机运行验证，没有游戏功能代码。

建议游戏代码放在 Assets/Game 下，按 Core、UI、Gameplay、Network、Content、Art、Platform、Tests 划分。
