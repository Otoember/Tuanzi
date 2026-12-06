# P4-013 移除「陪伴」页

状态为 REVIEW。2026-11-25。用户要求去掉团子小窝的「陪伴」界面。

- 移除 `Dashboard` 的陪伴导航与页面，首次打开直接显示「商店与背包」。好感、心情、体力和金币收在小窝顶部。
- `TuanziContext` 的桌面和托盘共用右键菜单负责互动入口，把原页的小睡动作移到该菜单。养成数值、动作奖励、成就和日记继续由 `GameSession` 管理。
- 验证小窝四个入口、默认页、右键小睡与养成状态刷新。以 1.12.0 作为回退版本。

## 验证记录

- 本机 Windows 单屏 200% 缩放。运行 `dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build --nologo`，零警告、零错误。运行检查程序集 `output/qa/v23-dashboard-final-191725 dashboard-desktop`，退出 0。四页导航、最小窗口顶部状态、菜单抚摸和小睡、商店喂食、探索、成就及日记均通过。预览为该测试目录的 `dashboard-preview.png`。同一程序集 `output/qa/v23-domain-191623 motions` 退出 0，业务和动画回归通过。
- 运行 `tools/build_release.ps1`，产出 `output/Tuanzi-1.13` 和 `output/Tuanzi-1.13-installer`。`tools/verify_release.ps1` 使用 1.12.0 安装程序和隔离存档验证升级、启动和卸载，退出 0，证据见 `output/qa/v1-installed-20261125-191933-193`。已核对根目录「团子桌宠」快捷方式指向 1.13.0 并使用原头像图标。
- 完整鼠标回归及多屏混合 DPI 未在本次执行。新版界面待用户试用。
