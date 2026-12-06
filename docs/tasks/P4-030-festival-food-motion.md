# P4-030 节日食物进食动作

状态为 REVIEW。1.25.2 修复粽子、饺子、汤圆、青团、月饼及鸡蛋沿用普通食物画帧的问题。六种物品分别使用自己的餐具、食物形象与动作时序。

| 归属 | 数据与状态 | 写入者 |
| --- | --- | --- |
| 内容 | 物品和动画 ID 的映射 | catalog.json |
| 表现 | 两套图集、画帧时间和坐姿过渡 | SpriteLibrary 与 MotionPlan |
| 养成 | 消耗物品、提交效果 | GameSession |

## 素材

内置 ImageGen 以前一版 `market-food-v1.png` 为绘画和体型参考。两张候选图集均为 1536×1024 RGBA，三行四列。每行依次为食物端上、低头取食、咀嚼或舔食、空盘收尾。角色沿用右向坐姿，图集裁切阈值为 48，以缩放和横向偏移固定后臀与落脚线，画帧时间在 `MotionPlan`。生成种子未提供。

- [图集一](../../src/Tuanzi/Assets/festival-food-1-v1.png) 包含粽子、饺子和汤圆。粽子使用露出糯米的三角形，饺子保留褶边，汤圆保留小汤碗并加入舔食帧。SHA-256 `bb4e4e16dd5bd4f57f755e049377139c8a67fc96f43b3f04db1d2d3bc8084842`。
- [图集二](../../src/Tuanzi/Assets/festival-food-2-v1.png) 包含青团、月饼和鸡蛋，分别保留青团绿外皮、月饼花纹和煮蛋白黄两色。SHA-256 `9797e26029907f28c5f6da1a9c4a0a2eba5a2b82f6c0eac40068a3811b7ec794`。

基础构建零警告、零错误。隔离 `festival-feeding` 检查通过，覆盖实际兑换与使用、六个专用动画、共 24 帧、坐姿衔接后回到待机，验证落脚线与整幅裁切。运行渲染预览 `output/qa/festival-feeding-20261126-161540/festival-feeding.png`。动作观感待试用。
