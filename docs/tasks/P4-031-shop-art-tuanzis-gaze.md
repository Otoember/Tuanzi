# P4-031 趴在木桌上的团子

状态为 REVIEW。1.25.3 替换商店右侧横幅。角色以用户认可的 TUANZI-VIS-001 和现有立姿为参考，在木桌上趴着看向画面前方。新版横幅以单张图片绘制，图像由小窝资源加载。

使用内置 ImageGen 参考角色立姿、认可图集与旧木台图，生成同一画面内的团子、木桌及接触阴影。提示要求前爪贴木桌、直视画面、保留额头白纹和解剖左耳尖微小白点，搭配原有木桌、陶碗与蓝球的色调。新图 [shop-banner-tuanzi-v3.png](../../src/Tuanzi/Assets/shop-banner-tuanzi-v3.png) 为 1774×887 RGB。SHA-256 为 `d0eb3f1eada1c4ed359b8079fec1c8b2ec7e260930bf76109f485d25476d3ab7`。生成种子未提供，角色观感待用户复核。

基础构建零警告、零错误。`dashboard-desktop` 退出 0，检查正常与最小窗口，两种尺寸均保留脸、双耳与前爪。应用预览为 `output/qa/shop-tuanzi-20261126-163510/shop-regular.png`。`tools/build_release.ps1 -PortableOnly` 构建成功。
