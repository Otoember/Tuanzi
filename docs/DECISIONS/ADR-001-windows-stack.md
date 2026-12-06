# ADR-001 Windows 桌面栈与内容格式

- 状态：ACCEPTED，适用于本地 Windows 首版
- 决策依据：用户于 2026-11-19 委托独立完成开发与交付。具体选型由 Codex 依据实测决定。
- 关联：[Windows 首版](../tasks/P6-001-windows-release.md)、[单屏候选对照](../tasks/P1-004-godot-desktop-prototype.md)

## 决策

采用 .NET 10 LTS WinForms 和 Win32 分层窗口。.NET 8 原型验证了逐像素 Alpha 命中，首版用同一薄层，并升级到仍受支持的 LTS。养成规则与本地持久化可独立验证。以 JSON 存储版本化内容和存档数据，稳定 ID 作为引用。

## 权衡

.NET 静态空闲占用低，支持逐像素透明命中，可自包含发布。动画时序、逐帧缓存和桌面工具需要自行维护。Godot 有成熟的 2D 工具链，但本机静态候选耗用更高，Windows 默认轮廓方案的点击与裁切互相耦合。Electron、Tauri 没有同等本机实测证据，本次未引入其运行时。

## 风险与回退

Win32 外壳是 Windows 专有实现，兼容性受驱动与 DPI 场景影响。两个原型仍保存在独立目录。若更换外壳，域逻辑保持在独立 C# 文件中，存档和内容格式以版本和稳定 ID 为接口。
