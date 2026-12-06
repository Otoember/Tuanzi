# 环境审计记录

审计日期：2026-11-17（Asia/Shanghai）。来源为本聊天第一阶段只读命令输出；第二阶段另核对空目录与 Git。后续环境变化需追加日期和实测证据，不把历史快照当成永久配置。

## 项目与工作区

目标 C:/DesktopEN/Tuanzi；第一次检查包含隐藏文件在内 0 条目，无代码、依赖、素材、文档和 Git。第二阶段写入前再次在该根目录检查，仍为 0 条目；`git rev-parse --show-toplevel` 返回非仓库，`git --version` 正常。没有已存在的分支、未提交修改或提交历史需要迁移。

原聊天工作区与项目目录不同。本阶段命令显式设定目标工作目录。聊天与 Hook 的工作区隔离未验证。

## 已确认环境快照

| 项目 | 实测版本/状态 |
|---|---|
| Windows | Windows 11 家庭版中文版 x64，10.0.26300 / Build 26300 |
| Python | 3.13.1，D:/Python/python.exe |
| Node.js / npm | v24.14.0 / 11.9.0 |
| pnpm / uv | 11.25.0 / 0.12.6 |
| Git | 2.50.0.windows.1；默认 init 分支配置为 main |
| .NET | SDK 8.0.300；检测到多个 .NET/WindowsDesktop 运行时，包括 10.0.7 |
| VS Code | 1.139.0 x64 |
| Visual Studio | 注册表含 Community 2022 17.10.0、2026 18.10.2；不代表 C++ 工作负载完整 |
| Windows SDK | 检测到 26100、22621 系列安装记录 |
| WebView2 | 检测到 Runtime 157.0.4341.46 安装记录 |
| Docker | CLI 29.0.1；守护进程未验证 |
| PATH 中 Codex CLI | 0.154.0；npm 全局 @openai/codex 同版本 |
| 诊断脚本检测 Codex | 0.169.0-alpha.11.1；与 PATH 版本不同，桌面与 CLI 须分别记录 |
| pytest / Pillow | 当前 Python 元数据为 9.0.3 / 11.2.1 |
| OpenViking | 插件 0.11.21；本机服务 0.4.19；认证/MCP/检索可用 |

## 能力分类

- 可调用：当前会话提供文件/命令、浏览器/桌面自动化、公共 Skills、OpenViking 检索；不代表已有桌宠测试。
- 安装但项目闭环未验收：OpenViking 自动 Hook；有配置及历史记录，无 Tuanzi 新会话闭环证据。
- 未安装：插件目录查询 Superpowers 的 installed=false。项目专属 Skill 在本阶段创建，未验证新会话自动发现。
- 未在当前 Python 检测到：playwright、pywinauto、openviking 包；另有 ov/openviking-server CLI，不能据 Python 包缺失认定服务未安装。
- 未在 PATH/常见路径检测到：Rust/Cargo；Godot 在 PATH 未找到，未全盘搜索便携版。
- 未暴露：专用 OpenViking Rule 检索工具。当前宿主没有确认不支持的桌宠需求，只存在未验证或未配置能力。

## 配置检查限制

CODEX_HOME=C:/CodexHome，顶层 AGENTS 当时为空。插件实际配置有启用和 Hook 信任记录。doctor 固定检查用户 .codex 而产生相反提示，已通过实际配置与脚本路径核对识别；未据误报改配置。

doctor 报凭据文件 mode 666，但 Windows ACL 检查仅显示当前用户、SYSTEM、Administrators；不能直接按 POSIX 规则认定暴露。未输出原始密钥或配置全文。服务为 localhost 不能证明模型链路完全本地。

## 复核方法与当前限制

只读复核可使用 Get-CimInstance Win32_OperatingSystem、Get-Command、各工具 --version、dotnet --list-sdks，以及 importlib.metadata 读取包版本；插件状态由插件查询与实际可用工具交叉确认。不要将 registry 安装记录替代构建验证。

目前无应用/素材/安装包，无法进行项目启动、构建、桌面、长测及安装验收。具体原型和依赖均待 P1 授权。本次新增文件和 Git 的实际结果见 [基线验证记录](baseline-verification.md)。
