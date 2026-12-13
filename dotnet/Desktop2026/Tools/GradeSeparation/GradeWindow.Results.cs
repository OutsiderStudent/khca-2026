using Khcm.Edition2026.GradeSeparation;

namespace Khcm.Desktop;

internal sealed partial class GradeWindow
{
    internal Result AnalyzeModel()
    {
        var outcome = Screening.Calculate(ReadModel().Input);
        return outcome.Value ?? throw new ArgumentException(outcome.Error);
    }

    private void Analyze()
    {
        var model = ReadModel();
        var outcome = Screening.Calculate(model.Input);
        var result = outcome.Value ?? throw new ArgumentException(outcome.Error);
        var chart = result.Aggregate;
        var group = result.Plan?.Groups.MaxBy(g => g.Shortage);
        var metrics = new (string, string)[] {
            ("도표 판정", chart?.Grade.ToString() ?? "—"),
            ("F / 기준 1", chart == null ? "—" : Screening.Up(chart.F, 4)),
            ("H / 기준 1", chart == null ? "—" : Screening.Up(chart.H, 4)),
            ("임계 차로군 · 부족", group == null ? "—" : $"{group.Id} · {group.DisplayShortage} 초")
        };
        while (cards.Controls.Count > 0) cards.Controls[0].Dispose();
        cards.Controls.Add(AnalysisPresentation.Cards(metrics));
        ShowCorrection();
        reason.Text = string.Join(" · ", new[] { result.Kind == Decision.Deferred ? "전제 미확인 — 판정 보류" : "",
            result.Reason, correction.Text, model.Notice, string.Join(" · ", result.Warnings) }.Where(x => !string.IsNullOrEmpty(x)));
        reason.MaximumSize = new Size(Math.Max(100, tabs.ClientSize.Width - 30), 0);
        plot.Pair = chart?.Governing.OrderByDescending(p => p.H).First();
        decisive.Arms = new(diagram.Arms);
        decisive.Highlight = plot.Pair is { } pair ? [pair.First.Code,pair.Second.Code] : [];
        decisive.Invalidate();
        illustrations.Visible = chart != null;
        plot.Invalidate();
        results.Rows.Clear();
        results.Columns.Clear();
        if (result.Plan is { } review)
        {
            Columns(results, "차로군", "필요 (초)", "확보 (초)", "부족 (초)");
            foreach (var g in review.Groups) results.Rows.Add(g.Id, Screening.Up(g.Required, 2), g.Available, g.DisplayShortage);
        }
        else
        {
            Columns(results, "방위·차로", "포화교통류율", "용량", "수요", "포화도");
            foreach (var a in model.Input.Arms)
            {
                var s = model.Input.Settings;
                var green = ((int)a.Code - (int)model.Input.Arms[0].Code) % 4 == 0 ? s.FirstGreen : s.SecondGreen;
                if (a.LaneFlows.IsEmpty && a.Lanes > 1 || a.Factors.DirectProduct != null)
                {
                    results.Rows.Add(a.Code, "—", "—", a.Traffic.Q, "차로별 자료 없음");
                    continue;
                }
                int i = 0;
                foreach (var t in a.LaneFlows.IsEmpty ? new[] { a.Traffic } : a.LaneFlows.ToArray())
                {
                    var label = $"{a.Code} {++i}";
                    if (t.Q == 0) { results.Rows.Add(label, "—", "—", 0, "—"); continue; }
                    var lane = LaneCheck.Calculate(t, a.Factors, s.Cycle, green, 1);
                    results.Rows.Add(label, Math.Floor(lane.Saturation).ToString("N0"), Math.Floor(lane.Capacity).ToString("N0"),
                        lane.Demand, Screening.Up(lane.Ratio, 3));
                }
            }
        }
        AnalysisPresentation.Set(this, chart?.Grade.ToString(), result.Reason, metrics);
        status.Text = chart == null ? result.Reason : "도표 판정 · 차로별 검토 PHF 1.00";
        tabs.SelectedIndex = 1;
    }
}
