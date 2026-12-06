using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tuanzi;

internal sealed class LocalStore<T>(string path, int version, Func<T, bool> validate) where T : class
{
    private readonly string _backup = path + ".bak";
    private bool _primaryValid;
    private bool _loadedBackup;
    public string? Notice { get; private set; }
    public bool CanWrite { get; private set; } = true;

    public T Load(Func<T> create, Func<int, JsonElement, T?>? migrate = null)
    {
        try
        {
            if (File.Exists(path))
            {
                var (data, oldVersion) = Read(path, migrate);
                _primaryValid = true;
                if (oldVersion != version)
                {
                    Notice = "已读取旧版数据。下次保存会保留迁移前副本。";
                    _primaryValid = false;
                }
                return data;
            }
        }
        catch (FutureVersionException)
        {
            CanWrite = false;
            Notice = "发现更新版本的数据。原件已保留，本窗口处于只读模式。";
            return create();
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            Notice = "主文件无法读取。";
        }

        if (File.Exists(_backup))
        {
            try
            {
                var (data, _) = Read(_backup, migrate);
                _loadedBackup = true;
                Notice = "已读取备份。下一次成功保存会保留原主文件。";
                return data;
            }
            catch (FutureVersionException)
            {
                CanWrite = false;
                Notice = "备份来自更新版本，文件已保留。本窗口处于只读模式。";
                return create();
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                Notice = "主文件和备份都无法读取。";
            }
        }

        if (Notice is not null)
        {
            CanWrite = false;
            Notice += " 原文件已保留，本窗口处于只读模式。";
        }
        return create();
    }

    public void Save(T data, bool preservePrevious = false)
    {
        if (!CanWrite)
            throw new InvalidOperationException("当前数据处于只读模式。");
        if (!validate(data))
            throw new InvalidDataException("保存数据校验失败。");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(file, data, Catalog.Json);
                file.Flush(flushToDisk: true);
            }
            Read(temporary, migrate: null);

            if (preservePrevious && _loadedBackup) File.Copy(_backup, ArchiveName());
            if (File.Exists(path))
            {
                var previous = _primaryValid && !preservePrevious ? _backup : ArchiveName();
                File.Replace(temporary, path, previous);
            }
            else
            {
                File.Move(temporary, path);
            }
            _primaryValid = true;
            _loadedBackup = false;
        }
        finally
        {
            if (File.Exists(temporary))
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private string ArchiveName() => path + "." + Guid.NewGuid().ToString("N") + ".previous";

    public static bool IsFileError(Exception ex) => ex is IOException or InvalidDataException or UnauthorizedAccessException
        or JsonException or InvalidOperationException;

    private (T, int) Read(string file, Func<int, JsonElement, T?>? migrate)
    {
        using var input = File.OpenRead(file);
        using var document = JsonDocument.Parse(input);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("schemaVersion", out var token)
            || !token.TryGetInt32(out var storedVersion) || storedVersion < 1)
            throw new InvalidDataException("数据缺少有效的版本号。");
        if (storedVersion > version)
            throw new FutureVersionException();

        var data = storedVersion == version ? root.Deserialize<T>(Catalog.Json) : migrate?.Invoke(storedVersion, root);
        if (data is null || !validate(data))
            throw new InvalidDataException("数据校验失败。");
        return (data, storedVersion);
    }

    private sealed class FutureVersionException : Exception;
}

internal sealed record DesktopSettings
{
    public const int CurrentVersion = 2;
    [JsonRequired] public int SchemaVersion { get; init; } = CurrentVersion;
    public int Size { get; init; } = 100;
    public bool Topmost { get; init; } = true;
    public bool ClickThrough { get; init; }
    public ActivityLevel Activity { get; init; } = ActivityLevel.Normal;
    public bool PositionLocked { get; init; }
    public bool HasPosition { get; init; }
    public int X { get; init; }
    public int Y { get; init; }

    public static DesktopSettings? Migrate(int version, JsonElement data)
    {
        if (version != 1 || data.Deserialize<LegacySettings>(Catalog.Json) is not { } old) return null;
        return new DesktopSettings
        {
            Size = old.Size, Topmost = old.Topmost, ClickThrough = old.ClickThrough,
            Activity = old.AutoMotion ? ActivityLevel.Normal : ActivityLevel.Off,
            HasPosition = old.HasPosition, X = old.X, Y = old.Y
        };
    }

    private sealed record LegacySettings
    {
        public int SchemaVersion { get; init; }
        public int Size { get; init; } = 100;
        public bool Topmost { get; init; } = true;
        public bool ClickThrough { get; init; }
        public bool AutoMotion { get; init; } = true;
        public bool HasPosition { get; init; }
        public int X { get; init; }
        public int Y { get; init; }
    }
}
