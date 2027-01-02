using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class GradeWindow
{
    private sealed record TrafficRow(GradeDirection Direction, GradeStepper Lanes, GradeNumber Left, GradeNumber Through, GradeNumber Right, GradeNumber Heavy)
    {
        internal Control[] Editors => [Lanes, Left, Through, Right, Heavy];
        internal GradeNumber[] Numbers => [Left, Through, Right, Heavy];
    }

    private readonly GradeChoice signalMode = new("신호교차로 파일"), directMode = new("직접 입력");
    private readonly RoundedButton reload = new() { Text = "다시 불러오기", AccessibleName = "다시 불러오기" };
    private readonly RoundedButton settings = new() { Text = "상세 설정", AccessibleName = "상세 설정" };
    private readonly CheckBox commonHeavy = new() { Text = "중차량 비율 공통 적용", AutoSize = true };
    private readonly GradeNumber commonHeavyPercent = new("공통 중차량 비율", 1, "%");
    private readonly GradePlan plan = new(interactive: true);
    private readonly GradeNotice lanesNotice, zeroNotice = new();
    private readonly List<TrafficRow> traffic = [];
    private GradeCard modeCard = null!, planCard = null!, trafficCard = null!, roadCard = null!, signalCard = null!;
    private GradePage inputPage = null!;

    private void BuildInput()
    {
        modeCard = new GradeCard("", "", signalMode, directMode, reload) { AccessibleName = "입력 방식" };
        planCard = new GradeCard("교차로 형태", "", plan);
        trafficCard = new GradeCard("접근로별 차로와 교통량", "", commonHeavy, commonHeavyPercent, lanesNotice, zeroNotice);
        roadCard = new GradeCard("", "", settings) { AccessibleName = "도로조건" };
        signalCard = NewSignalCard();
        modeCard.Paint += (_, e) => PaintMode(e.Graphics);
        planCard.Paint += (_, e) => PaintPlanHint(e.Graphics);
        trafficCard.Paint += (_, e) => PaintTraffic(e.Graphics);
        roadCard.Paint += (_, e) => PaintRoad(e.Graphics);
        inputPage = new GradePage(ArrangeInput, modeCard, planCard, trafficCard, roadCard, signalCard);
        inputHost.Controls.Add(inputPage);

        signalMode.Click += (_, _) => Guard(() => LoadSignal(null));
        directMode.Click += (_, _) =>
        {
            if (input.Source is null) return;
            Change(input with { Source = null, Approaches = input.Approaches.Select(approach => approach with { LaneLayout = "" }).ToArray() },
                affectsResult: false, rebuild: true);
        };
        reload.Click += (_, _) => Guard(() => LoadSignal(FindSource()));
        settings.Click += (_, _) => Guard(EditSettings);
        commonHeavy.CheckedChanged += (_, _) =>
        {
            commonHeavyPercent.Enabled = commonHeavy.Checked;
            if (loading) return;
            ApplyCommonHeavy();
        };
        commonHeavyPercent.Edited += ApplyCommonHeavy;
        plan.AddRequested += AddApproach;
        plan.RemoveRequested += RemoveApproach;
        plan.RoadChosen += ChooseRoad;
    }

    private void ApplyCommonHeavy()
    {
        var percent = commonHeavyPercent.Value;
        Change(input with
        {
            CommonHeavy = commonHeavy.Checked, CommonHeavyPercent = percent,
            Approaches = commonHeavy.Checked ? input.Approaches.Select(approach => approach with { HeavyPercent = percent }).ToArray() : input.Approaches,
        });
    }

    private string? FindSource()
    {
        if (input.Source is not { } signal) return null;
        var beside = path is null ? null : Path.Combine(Path.GetDirectoryName(path)!, signal.FileName);
        return new[] { signal.Path, beside }.FirstOrDefault(File.Exists);
    }

    internal void LoadSignal(string? file)
    {
        if (file is null)
        {
            using var dialog = new OpenFileDialog { Title = "신호교차로 분석 파일 선택", Filter = Program.OpenProjectFilter, InitialDirectory = SaveLocation.Folder };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            file = dialog.FileName;
            SaveLocation.RememberFile(file);
        }
        var value = GradeFiles.ReadSignal(file, input);
        Change(value, rebuild: true);
        if (SignalFiles.Read(file).Approaches.Any(approach => approach.UTurn.Total > 0))
            AnalysisToast.Notify(this, "유턴 교통량은 좌회전에 더했습니다.");
    }

    private void AddApproach(GradeDirection direction)
    {
        var added = new GradeApproach { Direction = direction, HeavyPercent = input.CommonHeavy ? input.CommonHeavyPercent : 0 };
        Change(input with { Approaches = input.Approaches.Append(added).OrderBy(approach => approach.Direction).ToArray() }, rebuild: true);
    }

    private void RemoveApproach(GradeDirection direction)
    {
        if (input.Approaches.Count <= GradeAnalysis.MinimumLegs)
        {
            AnalysisToast.Notify(this, "접근로는 3개 이상 필요합니다.");
            return;
        }
        var approach = input.Approaches.Single(item => item.Direction == direction);
        if ((approach.Total > 0 || approach.Lanes != 2 || !input.CommonHeavy && approach.HeavyPercent > 0) &&
            !AppMessage.Confirm(this, $"{direction} 접근로에 입력한 차로수와 교통량도 함께 삭제됩니다.\n삭제하시겠습니까?", "접근로 삭제", "삭제")) return;
        Change(input with { Approaches = input.Approaches.Where(item => item.Direction != direction).ToArray() }, rebuild: true);
    }

    // 한 주도로에는 접근로를 두 개까지 지정한다. 세 번째를 고르면 그 축으로 옮긴다.
    private void ChooseRoad(GradeDirection direction, GradeRoad road)
    {
        if (input.Approaches.Single(approach => approach.Direction == direction).Road == road) return;
        var opposite = GradeAnalysis.Opposite(direction);
        var moved = road != GradeRoad.Minor && input.Approaches.Count(approach => approach.Road == road && approach.Direction != direction) >= 2;
        Change(input with
        {
            RoadsChosen = true,
            Approaches = input.Approaches.Select(approach =>
                approach.Direction == direction ? approach with { Road = road }
                : moved && approach.Direction == opposite ? approach with { Road = road }
                : moved && approach.Road == road ? approach with { Road = GradeRoad.Minor } : approach).ToArray(),
        });
    }

    private void EditSettings()
    {
        using var dialog = new GradeSettingsDialog(input);
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
        Change(dialog.Input);
    }

    private void ShowInput()
    {
        var before = loading;
        loading = true;
        try
        {
            foreach (var row in traffic)
                foreach (var editor in row.Editors) editor.Dispose();
            traffic.Clear();
            var tab = 10;
            foreach (var approach in input.Approaches)
            {
                var direction = approach.Direction;
                var row = new TrafficRow(direction, new GradeStepper($"{direction} 편도 차로수"), new GradeNumber($"{direction} 좌회전 교통량"),
                    new GradeNumber($"{direction} 직진 교통량"), new GradeNumber($"{direction} 우회전 교통량"), new GradeNumber($"{direction} 중차량 비율", 1, "%"));
                row.Lanes.Edited += () => Change(WithApproach(direction, item => item with { Lanes = row.Lanes.Value }));
                row.Left.Edited += () => Change(WithApproach(direction, item => item with { Left = row.Left.Value }));
                row.Through.Edited += () => Change(WithApproach(direction, item => item with { Through = row.Through.Value }));
                row.Right.Edited += () => Change(WithApproach(direction, item => item with { Right = row.Right.Value }));
                row.Heavy.Edited += () => Change(WithApproach(direction, item => item with { HeavyPercent = row.Heavy.Value }));
                for (var column = 0; column < row.Numbers.Length; column++)
                {
                    var index = column;
                    row.Numbers[column].Moved += key => MoveTraffic(row, index, key);
                }
                foreach (var editor in row.Editors) editor.TabIndex = tab++;
                traffic.Add(row);
                trafficCard.Controls.AddRange(row.Editors);
            }
            lanesNotice.TabIndex = tab;
        }
        finally { loading = before; }
        RefreshInput();
        inputPage.Arrange();
    }

    // Enter는 오른쪽 칸, 마지막 칸에서는 다음 접근로로 옮긴다. 위아래 방향키는 같은 열에서 옮긴다.
    private void MoveTraffic(TrafficRow row, int column, Keys key)
    {
        var index = traffic.IndexOf(row);
        if (key == Keys.Enter)
        {
            column++;
            if (column >= row.Numbers.Length || !row.Numbers[column].Enabled) { column = 0; index++; }
        }
        else index += key == Keys.Down ? 1 : -1;
        if (index >= 0 && index < traffic.Count) traffic[index].Numbers[column].FocusBox();
    }

    private void RefreshInput()
    {
        var before = loading;
        loading = true;
        var signal = input.Source;
        try
        {
            signalMode.Selected = signal is not null;
            directMode.Selected = signal is null;
            reload.Visible = signal is not null;
            commonHeavy.Visible = commonHeavyPercent.Visible = signal is null;
            commonHeavy.Checked = input.CommonHeavy;
            commonHeavyPercent.Value = input.CommonHeavyPercent;
            commonHeavyPercent.Enabled = input.CommonHeavy;
            trafficCard.Title = signal is null ? "접근로별 차로와 교통량" : "접근로별 교통량";
            foreach (var row in traffic)
            {
                var approach = input.Approaches.Single(item => item.Direction == row.Direction);
                row.Lanes.Value = approach.Lanes;
                row.Left.Value = approach.Left;
                row.Through.Value = approach.Through;
                row.Right.Value = approach.Right;
                row.Heavy.Value = approach.HeavyPercent;
                row.Heavy.Enabled = !input.CommonHeavy;
            }
            plan.CanChangeLegs = signal is null;
            plan.Present(input.Approaches);
            lanesNotice.Visible = signal is { LanesConfirmed: false };
            var empty = input.Approaches.Any(approach => approach.Total > 0)
                ? input.Approaches.Where(approach => approach.Total == 0).Select(approach => approach.Direction).ToArray() : [];
            zeroNotice.Visible = empty.Length > 0;
            zeroNotice.Message = $"{string.Join(", ", empty)} 접근로의 교통량이 0대/시입니다. 입력값을 확인해 주세요.";
            signalCard.Visible = signal is not null;
        }
        finally { loading = before; }
        foreach (var card in new[] { modeCard, planCard, trafficCard, roadCard, signalCard }) card.Invalidate();
        var state = (lanesNotice.Visible, zeroNotice.Visible, signalCard.Visible, zeroNotice.Message);
        if (state == shownNotices) return;
        shownNotices = state;
        inputPage.Arrange();
    }

    private (bool, bool, bool, string) shownNotices;

    private string ModeText => input.Source is { } signal
        ? "신호교차로에서 차로, 교통량, 중차량을 불러왔습니다."
        : legacy ? "기존 입체화검토 프로그램의 파일을 불러왔습니다."
        : input.Approaches.Count > 4 ? "교차하는 두 주도로의 접근로를 비교합니다. 부도로는 비교에서 제외합니다."
        : $"형태, 차로수, 교통량만 입력하면 검토할 수 있습니다.";

    private string PlanHint => input.Source is null
        ? "＋를 누르면 추가, 도로를 누르면 삭제\n마우스를 올리면 주도로 선택"
        : "도로에 마우스를 올리면 주도로를 바꿉니다.\n접근로 추가와 삭제는 신호교차로에서 합니다.";

    private string RoadText
    {
        get
        {
            var value = input.Settings;
            if (value.DirectFactors) return $"보정계수 직접 입력 · 단로부 용량 {value.LaneCapacity:N0}대/시/차로";
            if (value.SeparateConditions) return $"차로폭, 경사 접근로별 설정 · 단로부 용량 {value.LaneCapacity:N0}대/시/차로";
            return $"차로폭 {value.Common.LaneWidth:0.0#}m · 경사 {value.Common.Grade:0.#}% · 단로부 용량 {value.LaneCapacity:N0}대/시/차로";
        }
    }

    private int[] TrafficColumns(int width)
    {
        // 접근로, 편도 차로수, (차로 구성), 좌회전, 직진, 우회전, 중차량, 합계
        int[] weights = input.Source is null ? [12, 20, 14, 14, 14, 13, 13] : [9, 17, 17, 12, 13, 12, 11, 10];
        double total = weights.Sum(), sum = 0;
        var edges = new List<int> { 0 };
        foreach (var weight in weights) edges.Add((int)Math.Round(width * (sum += weight) / total));
        return edges.ToArray();
    }

    private int TrafficRowHeight => Px(40);
    private int TrafficHeader => Px(32);

    private int ArrangeInput(int width)
    {
        int edge = Px(16), gap = Px(12), y = Px(4), right = width - edge, control = Px(DesktopTheme.ControlHeight);
        // 입력 방식
        modeCard.SetBounds(edge, y, right - edge, Px(52));
        var left = Px(16);
        foreach (var choice in new[] { signalMode, directMode })
        {
            choice.Fit();
            choice.Location = new Point(left, (modeCard.Height - choice.Height) / 2);
            left = choice.Right + Px(8);
        }
        var reloadWidth = GradeUi.TextWidth(this, reload.Text) + Px(40);
        reload.SetBounds(modeCard.Width - reloadWidth - Px(16), (modeCard.Height - control) / 2, reloadWidth, control);
        y = modeCard.Bottom + gap;

        // 교차로 형태와 접근로별 교통량은 창 크기와 관계없이 나란히 둔다.
        var planWidth = Math.Clamp((right - edge) * 27 / 100, Px(204), Px(284));
        var trafficWidth = right - edge - planWidth - gap;
        var inner = trafficWidth - 2 * Px(16);
        var top = trafficCard.Inner.Top;
        var tableHeight = TrafficHeader + traffic.Count * TrafficRowHeight;
        var bottom = top + tableHeight;
        foreach (var notice in new[] { lanesNotice, zeroNotice })
        {
            if (!NoticeVisible(notice)) continue;
            var height = notice.HeightFor(inner);
            notice.SetBounds(Px(16), bottom + Px(8), inner, height);
            bottom = notice.Bottom;
        }
        var hint = GradeUi.TextHeight(this, PlanHint, planWidth - 2 * Px(12));
        var drawing = Math.Min(planWidth - Px(16), Px(252));
        var cardHeight = Math.Max(bottom + Px(12), planCard.Inner.Top + drawing + hint + Px(16));
        planCard.SetBounds(edge, y, planWidth, cardHeight);
        plan.SetBounds(Px(8), planCard.Inner.Top, planWidth - 2 * Px(8), Math.Max(drawing, Math.Min(cardHeight - planCard.Inner.Top - hint - Px(16), Px(300))));
        trafficCard.SetBounds(planCard.Right + gap, y, trafficWidth, cardHeight);

        var columns = TrafficColumns(inner);
        var first = input.Source is null ? 2 : 3;
        for (var index = 0; index < traffic.Count; index++)
        {
            var row = traffic[index];
            var rowTop = top + TrafficHeader + index * TrafficRowHeight;
            row.Lanes.SetBounds(Px(16) + columns[1] + 2, rowTop + Px(4), columns[2] - columns[1] - 4, TrafficRowHeight - Px(8));
            for (var column = 0; column < 4; column++)
            {
                var cellLeft = columns[first + column];
                var cellWidth = columns[first + column + 1] - cellLeft;
                var boxWidth = Math.Min(cellWidth - Px(8), Px(76));
                row.Numbers[column].SetBounds(Px(16) + cellLeft + (cellWidth - boxWidth) / 2, rowTop + Px(5), boxWidth, TrafficRowHeight - Px(10));
            }
        }
        // 제목 줄 오른쪽의 중차량 비율 공통 적용과 교통량 단위
        var unit = UnitText.Length == 0 ? 0 : GradeUi.TextWidth(this, UnitText) + Px(12);
        var percentWidth = Px(60);
        var titleBox = trafficCard.TitleBounds;
        if (input.Source is null && trafficCard.TitleWidth + Px(12) + commonHeavy.PreferredSize.Width + percentWidth + unit > titleBox.Width) unit = 0;
        showUnit = unit > 0;
        commonHeavyPercent.SetBounds(titleBox.Right - unit - percentWidth, titleBox.Top + (titleBox.Height - Px(26)) / 2, percentWidth, Px(26));
        commonHeavy.Location = new Point(commonHeavyPercent.Left - commonHeavy.PreferredSize.Width - Px(4), titleBox.Top + (titleBox.Height - commonHeavy.PreferredSize.Height) / 2);
        y = trafficCard.Bottom + gap;

        roadCard.SetBounds(edge, y, right - edge, Px(52));
        var settingsWidth = GradeUi.TextWidth(this, settings.Text) + Px(40);
        settings.SetBounds(roadCard.Width - settingsWidth - Px(16), (roadCard.Height - control) / 2, settingsWidth, control);
        y = roadCard.Bottom;
        if (input.Source is not null)
        {
            signalCard.SetBounds(edge, y + gap, right - edge, Px(44));
            y = signalCard.Bottom;
        }
        foreach (var card in new[] { modeCard, planCard, trafficCard, roadCard, signalCard }) card.Invalidate();
        return y + Px(16);
    }

    private bool showUnit = true;
    private const string UnitText = "교통량 단위 대/시";
    // Visible is false for every child while the page itself is hidden, so the state comes from the input.
    private bool NoticeVisible(GradeNotice notice) => notice == lanesNotice ? input.Source is { LanesConfirmed: false }
        : input.Approaches.Any(approach => approach.Total > 0) && input.Approaches.Any(approach => approach.Total == 0);

    private void PaintMode(Graphics graphics)
    {
        var box = Rectangle.FromLTRB(directMode.Right + Px(8), 0, input.Source is null ? modeCard.Width - Px(16) : reload.Left - Px(8), modeCard.Height);
        var name = input.Source?.FileName ?? (legacy && source is not null ? Path.GetFileName(source) : null);
        if (name is not null)
        {
            var bold = GradeUi.Font(this, bold: true);
            var wanted = GradeUi.TextWidth(this, name, bold: true);
            var width = Math.Min(wanted, Math.Max(Px(80), box.Width - Px(40)));
            GradeUi.Text(graphics, name, bold, box with { Width = width }, DesktopTheme.Text);
            box = Rectangle.FromLTRB(box.Left + width + Px(12), box.Top, box.Right, box.Bottom);
        }
        if (box.Width > Px(60)) GradeUi.Text(graphics, ModeText, Font, box, DesktopTheme.Muted);
    }

    private void PaintPlanHint(Graphics graphics)
    {
        var top = plan.Bottom + Px(4);
        CenteredText.Draw(graphics, PlanHint, Font, Rectangle.FromLTRB(Px(12), top, planCard.Width - Px(8), planCard.Height - Px(4)), DesktopTheme.Muted,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    private void PaintTraffic(Graphics graphics)
    {
        var left = Px(16);
        var inner = trafficCard.Width - 2 * left;
        var top = trafficCard.Inner.Top;
        if (showUnit || input.Source is not null)
            GradeUi.Text(graphics, UnitText, Font, trafficCard.TitleBounds, DesktopTheme.Muted, TextFormatFlags.Right);
        using (var fill = new SolidBrush(DesktopTheme.HeaderFill)) graphics.FillRectangle(fill, left, top, inner, TrafficHeader);
        using var line = new Pen(DesktopTheme.Divider);
        graphics.DrawLine(line, left, top + TrafficHeader - 1, left + inner, top + TrafficHeader - 1);
        var columns = TrafficColumns(inner);
        string[] headers = input.Source is null ? ["접근로", "편도 차로수", "좌회전", "직진", "우회전", "중차량", "합계"]
            : ["접근로", "편도 차로수", "차로 구성", "좌회전", "직진", "우회전", "중차량", "합계"];
        for (var column = 0; column < headers.Length; column++)
            GradeUi.Text(graphics, headers[column], Font, new Rectangle(left + columns[column], top, columns[column + 1] - columns[column], TrafficHeader),
                DesktopTheme.Muted, TextFormatFlags.HorizontalCenter);
        var bold = GradeUi.Font(this, bold: true);
        for (var index = 0; index < input.Approaches.Count; index++)
        {
            var approach = input.Approaches[index];
            var rowTop = top + TrafficHeader + index * TrafficRowHeight;
            Rectangle Cell(int column) => new(left + columns[column], rowTop, columns[column + 1] - columns[column], TrafficRowHeight);
            GradeUi.Text(graphics, approach.Direction.ToString(), bold, Cell(0), DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
            if (input.Source is not null) GradeUi.Text(graphics, approach.LaneLayout, Font, Cell(2), DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
            var total = Cell(headers.Length - 1);
            GradeUi.Text(graphics, approach.Total.ToString("N0"), bold, total with { Width = total.Width - Px(8) }, DesktopTheme.Text, TextFormatFlags.Right);
            if (index > 0) graphics.DrawLine(line, left, rowTop, left + inner, rowTop);
        }
    }

    private void PaintRoad(Graphics graphics)
    {
        var box = Rectangle.FromLTRB(Px(16), 0, settings.Left - Px(8), roadCard.Height);
        var bold = GradeUi.Font(this, bold: true);
        GradeUi.Text(graphics, "도로조건", bold, box, DesktopTheme.AccentText);
        box = Rectangle.FromLTRB(box.Left + GradeUi.TextWidth(this, "도로조건", bold: true) + Px(12), box.Top, box.Right, box.Bottom);
        GradeUi.Text(graphics, RoadText, Font, box, DesktopTheme.Text);
        if (input.Settings != new GradeSettings()) return;
        var left = box.Left + GradeUi.TextWidth(this, RoadText) + Px(12);
        if (box.Right - left > Px(40)) GradeUi.Text(graphics, "기본값", Font, box with { X = left, Width = box.Right - left }, DesktopTheme.Muted);
    }

    private GradeCard NewSignalCard()
    {
        var card = new GradeCard { AccessibleName = "신호교차로 분석 결과" };
        card.Paint += (_, e) => PaintSignal(e.Graphics, card);
        return card;
    }

    // 신호교차로 분석 결과를 그대로 옮긴 한 줄. 영역 판정에는 쓰지 않는다.
    private void PaintSignal(Graphics graphics, GradeCard card)
    {
        if (input.Source is not { } signal) return;
        var x = Px(16);
        var bold = GradeUi.Font(this, bold: true);
        void Item(string text, Font font, bool heavy, Color color, int gap)
        {
            var width = GradeUi.TextWidth(this, text, heavy);
            GradeUi.Text(graphics, text, font, new Rectangle(x, 0, width + 2, card.Height), color);
            x += width + gap;
        }
        Item("신호교차로 분석 결과", bold, true, DesktopTheme.AccentText, Px(24));
        var delay = signal.Delay is { } value ? ResultNumber.Format(value, 1, ResultMeasure.LowerInclusive) + "초/대" : "미산정";
        card.AccessibleName = $"신호교차로 분석 결과, 전체 교통량 {signal.Volume:N0}대/시, 평균접근지체 {delay}, 서비스수준 {signal.Los ?? "미산정"}";
        Item("전체 교통량", Font, false, DesktopTheme.Muted, Px(8));
        Item($"{signal.Volume:N0}대/시", bold, true, DesktopTheme.Text, Px(24));
        Item("평균접근지체", Font, false, DesktopTheme.Muted, Px(8));
        Item(delay, bold, true, DesktopTheme.Text, Px(24));
        Item("서비스수준", Font, false, DesktopTheme.Muted, Px(8));
        var grade = signal.Los ?? "미산정";
        var badge = new Rectangle(x, (card.Height - Px(24)) / 2, GradeUi.TextWidth(this, grade, bold: true) + Px(20), Px(24));
        if (DesktopTheme.GradeColor(signal.Los) is { } color) DesktopTheme.Round(graphics, badge, Px(6), color, color); // grid-exempt: 배지 반경
        GradeUi.Text(graphics, grade, bold, badge, DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
    }
}
