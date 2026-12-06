# 团子 Godot 桌面候选原型

这个原型用于和 [.NET 原型](../p1-desktop/README.md) 对照。两个原型使用同一张站姿图，按 220 像素图像长边的标准档观察。对照结果见 [P1-004](../../docs/tasks/P1-004-godot-desktop-prototype.md)。

## 试用

在项目下打开 `output/p1-godot/release`，双击 **Tuanzi-Godot-P1.exe**。用鼠标按住团子可以拖动，轮廓外点击可到达下方窗口。团子窗口有焦点时按空格，角色会短暂变暗再恢复；按 Esc 退出。空格效果用于验证 Godot 的缓动播放。

## 重新构建

使用 [官方 Godot 4.7.2 稳定版](https://github.com/godotengine/godot-builds/releases/tag/4.7.2-stable)的 Windows x64 标准版编辑器和同版本 Windows x64 release 模板。当前本机便携编辑器在 `output/p1-godot/toolchain`，该目录的 `_sc_` 标记将编辑器数据放到本地 `editor_data`。模板路径为该目录下的 `editor_data/export_templates/4.7.2.stable/windows_release_x86_64.exe`。

从仓库根目录运行以下命令。构建会将现有角色 PNG 复制到测试项目，不需要单独维护图片副本。

```powershell
$stage = New-Item -ItemType Directory -Force output/p1-godot/project
$release = New-Item -ItemType Directory -Force output/p1-godot/release
Copy-Item -LiteralPath prototypes/p1-godot/project.godot,prototypes/p1-godot/pet.tscn,prototypes/p1-godot/pet.gd,prototypes/p1-godot/export_presets.cfg,prototypes/p1-desktop/pet.png -Destination $stage.FullName -Force
$godot = (Resolve-Path output/p1-godot/toolchain/Godot_v4.7.2-stable_win64_console.exe).Path
& $godot --headless --editor --path $stage.FullName --import
if ($LASTEXITCODE -ne 0) { throw 'Godot import failed.' }
& $godot --headless --path $stage.FullName --export-release Windows (Join-Path $release.FullName 'Tuanzi-Godot-P1.exe')
if ($LASTEXITCODE -ne 0) { throw 'Godot export failed.' }
```

引擎许可证和第三方声明随本地测试包附带。重新打包分发时保留这两份文件。[Godot LICENSE](https://github.com/godotengine/godot/blob/4.7.2-stable/LICENSE.txt) · [Godot COPYRIGHT](https://github.com/godotengine/godot/blob/4.7.2-stable/COPYRIGHT.txt)
