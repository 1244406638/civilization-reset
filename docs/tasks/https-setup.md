# HTTPS 配置：当前 Ubuntu 开发服务器

2026-09-25。本文是待执行步骤，本轮没有登录服务器、安装软件、申请证书或开放端口。

目标：客户端 → HTTPS 域名 → 云端 Caddy → 127.0.0.1:8787。完成客户端地址切换后，电脑重启无需启动本地服务或 SSH 隧道。

## 1. 准备域名

购买并实名认证你自己的域名，给测试接口使用子域名，例如 `api.example.com`（仅示例，必须替换）。DNS 添加：类型 A，主机记录 api，记录值 193.112.177.60。先确认服务器所在地域；如果是中国大陆地域，按腾讯云要求完成域名备案后接入。不要创建指向错误服务器的 AAAA 记录。

依据：[腾讯云备案说明](https://intl.cloud.tencent.com/zh/solutions/icp-registration-support?lang=zh)。当前没有核实你的域名、服务器地域或备案状态。

## 2. 云端网络

在云服务器安全组放行入站 TCP 80、443；如果 Ubuntu 已启用 UFW，也需要允许这两个端口。保留现有 SSH 登录规则，不要直接开启/重置防火墙。8787 继续只监听服务器本机，不开放公网。

Caddy 用域名自动申请并续期证书；DNS、端口和网络必须可达。证书不是每次开电脑都申请一次。[自动 HTTPS](https://caddyserver.com/docs/automatic-https)

## 3. 在 Ubuntu 安装 Caddy

先检查有没有 Nginx、Apache 或已有 Caddy 占用80/443；如有，合并现有站点配置，不直接覆盖或停服。无冲突时，按[官方 Ubuntu 安装步骤](https://caddyserver.com/docs/install#debian-ubuntu-raspbian)安装稳定包，该包会提供 systemd 服务。

先在服务器执行 `curl http://127.0.0.1:8787/health`，确认后端正常，再配置代理。

## 4. 开发阶段 Caddyfile

当前 app.py 的 `/dev/login` 是开发登录，不等于微信正式认证。因此先限制你的测试电脑公网出口 IP；这是你家/办公室网络的公网IP，不是服务器IP，也不是电脑192.168地址。下面域名和文档示例IP都必须替换。

在 `/etc/caddy/Caddyfile` 中新增站点（有现有站点时保留原内容）：

```caddyfile
api.example.com {
    @testComputer remote_ip 198.51.100.10/32
    handle @testComputer {
        reverse_proxy 127.0.0.1:8787
    }
    handle {
        respond "Development access restricted" 403
    }
}
```

这是直连 Caddy 的配置；暂不添加 CDN。不要信任客户端自行提交的转发IP头。家用宽带出口IP变化后需要更新允许列表，手机移动网络不在该列表内。正式玩家开放前应完成微信服务端认证、开发入口隔离及公开服务验收，再调整访问策略。

依据：[反向代理](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy)、[remote_ip 匹配](https://caddyserver.com/docs/caddyfile/matchers#remote-ip)。

修改后执行：

```bash
sudo caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
sudo systemctl reload caddy
sudo systemctl enable caddy
sudo systemctl status caddy --no-pager
```

验证失败先修配置，不继续重载。检查证书问题可查看 `sudo journalctl -u caddy -n 80 --no-pager`，不要分享含凭证的日志。

## 5. 从允许的电脑验证并切换客户端

浏览器打开 `https://api.example.com/health`，确认有效证书及健康响应；403表示电脑公网IP不匹配，502通常表示后端未连接。不要通过关闭证书验证来绕过失败。

当前客户端仍使用 `http://127.0.0.1:8787`，仅装证书不会让游戏自动直连。待真实域名验证后，需要统一修改所有模块的接口根地址（登录、选服、角色、训练、大厅），进行登录、训练保存和大厅回归；通过后才停用本地隧道。不要只替换大厅一个请求。

## 6. 微信小游戏阶段

取得小游戏 AppID 后，在微信后台开发设置的服务器域名配置 HTTPS request 合法域名；后续若使用 WebSocket，再配置 WSS socket 合法域名。仍需正式认证、真实客户端构建和手机验证，不能以编辑器或浏览器健康检查代替。

依据：[微信小游戏网络说明](https://developers.weixin.qq.com/minigame/dev/guide/base-ability/network.html)、[官方小游戏示例](https://github.com/wechat-miniprogram/minigame-demo)。

## 尚待提供

真实域名、服务器地域/备案状态、测试电脑公网出口IP。此文档不代表云端已部署；先前大厅接口更新也仍未获部署批准。

2026-09-28 资源站验收：用户授权配置res.likebing.asia，静态目录/srv/civilization-reset-res，仅公开探测文件；Caddy自动HTTPS，80重定向443，无目录列表，不代理8787；验证有效证书、下载和原接口存活。构建资源上传另行执行，证书私钥不归档。

2026-09-28 资源HTTPS实际部署完成：用户明确授权，tools/deploy.ps1新增resource-https入口（限定既有主机），调用tools/resource-https.sh。安装Ubuntu仓库Caddy，原配置备份/etc/caddy/Caddyfile.before-resources，新增resources.d/civilization-reset.caddy；静态根/srv/civilization-reset-res，仅health.txt公开，无业务反代。证书签发成功，Caddy自动管理续期（尚未经历实际续期周期）。公网curl默认验证证书成功，health.txt=200、HTTP=308、根目录=404；原8787 health正常。首次运行尾部CRLF导致非零退出，修正为Base64传输后重复执行成功。日志.artifacts/resource-https-setup.log与resource-https-final.log；未上传游戏包、未修改微信后台、未核实备案，未完成微信真机验收。人工审核待完成。

2026-09-28 首次资源上传验收：根据用户提供WeChat导出目录，读取game.js中的两个哈希资源名，只上传对应bin.br和wasm.br至静态站根；远端SHA256应与本地一致，公网HEAD 200且长度一致。不上传源码、配置凭证或minigame代码包，不标记真机成功。

2026-09-28 微信资源下载故障：公网HTTP health返回302至腾讯云dnspod.qcloud.com/static/webblock.html?d=res.likebing.asia（备案拦截页）；HTTPS从Windows Schannel在握手前断开，TLS1.2同样失败；DNS正确，无WinHTTP代理；服务器Caddy active且内网HTTPS 200。公网不可用不能标完成，需处理域名备案/接入状态。截图另有customVersion插件异常，尚未诊断完成。未关闭证书校验或变更SDK。


## 2026-10-06只读复核
用户确认仅有likebing.asia且已配置DNS。res.likebing.asia解析193.112.177.60；当前解析器未取得根域A/AAAA，api子域不存在。Caddy active；服务器使用正确SNI并保留证书验证，将res域443解析到127.0.0.1，health.txt返回HTTP/2 200，正文civilization-reset resource endpoint ready；同方式/health返回404。Windows公网HTTP health.txt返回Caddy 308至HTTPS，本次未复现此前302备案拦截；公网HTTPS两次均Schannel握手失败，尚无HTTP响应，原因未确定，不能归因DNS未配置或认定当前仍被备案拦截。无需购买新域名；现有资源站没有证实业务API可用。未更改DNS、Caddy或客户端配置，真实公网HTTPS与业务接口联调仍待完成。
