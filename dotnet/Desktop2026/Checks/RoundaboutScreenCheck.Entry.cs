using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class RoundaboutScreenCheck
{
    private static void CheckVerifiedEntryPoints(string folder, Action<bool, string> require)
    {
        const string unverified = "(검증 전)";
        var example = RoundaboutExamples.Load(1);
        var recent = Path.Combine(folder, "verified-recent.khcm26");
        var native = Path.Combine(folder, "verified-native.khca26");
        var official = Path.Combine(folder, "verified-official.khcs");
        RoundaboutFiles.Write(recent, example);
        RoundaboutFiles.Write(native, example);
        RoundaboutFiles.WriteOfficial(official, example);
        var previousFiles = RecentFiles.Items.ToArray();
        var previousMessages = AppMessage.Automatic;
        var notices = new List<string>();
        try
        {
            RecentFiles.Clear();
            RecentFiles.Add(recent);
            AppMessage.Automatic = (message, buttons) =>
            {
                notices.Add(message);
                return buttons == MessageBoxButtons.YesNoCancel ? DialogResult.No : DialogResult.OK;
            };
            using var windows = new AnalysisWindows();
            windows.Start(null);
            var workspace = (WorkspaceWindow)windows.MainForm!;
            var targets = workspace.SnapshotTargets().ToArray();
            require(targets.Single(tool => tool.Name == nameof(RoundaboutWindow)).Title == "회전교차로" &&
                targets.Single(tool => tool.Name == nameof(HighwayWindow)).Title == "고속도로 기본구간" &&
                targets.Single(tool => tool.Name == nameof(ConnectorWindow)).Title.Contains(unverified),
                "도구 목록의 회전교차로와 미검증 도구 표시");
            var recentButton = DesktopTheme.Descendants(workspace).OfType<Button>()
                .Single(button => button.AccessibleName == "최근 파일 verified-recent.khcm26");
            require(recentButton.Parent?.AccessibleName == "회전교차로", "최근 파일 목록의 회전교차로 표시");
            var area = Screen.FromControl(workspace).WorkingArea;
            var size = new Size(1024, 720);
            var capture = area.Width >= size.Width && area.Height >= size.Height;
            if (capture) workspace.Bounds = new Rectangle(area.Location, size);
            CaptureDesktop(workspace, folder, size, "verified-entry", "01-tool-list", capture);

            recentButton.PerformClick();
            CheckRoundabout("최근 파일");
            CaptureDesktop(workspace, folder, size, "verified-entry", "02-open-recent", capture);
            workspace.NewDocument();
            CheckRoundabout("새 분석");
            var examples = (ToolStripDropDownItem)workspace.SnapshotCommand("편람 예제")!;
            examples.DropDownItems[0].PerformClick();
            CheckRoundabout("편람 예제");
            windows.Start(native);
            CheckRoundabout(".khca26 열기");
            windows.Start(official);
            CheckRoundabout(".khcs 열기");
            CaptureDesktop(workspace, folder, size, "verified-entry", "03-open-khcs", capture);

            targets.Single(tool => tool.Name == nameof(ConnectorWindow)).Open();
            require(workspace.ActiveAnalysis is ConnectorWindow && notices.Count == 1 &&
                notices[0].Contains("검증이 끝나지", StringComparison.Ordinal), "미검증 연결로 접속부 안내 유지");

            var navigation = DesktopTheme.Descendants(workspace).OfType<TreeView>()
                .Single(tree => tree.Nodes.Find(nameof(RoundaboutWindow), searchAllChildren: true).Length == 1);
            using var chooser = new AnalysisToolDialog(navigation.Nodes);
            var choices = DesktopTheme.Descendants(chooser).OfType<AnalysisToolDialog.ToolButton>().ToArray();
            require(choices.Any(button => button.Text == "회전교차로") &&
                choices.Any(button => button.Text.StartsWith("연결로 접속부", StringComparison.Ordinal) &&
                    button.Text.Contains(unverified)), "새 분석 선택의 회전교차로와 미검증 도구 표시");

            void CheckRoundabout(string route) => require(workspace.ActiveAnalysis is RoundaboutWindow &&
                !notices.Any(message => message.Contains("검증이 끝나지", StringComparison.Ordinal)),
                $"회전교차로 {route} 검증 전 안내 없음");
        }
        finally
        {
            AppMessage.Automatic = previousMessages;
            RecentFiles.Clear();
            foreach (var file in previousFiles.Reverse()) RecentFiles.Add(file);
        }
    }
}
