# P4-024 按部位回应桌面点击

状态为 REVIEW。1.21.0 本地试用版按前爪、背、臀部、腹部、耳朵、鼻尖和额头触发握手、趴下、坐下、露肚皮、抖耳、哈欠和闭眼仰头。胸口沿用趴下。挠痒和偶尔抖耳由待机调度，翻身后停留约一秒。

| 归属 | 规则与数据 | 写入者 |
| --- | --- | --- |
| 桌面输入 | 按当前绘制姿态和朝向定位身体区域，跟随缩放 | PetWindow 保存本次按下命中的区域 |
| 内容目录 | 部位到动作的映射、可轮换反馈和待机权重 | 随应用发布的 catalog.json |
| 动作 | 过渡帧、停留节奏和左右向素材 | MotionPlan 产生播放序列，PetWindow 推进播放 |
| 存档 | 沿用已有互动和成就计数 | GameSession |

耳朵沿用头部计数，臀部沿用背部计数，腹部沿用胸部计数。已有成就 ID、进度字段和存档结构延续。按部位修改动作或文案可单独编辑 `catalog.json`，新增画帧需要同时登记姿态及其过渡。

## 试用素材

候选图集为 [body-reactions-v1.png](../../src/Tuanzi/Assets/body-reactions-v1.png)，由 ImageGen 参考既有 `motion-v2.png` 和 `touch-left-v1.png` 生成。要求用 4×2 个独立小图绘制左右方向的坐姿、耳朵摆动与复位、闭眼、微抬下巴，固定坐姿和脚底，保持左耳尖细小的白色。RGBA 1536×1024，8 帧。切分阈值为 38，画布 244 像素，左右各按同组比例与脚底对齐。帧序与偏移由 `SpriteLibrary` 和 `MotionPlan` 记录，生成种子未提供。SHA-256 为 `f17bd7a1dbc45cf684ded4466185117e7502027b41c78fbfab86faa7eef82236`。外貌及过渡观感待人工确认。

## 2026-11-26 验证

- `dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build` 退出 0，零警告、零错误。
- 检查程序集的默认模式及 `touch-desktop` 均退出 0。覆盖左右向各七个实桌面鼠标点击和闭眼仰头过程中点鼻尖触发哈欠。逻辑检查涵盖坐趴和翻肚皮时的坐标、待机挠痒抽样和旧档。截图与测试数据位于 `output/qa/v35-body-20261126-121409`。
- `tools/build_release.ps1` 与 `tools/verify_release.ps1 -ObserveSeconds 0` 退出 0。验证 1.20.0 升级、启动及退出，隔离存档、备份和设置完整保留，记录位于 `output/qa/v1-installed-20261126-121521-999`。分享 ZIP 包含程序、说明和许可证，包内程序哈希与便携版一致。
- 验证范围为本机单屏与默认互动大小。混合 DPI 多屏和真机长时分布未覆盖。回退可用保留的 1.20.0 发行目录。
