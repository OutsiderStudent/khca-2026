using System.Globalization;
using System.Reflection;
using KHCM2019.신호교차로;

namespace Khcm.Desktop;

internal sealed class ApproachQuickInputs : UserControl
{
    private const string QueueField = nameof(접근로데이터.v초기대기차량대수);
    private const string GroupField = nameof(접근로데이터.v차로군분류);
    private const string Automatic = "자동";
    private static readonly (string Field, string Label)[] TurnFields =
    [
        (nameof(접근로데이터.v좌회전교통량), "좌회전"),
        (nameof(접근로데이터.v직진교통량), "직진"),
        (nameof(접근로데이터.v우회전교통량), "우회전"),
        (nameof(접근로데이터.v유턴교통량), "유턴"),
    ];
    private static readonly (string Field, string Label)[] Toggles =
    [
        (nameof(접근로데이터.v비보호좌회전여부), "비보호 좌회전"),
        (nameof(접근로데이터.v유턴전용차로여부), "유턴 전용차로"),
    ];
    private static readonly (string Field, string Label)[] Fields =
    [
        (nameof(접근로데이터.v중차량비율), "중차량 비율 (%)"),
        (GroupField, "차로군 분류 (좌회전·직진·우회전)"),
        (nameof(접근로데이터.v비보호전용좌회전녹색시간), "비보호 전용 좌회전 녹색 (초)"),
        (nameof(접근로데이터.v전용우회전녹색시간), "전용 우회전 녹색 (초)"),
        (nameof(접근로데이터.v좌회전기본포화교통량), "좌회전 기본 포화교통량"),
        (nameof(접근로데이터.v직진기본포화교통량), "직진 기본 포화교통량"),
        (nameof(접근로데이터.v우회전기본포화교통량), "우회전 기본 포화교통량"),
    ];
    private static readonly string[] GroupChoices =
        ["", "좌", "직", "우", "좌/우", "좌/직우", "좌/직/우", "좌직", "좌/직", "좌직/우", "좌직우", "좌우", "직/우", "직우"];
    private readonly 신호교차로데이터처리 signal;
    private readonly DataGridView grid = new()
    {
        Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells, SelectionMode = DataGridViewSelectionMode.CellSelect,
        MultiSelect = false, TabIndex = 2,
    };
    private readonly TextBox[] volumes = new TextBox[TurnFields.Length];
    private readonly CheckBox[] toggles = new CheckBox[Toggles.Length];
    private readonly CheckBox uTurnInput = new() { Text = "유턴 교통량 입력", AutoSize = true };
    private readonly bool[] uTurnEnabled;
    private int source = -1;

    internal ApproachQuickInputs(신호교차로데이터처리 signal, Control laneQueues, Button detailsButton)
    {
        this.signal = signal;
        uTurnEnabled = signal.접근로.Select(approach => approach.v유턴교통량 > 0).ToArray();
        Dock = DockStyle.Fill;
        AccessibleName = "선택한 접근로 빠른 입력";
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "빠른 입력", ReadOnly = true, FillWeight = 56, SortMode = DataGridViewColumnSortMode.NotSortable,
            DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True },
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "입력값", FillWeight = 44, SortMode = DataGridViewColumnSortMode.NotSortable,
        });
        const int trafficColumns = 3;
        var traffic = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = trafficColumns, RowCount = 4, TabIndex = 0 };
        for (var column = 0; column < trafficColumns; column++)
            traffic.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / trafficColumns));
        for (var i = 0; i < TurnFields.Length; i++)
        {
            var label = TurnFields[i].Label;
            var column = i % trafficColumns;
            var labelRow = i / trafficColumns * 2;
            var isUTurn = i == TurnFields.Length - 1;
            traffic.Controls.Add(isUTurn ? uTurnInput : new Label { Text = label, AutoSize = true }, column, labelRow);
            var box = volumes[i] = new TextBox { Dock = DockStyle.Fill, TabIndex = i, AccessibleName = $"{label} 교통량 (대/시)" };
            traffic.Controls.Add(box, column, labelRow + 1);
        }
        traffic.SetColumnSpan(uTurnInput, trafficColumns);
        uTurnInput.CheckedChanged += (_, _) =>
        {
            volumes[^1].Enabled = uTurnInput.Checked;
            if (!uTurnInput.Checked) volumes[^1].Text = "0";
            if (source >= 0) uTurnEnabled[source] = uTurnInput.Checked;
        };
        var switches = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, TabIndex = 1 };
        for (var i = 0; i < Toggles.Length; i++)
        {
            var checkbox = toggles[i] = new CheckBox { Text = Toggles[i].Label, AutoSize = true, TabIndex = i };
            if (i == 0)
                checkbox.AccessibleDescription = "현시에 비보호 좌회전이 지정되지 않은 경우 적용합니다.";
            switches.Controls.Add(checkbox);
        }
        var queueHeader = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        queueHeader.Controls.Add(new Label { Text = "차로별 초기 대기차량 (대)", AutoSize = true, Margin = new Padding(3, 7, 10, 0) });
        queueHeader.Controls.Add(detailsButton);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(8) };
        for (var row = 0; row < 5; row++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label { Text = "교통량 (대/시)", AutoSize = true }, 0, 0);
        layout.Controls.Add(traffic, 0, 1);
        layout.Controls.Add(queueHeader, 0, 2);
        layout.Controls.Add(laneQueues, 0, 3);
        layout.Controls.Add(switches, 0, 4);
        layout.Controls.Add(grid, 0, 5);
        Controls.Add(layout);
    }

    internal static bool Handles(string field) => field == QueueField ||
        Fields.Concat(TurnFields).Concat(Toggles).Any(item => item.Field == field);

    internal void LoadApproach(int index, int laneCount)
    {
        source = laneCount > 0 ? index : -1;
        grid.Rows.Clear();
        Enabled = source >= 0;
        if (laneCount == 0) return;

        var approach = signal.접근로[source];
        for (var i = 0; i < volumes.Length; i++)
            volumes[i].Text = Convert.ToString(FindField(TurnFields[i].Field).GetValue(approach), CultureInfo.CurrentCulture);
        uTurnInput.Checked = volumes[^1].Enabled = uTurnEnabled[source];
        for (var i = 0; i < toggles.Length; i++)
            toggles[i].Checked = (bool)FindField(Toggles[i].Field).GetValue(approach)!;
        foreach (var (key, label) in Fields)
        {
            var field = FindField(key);
            AddInput(label, field, field.GetValue(approach));
        }
        grid.ClearSelection();
    }

    private static FieldInfo FindField(string name) => typeof(접근로데이터).GetField(name)!;

    private void AddInput(string label, FieldInfo field, object? value)
    {
        var row = grid.Rows[grid.Rows.Add(label)];
        if (field.Name == GroupField)
        {
            var stored = (string?)value ?? "";
            var choices = GroupChoices.Append(stored)
                .GroupBy(code => code.Replace('_', '/'))
                .Select(group => new GroupOption(group.Last(), LaneGroupLabel(group.Key))).ToArray();
            row.Cells[1] = new DataGridViewComboBoxCell
            {
                FlatStyle = FlatStyle.Flat, DataSource = choices,
                DisplayMember = nameof(GroupOption.Label), ValueMember = nameof(GroupOption.Code),
            };
            value = stored;
        }
        row.Cells[1].Value = value;
        row.Tag = field;
    }

    internal void Commit()
    {
        if (source < 0) return;
        if (!grid.EndEdit())
            throw new InvalidDataException("빠른 입력의 편집 중인 값을 확인하세요.");

        object draft = signal.접근로[source];
        for (var i = 0; i < volumes.Length; i++)
        {
            if (i == volumes.Length - 1 && !uTurnInput.Checked)
            {
                FindField(TurnFields[i].Field).SetValue(draft, 0m);
                continue;
            }
            if (!TryReadNonnegative(volumes[i].Text, out var volume))
            {
                volumes[i].Focus();
                throw new InvalidDataException($"{TurnFields[i].Label} 교통량에 0 이상의 숫자를 입력하세요.");
            }
            FindField(TurnFields[i].Field).SetValue(draft, volume);
        }
        for (var i = 0; i < toggles.Length; i++)
            FindField(Toggles[i].Field).SetValue(draft, toggles[i].Checked);
        foreach (DataGridViewRow row in grid.Rows)
        {
            var field = (FieldInfo)row.Tag!;
            var cell = row.Cells[1];
            if (field.Name == GroupField)
                field.SetValue(draft, cell.Value ?? "");
            else
            {
                var text = Convert.ToString(cell.Value, CultureInfo.CurrentCulture);
                var heavyVehicleShare = field.Name == nameof(접근로데이터.v중차량비율);
                if (!TryReadNonnegative(text, out var number) || (heavyVehicleShare && number > 100))
                {
                    grid.CurrentCell = cell;
                    throw new InvalidDataException(heavyVehicleShare
                        ? "중차량 비율은 0~100 사이의 숫자로 입력하세요."
                        : $"{row.Cells[0].Value}에 0 이상의 숫자를 입력하세요.");
                }
                field.SetValue(draft, number);
            }
        }
        signal.접근로[source] = (접근로데이터)draft;
    }

    internal static bool TryReadNonnegative(string? text, out decimal value) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value) && value >= 0;

    private static string LaneGroupLabel(string code)
    {
        if (code.Length == 0) return Automatic;
        if (code.Any(value => value is not ('좌' or '직' or '우' or '/'))) return code;
        return string.Join(" / ", code.Split('/').Select(group => string.Join("+", group.Select(turn => turn switch
        {
            '좌' => "좌회전", '직' => "직진", _ => "우회전",
        }))));
    }

    private sealed record GroupOption(string Code, string Label);
}
