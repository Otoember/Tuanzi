# P4-018 小窝增量刷新与工作交接

状态为 REVIEW。2026-11-25。用户授权优化近期代码、整理工作情况并上传整理结果。本地试用版 1.17.1。

- 使用小窝现有页面刷新入口比较已提交的状态。`GameSession` 继续作为养成状态的写入方，界面负责保留当前草稿。日记输入框跟随小窝窗口存续，保存成功后清空。
- 检查打开小窝时的陪伴、挂机、购物、探索和成就路径，减少无关重绘并验证旧档与发行入口。无需新增玩法配置或存档版本。
- 整理一份可独立阅读的项目进度和待办快照，核对内容、范围及来源后作为 OpenViking 的 Tuanzi 项目资源导入。

## 验证和交付

- `dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build` 退出 0，无警告。随后业务验证及 `dashboard-desktop`、`market-desktop`、`care-desktop` 全部退出 0。草稿、控件复用及历史刷新的回归检查位于 `tests/Tuanzi.Checks/Desktop.cs`，本机桌面证据见 `output/qa/v28-dashboard-desktop-20261125-210203`。
- `tools/build_release.ps1` 打包退出 0。便携版 SHA-256 为 `88de13cb433a1b346e6be8dbc57eb6a67ec0f97320cd05198012ccdbf2e68902`，MSI 为 `35eaab1be0c290c3d4385c973b79becc7d0fd389ce4f9704441ba72d0f06ab7e`。`tools/verify_release.ps1` 从 1.17.0 升级退出 0，验证安装、启动、卸载和第 4 版存档、备份、设置保留。证据见 `output/qa/v1-installed-20261125-210405-389`。
- 本次导入 OpenViking 的范围为 [2026-11-25 工作交接](../tuanzi-work-status-2026-11-25.md) 单份文档，包含项目状态、架构职责、发行验证及待办。当前未注册专用 Rule 查询工具，现有项目规范用于约束数据范围。
- `ov add-resource --wait` 退出 0，语义处理和索引均已完成。资料地址为 `viking://resources/tuanzi/tuanzi-work-status-2026-11-25/tuanzi-work-status-2026-11-25.md`，已回读核对版本、改动和待验收内容。提交源文档 SHA-256 为 `74f13f5cf6d5a9368d10bdeff89c1dfb7fc537dca22d272c923a563efaec7db5`。此次导入使用了原因说明，服务在回执中另记录三次自动记忆写入。项目会话隔离与 Hook 尚未验收。
- 根目录「团子桌宠」快捷方式已回读确认指向 1.17.1，沿用原头像图标。
- 人工验收仍待试用。多屏混合 DPI、干净环境和长期驻留继续单独记录。上一版 1.17.0 发行包可以用原路径启动，兼容本版养成档。
