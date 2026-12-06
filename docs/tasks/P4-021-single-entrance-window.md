# P4-021 入场前重复显示团子

状态为 REVIEW，本地试用版 1.18.3。复现使用 `entrance-loop` 进入与正式程序相同的 `Application.Run(context)`。未修复时观察到入场画面可见前，待机团子已经显示，随后两个窗口同时可见。此前手动泵送 Windows 消息的画面测试未走到启动时自动显示主窗口的路径。

修复将主窗口登记推迟到出场完成。先关闭入场窗口，再显示承接的待机画格。跳过出场或启动时处于睡眠或锁定位置的情况仍通过原来的主窗口显示入口。

`dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build` 退出 0。`entrance-loop` 修复前退出 1，记录 `early idle=True, simultaneous=True`。修复后 `entrance-loop` 和 `entrance-desktop` 均退出 0，证据位于 `output/qa/v32-entrance-loop-20261125-220135` 和 `output/qa/v32-entrance-desktop-20261125-220135`。本轮未复测安装升级或多屏。

`tools/build_release.ps1` 退出 0。便携版 SHA-256 为 `8f22a10a2819e9591eb05223fe72648950a547f6e46f08a1d5699452b4f032b8`，MSI 为 `a3075cedad8185e9a430f6bdbabe907a34d21661a8dfcd1c8af87a94f95cc3b1`。根目录快捷方式已回读确认指向 1.18.3。
