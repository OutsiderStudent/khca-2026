using System.Globalization;
using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal static class SaveLocation
{
    internal const string Setting = "files.saveLocation";
    private static long BootTime => DateTime.UtcNow.Ticks - (long)GetTickCount64() * TimeSpan.TicksPerMillisecond;
    internal static string Desktop => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    internal static string Folder
    {
        get
        {
            var saved = AppSettings.Get(Setting);
            if (Read(saved, BootTime, IsAccessible) is { } folder) return folder;
            if (!string.IsNullOrEmpty(saved)) AppSettings.Set(Setting, "");
            return Desktop;
        }
    }

    internal static void Initialize() => _ = Folder;

    internal static SaveFileDialog CreateDialog(string filter, string extension, string fileName = "") =>
        new() { Filter = filter, DefaultExt = extension, FileName = fileName, InitialDirectory = Folder };

    internal static FolderBrowserDialog CreateBatchDialog(string tool) => new()
    {
        Description = $"분석할 {tool} 파일이 있는 폴더",
        UseDescriptionForTitle = true,
        InitialDirectory = Folder,
    };

    internal static void RememberFile(string path)
    {
        if (Path.GetDirectoryName(Path.GetFullPath(path)) is { } folder) RememberFolder(folder);
    }

    internal static void RememberFolder(string folder)
    {
        if (Path.IsPathFullyQualified(folder) && Directory.Exists(folder))
            AppSettings.Set(Setting, Encode(BootTime, folder));
    }

    internal static string Encode(long bootTime, string folder) =>
        string.Create(CultureInfo.InvariantCulture, $"{bootTime}|{folder}");

    internal static string? Read(string? saved, long bootTime, Func<string, bool> isAccessible)
    {
        if (string.IsNullOrEmpty(saved)) return null;
        var delimiter = saved.IndexOf('|');
        if (delimiter <= 0 ||
            !long.TryParse(saved.AsSpan(0, delimiter), NumberStyles.None, CultureInfo.InvariantCulture, out var boot) ||
            boot < bootTime - 5 * TimeSpan.TicksPerSecond || boot > bootTime + 5 * TimeSpan.TicksPerSecond) return null;
        var folder = saved[(delimiter + 1)..];
        return Path.IsPathFullyQualified(folder) && isAccessible(folder) ? folder : null;
    }

    private static bool IsAccessible(string folder)
    {
        try
        {
            using var entries = Directory.EnumerateFileSystemEntries(folder).GetEnumerator();
            _ = entries.MoveNext();
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern ulong GetTickCount64();
}
