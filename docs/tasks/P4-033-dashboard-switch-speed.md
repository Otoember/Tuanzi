# P4-033 小窝页面切换性能

状态为 REVIEW。旧版切页会重建整页控件。只保留控件仍有卡顿，追加计时发现成就页重新显示时，Windows 会从子控件逐层触发同步布局，耗时约 1.3 秒。1.25.5 为各页保留独立的滚动区域，并在显示时批量完成布局。

| 归属 | 数据与状态 | 写入者 |
| --- | --- | --- |
| 养成 | 背包、金币、成就、探索、日记 | GameSession |
| 展示 | 当前页、按页保留的控件、上一次呈现的状态 | Dashboard |

首次访问构建页面，再次访问按该页使用的养成数据判断是否更新。外出动画在切走后暂停，关闭小窝释放已打开的各页控件。

同一台 Windows 机器用隔离存档，在打开过的六个页面之间切换 36 次，计时包含界面重绘。

| 版本 | 中位耗时 | 95 百分位 | 重建次数 |
| --- | ---: | ---: | ---: |
| 1.25.4 | 1116.2 毫秒 | 1839.7 毫秒 | 36 |
| 1.25.5 | 54.7 毫秒 | 84.6 毫秒 | 0 |

`dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build` 零警告、零错误。`dashboard-switches` 验证回访、背包与日记在后台变化时的刷新、探索画面复用及窗口关闭。`dashboard-desktop`、`market-desktop`、`achievements-desktop`、`outings-desktop`、`redeem-desktop`、`festival-desktop` 验证各页真实窗口交互。切页夹具位于 `output/qa/dashboard-switch-final-20261126-174843`。

`tools/build_release.ps1 -PortableOnly` 发布 Windows 1.25.5。成就页首次载入在本次测试约 0.69 秒。长时驻留与不同设备的表现待试用。
