using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureMotionReview(WorkspaceWindow workspace, string folder, StringBuilder log)
    {
        workspace.Size = new Size(1280, 800);
        workspace.Activate();
        Cursor.Position = new Point(workspace.Right + 8, workspace.Bottom + 8);
        workspace.SnapshotTargets().Single(target => target.Name == nameof(PedestrianWindow)).Open();
        var active = workspace.ActiveAnalysis ?? throw new InvalidOperationException("보행자시설을 열 수 없습니다.");
        var examples = workspace.SnapshotToolbar()!.Items.OfType<ToolStripDropDownItem>()
            .Single(item => item.Text?.Contains("편람 예제", StringComparison.Ordinal) == true && item.HasDropDownItems);
        var tabs = Member<TabControl>(active, "mainTabs");
        var people = Member<(Label Caption, TextBox Box)>(active, "people").Box;
        var run = workspace.SnapshotCommand("분석 실행") ?? throw new InvalidOperationException("분석 실행 명령이 없습니다.");
        var previous = AppSettings.ReduceMotion;
        using var frames = File.CreateText(Path.Combine(folder, "frames.tsv"));
        frames.AutoFlush = true;
        frames.WriteLine("파일\t경과 ms\t모션 사용 가능");
        try
        {
            foreach (var reduced in new[] { false, true })
            {
                AppSettings.ReduceMotion = reduced;
                var mode = reduced ? "reduced" : "default";
                examples.DropDownItems[0].PerformClick();
                tabs.SelectedIndex = 0;
                tabs.Focus();
                await Task.Delay(450);
                if (!people.Visible) throw new InvalidOperationException("보행량 입력칸이 보이지 않습니다.");
                var elapsed = Stopwatch.StartNew();
                if (!people.Focus()) throw new InvalidOperationException("보행량 입력칸에 초점을 줄 수 없습니다.");
                SaveFrame($"focus-{mode}-start", elapsed);
                await Task.Delay(45);
                SaveFrame($"focus-{mode}-middle", elapsed);
                await Task.Delay(125);
                SaveFrame($"focus-{mode}-end", elapsed);

                var volume = decimal.Parse(people.Text, NumberStyles.Number, CultureInfo.CurrentCulture);
                people.Text = (volume + 360).ToString(CultureInfo.CurrentCulture);
                var before = AnalysisPresentation.Get(active)?.ResultVersion ?? 0;
                elapsed.Restart();
                run.PerformClick();
                if ((AnalysisPresentation.Get(active)?.ResultVersion ?? 0) <= before)
                    throw new InvalidOperationException("강조 캡처를 위한 재분석에 실패했습니다.");
                elapsed.Restart();
                SaveFrame($"result-change-{mode}-start", elapsed);
                await Task.Delay(500);
                SaveFrame($"result-change-{mode}-middle", elapsed);
                await Task.Delay(1100);
                SaveFrame($"result-change-{mode}-end", elapsed);
            }
        }
        finally { AppSettings.ReduceMotion = previous; }

        void SaveFrame(string label, Stopwatch time)
        {
            frames.WriteLine(FormattableString.Invariant($"{label}.png\t{time.Elapsed.TotalMilliseconds:0.0}\t{MotionClock.Allowed}"));
            Save(workspace, folder, label, log);
        }
    }
}
