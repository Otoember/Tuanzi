# P1-004 Godot 桌面候选原型

- 状态：REVIEW
- 目标：用现有团子 PNG 和同等静态场景实测 Godot 4 的 Windows 桌面表现，提供与 .NET 原型可比较的数据。
- 依赖：[P1-001 桌面原型](P1-001-desktop-prototype.md)、[P1-003 空闲占用基线](P1-003-idle-baseline.md)、[QA 计划](../QA-plan.md)。
- 范围：独立候选原型、官方 Windows 便携工具、真实桌面 QA 和比较记录。编辑器、导出包和测试输出放在项目的本地输出目录。
- 负责人：Codex。人工验收人：用户，待填写。

## 数据、接口与状态

原型窗口负责拖动、动画预览和退出。窗口配置和比较尺寸集中在候选原型。角色复用现有原型 PNG，唯一素材来源仍是 .NET 原型的相同 PNG；构建时复制到被忽略的工作目录。空闲场景使用标准档和静态站姿。原型无业务或用户设置存档。

## 验收

1. 记录实际 Godot 版本与官方发布包摘要，完成项目导入和运行。
2. 在相同机器上验证透明、置顶、鼠标穿透、拖动和退出；通过在同一图片上的微动探索 2D 动画链路。
3. 参考 P1-003 的采样口径，记录静态 100% 场景的短时 CPU 时间、私有内存、工作集和句柄。
4. 记录打包和独立启动状态。多屏、长期运行与正式素材验收各自保留测试边界。

## 实现与构建

按 [候选原型说明](../../prototypes/p1-godot/README.md) 启动和复建。原型使用 GDScript 和 OpenGL Compatibility。空闲时启用低处理器使用模式。按空格在静态角色上播放一次亮度缓动，再恢复初始颜色。Windows 使用 Godot 的轮廓多边形分配窗口区域，区域外的点击交给下方窗口。

引擎版本为 `4.7.2.stable.official.ed1daf0bf`。官方标准版 ZIP 通过发布清单 SHA-256 校验，值为 `731980F9608D61333E5BAF54A2EF17210ACC7A538446C0CB9969F002ACA1E953`。从官方模板归档按 HTTP 范围提取对应 Windows x64 release 条目并通过 ZIP 条目 CRC 校验，未计算完整模板归档哈希。提取模板 SHA-256 为 `D34D36F3BE1A6C49C56525AE86469B92E4F417DDF0B43CF00DD80C385C4B0562`。引擎 MIT 许可证和第三方版权声明在本地发布目录随包附带。[官方发布页](https://github.com/godotengine/godot-builds/releases/tag/4.7.2-stable)

导出将项目资源嵌入约 105 MiB 的 `output/p1-godot/release/Tuanzi-Godot-P1.exe`，SHA-256 为 `5A3D26AD944D9C4A175C38ED5B8914F2D76EADE953F0D4DEB4B660B9B9521A35`。输入 PNG 与 .NET 候选的原型文件哈希相同。Godot 运行时另外在 Windows 用户应用数据目录下创建了独立的 `Godot/app_userdata/团子 Godot · P1` 日志和着色器缓存。

## 桌面验证

2026-11-19，本机 Windows 11 x64 build 26300，Intel Iris Xe，驱动 32.0.101.7088。Windows 会话只有一块显示器，窗口 DPI 192（200%），可用工作区 2560 × 1504 物理像素。Godot 窗口在默认档为 243 × 244 像素，与 .NET 原型一致。

| 验收 | 方法 | 实际结果 |
|---|---|---|
| QA-LOAD | Godot 便携编辑器 `--headless --editor --path <项目> --import`，随后 `--headless --path <项目> --quit-after 3` | 两条命令均退出 0，导入和脚本加载无报错 |
| Windows x64 导出、QA-LIFE | `--headless --path <项目> --export-release Windows <EXE>`，独立启动导出包并发送 Esc | 导出退出 0，桌面窗口出现，Esc 退出 0；两次采样也正常退出 |
| QA-DESK-01、02 | 真实桌面隔离底板，检测窗口置顶样式和激活底板后的截图像素 | 通过，透明边角呈现下方底板，角色仍在底板前 |
| QA-DESK-03、04 子集 | 跨进程原生命中查询，向隔离目标发送真实透明边角点击和角色拖动 | 通过，点击到达底板，角色随鼠标移动，拖动后命中区域跟随 |
| QA-ANIM 技术探针 | 发送空格并对同一角色像素在播放前、播放中和恢复后采样 | 通过，角色亮度降低后恢复。此次只覆盖 Godot 缓动链路 |
| QA-DESK-05 | 混合 DPI 多屏 | BLOCKED，本轮未找到第二块屏幕 |

桌面探针命令为 `dotnet run --project output/qa/p1-godot/GodotDesktopProbe.csproj -- output/p1-godot/release/Tuanzi-Godot-P1.exe output/qa/p1-godot`。本地证据目录 `output/qa/p1-godot/` 含 `import.log`、`headless.log`、`export.log`、`desktop.log` 和隔离底板预览 `preview.png`。

## 与 .NET 的静态空闲对照

从项目根目录运行 [采样脚本](../../tools/measure_p1_idle.ps1) 所对应的命令 `pwsh -NoProfile -File tools/measure_p1_idle.ps1 -Candidate Godot`。两次使用同一 EXE，各预热 5 秒、静置约 60 秒、每 5 秒采样一次（各 13 点）。CPU 列为单个逻辑核心容量的比例，私有内存和工作集为不同统计口径。

| 同机运行 | CPU 计时增量／单核比例 | 私有内存（MiB） | 工作集（MiB） | 句柄 |
|---|---:|---:|---:|---:|
| .NET P1-003，60.004 秒 | 0 ms／计时未检出增量 | 19.75–19.88 | 60.04–60.10 | 332–336 |
| Godot 首次独立启动，60.012 秒 | 3,234.375 ms／5.39% | 100.41–132.39 | 173.95–206.25 | 620–629 |
| Godot 再次启动，60.007 秒 | 1,750 ms／2.92% | 126.25–128.01 | 190.93–192.54 | 616–625 |

两次 Godot 采样命令均退出 0，采样前后确认窗口响应，未发现子进程。原始 CSV 和 JSON 位于 `output/qa/p1-idle/20261119-153455-940/`、`output/qa/p1-idle/20261119-153939-862/`。当前静态场景中，.NET 的私有内存与 CPU 开销更低。Godot 的两轮结果有波动，尚无批准的性能预算。

采样脚本扩展后，用 `pwsh -NoProfile -File tools/measure_p1_idle.ps1 -DurationSeconds 1 -IntervalSeconds 1 -WarmupSeconds 0` 验证默认的 .NET 执行路径（退出 0）。文档校验 `python -B tools/check_baseline.py` 通过。

## 剩余风险与人工审核

- Godot 在 Windows 上将穿透多边形同时设为可见窗口区域。当前使用静态轮廓，边缘保留约两个像素余量。轮廓内的透明像素可能拦截点击。下一轮应以轮廓变化明显的两帧或短序列检查动态更新、视觉裁切和透明区命中。[Godot Windows 实现](https://github.com/godotengine/godot/blob/4.7.2-stable/platform/windows/display_server_windows.cpp#L2211)
- 动作序列、动画负载、拖动中断及贴边、任务栏策略、混合 DPI 多屏和长时间运行仍待验证。正式选型依赖这些证据和人工评审。
- 双击独立 EXE 即可试用；前一轮 .NET 程序仍可独立运行。候选工程、工具和发布包与 .NET 目录分开，回退不涉及用户存档。
- 2026-11-19，Codex 完成两轮采样和桌面验证，将 P1-004 从 IN_PROGRESS 转入 REVIEW，待用户审核。
