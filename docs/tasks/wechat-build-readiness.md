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

2026-10-13 微信包交付复核（实施前）：验收为使用当前客户端源码完成 MiniGame IL2CPP 导出，校验四个微信桥接函数及 project.config.json，并交付明确的 minigame 导入目录。隔离构建不覆盖主工程或旧包；移出隔离工程遗留的本地 ContentConfig，避免测试配置混入。资源联网、微信上传权限、真实登录和真机运行单独记录，不把导出成功作为通过。依据本页、tools/WechatDevelopmentBuild.cs、FD02资源契约；人工审核待审核。

2026-10-13 微信包交付：当前源码隔离 MiniGame IL2CPP 构建及 SDK 转换成功（wechat-delivery-build-2.log，退出0），输出 client/Builds/WeChat-20261013-current/minigame；旧主工程导出不覆盖。首次复制源码造成隔离工程 Editor 重复定义，移出旧副本重试通过。四桥接链接、JS语法、4项文件校验测试及5项桥接测试通过；交付副本再次校验通过。微信开发者工具 CLI open 和 preview 实际成功，预览总包6444888字节、主包1145938字节，二维码本机留存。资源未上传、手机完整流程未执行；签名内容/登录配置/公网资源仍为独立运行阻塞。证据见 docs/releases/wechat-package-delivery-evidence.json。人工审核待审核。

2026-10-13 接通实施前验收：仅上传当前交付包引用的资源，远端SHA256/文件长度一致且服务器本机HTTPS可读；另从当前电脑验证公网HTTPS/WSS，检查登录配置状态但不输出密钥、不将协议草稿改成已审核。上传工具需支持显式构建目录及SDK未压缩txt数据包，保留旧资源。公网阻断不能以关闭证书校验或改成本地假登录标记通过。

2026-10-13 新包接通核验：部署入口新增ResourceBuildPath，支持SDK txt/br数据格式，先验证全部引用文件存在/非空/唯一再上传。当前交付包两份资源经resource-upload上传成功，服务器HTTPS完整下载摘要一致；网关API/WSS本机检查通过。当前电脑HTTPS仍SSLEOFError/TLS1.2握手失败，HTTP本轮308转HTTPS（不能据本次结果断言具体拦截方）。微信bootstrap返回PLATFORM_AUTH_UNAVAILABLE，服务器登录disabled、密钥存在、协议未审核且正文未配置；客户端签名内容配置仍缺。不修改审核标记、不假称运行通过。4项上传分支测试均mock网络通过，初次测试计数器作用域错误修正后重跑通过。证据wechat-resource-connect-evidence.json；人工审核待审核。

2026-10-14 用户新生成包同步验收（执行前）：读取client/Builds/WeChat当前game.js，只上传其引用资源，校验本地/远端/服务器HTTPS下载SHA256；保留旧文件，不改主工程配置。独立记录电脑公网访问和未执行手机验收。

2026-10-14 用户新导出同步完成：当前game.js引用64e6edde0aab69eb数据包118067242字节、d57969089c07277a代码包5612647字节；经deploy.ps1 resource-upload上传及服务器HTTPS完整下载SHA256均匹配。本地文件与四桥接检查通过，开发者工具已打开当前WeChat/minigame。电脑公网HTTPS仍SSLEOFError；未重新执行引擎构建或手机游戏验收。证据wechat-user-build-20261014-evidence.json，人工审核待审核。
