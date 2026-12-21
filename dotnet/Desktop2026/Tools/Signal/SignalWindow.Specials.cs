using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private sealed class BasisOption : RadioButton
    {
        protected override bool ShowFocusCues => false;
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Focused && base.ShowFocusCues)
            {
                using var pen = new Pen(DesktopTheme.Accent, DesktopTheme.Px(this, 2)); // grid-exempt: 도면·아이콘 내부 선 및 선택 영역
                e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
            }
        }
    }

    private const string AuxiliaryQueueLabel = "우회전 부가차로 초기대기 (대)";
    private bool usesSurveyedPedestrianGreens;
    private Action? updateCardinalLeftEquivalent, updateFiveLeftEquivalent;
    private readonly FlowLayoutPanel throughQueueFields = FieldFlow();
    private DataGridViewCell[] throughQueueCells = [];

    private void LoadSurveyOptions(SignalInput input)
    {
        usesSurveyedPedestrianGreens = !input.AutomaticPedestrianGreen &&
            input.Approaches.Any(a => a.Lanes.Count != 0) &&
            input.Approaches.Any(a => a.RightTiming is { PedestrianGreenDuration: > 0 } && !a.DedicatedRightSignal ||
                a.UTurnTiming is not null);
    }

    private Control BuildSurveyValues(Control fields, bool five = false)
    {
        var body = Stack();
        body.Controls.Add(fields);
        if (!five) body.Controls.Add(throughQueueFields);
        return body;
    }

    private static Control TrafficConditionsCard(Control conditions, Control bulk, Control surveys)
    {
        var content = Stack();
        var row = (TableLayoutPanel)conditions;
        row.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
        row.Controls.Add(bulk, 1, 0);
        bulk.Padding = Padding.Empty;
        bulk.Margin = Padding.Empty;
        void Arrange()
        {
            var narrow = row.ClientSize.Width < DesktopTheme.Px(row, 720);
            if (row.GetRow(bulk) == (narrow ? 1 : 0) && row.GetColumnSpan(bulk) == (narrow ? 3 : 2)) return;
            row.SuspendLayout();
            row.SetColumnSpan(bulk, 1);
            row.RowCount = 2;
            row.SetCellPosition(bulk, narrow ? new(0, 1) : new(1, 0));
            row.SetColumnSpan(bulk, narrow ? 3 : 2);
            row.SetColumnSpan(row.Controls[0], narrow ? 2 : 1);
            row.ResumeLayout(true);
        }
        row.SizeChanged += (_, _) => Arrange();
        row.DpiChangedAfterParent += (_, _) => Arrange();
        content.Controls.AddRange([conditions, surveys]);
        return new RoundedGroupBox
        {
            Text = "교통 조건", Dock = DockStyle.Top, AutoSize = true,
            Padding = new Padding(DesktopTheme.CardPadding), Controls = { content },
        };
    }

    private void RefreshThroughQueueFields(SignalDirection direction)
    {
        var rows = lanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, direction))
            .Where(row => !row.Cells[ThroughQueueColumn].ReadOnly).ToArray();
        var cells = rows.Select(row => row.Cells[ThroughQueueColumn]).ToArray();
        if (!cells.SequenceEqual(throughQueueCells))
        {
            throughQueueCells = cells;
            throughQueueFields.SuspendLayout();
            try
            {
                while (throughQueueFields.Controls.Count != 0) throughQueueFields.Controls[0].Dispose();
                foreach (var row in rows)
                {
                    var cell = row.Cells[ThroughQueueColumn];
                    var label = $"{row.Cells[1].Value}차로 직진 초기대기차량 (대)";
                    var editor = new TextBox { AccessibleDescription = SurveyHelp(label) };
                    var host = new ReferenceField(label, editor, throughQueueFields.Controls.Count) { Width = DesktopTheme.Px(throughQueueFields, 232) };
                    var tooltip = new MotionToolTip();
                    tooltip.SetToolTip(editor, editor.AccessibleDescription);
                    editor.Disposed += (_, _) => tooltip.Dispose();
                    editor.TextChanged += (_, _) =>
                    {
                        if (!syncingDirections && cell.DataGridView == lanes && !cell.ReadOnly)
                            cell.Value = editor.Text.Trim();
                    };
                    throughQueueFields.Controls.Add(host);
                }
            }
            finally { throughQueueFields.ResumeLayout(true); }
        }
        for (var i = 0; i < cells.Length; i++)
        {
            var editor = ((ReferenceField)throughQueueFields.Controls[i]).EditorControl;
            var value = cells[i].Value?.ToString() ?? "";
            if (editor.Text != value && !editor.Focused) editor.Text = value;
        }
    }

    private static string? SurveyHelp(string label) => label switch
    {
        "녹색신호 도착률" => "0~1로 입력합니다. 비워 두면 균일도착을 적용합니다.",
        "상류 포화도" => "0~1로 입력합니다. 비워 두면 분석 접근로의 포화도를 적용합니다.",
        AuxiliaryQueueLabel => "비워 두면 우회전 부가차로 초기대기를 따로 반영하지 않습니다.",
        _ when label.EndsWith("직진 초기대기차량 (대)", StringComparison.Ordinal) =>
            "비워 두면 기존 직·우 초기대기 배분을 적용합니다. 조사값 0은 직접 입력하세요.",
        _ => null,
    };

    private Control BuildLeftEquivalentChoice(Func<DataGridViewCell?> radiusCell, bool five = false)
    {
        var count = new BasisOption { Text = "대향진출로 차로 수 (기본)", AutoSize = true };
        var radius = new BasisOption { Text = "곡선반경", AutoSize = true };
        var options = FieldFlow();
        options.Padding = Padding.Empty;
        options.Margin = Padding.Empty;
        options.Controls.Add(new Label { AutoSize = true, Text = "좌회전 환산 기준", Margin = new Padding(0, 4, 8, 0) });
        options.Controls.Add(count);
        options.Controls.Add(radius);
        var status = new Label
        {
            AccessibleName = "좌회전 환산 기준 안내", Dock = DockStyle.Top, AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 0, 0, DesktopTheme.Space4),
            Height = DesktopTheme.Px(this, DesktopTheme.Space24),
        };
        status.DpiChangedAfterParent += (_, _) => status.Height = DesktopTheme.Px(status, DesktopTheme.Space24);
        var host = Stack();
        host.Margin = Padding.Empty;
        host.Controls.AddRange([options, status]);
        var synchronizing = false;
        void Update()
        {
            synchronizing = true;
            try
            {
                var cell = radiusCell();
                options.Enabled = cell is { ReadOnly: false };
                radius.Checked = cell is not null && UsesLeftRadius(cell);
                count.Checked = !radius.Checked;
                status.Text = radius.Checked ? "곡선반경 적용 중" : "대향진출로 차로 수 적용 중";
            }
            finally { synchronizing = false; }
        }
        void Choose(bool useRadius)
        {
            if (synchronizing || radiusCell() is not { ReadOnly: false } cell || UsesLeftRadius(cell) == useRadius) return;
            cell.Tag = useRadius;
            Changed();
        }
        radius.CheckedChanged += (_, _) => { if (radius.Checked) Choose(true); };
        count.CheckedChanged += (_, _) => { if (count.Checked) Choose(false); };
        if (five)
        {
            updateFiveLeftEquivalent = Update;
            options.Disposed += (_, _) => { if (updateFiveLeftEquivalent == Update) updateFiveLeftEquivalent = null; };
        }
        else updateCardinalLeftEquivalent = Update;
        return host;
    }

    private static bool UsesLeftRadius(DataGridViewCell cell) =>
        cell.Tag is bool selected ? selected : TrySignalNumber(cell.Value?.ToString() ?? "", out var radius) && radius > 0;

    private static void SetLeftEquivalentField(ReferenceField field, DataGridViewCell cell, bool isRadius, bool useRadius)
    {
        bool active = isRadius == useRadius;
        field.EditorControl.Enabled = active && !cell.ReadOnly;

    }

    private static double ReadLeftRadius(DataGridViewRow row, int column)
    {
        // Zero is the existing on-disk and analysis representation for lane-count mode.
        if (row.Cells[column].Tag is false) return 0;
        var radius = Value(row, column);
        if (row.Cells[column].Tag is true && (!double.IsFinite(radius) || radius <= 0))
            throw new InvalidDataException($"{row.Cells[0].Value} 좌회전 곡선반경 (m)은 0보다 커야 합니다.");
        return radius;
    }
}
