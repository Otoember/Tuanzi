# P4-006 动作逐帧装扮绑定

状态：REVIEW。用户反馈 1.5.0 仍有动作错位。依赖：现有运行图集和服饰版型。

- 假设：单挂点加整体变换无法同时贴合后颈、喉部和胸口；角色 Alpha 无法区分身体、下巴、前爪和食物。
- 范围：保留角色像素和版型，改用逐帧校准的多点形变与可见区域。以实际渲染坐标在原动作帧上标注，不更改动画时序。
- 归属：动作绑定配置由 SpriteLibrary 加载，Wardrobe 写入合成像素；角色透明度、商品及存档不改。试穿仍是界面临时状态。
- 验收：动作组逐帧可回看；角色轮廓保持，装扮不得染到头、爪与道具；左右动作采用独立定位。用相同款式和帧时长输出新旧对照，发布可试用版本。
- 回滚：保留 1.5.0 目录，存档格式无变化。观感由用户验收。

## 实现与验收（2026-11-19）

- 以 1.5.0 同款同帧复现：伏地玩球时布料靠近嘴和球，抬爪时靠近爪面；两种食物及左右低头捡球的旧挂点造成横向贴在肩部。直接逐件烘烤需要为每款重新制作 44 帧；采用独立帧绑定和共用服饰纹理，兼顾四档缩放以及后续换款。与旧单点整体变换相比，服装上下缘在每帧单独标注，纹理沿三点曲线变形，限制在颈胸可见区域。
- 数据（历史路径） · 加载（历史路径） · 合成（历史路径）。数据文件 SHA-256 `2F2E865AB6EB133E14B9556F561FEE5E95580D9A8F2F750707CFC09481320C78`。本轮未生成、传输或改写角色图片，无新依赖进入应用。
- 测试构建 `dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build --nologo` 零警告，退出 0。运行 `output/qa/v16-desktop-212914 desktop` 退出 0：44 帧，100% 下全 10 款，其余档位覆盖围巾和项圈，原透明度逐像素不变；独立标注的脸、抬起的爪子、球和食物取样不被覆盖。Windows 单屏 200% 实测衣橱、穿戴后喂食、捡球、左/右走动和设置，原双向拖动回归通过，重启加载装备通过。
- 同帧对照 `output/Tuanzi-1.6/wardrobe-before-after.png`，73 帧动态对照 `output/Tuanzi-1.6/wardrobe-actions.gif`（播放用原动作时长，桌面捡球为关键帧节选）。复用本地旧版 `output/qa/v16-fit-before` 与新版 `output/qa/v16-fit-final`，运行 `python -B tools/preview_wardrobe_rig.py output/qa/v16-fit-before output/qa/v16-fit-final output/Tuanzi-1.6`。
- `tools/build_release.ps1` 与 `tools/verify_release.ps1` 退出 0；安装、启动、卸载保留旧存档，夹具 `output/qa/v1-installed-20261119-213112-570`。根目录启动快捷方式指向 1.6.0。便携版 SHA-256 `A70BD9C94D5103ED43963D17CBBF668CCA6E3B31D04442241A61FD3A375B9497`；安装包 `E81958EC1DE735600DBA78CD157761E993BE48BE855ECA5086A7AAB4766C28C3`。未签名；未覆盖多屏、长时间驻留及用户观感。

2026-11-25：用户要求移除该功能。此为旧版工程记录，相关源文件与资源已从当前版本移除，参见 [P4-009](P4-009-reactions-and-achievements.md)。
