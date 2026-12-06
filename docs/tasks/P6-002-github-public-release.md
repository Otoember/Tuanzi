# P6-002 GitHub 公开发布

状态为 REVIEW。2026-12-06 按用户授权建立 [公开项目仓库](https://github.com/Otoember/Tuanzi)，供试用与协作。试用反馈入口见 [Issues](https://github.com/Otoember/Tuanzi/issues)。

## 交付范围

- 首次提交为 `dbd35bf`。包含程序源码、配置、测试、构建脚本、工程文档及 37 个图像、图标和音频文件，其中包括运行素材和已认可的角色参考图。
- [Windows x64 便携 ZIP](https://github.com/Otoember/Tuanzi/releases/tag/v1.25.8) 以试用版发布。压缩包包含团子桌宠程序、.NET 许可和第三方声明。

## 验证

- `git diff --cached --check`、`python -B tools/check_baseline.py` 均通过。使用从暂存区导出的源码，以 .NET 10 构建程序及 Tuanzi.Checks，零警告、零错误。隔离目录内的 `unit` 检查通过。
- 匿名读取 GitHub 的源码树及发行记录，核对源码路径、素材数量和下载文件。GitHub 返回的 ZIP SHA-256 与本机已验证文件一致，值为 `091DD6B0F2361272DA9441FA08B66FBAE220ACF91B0F639B45EA93CCAF67C572`。
