# Android朋友内测适配

验收：Android使用现有邀请账号协议和IP固定证书HTTPS/WSS；本地打包资源、横屏、互联网权限；不改微信配置，不内置管理凭证。检查同版本Android模块/SDK/NDK/JDK，尝试构建APK并记录真实结果。未连接手机时不宣称真机可用。包名/签名仅朋友内测配置，正式商店发布另行确认。
依据：README、tools/protocols/desktop-private-auth-v1.md、桌面内测验收及用户2026-10-14安卓配置请求。当前发现引擎只安装Windows和微信模块，Android Build Support未安装。

配置与使用：
- 同版Android Build Support已通过官方安装器安装；安装器MD5与本机modules.json一致。SDK34、平台工具、NDK r23b、OpenJDK17来自该版本官方模块清单，解压在.artifacts/android-toolchain；不要在仍需构建时删除该工具链目录。
- 编辑器菜单 Civilization Reset → Android → 配置朋友内测 APK / 生成朋友内测 APK。
- 包名com.civilizationreset.friends，IL2CPP ARM64/ARMv7，最低API23、目标API34，横屏，Internet权限，资源随包，开发签名，无OBB。只用于朋友内测，正式商店发布需独立签名/发布配置。
- Android与Windows共用现有邀请账号和存档；同账号同时登录仍按服务器会话替换规则处理。未加入SSH密钥或密码。
- 用户本轮没有手机，明确要求先出APK；真机联网、输入法、触屏、多指操作、暂停重连均尚待设备验收。

结果：隔离工程实际Android构建Succeeded errors=0；apksigner verify退出0；aapt确认包名、API23/34、INTERNET权限、arm64-v8a和armeabi-v7a。产物client/Builds/AndroidFriends/CivilizationReset.apk。签名工具提示两个Gradle META-INF元数据不属于v1签名范围，未报告签名错误。adb无设备，未执行真机流程。人工审核待审核。
