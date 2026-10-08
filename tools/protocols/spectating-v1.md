# FD17 有限观战协议

ready gameplay_version=fd17-spectating-development-1。新增认证socket命令{type:"spectate",target_actor_id:"..."}，空字符串停止；严格仅两个字段，无指定操作者。返回{type:"spectate.result",code}。SPECTATE_NOT_ALLOWED为本人存活/未在活动局，TARGET_UNAVAILABLE为非同局存活、未藏匿且在线目标，INVALID_SPECTATE为畸形命令。

snapshot.spectator只在本人淘汰时存在：candidates:[{actor_id,is_bot}]、target_actor_id、motion、world。未选择或目标失效时target_actor_id为空且motion/world为null。候选不含坐标。每次序列化复核资格。

motion仅公开位置self:{actor_id,x,y}和visible角色位置；没有被观战者输入ack。world为明确白名单：target:{actor_id,health,alive,stone,pending_attack}、visible同类公开表现、items（地面公开物品）、nodes（公开节点）、npcs（公开NPC表现）、submit_points、public_progress、rule_id、closed_hides、frozen。范围/墙体/藏匿过滤继承被观战者合法视野，不包含其self、目标调查点、私有events、warning、footprints、背包或身份。

自身gameplay.self保持本人数据；服务器动作和移动仍绑定认证玩家，不借观战改变actor。旧版本ready拒绝，双端同步升级。
