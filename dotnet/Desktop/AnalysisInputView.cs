using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Khcm.Desktop;

internal sealed partial class AnalysisInputView : UserControl
{
    private static readonly TimeBand[] TimeBands = Enumerable.Range(0, 24)
        .Select(hour => new TimeBand(hour, $"{hour:00}:00~{(hour + 1) % 24:00}:00")).ToArray();
    private readonly object analysis;
    private readonly Dictionary<string, HashSet<string>> manifest;
    private readonly string module;
    private readonly TabControl navigation = new() { Dock = DockStyle.Fill };
    private readonly TabControl tableTabs = new() { Dock = DockStyle.Fill };
    private readonly List<TabPage> sections = [];
    private readonly Dictionary<string, DataGridViewCell> scalars = [];
    private readonly Dictionary<string, DataGridViewCell> sketchValues = [];
    private readonly List<DataGridView> grids = [];
    private readonly List<RepeatedTable> tables = [];
    private readonly List<Action> finalize = [];
    private readonly AnalysisSketch? sketch;
    private readonly TableLayoutPanel layout;
    private readonly string? modeField;
    private DataGridViewCell? selectedInput;
    private ToolStripDropDown? datePopup;
    private DataGridViewCell? dateCell;
    private bool refreshing = true;
    private string Mode => modeField is null ? "" : Convert.ToString(Read(modeField), CultureInfo.CurrentCulture) ?? "";

    internal AnalysisInputView(object analysis, Dictionary<string, HashSet<string>> manifest)
    {
        this.analysis = analysis;
        this.manifest = manifest;
        module = analysis.GetType().Name.Replace("데이터처리", "", StringComparison.Ordinal);
        modeField = AnalysisInputOptions.ModeField(module);
        Dock = DockStyle.Fill;

        AddTables();
        var groups = Fields(analysis.GetType())
            .Where(field => !field.FieldType.IsArray && !SignalLayoutEditor.Handles(analysis, field.Name) && !InTable(field.Name))
            .OrderBy(field => field.Name == modeField ? -2 : IsCount(field.Name) ? -1 : 0)
            .ThenBy(field => Array.IndexOf(AnalysisInputOptions.Metadata, field.Name))
            .GroupBy(field => AnalysisInputOptions.Group(module, field.Name))
            .OrderBy(group => group.Key switch { "기본 정보" => 0, "분석 조건" => 1, _ => 2 });
        foreach (var group in groups)
        {
            var grid = NewScalarGrid();
            var page = new TabPage(group.Key);
            page.Controls.Add(grid);
            navigation.TabPages.Add(page);
            sections.Add(page);
            foreach (var field in group)
                scalars.Add(field.Name, AddScalar(grid, field));
        }

        layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 49));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 51));
        if (module == "신호교차로")
            layout.Controls.Add(navigation, 0, 0);
        else
        {
            sketch = new AnalysisSketch(module, () => Mode, Read) { Dock = DockStyle.Fill };
            sketch.ApproachSelected += SelectApproach;
            tableTabs.SelectedIndexChanged += (_, _) => RefreshSketchFocus();
            navigation.SelectedIndexChanged += (_, _) => RefreshSketchFocus();
            var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            top.Controls.Add(sketch, 0, 0);
            top.Controls.Add(navigation, 1, 0);
            layout.Controls.Add(top, 0, 0);
        }
        layout.Controls.Add(tableTabs, 0, 1);
        Controls.Add(layout);
        RefreshInputs();
    }

    private IEnumerable<FieldInfo> Fields(Type type)
    {
        if (!manifest.TryGetValue(type.FullName ?? "", out var keys)) return [];
        var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(field => !field.IsInitOnly && (keys.Contains(field.Name) || AnalysisInputOptions.Metadata.Contains(field.Name)) &&
                (field.FieldType != typeof(object) || field.Name is "v조사일자" or "v분석일자") && field.Name != "v분석파일종류");
        return fields;
    }

    private object? Read(string field) =>
        scalars.TryGetValue(field, out var cell) || sketchValues.TryGetValue(field, out cell)
            ? cell.Value : analysis.GetType().GetField(field)?.GetValue(analysis);

    private bool IsVisible(string key)
    {
        if (module == "비신호교차로" && key.Contains("차로수", StringComparison.Ordinal) && InTable(key))
            return Mode == "양방향정지 비신호교차로";
        if (module == "회전교차로" && key[1..].Split('_') is [_, var direction] && SignalTopology.Directions.Contains(direction))
            return IsChecked($"vd{direction}_접근로활성");
        return AnalysisInputOptions.Uses(module, key, Mode, Read);
    }

    private static bool IsCount(string key) => key is "v정류장수" or "v소구간수" or "v신호교차로수" or "v도시가로상_신호교차로수";

    private int Count(string key, int maximum)
    {
        var text = Convert.ToString(Read(key), CultureInfo.CurrentCulture);
        return decimal.TryParse(text, out var count) && count >= 0 && count <= maximum && count == decimal.Truncate(count)
            ? (int)count : 0;
    }

    private bool InTable(string key)
    {
        if (module == "비신호교차로" || module == "회전교차로")
        {
            var name = key[1..].Split('_')[0];
            return SignalTopology.Directions.Contains(name);
        }
        return module == "연결로일반도로접속부" &&
            (key.StartsWith("v교차로1_", StringComparison.Ordinal) || key.StartsWith("v교차로2_", StringComparison.Ordinal));
    }

    private DataGridView NewGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false, RowHeadersVisible = false, MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = SystemColors.Window, BorderStyle = BorderStyle.FixedSingle,
            SelectionMode = DataGridViewSelectionMode.CellSelect,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True },
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders,
        };
        grids.Add(grid);
        grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell or DataGridViewComboBoxCell)
                grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        grid.CellValueChanged += (_, _) =>
        {
            if (!refreshing)
                RefreshInputs();
        };
        grid.CellEnter += (_, args) =>
        {
            if (sketch is null || refreshing || args.RowIndex < 0 || args.ColumnIndex < 0) return;
            var cell = grid[args.ColumnIndex, args.RowIndex];
            selectedInput = cell.Tag is Binding ? cell
                : grid.Rows[args.RowIndex].Cells.Cast<DataGridViewCell>().FirstOrDefault(item => item.Tag is Binding);
            RefreshSketchFocus();
        };
        grid.CellContentClick += (_, args) =>
        {
            if (args.ColumnIndex >= 0 && args.RowIndex >= 0 &&
                grid[args.ColumnIndex, args.RowIndex] is DataGridViewButtonCell { Tag: Binding binding } cell &&
                IsCalendarField(binding.Key))
                ShowDateCalendar(grid, cell);
        };
        return grid;
    }

    private static bool IsCalendarField(string key) => key is "v조사일자" or "v분석일자";

    private void ShowDateCalendar(DataGridView grid, DataGridViewCell cell)
    {
        var popup = datePopup ??= CreateDatePopup();
        var calendar = (MonthCalendar)((ToolStripControlHost)popup.Items[0]).Control;
        var current = Convert.ToString(cell.Value, CultureInfo.CurrentCulture);
        var initial = DateTime.TryParse(current, CultureInfo.CurrentCulture, DateTimeStyles.None, out var date)
            && date.Date >= calendar.MinDate && date.Date <= calendar.MaxDate ? date.Date : DateTime.Today;
        calendar.SetDate(initial);
        dateCell = cell;
        var bounds = grid.GetCellDisplayRectangle(cell.ColumnIndex, cell.RowIndex, true);
        popup.Show(grid, new Point(bounds.Left, bounds.Bottom));
        calendar.Focus();
    }

    private ToolStripDropDown CreateDatePopup()
    {
        var calendar = new MonthCalendar { MaxSelectionCount = 1 };
        var host = new ToolStripControlHost(calendar) { Margin = Padding.Empty, Padding = Padding.Empty };
        var popup = new ToolStripDropDown { Padding = Padding.Empty };
        popup.Items.Add(host);
        popup.Closed += (_, _) => dateCell = null;
        calendar.DateSelected += (_, args) =>
        {
            var cell = dateCell;
            popup.Close();
            if (cell is not null)
                cell.Value = args.Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        };
        return popup;
    }

    private void RefreshSketchFocus()
    {
        if (sketch is null) return;
        var cell = selectedInput;
        var page = cell?.DataGridView?.Parent as TabPage;
        var canDisplay = cell?.Tag is Binding && cell.OwningRow?.Visible == true &&
            cell.OwningColumn?.Visible == true && (page == navigation.SelectedTab || page == tableTabs.SelectedTab);
        sketch.Field = canDisplay ? ((Binding)cell!.Tag!).Key : null;
        sketch.FieldValue = canDisplay ? Convert.ToString(cell!.Value, CultureInfo.CurrentCulture) : null;
        sketch.SelectedRow = canDisplay && page == tableTabs.SelectedTab ? cell!.RowIndex : -1;
        sketch.SelectedApproach = approachTables.FirstOrDefault(pair => pair.Value.Page == tableTabs.SelectedTab).Key;
        sketch.Invalidate();
    }

    private DataGridView NewScalarGrid()
    {
        var grid = NewGrid();
        AddColumn(grid, "항목", 53);
        AddColumn(grid, "입력값", 47, false);
        return grid;
    }

    private static void AddColumn(DataGridView grid, string name, float weight = 100, bool readOnly = true,
        string? key = null)
    {
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = name, FillWeight = weight, ReadOnly = readOnly, SortMode = DataGridViewColumnSortMode.NotSortable,
            MinimumWidth = key is null ? 60 : 88, Tag = key,
            DefaultCellStyle = new DataGridViewCellStyle { WrapMode = readOnly ? DataGridViewTriState.True : DataGridViewTriState.False },
        });
    }

    private DataGridViewCell AddScalar(DataGridView grid, FieldInfo field)
    {
        var row = grid.Rows[grid.Rows.Add(AnalysisInputOptions.Label(field.Name))];
        var cell = SetCell(row, 1, ForField(analysis, field));
        row.Tag = cell.Tag;
        return cell;
    }

    private static Binding ForField(object owner, FieldInfo field) =>
        new(field.Name, field.FieldType == typeof(object) ? typeof(string) : field.FieldType,
            field.GetValue(owner), value => field.SetValue(owner, value));

    private DataGridViewCell SetCell(DataGridViewRow row, int column, Binding binding)
    {
        var value = binding.Value;
        var choices = binding.Type.IsEnum ? Enum.GetNames(binding.Type) : Choices(binding.Key);
        if (IsCalendarField(binding.Key))
        {
            var displayed = Convert.ToString(value, CultureInfo.CurrentCulture);
            value = DateTime.TryParse(displayed, CultureInfo.CurrentCulture, DateTimeStyles.None, out var date)
                ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : displayed;
            row.Cells[column] = new DataGridViewButtonCell { FlatStyle = FlatStyle.Flat };
        }
        else if (binding.Key == "v분석시간대" && value is decimal hour)
        {
            var bands = hour is >= 0 and <= 23 && decimal.Truncate(hour) == hour
                ? TimeBands : [.. TimeBands, new TimeBand(hour, $"저장된 값 ({hour})")];
            row.Cells[column] = new DataGridViewComboBoxCell
            {
                FlatStyle = FlatStyle.Flat, MaxDropDownItems = 12, DataSource = bands,
                DisplayMember = nameof(TimeBand.Label), ValueMember = nameof(TimeBand.StartHour),
            };
        }
        else if (binding.Type == typeof(bool))
            row.Cells[column] = new DataGridViewCheckBoxCell();
        else if (choices.Length > 0)
        {
            var combo = new DataGridViewComboBoxCell { FlatStyle = FlatStyle.Flat };
            combo.Items.AddRange(choices);
            var stored = Convert.ToString(value, CultureInfo.CurrentCulture);
            if (!string.IsNullOrEmpty(stored) && !combo.Items.Contains(stored)) combo.Items.Add(stored);
            row.Cells[column] = combo;
            value = string.IsNullOrEmpty(stored) ? null : stored;
        }
        else if (binding.Type == typeof(string))
        {
            var stored = value is JsonElement json && json.ValueKind == JsonValueKind.String ? json.GetString()
                : value is DateTime date ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : Convert.ToString(value, CultureInfo.CurrentCulture);
            value = DisplayText.WithoutLegacyBrand(stored);
        }
        var cell = row.Cells[column];
        if (binding.Key is "vPHF" or "v2PHF" && binding.Type == typeof(decimal))
        {
            cell.ValueType = binding.Type;
            cell.Style.Format = "F2";
        }
        cell.Value = value;
        cell.Tag = binding;
        return cell;
    }

    private string[] Choices(string key)
    {
        var choices = AnalysisDefaults.Choices(key);
        if (choices.Length > 0) return choices;
        choices = AnalysisInputOptions.ConditionChoices(module, key);
        if (choices.Length > 0) return choices;
        return key switch
        {
            "v주도로선택" => ["SB~NB", "EB~WB"], "v차로형태" => ["1X1", "2X1", "1X2", "2X2"],
            "v버스유형" => ["좌석형 버스", "입석형(도시형) 버스", "입석형(순환) 버스"],
            "v버스베이유무" => ["O", "X"], "v통행로특성" => ["연속류", "단속류"],
            "v일방향본선차로수" => ["2차로", "3차로", "4차로"],
            "v본선일방향차로수" => ["2차로", "3차로", "4차로", "5차로"],
            "v연결로차로수" => ["1차로", "2차로"],
            "v설계속도" when module is "고속도로기본구간" or "고속도로엇갈림구간" => ["80 kph", "100 kph", "120 kph"],
            "v지형선택" or "v지형" or "v2지형" => ["평지", "구릉지", "산지", "특정경사", "복합경사"],
            "v분석유형" => ["유형1", "유형2"],
            _ => [],
        };
    }

    private void RefreshInputs()
    {
        refreshing = true;
        try
        {
            foreach (var (key, cell) in scalars)
            {
                var visible = IsVisible(key);
                if (!visible && cell.OwningRow?.DataGridView?.CurrentCell?.RowIndex == cell.RowIndex)
                    cell.DataGridView!.CurrentCell = null;
                cell.OwningRow!.Visible = visible;
            }
            foreach (var page in sections)
            {
                var show = ((DataGridView)page.Controls[0]).Rows.Cast<DataGridViewRow>().Any(row => row.Visible);
                if (page.Parent == navigation && !show) navigation.TabPages.Remove(page);
                if (page.Parent is null && show)
                    navigation.TabPages.Insert(sections.TakeWhile(item => item != page).Count(item => item.Parent == navigation), page);
            }
            foreach (var table in tables)
            {
                var show = table.IsAvailable();
                var rowCount = show ? table.RowCount() : 0;
                if (table.Page.Parent is not null && !show)
                    tableTabs.TabPages.Remove(table.Page);
                if (show && table.Page.Parent is null)
                {
                    var before = tables.TakeWhile(item => item != table).Count(item => item.Page.Parent is not null);
                    tableTabs.TabPages.Insert(before, table.Page);
                }
                if (!show) continue;
                table.EnsureRows(rowCount);
                if (table.Grid.CurrentCell is { } current &&
                    (current.RowIndex >= rowCount || current.OwningColumn?.Tag is string name && !IsVisible(name)))
                    table.Grid.CurrentCell = null;
                foreach (DataGridViewColumn column in table.Grid.Columns)
                    if (column.Tag is string key) column.Visible = IsVisible(key);
                foreach (DataGridViewRow row in table.Grid.Rows)
                {
                    var available = row.Index < rowCount &&
                        (row.Tag is not Binding binding || IsVisible(binding.Key));
                    if (!available && table.Grid.CurrentCell?.RowIndex == row.Index)
                        table.Grid.CurrentCell = null;
                    row.Visible = available;
                }
            }
            if (tableTabs.Visible != (tableTabs.TabCount > 0) || layout.RowStyles[1].SizeType == SizeType.Percent && tableTabs.TabCount == 0)
            {
                var hasTables = tableTabs.TabCount > 0;
                tableTabs.Visible = hasTables;
                layout.RowStyles[1].SizeType = hasTables ? SizeType.Percent : SizeType.Absolute;
                layout.RowStyles[1].Height = hasTables ? 51 : 0;
            }
            RefreshSketchFocus();
        }
        finally { refreshing = false; }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            datePopup?.Dispose();
            foreach (var page in sections)
                if (page.Parent is null) page.Dispose();
            foreach (var table in tables)
                if (table.Page.Parent is null) table.Page.Dispose();
        }
        base.Dispose(disposing);
    }

    internal IReadOnlyList<Action> PendingChanges()
    {
        foreach (var grid in grids)
            if (!grid.EndEdit()) throw new InvalidDataException("편집 중인 입력값을 확인하세요.");
        RefreshInputs();
        var actions = new List<Action>();
        foreach (var grid in grids)
        {
            if (grid.Parent is TabPage { Parent: null }) continue;
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (!row.Visible) continue;
                foreach (DataGridViewCell cell in row.Cells)
                {
                    if (!cell.OwningColumn!.Visible || cell.Tag is not Binding binding) continue;
                    var parsed = Parse(cell, binding);
                    actions.Add(() => binding.Write(parsed));
                }
            }
        }
        actions.AddRange(finalize);
        return actions;
    }

    private object? Parse(DataGridViewCell cell, Binding binding)
    {
        var raw = cell.Value;
        var text = Convert.ToString(raw, CultureInfo.CurrentCulture) ?? "";
        var label = cell.OwningColumn!.Index == 1 && cell.OwningRow!.Tag is Binding
            ? Convert.ToString(cell.OwningRow.Cells[0].Value) : cell.OwningColumn.HeaderText;
        try
        {
            if (binding.Type == typeof(string))
            {
                if (!AnalysisInputOptions.Metadata.Contains(binding.Key) && !Regex.IsMatch(text, @"\A[\p{L}\p{M}\p{Nd}\s.%(),+/_:~\-]*\z"))
                    throw new FormatException();
                if (binding.Key is "v운행_첫차시간" or "v운행_막차시간" &&
                    !TimeOnly.TryParseExact(text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                    throw new FormatException();
                return DisplayText.WithoutLegacyBrand(text);
            }
            if (binding.Type.IsEnum)
                return Enum.Parse(binding.Type, text, ignoreCase: true);
            var value = Convert.ChangeType(raw, binding.Type, CultureInfo.CurrentCulture);
            if (IsCount(binding.Key))
            {
                var count = Convert.ToDecimal(value, CultureInfo.CurrentCulture);
                var min = binding.Key == "v신호교차로수" ? 0 : 1;
                var maximum = module == "도시및교외간선도로" ? 100 : 30;
                if (count < min || count > maximum || count != decimal.Truncate(count))
                    throw new InvalidDataException($"{label}에 {min}~{maximum} 사이의 정수를 입력하세요.");
            }
            return value;
        }
        catch (Exception error) when (error is FormatException or InvalidCastException or OverflowException or ArgumentException)
        {
            throw new InvalidDataException($"{label}의 입력값을 확인하세요.");
        }
    }

    private RepeatedTable AddTable(string title, DataGridView grid, Func<bool> available, Func<int> count, Action<int> ensure)
    {
        var page = new TabPage(title);
        page.Controls.Add(grid);
        var table = new RepeatedTable(page, grid, available, count, ensure);
        tables.Add(table);
        return table;
    }

    private sealed record Binding(string Key, Type Type, object? Value, Action<object?> Write);
    private sealed record TimeBand(decimal StartHour, string Label);
    private sealed record RepeatedTable(TabPage Page, DataGridView Grid, Func<bool> IsAvailable, Func<int> RowCount, Action<int> EnsureRows);
}
