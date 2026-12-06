# P4-011 左右散步与捡球步态

状态为 REVIEW。2026-11-25。用户要求优化团子左右散步的动作连贯性，随后指出后腿缺少交替，并要求同步优化捡球步态。

- 1.10.0 复现：窗口起步直接采用 102 标准像素/秒，步态按固定 110ms 换帧；反向散步开场直接切另一方向，左走停在叼球姿势。力度与落脚位置无独立过渡。
- 范围：局部优化桌面自主散步，保留随机间隔和工作区策略。增加原地转身和收步画格。窗口只提交位置与当前帧；散步路线、速度和步态相位由同一时钟采样；角色图集归 SpriteLibrary。存档结构不变。
- 验收：双向原地转身后再起步；短途和长途加速、匀速、减速，无回退、越界或垂直漂移；前爪收稳后回到同方向站姿；锁定仍立即停止横移。用运行帧和位置生成 GIF，单屏实机回归。
- 左右各四幅独立步态画格。近侧与远侧后爪轮流落地、向前抬起，头身使用同一画面锚点。标准散步每个周期约 54 像素，短行程按长度压缩步幅。追球和叼球复用这组原画，按快步距离切帧，球随嘴部锚点走，原地转身经过连续角度，回到起点后低头放球。[素材及批次记录](../../src/Tuanzi/Assets/README.md)
- 保留 1.10.0 便携版与安装包，用户试用后再确认观感。

## 验证记录

- `output/release-tools/dotnet10/dotnet.exe build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build --nologo` 退出 0，零警告。
- 运行 `output/checks-build/bin/Tuanzi.Checks/debug/Tuanzi.Checks.dll output/qa/v21-with-fetch-164100 desktop` 退出 0。Windows 单屏 200% 缩放下通过双方向追球、叼球、放球、回到起点、随机散步、位置锁定、四档大小、拖拽、悬停、透明穿透、点击反应、喂食和界面回归。实际追球和持球帧采样均覆盖四拍；贴边球和角色窗口始终在工作区内。
- `output/qa/v21-artifacts` 的 `motions` 检查退出 0。四档大小和三种行程逐毫秒取样，验证转身静止、起收步减速、移动单调、收步后方向稳定。按渲染实际像素验证后爪交替触地和离地。`output/Tuanzi-1.11` 内有「左右散步对照.gif」与「追球与叼球步态.gif」。
- `tools/build_release.ps1` 成功生成 1.11.0 便携版和 MSI。`tools/verify_release.ps1 -ObserveSeconds 0 -ReleaseDirectory output/Tuanzi-1.11 -InstallerDirectory output/Tuanzi-1.11-installer -UpgradeFromInstaller output/Tuanzi-1.10-installer/Tuanzi-Setup-x64.msi -SeedSave output/qa/v20-retake-160334/desktop-game.json -SeedDesktopSettings output/qa/v18-upgrade-settings.json` 退出 0，证据见 `output/qa/v1-installed-20261125-164615-494`。便携版和安装版均成功启动，旧版升级保留原存档、备份和桌面设置。已核对根目录的启动快捷方式指向 1.11.0。
- 多屏和混合 DPI 尚未验收，角色观感由用户试用确认。
