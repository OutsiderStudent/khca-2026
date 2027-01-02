using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class GradeCriteriaDialog : ThemedDialog
{
    internal GradeCriteriaDialog() : base(GradeWindow.CriteriaCommand)
    {
        var table = new GradeTable("적용 기준", selectable: false, new GradeColumn("항목", 18, GradeAlign.Left, Bold: true),
            new GradeColumn("적용", 46, GradeAlign.Left), new GradeColumn("근거", 36, GradeAlign.Left)) { Wrap = true, RowPixels = 36 };
        table.Present([
            ["영역 A, B, C, D", "네 갈래 교차로의 용량 관계", "교차로 설계 지침 235~236쪽, 그림 1-2"],
            ["3지, 5지, 6지", "네 갈래 교차로의 용량 관계를 주도로의 접근로 쌍마다 적용", "지침에 별도 도표가 없어 준용"],
            ["단로부 용량 C", "1,800대/시/차로 × 편도 차로수", "교차로 설계 지침 237쪽"],
            ["유입부 용량 P", "단로부 용량 × 보정계수 × 90%", "교차로 설계 지침 235, 238쪽"],
            ["보정계수", "경사, 차로폭, 이동류, 중차량 보정계수", "2026 도로용량편람 표 8-4, 8-13, 8-14"],
            ["유입부 용량 P′", "우회전 차로 600대/시, 주기 80초당 좌회전 2대", "교차로 설계 지침 238쪽"],
            ["교통량", "설계시간 교통량 (좌회전, 직진, 우회전 합계)", "교차로 설계 지침 235, 237쪽"],
            ["평균접근지체, 서비스수준", "신호교차로 분석 결과를 그대로 표시, 영역 판정과 별도", "2026 도로용량편람 제8장"],
        ]);
        ClientSize = new Size(912, 480);
        Body.AutoSize = false;
        Body.Controls.Add(table);
        table.Dock = DockStyle.Fill;
        var close = new AccentButton { Text = "닫기", AutoSize = true, DialogResult = DialogResult.OK };
        Buttons.Controls.Add(close);
        AcceptButton = CancelButton = close;
        Load += (_, _) =>
        {
            var area = Screen.FromControl(this).WorkingArea;
            Width = Math.Min(Width, area.Width - DesktopTheme.Px(this, 32));
            Height += table.HeightFor(table.Width) - table.Height;
        };
    }
}

// 상세 설정: 유입부 용량 P의 보정계수와 단로부 용량 C, 회전 차로를 부가한 경우의 유입부 용량 P′
internal sealed class GradeSettingsDialog : ThemedDialog
{
    private sealed class Row(GradeDirection? direction)
    {
        internal GradeDirection? Direction => direction;
        internal GradeNumber Width = null!, Grade = null!, First = null!, Second = null!, Angle = null!, Red = null!, Road = null!, Heavy = null!;
        internal ComboBox Left = null!, Right = null!;
        internal GradeConditions Conditions = new();
        internal string Result = "";
    }

    private static readonly string[] LeftLabels = ["대향 차로수+차로순서", "좌회전 곡선반경"];
    private static readonly string[] RightLabels = ["녹색신호", "적색신호", "녹색·적색신호", "우회전신호"];
    private readonly GradeChoice automatic = new("도로조건으로 산정"), direct = new("보정계수 직접 입력"), common = new("모든 접근로 공통"), separate = new("접근로별 설정");
    private readonly Panel surface = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly Panel canvas = new();
    private readonly List<Row> rows = [];
    private readonly GradeNumber[] capacity;
    private readonly string[] capacityLabels = ["단로부 용량", "우회전 차로 용량", "신호주기", "유효녹색시간", "주기당 좌회전 교통량", "유입부 용량 적용 비율"];
    private readonly string[] capacityUnits = ["대/시/차로", "대/시", "초", "초", "대", "%"];
    private bool building, shown;
    internal GradeInput Input { get; private set; }

    internal GradeSettingsDialog(GradeInput input) : base("상세 설정")
    {
        Input = input;
        var defaults = new GradeSettings();
        capacity =
        [
            new("단로부 용량") { Default = defaults.LaneCapacity }, new("우회전 차로 용량") { Default = defaults.RightLaneCapacity },
            new("신호주기", 1) { Default = defaults.Cycle }, new("유효녹색시간", 1) { Default = defaults.EffectiveGreen },
            new("주기당 좌회전 교통량", 1) { Default = defaults.LeftPerCycle }, new("유입부 용량 적용 비율", 1) { Default = defaults.UsePercent },
        ];
        ClientSize = new Size(1000, 560);
        Body.AutoSize = false;
        Body.Controls.Add(surface);
        surface.Controls.Add(canvas);
        canvas.BackColor = surface.BackColor = DesktopTheme.Surface;
        canvas.Controls.AddRange([automatic, direct, common, separate, .. capacity]);
        canvas.Paint += (_, e) => PaintText(e.Graphics);
        surface.ClientSizeChanged += (_, _) => Arrange();
        automatic.Click += (_, _) => Switch(Input.Settings with { DirectFactors = false });
        direct.Click += (_, _) => Switch(Input.Settings with { DirectFactors = true });
        common.Click += (_, _) => Switch(Input.Settings with { SeparateConditions = false });
        separate.Click += (_, _) =>
        {
            if (Input.Settings.SeparateConditions) return;
            Collect();
            // 접근로별 설정은 지금의 공통 값에서 시작한다.
            var shared = Input.Settings.Common;
            Input = Input with { Settings = Input.Settings with { SeparateConditions = true }, Approaches = Input.Approaches.Select(approach =>
                approach.Conditions == new GradeConditions() ? approach with { Conditions = shared } : approach).ToArray() };
            Rebuild();
        };

        var apply = new AccentButton { Text = "적용", AutoSize = true };
        var cancel = new RoundedButton { Text = "취소", AutoSize = true, DialogResult = DialogResult.Cancel };
        var reset = new RoundedButton { Text = "기본값으로", AutoSize = true };
        apply.Click += (_, _) =>
        {
            Collect();
            if (!AppMessage.TryInputAction(this, () => GradeAnalysis.Validate(Input))) return;
            DialogResult = DialogResult.OK;
            Close();
        };
        reset.Click += (_, _) =>
        {
            Input = Input with { Settings = new(), Approaches = Input.Approaches.Select(approach =>
                approach with { Conditions = new(), DirectRoadFactor = null, DirectHeavyFactor = null }).ToArray() };
            Rebuild();
        };
        Buttons.Controls.Add(apply);
        Buttons.Controls.Add(cancel);
        LeftButtons.Controls.Add(reset);
        AcceptButton = apply;
        CancelButton = cancel;
        Load += (_, _) =>
        {
            var area = Screen.FromControl(Owner ?? this).WorkingArea;
            Width = Math.Min(Width, area.Width - DesktopTheme.Px(this, 32));
            shown = true;
            Rebuild();
        };
    }

    private void Switch(GradeSettings value)
    {
        Collect();
        Input = Input with { Settings = Input.Settings with { DirectFactors = value.DirectFactors, SeparateConditions = value.SeparateConditions } };
        Rebuild();
    }

    private void Rebuild()
    {
        building = true;
        foreach (var old in canvas.Controls.Cast<Control>().Where(control => control.Tag is Row).ToArray()) old.Dispose();
        rows.Clear();
        var value = Input.Settings;
        automatic.Selected = !value.DirectFactors;
        direct.Selected = value.DirectFactors;
        common.Selected = !value.SeparateConditions;
        separate.Selected = value.SeparateConditions;
        common.Visible = separate.Visible = !value.DirectFactors;
        double[] numbers = [value.LaneCapacity, value.RightLaneCapacity, value.Cycle, value.EffectiveGreen, value.LeftPerCycle, value.UsePercent];
        for (var i = 0; i < capacity.Length; i++) capacity[i].Value = numbers[i];
        var targets = value.DirectFactors || value.SeparateConditions ? Input.Approaches.Select(approach => (GradeDirection?)approach.Direction).ToArray() : [null];
        var tab = 20;
        foreach (var direction in targets)
        {
            var approach = Input.Approaches.FirstOrDefault(item => item.Direction == direction);
            var row = new Row(direction) { Conditions = approach?.Conditions ?? value.Common };
            var name = direction?.ToString() ?? "공통";
            T Add<T>(T control) where T : Control
            {
                control.Tag = row;
                control.TabIndex = tab++;
                canvas.Controls.Add(control);
                return control;
            }
            if (value.DirectFactors)
            {
                var (road, movement, heavy) = GradeAnalysis.Factors(Input, approach!);
                row.Result = $"{road * movement:0.0000} / {heavy:0.0000}";
                row.Road = Add(new GradeNumber($"{name} 도로·이동류 보정계수", 4) { Value = approach!.DirectRoadFactor ?? Math.Round(road * movement, 4) });
                row.Heavy = Add(new GradeNumber($"{name} 중차량 보정계수", 4) { Value = approach.DirectHeavyFactor ?? Math.Round(heavy, 4) });
            }
            else
            {
                ComboBox Choice(string label, string[] labels, int selected)
                {
                    var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = $"{name} {label}" };
                    combo.Items.AddRange(labels);
                    combo.SelectedIndex = selected;
                    return combo;
                }
                var conditions = row.Conditions;
                row.Width = Add(new GradeNumber($"{name} 차로폭 (m)", 2) { Value = conditions.LaneWidth });
                row.Grade = Add(new GradeNumber($"{name} 경사 (%)", 1, signed: true) { Value = conditions.Grade });
                row.Left = Add(Choice("좌회전 조건", LeftLabels, (int)conditions.LeftCondition));
                row.First = Add(new GradeNumber(conditions.LeftCondition == GradeLeftCondition.Radius ? $"{name} 좌회전 곡선반경 (m)" : $"{name} 대향 차로수",
                    conditions.LeftCondition == GradeLeftCondition.Radius ? 1 : 0) { Value = conditions.LeftCondition == GradeLeftCondition.Radius ? conditions.LeftRadius : conditions.OpposingLanes });
                row.Second = Add(new GradeNumber($"{name} 차로순서") { Value = conditions.LaneOrder });
                row.Second.Visible = conditions.LeftCondition == GradeLeftCondition.OpposingLanes;
                row.Angle = Add(new GradeNumber($"{name} 교차각 (°)", 1) { Value = conditions.LeftAngle });
                row.Right = Add(Choice("우회전 이동류", RightLabels, (int)conditions.RightTurn));
                row.Red = Add(new GradeNumber($"{name} 적색신호 우회전 비율", 1, "%") { Value = conditions.RedRightPercent });
                row.Red.Visible = conditions.RightTurn == GradeRightTurn.Mixed;
                foreach (var number in new[] { row.Width, row.Grade, row.First, row.Second, row.Angle, row.Red }) number.Edited += () => { Collect(); canvas.Invalidate(); };
                foreach (var combo in new[] { row.Left, row.Right })
                    combo.SelectedIndexChanged += (_, _) =>
                    {
                        if (building) return;
                        // 좌회전 조건을 바꾸면 입력칸의 뜻이 달라지므로 줄을 다시 만든다.
                        var index = combo == row.Left ? 0 : 1;
                        Collect();
                        if (!IsHandleCreated) { Rebuild(); return; }
                        BeginInvoke(() =>
                        {
                            Rebuild();
                            var again = rows.FirstOrDefault(item => item.Direction == direction);
                            (index == 0 ? again?.Left : again?.Right)?.Focus();
                        });
                    };
            }
            rows.Add(row);
        }
        foreach (var number in capacity) number.TabIndex = tab++;
        building = false;
        Arrange();
        FitHeight();
    }

    // 접근로 수만큼 줄이 늘거나 줄면 창 높이를 맞춘다.
    private void FitHeight()
    {
        if (!shown) return;
        var area = Screen.FromControl(this).WorkingArea;
        Height = Math.Min(area.Height - DesktopTheme.Px(this, 32), Height + canvas.Height - AutoHideScroll.LayoutHost(surface).ClientSize.Height);
        Top = Math.Max(area.Top, Math.Min(Top, area.Bottom - Height));
        Arrange();
    }

    private void Collect()
    {
        if (building) return;
        double[] values = capacity.Select(number => number.Value).ToArray();
        var settings = Input.Settings with { LaneCapacity = values[0], RightLaneCapacity = values[1], Cycle = values[2], EffectiveGreen = values[3], LeftPerCycle = values[4], UsePercent = values[5] };
        var approaches = Input.Approaches.ToArray();
        foreach (var row in rows)
        {
            var index = Array.FindIndex(approaches, approach => approach.Direction == row.Direction);
            if (row.Road is not null)
            {
                approaches[index] = approaches[index] with { DirectRoadFactor = row.Road.Value, DirectHeavyFactor = row.Heavy.Value };
                continue;
            }
            var old = row.Conditions;
            // 좌회전 조건을 막 바꾼 줄의 칸에는 아직 이전 조건의 값이 있다.
            var radius = old.LeftCondition == GradeLeftCondition.Radius;
            row.Conditions = old with
            {
                LaneWidth = row.Width.Value, Grade = row.Grade.Value, LeftCondition = (GradeLeftCondition)row.Left.SelectedIndex,
                LeftRadius = radius ? row.First.Value : old.LeftRadius, OpposingLanes = radius ? old.OpposingLanes : (int)row.First.Value,
                LaneOrder = radius ? old.LaneOrder : (int)row.Second.Value, LeftAngle = row.Angle.Value,
                RightTurn = (GradeRightTurn)row.Right.SelectedIndex, RedRightPercent = row.Red.Value,
            };
            if (row.Direction is null) settings = settings with { Common = row.Conditions };
            else approaches[index] = approaches[index] with { Conditions = row.Conditions };
        }
        Input = Input with { Settings = settings, Approaches = approaches };
    }

    private int Px(int value) => DesktopTheme.Px(this, value);
    private int RowHeight => Px(40);
    private int HeaderHeight => 2 * Font.Height + Px(8);
    private string[] Headers => Input.Settings.DirectFactors
        ? ["접근로", "도로·이동류 보정계수", "중차량 보정계수", "입력 조건으로 계산한 값"]
        : ["접근로", "차로폭\n(m)", "경사\n(%)", "좌회전 조건\n(표 8-14)", rows.Any(row => row.Conditions.LeftCondition == GradeLeftCondition.Radius)
            ? rows.All(row => row.Conditions.LeftCondition == GradeLeftCondition.Radius) ? "좌회전\n곡선반경 (m)" : "대향 차로수\n/ 곡선반경" : "대향\n차로수",
            "차로\n순서", "교차각\n(°)", "우회전\n이동류", rows.Any(row => row.Conditions.RightTurn == GradeRightTurn.Mixed) ? "적색\n비율" : "", "직진환산계수\n좌/우"];
    private int[] Columns()
    {
        int[] weights = Input.Settings.DirectFactors ? [12, 30, 30, 28]
            : [7, 8, 8, 21, 10, 8, 8, 16, rows.Any(row => row.Conditions.RightTurn == GradeRightTurn.Mixed) ? 8 : 0, 13];
        double total = weights.Sum(), sum = 0;
        var edges = new List<int> { 0 };
        foreach (var weight in weights) edges.Add((int)Math.Round(canvas.Width * (sum += weight) / total));
        return edges.ToArray();
    }

    private int tableTop, capacityTop, labelTop;

    private void Arrange()
    {
        if (building || surface.ClientSize.Width < 100) return;
        canvas.Width = surface.ClientSize.Width;
        int y = Px(4), control = Px(DesktopTheme.ControlHeight);
        var x = GradeUi.TextWidth(this, "계산 방식") + Px(16);
        modeLabel = new Rectangle(0, y, x, control);
        foreach (var choice in new[] { automatic, direct })
        {
            choice.Fit();
            choice.Location = new Point(x, y);
            x = choice.Right + Px(8);
        }
        scopeLabel = Rectangle.Empty;
        if (!Input.Settings.DirectFactors)
        {
            common.Fit();
            separate.Fit();
            var needed = GradeUi.TextWidth(this, "적용 범위") + Px(32) + common.Width + separate.Width + Px(8);
            if (x + needed > canvas.Width) { y += control + Px(8); x = 0; }
            else x += Px(8);
            scopeLabel = new Rectangle(x, y, GradeUi.TextWidth(this, "적용 범위") + Px(16), control);
            common.Location = new Point(scopeLabel.Right, y);
            separate.Location = new Point(common.Right + Px(8), y);
        }
        tableTop = y + control + Px(16);
        var columns = Columns();
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var top = tableTop + Px(28) + HeaderHeight + index * RowHeight;
            void Place(Control input, int column)
            {
                var width = columns[column + 1] - columns[column] - Px(8);
                if (width <= 0) return;
                if (row.Road is not null) width = Math.Min(width, Px(140));
                var height = input is ComboBox ? input.Height : RowHeight - Px(10);
                input.SetBounds(columns[column] + (columns[column + 1] - columns[column] - width) / 2, top + (RowHeight - height) / 2, width, height);
            }
            if (row.Road is not null) { Place(row.Road, 1); Place(row.Heavy, 2); continue; }
            Control[] editors = [row.Width, row.Grade, row.Left, row.First, row.Second, row.Angle, row.Right, row.Red];
            for (var column = 0; column < editors.Length; column++) Place(editors[column], column + 1);
        }
        capacityTop = tableTop + Px(28) + HeaderHeight + rows.Count * RowHeight + Px(16);
        labelTop = capacityTop + Px(28);
        var gap = Px(8);
        var cell = (canvas.Width - gap * (capacity.Length - 1)) / capacity.Length;
        var labelHeight = 2 * Font.Height + Px(4);
        for (var i = 0; i < capacity.Length; i++) capacity[i].SetBounds(i * (cell + gap), labelTop + labelHeight, cell, Px(30));
        canvas.Height = labelTop + labelHeight + Px(30) + Px(8);
        canvas.Invalidate();
    }

    private Rectangle modeLabel, scopeLabel;

    private void PaintText(Graphics graphics)
    {
        var bold = GradeUi.Font(this, bold: true);
        GradeUi.Text(graphics, "계산 방식", Font, modeLabel, DesktopTheme.Muted);
        if (!scopeLabel.IsEmpty) GradeUi.Text(graphics, "적용 범위", Font, scopeLabel, DesktopTheme.Muted);
        void Title(string title, string hint, int top)
        {
            var box = new Rectangle(0, top, canvas.Width, Px(24));
            GradeUi.Text(graphics, title, bold, box, DesktopTheme.AccentText);
            var used = GradeUi.TextWidth(this, title, bold: true) + Px(16);
            if (GradeUi.TextWidth(this, hint) < box.Width - used) GradeUi.Text(graphics, hint, Font, box, DesktopTheme.Muted, TextFormatFlags.Right);
        }
        if (Input.Settings.DirectFactors) Title("접근로별 보정계수", "별도 분석에서 산정한 값을 입력", tableTop);
        else Title("유입부 용량 P의 보정계수", "2026 도로용량편람 표 8-4, 8-13, 8-14 · 중차량 승용차환산계수 1.80", tableTop);
        Title("단로부 용량 C와 회전 차로를 부가한 경우의 유입부 용량 P′", "교차로 설계 지침 237~238쪽 예", capacityTop);

        var columns = Columns();
        var top = tableTop + Px(28);
        using (var fill = new SolidBrush(DesktopTheme.HeaderFill)) graphics.FillRectangle(fill, 0, top, canvas.Width, HeaderHeight);
        using var line = new Pen(DesktopTheme.Divider);
        graphics.DrawLine(line, 0, top + HeaderHeight - 1, canvas.Width, top + HeaderHeight - 1);
        var headers = Headers;
        for (var column = 0; column < headers.Length; column++)
            CenteredText.Draw(graphics, headers[column], Font, new Rectangle(columns[column], top, columns[column + 1] - columns[column], HeaderHeight), DesktopTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            Rectangle Cell(int column) => new(columns[column], top + HeaderHeight + index * RowHeight, columns[column + 1] - columns[column], RowHeight);
            GradeUi.Text(graphics, row.Direction?.ToString() ?? "공통", bold, Cell(0), DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
            var last = row.Road is not null ? row.Result : $"{row.Conditions.LeftEquivalent:0.00} / {row.Conditions.RightEquivalent:0.00}";
            GradeUi.Text(graphics, last, Font, Cell(headers.Length - 1), DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
            graphics.DrawLine(line, 0, Cell(0).Bottom - 1, canvas.Width, Cell(0).Bottom - 1);
        }
        for (var i = 0; i < capacity.Length; i++)
            CenteredText.Draw(graphics, $"{capacityLabels[i]}\n({capacityUnits[i]})", Font, new Rectangle(capacity[i].Left, labelTop, capacity[i].Width + Px(6), 2 * Font.Height + Px(2)), DesktopTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }
}
