using System.Security;
using Microsoft.Win32;

namespace Khcm.Desktop;

internal static class SaveLocation
{
    // 이전 beta가 남긴 부팅 시각 방식의 설정 값입니다. 시작할 때 비웁니다.
    internal const string Setting = "files.saveLocation";
    // 휘발성 키는 로그오프·종료(빠른 시작 포함) 때 Windows가 지우고, 앱을 다시 실행해도 유지됩니다.
    // Software 바로 아래에 두어 설치 프로그램의 영구 키에 휘발성 부모가 생기지 않게 합니다.
    internal const string SessionKey = @"Software\KHCA 2026 Session";
    private const string FolderValue = "SaveFolder";
    internal static string Desktop => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    internal static string Folder
    {
        get
        {
            var saved = ReadSession();
            if (saved is not null && Path.IsPathFullyQualified(saved) && IsAccessible(saved)) return saved;
            if (saved is not null) Clear();
            return Desktop;
        }
    }

    internal static void Initialize()
    {
        if (!string.IsNullOrEmpty(AppSettings.Get(Setting))) AppSettings.Set(Setting, "");
        _ = Folder;
    }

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
        if (!Path.IsPathFullyQualified(folder) || !Directory.Exists(folder)) return;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(SessionKey, writable: true, RegistryOptions.Volatile);
            key.SetValue(FolderValue, folder, RegistryValueKind.String);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            UnhandledErrors.WriteAppError(error);
        }
    }

    internal static void Clear()
    {
        try { Registry.CurrentUser.DeleteSubKeyTree(SessionKey, throwOnMissingSubKey: false); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            UnhandledErrors.WriteAppError(error);
        }
    }

    private static string? ReadSession()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(SessionKey);
            return key?.GetValue(FolderValue) as string is { Length: > 0 } folder ? folder : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            return null;
        }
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
}
