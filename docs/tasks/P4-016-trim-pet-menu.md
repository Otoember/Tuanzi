# P4-016 精简桌宠右键菜单

状态为 REVIEW。2026-11-25。用户要求移除截图中的「摸摸团子」与「小睡一会儿」。

- `TuanziContext` 的共用菜单移除两项。团子和托盘使用同一个菜单实例。
- 原小睡命令是「小憩一下」成就的唯一入口。将进度接到既有探索休息选项，保留成就 ID、奖励和已有计数。探索结果与进度由 `GameSession` 同一事务提交。
- 验收实际菜单、现有菜单命令、探索休息的进度与旧档升级。保留 1.15.0 作为回退版本。

## 验证记录

- `dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build --nologo` 构建通过，零警告。运行 `output/qa/v26-domain-201923` 的领域检查退出 0，验证探索休息在同一事务内累计、重复提交被拒绝、达标及奖励可跨重启保留。
- `output/qa/v26-menu-201925 dashboard-desktop` 退出 0。Windows 单屏 200% 下读取团子与托盘共用的实际菜单，核对两项已移除，保留投球和其他项目。打开小窝并完成商店、探索休息与日记检查，导出 `output/Tuanzi-1.16/右键菜单预览.png`。
- `tools/build_release.ps1` 生成 1.16.0。`tools/verify_release.ps1` 验证从 1.15.0 安装升级、启动和卸载，退出 0，保留包含既有休息计数的隔离存档、备份和设置，见 `output/qa/v1-installed-20261125-202205-620`。便携版 SHA-256 为 `360d768ffc1e7b818413b2a89b620a6fef781cead55691a39d5f51f1529d9d9c`，MSI 为 `26c454e41d97bef6b1e273a512e93d5d8d0ef9b471f263cd71db67b1ee8c724b`。根目录快捷方式回读指向 1.16.0。
- 额外的实体鼠标连点检查未完成。最后一次复测的指针移到测试点以外，触发与预期不同的点击序列。混合 DPI 和长时间驻留未测。
