# P4-032 节日进食动作的角色一致性

状态为 REVIEW。1.25.4 重做粽子、饺子、汤圆、青团、月饼和鸡蛋的进食表现。1.25.2 的节日图集将重画后的角色和食物合在同一画帧，实际回放中出现毛色和体型差异。

| 归属 | 数据与状态 | 写入者 |
| --- | --- | --- |
| 内容 | 物品与动画 ID 的对应关系 | catalog.json |
| 表现 | 角色画帧与餐具叠放、动画时序 | SpriteLibrary、MotionPlan |
| 养成 | 物品消耗与存档 | GameSession |

使用 [原坐姿与进食素材](../../src/Tuanzi/Assets/README.md) 的坐姿、低头、舔食、咀嚼与收尾画帧。仅从 [1.25.2 图集](P4-030-festival-food-motion.md#素材) 裁取食物和盘碗，运行时放在角色图层后面。用局部遮罩去除原画帧的羊奶碗和鸡肉碎屑。画布为 244×244，食物跟随宠物比例设置，落地线为 y=232。原素材文件保留，未新增角色生成。上一版便携版保留在 `output/Tuanzi-1.25.3`。

以项目内 .NET 10 构建，零警告、零错误。`Tuanzi.Checks.dll <qa-dir> festival-feeding` 通过，覆盖实际兑换、消耗、四个关键姿态、取样区域与原版角色像素一致、同一落地点和回归待机。用 `tools/build_release.ps1 -PortableOnly` 发布。Windows 便携版通过隔离目录启动检查，根目录快捷方式已更新。

六种食物的 [逐帧预览](../../output/qa/festival-food-character-20261126-170839/festival-feeding.png) 与 [动作预览](../../output/qa/festival-food-character-20261126-170839/festival-feeding.gif) 来自实际运行绘制。外貌观感待用户试用确认。
