using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class ProjectSavePath
{
    internal static string? Resolve(IWin32Window owner, string path, out string statusPrefix)
    {
        statusPrefix = "";
        if (!HighwayFiles.IsLegacyProjectPath(path)) return path;

        var destination = Path.ChangeExtension(path, HighwayFiles.ProjectExtension);
        if (File.Exists(destination) && AppMessage.Show(owner,
                $"같은 이름의 .khca26 파일이 있습니다. 덮어쓸까요?\n{destination}", "저장",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK)
            return null;

        statusPrefix = $"이전 파일을 보존하고 {Path.GetFileName(destination)}에 저장했습니다. ";
        return destination;
    }
}
