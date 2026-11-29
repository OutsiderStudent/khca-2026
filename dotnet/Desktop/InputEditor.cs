using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using KHCM2019.신호교차로;
using Khcm.Calculations;

namespace Khcm.Desktop;

internal sealed class InputEditor : Form
{
    private static readonly Dictionary<string, HashSet<string>> InputFields = ReadInputFields();
    private static readonly HashSet<string> Metadata = ["v도로명", "v교차로명", "v분석자명", "v조사자명", "v비고"];
    private readonly DataGridView grid = new()
    {
        Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
    };
    private readonly SignalLayoutEditor? signalLayout;
    private readonly AnalysisInputView? analysisInputs;
    private readonly string[]? destinationNames;

    public InputEditor(string title, object analysis, string[]? destinationNames = null)
    {
        this.destinationNames = destinationNames;
        Text = title + " · 분석 조건";
        ClientSize = destinationNames is null ? new Size(950, 640) : new Size(640, 580);
        MinimumSize = destinationNames is null ? new Size(700, 500) : new Size(480, 380);
        StartPosition = FormStartPosition.CenterParent;
        var input = new TabPage("분석 조건");
        if (destinationNames is null)
        {
            analysisInputs = new AnalysisInputView(analysis, InputFields);
            input.Controls.Add(analysisInputs);
        }
        else
        {
            var label = new DataGridViewTextBoxColumn { HeaderText = "항목", ReadOnly = true, FillWeight = 65 };
            grid.Columns.Add(label);
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "입력값", FillWeight = 35 });
            AddFields(analysis, "", () => { });
            input.Controls.Add(DetailedApproachView());
        }
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(input);
        if (analysis is 신호교차로데이터처리 signal)
        {
            signalLayout = new SignalLayoutEditor(signal) { Dock = DockStyle.Fill };
            var layout = new TabPage("접근로·차로·현시");
            layout.Controls.Add(signalLayout);
            tabs.TabPages.Add(layout);
            tabs.SelectedTab = layout;
        }

        var apply = new RoundedButton { Text = "적용", AutoSize = true };
        apply.Click += (_, _) => Apply();
        var cancel = new RoundedButton { Text = "취소", AutoSize = true, DialogResult = DialogResult.Cancel };
        var commands = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        commands.Controls.AddRange([cancel, apply]);
        var layoutRoot = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8) };
        layoutRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layoutRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layoutRoot.Controls.Add(tabs, 0, 0);
        layoutRoot.Controls.Add(commands, 0, 1);
        Controls.Add(layoutRoot);
        CancelButton = cancel;
    }

    private Control DetailedApproachView()
    {
        var categories = new TabControl { Dock = DockStyle.Fill };
        foreach (var category in new[] { "도로·운영", "교통량·회전", "버스·보행·주차", "공사 조건" })
            if (grid.Rows.Cast<DataGridViewRow>().Any(row => ApproachDetailGroup(((Input)row.Tag!).Field) == category))
                categories.TabPages.Add(category);
        categories.Selecting += (_, args) => args.Cancel = !grid.EndEdit();
        categories.SelectedIndexChanged += (_, _) => FilterRows();
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, categories.Font.Height + 13));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(categories, 0, 0);
        layout.Controls.Add(grid, 0, 1);
        FilterRows();
        return layout;

        void FilterRows()
        {
            var category = categories.SelectedTab?.Text;
            grid.CurrentCell = null;
            foreach (DataGridViewRow row in grid.Rows)
                row.Visible = category is null || ApproachDetailGroup(((Input)row.Tag!).Field) == category;
        }
    }

    private static string ApproachDetailGroup(string field)
    {
        if (field.StartsWith("v공사", StringComparison.Ordinal) || field is "v상하류부구분" or "v점용차로수" or
            "v차량정지시차두공간간격" or "v충격파속도" or "v평균가속도" or "v평균이동속도" or "v포화차두시간" or "v용량감소지수")
            return "공사 조건";
        if (field.StartsWith("v버스", StringComparison.Ordinal) || field is "v노상주차유무" or "v주차활동대수" or
            "v보행신호시간" or "v횡단보행자수" or "v중앙버스상류부정류장이격거리")
            return "버스·보행·주차";
        if (field.EndsWith("교통량", StringComparison.Ordinal) || field == "v회전타입")
            return "교통량·회전";
        return "도로·운영";
    }

    private void AddFields(object data, string prefix, Action writeBack)
    {
        InputFields.TryGetValue(data.GetType().FullName ?? "", out var inputs);
        var fields = data.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);
        if (data is 접근로데이터)
            fields = fields.OrderBy(field => field.Name switch
            {
                "v평균차로폭" => 0, "v경사" => 1, "v중차량비율" => 2, "v좌회전곡선반경" => 3,
                "v교통량" => 4, "v회전타입" => 5, _ => 6,
            }).ToArray();
        foreach (var field in fields)
        {
            if (field.IsInitOnly)
                continue;
            var value = field.GetValue(data);
            var name = prefix + (field.Name switch
            {
                "v평균차로폭" when data is 접근로데이터 => "평균 차로 폭 (m)",
                "v비보호좌회전여부" when data is 접근로데이터 => "비보호 좌회전 (현시 미지정 시)",
                "v비보호전용좌회전녹색시간" when data is 접근로데이터 => "비보호 전용 좌회전 녹색시간 (초)",
                "v좌회전곡선반경" when data is 접근로데이터 => "좌회전 곡선 반경 (m)",
                "v회전타입" => "회전 유형",
                "v공사중유형" => "공사 유형",
                "v상하류부구분" => "공사 위치 (상·하류부)",
                _ => field.Name.TrimStart('v'),
            });
            if (SignalLayoutEditor.Handles(data, field.Name) || (destinationNames is not null && ApproachQuickInputs.Handles(field.Name)))
                continue;
            var userInput = (inputs?.Contains(field.Name) ?? false) || Metadata.Contains(field.Name);
            var choices = data is 접근로데이터 approach ? field.Name switch
            {
                "v회전타입" => ["좌회전", "직진", "우회전"],
                "v공사중유형" when approach.v접근로전체차로수 == 1 =>
                    ["차로점용(교대통행)", "차로점용(도로폐쇄)", "차로폭축소", "차로(측방)이동", "복공판"],
                "v공사중유형" => ["차로점용", "차로폭축소", "차로(측방)이동", "복공판"],
                "v상하류부구분" => ["상류부", "하류부"],
                _ => AnalysisDefaults.Choices(field.Name),
            } : AnalysisDefaults.Choices(field.Name);
            if (value is IList sequence && value is not Array { Rank: > 1 })
            {
                var element = field.FieldType.IsArray
                    ? field.FieldType.GetElementType()
                    : field.FieldType.GetGenericArguments().FirstOrDefault();
                for (var i = 0; i < sequence.Count; i++)
                {
                    var index = i;
                    var item = sequence[index];
                    var itemName = destinationNames is not null && field.Name is ("v교통량" or "v회전타입")
                        ? $"{destinationNames[index]} 진출 · {name}" : $"{name} {index + 1}";
                    if (item?.GetType().Assembly == typeof(AnalysisRunner).Assembly)
                    {
                        AddFields(item, itemName + " / ", () =>
                        {
                            if (item.GetType().IsValueType)
                                sequence[index] = item;
                            writeBack();
                        });
                    }
                    else if (userInput && element is not null && IsEditable(element))
                    {
                        AddRow(itemName, item, element, field.Name, choices, changed =>
                        {
                            sequence[index] = changed;
                            writeBack();
                        });
                    }
                }
            }
            else if (userInput && IsEditable(field.FieldType))
            {
                AddRow(name, value, field.FieldType, field.Name, choices, changed =>
                {
                    field.SetValue(data, changed);
                    writeBack();
                });
            }
        }
    }

    private static bool IsEditable(Type type) =>
        type == typeof(string) || type == typeof(bool) || type.IsEnum ||
        type == typeof(int) || type == typeof(decimal) || type == typeof(double);

    private void AddRow(string name, object? value, Type type, string key, string[] choices, Action<object?> set)
    {
        var row = grid.Rows[grid.Rows.Add(name)];
        if (type == typeof(bool))
        {
            var cell = new DataGridViewCheckBoxCell();
            row.Cells[1] = cell;
            cell.Value = value;
        }
        else if (type == typeof(string) && choices.Length > 0)
        {
            var cell = new DataGridViewComboBoxCell { FlatStyle = FlatStyle.Flat };
            cell.Items.AddRange(choices);
            if (value is string existing && !cell.Items.Contains(existing))
                cell.Items.Add(existing);
            row.Cells[1] = cell;
            cell.Value = value;
        }
        else
        {
            row.Cells[1].Value = DisplayText.WithoutLegacyBrand(Convert.ToString(value, CultureInfo.CurrentCulture));
        }
        row.Tag = new Input(type, key, set, value);
    }

    private void Apply()
    {
        if (analysisInputs is null) grid.EndEdit();
        try
        {
            var changes = analysisInputs?.PendingChanges().ToList() ?? [];
            foreach (DataGridViewRow row in grid.Rows)
            {
                var input = (Input)row.Tag!;
                var data = row.Cells[1].Value;
                var text = Convert.ToString(data, CultureInfo.CurrentCulture) ?? "";
                if (input.Type == typeof(string) && !Metadata.Contains(input.Field) &&
                    !Regex.IsMatch(text, @"\A[\p{L}\p{M}\p{Nd}\s.%(),+/_:~\-]*\z"))
                {
                    throw new FormatException($"{row.Cells[0].Value}에 지원하지 않는 문자가 있습니다.");
                }
                var parsed = input.Type == typeof(string)
                    ? DisplayText.WithoutLegacyBrand(text)
                    : input.Type.IsEnum
                        ? Enum.Parse(input.Type, text, ignoreCase: true)
                        : Convert.ChangeType(data, input.Type, CultureInfo.CurrentCulture);
                if (destinationNames is not null && input.Field == "v평균차로폭" && parsed is decimal width && width <= 0 &&
                    !Equals(parsed, input.OriginalValue))
                    throw new FormatException("평균 차로 폭은 0보다 커야 합니다.");
                if (destinationNames is not null && input.Field == "v회전타입" &&
                    !Equals(parsed, input.OriginalValue) && parsed is not ("좌회전" or "직진" or "우회전"))
                    throw new FormatException($"{row.Cells[0].Value}에는 좌회전, 직진, 우회전 중 하나를 입력하세요.");
                if (destinationNames is null || !Equals(parsed, input.OriginalValue))
                    changes.Add(() => input.Write(parsed));
            }

            foreach (var change in changes)
                change();
            signalLayout?.Apply();
            DialogResult = DialogResult.OK;
        }
        catch (Exception error)
        {
            MessageBox.Show(this, DisplayText.WithoutLegacyBrand(error.Message), "입력값 확인",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && grid.Parent is null)
            grid.Dispose();
        base.Dispose(disposing);
    }

    private static Dictionary<string, HashSet<string>> ReadInputFields()
    {
        var assembly = typeof(InputEditor).Assembly;
        var name = assembly.GetManifestResourceNames().Single(item => item.EndsWith(".InputFields.json", StringComparison.Ordinal));
        using var resource = assembly.GetManifestResourceStream(name)!;
        return JsonSerializer.Deserialize<Dictionary<string, HashSet<string>>>(resource)!;
    }

    internal static bool IsAnalysisInput(Type owner, string field) =>
        InputFields.TryGetValue(owner.FullName ?? "", out var keys) && keys.Contains(field);

    private sealed record Input(Type Type, string Field, Action<object?> Write, object? OriginalValue);
}
