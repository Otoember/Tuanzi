# 任务台账与状态规则

本目录为任务状态的唯一详细来源；PROJECT_STATUS 只同步摘要。每个任务使用 [模板](../task-template.md)，包含目标、背景、依赖、涉及文件、步骤、验收、测试、风险、回滚、证据、验收人和状态。编号格式为开发阶段 P<0-6>-<三位序号>，文件名附主题；这与 PRD 优先级不是同一个编号体系。

| 编号 | 任务 | 状态 | 依赖/下一步 |
|---|---|---|---|
| P0-001 | [工程管理基线](P0-001-engineering-baseline.md) | REVIEW | 保留历史审核记录，公开发布见 P6-002 |
| P0-002 | [七仓库源码调研](P0-002-github-source-research.md) | REVIEW | 报告与 PROPOSED 架构建议待人工审核 |
| P0-003 | [数据驱动开发规范](P0-003-data-driven-design.md) | REVIEW | 配置、存档与验收规范待人工审核 |
| P1-001 | [Windows 桌面原型](P1-001-desktop-prototype.md) | REVIEW | 四项本机桌面验证通过，待用户试用 |
| P1-002 | [团子大小档位](P1-002-pet-size-presets.md) | REVIEW | 四档缩放与拖动、穿透回归通过，待用户试用 |
| P1-003 | [桌面原型空闲占用基线](P1-003-idle-baseline.md) | REVIEW | 本机短时资源采样与桌面回归已记录，待审核 |
| P1-004 | [Godot 桌面候选原型](P1-004-godot-desktop-prototype.md) | REVIEW | 已导出并完成单屏桌面验证与两轮空闲对照，待审核 |
| P2-001 | [左耳尖标记修订](P2-001-ear-tip-candidate.md) | REVIEW | 用户追加素材任务，当前候选待复核 |
| P4-001 | [桌宠互动动画](P4-001-desktop-interactions.md) | REVIEW | 1.1.0 已发布，四项互动实测通过 |
| P4-002 | [领巾与桌面散步](P4-002-wardrobe-and-roaming.md) | REVIEW | 1.2.0 已发布，领巾、随机散步和锁定已实测 |
| P4-003 | [双向拖拽动画](P4-003-directional-drag.md) | REVIEW | 1.3.0 已发布，解锁后实体鼠标回归通过 |
| P4-004 | [临时隐藏与恢复桌宠](P4-004-tray-visibility.md) | REVIEW | 1.4.0 已发布，实际桌面与安装验证通过 |
| P4-005 | [服饰贴合与试穿](P4-005-wardrobe-fitting.md) | REVIEW | 1.5.0 本地发布，试穿及购买穿戴实测通过，观感待试用 |
| P4-006 | [动作逐帧装扮绑定](P4-006-frame-garment-rig.md) | REVIEW | 1.6.0 已发布，44 帧、四档缩放及本机桌面通过 |
| P4-007 | [动作服饰遮挡与侧颈重绘](P4-007-wardrobe-occlusion.md) | REVIEW | 1.7.0 已发布，旧版反例与新版同帧对照已保存 |
| P4-008 | [衣橱回放草案](P4-008-wardrobe-playback.md) | SUPERSEDED | 用户要求删除服饰，草案未发布 |
| P4-009 | [分区点击、待机动作与成就](P4-009-reactions-and-achievements.md) | REVIEW | 1.9.0，升级、旧档与本机交互验证 |
| P4-010 | [原画互动与连贯过渡](P4-010-authored-reaction-animations.md) | REVIEW | 本地试用 1.10.0，动作与升级已验证；观感待试用 |
| P4-011 | [左右散步与捡球步态](P4-011-smooth-stroll.md) | REVIEW | 本地试用 1.11.0，双向桌面验证及安装升级通过，观感待试用 |
| P4-012 | [丰富待机动作](P4-012-idle-gestures.md) | REVIEW | 本地试用 1.12.0，原地待机及安装升级通过，观感待试用 |
| P4-013 | [移除「陪伴」页](P4-013-remove-companion-page.md) | REVIEW | 本地试用 1.13.0，小窝四页和右键小睡实测通过 |
| P4-014 | [扩充商店商品](P4-014-expand-market.md) | REVIEW | 本地试用 1.14.0，购买、分类、喂食、追捡与升级通过 |
| P4-015 | [商店页面与商品配图](P4-015-illustrated-store.md) | REVIEW | 本地试用 1.15.0，九张配图、窗口布局与升级通过 |
| P4-016 | [精简桌宠右键菜单](P4-016-trim-pet-menu.md) | REVIEW | 本地试用 1.16.0，共用菜单与安装升级通过 |
| P4-017 | [挂机养成与长睡眠](P4-017-companionship-and-sleep.md) | REVIEW | 本地试用 1.17.0，计时、桌面、安装升级和旧档续接验证通过 |
| P4-018 | [小窝增量刷新与工作交接](P4-018-dashboard-refresh.md) | REVIEW | 本地试用 1.17.1，小窝草稿、安装升级与旧档保留验证通过 |
| P4-019 | [桌面出场动画](P4-019-entrances.md) | REVIEW | 本地试用 1.18.0，三种出场及待机衔接实测通过 |
| P4-020 | [正步抬爪与落地](P4-020-march-footfalls.md) | REVIEW | 本地试用 1.18.2，八格交替、触地时序和降速验证 |
| P4-021 | [入场前重复显示团子](P4-021-single-entrance-window.md) | REVIEW | 本地试用 1.18.3，正式 Windows 启动回归通过 |
| P4-022 | [节日礼物自动发放](P4-022-festival-gifts.md) | REVIEW | 本地试用 1.19.0，跨日、插画、玩具与安装升级通过 |
| P4-023 | [设置、兑换码和拆礼包](P4-023-settings-and-gift-codes.md) | REVIEW | 本地试用 1.20.0，兑换、确认重置、拆礼包和升级通过 |
| P4-024 | [按部位回应桌面点击](P4-024-body-reactions.md) | REVIEW | 本地试用 1.21.0，左右向点击和升级通过，动作观感待试用 |
| P4-025 | [成就展柜](P4-025-achievement-gallery.md) | REVIEW | 本地试用 1.22.0，32 张插画、旧进度补认、分类与领奖验证通过 |
| P4-026 | [外出探索场景](P4-026-illustrated-outings.md) | REVIEW | 本地试用 1.23.0，六处场景、动画和带图选项验证通过 |
| P4-027 | [小窝界面重构](P4-027-dashboard-redesign.md) | REVIEW | 本地试用 1.24.0，六页及两种窗口尺寸已在 Windows 检查 |
| P4-028 | [纸本日记与商店团子](P4-028-notebook-and-shop-portrait.md) | REVIEW | 本地试用 1.25.0，楷体输入、长草稿滚动与保存已验证 |
| P4-029 | [节日物品兑换码](P4-029-festival-redemption-codes.md) | REVIEW | 1.25.1 便携版，九个兑换码的基础检查通过 |
| P4-030 | [节日食物进食动作](P4-030-festival-food-motion.md) | REVIEW | 1.25.2 便携版，六种进食动作及背包入口的基础检查通过 |
| P4-031 | [趴在木桌上的团子](P4-031-shop-art-tuanzis-gaze.md) | REVIEW | 1.25.3 便携版，商店横幅通过基础构建与显示检查 |
| P4-032 | [节日进食动作的角色一致性](P4-032-festival-food-character.md) | REVIEW | 1.25.4 便携版，六种食物与原角色画帧通过基础检查 |
| P4-033 | [小窝页面切换性能](P4-033-dashboard-switch-speed.md) | REVIEW | 1.25.5 便携版，回访切换及小窝各页面桌面检查通过 |
| P4-034 | [恢复团子头像并发布分享包](P4-034-share-release-icon.md) | REVIEW | 1.25.6 便携版，原头像与 ZIP 解压启动检查通过 |
| P4-035 | [消除陪伴日记及小窝切页闪烁](P4-035-diary-switch-paint.md) | REVIEW | 1.25.8 便携版与分享 ZIP，全页面切页合成呈现、快捷方式与解压启动回归通过，待试用 |
| P6-001 | [Windows 首版交付](P6-001-windows-release.md) | REVIEW | 便携版、安装包及动画预览已交付，本机验证记录齐备 |
| P6-002 | [GitHub 公开发布](P6-002-github-public-release.md) | REVIEW | 公开源码、素材及 v1.25.8 下载已核对 |


## 状态与转换

| 状态 | 进入条件 | 退出条件 |
|---|---|---|
| BACKLOG | 待澄清/排期 | 范围、依赖和验收明确才能 READY |
| READY | 授权与前置就绪，有可执行计划和测试 | 实际开始进入 IN_PROGRESS |
| IN_PROGRESS | 按计划实施中 | 证据完整进入 REVIEW；遇阻进入 BLOCKED |
| REVIEW | 可供审查，验证结果和未测项已记录 | 审核通过且满足全部验收后 DONE；需修改回 IN_PROGRESS |
| SUPERSEDED | 用户改变范围并以另一任务替代 | 保留历史；替代任务单独验收 |
| BLOCKED | 明确阻塞、负责人/解除条件已记录 | 阻塞解除后返回合适状态 |
| DONE | 全部验收满足、测试证据和必需人工确认齐全 | 新需求创建新任务；发现验收失实则记录原因重新打开 |

AI 自述完成不构成 DONE 依据。人工门槛由实际审核人填写，不能代签。每次状态变化同步台账及 PROJECT_STATUS，记录日期/操作者/原因。审查发现缺陷则关联修复任务或退回实施，不能保持 DONE 掩盖失败。

## 后续候选

OpenViking 项目隔离验收和 Superpowers 安装与加载验证留待后续处理。获得范围后按模板登记。
