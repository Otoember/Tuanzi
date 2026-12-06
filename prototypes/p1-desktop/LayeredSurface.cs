using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Tuanzi.P1;

internal static class LayeredSurface
{
    internal const int LayeredWindowStyle = 0x00080000;
    private const int AlphaUpdate = 2;
    private const byte PerPixelAlpha = 1;
    private static readonly IntPtr GdiError = new(-1);

    internal static void Present(IntPtr window, Point location, Bitmap surface)
    {
        var dc = CreateCompatibleDC(IntPtr.Zero);
        if (dc == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法创建团子的绘图缓冲区。");

        IntPtr dib = IntPtr.Zero;
        IntPtr original = IntPtr.Zero;
        try
        {
            var header = new BitmapHeader
            {
                Size = (uint)Marshal.SizeOf<BitmapHeader>(),
                Width = surface.Width,
                Height = -surface.Height, // Top-down BGRA.
                Planes = 1,
                BitCount = 32
            };
            dib = CreateDIBSection(dc, ref header, 0, out var pixels, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || pixels == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "无法创建透明像素缓冲区。");

            CopyPremultipliedPixels(surface, pixels);
            original = SelectObject(dc, dib);
            if (original == IntPtr.Zero || original == GdiError)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "无法选择透明像素缓冲区。");

            var origin = new Pair();
            var destination = new Pair { X = location.X, Y = location.Y };
            var size = new Pair { X = surface.Width, Y = surface.Height };
            var blend = new Blend { Opacity = 255, AlphaFormat = PerPixelAlpha };
            if (!UpdateLayeredWindow(window, IntPtr.Zero, ref destination, ref size,
                    dc, ref origin, 0, ref blend, AlphaUpdate))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "无法显示团子的透明窗口。");
        }
        finally
        {
            if (original != IntPtr.Zero && original != GdiError)
                SelectObject(dc, original);
            DeleteDC(dc);
            if (dib != IntPtr.Zero)
                DeleteObject(dib);
        }
    }

    private static void CopyPremultipliedPixels(Bitmap surface, IntPtr pixels)
    {
        var data = surface.LockBits(new Rectangle(Point.Empty, surface.Size),
            ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        try
        {
            var row = new byte[surface.Width * 4];
            for (var y = 0; y < surface.Height; y++)
            {
                Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
                Marshal.Copy(row, 0, IntPtr.Add(pixels, y * row.Length), row.Length);
            }
        }
        finally
        {
            surface.UnlockBits(data);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Pair { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Blend { public byte Operation, Flags, Opacity, AlphaFormat; }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapHeader
    {
        public uint Size;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, ImageSize;
        public int XPixelsPerMeter, YPixelsPerMeter;
        public uint ColorsUsed, ColorsImportant;
    }

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapHeader header,
        uint usage, out IntPtr pixels, IntPtr section, uint offset);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr handle);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr handle);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destinationDc,
        ref Pair destination, ref Pair size, IntPtr sourceDc, ref Pair origin,
        uint colorKey, ref Blend blend, uint flags);
}
