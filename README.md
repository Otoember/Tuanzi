# 团子桌宠 · Tuanzi

团子是一只照着朋友家的柯基做的 Windows 桌宠。它会在桌面上散步、睡觉、捡球，也可以在小窝里写日记。

## 下载试用

从 [1.25.8 便携版](https://github.com/Otoember/Tuanzi/releases/tag/v1.25.8) 下载 Windows x64 压缩包，解压后双击「团子桌宠.exe」。进度保存在本机。[使用说明](docs/windows-guide.md)

遇到问题或想建议新动作，欢迎在 [Issues](https://github.com/Otoember/Tuanzi/issues) 留言。可以附上 Windows 版本、屏幕缩放比例和复现步骤。[本版开发和测试记录](docs/tasks/P4-035-diary-switch-paint.md)

<img src="assets/reference-approved/tuanzi-visual-reference-v1.png" width="540" alt="团子的卡通角色动作参考图">

## 产品方向

已确认方向：Windows 11、高还原 2D 狗狗角色、丰富互动、自主行为、纪念陪伴。具体交互、外貌、性能预算和功能验收以 [PRD](docs/PRD.md) 及后续确认记录为准。

## 从源码构建

便携程序自带 .NET 运行时。编译需要 Windows 和 .NET 10 SDK。构建 MSI 时另需 WiX CLI。早期 [.NET](prototypes/p1-desktop/README.md) 与 [Godot](prototypes/p1-godot/README.md) 原型供对照。

在仓库根目录运行以下命令，输出位于 `output/Tuanzi`。项目协作入口见 [AGENTS.md](AGENTS.md)。

```powershell
pwsh -NoProfile -File tools/build_release.ps1 -PortableOnly
```

功能和打包验证方法见 [首版交付](docs/tasks/P6-001-windows-release.md)。

## 文档导航

| 入口 | 用途 |
|---|---|
| [PRD](docs/PRD.md) / [路线图](docs/roadmap.md) | 产品需求与开发阶段 |
| [候选架构](docs/architecture.md) / [ADR 模板](docs/DECISIONS/ADR-template.md) | 模块边界和决策依据 |
| [数据驱动规范](docs/data-driven-design.md) / [配置](docs/configuration-schema.md) / [存档](docs/save-system-design.md) | 数据所有权、内容校验与版本迁移 |
| [任务规则](docs/tasks/README.md) / [任务模板](docs/task-template.md) | 任务及证据 |
| [基线验证](docs/baseline-verification.md) | P0-001 的原始检查证据 |
| [开发闭环](docs/development-workflow.md) | 需求到验收的流程 |
| [角色标准](docs/character-bible.md) / [素材流程](docs/asset-pipeline.md) / [素材清单](docs/asset-manifest.md) | 角色还原和资产追溯 |
| [QA 计划](docs/QA-plan.md) / [风险登记](docs/risks.md) | 质量门槛与风险 |
| [OpenViking](docs/openviking.md) | 召回、隔离与数据边界 |
| [素材 Skill](.agents/skills/pet-asset-pipeline/SKILL.md) / [QA Skill](.agents/skills/desktop-pet-qa/SKILL.md) | 项目执行方法 |

## 项目记录

查看 [当前项目状态](docs/PROJECT_STATUS.md)、[候选选型对照](docs/tasks/P1-004-godot-desktop-prototype.md)和 [Windows 选型决定](docs/DECISIONS/ADR-001-windows-stack.md)。首版的动作素材与视觉验收边界见 [素材记录](src/Tuanzi/Assets/README.md)。
