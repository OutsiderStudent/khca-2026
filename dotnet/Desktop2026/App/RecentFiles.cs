using System.Text;

namespace Khcm.Desktop;

// Recently opened or saved analysis files, kept per Windows user in %AppData%\KHCA 2026\recent.txt
// (one full path per line, newest first). Every disk access is best effort: a locked, read-only or
// roaming profile must never stop an analysis from opening or saving, so failures only mean the list
// is not remembered after the program closes. Call from the UI thread only.
internal static class RecentFiles
{
    internal const int Limit = 10;

    private static readonly string StorePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Program.ProductName, "recent.txt");
    private static List<string>? items;

    internal static event EventHandler? Changed;
    internal static event Action<string>? Added;

    internal static IReadOnlyList<string> Items => items ??= Load();

    internal static void AddOpened(string path)
    {
        if (Normalize(path) is not { } full) return;
        SaveLocation.RememberFile(full);
        Add(full);
    }

    // Moves the file to the top of the list. Files that are not analysis files, and null (an imported
    // or unsaved analysis has no project path), are ignored.
    internal static void Add(string? path)
    {
        if (Normalize(path) is not { } full) return;
        Added?.Invoke(full);
        var list = items ??= Load();
        if (list.Count > 0 && Same(list[0], full)) return;
        list.RemoveAll(existing => Same(existing, full));
        list.Insert(0, full);
        if (list.Count > Limit) list.RemoveRange(Limit, list.Count - Limit);
        Save();
    }

    internal static void Remove(string path)
    {
        var list = items ??= Load();
        if (list.RemoveAll(existing => Same(existing, path)) > 0) Save();
    }

    internal static void Clear()
    {
        var list = items ??= Load();
        if (list.Count == 0) return;
        list.Clear();
        Save();
    }

    private static string? Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            var full = Path.GetFullPath(path);
            var extension = Path.GetExtension(full);
            return extension.Equals(".khca26", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".khcm26", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".igr3", StringComparison.OrdinalIgnoreCase) || extension.Equals(".khcs", StringComparison.OrdinalIgnoreCase) ? full : null;
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static List<string> Load()
    {
        var list = new List<string>();
        try
        {
            foreach (var line in File.ReadAllLines(StorePath, Encoding.UTF8))
                if (Normalize(line.Trim()) is { } full && !list.Exists(existing => Same(existing, full)))
                    list.Add(full);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // No list yet, or it cannot be read: start empty.
        }
        if (list.Count > Limit) list.RemoveRange(Limit, list.Count - Limit);
        return list;
    }

    private static void Save()
    {
        Changed?.Invoke(null, EventArgs.Empty);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
            // Write beside the list and swap it in, so a crash never leaves a half-written file.
            var temporary = StorePath + ".tmp";
            File.WriteAllLines(temporary, items!, new UTF8Encoding(false));
            File.Move(temporary, StorePath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // Keep the in-memory list for this session.
        }
    }
}
