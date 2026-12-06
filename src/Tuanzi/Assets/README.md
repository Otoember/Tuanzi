# 1.0.0 角色动作素材

运行素材派生自用户认可的 [TUANZI-VIS-001 v1](../../../docs/character-bible.md)。只向内置 ImageGen 提供了认可的卡通参考及派生图。旧版站姿图继续用于小窝头像与托盘图标。新图包含 20 个动作画格，使用独立朝向，保留可见左耳尖的小白色标记。

| 文件 | 格局和用途 | SHA-256 |
|---|---|---|
| `motion-v2.png` | 1536 × 1024 RGBA，4 × 3。四帧循环行走，站到坐的四帧过渡，坐到伏卧蜷睡的四帧过渡 | `CFF2F11A5D92EBB549877F7680323ABB3193714360120F42C69573816DCB6D4E` |
| `interactions-v2.png` | 1536 × 1024 RGBA，4 × 2。四帧逐渐抬爪，四帧接近与玩球 | `A9F284CC41EF16031E7A2CB4C2779C059686FED4A2001BE5C7764D487C99D038` |
| `prototypes/p1-desktop/pet.png` | 原 P1 站姿透明图，用于头像和托盘 | `F36F3F923EA7649476E9C9B0CA6608C10A2863C34611A382924EC7F96104C3AE` |

每个图集内共享比例和对位，播放时使用固定底部基准。渲染只过滤 Alpha ≤ 12 的低透明杂点。[渲染实现](../SpriteLibrary.cs)

动作共用站、坐和伏卧等姿态节点。切换动作时先回到共同姿态，再进入目标动作。行走用四帧循环，窗口位置随连续时间更新。动画使用实际裁切后的逐帧 Alpha 做 Windows 命中。[时序与衔接](../MotionPlan.cs) · [Windows 窗口](../PetWindow.cs)

本机视觉预览与 QA 见 [首版交付](../../../docs/tasks/P6-001-windows-release.md)。运行图仍有待独立的逐特征人工复核，认可的原图保持现有版本。

## 1.1.0 互动图集

使用内置 ImageGen，仅参考 1.0 已有的水彩动作图。对位沿用共享脚底、固定比例和同角色样式。分割前验证 RGBA 和行列边界，保留既有图集。

| 文件 | 内容 | SHA-256 |
|---|---|---|
| `desktop-actions-v3.png` | 左向四帧步态、左右低头拾球及叼球姿态、四帧抬起与悬空 | `62C051CB61E1D2362354A5A5E74B7989E756716F48B85CA141855495426AECE0` |
| `food-v3.png` | 四帧南瓜饼干拾取及咬碎、四帧蓝莓小酥小口进食及舔嘴 | `A7EB2F2DF190CE2772C74EB170440F23F5C099CB5EAEE2A25FCE212F359CF651` |

生成提示要求同一水彩角色与三分之四机位、保持解剖左耳尖微小白点、相邻姿态一致。桌面图集按 4×3 生成，动作顺序为左侧步态、左右拾取及叼球、抬起到轻微摆动。食品图集按 4×2 生成，上行为南瓜饼干静置到咬碎，下行为蓝莓小酥静置到舔嘴。两张均要求真实透明、无底色和阴影。手掌和飞行的小球由 [SpriteOverlay.cs](../SpriteOverlay.cs) 在运行时绘制。

## 1.3.0 左向拖拽

| 文件 | 内容 | SHA-256 |
|---|---|---|
| `drag-left-v4.png` | 2172 × 724 RGBA，4 × 1。左向抬爪、离地、悬空、轻摆 | `7AC96FF5CB07C8E27E8FADBDA61D9457393FC14CEA90F04FF15A24CF75BB068A` |

来源为内置 ImageGen 生成批次 `4ab24b51-33c6-478a-b190-5e4f65e6fc4a`，输入为上版团子水彩图集。提示要求参照旧版右向悬空姿态，独立画出四个向左姿态，前后爪放松下垂、视角与体型一致，近侧的解剖左耳尖留极小白毛，远耳尖为橘棕色。素材应透明、无场景阴影，四列完整隔开。

运行时四帧使用同一缩放倍率及脚底基准，与右向帧一对一对应。领巾沿用逐姿态颈部挂点。视觉一致性待人工确认。[帧映射](../SpriteLibrary.cs) · [双向拖拽任务](../../../docs/tasks/P4-003-directional-drag.md)

## 1.10.0 原画互动帧

[左向互动图集](touch-left-v1.png) 增加 12 帧，[挠耳与翻身图集](touch-scratch-roll-v1.png) 增加 16 帧。左右共享同一脚底基准，但使用独立彩绘。素材以 244 像素标准画布等比呈现；应用不拉伸变形、不水平翻转。图集切分和透明阈值见 [SpriteLibrary](../SpriteLibrary.cs)，帧序与中断路线见 [MotionPlan](../MotionPlan.cs)。批次与技术验收见 [P4-010](../../../docs/tasks/P4-010-authored-reaction-animations.md)，角色外观保真仍待用户复核。

[抖耳与摸头试用图集](body-reactions-v1.png) 含左右方向各四帧，覆盖耳朵摆动、复位、闭眼和微微仰头。生成记录、透明通道和帧锚点见 [P4-024](../../../docs/tasks/P4-024-body-reactions.md)。

成就展柜使用[图集一](achievements-1-v1.png)和[图集二](achievements-2-v1.png)。两张 4×4 插画图按照目录中的 `illustration` 编号映射，解锁前按成就类型显示灰化插画或隐藏图标。生成和验收记录见 [P4-025](../../../docs/tasks/P4-025-achievement-gallery.md)。

外出页使用[场景图集一](outing-scenes-1-v1.png)、[场景图集二](outing-scenes-2-v1.png)和[选项图集](outing-options-v1.png)。场景按三条横幅切分，选项按 4×4 分格，角色使用既有独立画帧。生成和锚点说明见 [P4-026](../../../docs/tasks/P4-026-illustrated-outings.md)。

[小窝横幅](home-artwork-v1.png) 的下半图用于背包。商店从 1.25.3 起使用[趴在木桌上的团子](shop-banner-tuanzi-v3.png)。此前的[木台背景](shop-backdrop-v2.png)保留在素材目录。[P4-031](../../../docs/tasks/P4-031-shop-art-tuanzis-gaze.md)

[进食图集一](festival-food-1-v1.png) 为粽子、饺子和汤圆，[图集二](festival-food-2-v1.png) 为青团、月饼和鸡蛋。每个动作为四帧，由目录映射到对应物品。[P4-030](../../../docs/tasks/P4-030-festival-food-motion.md)

## 内置 ImageGen 提示词

### 商品配图

[商店插画图集](market-illustrations-v1.png) 为 1254 × 1254 RGBA，九格按商品单独裁切，商店和背包按相同插画 ID 加载对应的水彩图。来源、哈希、完整提示词和飞盘与绳结的切分线见[候选批次](../../../assets/candidates/2026-11-25-market-illustrations-v1/README.md)。

### 商店零食补充

[商店零食图集](market-food-v1.png) 为 1536 × 1024 RGBA。三行分别是原味鸡肉丁、红薯软条和羊奶小杯，四格记录从注意食物到吃完或舔完的动作。使用坐姿衔接，逐格以臀部对齐。来源、哈希和完整提示词见[候选记录](../../../assets/candidates/2026-11-25-market-food-v1/README.md)。

### 待机小动作

[打哈欠与伸懒腰](idle-rest-v1.png) 和 [嗅闻与歪头听](idle-curious-v1.png) 共 16 幅全身原画。两张图集均为 1536 × 1024 RGBA，上排朝右，下排朝左。每两格组成动作的准备与高点，原路返回同方向站姿。深度嗅闻以脚爪高度为锚，允许鼻尖低于后爪的参考线。运行时长见 [MotionPlan](../MotionPlan.cs)，来源、原图及完整提示词见[候选批次](../../../assets/candidates/2026-11-25-idle-v1/README.md)。

### 左右散步、追球和叼球

[转身与收步图集](stroll-transitions-v1.png) 包含四幅原地转身画格和左右各两幅收步画格。[步态图集](stroll-gait-v1.png) 上排朝右，下排朝左，各按近侧后爪落地、远侧后爪抬起、远侧后爪落地、近侧后爪抬起排列。两张图均为 1536 × 1024 RGBA，与项目既有原画分文件保存。来源、提示词、哈希见[候选记录](../../../assets/candidates/2026-11-25-stroll-v1/README.md)，运行和验收见 [P4-011](../../../docs/tasks/P4-011-smooth-stroll.md)。

### 步态、坐下和入睡

> An in-between animation frame atlas for the same specific illustrated real corgi Tuanzi shown in both references, with carefully matching warm, realistic watercolor rendering, low long body and short stubby legs, white chest and facial stripe, very small white fleck at ONLY the tip of his anatomical left ear when visible. Exactly FOUR columns and THREE rows in a WIDE 1536×1024 canvas, exactly twelve full-body sprites, each strictly inside its own equal-size cell with generous truly transparent gutter. No background, shadow, effect lines, texture outside dog, numbers, outlines or cell divisions. All frames see the same dog in 3/4 side view, body extends toward image-left, head toward image-right and slightly toward viewer. The dog is centered in each cell with no horizontal translation across the sequence. Keep the SAME camera, dog head size, limbs' scale and body length frame-to-frame; paws use a stable bottom baseline. Do not fill each cell with an independently resized silhouette. TOP ROW, columns 1→4: four genuinely different successive in-place walking gait positions, same head height, four natural canine walking contact and passing phases, with front and rear legs visibly changing relative positions so frame 4 flows back into frame 1. MIDDLE ROW, columns 1→4: natural transition from relaxed stand, to rear legs bending with weight back, to haunches lowered near ground, to upright seated with both front paws grounded; first frame should be an attractive three-quarter standing idle sprite. BOTTOM ROW, columns 1→4: first frame matches middle-right seated pose, then front elbows bend and chest lowers, then chest is down and head settles between forward paws, then peaceful curled sleeping with chin on paws. Closely preserve the actual dog's facial identity frame-to-frame. Prioritize motion continuity, consistent pixel scale, quiet small credible changes and clean full transparency. Each sprite must remain within its cell, including feet.

### 抬爪与玩球

> Create a transparent RGBA Windows desktop-pet animation atlas for exactly the same Tuanzi corgi in Image 1. Image 2 is the approved design. Exactly 4 equal columns × 2 equal rows on image, wide 1536×1024, precisely 8 independent full-body sprites surrounded by large real transparent gutters, no overlaps, no cropping, no labels and no background/shadows. DOG IDENTITY MATCH: same tasteful watercolor, face, anatomy, cream ruff, white muzzle stripe, small white fleck ONLY on the tip of the dog's anatomical left ear, DO NOT add any near the base of the ear. SAME CAMERA as Image 1 middle row right and bottom row left: chest points toward screen-right, three-quarter angle, hindquarters toward screen-left, head up and slightly toward viewer. Pick a COMMON scale, consistent head size and a fixed paw baseline near the lower part of each cell. Use gentle incremental changes with full outlines; no independent decoration or stylization between frames. Row 1, left to right, seated wave: (1) fully seated, both front paws grounded, almost identical to Image 1 middle row right; (2) same sitting pose with near front paw just lifting a little off the ground; (3) same seated pose with near paw raised halfway in front of chest; (4) same seated pose paw up at chest height. Head, planted paws and body steady. Row 2, left to right, play: (1) same seated pose leans slightly forward towards a small muted sky-blue ball on the ground to its screen-right; (2) dog shifts gently forward, bends elbows and looks at the same ball; (3) dog lowers chest smoothly towards the ground with both paws extended toward ball; (4) dog rests chest near ground and holds the same ball between the front paws. Exactly one dog in each cell. Preserve the dog pose scale, ear tip and camera throughout. Approximate dog width 275–310 pixels per cell and preserve empty margins on all sides.

### 互动图集的背景清理

> BACKGROUND EXTRACTION ONLY. Preserve exact artwork positions and size in the provided 4×2 atlas, all eight sprites, each correct pose, ball, line, palette, and tiny white speck on the left ear tip. Remove the entire pale grey/cream translucent glow and cast shadows; turn ALL outside sprite pixels and gutters into alpha=0 true fully transparent RGBA. The previous atlas strongly failed: even corners read 50–180 alpha. Output corners and the entire background must be alpha exactly zero. Keep dog and blue ball close to opaque (255 alpha) except for very narrow antialiasing at their outline. No new background texture, no shadow, no glow, no color or anatomy changes. Preserve 4×2 grid artwork alignment in 1536×1024 wide composition.
