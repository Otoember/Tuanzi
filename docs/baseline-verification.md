# 工程基线验证记录

验证日期：2026-11-17（Asia/Shanghai）。任务：[P0-001](tasks/P0-001-engineering-baseline.md)，当前状态 REVIEW，人工审核待用户确认。实际文件根目录 C:/DesktopEN/Tuanzi；本次所有文件修改和 Git 初始化均在此目录。

## 结论与边界

指定管理文件、两个 Skill、保留目录和本地 Git 基线已建立。下列自动检查通过；Codex 已逐文档复核语义，这不是人工签认。未进入 P1，未进行初始提交、暂存、远程配置、安装、素材生成或业务开发；未修改全局配置，未调用 OpenViking 写入/同步/上传接口。框架自动 Hook 的捕获行为未在本项目验收，不能由此承诺宿主未捕获会话。

## 全部新增项目文件

不含 git init 生成的 .git 内部管理文件。以下 28 个文件全部非空；.gitkeep 内仅有目录用途注释。

| 文件 | 用途 |
|---|---|
| `README.md` | 项目入口、状态和文档导航 |
| `AGENTS.md` | 项目长期约束与授权边界 |
| `.gitignore` | 隐私、素材实际内容及输出排除规则 |
| `.gitattributes` | 文本行尾与二进制类型 |
| `.agents/skills/pet-asset-pipeline/SKILL.md` | 角色素材可执行工作流 |
| `.agents/skills/desktop-pet-qa/SKILL.md` | Windows 桌宠测试可执行工作流 |
| `docs/PRD.md` | 确认方向、功能优先级与待确认需求 |
| `docs/architecture.md` | 候选技术方案与十个模块边界 |
| `docs/PROJECT_STATUS.md` | P0/REVIEW 状态摘要 |
| `docs/roadmap.md` | P0—P6 任务、依赖与退出条件 |
| `docs/character-bible.md` | 13 类特征记录和母版批准表 |
| `docs/asset-pipeline.md` | 成组素材、锚点、验收和版本入库规范 |
| `docs/asset-manifest.md` | 正式素材登记表；当前 0 条 |
| `docs/QA-plan.md` | 自动/桌面辅助/人工测试矩阵 |
| `docs/risks.md` | 13 项风险及处置 |
| `docs/task-template.md` | 标准任务与证据字段 |
| `docs/development-workflow.md` | 开发闭环与分类型流程 |
| `docs/openviking.md` | 接入事实、隔离/白名单及后续验收计划 |
| `docs/environment-audit.md` | 第一阶段事实、检查限制及版本快照 |
| `docs/DECISIONS/ADR-template.md` | 技术决策模板；无已生效技术栈决策 |
| `docs/tasks/README.md` | 任务台账、状态定义与转换门槛 |
| `docs/tasks/P0-001-engineering-baseline.md` | 当前任务范围、验收及 REVIEW 记录 |
| `docs/baseline-verification.md` | 本记录：文件、命令、结果和限制 |
| `tools/check_baseline.py` | 标准库只读结构、链接、状态及 Git/忽略检查 |
| `assets/reference-approved/.gitkeep` | 保留目录，不包含业务代码或素材 |
| `assets/candidates/.gitkeep` | 保留目录，不包含业务代码或素材 |
| `assets/approved/.gitkeep` | 保留目录，不包含业务代码或素材 |
| `tests/.gitkeep` | 保留目录，不包含业务代码或素材 |

## 质量检查

| 检查 | 实际结果 |
|---|---|
| 文件/目录齐全 | 28 个文件及要求目录存在；可见新增文件集合与基线清单一致 |
| 空文件、编码及行尾 | 全部非空、UTF-8 无 BOM、LF、无行尾空格 |
| 内部链接 | 所有本地 Markdown 文件链接存在且位于项目内；不检查网页及标题锚点 |
| Skill 结构 | 两个 quick_validate.py 均输出 Skill is valid!，退出码 0 |
| 重复规范与职责 | 状态定义集中任务规则；外貌集中角色标准；测试标准集中 QA；Skill 按步骤引用，必要授权门槛重复属于执行入口保护 |
| 状态一致性 | 当前任务、台账、PROJECT_STATUS 均 REVIEW；未写 DONE |
| PRD/路线图 | 产品 P0—P4 与开发 P0—P6 已区分并映射需求 ID |
| 技术栈 | 候选设计；Godot 4 首选原型，正式选型待 P1 验证及人工批准 |
| 外貌与素材 | 13 类特征描述待确认，照片待提供，正式素材 0 条 |
| OpenViking | 记录 MCP 可调用与项目自动闭环未验收，未把两者等同 |
| Git | main；无 HEAD 提交、无远程、无暂存文件；28 个未跟踪文件待审核 |
| 隐私排除 | 12 个不存在的样例路径通过 check-ignore；素材实际内容忽略、3 个目录标记可见；新增文件只有文档/规则/校验器/标记 |

忽略规则不能识别任意文件里的私人信息；当前基线文件已内容复核，后续入库仍须审阅。git diff --check 对未跟踪文件没有覆盖，本地校验器另外读取全部基线文件检查文本格式。

首次检查发现整个素材目录被忽略会连带隐藏 .gitkeep；已改为忽略目录内容并明确放行标记，修正后复测通过。未留下测试照片、密钥或模拟业务代码。

## Skill 场景复核（文档走查，非实际生成/运行）

- 输入没有照片/批准母版：素材 Skill 会列缺项并停止正式生成，不虚构外貌。
- 孤立补帧：回到同母版整组预览复检，未人工批准不入正式版本。
- 当前没有应用：QA Skill 会记录 BLOCKED/NOT_RUN，Godot 仅走条件入口，不因 headless 成功宣称桌面通过。
- 缺硬件/性能阈值：记录未覆盖环境与测量，不能推断通过。
- 新会话自动发现及素材/桌面实际执行：尚未验证，分别等待后续对应任务。

## 实际命令与结果

以下命令工作目录均为项目根目录。预期的 rev-parse 非零用于证明无提交，不是测试失败。

命令：`D:\Python\python.exe -B tools/check_baseline.py --initial-git`

退出码：0。

```text
PASS: 28 required nonempty UTF-8/LF files; 53 local links
PASS: 2 Skill identities; task status synchronized; 12 ignore samples
PASS: main; no commit, remote or staged files; exact initial manifest; REVIEW
LIMIT: structure checks only; no application, desktop or memory-loop validation
```

命令：`D:\Python\python.exe -B -X utf8 C:\CodexHome\skills\.system\skill-creator\scripts\quick_validate.py .agents/skills/pet-asset-pipeline`

退出码：0。

```text
Skill is valid!
```

命令：`D:\Python\python.exe -B -X utf8 C:\CodexHome\skills\.system\skill-creator\scripts\quick_validate.py .agents/skills/desktop-pet-qa`

退出码：0。

```text
Skill is valid!
```

命令：`git diff --check`

退出码：0。

```text
(无输出)
```

命令：`git symbolic-ref --short HEAD`

退出码：0。

```text
main
```

命令：`git rev-parse --verify HEAD`

退出码：128。

```text
fatal: Needed a single revision
```

命令：`git remote -v`

退出码：0。

```text
(无输出)
```

命令：`git ls-files --cached`

退出码：0。

```text
(无输出)
```

命令：`git status --short --branch --untracked-files=all`

退出码：0。

```text
## No commits yet on main
?? .agents/skills/desktop-pet-qa/SKILL.md
?? .agents/skills/pet-asset-pipeline/SKILL.md
?? .gitattributes
?? .gitignore
?? AGENTS.md
?? README.md
?? assets/approved/.gitkeep
?? assets/candidates/.gitkeep
?? assets/reference-approved/.gitkeep
?? docs/DECISIONS/ADR-template.md
?? docs/PRD.md
?? docs/PROJECT_STATUS.md
?? docs/QA-plan.md
?? docs/architecture.md
?? docs/asset-manifest.md
?? docs/asset-pipeline.md
?? docs/baseline-verification.md
?? docs/character-bible.md
?? docs/development-workflow.md
?? docs/environment-audit.md
?? docs/openviking.md
?? docs/risks.md
?? docs/roadmap.md
?? docs/task-template.md
?? docs/tasks/P0-001-engineering-baseline.md
?? docs/tasks/README.md
?? tests/.gitkeep
?? tools/check_baseline.py
```

## 可追溯文件指纹

以下 SHA-256 对应本轮最终其他 27 个文件；本记录自身不参与，避免自引用。文件后续修改时重新生成或按 Git 提交追踪，当前无提交哈希。

| 文件 | SHA-256 |
|---|---|
| `README.md` | `488fc9e4a3f89727f25b3cbdccacf02fe9fa16dc7c756fe5fa9a1bcddd2d9f2d` |
| `AGENTS.md` | `afb40d0627b6e221eb7db0ab8cc98a210f7332a92584372e443ca09b111dfdfa` |
| `.gitignore` | `ffa6c2138d0221689f0da800949dabdd5136897fdeba00ade5e091095e1981ac` |
| `.gitattributes` | `b7c2ec520a2029875933fa0e35dc215e68c296759c0e07f12a6571e0c95b3b9e` |
| `.agents/skills/pet-asset-pipeline/SKILL.md` | `bc2cded8d7fad011a32be62da5d628d341e1357aae1974570dd72f99f13a3c67` |
| `.agents/skills/desktop-pet-qa/SKILL.md` | `5216d97172d9f28974948766fc4aad65a2570950f7ca83f58ad0c4d5a1bc7606` |
| `docs/PRD.md` | `e9b8d025373a2d118f72592510cde962dfb43d308f3a7d9567a9566fe8ebd5bf` |
| `docs/architecture.md` | `5ff35c570c68e5f47602ae6221e957fc27dff0c8ff27ef893318d20db9981109` |
| `docs/PROJECT_STATUS.md` | `867010041ebf4281e700784beb8127d5f554554f7d471d4fee40ad6a5452b8f0` |
| `docs/roadmap.md` | `5b4643fc7bce625799919c99add5b97a9f6093a9dadb09c24d40bc4991a28b5c` |
| `docs/character-bible.md` | `3eeee6eec682a914ef39d8c4fbd9267e0970d3ce83e8a59460636470bd5b3f20` |
| `docs/asset-pipeline.md` | `764b051e55415c6e43e1bd9ef2c9fd5792c461f46779b7f4752ff1c15ab312af` |
| `docs/asset-manifest.md` | `18492f3963bb92f2c7eef833ae730aceb691e951b5f5ae14125d1f27e716897b` |
| `docs/QA-plan.md` | `6d15bcf0a1a337c15e0adbe8d1458d9ad671d9731d613351240e6aa00797d59a` |
| `docs/risks.md` | `430a75edbc38bcbdbaf6fe3e258e854cfac3bbc9a3816910d8243313294f7c36` |
| `docs/task-template.md` | `e0cade5ec43b6afdadef4546ae59e61908ec541a754bbbd09fe9efe03550e0e7` |
| `docs/development-workflow.md` | `089051e0dfff2ab0f3a0ea58f7506bd90888f2257046147a5008e7694e72170f` |
| `docs/openviking.md` | `d9774bb5df021748378cfd8ca1d3ff82b643c053bcfd4b64bf3d49bfc0c13161` |
| `docs/environment-audit.md` | `c4249f81c5cb6bd59d933a42dfd344625bf76a0999f9978d0af94cdc422dff39` |
| `docs/DECISIONS/ADR-template.md` | `6771fb79ffdfa91733fb0e0f05a0a240a3cf0026c0711d21612c24fad1df4838` |
| `docs/tasks/README.md` | `f4fa4fb41d9c8988de861ba44f642009dbde4db1aa0b9635775da29b55b963f8` |
| `docs/tasks/P0-001-engineering-baseline.md` | `884eb351871a911711af6a5f6b85824e70df0bd83ea571e3bd0f37fbf8ff80af` |
| `tools/check_baseline.py` | `27fe8b0bae8c25331b07609b278184675616f669344d142f42aad83fde038c5e` |
| `assets/reference-approved/.gitkeep` | `13e7fdf1fb569bda2f83e51cb50419935e70df8481218ed2a10e2e66395f842c` |
| `assets/candidates/.gitkeep` | `13e7fdf1fb569bda2f83e51cb50419935e70df8481218ed2a10e2e66395f842c` |
| `assets/approved/.gitkeep` | `13e7fdf1fb569bda2f83e51cb50419935e70df8481218ed2a10e2e66395f842c` |
| `tests/.gitkeep` | `13e7fdf1fb569bda2f83e51cb50419935e70df8481218ed2a10e2e66395f842c` |

## 未执行与后续人工验收

未运行应用单元/集成、素材/动画、真实桌面、性能长测、异常恢复或安装卸载测试，原因是尚无被测产品。本次通过仅针对管理文件和本地 Git 初始化。

Superpowers 未安装；OpenViking 项目隔离/新会话召回/Hook 自动捕获/提取/版本一致性未验收；技术栈未定；真实照片未提供；桌宠功能未开发。下一步先人工审核 P0-001，修改后复查，再另行决定初始提交与 P0 集成验收范围；P1 必须单独确认计划和依赖授权。本次停在 REVIEW。
