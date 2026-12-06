# P4-035 消除陪伴日记及小窝切页闪烁

状态为 REVIEW。用户反馈从根目录「团子桌宠」快捷方式打开应用并切换至陪伴日记时窗口仍有闪烁，要求同步排查并优化小窝全部页面的切换表现。

## 根因调查

1. **快捷方式目标滞后**：根目录 `团子桌宠.lnk` 仍指向 `output/Tuanzi-1.25.6/Tuanzi.exe`，未更新到后续测试构建。
2. **局部子视图切换 `WS_EX_COMPOSITED` 引发 DWM 重定向切换与透明重绘放大**：1.25.7 草稿仅在陪伴日记子滚动面板启用 `WS_EX_COMPOSITED`，进出陪伴日记时会动态显隐带扩展合成样式的子窗口，触发顶层窗口重定向树切换；同时日记左页使用 `Color.Transparent` 背景，导致父画布按子标签逐次重复生成位图。
3. **其余页面先隐藏后布局及缺少双缓冲**：商店、背包、外出探索、成就、设置在切换时先隐藏旧页再创建句柄与排版（高频表面采样捕获到 `gap=True` 及每次切换 2–8 次中间局部帧）；卡片与画布控件未同时开启 `AllPaintingInWmPaint` 与 `OptimizedDoubleBuffer`，切页时标题栏 `AutoSize` 标签还会触发顶部栏重排。

## 最小修复方案

| 归属 | 数据与状态 | 写入者 |
| --- | --- | --- |
| 养成 | 背包、金币、成就、探索、日记 | GameSession |
| 展示 | 常驻合成宿主、按页缓存视图、双缓冲表面与日记左页排版 | Dashboard |

- **常驻宿主合成**：在常驻且不随切页显隐的 `_pageHost`（`CompositedHost`）统一启用 `WS_EX_COMPOSITED`，各子页统一使用普通双缓冲滚动面板，消除单页显隐带来的 DWM 合成模式切换与多子句柄分步上屏撕裂。
- **后方预排版与同步交接**：所有页面切换与当前页原地重建均在旧内容保持前置可见的条件下完成句柄创建与自内向外批量布局，随后前置新视图、隐藏旧视图并调用 `RedrawWindow(RDW_UPDATENOW | RDW_ALLCHILDREN)` 同步完成整窗绘制。
- **不透明双缓冲控件**：为小窝窗体、布局容器、`HomeSurface`、`NotebookSpread`、按钮、标签及自定义插画控件补齐 `AllPaintingInWmPaint | OptimizedDoubleBuffer`；将日记左页改为不透明 `NotebookLeftPage` 自绘横线，移除 `Color.Transparent`；固定顶部标题布局并避免无变化的边距重设及首轮二次测量级联。

## 验证证据

- 构建与静态检查：`output/release-tools/dotnet10/dotnet.exe build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build` 退出码 0（0 警告、0 错误）。
- 切页绘制专项（`diary-switch-paint`）：覆盖「商店 ↔ 陪伴日记」（含后台新增日记）连续 6 轮及「外出探索 → 成就 → 设置 → 商店 → 背包 → 陪伴日记」全页面巡检，共采样 212 帧，结果为 `visibility gaps 0, unfinished notebooks 0, blank frames 0/212, multi-step transitions 0`，证据位于 `output/qa/p4-035-compact-20261126-194446-paint`。
- 切页耗时基线（`dashboard-switches`）：6 页面 36 次回访重建次数 0，陪伴日记回访含绘制耗时从 41.6 ms 降至 14.0 ms，中位耗时降至 28.5 ms，95 百分位降至 70.0 ms，证据位于 `output/qa/p4-035-20261126-194031-dashboard-switches`。
- 逻辑与真实窗口回归：`unit`、`dashboard-desktop`（含常规与最小紧凑尺寸日记/全页截图复核）、`market-desktop`、`achievements-desktop`、`outings-desktop`、`redeem-desktop` 全部退出码 0 通过。
- 便携版与快捷方式更新：`tools/build_release.ps1 -PortableOnly` 生成 `output/Tuanzi-1.25.8/Tuanzi.exe`（保留 `output/Tuanzi-1.25.6` 与 `output/Tuanzi-1.25.7` 供回退）；更新根目录 `团子桌宠.lnk` 指向 `1.25.8` 并保留 `assets/ui/tuanzi-shortcut.ico,0` 原头像引用，回读校验与隔离目录启动检查通过。
- 便携分享压缩包：按清单生成 `output/团子桌宠-1.25.8-Windows-便携版.zip`（含 `团子桌宠-1.25.8/团子桌宠.exe`、`LICENSE-DOTNET.txt`、`ThirdPartyNotices.txt`，保留旧版 ZIP 供回退），ZIP SHA-256 为 `091DD6B0F2361272DA9441FA08B66FBAE220ACF91B0F639B45EA93CCAF67C572`。解压至 `output/qa/share-1.25.8-20261126-220308/extracted` 后逐项比对三份文件 SHA-256 与发布目录完全一致，使用隔离数据目录启动检查通过。实际人眼切页观感及他人设备运行待反馈。
