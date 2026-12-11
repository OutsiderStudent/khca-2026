using System.Text;

namespace Khcm.Desktop;

// Per-user program settings in %AppData%\KHCA 2026\settings.ini, one "key=value" per line.
// Like RecentFiles, every disk access is best effort: when the file cannot be read or written the
// defaults apply and the program keeps working. Call from the UI thread only.
internal static class AppSettings
{
    private static readonly string StorePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Program.ProductName, "settings.ini");
    private static Dictionary<string, string>? values;

    // Looks for a new version in the background each time the program starts.
    internal static bool CheckUpdatesOnStart
    {
        get => Get("update.check") != "0";
        set => Set("update.check", value ? "1" : "0");
    }

    internal static event Action? MotionPreferenceChanged;

    internal static bool ReduceMotion
    {
        get => Get("appearance.reduceMotion") == "1";
        set
        {
            if (ReduceMotion == value) return;
            Set("appearance.reduceMotion", value ? "1" : "0");
            MotionPreferenceChanged?.Invoke();
        }
    }

    internal static string? Get(string key) => (values ??= Load()).TryGetValue(key, out var value) ? value : null;

    internal static void Set(string key, string value)
    {
        var all = values ??= Load();
        if (all.TryGetValue(key, out var current) && current == value) return;
        all[key] = value;
        Save(all);
    }

    private static Dictionary<string, string> Load()
    {
        var all = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            foreach (var line in File.ReadAllLines(StorePath, Encoding.UTF8))
            {
                var split = line.IndexOf('=');
                if (split > 0) all[line[..split].Trim()] = line[(split + 1)..].Trim();
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // No settings yet, or they cannot be read: use the defaults.
        }
        return all;
    }

    private static void Save(Dictionary<string, string> all)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
            var temporary = StorePath + ".tmp";
            File.WriteAllLines(temporary, all.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => $"{pair.Key}={pair.Value}"), new UTF8Encoding(false));
            File.Move(temporary, StorePath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // Keep the value for this session only.
        }
    }
}
