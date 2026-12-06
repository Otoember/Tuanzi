# P4-012 丰富待机动作

状态为 REVIEW。2026-11-25。用户要求丰富团子的待机动作。

- 在左、右朝向各加入伸懒腰、打哈欠、低头嗅闻和歪头听的原画动作。沿用已认可角色和共用站姿，以循序进入、短暂停留和逐步收回为验收标准。
- `Catalog` 读取动作权重和心情条件，`DesktopActivity` 负责按权重选择并跳过上次成功动作，`TuanziContext` 持有本次会话的待机历史并控制活动节奏。`PetWindow` 拥有动作播放和输入抢占，`MotionPlan` 持有原画衔接时序。待机动作不提交养成事务。
- 锁定位置只禁用自主位移，仍可随机做原地动作。关闭自主活动可停止待机和散步。检验暂停、点击与拖动打断、方向、落脚基准以及正常和困倦状态的权重。
- 保留 1.11.0 作为回退版本。新素材以本地试用版交付，角色观感由用户试用确认。

## 验证记录

- `output/release-tools/dotnet10/dotnet.exe build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build --nologo` 构建通过，零警告。动作逐帧检查覆盖左右两个方向、桌面渲染 Alpha、深度嗅闻后爪锚点及帧间变化。四组新动作的相邻轮廓重合率最低值为 82.9%。基于程序实际渲染帧生成 `output/Tuanzi-1.12/待机动作预览.gif`。
- 同一程序集运行 `output/qa/v22-idle-final-172431 idle-desktop` 退出 0。真实 Windows 单屏 200% 缩放下，确认锁定位置时定时选择不同动作、四种新动作完整播放、关闭自主活动时经原画过渡收回、托盘隐藏及显示暂停和恢复调度，以及播放前后养成存档字节一致。
- 单独运行 `output/qa/v22-touch-171927 touch-desktop` 退出 0，通过左向点击及同部位连点。全量 `desktop` 多次运行分别通过了透明穿透、双向拖动、悬停、追球返回和散步等用例，未在同一次运行全部通过。悬停失败时实际鼠标坐标与设定点不同，最后一次运行在实体拖动位置断言处中断。
- `tools/verify_release.ps1 -ObserveSeconds 0 -ReleaseDirectory output/Tuanzi-1.12 -InstallerDirectory output/Tuanzi-1.12-installer -UpgradeFromInstaller output/Tuanzi-1.11-installer/Tuanzi-Setup-x64.msi -SeedSave output/qa/v21-with-fetch-164100/desktop-game.json -SeedDesktopSettings output/qa/v18-upgrade-settings.json` 退出 0。证据位于 `output/qa/v1-installed-20261125-171535-163`。新版便携程序 SHA-256 为 `ad0fab9aa8f150e2ad0a0ad22f5eb44307a7ece2ac764669e642914953f284e9`，MSI 为 `9569175ba263b1b38cf2be933143bad0e0fc0bd98a6c43fd98ff32cf7749b856`。根目录的启动快捷方式已核对指向 1.12.0。
- 混合 DPI、多屏和长时间驻留尚未验收。角色外观由用户试用确认。

## 1.12.0 本地启动入口更新

2026-11-25，根据用户要求将根目录快捷方式更名为「团子桌宠」，使用 [独立 ICO](../../assets/ui/tuanzi-shortcut.ico)。头像取自现有便携版原画的局部，以深青色圆角底衬托，包含 16 至 256 像素的十档图标。Windows 外壳已成功提取 16 和 32 像素图标。快捷方式回读保留程序路径、工作目录及启动参数。用隔离数据运行同一快捷方式的测试副本，团子窗口成功显示，程序正常退出。原快捷方式备份和预览位于 `output/qa/shortcut-icon-20261125`。
