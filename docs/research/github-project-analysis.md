# Tuanzi：七个 GitHub 仓库源码级技术研究

- 核验日期：2026-11-18（Asia/Shanghai）。任务 P0-002，交付状态 REVIEW，等待人工审核。
- 研究对象：用户指定七个公开仓库；“公开可读”与“获准复用的开源代码”分别核验。
- 边界：只用 GitHub connector GET 阅读源码、元数据、目录树、提交、CI 与许可文件；未 clone、未把外部源码/二进制复制到 Tuanzi、未运行外部程序/测试、未安装依赖/插件、未改全局配置、未上传私人素材或写 OpenViking、未提交/推送 Git。
- 输出：本报告及 architecture.md 的待审核建议区。原架构正文保留，尚无生效选型或功能实现。

## 1. 结论与证据口径

**没有发现一个可以直接拼装成 Tuanzi 全部需求的项目。** 建议按功能边界研究和独立实现，而不是采用整套桌宠或把七套 Manager 拼在一起。

1. **首选架构参考**：OpenDesktopPet 的窗口/输入/角色包边界与真实 Windows 测试；godot-arpg-kit 的 Resource 定义/运行实例、装备转移与测试运行器；lifegame 的数据注册、显式依赖和组合根。lifegame 仅可研究设计，当前未确认代码复用许可。
2. **独立模块候选**：MIT 的 OpenDesktopPet 窗口/角色包检查、ARPG 的物品/装备/条件奖励组合、Chief Mint 的成就定义/进度/存储接口、Inventory System 的容器/堆叠。不等于批准采用；全部需要选型、许可文件保留、依赖裁剪和 PoC 验证。
3. **仅参考设计**：DesktopPet 明确 Source-Available / all rights reserved；real-time-virtual-pet README 明确保留全部权利；lifegame 未见清晰许可。当前不能移植这些仓库的代码、文档或素材。
4. **自主开发重点**：团子视觉与非对称方向资源、桌面与领域适配、好感/心情仲裁、金币与购买事务、条件/效果/幂等奖励、可配置探索/事件/节日、统一长期存档与迁移、配置强校验、Windows 交付验收。
5. **形象约束不能丢失**：团子左耳尖极小白色已获用户确认；OpenDesktopPet 实际采用整张 sprite 的 flip_h，直接照搬会交换耳朵，见该项目源码章节。

“有”表示找到对应源码路径；“局部/缺口”表示不是完整目标系统；“未发现”限于固定提交的目录树与实际阅读入口，并非证明任意分支永远不支持。README 声明只用于定位，再用代码验证。所有风险为静态分析，未复现的情况不写成已证实产品故障。文件数量/CI 绿灯不等于覆盖率或 Windows 验收。

## 2. 仓库快照与维护活跃度

以下提交来自默认分支 commits API，报告源码链接固定到这些 SHA；Inventory 的 addon 子模块另固定版本。最新 push、仓库 updated_at、默认分支提交日期分别处理，不用星数给质量打分。提交时间按上游 UTC 原样记载。

| 项目 | 分支 | 固定提交 | HEAD 提交时间 UTC | 最近提交采样 | 活跃度观察 |
|---|---|---|---|---|---|
| [kai-2001/OpenDesktopPet](https://github.com/kai-2001/OpenDesktopPet) | main | [fd145b859381](https://github.com/kai-2001/OpenDesktopPet/commit/fd145b8593812e285e32203f5fe0452d47b8825e) | 2026-11-10T14:53:01Z | 10 条，最早 2026-10-26 | 最近 10 条覆盖约半个月，桌面引擎近期迭代；成熟性仍需实机验证 |
| [yufanmo219/DesktopPet](https://github.com/yufanmo219/DesktopPet) | master | [f93416c2ed65](https://github.com/yufanmo219/DesktopPet/commit/f93416c2ed658a6f01afc5ea543272b72546e522) | 2026-10-15T02:53:45Z | 10 条，最早 2026-10-13 | 最近 10 条集中于约两天；近期变更密集不等于稳定 |
| [ClarkWain/godot-arpg-kit](https://github.com/ClarkWain/godot-arpg-kit) | master | [f904748c9874](https://github.com/ClarkWain/godot-arpg-kit/commit/f904748c9874a7201cc8c77ebb636fcd56f70297) | 2026-10-10T03:25:33Z | 10 条，最早 2026-07-21 | 最近 10 条跨 7—10 月，HEAD 为 v0.2.0 合并 |
| [yuanbw2025/lifegame](https://github.com/yuanbw2025/lifegame) | main | [d5f7874cdc45](https://github.com/yuanbw2025/lifegame/commit/d5f7874cdc45c667c8055629d81888dc1c17cce9) | 2026-07-13T12:24:43Z | 1 条，最早 2026-07-13 | 仅返回 1 条提交，单快照项目，维护连续性证据弱 |
| [lunarcloud/chief-mint-godot](https://github.com/lunarcloud/chief-mint-godot) | main | [0962b3a5617b](https://github.com/lunarcloud/chief-mint-godot/commit/0962b3a5617b3a44bddf4b951aaa20f17d47aa29) | 2026-07-25T02:18:41Z | 10 条，最早 2025-12-21 | 最近 10 条跨 2025-12 至 2026-07，非近期持续高频 |
| [expressobits/inventory-system](https://github.com/expressobits/inventory-system) | main | [f716e2c1d762](https://github.com/expressobits/inventory-system/commit/f716e2c1d762988ca37bdc92a2fdc4df29a7835c) | 2026-02-20T01:49:01Z | 10 条，最早 2025-12-23 | 最近 10 条至 2026-02，updated_at 较新不能当代码更新 |
| [i-apologise/real-time-virtual-pet](https://github.com/i-apologise/real-time-virtual-pet) | main | [b68cf79e0695](https://github.com/i-apologise/real-time-virtual-pet/commit/b68cf79e0695ebfc632a08810e1dc81049fe48ec) | 2026-07-06T10:48:16Z | 10 条，最早 2026-07-06 | 最近 10 条集中于 2026-07-06，无更晚默认分支提交 |

七者查询时均未归档。元数据与采样来源为各仓库 GitHub REST repos 与 commits?per_page=10，研究过程元数据仅作为本地审计笔记，不作为私有资料同步。

### CI 运行快照

以下为仓库 Actions API 返回的最新一条运行，可能属于不同分支/提交；仅核对远端元数据，不是本次执行结果，也没有逐项核对全部 job 日志。必须同时看 workflow 类型与 head，不只看 conclusion。

| 项目 | 最近运行/结论 | 运行 head | 与研究 HEAD 相同？ | 可推出/不能推出 |
|---|---|---|---|---|
| kai-2001/OpenDesktopPet | [Build macOS / success / 2026-08-11](https://github.com/kai-2001/OpenDesktopPet/actions/runs/31471881325) | `656a3de206d4` | 否 | 旧 Build macOS 成功，不证明当前 Windows/原生穿透回归通过 |
| yufanmo219/DesktopPet | [CI / failure / 2026-10-17](https://github.com/yufanmo219/DesktopPet/actions/runs/39063747419) | `520779e9b6ac` | 否 | 另一提交失败；不能据此断言当前默认分支失败或通过 |
| ClarkWain/godot-arpg-kit | [Tests / success / 2026-10-10](https://github.com/ClarkWain/godot-arpg-kit/actions/runs/38020509015) | `f904748c9874` | 是 | 存在对应 HEAD 的远端测试成功，仍非本次本地测试 |
| yuanbw2025/lifegame | [Validate / success / 2026-07-13](https://github.com/yuanbw2025/lifegame/actions/runs/29250699074) | `d5f7874cdc45` | 是 | 对应 HEAD Validate 成功，只覆盖其导入/self-test范围 |
| lunarcloud/chief-mint-godot | [GDScript Lint / success / 2026-07-25](https://github.com/lunarcloud/chief-mint-godot/actions/runs/30140196490) | `0962b3a5617b` | 是 | 最新为 lint 成功，不等于所有 GUT 测试成功 |
| expressobits/inventory-system | [Push Addon To Asset Lib / success / 2026-02-20](https://github.com/expressobits/inventory-system/actions/runs/22207991534) | `5d9a6f430cde` | 否 | 最新为 addon 发布成功，不等于测试或 main 构建验收 |
| i-apologise/real-time-virtual-pet | [CI / success / 2026-07-06](https://github.com/i-apologise/real-time-virtual-pet/actions/runs/28786070112) | `b68cf79e0695` | 是 | 对应 HEAD CI 成功，但源码中测试隔离/断言仍有缺口 |

## 3. 总体对比表

本表的“可借鉴代码”只指出评估位置，源码证据与许可细节见后面的逐仓库分析；本次没有采用任何外部代码。

| 项目 | 参考模块 | 架构特点 | 可借鉴代码/思路 | 存在的问题 | 许可证/当前复用级别 |
|---|---|---|---|---|---|
| OpenDesktopPet | 桌面窗口、角色包、照顾行为、QA | 窗口服务/协调器/JSON 角色包，部分大类集中状态 | desktop_window_service、native click-through、character_pack_validator、真实窗口探针 | 定制引擎/native依赖；左右镜像；平衡常量；备份不自动加载；状态类偏大 | 代码 MIT；私人角色包不含在许可内；可评估最小模块，需改造 |
| DesktopPet | WindowHost/FSM/Controller、存档保护 | 组合根、显式状态 owner、持久化边界 | 仅独立研究三分职责与 future-version 只读保护思路，不复制实现 | UI 扣 XP；catalog与角色分支仍在代码；透明不等于穿透 | Source-Available，未获书面许可不能移植 |
| godot-arpg-kit | 物品/实例、背包、装备、任务奖励、测试 | Resource 组合、实例状态、事务式装备、事件桥 | ItemData/ItemInstance、EquipmentManager 的转移思路、严格测试入口 | 背包含金币；部分奖励失败仍置已领；平衡数字和时钟/RNG仍硬编码；无统一存档迁移 | MIT；可抽取但需裁剪战斗依赖、补强不变量 |
| lifegame | 内容注册、状态分离、组合根、CSV校验 | DataRegistry/GameState/显式 setup 的轻量系统 | 仅独立实现其数据流、ID索引和验证思路 | 数值类型/范围校验有限；部分业务 ID 硬编码；单场景；schema 不符即拒绝 | 未发现 LICENSE/素材授权；仅设计参考 |
| chief-mint-godot | 成就定义、进度、Source、通知 | Resource + 可替换来源 + UI 信号 | ChiefMintDefinition/Progress/Source 结构 | name兼标识；存档携定义、无完整迁移备份；不能替代条件/奖励引擎 | MIT，第三方 GUT/OFL 另列；需稳定 ID/存档改造 |
| inventory-system | 物品定义、堆叠、容器约束、掉落 | C++ GDExtension，Resource定义与ItemStack状态分离 | ItemDefinition/ItemStack/Database 模式及容器接口 | ABI/工具链成本；JSON非强schema；RNG不可注入；不是经济/装备渲染/事件系统 | MIT，godot-cpp和素材包另核；复杂背包需求出现后再PoC |
| real-time-virtual-pet | 实时需求、离线补算、时钟和模拟分离 | autoload编排 + sim纯逻辑 + JSON状态 | 仅借鉴时间入参与离线/回拨测试维度 | 商品/库存/路由硬编码；迁移占位；备份缺口；部分恒真断言与正式存档路径 | README明确默认保留权利；仅设计参考 |

## 4. 十一类系统覆盖

单元格是源码核验结论摘要，具体入口和证据链接在第5节。局部实现不能直接替代 Tuanzi 的完整需求。

| 研究目标 | OpenDesktopPet | DesktopPet | ARPG kit | lifegame | Chief Mint | Inventory | real-time pet |
|---|---|---|---|---|---|---|---|
| 透明窗口/鼠标穿透 | 原生扩展+polygon降级 | 透明有，穿透未确认 | 未发现桌宠Shell | 不透明游戏窗口 | 非职责 | 非职责 | 普通游戏窗口 |
| 自主行为/状态机 | 加权动作、busy/sleep门控 | motion/rest FSM | 战斗状态，非宠物 | GameMode/World，非宠物 | 无 | 无 | 需求模拟/照顾状态 |
| 好感/心情 | 数值型两者，集中大类 | hearts是行动资源 | 未发现 | NPC关系，非心情 | 无 | 无 | happiness与推导mood，非独立好感 |
| 金币/奖励 | coins/工作/照顾 | XP解锁与钓鱼 | gold/掉落/任务奖励 | 成长/AP/关系/物品 | 完成信号，非发奖 | 掉落物品，非经济 | care_points/三商品 |
| 商店/背包/装备 | 专用喂食器，非通用 | 猫解锁，非通用装备 | 背包/装备强，完整商店未见 | 简单数量背包 | 无 | 容器/堆叠强，商店与服装需补 | 固定三商品库存，无装备 |
| 场景/探索 | 通用探索未见 | 界面路由/钓鱼水族箱 | 位置任务，非探索框架 | 单小镇与互动 | 演示UI | 演示场景 | 固定场景路由 |
| 随机事件调度 | 愿望：局部调度 | 通用调度未见 | 加权掉落，不是事件 | 通用调度未见 | 无 | loot抽样，非事件 | 通用调度未见 |
| 成就 | 计数/等级非通用成就 | 图鉴不等于成就 | 可参考任务组合 | 任务/章节非成就 | 专门成就插件 | 无 | 未见 |
| JSON/Resource等 | JSON角色包；玩法仍常量 | 目录对象仍代码定义 | Resource/.tres+运行实例 | CSV索引/引用校验 | Resource成就 | Resource+JSON导入导出 | GDScript集中配置/字典 |
| 存档/备份/迁移 | tmp/backup；load不读backup | staged/有效backup/future只读 | 序列化，有文件层缺口 | tmp/backup；无迁移链 | Resource直写，无迁移链 | 字典序列化，非完整存档服务 | tmp/bak；恢复/迁移缺口 |
| 自动化测试 | 逻辑+真实Windows探针 | 多平台CI与实际套件 | 严格runner+实际回归 | 单集成self-test | GUT测试与CI | addon自建assert，CI接入不明 | 15suite但有隔离/断言问题 |

## 5. 各仓库源码核验与证据

下列记录按实际读取的入口链描述，省略大段原代码。未逐行审计仓库内所有脚本、每个第三方文件或全部历史分支；这不是安全审计或运行稳定性证明。

### 5.1 桌宠与实时养成

核验日期：2026-11-18（Asia/Shanghai）。通过 GitHub connector 的 GET 元数据、固定提交、完整 recursive tree 和逐文件源码阅读进行静态分析；未 clone、未下载第三方源码到项目、未安装或运行任何仓库。下面“测试存在”不等于本机执行通过；测试脚本数不等于覆盖率。所有链接固定到 commit，而非易变化的分支。

#### 快照与活跃度

| 仓库 | 默认分支与固定 commit | HEAD 提交日期（UTC） | 观察 |
|---|---|---|---|
| kai-2001/OpenDesktopPet | main / fd145b8593812e285e32203f5fe0452d47b8825e | 2026-11-10 14:53:01 | HEAD 为 v0.13.0；最近五条还含 11-06 修复，近期持续迭代 |
| yufanmo219/DesktopPet | master / f93416c2ed658a6f01afc5ea543272b72546e522 | 2026-10-15 02:53:45 | 最近五条集中于 10-14/15；含跨平台重构及资源回归测试调整 |
| i-apologise/real-time-virtual-pet | main / b68cf79e0695ebfc632a08810e1dc81049fe48ec | 2026-07-06 10:48:16 | 最近五条集中于 07-06；截至本次快照没有更晚默认分支提交 |

活动证据：[ODP commit](https://github.com/kai-2001/OpenDesktopPet/commit/fd145b8593812e285e32203f5fe0452d47b8825e)、[DesktopPet commit](https://github.com/yufanmo219/DesktopPet/commit/f93416c2ed658a6f01afc5ea543272b72546e522)、[realpet commit](https://github.com/i-apologise/real-time-virtual-pet/commit/b68cf79e0695ebfc632a08810e1dc81049fe48ec)。仅据默认分支日期，不以最后 push 时间冒充代码更新，也不以星数断定成熟度。三个 recursive tree 均 truncated=false。

#### 1. OpenDesktopPet

##### 入口、依赖与窗口实现

[project.godot:13](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/project.godot#L13-L42) 将 scenes/app.tscn 设为启动场景，Godot 4.6、30 FPS、低处理模式、透明无边框置顶、GL compatibility。README 指定 4.6.3/兼容4.6稳定版。[scripts/main.gd:94](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/main.gd#L94-L124) 是宠物层组装入口，配置窗口服务、玩法协调器、输入控制器和角色协调器，并按角色 ID 配置状态档案。main 与 pet_visual 均超过千行，拆分服务已存在但不是完全小模块化。

[scripts/desktop_window_service.gd:93](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/desktop_window_service.gd#L93-L187) 通过 WindowsClickThrough GDExtension 做原生穿透；原生不可用时降级到 mouse_passthrough_polygon。原生路径给窗口设超大 polygon 保持完整绘制，仅切换交互，以避免 Windows polygon 同时裁切渲染。服务还统一屏幕可用区、窗口限位及隐藏/恢复。native/windows/src/windows_click_through.cpp 是 Win32 层入口；父级研究已独立检查 WS_EX_LAYERED/WS_EX_TRANSPARENT。

**依赖风险：** [docs/CUSTOM_EXPORT_TEMPLATE.md:3](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/docs/CUSTOM_EXPORT_TEMPLATE.md#L3-L11) 要求修改过的 Godot 4.6.3 export template，engine-patches/godot-4.6.3-no-focus-overlay.patch 改工具窗口/taskbar/Alt-Tab行为；[native/windows/README.md](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/native/windows/README.md) 另有 godot-cpp/GDExtension 构建，其脚本固定 godot-cpp 4.5 stable 与 LLVM-MinGW，和自定义 Godot 4.6.3 模板是两层不同版本依赖。不能当成只拷一份 .gd 即可工作，也不应未经 P1 验证先决定维护引擎 fork。

##### 行为、养成、经济与数据驱动

- [scripts/pet_gameplay_coordinator.gd:18](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_gameplay_coordinator.gd#L18-L84) 将输入/照顾/自主动作与窗口移动对接，busy/sleep 门控避免拖拽打断持久睡眠；[scripts/character_pack_profile.gd:111](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/character_pack_profile.gd#L111-L130) 按角色动作的 autonomous_weight、解锁条件和 autonomous_chance 加权抽取。适合借鉴“行为决策与窗口适配分离”，不是通用行为树。
- [scripts/pet_state.gd:16](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state.gd#L16-L79) 同一个 Node 持有饱食、水分、能量、心情、金币、经验、等级、好感和愿望；喂食、饮水、工作、日常好感和自动喂食器均在此类。[scripts/pet_state.gd:185](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state.gd#L185-L293)、[scripts/pet_state.gd:655](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state.gd#L655-L680) 能证实数值心情与每日好感，不要将其误称数据定义式 Mood 状态机。
- [scripts/pet_state.gd:613](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state.gd#L613-L645) 请求 ID 等待动画结果，[tests/gameplay_state_test.gd:157](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/tests/gameplay_state_test.gd#L157-L172) 覆盖动画失败不扣币/不奖励。很适合作为 Tuanzi 动画结算语义参考，但核心经济应以事务式命令提交后发事件，不依赖 UI 自行扣款。
- 商品能力仅看到专用自动喂食器：[scripts/pet_state.gd:462](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state.gd#L462-L480)。不是通用商店/背包/装备系统。价格、门槛、成本大量为 const；[scripts/pet_state.gd:960](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state.gd#L960-L974) 还散落需求衰减和心情数字。角色包 JSON 化不代表所有玩法已数据驱动。
- [characters/public/pet.json:1](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/characters/public/pet.json#L1-L16) 有 format_version、稳定角色 ID、动作、锚点、交互和台词。[scripts/character_pack_manager.gd:98](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/character_pack_manager.gd#L98-L186) 对包格式/必需动作/ID与图片安全做校验；[scripts/character_pack_validator.gd:19](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/character_pack_validator.gd#L19-L77) 检查路径、图集格数、帧序、帧时长与偏移结构。可借鉴版本化角色manifest与校验入口。未见事件/成就/节日的通用内容注册表。
- 愿望是带到期时间、冷却和需求权重的简易随机调度（[scripts/pet_state.gd:684](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state.gd#L684-L764)），不应直接视作可配置的多步骤随机事件引擎。场景探索、成就、节日活动：在核验树和这些运行入口未发现对应通用系统，不宣称绝对不存在。

##### 存档、测试与问题

[scripts/pet_state_repository.gd:5](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state_repository.gd#L5-L55) 保存先写 .tmp、flush、回读 JSON 验证、旧主档旋转为 .backup、rename失败恢复旧档；但 load 仅读主档，损坏返回 null。[scripts/pet_state.gd:772](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state.gd#L772-L779) 调用者也没有 backup加载补救。**有写入备份不等于自动灾难恢复。** save_version=2，但归一化只做字段合并/范围限制（[scripts/pet_state.gd:985](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state.gd#L985-L1065)），不是明确 v1→v2 的迁移链或 future-version拒写。离线规则为冻结，不是离线扣需求（[scripts/pet_state.gd:133](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_state.gd#L133-L147)）。

树含 32 个 tests/*.gd（含 helper、探针，不等于32测试用例）。[tests/run_validation.ps1:72](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/tests/run_validation.ps1#L72-L88) 隔离 AppData 和 CodexHome，检查生产存档前后指纹，既跑无头逻辑也跑真实窗口测试；[tests/run_native_click_through_test.ps1](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/tests/run_native_click_through_test.ps1) 是真实桌面穿透/输入验证入口。这是三个仓库中与 Tuanzi Windows QA 最匹配的参考；本次没有运行。

**Tuanzi 特别冲突：** [scripts/pet_visual.gd:840](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/scripts/pet_visual.gd#L840-L872) 按朝向自动 flip_h。团子左耳尖微小白色为解剖侧特征，不能把左右镜像后误移到右耳；应使用左右独立图集/方向映射，或经人工确认的非对称补偿规则。

##### 授权与复用结论

[LICENSE](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/LICENSE) 为 MIT；保留版权与许可声明后，代码可进入“候选可复用”评估，不等于无需改造。[THIRD_PARTY_NOTICES.md:3](https://github.com/kai-2001/OpenDesktopPet/blob/fd145b8593812e285e32203f5fe0452d47b8825e/THIRD_PARTY_NOTICES.md#L3-L11) 明确私人角色包不受代码 MIT授权；运行时含改过的 Godot。默认角色、字体音频等还须逐素材核验，不能从根 LICENSE 推定全部权利。优先候选为窗口服务/GDExtension的设计与验证脚本结构、角色manifest校验；不建议整项目或 pet_state 原样引入，Agent集成/Hook修改与Tuanzi当前需求无关。

#### 2. DesktopPet（yufanmo219）

##### 首要结论：这不是可自由复用的开源仓库

[LICENSE:1](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/LICENSE#L1-L15) 为 **Source-Available Notice / All rights reserved**。仅公开供查看、作品评估和审阅；明确未经书面许可禁止使用、复制、修改、合并、分发、衍生，且涵盖代码、素材、动画、音频、字体和文档。README也明确非开源。因此只能参考架构思想并独立实现，不能提取独立代码模块或美术；公开GitHub不等于开源。

##### 源码验证

- [project.godot](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/project.godot) / README 为 Godot4.7系列，README开发要求4.7.1；[src/main.gd](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/main.gd) 组装状态、screen和服务；[src/app/app_coordinator.gd:16](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/app/app_coordinator.gd#L16-L40) 通过 ScreenRouter 挂载/缓存界面并集中音乐切换策略。架构文档的“composition root / 单一状态owner / 窄平台边界”与实际源码可对应。
- [src/desktop/desktop_window_host.gd:37](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/desktop/desktop_window_host.gd#L37-L118) 创建 station/pet 两个原生透明、无边框、置顶窗口；[src/desktop/desktop_window_host.gd:194](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/desktop/desktop_window_host.gd#L194-L246) 保留/恢复主窗口。核验 host、controller、main、pet_avatar 未发现 mouse_passthrough_polygon、原生click-through实现，**不能仅凭透明就认定鼠标穿透通过**。
- [src/desktop/desktop_companion_state_machine.gd:10](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/desktop/desktop_companion_state_machine.gd#L10-L43) 将 motion 与 rest 分开，支持 dock、drag、follow反应/追逐/安定、return 与sleep；controller将输入和状态转成WindowHost及Avatar更新。速度/超时/距离为类内常量（L26-32），反应时间使用全局randf_range（L256-261），不是完全可配置/可注入RNG方案。
- [src/progression/heart_service.gd:4](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/progression/heart_service.gd#L4-L23) 是与界面独立的时间恢复策略，显式传入now_unix支持时钟回拨测试。这里的 hearts 是行动消耗/恢复资源，**不是宠物好感度或心情**。
- [src/pets/pet_catalog.gd:71](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/pets/pet_catalog.gd#L71-L82) 构造 PetDefinition目录，数据定义集中但仍写在.gd中，不是新增外部JSON即可注册。[src/pet_avatar.gd:787](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/pet_avatar.gd#L787-L804) 仍按具体宠物ID分支选择动画，新增角色仍可能改核心Avatar；架构文档也承认是待迁移方向。
- [src/store_screen.gd:361](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/store_screen.gd#L361-L380) UI脚本自行扣XP、追加owned_cat_ids再发购买信号；这是Tuanzi应避免的UI直接承担经济规则。这里货币是XP而不是独立金币。泛化背包/服装装备未发现；鱼类解锁和水族箱列表不是通用物品库存。
- [src/progression/player_progress.gd:27](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/progression/player_progress.gd#L27-L82) 保留未知字段、归一化数值和唯一ID列表；[src/profile/player_profile_store.gd:22](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/profile/player_profile_store.gd#L22-L78) 保留全档案快照，仅修改自己拥有的pet_pool/active_pet_id/owned_cat_ids，值得借鉴单一状态owner及持久化边界。
- [src/persistence/save_game_repository.gd:60](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/persistence/save_game_repository.gd#L60-L152) 主档损坏可从有效.bak修复，staged写入回读、只备份有效主档；L155-178标识未来存档版本。[src/main.gd:781](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/src/main.gd#L781-L831) 的实际调用者接到FUTURE_VERSION后进入只读保护，避免只在repository返回标记但其他调用者继续写入。旧档迁移在 main L817以后仍与应用组装耦合，应自行设计独立Migrator而非仿造大main。
- 场景是 HOME/FISHING/AQUARIUM/STORE等界面导航，不是Tuanzi可配置探索地图。完整心情、好感、随机事件、成就、节日调度：当前核验入口未发现，不能把图鉴收集自动等同成就系统。

##### 测试和限制

完整树含42个tests/*.gd；[tools/run_tests.py](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/tools/run_tests.py) 统一runner、Godot导入、独立子进程和临时日志（不能由此推定所有用户数据隔离）；[tests/save_game_repository_test.gd](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/tests/save_game_repository_test.gd) 使用注入的 OS 临时目录路径，测试存档损坏、有效备份恢复和未来版本只读保护。[.github/workflows/ci.yml:20](https://github.com/yufanmo219/DesktopPet/blob/f93416c2ed658a6f01afc5ea543272b72546e522/.github/workflows/ci.yml#L20-L79) 在macOS/Windows矩阵上下载固定Godot版本、检查LFS及大文件，再跑tests。仅验证配置/代码存在，未执行或读取本次对应运行日志，不能声称当前CI绿灯或百分比覆盖率。

**适用级别：只参考设计思想。** 可独立采用“WindowHost/行为FSM/Controller分工”“领域心跳时钟入参”“未来存档只读保护”的需求与思路；不可直接复制它的实现、文档模板或资源。

#### 3. real-time-virtual-pet

##### 范围、依赖与核心流

[project.godot:9](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/project.godot#L9-L28) 启动 scenes/main.tscn，autoload TimeService/EventBus/SaveManager/PetController/SceneRouter/NotificationPort/AudioService，普通1280×720游戏窗口、Forward Plus。README称Godot4.3+、tested4.7；CI固定4.3.0。核验配置及全树无桌面透明/原生穿透模块，不能用其作为桌宠Shell组件。

[src/autoload/pet_controller.gd:98](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/autoload/pet_controller.gd#L98-L149) boot/load→catchup→周期tick/autosave；[src/sim/needs_simulator.gd:7](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/sim/needs_simulator.gd#L7-L88) 使用显式now、last_sim/max_seen、防时间倒退/历史峰值之前推进、最多7日离线补算和分块积分；[src/sim/needs_simulator.gd:105](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/sim/needs_simulator.gd#L105-L157) 根据species和睡眠修正需求衰减/能量恢复。适合借鉴“纯模拟与时钟适配分离”；其离线持续衰减、死亡/墓地规则与团子的纪念陪伴定位可能冲突，**必须自主确认产品策略，不能默认移植死亡机制**。

##### 数据与玩法覆盖

- [src/sim/mood_state_machine.gd:17](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/sim/mood_state_machine.gd#L17-L41) 依据life_state和需求依次返回情绪，first-match优先；各阈值内联硬编码。不是Resource定义式、带持续时间/覆盖优先级的数据驱动状态机。
- [src/sim/sim_config.gd:3](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/sim/sim_config.gd#L3-L73) 集中平衡参数，但注释直说“tunable in code only”；SpeciesCatalog以.gd字典定义三物种，不是外部JSON或Resource加载。值得采用集中参数的原则，格式应按Tuanzi选型决定。
- [src/autoload/pet_controller.gd:228](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/autoload/pet_controller.gd#L228-L263) 集中照顾奖励和购买；三个商品ID/价格/描述在函数内，chew_toy还有专用分支。[src/sim/player_profile.gd:9](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/sim/player_profile.gd#L9-L12) 库存仅固定三个项目，from_save_dict只重建这些key（L43-55），新增项可能在重载时丢失。不能直接满足“新增商品仅加配置”。
- [src/sim/player_profile.gd:65](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/sim/player_profile.gd#L65-L88) 扣费/增减库存API没有完整负cost/负数量边界：try_spend负cost会增加余额，consume_item负数量会增加库存。当前购买目录是固定正价，属于将模块独立复用时需补的边界，并非已证明UI可直接利用。
- [src/autoload/scene_router.gd:7](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/autoload/scene_router.gd#L7-L15) 固定场景ID到资源路径，go()验证路径后change_scene_to_file，take_spawn处理出生点。场景有habitat/town/park/store/graveyard，不是通用可配置探索/事件池。随机事件、节日、成就、服装槽位与装备系统：核验范围内未发现。
- Happiness是需求/情绪输入，未见与其独立的长期好感度。care_points是轻量奖励货币，可参考经济闭环思路，不应将其当作完整金币经济平衡。

##### 存档：有备份与版本号，缺完善迁移

[src/autoload/save_manager.gd:47](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/autoload/save_manager.gd#L47-L60) 主档JSON损坏时尝试bak，但开头has_save仅检查主档存在；因此主档丢失而bak存在时直接NO_SAVE，备份不救场。[src/autoload/save_manager.gd:63](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/autoload/save_manager.gd#L63-L99) tmp→flush→复制旧主档到bak→删除主档→rename，失败再复制；删除与rename之间不是不中断原子替换，备份写入也未验证旧主档有效，不能照搬为强健持久化。

[src/autoload/save_manager.gd:102](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/src/autoload/save_manager.gd#L102-L118) migrate注释标scaffold，旧版主要改版本号返回，没有逐版本迁移；未来版本同样返回而非拒写。content_hash是默认字段但读取函数不核验（L121-130），不能据字段存在称完整性校验。

##### 测试、授权与复用

树含16个tests/*.gd，[tests/run_tests.gd:5](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/tests/run_tests.gd#L5-L21) 列15个suite（其自身为第16个），覆盖catchup、睡眠、照顾、存档、场景加载等。[.github/workflows/ci.yml:74](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/.github/workflows/ci.yml#L74-L95) CI安装Godot4.3.0；import和短启动命令有 || true，不作为强制失败门槛，最终unit runner仍需退出0。[tests/test_save_manager.gd:29](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/tests/test_save_manager.gd#L29-L35) 使用真实user路径测试，没有注入临时save路径；Tuanzi不能直接运行它接触用户正式档案。[tools/playtest_all_flows.gd:400](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/tools/playtest_all_flows.gd#L400-L400) 某条断言含 or true 恒通过，说明有大量playtest脚本也不能假设覆盖有效。

完整树未发现根LICENSE；[README.md:377](https://github.com/i-apologise/real-time-virtual-pet/blob/b68cf79e0695ebfc632a08810e1dc81049fe48ec/README.md#L377-L379) 明确license TBD、source/assets默认all rights reserved。**当前仅参考设计，不可直接复用源码或素材**，需另获许可。概念图/像素sprite/音频没有因为公开托管而取得使用权。

### 5.2 ARPG 与数据注册

核验日：2026-11-18。方法：GitHub connector 读取默认分支元数据、固定提交的完整 recursive tree、README/架构文档和下列实际源码；未 clone、安装、运行或移植。以下问题均为静态接口/设计风险，未在 Tuanzi 或原项目本地复现。GitHub CI 成功与本地验收分开记录。

#### ClarkWain/godot-arpg-kit

固定提交：`f904748c9874a7201cc8c77ebb636fcd56f70297`，master，提交时间 2026-10-10T03:25:33Z（距核验约39天）；提交消息对应 v0.2.0，未归档。版本入口 [project.godot L11-L22](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/project.godot#L11-L22) 是 Godot 4.5 / Mobile renderer，CombatEventBus 与 QuestEventBus 为 autoload。不是桌宠框架，也不是可直接接入所有养成系统的游戏成品。

##### 源码入口与依赖

| 系统 | 入口与实际结构 | 判断 |
|---|---|---|
| 数据定义/实例 | [ItemData L27-L63](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/items/item_data.gd#L27-L63) 是 Resource；[ItemInstance L229-L300](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/items/item_instance.gd#L229-L300) 保存 item_id、instance_id、数量、耐久、词缀、custom_data，经外部 item_database 解码 | 可借鉴定义与运行实例分离及稳定 ID；不是 JSON 全表照搬进存档 |
| 实际数据资产 | [iron_sword.tres L1-L25](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/data/items/weapons/iron_sword.tres#L1-L25) 引 WeaponData、StatModifier，资源记录 ID、价值、重量和属性 | Resource 数据驱动有实际文件，不只是 README 宣称 |
| 背包 | [InventoryManager L20-L47](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/inventory/inventory_manager.gd#L20-L47) 导出容量/重量/自动堆叠，内部 slots 与 gold；L62-L117 入包；L636-L670 先校验再整体恢复 | 可抽取候选，但金币混在背包与 Tuanzi 独立 Economy 边界不同 |
| 装备事务 | [EquipmentManager L54-L210](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/equipment/equipment_manager.gd#L54-L210) 依赖 InventoryManager、StatsComponent；转移防重入、失败归还原格、提交后通知；L458-L500 恢复时重建派生属性，不重放玩法事件 | 借鉴事务与派生状态重建，不能整包照搬战斗装备体系 |
| 任务/成就方向 | [TaskData L1-L75](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/quest/task_data.gd#L1-L75) 组合条件、目标、奖励、冷却、重复、前置互斥；[TaskManager L149-L234](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/quest/task_manager.gd#L149-L234) 进度/领取；[TaskObjective](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/quest/objectives/task_objective.gd) duplicate 后初始化运行目标 | 可参考统一 Condition/Objective/Reward，不把category=成就误认作完整成就系统 |
| 事件耦合 | [QuestEventBus L85-L123](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/quest/quest_event_bus.gd#L85-L123) 查询 TaskManager；后续将击杀/拾取/装备/位置/自定义事件桥接到任务 | Tuanzi 可参考显式业务事件，但不能以该总线直接替代随机事件调度器 |
| 状态机 | [CombatState L6-L69](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/combat/combat_state.gd#L6-L69) 规定战斗状态及可中断转换 | 仅是战斗状态验证，不是宠物需求/情绪/自主动作仲裁 |
| 随机掉落 | [LootTable L16-L96](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/loot/loot_table.gd#L16-L96) 导出模式/条目/数量/金币区间；L236-L274 用全局 RNG 加权选择 | 可参考权重表，仍需注入 RNG、冷却/每日上限/节日资格等调度逻辑 |

##### 不应直接照搬的风险

- [金币接口 L597-L608](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/inventory/inventory_manager.gd#L597-L608) 自身没有拒绝负 amount；这说明组件边界缺少不变量保护，不证明上游实际能触发负余额或刷币。Tuanzi 应对余额非负、金额正整数、一次性来源/消费去重作独立测试。
- [领取奖励 L205-L234](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/quest/task_manager.gd#L205-L234) 单个 grant 失败只 warning，流程仍置 CLAIMED；静态上存在部分成功/失败后丢失补领机会的风险，是否能在产品触发取决于上游与具体奖励实现，未复现。Tuanzi 需统一事务、幂等领取及错误返回。
- [ItemData L67-L94](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/items/item_data.gd#L67-L94) 稀有度中文/颜色和售价50%固化在资源脚本；[ItemInstance L315-L347](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/items/item_instance.gd#L315-L347) 词缀数值区间/30%概率固定，不能视为平衡参数全部已配置化。
- [TaskInstance L85-L90、L135、L165](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/scripts/quest/task_instance.gd#L85-L90) 直接读系统时钟；LootTable 直接全局 randf/randi，Tuanzi 需要时钟/RNG注入而非只靠全局seed。
- ItemInstance/Inventory/Equipment/TaskManager 提供字典序列化和恢复；在目录与所读源码中未发现统一的文件存档、自动备份、save schema 迁移服务。`docs/migration-v0.2.0.md` 是库API升级指南，不等于存档版本迁移。
- 背包与装备需要双向引用，已有防错机制但仍是组件依赖；TaskManager单例、autoload总线及全局class_name与其他库组合时须检查重名和初始化顺序。战斗伤害、掉落碰撞、属性体系与桌宠业务并不等价。

##### 测试、活跃度及授权

存在实际回归测试：[tests/items/test_equipment_runtime.gd L13-L56](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/tests/items/test_equipment_runtime.gd#L13-L56) 覆盖满包卸装、失败归还、重入、共享模板隔离、耐久、损坏存档及重复恢复；[tests/quest/test_task_manager.gd L423-L502](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/tests/quest/test_task_manager.gd#L423-L502) 覆盖恢复替换/损坏保护/快照隔离。

[tools/run_tests.py L29-L51、L84-L111](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/tools/run_tests.py#L29-L51) 实际检查非空结果、套件名、统计一致、进程退出、意外错误/泄漏，存本次日志/JSON；另有Python测试验证测试运行器失败路径。[CI L20-L58](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/.github/workflows/tests.yml#L20-L58) 为 Godot 4.5/4.6.3 矩阵、官方二进制校验及结果上传。固定HEAD对应 [GitHub运行38020509015](https://github.com/ClarkWain/godot-arpg-kit/actions/runs/38020509015) 查询时为 completed/success（2026-10-10）；这是远端记录，不是本次本地运行，也不证明桌面透明、多屏或安装测试。

[源码LICENSE](https://github.com/ClarkWain/godot-arpg-kit/blob/f904748c9874a7201cc8c77ebb636fcd56f70297/LICENSE) 确认为 MIT，copyright 2026 eiehihi。复用需保留许可和版权。全树仅发现这份通用许可，未发现独立第三方素材清单/授权归属；不要把代码MIT自动当作所有外来示例素材来源已核清。README含无LICENSE也视MIT的句子不能作为通用法律判断，本仓库因实际LICENSE存在而可核对。

结论：优先参考 Resource/运行实例分离、装备转移事务、任务组合与严格测试入口；在 Godot 版本选定、依赖裁剪、类名审核及不变量补强后，MIT代码是需改造的模块候选，当前不批准直接采用整包。

#### yuanbw2025/lifegame

固定提交：`d5f7874cdc45c667c8055629d81888dc1c17cce9`，main，提交时间 2026-07-13T12:24:43Z（距核验约128天）；未归档。[project.godot L5-L29](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/project.godot#L5-L29) 声明 Godot 4.7 / GL Compatibility、640×360逻辑画布及opaque背景，README将其定位为现实行动成长RPG，不是桌宠。

##### 源码入口与依赖

- [src/game.gd L8-L69](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/game.gd#L8-L69) 是composition root：建立DataRegistry/GameState/EventBus/SaveSystem，再显式setup各RefCounted系统，UI/World发意图、系统改状态。依赖方向可作为Tuanzi的设计参考。
- [DataRegistry L4-L39、L50-L104](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/core/data_registry.gd#L4-L39) 集中表路径、必填字段、ID索引、资源缓存；后段读取CSV，保留行号，再校验非空、重复、资源路径与跨表引用。表字段均先以字符串加载，未见完整数值范围/所有字段类型校验；REQUIRED_COLUMNS也未覆盖每一张表。get_row返回原字典而非不可变副本，静态定义不可变目前依赖调用纪律。
- [GameState L4-L25、L55-L107](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/core/game_state.gd#L55-L107) 保存运行状态、ID集合/进度，不复制商品定义；reset从characters/domains读取部分初值。schema_version不是1则拒绝，没有vN到vN+1迁移链；存档字段的合法范围和嵌套类型检查有限。
- [RelationshipSystem L13-L33](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/systems/relationship_system.gd#L13-L33) 将关系变化限定0..100并发信号，但等级阈值和中文阶段名写在脚本。是NPC关系，不是宠物心情仲裁。
- [RewardSystem L19-L41](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/systems/reward_system.gd#L19-L41) 按reward_id读CSV，调用Inventory/Relationship并改变成长/AP；没有独立金币经济。仍有100/9上限和现实奖励证据阈值硬编码。
- [InventorySystem L15-L23](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/systems/inventory_system.gd#L15-L23) 是 item_id→数量，读max_stack裁剪；返回true不报告截断量。RewardSystem忽略add_item返回值，静态存在溢出奖励静默丢失风险，未实际复现。没有通用服装装备/购买事务。
- [QuestSystem L48-L73](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/systems/quest_system.gd#L48-L73) 按表中有序步骤推进，完成授奖并发事件；章节通过 required_quest_ids 判断。可以参考稳定ID和条件门槛，不等于随机事件/成就调度器。
- [WorldController L6-L14、L49-L72](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/world/world_controller.gd#L6-L14) 实际为单个小镇移动/接近互动，速度、世界边界、阻挡矩形写死；没有可配置多场景注册器。文档的未来扩展不能算已实现。

##### 硬编码、存档及测试

[Game L130-L188](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/game.gd#L130-L188) 特判interactable_portal、quest_friend并match固定action_type；[BattleSystem L31-L62](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/systems/battle_system.gd#L31-L62) 特判action_steady/action_skill。Data-driven在常规内容增量方面成立，但不能声称全部新内容只加表即可，新增行为类型仍需代码。Tuanzi应把可调阈值、策略handler和实例状态分别管理。

[SaveSystem L13-L38](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/core/save_system.gd#L13-L38) 确实使用tmp写、复制旧档backup、rename替换，以及主档失败读backup；copy_absolute返回值没有检查，掉电耐久性/跨平台rename行为没有在本次验证，不能将“原子”当已证明。has_save仅检查主文件。GameState目前版本不符直接拒绝，文档也把迁移列为未来工作。

[Game L301-L347](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/src/game.gd#L301-L347) 有实际headless self-test，断言数据加载、任务链、奖励、背包、战斗、序列化往返、行动边界；依赖固定7个NPC/4任务等样例数量。测试直接自行写JSON后调用apply_dictionary，没有调用SaveSystem.save/load_into验证备份恢复；未见故障注入、迁移或独立单元测试套件。[tools/validate.sh](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/tools/validate.sh) 默认Mac Godot绝对路径，但可用GODOT_BIN覆盖；[CI L9-L20](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/.github/workflows/validate.yml#L9-L20) 请求Godot4.7.0并import+self-test。[HEAD运行29250699074](https://github.com/yuanbw2025/lifegame/actions/runs/29250699074) 查询时为completed/success（2026-07-13）。未在本地运行，不等于Windows/DPI/桌面层验收。

##### 授权与复用

固定提交完整recursive tree未发现LICENSE/COPYING或第三方授权清单，GitHub许可元数据为null。[README](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/README.md)、[ART_BIBLE](https://github.com/yuanbw2025/lifegame/blob/d5f7874cdc45c667c8055629d81888dc1c17cce9/docs/ART_BIBLE.md) 有美术流程与避免复制既有游戏的说明，但没有清晰代码/图片/音频再分发授权。因此当前仅设计参考；不要把公开可读当授权可移植，代码与素材均需作者许可后重新核验。技术上Godot4.7声明也不能无验证混用arpg4.5/4.6.3组件。

结论：最值得参考的是 CSV→验证/注册表→运行状态→窄系统→组合根→表现层 的组织方式，稳定ID、奖励配置和存档主备回退思路；Tuanzi需自主实现合法授权代码、集中Balance、严格Schema、状态不变量、幂等奖励与真实迁移链。

### 5.3 成就与库存

研究日期：2026-11-18；方式：GitHub connector 远程读取固定提交和 recursive tree，未 clone、未安装、未运行第三方程序，未复制第三方源码进 Tuanzi。下述缺陷均为静态发现或风险判断，未冒充运行复现。

#### 1. lunarcloud/chief-mint-godot

固定默认分支提交：`0962b3a5617b3a44bddf4b951aaa20f17d47aa29`（main，2026-07-25，提交标题 fix first save bug）。[固定提交](https://github.com/lunarcloud/chief-mint-godot/commit/0962b3a5617b3a44bddf4b951aaa20f17d47aa29)。recursive tree 未截断。其定位是成就插件，不是桌宠或金币商店框架。

##### 源码入口、结构与依赖

- [project.godot L11-L30](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/project.godot#L11-L30)：配置 Godot 4.7、自动加载 ChiefMint 单例、本地定义/存档路径和编辑器插件。根 README 声明 4.7+；插件内 README 仅泛称 Godot 4，不能用较宽泛说明忽略实际项目版本。
- [chief_mint_singleton.gd L13-L65](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/addons/chief_mint/chief_mint_singleton.gd#L13-L65)：单例读取 ProjectSettings 选择 File/Steam/Other source，通过 Source 接口加载状态，用信号向 UI 通知。业务调用 increment_progress/set_progress，资源与通知 UI 分离。
- [chief_mint_definition.gd L1-L21](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/addons/chief_mint/resources/chief_mint_definition.gd#L1-L21)：Resource 定义成就名、描述、Image 图标、进度目标、显示方式和稀有度。不是通用条件表达式或奖励配置；没有独立 id/name_key。
- [chief_mint_progress.gd L1-L22](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/addons/chief_mint/resources/chief_mint_progress.gd#L1-L22)：运行进度 current/maximum 与 definition 分离，完成判断为达到上限。
- [chief_mint_source.gd](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/addons/chief_mint/sources/chief_mint_source.gd)：清晰的存储适配接口，File 和 Steam 实现可替换。适合借鉴接口，不应把插件单例变成 Tuanzi 的全局游戏管理器。

依赖链：游戏行为（外部自行判断）→ ChiefMintSingleton → ChiefMintSource → File Resource 存档或 GodotSteam；progress_changed → 通知 UI。插件没有自动把“探索/互动次数”等领域事件翻译成条件/金币奖励的完整规则引擎，需要 Tuanzi 自建映射和幂等奖励发放。

##### 存档与风险

[chief_mint_source_file.gd L33-L78](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/addons/chief_mint/sources/chief_mint_source_file.gd#L33-L78) 表明：首次无档从定义创建存档；已有档直接 ResourceLoader load；写入直接 ResourceSaver.save。所读实现没有临时文件替换、轮转备份、schemaVersion 或迁移链。保存内容组合 definition 与 progress，并非纯 ID+状态 DTO，静态定义被带入保存资源。旧存档加载时未将新增定义合并进去，因此不能直接用作 Tuanzi 长期兼容存档系统。

[同文件 L81-L100、L136-L147](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/addons/chief_mint/sources/chief_mint_source_file.gd#L81-L147)：通过 definition.name 字符串检索。改显示名称可能影响调用；本地 set_progress 不作与 Steam 同等的 clamp，且增量写入调用 _save 后不向上层传播失败。Tuanzi 应区分稳定 achievement_id 与文本键，并统一计数范围和写入错误语义。定义数量上限的 @export_range(1,255) 也不是 Tuanzi 已批准的成就上限。

[Steam source L8-L29](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/addons/chief_mint/sources/chief_mint_source_steam.gd#L8-L29) 明确说明需要 GodotSteam 的引擎单例和初始化顺序，且未在真实 Steamworks 应用测试。该适配器不能作为已验证可用平台组件；Tuanzi 当前也无 Steam 需求。

##### 测试与授权

- recursive tree 有 9 个 `test/test_chief_mint_*.gd`；实际阅读 [test_chief_mint_source_file.gd](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/test/test_chief_mint_source_file.gd#L75-L244)，包含初始化、计数、保存文件、完成条件、全部完成及信号只触发一次等测试。不是只有 README 的测试承诺。
- [.github/workflows/test.yml L20-L62](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/.github/workflows/test.yml#L20-L62) 用 Godot 4.7.1、GUT headless 执行并检查退出码；另有 lint/build 工作流。存在工作流不等于本次实跑通过，也无覆盖率数字或 Windows 桌面验证证据。
- [根 LICENSE](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/LICENSE) 和 [插件 LICENSE](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/addons/chief_mint/LICENSE) 均 MIT，Sam Sarette 2023。复用代码应保留原版权和许可证。
- 第三方 GUT 有[独立 MIT](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/addons/gut/LICENSE.md)，其字体目录含 [SIL OFL](https://github.com/lunarcloud/chief-mint-godot/blob/0962b3a5617b3a44bddf4b951aaa20f17d47aa29/addons/gut/fonts/OFL.txt)。不能将整个仓库附件都简单记作 MIT；不建议带测试字体和示例图进 Tuanzi。未找到自绘示例图逐文件来源声明，不直接采用图标。

结论：需要改造的成就插件候选，优先借鉴 Definition/Progress/Source/UI 解耦；仅在 Godot 版本兼容实测后考虑代码复用。Tuanzi 的事件条件、奖励幂等、节日周期和长期存档应自主实现。

#### 2. expressobits/inventory-system

固定 main 提交 `f716e2c1d762988ca37bdc92a2fdc4df29a7835c`，2026-02-20，标题 Update module；[固定提交](https://github.com/expressobits/inventory-system/commit/f716e2c1d762988ca37bdc92a2fdc4df29a7835c)。版本文件标 2.13.0 dev；仓库 updated_at 比 pushed_at 新不代表代码近期修改。recursive tree 未截断。

##### 入口、引擎和分支

[README](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/README.md) 区分 main C++ 源码、addon 编译版+演示和 csharp 转换；不能将它们当成同一套已兼容 API。[.gitmodules](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/.gitmodules) 声明 godot-cpp 与指向本仓库的 inventory-system 子模块，固定树分别为 `da26c1732ee8656ef9ccad587cbdd55acf8637c8` 和 `5d9a6f430cdee01f39c4c37d0c78a24c181411c0`。后者内容就是 addon/demo 分发树，必须进一步读它才知道测试和演示。

[CMakeLists.txt L1-L28](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/CMakeLists.txt#L1-L28) 需要 CMake 3.27、C++17 和 godot-cpp，构建共享库。固定 addon 的 [inventory_system.gdextension L1-L31](https://github.com/expressobits/inventory-system/blob/5d9a6f430cdee01f39c4c37d0c78a24c181411c0/addons/inventory-system/bin/inventory_system.gdextension#L1-L31) 声明 compatibility_minimum=4.1 并分别列平台/架构动态库；其 [project.godot L15-L20](https://github.com/expressobits/inventory-system/blob/5d9a6f430cdee01f39c4c37d0c78a24c181411c0/project.godot#L15-L20) 已为 4.6，而 main 的 [导出工作流 L7-L17](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/.github/workflows/godot-ci.yml#L7-L17) 用 4.5.1。最低声明、演示项目版本和 CI 版本不一致是验证风险，不是已证明不兼容；需固定引擎与对应二进制逐平台实测。

##### 数据结构和模块依赖

- [ItemDefinition.h L11-L59](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/src/base/item_definition.h#L11-L59)：Resource 静态定义包含独立 id、显示 name、stack/weight/size、icon、类别及 properties/dynamic_properties；新增同类商品不必增加名字判断分支。未内建 Tuanzi 的价格、解锁条件、装备挂点、狗狗动画变体，需要独立领域 schema。
- [ItemStack.cpp L56-L84](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/src/base/item_stack.cpp#L56-L84)：运行实例序列化为 item_id、amount、可选 properties，静态定义与实例状态分离。这是比存完整商品定义更适合长期存档的模式。
- [Inventory.h](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/src/core/inventory.h#L10-L94)：Inventory 依赖 NodeInventories/InventoryDatabase、ItemStack 和约束类，提供增删、堆叠、转移、序列化；GridInventory、Hotbar、CraftStation、LootGenerator 是扩展，UI 不在 core Inventory 内。
- [Inventory.cpp L199-L210](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/src/core/inventory.cpp#L199-L210) 拒绝负数量；[L434-L440](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/src/core/inventory.cpp#L434-L440) 转移要求相同数据库；购买事务不能仅靠调用一次 add 假定全部成功，需上层处理容量、扣款、回滚。
- [ResourceIDEditor.cpp L131-L159](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/src/editor/resource_id_editor.cpp#L131-L159) 确有编辑器级 ID 存在/重复检查，但不等于外部 JSON 全量校验。

依赖链：UI/领域服务 → Inventory 操作 → Database 查 ItemDefinition + Constraints → ItemStack 变更/信号；LootGenerator → Database Loot → 随机 ItemStack → Inventory。插件提供物品容器和掉落，不提供完整金币经济/商店/宠物服装渲染系统；装备应以额外领域服务验证槽位、遮挡层、锚点和动作兼容，不能把物品类别直接等同服装动画适配。

##### 数据驱动、随机和存档风险

[InventoryDatabase.cpp L324-L393](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/src/base/inventory_database.cpp#L324-L393) 支持定义与资源路径字典化；[L610-L649](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/src/base/inventory_database.cpp#L610-L649) 含 items、categories、recipes、craft types、loots，并为旧 loot_tables 键做兼容。这个单字段回退不能当作完整存档版本迁移。

[JSON import/export L760-L795](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/src/base/inventory_database.cpp#L760-L795) 直接 JSON::parse_string 后 deserialize；缺少必要字段的定义多为静默保留默认值；未见统一 schema、跨引用全检、schemaVersion、备份和原子写盘。`import_json_file` 在成功打开文件后返回 OK，不提供严格 schema 结果。Tuanzi 必须用配置校验层包住它。

[LootGenerator.cpp L60-L120](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/src/core/loot_generator.cpp#L60-L120) 用配置 loot id、数量范围、属性范围生成物品；但函数内部创建 RNG 并 randomize，不能从接口直接注入固定随机源。掉落抽样不是有场景/冷却/节日/优先级的随机事件调度器。Tuanzi 应自行提供统一时钟、可注入 RNG、事件条件和幂等发奖。

硬编码评估：Inventory 默认容量 16 是导出属性默认值，不是硬编码每个商品的业务逻辑；测试中的 wood 字符串属于夹具，不能算产品内容硬编码。更关键的不足是缺少领域 schema 与强校验，而不是没有把每个技术常量变配置。

##### 自动测试和许可证

主树 `src/tests.h` 实际只有 godot-cpp 模板 include，并非断言测试。但固定 addon 子模块含[自建测试套件](https://github.com/expressobits/inventory-system/blob/5d9a6f430cdee01f39c4c37d0c78a24c181411c0/addons/inventory-system-demos/tests/test_suite.gd#L1-L51)、[inventory_tests.gd](https://github.com/expressobits/inventory-system/blob/5d9a6f430cdee01f39c4c37d0c78a24c181411c0/addons/inventory-system-demos/tests/inventory_tests.gd#L7-L65) 以及 grid/quad_tree 测试。实际阅读 inventory tests 的注册和断言，覆盖增删、转移、序列化及信号。runner 逐个调用方法，没找到的测试只打印 Warning；主树读取的 CI 为编译/导出，未见该套件自动运行步骤。不能称“无测试”，也不能称“完整 CI 回归已通过”，本次未实跑。

[根 LICENSE](https://github.com/expressobits/inventory-system/blob/f716e2c1d762988ca37bdc92a2fdc4df29a7835c/LICENSE) 为 Expresso Bits 2023 MIT；README 说明 grid/UI 借鉴 Gloot，复用时保留上游通知、核查所选分发文件。源码含 Godot 版权 MIT 头，godot-cpp 是独立依赖，不应丢弃其通知。

素材授权不是仅根据 README 推断：已实际读取固定 addon 的四份 Kenney 包 License.txt（food-kit、input-prompts-pixel-16、rpgaudio、survival-kit-1.1），均声明 CC0。示例：[Food Kit 授权](https://github.com/expressobits/inventory-system/blob/5d9a6f430cdee01f39c4c37d0c78a24c181411c0/addons/inventory-system-demos/assets/kenney_food-kit/License.txt)。这只覆盖对应包，不能泛化为任意新资源；团子角色不应直接用示例模型替代。

结论：若最终选择 Godot，库存/堆叠/类别/容器约束可作为组件 PoC 候选，但 C++ 动态库与编辑器成本对小型桌宠偏重。先参考 ItemDefinition/ItemStack/Database 模式，自主实现最小背包和装备领域层；需要网格、多容器和合成时再评估组件。非 Godot 路线仅参考设计，不直接移植。

## 6. 许可证与代码复用边界

| 分级 | 结论 | 必要条件 |
|---|---|---|
| 许可层面可以采用的候选 | OpenDesktopPet、godot-arpg-kit、Chief Mint、Inventory System 的已核对 MIT 源码 | 固定文件/版本、保留版权和 LICENSE、复核依赖及第三方声明；本次没有实际采用 |
| 工程上需要改造 | 上述四者与 Tuanzi 对应的窄模块 | 统一稳定ID、时钟/RNG、领域不变量、事务、存档所有权与测试；不能整包接入 |
| 仅设计参考 | DesktopPet、lifegame、real-time-virtual-pet | 当前许可不足；独立实现需求与思路；将来有明确作者许可再另行核验 |
| 必须由Tuanzi负责 | 外观与素材、领域规则、奖励事务、配置校验、统一存档与迁移、平台验收 | 保持正式文档为真值，未经审批不替换角色和核心架构 |

素材授权和代码授权分别处理：ODP明确排除私人角色；DesktopPet限制涵盖全部附带材料；realpet默认为全部权利保留；lifegame素材来源/再分发许可未确认；ARPG通用MIT不替代外来素材溯源；ChiefMint的GUT字体另为OFL；Inventory固定addon中实际读取的四份Kenney包License.txt为CC0，仅覆盖对应包。团子角色始终使用用户认可形象，不采用上游示例宠物、人物或服装作为正式资源。

**当前“生产环境已批准直接采用”的外部组件数量为0。** MIT是进入评估的条件之一，不是版本兼容、质量或素材授权的证明；自定义许可/无许可仓库未获进一步许可前不安排源码移植任务。

## 7. 技术冲突与不适合移植的代码

1. **引擎/ABI**：ODP要求定制4.6.3模板，并有godot-cpp/native工具链；ARPG项目4.5、CI4.5/4.6.3；lifegame项目4.7、CI4.7.0；DesktopPet/ChiefMint为4.7系列；realpet CI4.3、README称tested4.7；Inventory的minimum4.1、demo4.6、导出CI4.5.1是不同证据。不能从这些声明直接推定任意组合兼容或不兼容。固定目标版本后才做PoC，非Godot路线只借鉴设计。
2. **全局状态/初始化**：多个项目依赖autoload、class_name与自己的事件总线；直接拼装可能重名、重复tick/autosave及多所有者。只在组合根创建一次依赖，每份状态一个写入所有者。
3. **存档真值**：ChiefMint携带定义、ARPG由背包持币、其他项目有独立JSON；不应让它们各自保存Tuanzi主状态。组件通过DTO参与统一SaveDocument与迁移链。
4. **产品规则**：ODP离线冻结，realpet离线需求衰减乃至死亡/墓地，与团子的陪伴纪念定位可能冲突。离线规则、死亡是否存在、语音/联网/自启动等均须另行确认，不因参考项目存在就纳入需求。
5. **视觉**：ODP默认flip_h交换解剖侧；ARPG战斗装备/武器槽不能替代狗狗各方向各动作挂点。不能以统一镜像/拉伸牺牲耳尖标记、毛色和角色比例。
6. **数值与内容**：内联商品ID、场景路径、心情阈值、奖励/价格和随机概率不适合照搬；测试夹具中的样例ID和真正技术常量不应一概判作坏硬编码。
7. **测试/副作用**：realpet的正式user路径和恒真断言不适合复制；ODP真实桌面测试会移动鼠标和启动窗口，必须另获适用授权、隔离数据后才能运行。编译、lint和发布成功不等于行为/桌面测试通过。
8. **授权**：DesktopPet的受限实现/文档/素材、realpet保留权利材料、lifegame未获许可源码不移植；未知出处的示例素材和上游预编译DLL不直接分发。

## 8. Tuanzi 架构映射与数据驱动方案（PROPOSED）

以下是本次研究建议，用户要求的好感、经济、商店、装备、探索、随机、节日和成就列为设计覆盖目标；规则、数值、优先级和是否纳入首版仍需PRD确认。不是已实现功能或已生效ADR。更具体的增量建议已写入 [architecture.md](../architecture.md) 的待审核区，原有十模块未替换。

| Tuanzi职责 | 参考与自主边界 | 数据/接口建议 |
|---|---|---|
| Desktop Shell | ODP窗口服务及真实命中验证；自行适配并先验证标准引擎 | 位移/置顶/交互区域/恢复接口，统一DPI及负坐标转换 |
| Character/Animation | ODP角色manifest校验思路；团子角色独立制作 | reference_version、direction→sprite_set、帧序/时长/锚点/装备挂点；非对称特征不可默认flip |
| Pet Needs / Behavior | 参考需求模拟和显式时钟，独立实现 | 好感上限/互动奖励/冷却，心情条件/优先级/持续时间/行为权重；唯一动画仲裁出口 |
| Content Registry | lifegame数据注册思路、ARPG/Inventory定义与实例 | 稳定ID、文本键、类型化定义；schema/范围/跨引用/路径验证 |
| Economy / Reward | 独立实现，不直接复制上游数值 | 非负钱包、来源/消费receipt、上限与资格校验；提交后发布事件 |
| Purchase / Inventory / Equipment | ARPG事务与Inventory模式；视需求评估窄模块 | purchase(item_id,request_id)统一用例；先校验余额/容量/解锁再原子提交，失败整体回退 |
| World / Exploration | 场景路由接口思路，独立内容注册与场景能力 | 场景ID、背景/音效、互动对象、进入条件、专属行为、事件/发现物池 |
| Event / Seasonal | 自建调度器，loot不当事件系统 | 条件、概率、冷却、日上限、优先级、步骤/选项/结果；注入时钟和RNG；时间区间/时区/活动期ID |
| Achievement | ChiefMint定义/进度/Source分离、ARPG目标组合 | 独立achievement_id和text_key；订阅已提交事件、条件组合、目标/进度/一次性奖励分离 |
| Persistence / Settings | 自建统一版本化持久化；参考主备恢复与未来版只读需求 | SaveDocument与UserSettings分开；备份核验、逐版迁移、内容ID删除策略和故障注入 |

### 五层数据分工

- **技术常量**：格式/协议版本、有限状态标识和不可调技术约束。
- **平衡配置**：奖励、价格、概率、冷却、等级/心情阈值、收益/事件日上限、移动速度和动画参数。
- **内容定义**：商品、服装、动作、场景、事件、成就、节日等按稳定ID定义；显示名称与路径不作存档主键。
- **用户设置**：允许的音量、速度偏好、显示位置和事件/通知开关等；实际设置列表待确认，不覆盖平衡规则。
- **运行状态**：当前数值、库存实例、装备、探索/事件进度、领取记录和必要时间；不复制完整静态定义。

格式待选型：Godot Resource适合编辑器结构化内容，JSON适合交换/存档；文本独立本地化键。避免强迫全部JSON，也不把每个技术常量都配置化。普通新内容只添加定义/素材；真正新条件或效果类型允许增加统一处理器与对应测试，不承诺“任意新功能零代码”。

### 状态所有权、事务与扩展

UI只发命令和展示快照；AppCoordinator只组装和路由。每个领域拥有自己的状态分区，统一用例协调跨分区事务，不让多个模块直接改同一金币/心情/库存。条件与效果使用类型白名单注册表，不把任意可执行脚本当作配置。购买与奖励先校验、在候选状态应用并检查不变量，成功一次提交后才发UI/成就事件；失败不留半扣币、半装备或已领未到账。

一次性奖励使用稳定receipt，节日以活动期ID区分复刻；系统时钟回拨、跨日边界和时区策略必须明确。事件不是每帧堆随机if，按下次可评估时间/冷却调度并用可注入RNG复现。可重用条件/效果/目标机制保持简单，尚无需求时不建立通用脚本引擎、DI容器或大量空Manager。

### 长期存档兼容

SaveDocument应保存schema_version、content_revision和运行分区；设置另存。写入临时文件后flush、读回进行结构/引用校验，再轮转有效备份和替换，替换失败保留上一有效档；加载显式尝试主档和有效备份，不能因主档缺失就忽略备份。迁移逐版、有旧档夹具、迁移前留存，未知未来版拒绝覆盖。删除物品/成就等定义要有tombstone/替换表/遗留记录策略，不能直接丢弃用户进度。备份数量、同步、断电耐久性和校验算法需实测及确认。

### 配置检查及扩展验收

| 验收 | 应证明的行为 |
|---|---|
| A 新商品 | 只加使用已有语义的数据与素材即可显示、购买、入包；核心购买逻辑不变 |
| B 新服装 | 新装备定义和配套方向/动作挂点资源可装备；不破坏团子外貌与非对称标记 |
| C 新场景 | 数据接入场景注册及互动能力，不为每个场景写独立管理器 |
| D 新事件 | 数据可被现有条件/效果调度识别；固定时间/RNG下可复现 |
| E 新成就 | 数据可累计进度并幂等发奖，改显示名不丢进度 |
| F 调平衡 | 只改配置即可改价格/奖励/冷却，非法值拒绝加载 |
| G 旧存档 | 新增内容与逐版迁移不损坏原档，未来版只读/拒写，有备份恢复证据 |

还需测试重复ID、缺字段、负价格/数量、非有限数/概率范围、无效路径/引用、未知处理器、事件链循环、非法活动区间和互斥冲突。允许重叠的活动不应一刀切报错。当前仅设计测试要求，没有创建或运行这些功能测试。

## 9. 推荐复用路径与人工审核清单

1. 先审核本报告与architecture提案，确认哪些内容进入正式PRD、哪些是未来扩展。
2. P1若获授权，优先用标准Godot候选和占位资源验证透明/穿透/置顶/拖拽/DPI/退出及资源占用；失败后再评估ODP native/定制引擎成本。此报告不锁定Godot。
3. 选择一个小型库存/成就PoC边界：先自主最小实现，再与MIT候选对比复杂度、版本成本、序列化和测试；不同时引入多套主状态/存档系统。
4. 给每个准备复用的文件建立清单：仓库、提交、文件、许可证/版权、依赖、目标引擎与平台、修改点、测试、更新和回滚负责人。当前清单为空，不自动移植。
5. 首版产品规则需人工决定：离线冻结还是持续消耗、是否排除死亡机制、好感与心情含义、货币与上限、装备槽/遮挡、探索场景、事件/成就/节日的首版范围、时区/回拨、存档迁移及保留策略。
6. 性能预算、长测时长、支持的显示器/DPI/GPU矩阵、安装分发/签名、最终技术栈及组件采用均未确认。形象参考已认可不等于透明动画资产已验收。

## 10. 本次验证、限制与交付状态

- 实际执行：七仓库元数据/默认分支提交/recursive tree/README/源码/LICENSE与可见素材授权读取；最新Actions元数据交叉检查；针对窗口穿透、存档仓库、左右镜像和自定义许可做主审独立复核。
- 实际未执行：外部项目导入/构建/单元测试、真实桌面、多屏DPI、长测、安装/卸载；不能声称运行稳定或兼容性已通过。无覆盖率报告，不提供虚构百分比。
- 本地交付检查：文档完整性/编码、七仓库与十一目标覆盖、所有本地链接、固定提交来源链接、研究前架构正文完整保留，以及Git无提交/远程。具体检查结果记录在 P0-002。
- 所有上游事实只对本次固定快照有效；活动数据可能随后变化。若后续作者调整许可证或默认分支，按拟采用的具体版本重新审查。
- 状态 REVIEW；人工验收人待用户审核。未开始功能开发或执行架构建议。
