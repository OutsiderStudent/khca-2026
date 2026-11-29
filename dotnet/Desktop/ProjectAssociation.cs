using System.Runtime.InteropServices;
using Microsoft.Win32;
using Khcm.LegacyFiles;

namespace Khcm.Desktop;

internal static partial class ProjectAssociation
{
    private const string ProgId = "KHCM.2013.AnalysisProject";

    internal static void Register()
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("실행 파일 위치를 찾을 수 없습니다.");
        using var classes = Registry.CurrentUser.CreateSubKey(@"Software\Classes");
        using (var app = classes.CreateSubKey(ProgId))
        {
            app.SetValue("", "KHCM 2013 분석 프로젝트");
            using var icon = app.CreateSubKey("DefaultIcon");
            icon.SetValue("", $"\"{executable}\",0");
            using var command = app.CreateSubKey(@"shell\open\command");
            command.SetValue("", $"\"{executable}\" \"%1\"");
        }
        using (var extension = classes.CreateSubKey(AnalysisProjectFile.Extension))
        {
            if (string.IsNullOrEmpty(extension.GetValue("") as string))
                extension.SetValue("", ProgId);
            using var openWith = extension.CreateSubKey("OpenWithProgids");
            openWith.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
        }
        NotifyShell(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
    }

    [LibraryImport("shell32.dll", EntryPoint = "SHChangeNotify")]
    private static partial void NotifyShell(uint eventId, uint flags, IntPtr item1, IntPtr item2);
}
