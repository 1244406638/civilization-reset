# FD02清单开发契约 content-manifest-v1

2026-10-10 按需扩展（网络清单及签名不变）：宿主可显式请求 resource_id，包含该条目（即使 required=false）及递归依赖，不加载同组其他资源。缓存索引增加 resource_ids 数组；旧索引缺少字段按空数组兼容，groups 与 resource_ids 合并选出全部被引用资源。同一清单版本累积所选组/条目；失败不改变 active，pin 与清理保护同样覆盖显式条目。资源 Ready 不代表视频播放或 AssetBundle 消费成功。

GET /v1/content/manifest?version={version}，无需会话。成功使用FD00信封request_id/server_time/data；data为清单：manifest_version/content_version/rules_version/protocol_version/min_client_build/signature/resources。资源字段resource_id/group/url/size_bytes/sha256/dependencies/required同FD02。版本和ID限定ASCII字母数字点下划线横线，1—128字符；group另允许冒号。大小1..2147483647字节；SHA-256为64位小写十六进制；最多2048资源，资源总声明大小不超过8GiB。manifest_version必须等于请求的bootstrap版本，协议/规则版本必须与当前客户端支持配置匹配。

signature={algorithm:"RSA-SHA256-PKCS1",key_id:string,value:base64}，公钥为客户端本地可信配置的RSA modulus/exponent，最低2048位。网络清单不能添加公钥。未配置可信密钥时拒绝签名清单，不降级跳过验签。开发测试密钥仅测试时在内存生成，不归档私钥。

签名输入为以下字段按顺序编码的UTF-8字节串。每个字段编码为“UTF-8字节长度的十进制ASCII + : + 原UTF-8字节”，不加空格或换行；整数十进制无前导零，bool用1/0。首先content-manifest-v1、signature.algorithm、signature.key_id，然后manifest_version/content_version/rules_version/protocol_version/min_client_build/resources数量；按JSON资源数组原顺序逐项编码resource_id/group/url/size_bytes/sha256/required/dependencies数量及各依赖ID原顺序。不签signature.value。数组顺序不可无签名改动；JSON排版/字段顺序不影响验签；未知字段无运行语义。签名覆盖版本、URL、哈希、必需性和依赖。

来源策略为本地明确允许的HTTPS origin（含端口），拒绝用户信息、fragment、路径回退、重定向；测试仅编辑器可显式允许HTTP loopback。资源请求不附登录令牌。所需组仅选择required=true的资源，递归包含其全部依赖（包括其他组/optional依赖）；依赖必须存在且无环，依赖先于父资源。

开发服务通过CR_CONTENT_MANIFEST_DIR指定只读签名清单目录，文件名为{manifest_version}.json；严格版本名校验防止路径穿越，不暴露目录/文件内容错误详情。无配置503 CONTENT_NOT_READY，不存在404 CONTENT_NOT_FOUND，损坏503 CONTENT_MANIFEST_INVALID，参数错误400 INVALID_ARGUMENT。服务只分发不持有签名私钥，客户端必定验证；版本文件已发布后不可覆盖，由发布流程保证。此契约是新增接口，不提升旧local-test-v0线上协议。

缓存目录由宿主专用指定（建议persistentDataPath/content-cache-v1），blob以sha256.bin命名，临时文件在staging，active.json保存签名清单与所选组。每次激活/读取校验签名和必要blob，已有active通过File.Replace原子替换；平台不支持原子替换时失败，不降级先删旧索引。pin记录在pins目录；有pin时禁止切换active版本，恢复后必须由宿主确认对局结束显式释放。损坏pin阻止清理，不能猜测为无引用。WebGL/微信文件系统、原子替换与RSA实际支持需要平台适配和真机构建验证。

实现边界：清单响应及缓存索引上限4MiB，依赖递归调用深度上限64；单客户端进程内缓存事务串行，不支持多进程共用写缓存。BeginRemote接收宿主构造的清单URL，清单服务origin也须列入本地可信来源。清单请求8秒超时，失败由宿主显式重试；资源请求30秒超时、首次失败后1秒/3秒等待，总共最多3次，重定向不跟随。停用/暂停/Cancel取消当前更新，重新Begin才能恢复，暂未实现HTTP Range断点续传。进度按本轮已校验资源及当前实际下载字节报告，重试时当前资源进度归零，不伪造连续增长。

交付基础组件，不更改bootstrap开发豁免路径；未提供正式公钥/清单时不能自动进入正式内容路径。Ready只表示完整资源组已落盘并激活索引，不能作为场景资源已加载、登录成功或比赛就绪的证明。对局宿主必须PinActive/ResolvePinned并持久保存pin ID，结束后ReleasePin；当前实际房间尚未接入这些API。

2026-10-10客户端实现补充（无网络schema变化）：缓存实例在进程内按路径注册，设置仅清理已接入实例；无实例不猜测信任策略或扫描目录。下载全程持有同路径共享使用保护，CleanUnused在保护存在时拒绝，成功/失败/取消释放；活动清单/pin保护仍独立生效。结果报告实际移除文件/字节及忙碌/失败缓存数量。
