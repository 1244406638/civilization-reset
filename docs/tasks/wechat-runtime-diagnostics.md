# 微信开发者工具运行异常排查

## 已观察

- 用户截图显示工具 Stable 2.02.2608070、基础库 3.16.3。
- 包内首资源加载已启用，用户已看到引擎背景与 Development Build 标识。
- 出现读取 null.bg 的 success 回调异常，随后 reporter 报 __global 未定义，后者堆栈位于 ide://extensions/worker/implement/index.js。
- 只读检查本地 3.16.3 基础库发现权限处理中的 getPermissionBytes 回调直接读取返回数组元素的 bg/fg 字段；与错误形态吻合，但尚未取得暂停现场，不能认定已完全定位根因。

## 当前对照实验

仅在被 Git 忽略的 client/Builds/WeChat/minigame/project.private.config.json 设置 libVersion 为 3.15.3。引擎和 SDK 版本保持不变，不屏蔽错误，不改微信运行库。

用户需重新打开小游戏项目并编译，确认控制台运行环境显示 lib 为 3.15.3，再检查 bg 与 __global 两条错误是否仍出现。当前结果待验证，不能宣称修复。

若未生效，在开发者工具的项目本地设置中选择对应调试基础库。恢复方法是移除此私有配置中的 libVersion 字段；重新从引擎生成可能覆盖构建目录，因此此设置不是发布配置。

后续记录已配置小游戏AppID，账号权限仍待验证；仍需手机预览和可交互场景验证。该基础库对照实验尚无通过结论。
