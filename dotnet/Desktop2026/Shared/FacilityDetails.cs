using System.Globalization;

namespace Khcm.Desktop;

internal sealed class FacilityDetails : TableLayoutPanel
{
    internal sealed record Field(string Label, Func<string> Value, Control? Editor = null);
    private readonly DisclosureHeader header;
    private readonly Label summary;
    private readonly ToolTip summaryTip = new();
    private readonly Control? contents;
    private readonly Action<bool>? apply;
    private readonly Field[] fields;
    private string[]? defaults;
    private readonly string key;
    private bool showAsMain;

    internal FacilityDetails(string tool, string section, Control? contents, Field[] fields, Action<bool>? apply = null,
        string title = "세부 조건")
    {
        this.contents = contents;
        this.apply = apply;
        this.fields = fields;
        key = $"facility.details.{tool}.{section}";
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ColumnCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header = new DisclosureHeader { Text = title, AccessibleName = title, Dock = DockStyle.Top, Height = 31 };
        summary = new Label { AutoSize = false, Height = header.Font.Height + 2, AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        header.Summary = summary;
        header.Controls.Add(summary);
        Disposed += (_, _) => summaryTip.Dispose();
        Controls.Add(header);
        if (contents is not null)
        {
            contents.Dock = DockStyle.Top;
            Controls.Add(contents);
        }
        header.Click += (_, _) => Toggle();
        summary.Click += (_, _) => { header.Focus(); Toggle(); };
        SetExpanded(AppSettings.Get(key) == "1");
        UpdateSummary();
    }

    internal bool Expanded => header.Expanded;
    internal string SectionName => header.Text;
    internal bool CanToggle => header.Visible;
    internal void Expand() => SetExpanded(true);

    internal void ShowAsMain(bool show)
    {
        if (showAsMain == show) return;
        showAsMain = show;
        header.Visible = !show;
        SetExpanded(Expanded);
    }

    private void Toggle()
    {
        SetExpanded(!Expanded);
        AppSettings.Set(key, Expanded ? "1" : "0");
    }

    internal void SetExpanded(bool expanded)
    {
        header.Expanded = expanded;
        if (contents is not null) contents.Visible = expanded || showAsMain;
        apply?.Invoke(expanded);
    }

    internal static Field Inspect(Control editor) => new(editor.AccessibleName ?? editor.Name, () => editor switch
    {
        NumericUpDown number => number.Value.ToString("G29", CultureInfo.CurrentCulture),
        CheckBox check => check.Checked ? "예" : "아니오",
        _ => editor.Text.Trim(),
    }, editor);

    internal static void AfterLoad(Control form, bool openFile)
    {
        foreach (var section in DesktopTheme.Descendants(form).OfType<FacilityDetails>())
        {
            var values = section.fields.Select(field => field.Value()).ToArray();
            section.defaults ??= values;
            section.SetExpanded(section.Expanded);
            if (openFile && !values.SequenceEqual(section.defaults)) section.Expand();
            section.UpdateSummary();
        }
    }

    internal static Field InspectColumn(DataGridView grid, int column, Func<object?, bool> isDefault) =>
        new(grid.Columns[column].HeaderText, () =>
        {
            var values = grid.Rows.Cast<DataGridViewRow>()
                .Where(row => !row.IsNewRow && !isDefault(row.Cells[column].Value))
                .Select(row => $"{row.Index + 1}번 {row.Cells[column].Value}").ToArray();
            return values.Length == 0 ? "" : string.Join(", ", values);
        });

    internal static void ShowColumns(DataGridView grid, bool expanded, params int[] columns)
    {
        if (!expanded && grid.CurrentCell is { } cell && columns.Contains(cell.ColumnIndex))
            grid.CurrentCell = null;
        foreach (var column in columns) grid.Columns[column].Visible = expanded;
    }

    internal void Observe(Control field)
    {
        field.TextChanged += (_, _) => UpdateSummary();
        if (field is NumericUpDown number) number.ValueChanged += (_, _) => UpdateSummary();
        if (field is ComboBox combo) combo.SelectedIndexChanged += (_, _) => UpdateSummary();
        if (field is CheckBox check) check.CheckedChanged += (_, _) => UpdateSummary();
    }

    internal void UpdateSummary()
    {
        var values = fields.Select(field => field.Value()).ToArray();
        var changed = ChangedIndices(values).ToArray();
        var shown = (changed.Length > 0 ? changed : Enumerable.Range(0, fields.Length))
            .Select(index => $"{fields[index].Label} {(values[index].Length == 0 ? "—" : values[index])}");
        var description = string.Join(" · ", shown);
        summary.Text = changed.Length == 0 ? description : $"변경 {changed.Length} · {description}";
        summary.ForeColor = DesktopTheme.CustomColors && changed.Length > 0 ? DesktopTheme.AccentText : SystemColors.WindowText;
        header.AccessibleName = description.Length == 0 ? header.Text : $"{header.Text} · {summary.Text}";
        summaryTip.SetToolTip(summary, summary.Text);
        header.PerformLayout();
    }

    private IEnumerable<int> ChangedIndices(string[] values) => defaults is null ? [] :
        Enumerable.Range(0, values.Length).Where(index => values[index] != defaults[index]);

    internal static void RevealForError(Control form, string message)
    {
        var matches = DesktopTheme.Descendants(form).OfType<FacilityDetails>()
            .SelectMany(section => section.fields.Select(field => (Section: section, field.Editor)))
            .Where(item => item.Editor?.AccessibleName is { } name &&
                message.Contains(name.Split(" (", 2, StringSplitOptions.None)[0], StringComparison.Ordinal))
            .ToArray();
        if (matches.Length != 1 || matches[0] is not (var section, { Enabled: true } editor)) return;
        var pages = new Stack<TabPage>();
        for (var parent = editor.Parent; parent is not null; parent = parent.Parent)
            if (parent is TabPage page) pages.Push(page);
        foreach (var page in pages)
            if (page.Parent is TabControl tabs && page.Enabled) tabs.SelectedTab = page;
        section.Expand();
        editor.Focus();
    }

    internal static AnalysisSheet ReportChanges(Control form, AnalysisSheet sheet)
    {
        var changes = new List<(string Label, string Value)>();
        foreach (var section in DesktopTheme.Descendants(form).OfType<FacilityDetails>())
        {
            var values = section.fields.Select(field => field.Value()).ToArray();
            changes.AddRange(section.ChangedIndices(values).Select(index =>
                ($"{section.fields[index].Label} *", values[index].Length == 0 ? "—" : values[index])));
        }
        if (changes.Count == 0) return sheet;
        return sheet with { Blocks = [.. sheet.Blocks, new SheetHeading("세부 조건 변경", 1),
            new SheetFields(changes), new SheetNote("* 기본값에서 변경")] };
    }

    internal static FacilityDetails Fields(string tool, string section, TableLayoutPanel source, params Control[] editors)
    {
        var advanced = FacilityInputLayout.FormRows();
        foreach (var editor in editors)
        {
            var row = source.GetRow(editor);
            var label = (Label)source.GetControlFromPosition(0, row)!;
            source.Controls.Remove(label);
            source.Controls.Remove(editor);
            advanced.Controls.Add(label, 0, advanced.Controls.Count / 2);
            advanced.Controls.Add(editor, 1, (advanced.Controls.Count - 1) / 2);
        }
        var result = new FacilityDetails(tool, section, advanced, editors.Select(Inspect).ToArray());
        foreach (var editor in editors) result.Observe(editor);
        return result;
    }

    internal static FacilityDetails InCard(string tool, string section, params Control[] editors)
    {
        var source = (TableLayoutPanel)editors[0].Parent!;
        var card = source.Parent!;
        var details = Fields(tool, section, source, editors);
        card.Controls.Add(details);
        details.BringToFront();
        return details;
    }
}
