# P4-022 节日礼物自动发放

状态为 REVIEW。2026-11-26，本地试用版 1.19.0。成就单独展示，节日资格在后台根据北京时间判断。礼物直接进背包，节日、物品和配图以内容配置定义。既有 `GameSession` 原子提交礼物和年度凭据，存档结构保持第 4 版。使用隔离存档覆盖公历、农历和节气日期，检查重启和跨日发放、插画以及限定玩具使用。

## 内容和素材

- 10 项节礼的名称、数量及窗口见[使用说明](../windows-guide.md)。数据按公历固定日、农历常规月或节气正日发放。清明和冬至取 [香港天文台文字版历表](https://www.hko.gov.hk/tc/gts/time/conversion1_text.htm) 2026–2100 年每年的日期，运行时在本地读取。
- [九格节礼图集](../../src/Tuanzi/Assets/festival-illustrations-v1.png) 采用内置图像生成，1254 × 1254 RGBA。以现有商品图集为画风参考，提示为三行九个透明水彩剪影，按粽子、饺子、蓝色小汽车、小醒狮、汤圆、青团、月饼、风车和星星排列。无文字和投影，保留透明分隔。SHA-256 为 `6df74e264f40a4e80a074c02fda18b9f6a445e078fa5e6d00d3b8149d85ff493`。

## 验证

- `dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build` 退出 0。业务、`festival-desktop`、`dashboard-desktop` 和 `market-desktop` 均退出 0。自动发放跨越北京时间零点，节礼图片自动出现在已打开的背包。桌面以实际蓝莓小汽车图层完成追捡，节礼食物消耗、两次重启去重和旧凭据保留均通过。证据位于 `output/qa/v33-*-20261126-112404`。
- `tools/build_release.ps1` 退出 0。便携版 SHA-256 为 `022601395d14912e3aedaf2a2ae6db103b163a583364c5ed54ad4da231194f83`，安装包为 `b0336d493e8c1c426dea9ff7621d746380ef6e6ebd146b467658e3232a428afd`。分享 ZIP 完整性和压缩包内程序哈希检查通过，ZIP 的 SHA-256 为 `8acb9322f0f31798614b976b4d66028cefd5a5192ca1136ba98f9143344963a7`。
- `tools/verify_release.ps1` 从 1.18.3 升级退出 0，保留隔离测试存档、备份和设置。证据在 `output/qa/v1-installed-20261126-113220-797`。根目录快捷方式已回读确认指向 1.19.0。节日边界使用可控日期实测，尚待真实节日到来时的使用反馈。
