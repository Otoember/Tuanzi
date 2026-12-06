# 团子 Windows 桌面原型 P1

在 Windows 11 验证静态团子的透明显示、拖动、鼠标穿透和退出。实现使用本机已有的 .NET 8 Windows Desktop，供 P1 验证和比较。正式引擎选型另见 [候选架构](../../docs/architecture.md)。

## 试用

打开项目下的 `output/tuanzi-p1`，双击 **Tuanzi-P1.exe**。团子出现在鼠标所在屏幕的右下方。按住团子可拖动，点击角色周围的透明区域会到达下面的应用。

右键点击团子，展开 **大小**，选择 **小 75%**、**标准 100%**、**大 125%**或**特大 150%**。当前档位会打勾。切换时以脚底为基准，靠近屏幕边缘时会自动调整位置。每次启动使用标准档。

右键点团子，选择 **退出团子**。团子窗口有焦点时也可按 Esc。

启动需要 .NET 8 Windows Desktop Runtime。发布目录中的文件需要放在一起。原型位置只存在当前运行过程中。

## 构建

在项目根目录运行：

```powershell
dotnet publish prototypes/p1-desktop/Tuanzi.P1.csproj -c Release --self-contained false --artifacts-path output/p1-build -o output/tuanzi-p1
```

`Program.cs` 管理窗口、拖动、档位和退出，`LayeredSurface.cs` 提交预乘 Alpha 像素。Windows 根据每个像素的透明度做命中判断，透明处落到底层窗口。移动时复用当前图层，切换档位时从源图等比重绘。参考 [Microsoft 分层窗口说明](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features#layered-windows)和 [UpdateLayeredWindow](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-updatelayeredwindow)。

## 试用素材

`pet.png` 从 [TUANZI-VIS-001](../../docs/character-bible.md) 左上角站姿派生。内置 ImageGen 生成独立透明 PNG，未重写原图。图像为 1254×1254 RGBA，左耳尖的小白点可见。角色与素材规格的正式验收另行记录。

生成提示词：

> Image 1 is an approved character model sheet. Isolate ONLY the single standing three-quarter corgi pose in the far upper left (the first pose, body to left and head at right of body). Output one full-body dog alone as an actual RGBA true transparent PNG sprite for a desktop-pet technical prototype. The only intended changes are crop to that one pose, remove background and ground shadow, and center it on a transparent square canvas with generous transparent safety margin. Preserve exact pose, warm tan/white color map, white neck, white blaze, long low body, natural dark eyes, short tail and tall ears. The visible dog's anatomical left ear (viewer-right ear) has a TINY off-white fur fleck only at the very tip. Preserve it without enlarging it; no other white ear spot. Keep the warm, soft hand-painted 2D style. Full ears and paws in frame. No grid, no second dog, no text, no pedestal, no shadow, no ambient glow, no backdrop, no checkerboard drawn into the image. Every outside pixel must be fully transparent; preserve translucent anti-aliased fur edges.

实测记录见 [P1-001](../../docs/tasks/P1-001-desktop-prototype.md)和 [P1-002](../../docs/tasks/P1-002-pet-size-presets.md)。
