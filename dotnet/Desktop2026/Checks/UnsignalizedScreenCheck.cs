using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class UnsignalizedScreenCheck
{
    // The screen rounds down to one decimal place. Verification2026 checks the underlying values.
    private static readonly (string Adjusted, string Label, string Value, string Grade, string Notice)[] Examples =
    [
        ("929.6", "최대 운영지체 (초/대)", "10.0", "B", "최대 운영지체 차로군 기준"),
        ("1,222.2", "최대 운영지체 (초/대)", "15.4", "C", "최대 운영지체 차로군 기준"),
        ("775.8", "상충횟수 (회/시)", "116.9", "C", "상충횟수 기준 등급 B"),
    ];

    internal static int Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "log.txt")) { AutoFlush = true };
        var messages = new List<(string Text, MessageBoxButtons Buttons)>();
        var originalAnswer = AppMessage.Automatic;
        AppMessage.Automatic = (text, buttons) =>
        {
            messages.Add((text, buttons));
            return buttons == MessageBoxButtons.YesNoCancel ? DialogResult.No
                : buttons == MessageBoxButtons.OK ? DialogResult.OK : DialogResult.Cancel;
        };
        try
        {
            using var context = new AnalysisWindows();
            context.ShowUnsignalized();
            var workspace = (WorkspaceWindow)context.MainForm!;
            var junction = (UnsignalizedWindow)workspace.ActiveAnalysis!;
            var fileMenu = workspace.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "파일");
            var toolbar = workspace.SnapshotToolbar()!;
            var examples = toolbar.Items.OfType<ToolStripDropDownButton>().Single(item => item.Text == "편람 예제");
            var tabs = DesktopTheme.Descendants(junction).OfType<TabControl>().Single();
            var traffic = DesktopTheme.Descendants(tabs.TabPages[0]).OfType<DataGridView>().Single();
            Require(messages.Count == 1 && messages[0].Text.Contains("완성 및 검증이 끝나지 않았습니다.", StringComparison.Ordinal),
                "비신호교차로를 열면 검증 안내 표시");
            Require(workspace.SnapshotTargets().Single(tool => tool.Name == nameof(UnsignalizedWindow)).Title == "비신호교차로(검증 전)",
                "탐색 목록에는 검증 전 표시");
            Require(!MotionClock.Enabled, "화면 전환 모션 꺼짐");

            workspace.WindowState = FormWindowState.Normal;
            workspace.Location = Point.Empty;
            foreach (var size in new[] { new Size(1024, 720), new Size(800, 600) })
            {
                workspace.Size = size;
                for (var i = 0; i < Examples.Length; i++)
                {
                    examples.DropDownItems[i].PerformClick();
                    Application.DoEvents();
                    var expected = Examples[i];
                    var summary = AnalysisPresentation.Get(junction)!;
                    log.WriteLine(string.Join(" · ", summary.Metrics.Select(metric => $"{metric.Label}={metric.Value}")));
                    Require(summary.Grade == expected.Grade && summary.Basis == "2026 도로용량편람" &&
                        summary.Metrics.Contains((expected.Label, expected.Value)) &&
                        summary.Metrics.Contains(("보정교통량 (pcph)", expected.Adjusted)),
                        $"{size.Width}px 예제 {i + 1}의 보정교통량·판정 지표·서비스수준");
                    var labels = DesktopTheme.Descendants(tabs.SelectedTab!).OfType<Label>().ToArray();
                    Require(tabs.SelectedTab!.Text == "분석 결과" && labels.Any(label => label.Text == expected.Value) &&
                        labels.Any(label => label.Text.Contains(expected.Notice, StringComparison.Ordinal)),
                        $"{size.Width}px 예제 {i + 1}의 결과 카드와 안내 문구");
                    Save(workspace, folder, $"unsignalized-example-{i + 1}-{size.Width}");
                }

                examples.DropDownItems[0].PerformClick();
                tabs.SelectedIndex = 0;
                Application.DoEvents();
                var disabled = traffic.Rows.Cast<DataGridViewRow>().Where(row => row.Visible)
                    .SelectMany(row => row.Cells.Cast<DataGridViewCell>())
                    .First(cell => cell.ColumnIndex is >= 2 and < 8 && cell.ReadOnly);
                Require(disabled.Style.BackColor == (DesktopTheme.CustomColors ? DesktopTheme.DisabledFill : SystemColors.Control) &&
                    disabled.Style.ForeColor == (DesktopTheme.CustomColors ? DesktopTheme.DisabledText : SystemColors.GrayText),
                    $"{size.Width}px 3지 교통량 비활성 칸의 공통 테마");
                Require(junction.HandleShortcut(Keys.F5) && tabs.SelectedTab!.Text == "분석 결과",
                    $"{size.Width}px F5 분석 실행");
            }

            var sheet = GenericAnalysisSheet.Build(junction, workspace.ToolTitle(typeof(UnsignalizedWindow)), "");
            Require(sheet.Title == "비신호교차로 분석", "범용 분석지 제목에서 검증 상태 분리");

            // The format-loss prompt lets both conversion entry points be verified without opening a save dialog.
            examples.DropDownItems[1].PerformClick();
            tabs.SelectedIndex = 0;
            traffic.Rows[(int)Approach.East].Cells[8].Value = "1";
            var convert = toolbar.Items.OfType<ToolStripButton>().Single(item => item.Text == Program.ConvertKhcsCommand);
            messages.Clear();
            convert.PerformClick();
            fileMenu.ShowDropDown();
            var menuConvert = fileMenu.DropDownItems.OfType<ToolStripMenuItem>()
                .Single(item => item.Text == Program.ConvertKhcsCommand);
            Require(menuConvert.Enabled, "파일 메뉴의 KHCS 변환 명령 활성");
            menuConvert.PerformClick();
            fileMenu.HideDropDown();
            Require(messages.Count == 2 && messages.All(message => message.Buttons == MessageBoxButtons.OKCancel &&
                message.Text.Contains("오른쪽 차로 직진 관측값", StringComparison.Ordinal)),
                "툴바와 파일 메뉴 모두 실제 KHCS 변환 명령 실행");

            junction.Close();
            Application.DoEvents();
            Require(DesktopTheme.Descendants(workspace).OfType<Label>().Any(label =>
                label.Visible && label.Text == "비신호교차로 · 새 분석 또는 파일 열기"),
                "마지막 탭을 닫으면 빈 작업 화면에 도구 이름 표시");
            return 0;
        }
        catch (Exception error)
        {
            log.WriteLine(error);
            return 1;
        }
        finally
        {
            AppMessage.Automatic = originalAnswer;
        }

        void Require(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
            log.WriteLine($"통과: {description}");
        }
    }

    private static void Save(Form workspace, string folder, string name)
    {
        workspace.Refresh();
        using var bitmap = new Bitmap(workspace.Width, workspace.Height);
        workspace.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        bitmap.Save(Path.Combine(folder, name + ".png"));
    }
}
