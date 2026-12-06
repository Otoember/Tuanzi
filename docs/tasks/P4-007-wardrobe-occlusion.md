# P4-007 真实动作的服饰遮挡与侧颈重绘

状态：REVIEW。用户再次指出 1.6.0 多处未对齐。此前的通用布料形变在极侧面帧把整块下摆压进很窄的颈胸可见区，造成位置不对、尖角和断边；用单条下界也不能表达抬爪轮廓。

- 范围：按裸帧重画极低头的可见绕颈部分；下巴后方的胸前挂件不重采样到侧颈。为抬爪和接近地面的帧标注真实前景遮挡。普通帧继续使用共用款式。
- 归属：动作帧上的侧颈路径和前景遮挡归独立素材配置；合成代码唯一写入渲染结果；角色源图、装扮目录和存档不变。
- 验收：保留上一版穿戴图作为反例；独立采样裸帧的白围脖、头侧和抬爪像素，复核五种版型的放大关键帧和动作预览。发布目录单独保留，视觉结论由用户确认。

## 2026-11-19 证据

- `python -B tools/check_wardrobe_alignment.py output/qa/v16-fit-final` 退出 1，六个动作的独立裸帧采样共 12 处失败，包括领巾离开侧颈、压到脸侧或抬爪。以同一款式同一套像素对新版 `output/qa/v17-final` 检查退出 0；此检查仅覆盖标注区域，不能评价所有艺术观感。
- 合成器（历史路径） 和 遮挡数据（历史路径） 分开。为 5 个极低头帧直接画贴合侧颈的可见部分，8 帧根据前爪、下巴附近轮廓或食物标注前景。材质和角色源图仍使用本地版本，没有新生成或替换角色图片。遮挡数据 SHA-256 `75AE78B7C469574707E68A1A65CA88734E0C1FA53B04615B9588578ECC3EB95E`。
- `dotnet build tests/Tuanzi.Checks/Tuanzi.Checks.csproj --artifacts-path output/checks-build --nologo` 退出 0，零警告。以 `output/qa/v17-final-desktop-214101 desktop` 运行检查程序集退出 0。覆盖 44 动作帧、四档缩放、标准档全部 10 款，逐像素 Alpha 与脸、爪、道具采样回归通过。Windows 11 单屏 200%，实际喂食、投球捡回、双向拖动、透明命中和旧存档兼容通过。
- 1.6.0→1.7.0 静态对比 `output/Tuanzi-1.7/wardrobe-before-after.png` 与 73 帧动态 `output/Tuanzi-1.7/wardrobe-actions.gif`，五种版型铺开检查的三张对照 `wardrobe-review-low.png`、`wardrobe-review-moves.png`、`wardrobe-review-transition.png`。用户观感待确认。
- 发布与安装验证脚本退出 0，夹具 `output/qa/v1-installed-20261119-214227-011`，隔离旧存档在卸载后保留。启动快捷方式指向 1.7.0。便携版 SHA-256 `1A9D70784AB2197D2B2F25D33F346C320ACEF4A18E023A29913D14E05D6B890D`；安装包 `FA7B39503866E845C9823A579637BC56433EDBAE12832C3287A3046574757B04`。未签名；未覆盖多屏与长时间驻留。

2026-11-25：用户要求移除该功能。此为旧版工程记录，相关源文件与资源已从当前版本移除，参见 [P4-009](P4-009-reactions-and-achievements.md)。
