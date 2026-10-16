# FD21 临时外观资产与生成记录

用户授权：先生成3套外观并由AI暂定价格，后续由用户配置替换。使用内置image_gen（imagegen技能），非CLI；没有上传账号、密钥或玩家资料。每套20测试收藏币，单件outfit马甲，不包含新帽子/背饰，不改变碰撞和动作时序。

保存位置：client/Assets/Resources/Cosmetics/{star-atlas,bronze-watch,frost-rover}.png；内容哈希见交付evidence.json。UI06边框/按钮、男女原有PlayerAnimations纹理继续沿用项目原来源。新服装使用同一CosmeticArt挂点表；不重新生成每套动作关键帧。石化共用StoneSprite灰度材质并保留帧索引。

## 最终提示词

星图旅装（修改初版）：Correct this game clothing sheet. REMOVE THE ENTIRE BACKGROUND TO TRUE TRANSPARENT ALPHA=0, no haze or glow or shadow. Shorten all 3 coats to HIP LENGTH, no pointed tails. Keep the 3 matching front/leftside/back navy ivory gold star atlas vest views, isolated in exactly three equal horizontal cells, same height and generous transparent margins, clean paper doll sprites. No mannequin/body or lettering.

青铜守望：Transparent PNG sprite asset, alpha=0 everywhere outside three garments; NO background color, NO gradient, NO glow, NO floor, NO cast shadow. Exactly 3 isolated views FRONT / LEFT SIDE / BACK of one sleeveless short vest ending at hip (no long tails), each within separate equally sized horizontal cell, ample 40px transparent margin. Original Chinese celestial museum adventure game, bronze-green and aged gold explorer waistcoat with restrained geometric bronze patterns, ivory lining and turquoise clasp. No head/body/mannequin/arms/legs/hands. Clean outline hand painted anime game art. Orthographic, matching size and silhouette for front/back. For 2D paper-doll layering. No text, no cell borders. The image background MUST be fully transparent.

霜蓝巡游：Transparent PNG sprite asset, alpha=0 everywhere outside three garments; NO background color, NO gradient, NO glow, NO floor, NO cast shadow. Exactly 3 isolated orthographic views FRONT / LEFT SIDE / BACK of one sleeveless short vest ending at hip (no long tails), each within separate equally sized horizontal cell, ample transparent margins. Original Chinese celestial museum adventure game, ice-blue and ivory explorer waistcoat, fine silver-gold piping, restrained snow-crystal motifs, tiny sapphire clasp. No head/body/mannequin/arms/legs/hands. Clean outline hand painted anime game art. Matching size and silhouette for front/back. For 2D paper-doll torso layering. No text, no cell borders. Background MUST be fully transparent.

## 审查边界

AI检查透明通道、正侧背三视图、男女共享8帧挂点、待机/移动/攻击/石化画面；这不是完整骨骼蒙皮、独立袖子遮挡分层、八方向动作或人工美术验收。原贴图含初始衣服，当前方案是外穿马甲覆盖；不可标记为完整生产换装骨架。初版星图背景与首轮错误纹理导入未作为最终成果。人工审核待审核。

2026-10-16：不改原PNG，新增CostumeFit和CostumeLayer着色器，将同一服装正视图投影到男女8帧躯干，再恢复原图前侧手臂/蹲坐腿部。原袖裤仍保留；正侧背设计图继续用于商品展示，运行时不再直接使用侧视图矩形覆盖。人工美术审核待审核，证据见wardrobe-fit-20261016-evidence.json。
