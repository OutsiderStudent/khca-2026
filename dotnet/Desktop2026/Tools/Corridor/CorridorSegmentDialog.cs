using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class CorridorSegmentDialog : Form
{
    private readonly CorridorSegment original;
    private readonly ComboBox kind = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox connectorSide = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly CheckBox major = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly CheckBox laneChange = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly RoundedButton loadWorkZone = new() { Text = "공사구간 용량 가져오기", AutoSize = true, Dock = DockStyle.Fill };
    private readonly Dictionary<string, TextBox> fields = new(StringComparer.Ordinal);
    private readonly TableLayoutPanel groups = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3 };
    private GroupBox road = null!;
    private GroupBox movements = null!;
    private GroupBox options = null!;
    private GroupBox majorRoads = null!;
    private Label hint = new() { AutoSize = true, Padding = new Padding(7) };

    public CorridorSegment Segment { get; private set; }

    public CorridorSegmentDialog(CorridorSegment segment, bool advanced)
    {
        Load += (_, _) => DesktopTheme.Apply(this);
        original = Segment = segment;
        Text = "소구간 조건";
        ClientSize = new Size(955, 440);
        MinimumSize = new Size(850, 400);
        StartPosition = FormStartPosition.CenterParent;
        foreach (var label in CorridorWindow.KindLabels) kind.Items.Add(label);
        kind.SelectedIndex = (int)segment.Kind;
        connectorSide.Items.AddRange(["우측", "좌측"]);
        connectorSide.SelectedIndex = (int)segment.ConnectorSide;
        laneChange.Checked = segment.ChangesMainlineLanes;
        major.Checked = segment.Major is not null;
        for (var i = 0; i < 3; i++) groups.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        road = Section("구간·본선",
            ("구간명", "name", segment.Name), ("유형", "kind", null), ("구간 길이 (m)", "length", segment.LengthM),
            ("편도 본선 차로 수", "lanes", segment.Lanes), ("본선 하류 차로 수", "down", segment.MainDown),
            ("설계속도 (80/100/120)", "speed", segment.Speed), ("차로폭 (m)", "width", segment.Width),
            ("길어깨측 여유폭 (m)", "shoulder", segment.Shoulder), ("본선 진입 수요", "main", segment.Main));
        movements = Section("연결로·영향권",
            ("고속도로 간 접속부", "major", null), ("본선 차로 추가·축소", "laneChange", null),
            ("연결로 접속 방향", "side", null),
            ("유입 / 연결로 1 수요", "entry", segment.Entry), ("유출 / 연결로 2 수요", "exit", segment.Exit),
            ("연결로 통과량 (RT)", "rt", segment.RampThrough), ("합류 연결로 차로 수", "rampUp", segment.RampUp),
            ("분류 연결로 차로 수", "rampDown", segment.RampDown), ("연결로 속도 (km/h)", "rampSpeed", segment.RampSpeed),
            ("본선 자유속도 (선택)", "connectorSpeed", segment.ConnectorMainSpeed),
            ("가·감속 보조차로 (m)", "aux", segment.AuxiliaryLength), ("두 번째 보조차로 (m)", "aux2", segment.SecondAuxiliaryLength),
            ("노면 표시 끝단 간격 (m)", "distance", segment.NeighborDistance), ("인접 연결로 수요", "neighbor", segment.NeighborDemand),
            ("관측 공간평균속도", "observed", segment.ObservedSpeed),
            ("엇갈림 관측속도", "observedWeaving", segment.ObservedWeaving),
            ("비엇갈림 관측속도", "observedNonweaving", segment.ObservedNonweaving));
        options = Section("참고값 (선택)",
            ("본선 용량", "capacity", segment.MainCapacity),
            ("분류 연결로 실질 용량", "exitRampCapacity", segment.EffectiveExitRampCapacity),
            ("역류 시 상류 노드 용량", "spillbackCapacity", segment.SpillbackNodeCapacity),
            ("", "workZoneFile", null),
            ("개별 분석 밀도", "density", segment.IndependentDensity),
            ("개별 분석 LOS", "los", segment.IndependentLos), ("충격파 정상류 밀도", "wave", segment.WaveDensity),
            ("하류 유출 시 밀도", "discharge", segment.DischargeDensity));
        groups.Controls.Add(road, 0, 0);
        groups.Controls.Add(movements, 1, 0);
        var defaults = segment.Major ?? new ConnectorMajorJunction(new(3), new(2), new(4));
        (string, string, ConnectorMajorRoad)[] legs =
            [("상류 본선", "majorMain", defaults.Main), ("분기 도로", "majorBranch", defaults.Branch),
                ("하류 본선", "majorThrough", defaults.Through)];
        majorRoads = Section("도로별 조건 (부록 B.5)", legs.SelectMany(leg =>
        {
            var (label, key, legValues) = leg;
            return new (string, string, object?)[]
            {
                ($"{label} 차로 수", key + "Lanes", legValues.Lanes),
                ($"{label} 속도 (km/h)", key + "Speed", legValues.DesignSpeed),
                ($"{label} 용량 (승용차/시)", key + "Capacity", legValues.Capacity > 0 ? legValues.Capacity : null),
            };
        }).ToArray());
        var details = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        details.Controls.Add(majorRoads);
        details.Controls.Add(options);
        groups.Controls.Add(details, 2, 0);
        var ok = new RoundedButton { Text = "적용", AutoSize = true };
        ok.Click += (_, _) => Apply();
        var cancel = new RoundedButton { Text = "취소", DialogResult = DialogResult.Cancel, AutoSize = true };
        AcceptButton = ok;
        CancelButton = cancel;
        // Button edges line up with the field groups (8px panel + 5px table inset; each button keeps a 3px margin).
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 39, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 6, 10, 6) };
        buttons.Controls.AddRange([cancel, ok]);
        var body = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        body.Controls.Add(hint);
        body.Controls.Add(groups);
        Controls.Add(new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8), Controls = { body } });
        Controls.Add(buttons);
        kind.SelectedIndexChanged += (_, _) => RefreshFields(advanced);
        major.CheckedChanged += (_, _) => RefreshFields(advanced);
        laneChange.CheckedChanged += (_, _) => RefreshFields(advanced);
        loadWorkZone.Click += (_, _) => SelectWorkZoneFile();
        fields["rampUp"].TextChanged += (_, _) => RefreshFields(advanced);
        fields["rampDown"].TextChanged += (_, _) => RefreshFields(advanced);
        RefreshFields(advanced);
    }

    private GroupBox Section(string title, params (string Label, string Key, object? Value)[] entries)
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(5) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        for (var i = 0; i < entries.Length; i++)
        {
            var (label, key, value) = entries[i];
            if (key == "workZoneFile")
            {
                table.Controls.Add(loadWorkZone, 0, i);
                table.SetColumnSpan(loadWorkZone, 2);
                continue;
            }
            var field = key switch { "kind" => kind, "side" => connectorSide, "laneChange" => laneChange, "major" => major, _ => (Control?)null };
            if (field is null)
            {
                var box = new TextBox { Text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? "", Dock = DockStyle.Fill };
                fields.Add(key, box);
                field = box;
            }
            field.AccessibleName = label;
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, i);
            table.Controls.Add(field, 1, i);
        }
        return new GroupBox { Text = title, AutoSize = true, Dock = DockStyle.Top, Controls = { table } };
    }

    private void RefreshFields(bool advanced)
    {
        var current = (CorridorKind)kind.SelectedIndex;
        var rampOnly = current == CorridorKind.RampRamp;
        var weave = current == CorridorKind.Weaving;
        var connector = current is CorridorKind.Merge or CorridorKind.Diverge;
        var merge = current == CorridorKind.Merge;
        var isMajor = connector && major.Checked;
        var changesLanes = connector && !isMajor && laneChange.Checked;
        foreach (var id in new[] { "lanes", "speed", "width", "shoulder", "capacity" }) Show(id, !rampOnly && !isMajor);
        Show("main", !rampOnly);
        Show("down", weave);
        Show("entry", weave || rampOnly || merge);
        Show("exit", weave || rampOnly || current == CorridorKind.Diverge);
        Show("rt", weave);
        Show("rampUp", weave || merge && !changesLanes && !isMajor);
        Show("rampDown", weave || current == CorridorKind.Diverge && !changesLanes && !isMajor);
        foreach (var id in new[] { "aux", "connectorSpeed", "distance", "neighbor" }) Show(id, connector && !changesLanes && !isMajor);
        Show("rampSpeed", connector && !isMajor);
        Show(major, connector);
        Show(laneChange, connector && !isMajor);
        Show(connectorSide, connector && !isMajor);
        Show("aux2", connector && !changesLanes && !isMajor && fields[merge ? "rampUp" : "rampDown"].Text.Trim() == "2");
        Show("observed", rampOnly);
        Show("observedWeaving", weave);
        Show("observedNonweaving", weave);
        Show("exitRampCapacity", current == CorridorKind.Diverge);
        Show("spillbackCapacity", current == CorridorKind.Diverge);
        loadWorkZone.Visible = current == CorridorKind.Diverge;
        Show("wave", advanced);
        Show("discharge", advanced);
        movements.Visible = current != CorridorKind.Basic;
        options.Visible = !isMajor;
        majorRoads.Visible = isMajor;
        hint.Text = current switch
        {
            _ when isMajor => "도로별 수요와 용량을 확인합니다. 설계속도는 80·100·120km/h이며 용량을 비우면 차로당 기본 용량을 적용합니다.",
            CorridorKind.Merge when changesLanes => "차로 추가 후 본선은 기본구간으로 분석합니다. 1차로 연결로 용량을 함께 확인합니다.",
            CorridorKind.Diverge when changesLanes => "차로 축소 전 본선과 1차로 유출 연결로의 용량을 확인합니다. 수요와 용량 단위는 승용차/시입니다.",
            CorridorKind.Weaving => "교통량은 첨두환산승용차교통류율(승용차/시)입니다. RT는 유입과 유출 양쪽에 포함해 입력합니다.",
            CorridorKind.Merge => "상류 분류부와 500m 이내이면 분류 수요를 입력하세요. 교통량과 용량 단위는 승용차/시입니다.",
            CorridorKind.Diverge => "하류 합류부와 500m 이내이면 합류 수요를 입력하세요. 실질 용량 대비 수요가 0.95 이상이면 역류 보정을 검토합니다.",
            _ => "교통량과 용량은 승용차/시, 밀도는 승용차/km/차로입니다.",
        };
    }

    private void Show(string key, bool visible) => Show(fields[key], visible);

    private static void Show(Control control, bool visible)
    {
        var table = (TableLayoutPanel)control.Parent!;
        var label = table.Controls.OfType<Label>().Single(x => table.GetRow(x) == table.GetRow(control));
        label.Visible = control.Visible = visible;
    }

    private void SelectWorkZoneFile()
    {
        using var dialog = new OpenFileDialog { Title = "공사구간 분석 파일 선택", Filter = Program.OpenProjectFilter };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            LoadWorkZoneCapacity(dialog.FileName);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException
            or System.Text.Json.JsonException or FormatException or OverflowException)
        {
            AppMessage.Show(this, error.Message, "공사구간 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadWorkZoneCapacity(string path) =>
        fields["spillbackCapacity"].Text = CorridorFiles.ImportSpillbackCapacity(path).ToString(CultureInfo.CurrentCulture);

    private void Apply()
    {
        string TextOf(string id) => fields[id].Text.Trim();
        decimal? Optional(string id)
        {
            var value = TextOf(id);
            if (value.Length == 0) return null;
            if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out var result)) return result;
            throw new InvalidDataException($"{fields[id].AccessibleName} 값을 확인하세요.");
        }
        decimal Number(string id, decimal originalValue = 0) => Optional(id) ?? originalValue;
        int Integer(string id, int originalValue)
        {
            var number = Number(id, originalValue);
            if (number != decimal.Truncate(number) || number < 0 || number > int.MaxValue)
                throw new InvalidDataException($"{fields[id].AccessibleName}에 정수를 입력하세요.");
            return (int)number;
        }

        ConnectorMajorRoad ReadMajorRoad(string prefix) =>
            new(Integer(prefix + "Lanes", 0), Integer(prefix + "Speed", 0), Number(prefix + "Capacity"));

        try
        {
            var current = (CorridorKind)kind.SelectedIndex;
            var rampOnly = current == CorridorKind.RampRamp;
            var connector = current is CorridorKind.Merge or CorridorKind.Diverge;
            var isMajor = connector && major.Checked;
            var changesLanes = connector && !isMajor && laneChange.Checked;
            var weave = current == CorridorKind.Weaving;
            var useUp = current == CorridorKind.Merge || weave;
            var useDown = current == CorridorKind.Diverge || weave;
            var lanes = rampOnly || isMajor ? original.Lanes : Integer("lanes", 3);
            var updated = original with
            {
                Name = TextOf("name"), Kind = current, LengthM = Number("length"),
                Lanes = lanes, MainDown = changesLanes ? lanes + (current == CorridorKind.Merge ? 1 : -1) :
                    weave ? Integer("down", 3) : Math.Max(2, original.MainDown),
                ChangesMainlineLanes = changesLanes,
                Major = isMajor ? new(ReadMajorRoad("majorMain"), ReadMajorRoad("majorBranch"), ReadMajorRoad("majorThrough")) : null,
                Speed = rampOnly || isMajor ? original.Speed : Integer("speed", 100), Width = rampOnly || isMajor ? original.Width : Number("width", 3.5m),
                Shoulder = rampOnly || isMajor ? original.Shoulder : Number("shoulder", 1.5m), Main = rampOnly ? 0 : Number("main"),
                Entry = useUp || rampOnly ? Number("entry") : 0, Exit = useDown || rampOnly ? Number("exit") : 0,
                RampThrough = weave ? Number("rt") : 0, RampUp = useUp && !changesLanes && !isMajor ? Integer("rampUp", 1) : 1,
                RampDown = useDown && !changesLanes && !isMajor ? Integer("rampDown", 1) : 1, RampSpeed = connector && !isMajor ? Number("rampSpeed", 60) : 60,
                ConnectorMainSpeed = connector && !isMajor ? Optional("connectorSpeed") : null,
                ConnectorSide = connector && !isMajor ? (ConnectorSide)connectorSide.SelectedIndex : ConnectorSide.Right,
                AuxiliaryLength = connector && !isMajor ? Number("aux") : 0, SecondAuxiliaryLength = fields["aux2"].Visible ? Number("aux2") : 0,
                NeighborDistance = connector && !isMajor ? Number("distance") : 0, NeighborDemand = connector && !isMajor ? Number("neighbor") : 0,
                ObservedSpeed = rampOnly ? Optional("observed") : null, MainCapacity = rampOnly || isMajor ? null : Optional("capacity"),
                EffectiveExitRampCapacity = current == CorridorKind.Diverge && !isMajor ? Optional("exitRampCapacity") : null,
                SpillbackNodeCapacity = current == CorridorKind.Diverge && !isMajor ? Optional("spillbackCapacity") : null,
                ObservedWeaving = weave ? Optional("observedWeaving") : null,
                ObservedNonweaving = weave ? Optional("observedNonweaving") : null,
                IndependentDensity = isMajor ? null : Optional("density"), IndependentLos = !isMajor && TextOf("los") is { Length: > 0 } los ? los.ToUpperInvariant() : null,
                WaveDensity = isMajor ? null : Optional("wave"), DischargeDensity = isMajor ? null : Optional("discharge"),
            };
            var changedWeavingInputs = original.Kind switch
            {
                CorridorKind.RampRamp => updated.Kind != original.Kind || updated.Entry != original.Entry ||
                    updated.Exit != original.Exit || updated.ObservedSpeed != original.ObservedSpeed,
                CorridorKind.Weaving => updated.Kind != original.Kind || updated.Main != original.Main ||
                    updated.Entry != original.Entry || updated.Exit != original.Exit || updated.RampThrough != original.RampThrough ||
                    updated.LengthM != original.LengthM || updated.Speed != original.Speed || updated.Lanes != original.Lanes ||
                    updated.MainDown != original.MainDown || updated.RampUp != original.RampUp || updated.RampDown != original.RampDown,
                _ => false,
            };
            if (updated.IndependentDensity == original.IndependentDensity && updated.IndependentLos == original.IndependentLos &&
                (updated.ChangesMainlineLanes != original.ChangesMainlineLanes ||
                    updated.ConnectorSide != original.ConnectorSide || updated.ObservedWeaving != original.ObservedWeaving ||
                    updated.ObservedNonweaving != original.ObservedNonweaving || changedWeavingInputs))
                updated = updated with { IndependentDensity = null, IndependentLos = null };
            // The project writer and analysis use the same input validation.
            updated.Validate();
            Segment = updated;
            DialogResult = DialogResult.OK;
        }
        catch (InvalidDataException error)
        {
            AppMessage.Show(this, error.Message, "입력 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
