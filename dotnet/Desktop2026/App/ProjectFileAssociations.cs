using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;

namespace Khcm.Desktop;

internal static class ProjectFileAssociations
{
    private const string Capabilities = @"Software\KHCA\2026\Capabilities";

    internal static void Register()
    {
        var executable = Environment.ProcessPath;
        if (!string.Equals(Path.GetFileName(executable), "KHCA-2026.exe", StringComparison.OrdinalIgnoreCase)) return;

        try
        {
            using var currentUser = Registry.CurrentUser;
            var changed = false;

            RegisterType(".khca26", "KHCA.2026.Project", "KHCA 2026 분석 프로젝트");
            RegisterType(".khcm26", "KHCA.2026.Project", "KHCA 2026 분석 프로젝트");
            RegisterType(".khcs", "KHCA.2026.Exchange", "KHCS 분석 파일");
            SetValue(Capabilities, "ApplicationName", Program.ProductName);
            SetValue(Capabilities, "ApplicationDescription", "2026 도로용량편람 분석 프로젝트 및 KHCS 분석 파일 열기");
            SetValue(@"Software\RegisteredApplications", Program.ProductName, Capabilities);

            if (changed)
                SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); // SHCNE_ASSOCCHANGED

            void RegisterType(string extension, string progId, string description)
            {
                var typeKey = $@"Software\Classes\{progId}";
                SetValue(typeKey, "", description);
                SetValue(typeKey + @"\DefaultIcon", "", $"\"{executable}\",0");
                SetValue(typeKey + @"\shell\open\command", "", $"\"{executable}\" \"%1\"");
                SetValue($@"Software\Classes\{extension}\OpenWithProgids", progId, "");
                SetValue(Capabilities + @"\FileAssociations", extension, progId);

                // Read the merged association first. Leave both existing defaults and Explorer's UserChoice alone.
                using var existing = Registry.ClassesRoot.OpenSubKey(extension);
                if (existing?.GetValue("") is null or "")
                    SetValue($@"Software\Classes\{extension}", "", progId);
            }

            void SetValue(string path, string name, string value)
            {
                using var key = currentUser.CreateSubKey(path);
                if (key.GetValue(name) as string == value && key.GetValueKind(name) == RegistryValueKind.String) return;
                key.SetValue(name, value, RegistryValueKind.String);
                changed = true;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            // The portable app can still open files when a managed Windows account restricts registration.
        }
    }

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(uint eventId, uint flags, IntPtr first, IntPtr second);
}
