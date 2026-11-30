using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private void CompareKhcsTiming(bool useRecordedBranches = false) => Guard(() =>
    {
        var input = ReadInput();
        var comparison = SignalAnalysis.CompareKhcsFixedTiming(input, useRecordedBranches: useRecordedBranches);
        using var dialog = BuildKhcsTimingComparison(input, comparison, useRecordedBranches);
        DesktopTheme.Apply(dialog);
        if (dialog.ShowDialog(this) == DialogResult.OK &&
            dialog.Tag is SignalKhcsFixedTimingComparison { CandidateInput: { } candidate, Candidate: { } result })
            ApplySignalTiming(candidate, result, khcsTimingSummary: true, recordedBranches: useRecordedBranches);
    });

    private static Form BuildKhcsTimingComparison(SignalInput input, SignalKhcsFixedTimingComparison comparison, bool useRecordedBranches)
    {
        var dialog = new Form
        {
            Text = useRecordedBranches ? "신호 최적화 · KHCS 기종점 반영 고정 주기" : "신호 최적화 · KHCS 베타 고정 주기",
            ClientSize = new Size(760, 540), MinimumSize = new Size(655, 440),
            StartPosition = FormStartPosition.CenterParent, MinimizeBox = false,
        };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.AutoSize));
        var minimumFirst = new CheckBox { Text = "최소녹색 우선 배분", AutoSize = true };
        var options = Stack();
        options.Controls.Add(minimumFirst);
        if (useRecordedBranches && input.Approaches.Any(approach => approach.BranchDemand is not null))
            options.Controls.Add(Note("직접 입력한 분기 교통량을 KHCS 기종점 방식으로 계산합니다. 프로젝트의 교통량과 차로 표기는 보존합니다."));
        layout.Controls.Add(options);

        var summary = ResultTable("교차로 비교", ["구분", "신호 주기 (초)", "평균제어지체 (초/대)", "서비스수준"],
            [["현재안", "", "", ""], ["후보안", "", "", ""]]);
        var summaryGrid = summary.Controls.OfType<DataGridView>().Single();
        layout.Controls.Add(summary);
        var phaseGrid = ResultGrid(["현시", "교통량비", "현재 녹색 (초)", "후보 녹색 (초)", "최소녹색 (초)"], []);
        var approachGrid = ResultGrid(["접근로", "현재 지체 (초/대)", "후보 지체 (초/대)", "증감 (초/대)"], []);
        var details = new TabControl { Dock = DockStyle.Fill };
        details.TabPages.Add(new TabPage("현시별 비교") { Controls = { phaseGrid } });
        details.TabPages.Add(new TabPage("접근로별 비교") { Controls = { approachGrid } });
        var crossings = input.Approaches.Where(approach => approach.RightTiming is not null || approach.UTurnTiming is not null).ToArray();
        DataGridView? crossingGrid = null;
        if (crossings.Length > 0)
        {
            crossingGrid = ResultGrid(["접근로", "현재 시작 (초)", "후보 시작 (초)", "현재 지속 (초)", "후보 지속 (초)"], []);
            details.TabPages.Add(new TabPage("보행녹색 비교") { Controls = { crossingGrid } });
        }
        layout.Controls.Add(details);

        var message = Note("");
        layout.Controls.Add(message);
        var apply = new Button { Text = "신호 현시 적용", DialogResult = DialogResult.OK, AutoSize = true };
        var close = new Button { Text = "닫기", DialogResult = DialogResult.Cancel, AutoSize = true };
        var buttons = Bar();
        buttons.FlowDirection = FlowDirection.RightToLeft;
        buttons.Controls.Add(close);
        buttons.Controls.Add(apply);
        layout.Controls.Add(buttons);
        dialog.AcceptButton = apply;
        dialog.CancelButton = close;
        dialog.Controls.Add(layout);

        void Render(SignalKhcsFixedTimingComparison selected)
        {
            dialog.Tag = selected;
            var candidate = selected.Candidate;
            SetSummary(0, selected.Original);
            SetSummary(1, candidate);
            phaseGrid.Rows.Clear();
            approachGrid.Rows.Clear();
            for (var index = 0; index < input.Stages.Count; index++)
            {
                var phase = selected.PhaseInputs[index];
                phaseGrid.Rows.Add(index + 1, phase.CriticalFlowRatio.ToString("0.0000"),
                    Display(input.Stages[index].Green), selected.Allocation.Greens[index], Display(phase.MinimumGreen));
            }
            foreach (var before in selected.Original.Approaches)
            {
                var after = candidate?.Approaches.Single(approach => approach.Direction == before.Direction);
                approachGrid.Rows.Add(ApproachName(before), Display(before.Delay), Display(after?.Delay), Display(after?.Delay - before.Delay));
            }
            if (crossingGrid is not null)
            {
                crossingGrid.Rows.Clear();
                foreach (var crossing in crossings)
                {
                    var after = selected.CandidateInput?.Approaches.Single(approach => approach.Direction == crossing.Direction);
                    crossingGrid.Rows.Add(SignalDrawingMap.DirectionLabel(crossing.Direction),
                        Display(crossing.RightTiming?.PedestrianGreenStart ?? crossing.UTurnTiming?.PedestrianGreenStart),
                        Display(after?.RightTiming?.PedestrianGreenStart ?? after?.UTurnTiming?.PedestrianGreenStart),
                        Display(crossing.RightTiming?.PedestrianGreenDuration ?? crossing.UTurnTiming?.PedestrianGreenDuration),
                        Display(after?.RightTiming?.PedestrianGreenDuration ?? after?.UTurnTiming?.PedestrianGreenDuration));
                }
            }
            apply.Enabled = candidate is not null;
            message.Text = selected.AnalysisError ?? (!selected.Allocation.Feasible
                ? "이 배분안은 최소녹색을 충족하지 못합니다."
                : candidate?.Delay is double delay && selected.Original.Delay is double original && delay > original + 1e-8
                    ? "후보의 교차로 평균지체가 현재안보다 큽니다." : "");
            message.Visible = message.Text.Length > 0;
        }

        void SetSummary(int row, SignalResult? result)
        {
            summaryGrid[1, row].Value = Display(result?.Cycle);
            summaryGrid[2, row].Value = Display(result?.Delay);
            summaryGrid[3, row].Value = result?.Los ?? "—";
        }

        minimumFirst.CheckedChanged += (_, _) =>
        {
            try
            {
                Render(minimumFirst.Checked ? SignalAnalysis.CompareKhcsFixedTiming(input, prioritizeMinimumGreen: true,
                    useRecordedBranches: useRecordedBranches) : comparison);
            }
            catch (InvalidDataException error)
            {
                dialog.Tag = null;
                apply.Enabled = false;
                SetSummary(1, null);
                phaseGrid.Rows.Clear();
                approachGrid.Rows.Clear();
                crossingGrid?.Rows.Clear();
                message.Text = error.Message;
                message.Visible = true;
            }
        };
        Render(comparison);
        return dialog;
    }
}
