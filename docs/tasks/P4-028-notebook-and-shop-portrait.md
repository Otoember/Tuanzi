# P4-028 纸本日记与商店团子

状态为 REVIEW。1.25.0 的商店横幅以项目已有的团子透明画稿为角色层。日记采用纸本摊页，左侧显示日期和字数，输入与已保存的正文统一采用书写字体。

| 归属 | 内容与状态 | 写入者 |
| --- | --- | --- |
| 素材 | 独立商店背景与原有角色画稿 | 资源与 SpriteLibrary |
| 展示 | 摊页、书写字体、草稿和字数提示 | Dashboard |
| 存档 | 日记正文和时间 | GameSession |

## 画稿与字体

通过内置 ImageGen 编辑 1.24.0 横幅，提示保留两段布局、陶碗与球，把上半幅角色所在区域换成原木台和浅墙，留出落脚位置。运行时仅取新图上半幅，用 `portrait` 透明立姿等比合成。该立姿源文件为 [pet.png](../../prototypes/p1-desktop/pet.png)，SHA-256 为 `f36f3f923ea7649476e9c9b0ca6608c10a2863c34611a382924ec7f96104c3ae`。新[背景图](../../src/Tuanzi/Assets/shop-backdrop-v2.png)为 1254×1254 RGB，SHA-256 为 `a5b99485dd5dde746ec2980f3b05e3a329f379754cc3f88724c771962f87a5d3`。生成种子未提供。背包继续读取原横幅下半幅。

书写字体使用本机字体。依可用情况选择楷体、华文楷体、仿宋或小窝默认字体。日记仍通过原有纯文本存档方式保存，长草稿显示可滚动输入区域。

## 验证

- `dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build` 零警告、零错误，默认回归退出 0。
- `dashboard-desktop` 通过。在默认和最小窗口检查商店横幅和日记本，确认本机实际选中楷体，草稿与正文使用同一字体，长草稿可滚动。切页、刷新保留草稿，保存后正文正确落盘。预览见 `output/qa/v39-final-20261126-153455/dashboard`。角色观感待用户复核。
- `tools/build_release.ps1` 和 `tools/verify_release.ps1 -ObserveSeconds 0` 退出 0。从 1.24.0 升级后保留隔离主档、备份和桌面设置。证据位于 `output/qa/v1-installed-20261126-154103-525`。分享包内置程序与便携版的哈希一致。
