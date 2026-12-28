using Khcm.Edition2026;

namespace Khcm.Desktop;

// Puts sections that are already analysed in the order of travel and shows the level of the route while it is built.
internal sealed class CorridorBuildDialog : ThemedDialog
{
    private readonly List<CorridorSource> sources = [];
    private readonly HashSet<string> read = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> taken;
    private readonly List<TableRow> chosen = [];
    private readonly CorridorTable table = new();
    private readonly TextBox name = new() { MaxLength = 60, AccessibleName = "만들 노선" };
    private readonly ComboBox way = new() { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "방향" };
    private readonly BufferedInputGrid found = Grid("분석한 구간"), route = Grid("노선 순서");
    private readonly RoundedButton add = DialogButton("노선에 추가", DialogResult.None), all = DialogButton("모두 추가", DialogResult.None), browse = DialogButton("파일 불러오기", DialogResult.None);
    private readonly RoundedButton up = DialogButton("위로", DialogResult.None), down = DialogButton("아래로", DialogResult.None), remove = DialogButton("빼기", DialogResult.None);
    private readonly RoundedButton accept = DialogButton("노선 만들기", DialogResult.None, main: true), cancel = DialogButton("취소", DialogResult.Cancel);
    private readonly Label message = Line(""), verdict = Line("");
    private readonly CancellationTokenSource closing = new();
    private bool filling, reading;
    private readonly string suggested;

    internal TableRow[] Rows { get; private set; } = [];
    internal string RouteName => name.Text.Trim() is { Length: > 0 } road ? $"{road} {way.Text}" : "";
    // Routes are told apart by the road and the direction, not by the text on the screen.
    private bool Taken => taken.Contains(CorridorTable.RouteKey(name.Text, way.Text));

    internal CorridorBuildDialog(CorridorSource[] opened, HashSet<string> taken, string suggested) : base("분석한 구간으로 노선 만들기")
    {
        this.taken = taken;
        this.suggested = suggested;
        ShowClose = true;
        name.Text = suggested;
        Body.AutoSize = false;
        Body.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Body.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        Body.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        Body.Controls.Add(Line("따로 분석한 구간을 한 방향의 주행 순서로 이어 붙여 노선 전체의 서비스수준을 구합니다."), 0, 0);
        way.Items.AddRange([CorridorTable.Downward, CorridorTable.Upward]);
        way.SelectedIndex = 0;
        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        fields.Controls.Add(new ReferenceField("만들 노선", name, 0), 0, 0);
        fields.Controls.Add(new ReferenceField("방향", way, 1), 1, 0);
        Body.Controls.Add(fields, 0, 1);

        Column(found, "유형", 70); Column(found, "분석한 구간", 130); Column(found, "LOS", 36); Column(found, "가져온 곳", 74);
        Column(route, "순서", 38); Column(route, "유형", 66); Column(route, "소구간", 100); Column(route, "길이 (m)", 62, false);
        Column(route, "본선 (대/시)", 80); Column(route, "LOS", 40);
        var lists = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Margin = Padding.Empty };
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        lists.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lists.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        lists.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        found.Margin = new Padding(0, 4, 8, 4);
        route.Margin = new Padding(8, 4, 0, 4);
        lists.Controls.Add(Head("1. 분석한 구간을 고르거나 파일을 끌어 놓으세요", 0), 0, 0);
        lists.Controls.Add(Head("2. 주행 순서를 맞추세요 (위가 상류)", 8), 1, 0);
        lists.Controls.Add(found, 0, 1);
        lists.Controls.Add(route, 1, 1);
        lists.Controls.Add(Row(0, add, all, browse), 0, 2);
        lists.Controls.Add(Row(8, up, down, remove), 1, 2);
        Body.Controls.Add(lists, 0, 2);
        Body.Controls.Add(verdict, 0, 3);
        Body.Controls.Add(message, 0, 4);
        Buttons.Controls.AddRange([accept, cancel]);
        CancelButton = cancel;

        List(opened);
        browse.Click += async (_, _) => await Browse();
        AllowDrop = true;
        DragEnter += (_, e) => e.Effect = !reading && CorridorSource.Accepts(Dropped(e.Data)) ? DragDropEffects.Copy : DragDropEffects.None;
        DragDrop += async (_, e) => await ReadFiles(Dropped(e.Data));
        FormClosed += (_, _) => closing.Cancel();
        add.Click += (_, _) => { if (found.CurrentRow is { } row) Append(sources[row.Index]); };
        all.Click += (_, _) => Append(sources.ToArray());
        found.CurrentCellChanged += (_, _) => { if (!filling && found.CurrentRow is { } row && row.Index < sources.Count && sources[row.Index].Problem.Length > 0) Say(Refusal(sources[row.Index]), true); };
        found.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Append(sources[e.RowIndex]); };
        found.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || found.CurrentRow is not { } row) return;
            e.Handled = true;
            Append(sources[row.Index]);
        };
        up.Click += (_, _) => Shift(-1);
        down.Click += (_, _) => Shift(1);
        remove.Click += (_, _) => Remove();
        route.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) { e.Handled = true; Remove(); } };
        route.SelectionChanged += (_, _) => { if (!filling) Enable(); };
        route.CellValidating += (_, e) =>
        {
            if (filling || e.ColumnIndex != 3 || !route.IsCurrentCellDirty) return;
            e.Cancel = !Accepts($"{e.FormattedValue}");
        };
        route.CellEndEdit += (_, e) => EndLength(e.RowIndex);
        name.TextChanged += (_, _) => Update(Current);
        way.SelectedIndexChanged += (_, _) => Update(Current);
        accept.Click += (_, _) => Finish();
        Update(-1);
        ActiveControl = sources.Count > 0 ? found : browse;
    }

    private static Label Line(string text) => new() { Text = text, AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoEllipsis = true };
    private static Label Head(string text, int left)
    {
        var label = new Label { Text = text, AutoSize = true, Margin = new Padding(left, 12, 0, 4), UseMnemonic = false };
        TablePaint.SetBold(label, 14);
        return label;
    }

    private static FlowLayoutPanel Row(int left, params Control[] buttons)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(left, 4, 0, 4) };
        foreach (var button in buttons) button.Margin = new Padding(0, 0, 8, 0);
        row.Controls.AddRange(buttons);
        return row;
    }

    private static BufferedInputGrid Grid(string name) => new()
    {
        Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false,
        MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AccessibleName = name,
    };

    private static void Column(DataGridView grid, string title, int weight, bool fixedText = true) =>
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, FillWeight = weight, ReadOnly = fixedText, SortMode = DataGridViewColumnSortMode.NotSortable });

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        foreach (var row in new[] { 0, 3, 4 }) Body.RowStyles[row].Height = DesktopTheme.Px(this, 32);
        var screen = Screen.FromControl(Owner ?? this).WorkingArea.Size;
        var margin = DesktopTheme.Px(this, 32);
        ClientSize = new Size(Math.Min(DesktopTheme.Px(this, 980), screen.Width - margin), Math.Min(DesktopTheme.Px(this, 660), screen.Height - margin));
    }

    private void List(IReadOnlyCollection<CorridorSource> added)
    {
        var rows = new List<DataGridViewRow>();
        foreach (var source in added)
        {
            sources.Add(source);
            var row = new DataGridViewRow();
            row.CreateCells(found, source.Kind, source.Name, source.Los, source.Problem.Length > 0 ? "넣을 수 없음" : source.From);
            if (source.Problem.Length > 0)
            {
                foreach (DataGridViewCell cell in row.Cells) cell.ToolTipText = source.Problem;
                if (DesktopTheme.CustomColors) row.DefaultCellStyle.ForeColor = DesktopTheme.Muted;
            }
            rows.Add(row);
        }
        filling = true;
        found.Rows.AddRange(rows.ToArray());
        filling = false;
        Enable();
    }

    private static string[] Dropped(IDataObject? data) => data?.GetData(DataFormats.FileDrop) as string[] ?? [];
    private static string Refusal(CorridorSource source) => $"{source.Name}: {source.Problem}.";

    private async Task Browse()
    {
        using var dialog = new OpenFileDialog { Filter = "분석 파일|*.khca26;*.khcs", Multiselect = true };
        if (dialog.ShowDialog(this) == DialogResult.OK) await ReadFiles(dialog.FileNames);
    }

    // Dropped files go to the list of analysed sections. The user still chooses the order of the route.
    // The list changes once, when every file is read.
    internal async Task ReadFiles(string[] paths)
    {
        if (reading || paths.Length == 0) return;
        reading = true;
        Enable();
        Say("파일을 읽는 중입니다.");
        var progress = new Progress<(int Done, int All)>(at => { if (reading && !IsDisposed) Say($"파일을 읽는 중입니다. {at.Done + 1}/{at.All}"); });
        CorridorSource.Reading result;
        try { result = await Task.Run(() => CorridorSource.ReadAll(paths, read, progress, closing.Token), closing.Token); }
        catch (OperationCanceledException) { return; }
        finally { reading = false; }
        if (IsDisposed) return;
        var first = sources.Count;
        read.UnionWith(result.Files);
        List(result.Found);
        Enable();
        Judge(table.Analyze(Rows));
        if (sources.Count > first) found.CurrentCell = found[0, first];
        var refused = result.Found.Where(source => source.Problem.Length > 0).Select(source => Refusal(source).TrimEnd('.')).ToArray();
        string[] problems = [.. result.Problems, .. refused];
        var count = result.Found.Length - refused.Length;
        var text = count > 0 ? $"구간 {count}개를 목록에 넣었습니다. " : "";
        if (result.Again > 0) text += $"이미 불러온 파일 {result.Again}개는 건너뛰었습니다. ";
        if (problems.Length > 0) text += problems[0] + (problems.Length > 1 ? $" 외 {problems.Length - 1}개" : "") + ".";
        if (text.Length > 0) Say(text.Trim(), problems.Length > 0);
    }

    private int Current => route.CurrentRow?.Index ?? -1;

    private void Append(params CorridorSource[] added)
    {
        var refused = added.Where(source => source.Problem.Length > 0).ToArray();
        var rows = added.SelectMany(source => source.Rows).ToArray();
        if (chosen.Count + rows.Length > table.Limit) { Say($"소구간은 {table.Limit}개까지입니다. 넣지 않았습니다.", true); return; }
        if (rows.Length > 0)
        {
            // The new sections come after the selected one.
            var at = Current < 0 ? chosen.Count : Current + 1;
            // The road of the first sections names the route until the user does.
            if (chosen.Count == 0 && name.Text == suggested && added.FirstOrDefault(source => source.Problem.Length == 0 && source.Road.Length > 0) is { } known &&
                !taken.Contains(CorridorTable.RouteKey(known.Road, way.Text))) name.Text = known.Road;
            chosen.InsertRange(at, rows.Select(row => new TableRow(row)));
            Update(at + rows.Length - 1);
        }
        if (refused.Length > 0) Say((refused.Length > 1 ? $"{refused.Length}개를 넣지 못했습니다. " : "") + Refusal(refused[0]), true);
    }

    private void Shift(int step)
    {
        var from = Current;
        if (from < 0 || from + step < 0 || from + step >= chosen.Count) return;
        (chosen[from], chosen[from + step]) = (chosen[from + step], chosen[from]);
        Update(from + step);
    }

    private void Remove()
    {
        if (Current is not (>= 0 and var at)) return;
        chosen.RemoveAt(at);
        Update(Math.Min(at, chosen.Count - 1));
    }

    private bool Accepts(string length)
    {
        if (table.Column("length").Normalize(length, out _)) return true;
        Say("길이는 1~100,000m로 넣으세요.", true);
        return false;
    }

    private void EndLength(int row)
    {
        if (filling || row < 0 || row >= chosen.Count || !table.Column("length").Normalize($"{route[3, row].Value}", out var value)) return;
        if (value.Length == 0) chosen[row].Remove("length"); else chosen[row]["length"] = value;
        // The grid is still leaving its editor.
        BeginInvoke(() => { if (!IsDisposed) Update(Current); });
    }

    private void Update(int select)
    {
        Rows = chosen.Select(row => new TableRow(row)).ToArray();
        foreach (var row in Rows) row.Remove("route");
        if (Rows.Length > 0 && RouteName.Length > 0) (Rows[0]["route"], Rows[0]["direction"]) = (name.Text.Trim(), way.Text);
        Rows = CorridorTable.Continue([], Rows);
        var lines = table.Analyze(Rows);
        filling = true;
        route.Rows.Clear();
        for (var i = 0; i < lines.Length; i++)
        {
            string Shown(string key) => lines[i].Unused.Contains(key) ? "" : table.Column(key).Display(lines[i].T(key));
            route.Rows.Add(i + 1, lines[i].T("type"), lines[i].T("name"), Shown("length"), Shown("main"), lines[i].Results.GetValueOrDefault("los") ?? "");
            if (lines[i].Needed.Contains("length") && DesktopTheme.CustomColors) route[3, i].Style.BackColor = TablePaint.MissingFill;
        }
        if (select >= 0 && select < route.Rows.Count) route.CurrentCell = route[3, select];
        filling = false;
        Enable();
        Judge(lines);
    }

    private void Enable()
    {
        add.Enabled = all.Enabled = !reading && sources.Count > 0;
        browse.Enabled = !reading;
        accept.Enabled = !reading && chosen.Count > 0 && RouteName.Length > 0 && !Taken;
        up.Enabled = Current > 0;
        down.Enabled = Current >= 0 && Current < chosen.Count - 1;
        remove.Enabled = Current >= 0;
    }

    private void Judge(TableLine[] lines)
    {
        verdict.ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText;
        if (lines.Length == 0)
        {
            verdict.Text = "";
            Say(sources.Count > 0 ? "맨 상류 구간부터 고르고 '노선에 추가'를 누르세요."
                : "폴더에서 기본구간·연결로 접속부·엇갈림구간 분석 파일을 이 창으로 끌어 놓으세요. 여러 파일이나 폴더도 됩니다.");
            return;
        }
        var held = Array.FindIndex(lines, line => !line.Calculated);
        var worst = lines.Where(line => line.Calculated).Select(line => line.Results["los"]).Max();
        verdict.Text = held >= 0 ? $"노선 서비스수준 보류 · {held + 1}번 {lines[held].Error}"
            : $"노선 서비스수준 {worst} · 가장 낮은 소구간 {Array.FindIndex(lines, line => line.Results["los"] == worst) + 1}번 · 길이 {lines.Where(line => line.T("type") != CorridorTable.Side).Sum(line => line.N("length")) / 1000:0.00#}km";
        if (RouteName.Length == 0) { Say("만들 노선의 이름을 넣으세요.", true); return; }
        if (Taken) { Say("표에 같은 이름의 노선이 있습니다. 이름이나 방향을 바꾸세요.", true); return; }
        var broken = Array.FindIndex(lines, line => line.Note.Contains("앞 소구간에서 나오는", StringComparison.Ordinal));
        if (broken >= 0)
        {
            var flow = System.Text.RegularExpressions.Regex.Match(lines[broken].Note, @"앞 소구간에서 나오는 ([\d,.]+)대/시").Groups[1].Value;
            Say($"{broken + 1}번의 본선 교통량 {table.Column("main").Display(lines[broken].T("main"))}대/시가 앞 소구간에서 나오는 {flow}대/시와 다릅니다. 순서를 확인하세요.", true);
        }
        else if (held >= 0) Say("빠진 값은 여기서 길이를 넣거나, 노선을 만든 뒤 표에서 넣을 수 있습니다.");
        else Say("교통량이 앞뒤로 이어집니다. 원래 분석은 바뀌지 않습니다.");
    }

    private void Say(string text, bool problem = false)
    {
        message.Text = text;
        message.ForeColor = !DesktopTheme.CustomColors ? SystemColors.WindowText : problem ? Color.Firebrick : DesktopTheme.Muted;
    }

    private void Finish()
    {
        // Ending the edit does not check the value. A refused length stays in its cell with the reason below.
        if (route.IsCurrentCellInEditMode && route.IsCurrentCellDirty && !Accepts($"{route.CurrentCell?.EditedFormattedValue}") || !route.EndEdit()) return;
        Update(Current);
        if (!accept.Enabled) return;
        DialogResult = DialogResult.OK;
        Close();
    }
}
