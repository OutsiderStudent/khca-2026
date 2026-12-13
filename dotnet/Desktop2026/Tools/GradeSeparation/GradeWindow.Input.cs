using Khcm.Edition2026.GradeSeparation;
using Route = Khcm.Edition2026.GradeSeparation.Route;

namespace Khcm.Desktop;

internal sealed partial class GradeWindow
{
    private static double[] Values(Assumptions s) =>
        [s.Cycle, s.FirstGreen, s.SecondGreen, s.PerLane, s.RightPerGreenHour, s.LeftPerCycle, s.Use];

    private void Mark(int i)
    {
        var row = settings.Rows[i];
        var same = double.TryParse(row.Cells[1].Value?.ToString(), out var n) && n == Values(Assumptions.Example)[i];
        row.Cells[2].Value = same ? "(가정)" : "(입력)";
        row.Cells[2].Style.ForeColor = same ? DesktopTheme.Muted : DesktopTheme.Accent;
    }

    internal void LoadModel(GradeProject model, string? path, bool modified)
    {
        loading = true;
        try
        {
            original = model;
            DocumentPath = path;
            var data = model.Input;
            var p = data.Conditions;
            var flags = new[] { p.Regular, p.TwoAxes, p.OpposingTraffic, p.SeparateTurns };
            for (int i = 0; i < flags.Length; i++) conditions[i].Checked = flags[i];
            evidence.Enabled = data.Plan != null;
            evidence.Text = data.Plan?.ConcurrentEvidence ?? "";
            traffic.Rows.Clear();
            foreach (var arm in data.Arms)
            {
                var v = arm.Traffic;
                var f = arm.Factors;
                var standard = f.Road == 1 && f.Left == 1.08 && f.Right == 1.2;
                var index = traffic.Rows.Add(arm.Code, arm.Lanes, v.Left.Vehicles - v.Left.Heavy, v.Left.Heavy,
                    v.Through.Vehicles - v.Through.Heavy, v.Through.Heavy, v.Right.Vehicles - v.Right.Heavy, v.Right.Heavy,
                    f.DirectProduct != null ? "직접" : standard ? "자동" : "저장 보정", standard ? "3" : "", standard ? "0" : "",
                    "", f.DirectProduct, f.Source);
                traffic.Rows[index].Tag = arm;
            }
            var labels = new[] { "주기 (초)", "첫 축 녹색 (초)", "둘째 축 녹색 (초)", "차로당 용량 (대/시)",
                "우회전 부가용량 (대/녹색시간·접근로)", "좌회전 (대/주기)", "이용률" };
            basis.Text = data.Settings.Source;
            settings.Rows.Clear();
            foreach (var n in Values(data.Settings)) Mark(settings.Rows.Add(labels[settings.Rows.Count], n));
            tabs.SelectedIndex = 0;
            DrawArms();
            ShowCorrection();
            ReviewConflicts();
            Text = "입체화검토 · " + (path == null ? "새 분석" : Path.GetFileName(path)) + (modified ? " *" : "");
            IsDirty = modified;
            status.Text = model.Notice ?? "교통량은 설계시간 실제 대/시 · 차로를 눌러 차로별 이동량 입력";
            AnalysisPresentation.Clear(this);
        }
        finally { loading = false; }
    }

    private static double Number(DataGridViewRow r, int col) =>
        double.TryParse(r.Cells[col].Value?.ToString(), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.CurrentCulture, out var value) && double.IsFinite(value) && value >= 0
            ? value : throw new ArgumentException($"{r.Index+1}행 {r.Cells[col].OwningColumn!.HeaderText}은 0 이상의 숫자여야 합니다.");

    private static Turns Volumes(DataGridViewRow r, int start)
    {
        Flow Read(int i) => new(Number(r, i) + Number(r, i+1), Number(r, i+1));
        return new(Read(start), Read(start+2), Read(start+4));
    }

    internal GradeProject ReadModel()
    {
        if (!traffic.EndEdit() || !settings.EndEdit()) throw new ArgumentException("편집 중인 값을 확인하세요.");
        var arms = new List<Approach>();
        foreach (DataGridViewRow r in traffic.Rows)
        {
            var a = (Approach)r.Tag!;
            var v = Volumes(r, 2);
            var source = r.Cells[13].Value?.ToString() ?? "";
            var f = r.Cells[8].Value?.ToString() switch
            {
                "직접" => Correction.Direct(Number(r, 12), 1, source),
                "저장 보정" when a.Factors.DirectProduct == null && source == a.Factors.Source => a.Factors,
                "자동" => Correction.Automatic(source, Number(r, 9), Signed(r, 10)),
                "보호좌회전" => Correction.Automatic(source, Number(r, 9), Signed(r, 10), Correction.ProtectedLeft(Number(r, 11))),
                _ => throw new ArgumentException("보정 방식과 출처를 확인하세요.")
            };
            if (!int.TryParse(r.Cells[1].Value?.ToString(), out var count) || count < 1)
                throw new ArgumentException($"{a.Code} 차로 수는 양의 정수여야 합니다.");
            arms.Add(new(a.Code, count, v, f, a.LaneFlows.IsEmpty ? null : a.LaneFlows));
        }
        var n = settings.Rows.Cast<DataGridViewRow>().Select(r => Number(r, 1)).ToArray();
        if (!n.SequenceEqual(Values(Assumptions.Example)) && basis.Text == Assumptions.Example.Source)
            throw new ArgumentException("바꾼 가정의 사업별 출처를 적어 주세요.");
        var s = new Assumptions(basis.Text, n[0], n[1], n[2], n[3], n[4], n[5], n[6]);
        var c = new Preconditions(conditions[0].Checked, conditions[1].Checked, conditions[2].Checked, conditions[3].Checked);
        var plan = original?.Input.Plan;
        if (plan != null && (plan.ConcurrentEvidence ?? "") != evidence.Text)
            plan = new(plan.Cycle, plan.Greens, plan.Groups, plan.Source, evidence.Text, plan.Conflicts);
        return new(new(arms.Select(a => a.Code), arms, c, s, plan), original?.LegacyBasis ?? false);
    }

    private static double Signed(DataGridViewRow r, int col) =>
        double.TryParse(r.Cells[col].Value?.ToString(), out var value) && double.IsFinite(value) ? value :
            throw new ArgumentException("경사 (%)를 입력하세요.");

    private void SelectCount(int count)
    {
        if (original?.Input.Plan != null) throw new ArgumentException("신호계획의 접근로 구성은 원본에서 변경해 주세요.");
        if (MessageBox.Show(this, "기본 배치로 바꾸면 현재 접근로별 교통량과 보정값을 초기화합니다. 계속할까요?",
            "기본 배치", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        var codes = GradeIntersectionView.Defaults(count).Order().ToArray();
        var model = ReadModel();
        var approaches = codes.Select(code => new Approach(code,2,new(new(0),new(0),new(0)),
            Correction.Automatic("도로용량편람 2026")));
        LoadModel(new(new(codes, approaches, new(false,false,false,false), model.Input.Settings),model.LegacyBasis),DocumentPath,true);
    }

    private void ShowCorrection()
    {
        var groups = traffic.Rows.Cast<DataGridViewRow>()
            .Where(row => row.Tag is Approach)
            .Select(r => (Code: r.Cells[0].Value!.ToString(), Mode: r.Cells[8].Value?.ToString(), Value: r.Cells[12].Value))
            .ToArray();
        var items = groups.Select(x => x.Mode switch
        {
            "직접" => $"{x.Code} 직접 입력 보정곱 " + (double.TryParse(x.Value?.ToString(),out var n) ? n.ToString("0.000") : "미입력"),
            "보호좌회전" => $"{x.Code} 보호좌회전(반경 적용)",
            "저장 보정" => $"{x.Code} 저장 보정",
            _ => $"{x.Code} 자동"
        });
        var auto = groups.Any(x => x.Mode == "자동") ? "2026 편람 자동 보정 (차로폭·경사·좌회전 1.08·우회전 1.2·중차량) · " : "";
        correction.Text = (groups.Select(x => x.Mode).Distinct().Count() > 1 ? "혼합 · " : "") + auto + string.Join(" · ",items);
    }

    private void DrawArms()
    {
        diagram.Arms = traffic.Rows.Cast<DataGridViewRow>().Where(r => r.Tag is Approach)
            .ToDictionary(r => ((Approach)r.Tag!).Code, r => int.TryParse(r.Cells[1].Value?.ToString(), out var n) ? n : 0);
        diagram.Invalidate();
    }

    private DataGridViewRow? Row(Bearing b) => traffic.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => ((Approach)r.Tag!).Code == b);

    private void ChangeArm(Bearing b, int delta)
    {
        if (original?.Input.Plan != null) throw new ArgumentException("신호계획의 접근로 구성은 원본에서 변경해 주세요.");
        if (Row(b) is not { } row)
        {
            if (traffic.Rows.Count >= 6) throw new ArgumentException("최대 6개 접근로까지 선택할 수 있습니다.");
            var i = traffic.Rows.Add(b, 1, 0, 0, 0, 0, 0, 0, "자동", 3, 0, "", "", "도로용량편람 2026");
            traffic.Rows[i].Tag = new Approach(b, 1, new(new(0), new(0), new(0)), Correction.Automatic("도로용량편람 2026"));
        }
        else if (delta == 0)
        {
            if (traffic.Rows.Count <= 3) throw new ArgumentException("교차로는 최소 3개 접근로가 필요합니다.");
            if (MessageBox.Show(this, $"{b} 접근로 입력을 제외할까요?", "접근로", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            traffic.Rows.Remove(row);
        }
        else row.Cells[1].Value = Math.Max(1, diagram.Arms[b] + delta);
        Changed();
        DrawArms();
        ShowCorrection();
    }

    private void EditLane(Bearing b, int index)
    {
        var row = Row(b)!;
        if (!traffic.EndEdit() || !int.TryParse(row.Cells[1].Value?.ToString(),out var lanesCount) ||
            lanesCount < 1 || lanesCount > 100 || index >= lanesCount)
            throw new ArgumentException("차로 편집은 1~100차로에서 지원합니다.");
        var arm = (Approach)row.Tag!;
        if (row.Cells[8].Value?.ToString() == "직접") throw new ArgumentException("차로별 보정은 자동 또는 보호좌회전 방식을 선택하세요.");
        using var dialog = new Form { Text = $"{b} 차로별 이동량 · 통행하지 않는 방향은 0 입력", Size = new(680, 360),
            StartPosition = FormStartPosition.CenterParent };
        var lanes = Grid();
        Columns(lanes, "차로", "좌 승용", "좌 중차량", "직 승용", "직 중차량", "우 승용", "우 중차량");
        lanes.Columns[0].ReadOnly = true;
        for (int i = 0; i < lanesCount; i++)
        {
            var t = i < arm.LaneFlows.Length ? arm.LaneFlows[i] : new Turns(new(0), new(0), new(0));
            lanes.Rows.Add(i+1, t.Left.Vehicles-t.Left.Heavy, t.Left.Heavy, t.Through.Vehicles-t.Through.Heavy,
                t.Through.Heavy, t.Right.Vehicles-t.Right.Heavy, t.Right.Heavy);
        }
        lanes.CurrentCell = lanes.Rows[index].Cells[1];
        var ok = new RoundedButton { Text = "접근로 합계에 반영", Dock = DockStyle.Bottom, Height = 40 };
        ok.Click += (_, _) => Guard(() =>
        {
            lanes.EndEdit();
            var flows = lanes.Rows.Cast<DataGridViewRow>().Select(r => Volumes(r, 1)).ToArray();
            Flow Total(Func<Turns,Flow> get) => new(flows.Sum(t => get(t).Vehicles), flows.Sum(t => get(t).Heavy));
            var totals = new Turns(Total(t => t.Left), Total(t => t.Through), Total(t => t.Right));
            if (totals.Q != Volumes(row,2).Q && MessageBox.Show(dialog, "차로별 합계로 접근로 교통량을 바꿀까요?", "교통량 변경",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            row.Tag = new Approach(b, flows.Length, totals, arm.Factors.DirectProduct == null ? arm.Factors : Correction.Automatic("차로별 입력"), flows);
            for (int i = 1; i <= 6; i++) row.Cells[i+1].Value = lanes.Rows.Cast<DataGridViewRow>().Sum(r => Number(r, i));
            Changed();
            dialog.DialogResult = DialogResult.OK;
        });
        dialog.Controls.AddRange([lanes, ok]);
        DesktopTheme.Apply(dialog);
        dialog.ShowDialog(ThemedDialog.TopLevelOwner(this));
    }

    private void ReviewConflicts()
    {
        conflicts.Rows.Clear();
        if (original?.Input.Plan is not { } plan)
        {
            conflicts.Rows.Add("—", "—", "—", "신호계획 미입력");
            return;
        }
        for (var i = 0; i < plan.Greens.Length; i++)
        {
            var moves = plan.Groups.Where(g => g.Phases.Contains(i)).SelectMany(g => g.Flows)
                .Select(m => new Route(m.From, m.To)).Distinct().ToArray();
            for (var j = 0; j < moves.Length; j++)
            foreach (var b in moves.Skip(j+1))
            {
                var a = moves[j];
                var result = SignalPlan.Crosses(a,b) ? "교차 · 시간 분리 필요" :
                    a.From != b.From && a.To == b.To ? (string.IsNullOrWhiteSpace(evidence.Text) ? "합류 허용 근거 미확인" : "합류 · 근거 입력") :
                    a.From == b.From || a.From == b.To || a.To == b.From ? "자동 검사 제외 — 직접 확인" : "교차 없음";
                conflicts.Rows.Add(i+1, $"{a.From} → {a.To}", $"{b.From} → {b.To}", result);
            }
        }
    }
}
