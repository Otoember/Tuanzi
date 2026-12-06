# P4-015 商店页面与商品配图

状态为 REVIEW。2026-11-25。用户要求优化商店页面，并为商品加入美观的配图。

- 九件商品分别制作一幅透明水彩插画。小窝默认展示有分类的商品卡片，背包使用同一组插画和清晰的使用按钮。窄窗口自动减少列数。
- `Catalog` 负责商品插画引用和既有商品信息，图集加载器缓存只读插画，`Dashboard` 持有分类、商店与背包视图状态。`GameSession` 仍是交易与库存的唯一写入者。
- 验收插画正确对应商品、窗口变化时卡片与按钮可见、键盘操作、分类、购买后到背包使用及旧档升级。保留 1.14.0 作为回退版本。

## 验证记录

- `output/release-tools/dotnet10/dotnet.exe build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build --nologo` 构建通过，零警告。以 `output/qa/v25-motions-200854 motions` 运行检查程序集退出 0，校验九件商品各自的插画引用、未知引用拒绝、既有库存及动作回归。
- Windows 单屏 200% 下，以 `output/qa/v25-market-final-200904 market-desktop` 运行退出 0。默认三列、最小窗口两列，确认商品与插画对应、卡片和按钮在窗口宽度内、按钮可进入 Tab 顺序，并验证分类、购买后在背包查看同图、喂食及三件玩具抛出流程。以 `output/qa/v25-dashboard-200919 dashboard-desktop` 运行退出 0，验证其他页面可导航及互动存档重载。
- 从实际小窝窗口导出 `output/Tuanzi-1.15/商店界面预览.png` 和 `output/Tuanzi-1.15/玩具分类预览.png`。最小窗口预览留在测试目录 `market-narrow.png`。混合 DPI 与长时间驻留未在本次执行，插画观感由用户试用确认。
- `tools/build_release.ps1` 生成 1.15.0。`tools/verify_release.ps1` 从 1.14.0 升级和启动，退出 0，保留实际购买过三件新玩具的隔离存档、备份和桌面设置。证据见 `output/qa/v1-installed-20261125-201104-413`。便携版 SHA-256 为 `f6eb7855549debd22f901f89be4f951d2571537582193946cf56537a634b1037`，安装包为 `799966f548e0e1661052468f264000420a6cfd2c2abe45e2a6450dda5645a48f`。快捷方式回读指向 1.15.0。
