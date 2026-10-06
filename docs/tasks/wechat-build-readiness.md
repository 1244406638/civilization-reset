# 微信真机构建准备

2026-09-28现状补注：AppID已有配置记录；静态资源HTTPS已有部署记录（见https-setup.md），与业务API HTTPS/合法域名不同。下文早期“Appid为空/无域名”不代表当前配置；真实认证、设备API地址、启动场景及当前源码构建/真机仍未完成。

验收范围：读取当前工程与平台配置，区分引擎导出能力与手机联网可用性；缺失真实平台信息时明确阻塞，不改用测试身份冒充微信认证，不覆盖旧构建或用户编辑器场景。

2026-09-24 用户确认尚无小游戏 AppID 和测试 HTTPS 域名。现有微信 SDK 为工程锁定的 v0.1.32，团结 1.10.4 已安装 WeixinMiniGameSupport。本轮不升级核心依赖。

当前阻塞：

- 微信构建配置 Appid 为空。
- 登录的 LocalApiTest 仅 UNITY_EDITOR 编译；正式登录与协议内容尚未接入。
- 多个业务页面仍使用 http://127.0.0.1:8787，依赖电脑 SSH 隧道，不能作为手机服务地址。
- 构建列表当前为 SampleScene，需在导出前确认启动场景和路由，不沿用旧原型入口作 UI05 验收。

可重复运行 `python tools/wechat_preflight.py`，报告写入 `.artifacts/wechat-preflight.json`。退出码 2 表示真机准备存在阻塞，0 仅表示检查项没有已知阻塞，不代表构建或设备验收成功。脚本不输出 AppID、凭证或配置正文。

后续顺序：准备小游戏 AppID、服务域名及 HTTPS → 实现微信登录和版本化服务配置 → 确认启动场景 → 隔离工程导出 → 开发者工具检查 → 手机触控/安全区/切后台/弱网验收。正式认证接口与协议内容需要先确定需求和契约。

本轮未执行微信导出、上传或真机预览，现存 client/Builds/WeChat 不能作为本次代码的构建证明。

2026-09-28 用户提供小游戏AppID，已填入微信Build Profile和SDK配置。资源HTTPS域名尚未提供，CDN字段保持空白；本次未构建或上传，AppID账号归属/权限需开发者工具验证。

2026-09-28历史欠项复核：重新实际运行wechat_preflight.py，AppID/SDK项ready，device_endpoint/player_login/boot_scene仍blocked。报告.artifacts/wechat-preflight.json，未执行客户端/微信构建。


2026-10-06 资源下载复核：用户提供浏览器health.txt成功截图并要求继续。读取现有game.js引用的两份br资源，服务器通过公网HTTPS完整下载并计算SHA256，与本地导出逐项一致：数据包75484298字节，SHA256 a42f5552d22afba5c7ef7b3efbbc389fcf218078b61952c1ac78fd040b906eca；代码包5204662字节，SHA256 388970268c9257d7cb0d3ec142e204178586b288731aa45145703207313a4e5c。数据包HEAD 200、长度匹配、CORS *。未重新上传或修改生成导出包。此为服务器侧HTTPS完整下载与本地文件对照，不是微信客户端加载或手机验收。
当前源码wechat_preflight实际执行：AppID/SDK/boot_scene ready，device_endpoint/player_login blocked；未执行新构建。旧导出包含UnityPlugin 1.2.91配置，既往customVersion异常尚无新的开发者工具日志可验证，不推断已解决，不升级SDK。下一步需开发者工具加载现有包观察资源与插件错误；正式手机业务链路另需认证契约和业务HTTPS接通。人工审核待完成。

2026-10-06 新导出资源同步验收：用户复编截图显示新资源哈希，核对game.js与本地br一致，服务器缺少两份新文件。使用既有resource-upload入口只补传当前引用的br文件，保留旧资源；校验远端SHA256、HTTPS HEAD状态与长度。不更改生成代码、DNS或证书，不把上传成功视为TLS/微信运行成功。


2026-10-06 新导出补传完成：通过tools/deploy.ps1 resource-upload上传487810f42e286002数据包与eb2e0e10a01eac25代码包，远端SHA256校验均OK，服务器侧HTTPS HEAD均200，长度81535807/5208336与本地一致。旧资源保留。Windows直连新资源仍curl35握手失败，与用户开发者工具截图的TLS错误一致；未标记微信启动成功。截图已有插件初始化/wasm编译日志，本次未显示此前customVersion错误，但不视为插件全量验收。未执行构建，使用用户新导出；人工审核待完成。原始日志.artifacts/wechat-resource-refresh.log不提交。
