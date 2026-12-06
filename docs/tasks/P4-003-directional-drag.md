# P4-003 双向拖拽动画

- 状态：REVIEW
- 目标：查阅 Codex 宠物制作资料，团子的拖拽动画按鼠标水平移动方向播放。
- 数据归属：左右动画帧和颈部挂点由角色渲染管理；本次抓取朝向、换向基准和手势生命周期由桌面窗口管理。不写入用户存档。
- 验收：从两个方向拖起、在按住期间往返换向、只竖直拖动、松手落地，核查两侧独立素材与耳尖标记，并回归位置锁定和透明穿透。

## Codex 宠物制作参考

Codex 在「设置 → 宠物 → 创建宠物」中调用内置的 `hatch-pet` 技能。自定义素材使用透明精灵图。OpenAI 本机随附的制作契约将 `running-right` 和 `running-left` 分成两行动画，分别描述拖动时朝向画面右侧与左侧的动作。若镜像会改变不对称标记，契约要求独立生成反方向。团子借鉴方向帧分开的方式，使用自己的水彩素材及现有 Windows 拖拽逻辑。[Codex 宠物文档](https://developers.openai.com/codex/pets)

## 交付

同一次拖拽可以多次换向。窗口层记录拖动方向和鼠标到达的最远横坐标。标准档回拖达到 8 个像素时换向，用来过滤小幅抖动。换向对应到同一抬起阶段。停住、上下拖和结束拖动均保留最后朝向。领巾在新帧上使用对应朝向和颈部挂点。拖拽朝向仅在运行时使用，存档结构沿用原版。[Windows 窗口](../../src/Tuanzi/PetWindow.cs) · [动作时序](../../src/Tuanzi/MotionPlan.cs) · [素材来源](../../src/Tuanzi/Assets/README.md)

本次发行使用 `output/Tuanzi-1.3/Tuanzi.exe` 与 `output/Tuanzi-1.3-installer/Tuanzi-Setup-x64.msi`。根目录「启动团子」已指向 1.3.0。动作预览为 `output/Tuanzi-1.3/双向拖拽预览.gif`。便携版 SHA-256 为 `0C31DB97757FA68A70F05CF639AEE1C46D7504CB158DD461F306DD778343FA6B`，安装包为 `3E6740BC0156A757DAAF786D68EC68F44090371CA4EC0B2C09A36C6930C7172D`。

## 2026-11-19 验证

| 用例 | 结果 |
|---|---|
| QA-LOAD、QA-UNIT、QA-INT、QA-ANIM | Windows 11 x64 上编译和 `motions` 回归退出 0。覆盖双向起拖、同阶段换向、短距离抖动、竖直维持朝向、双边落地帧；相邻悬空帧最低轮廓重合率右 88.0%、左 85.4%，共同底边误差不超过 1 像素。站姿与首段抬起帧的实测重合率右 78.8%、左 76.3%。证据 `output/qa/v13-release-candidate.log` |
| QA-ASSET、QA-EXT-B | 透明图集四帧完整且朝左，两色领巾在测试中的 15 种姿态逐像素保留 Alpha。角色还原和拖动观感待人工确认 |
| QA-DESK-03、QA-DESK-04 | BLOCKED。单屏 200% 环境的 `desktop` 检查退出 1，初始命中返回 Windows 的 `LockScreenBackstopFrame`，未发送鼠标操作。证据 `output/qa/v13-directional-desktop-attempt.log` |
| QA-LIFE、QA-PKG、QA-DATA | 隔离夹具中便携版与安装版均可启动退出，安装、卸载、开始菜单入口和保留历史测试存档通过。证据 `output/qa/v13-release.log` |

补测（2026-11-19）：解锁后使用原 1.3.0 检查程序运行 `desktop`，进程退出 0。实体鼠标测试通过：按住左右往返、只竖直拖、朝最后方向落地。四档缩放、穿透与找回、自主散步和位置锁定也通过。测试为 2560×1504 工作区、200% 缩放、单屏；隔离输出 `output/qa/v13-unlocked-204140`。

复现命令从项目根目录运行。构建测试用 `output/release-tools/dotnet10/dotnet.exe build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build`，运行时传入 `output/checks-build/bin/Tuanzi.Checks/debug/Tuanzi.Checks.dll output/qa/<新目录> motions`。解锁后的实际输入回归使用 `desktop` 参数。安装验证使用 `tools/verify_release.ps1 -ObserveSeconds 0 -ReleaseDirectory output/Tuanzi-1.3 -InstallerDirectory output/Tuanzi-1.3-installer -SeedSave output/qa/v12-final-180237/desktop-game.json`。
