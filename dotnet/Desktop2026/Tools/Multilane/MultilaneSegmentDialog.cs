using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class MultilaneSegmentDialog : Form
{
    private readonly TextBox name = new();
    private readonly NumericUpDown length = Number(0, 200, 3);
    private readonly MultilaneLanePicker lanes = new();
    private readonly NumericUpDown volume = Number(0, 100000);
    private readonly NumericUpDown accesses = Number(0, 10000, 0);
    private readonly NumericUpDown bend = Number(0, 1000), hill = Number(0, 1000);
    private readonly NumericUpDown signals = Number(0, 1000, 0), green = Number(0, 1), cycle = Number(0, 1000);
    private readonly NumericUpDown tunnel = Number(0, 100000), work = Number(0, 100, 3), openLanes = Number(0, 8, 0);
    private readonly TextBox observed = new() { PlaceholderText = "선택" };
    private readonly TextBox workCapacity = new() { PlaceholderText = "최종 용량" };

    public MultilaneSegment Segment { get; private set; }

    public MultilaneSegmentDialog(MultilaneSegment segment, bool showSignals)
    {
        Load += (_, _) => DesktopTheme.Apply(this);
        Segment = segment;
        Text = "다차로도로 소구간";
        ClientSize = new Size(740, 398);
        MinimumSize = new Size(690, 310);
        StartPosition = FormStartPosition.CenterParent;
        name.Text = segment.Name;
        length.Value = segment.LengthKm; lanes.Total = segment.Lanes * 2 + (segment.KhcsOddLaneTotal ? 1 : 0);
        volume.Value = segment.Volume; accesses.Value = segment.Accesses;
        bend.Value = segment.Bendiness; signals.Value = segment.Signals;
        green.Value = segment.GreenRatio; cycle.Value = segment.Cycle;
        tunnel.Value = segment.TunnelLengthM; work.Value = segment.WorkLengthKm; openLanes.Value = segment.WorkOpenLanes;
        observed.Text = segment.ObservedCarMaximum?.ToString(CultureInfo.CurrentCulture) ?? "";
        workCapacity.Text = segment.ObservedWorkCapacity?.ToString(CultureInfo.CurrentCulture) ?? "";
        var columns = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var left = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        left.Controls.Add(Fields("터널·공사",
            ("터널 전체 연장 (m, 0=없음)", tunnel), ("공사 전체 연장 (km, 0=없음)", work),
            ("공사 시 편도 개방 차로 수", openLanes), ("실측 공사 최종 용량 (대/시)", workCapacity)));
        left.Controls.Add(Fields("구간·교통",
            ("소구간명", name), ("길이 (km)", length), ("편도 차로 수", lanes), ("편도 교통량 (대/시)", volume)));
        columns.Controls.Add(left);
        var optional = new List<(string Label, Control Control)>
        {
            ("유출입 지점 수", accesses), ("평면 굴곡도 (°/km)", bend), ("종단 경사도 (m/km)", hill),
            ("관측 승용차 최대속도 (km/h)", observed),
        };
        if (showSignals || segment.Signals > 0)
            optional.AddRange([("신호등 수", signals), ("유효 녹색시간비 g/C", green), ("신호주기 (초, 선택)", cycle)]);
        columns.Controls.Add(Fields("선형 및 신호", optional.ToArray()));
        FacilityDetails.InCard("multilane", "segmentGrade", hill);
        FacilityDetails.AfterLoad(columns, false);
        hill.Value = segment.Hilliness;
        FacilityDetails.AfterLoad(columns, true);
        // Button edges line up with the field columns (8px panel + 6px table inset; each button keeps a 3px margin).
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 37, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(11, 5, 11, 5) };
        var cancel = new RoundedButton { Text = "취소", AutoSize = true, DialogResult = DialogResult.Cancel };
        var apply = new RoundedButton { Text = "적용", AutoSize = true };
        apply.Click += (_, _) => Apply();
        buttons.Controls.AddRange([cancel, apply]);
        Controls.Add(new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8), Controls = { columns } });
        Controls.Add(buttons);
        AcceptButton = apply;
        CancelButton = cancel;
    }

    private void Apply()
    {
        try
        {
            var measured = OptionalNumber(observed, "관측 승용차 최대속도를 확인하세요.");
            var updated = new MultilaneSegment(name.Text.Trim(), length.Value, lanes.Total / 2, volume.Value,
                (int)accesses.Value, bend.Value, hill.Value, (int)signals.Value, green.Value, cycle.Value, measured,
                tunnel.Value, work.Value, (int)openLanes.Value)
            {
                KhcsOddLaneTotal = lanes.Total % 2 != 0,
                ObservedWorkCapacity = OptionalNumber(workCapacity, "실측 공사 최종 용량을 확인하세요."),
            };
            updated.Validate();
            Segment = updated;
            DialogResult = DialogResult.OK;
        }
        catch (InvalidDataException error)
        {
            AppMessage.Show(this, error.Message, "입력 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static decimal? OptionalNumber(TextBox field, string message)
    {
        if (string.IsNullOrWhiteSpace(field.Text)) return null;
        return decimal.TryParse(field.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var number)
            ? number : throw new InvalidDataException(message);
    }

    private static GroupBox Fields(string title, params (string Label, Control Control)[] fields)
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(6) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        for (var row = 0; row < fields.Length; row++)
        {
            var (label, control) = fields[row];
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
            control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            control.AccessibleName = label;
            table.Controls.Add(control, 1, row);
        }
        return new GroupBox { Text = title, Dock = DockStyle.Top, AutoSize = true, Controls = { table } };
    }

    private static NumericUpDown Number(decimal min, decimal max, int digits = 2) => new()
    {
        Minimum = min, Maximum = max, DecimalPlaces = digits, Increment = max == 1 ? .01m : 1m,
        ThousandsSeparator = max >= 1000,
    };
}
