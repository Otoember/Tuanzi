# P4-023 设置、兑换码和拆礼包

状态为 REVIEW，Windows 1.20.0 本地试用。设置页提供兑换及带确认的进度重置。兑换定义由内容目录持有，`GameSession` 原子提交养成变更和重置快照。桌面设置及领过的年度节礼凭据保留。壁纸通过用户选定路径导出压缩包。兑换成功和节礼到账共享同一段拆礼包动画。

## 素材

- [礼包图集](../../src/Tuanzi/Assets/open-gift-v1.png) 根据团子主形象和坐姿图集使用内置图像生成。提示要求 4×3 透明水彩图，前两行分别朝向左右，每行表现观察闭合礼包、伸爪、掀开红色盒盖和坐着庆祝。末行首格绘制背包用的鸡蛋。1536 × 1024 RGBA，SHA-256 为 `329193dbff5b023851ec284830239b080484a0e19b8d5d0a6cb2a46da651013a`。
- 三张原创壁纸均参考团子主形象，保留橘白毛色、白鼻线和单侧左耳尖极小白斑，画面左侧留桌面图标空间。[雪地晨光](../../assets/wallpapers/snow.jpg) 用水彩、雪地白桦和晨间蓝影。[窗边月夜](../../assets/wallpapers/moon.jpg) 用动画背景风格画雨窗、满月和深蓝古镇。[原野落日](../../assets/wallpapers/field.jpg) 用复古孔版印刷质感绘制草坡与橙色落日。内置图像生成返回 1672 × 941，等比近似放大并编码为 2560 × 1440 JPEG，三张均内嵌于程序。

## 验证

`dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build` 无警告，业务套件和 `redeem-desktop` 退出 0。已实测两种重复兑换、三张壁纸解码、确认与取消重置、原主档或恢复备份归档、兑换及跨日节礼拆礼包。隔离验证结果见 `output/qa/v34-final-domain-20261126-115253`、`output/qa/v34-final-redeem-20261126-115253`。`festival-desktop` 和 `dashboard-desktop` 的补充通过记录为 11:49 批次。

`tools/build_release.ps1` 和 `tools/verify_release.ps1` 均退出 0。从 1.19.0 升级保留了隔离测试存档、备份和桌面设置，证据位于 `output/qa/v1-installed-20261126-115610-667`。根目录快捷方式已回读确认指向 1.20.0。便携版 SHA-256 为 `a57c48a7107eb4fd64788573c8ff3da398ef4550aee5e9c0a2ff806fda4fd3f5`，MSI 为 `f16c0fb11fefb5f417fab815b3a90d3f8bd72a6c085021ede2cd2dec16261a01`。分享 ZIP 已核验内容和内置程序哈希。本轮为本机验证，多屏和动作观感待试用。
