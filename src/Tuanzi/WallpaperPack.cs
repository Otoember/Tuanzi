using System.IO.Compression;
using System.Reflection;

namespace Tuanzi;

internal static class WallpaperPack
{
    private static readonly (string Source, string Name)[] Images =
    [
        ("snow", "01-雪地晨光.jpg"), ("moon", "02-窗边月夜.jpg"), ("field", "03-原野落日.jpg")
    ];

    public static Result Export(string path)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var destination = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            using (var archive = new ZipArchive(destination, ZipArchiveMode.Create))
            {
                foreach (var (source, name) in Images)
                {
                    using var image = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Tuanzi.wallpaper.{source}.jpg")
                        ?? throw new InvalidDataException("壁纸资源缺失。");
                    using var entry = archive.CreateEntry(name, CompressionLevel.NoCompression).Open();
                    image.CopyTo(entry);
                }
            }
            File.Move(temporary, path, overwrite: true);
            return Result.Ok($"三张团子壁纸已保存为 {Path.GetFileName(path)}，解压即可使用。", MotionPlan.GiftClip);
        }
        catch (Exception error) when (LocalStore<PetSave>.IsFileError(error) || error is ArgumentException or NotSupportedException)
        {
            return Result.Reject("壁纸保存失败，请换一个可写入的文件夹。");
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
        }
    }
}
