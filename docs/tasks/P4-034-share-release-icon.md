# P4-034 恢复团子头像并发布分享包

状态为 REVIEW。1.25.5 更新根目录快捷方式时将图标来源改为未嵌入团子头像的程序文件，原始 ICO 仍能读取。

根目录的快捷方式由发布操作更新，继续引用项目内原头像。程序集通过项目文件声明同一 ICO，方便从其他目录独立运行。分享包从发布输出中明确选择程序、运行时许可和第三方声明。

- 使用项目内 .NET 10 执行 `tools/build_release.ps1 -PortableOnly`，退出 0，程序产品版本 1.25.6。Windows 原生提取的 EXE 图标在 16、32、48、256 像素四档与原 ICO 一致。快捷方式目标、工作目录、ICO 回读通过。通过 Windows 外壳取得的实际图标见 `output/qa/share-1.25.6-20261126/shortcut-shell.png`。
- `output/团子桌宠-1.25.6-Windows-便携版.zip` 含 `团子桌宠.exe` 与两份运行时许可文件。ZIP SHA-256 为 `7D305738CA45492904CCD1BF1AFB5C445A1A99D6E1628886B0DD19B63ED7723B`。解压到另一处目录后，三项文件的哈希与发布目录一致，程序用隔离数据目录成功启动。朋友设备上的实际运行待反馈。
- [发布经验](../tuanzi-development-experience-2026-11-26.md) 汇总角色一致性、小窝切页和分享发布。按用户授权导入单份 Markdown，OpenViking 完成索引并回读三个章节，资源位于 `viking://resources/tuanzi/tuanzi-development-experience-2026-11-26`。
