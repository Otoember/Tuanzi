# P4-027 小窝界面重构

状态为 REVIEW。1.24.0 重做小窝的固定导航、标题与状态区、滚动布局及六个页面。界面采用松绿色侧栏、暖纸色内容区、统一插画框和圆角卡片。

| 归属 | 数据与状态 | 写入者 |
| --- | --- | --- |
| 内容 | 商品、目的地、事件、成就及其插画 | 内置目录与资源 |
| 业务 | 金币、物品、地点、领奖、日记、兑换与重置 | GameSession |
| 展示 | 统一视觉组件、选中导航、滚动和日记草稿 | Dashboard |

商店和背包有各自的标题与横幅，商品卡随宽度重新排列。探索保留真实场景动画并统一路线和选择卡片。成就总览、分组与领奖卡统一排版。日记按日期分组并保留本次打开期间的草稿。设置把兑换和存档管理分开，重置操作有独立色彩和二次确认。原保存结构和养成命令沿用。

## 插画

[小窝横幅](../../src/Tuanzi/Assets/home-artwork-v1.png) 由内置 ImageGen 生成。提示为两张上下等高的独立水粉插画，采用鼠尾草绿、奶油和蜜糖色。上幅绘制小柯基与饼干、玩具，下幅绘制装有零食和球的浅绿帆布包。两幅按窗口比例裁剪，源图为 1254×1254 RGB，种子未提供。SHA-256 为 `7c2ecfabfe9cb4d66b6e0fdd4ef1ab5e8d6f0eb377181deca83172a90427212b`。

## 验证

- `dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build` 退出 0，零警告、零错误。默认回归通过。
- `dashboard-desktop` 在默认和最小窗口检查了六页标题、导航选中状态和横向溢出。实际购买、喂食、探索休息和日记草稿验证通过。截图保存在 `output/qa/v38-home-20261126-150032/dashboard`。本机未覆盖混合 DPI 多屏。
- `market-desktop` 与 `outings-desktop` 通过。另行运行的 `achievements-desktop` 与 `redeem-desktop` 通过，覆盖窄窗口领奖、筛选、隐藏内容、礼包兑换动画及重置确认。
- `tools/build_release.ps1` 和 `tools/verify_release.ps1 -ObserveSeconds 0` 退出 0。由 1.23.0 升级保留独立测试主档、备份和设置。安装与卸载证据位于 `output/qa/v1-installed-20261126-151119-521`，分享 ZIP 内的执行文件与便携版哈希一致。
