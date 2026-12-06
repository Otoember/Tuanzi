# 项目状态总表

更新日期为 2026-12-06。当前交付为 Windows 1.25.8 便携试用版。详细任务状态以 [任务台账](tasks/README.md) 及对应任务记录为准。近期变更见 [开发与发布经验](tuanzi-development-experience-2026-11-26.md)。

| 项目 | 状态 |
|---|---|
| 已完成工作 | 工程基线、源码对照、架构规范、Windows 双候选原型和本地首版 |
| 本次交付 | 在 GitHub 公开发布源码、美术与音频素材及 1.25.8 便携 ZIP |
| 当前任务 | [P6-002](tasks/P6-002-github-public-release.md) 处于 REVIEW，源码、素材和公开下载已核对 |
| 运行入口 | 根目录「团子桌宠」快捷方式，使用团子头像图标。[Windows 使用说明](windows-guide.md) |
| 版本 | [GitHub 便携试用版 v1.25.8](https://github.com/Otoember/Tuanzi/releases/tag/v1.25.8) |
| 验证边界 | 已解锁并通过单屏 200% 缩放实测；混合 DPI 多屏、干净系统与长时运行待验证 |

## 待办与待确认

1. 在 [P0-001](tasks/P0-001-engineering-baseline.md) 的 REVIEW 状态下保留历史验收记录。
2. 另行批准 OpenViking 项目隔离、非敏感读写探针和自动 Hook 验收；当前闭环未验证。
3. 可选 Superpowers 安装与加载验收需另行授权。
4. 多机景况、长期驻留和生产素材逐特征审核保留独立记录。
5. 认可的 TUANZI-VIS-001 参考保持原样；本地首版派生的两组运行图集见 [动作素材](../src/Tuanzi/Assets/README.md)。

以上是待办候选，不代表已创建或 READY 的独立任务。拆分时按模板登记并确认依赖。

## 风险和阻塞

本机发行结果和未覆盖环境记录在首版任务。其余技术风险见 [登记表](risks.md)。聊天绑定 ltjy，与目标 Tuanzi 不同，未验收项目记忆隔离。

## 技术栈

本地首版采用 [ADR-001 的 .NET 10 LTS 方案](DECISIONS/ADR-001-windows-stack.md)。两套原型和 [静态采样对比](tasks/P1-004-godot-desktop-prototype.md)作为历史证据保存。

## 用户追加的素材候选任务

[P2-001 左耳尖标记修订](tasks/P2-001-ear-tip-candidate.md)保留历史审核记录。该任务的 24 姿态参考有背景，首版另用透明运行图集。

## 形象认可记录（2026-11-18）

用户明确表示“这张照片很像，记录一下”。已在本地保存 TUANZI-VIS-001 v1 并登记至角色标准。仅确认视觉参考，P2-001 的逐格/技术后续工作仍 REVIEW；不修改 P0-001 的审核状态。当时的工作范围为记录形象。随后在 P0-003 中处理数据驱动规范。

## 当前源码研究任务

[P0-002 七仓库源码调研](tasks/P0-002-github-source-research.md)保留研究范围。七仓库、八个固定提交树的 110 个源码引用位置已核对。报告与首版实现各自记录。[源码研究报告](research/github-project-analysis.md)

## 数据驱动开发规范

[P0-003](tasks/P0-003-data-driven-design.md) 已交付[数据驱动开发规范](data-driven-design.md)、[配置结构](configuration-schema.md)和[存档设计](save-system-design.md)，相关验收条件和检查结果见任务记录。
