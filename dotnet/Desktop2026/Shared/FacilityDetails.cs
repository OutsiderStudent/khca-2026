using System.Globalization;

namespace Khcm.Desktop;

internal sealed class FacilityDetails : TableLayoutPanel
{
    internal sealed record Field(string Label, Func<string> Value, Control? Editor = null);
    private readonly DisclosureHeader header;
    private readonly SummaryLabel summary;
    private readonly MotionToolTip summaryTip = new();
    private readonly Control? contents;
    private readonly Action<bool>? apply;
    private readonly Field[] fields;
    private string[]? defaults;
    private readonly string key;
    private bool showAsMain;
    private readonly bool reportMetadata;
    private MotionClock? heightMotion;
    private int initialHeight, targetHeight;
    private Size naturalMaximum;

    internal FacilityDetails(string tool, string section, Control? contents, Field[] fields, Action<bool>? apply = null,
        string title = "세부 조건")
    {
        this.contents = contents;
        this.apply = apply;
        this.fields = fields;
        reportMetadata = section is "survey" or "route" or "location";
        key = $"facility.details.{tool}.{section}";
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ColumnCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header = new DisclosureHeader { Text = title, AccessibleName = title, Dock = DockStyle.Top, Height = 31 };
        summary = new SummaryLabel { AutoSize = false, Height = header.Font.Height + 2, AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
        header.Summary = summary;
        header.Controls.Add(summary);
        Disposed += (_, _) => summaryTip.Dispose();
        Controls.Add(header);
        if (contents is not null)
        {
            contents.Dock = DockStyle.Top;
            RowCount = 2;
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(contents, 0, 1);
            naturalMaximum = contents.MaximumSize;
            contents.Enter += (_, _) => FinishHeight();
            Disposed += (_, _) => heightMotion?.Dispose();
        }
        header.Click += (_, _) => Toggle();
        summary.MouseLeave += (_, _) => summaryTip.Hide(summary);
        header.MouseLeave += (_, _) => { if (!summary.ClientRectangle.Contains(summary.PointToClient(Cursor.Position))) summaryTip.Hide(summary); };
        summary.Click += (_, _) => { header.Focus(); Toggle(); };
        SetExpanded(AppSettings.Get(key) == "1");
        UpdateSummary();
    }

    internal bool Expanded => header.Expanded;
    internal string SectionName => header.Text;
    internal bool CanToggle => header.Visible;
    internal void Expand() => SetExpanded(true);

    internal void SetTitle(string title)
    {
        header.Text = header.AccessibleName = title;
        header.PerformLayout();
    }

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
        var changed = Expanded != expanded;
        header.Expanded = expanded;
        if (contents is not null)
        {
            if (changed && !showAsMain && header.ContainsFocus && MotionClock.Allowed && IsHandleCreated)
            {
                initialHeight = contents.Visible ? contents.Height : 0;
                contents.MaximumSize = naturalMaximum;
                contents.Visible = true;
                targetHeight = expanded ? contents.GetPreferredSize(new Size(ClientSize.Width, 0)).Height : 0;
                heightMotion ??= new MotionClock(ApplyHeight, animateTabs: true, owner: this);
                heightMotion.Start(MotionClock.Normal);
                ApplyHeight();
            }
            else FinishHeight();
        }
        apply?.Invoke(expanded);
    }

    private void ApplyHeight()
    {
        if (contents is null || heightMotion is null) return;
        var progress = heightMotion.At(MotionClock.Normal, 0, MotionClock.InOut);
        if (progress >= 1 || !Visible)
        {
            FinishHeight();
            return;
        }
        var height = Math.Max(1, (int)Math.Round(initialHeight + (targetHeight - initialHeight) * progress));
        if (contents.MaximumSize.Height == height && RowStyles[1].SizeType == SizeType.Absolute) return;
        SuspendLayout();
        contents.MaximumSize = new Size(naturalMaximum.Width, height);
        RowStyles[1].SizeType = SizeType.Absolute;
        RowStyles[1].Height = height + contents.Margin.Vertical;
        ResumeLayout();
    }

    private void FinishHeight()
    {
        if (contents is null) return;
        heightMotion?.Dispose();
        heightMotion = null;
        contents.Visible = Expanded || showAsMain;
        contents.MaximumSize = naturalMaximum;
        RowStyles[1].SizeType = SizeType.AutoSize;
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
        var selected = changed.Length > 0 ? changed : Enumerable.Range(0, fields.Length).ToArray();
        var items = selected.Where(index => values[index].Length != 0).Select(index =>
            ShortValue(fields[index].Editor?.AccessibleName ?? fields[index].Label, values[index])).ToList();
        var median = Array.FindIndex(fields, field => field.Label.StartsWith("중앙분리대측 여유", StringComparison.Ordinal));
        var shoulder = Array.FindIndex(fields, field => field.Label.StartsWith("길어깨측 여유", StringComparison.Ordinal));
        if (median >= 0 && shoulder >= 0 && (selected.Contains(median) || selected.Contains(shoulder)))
        {
            items.Remove(ShortValue(fields[median].Label, values[median]));
            items.Remove(ShortValue(fields[shoulder].Label, values[shoulder]));
            var position = items.FindIndex(item => item.StartsWith("차로폭", StringComparison.Ordinal));
            items.Insert(position + 1, $"측방 {values[median]}/{values[shoulder]}");
        }
        if (reportMetadata)
        {
            var entered = values.Count(value => value.Length > 0 && value != "선택 안 함");
            summary.Text = entered == 0 ? "입력 없음" : $"입력 {entered}개";
        }
        else
        {
            var description = items.Count == 0 ? "입력 없음" : string.Join(" · ", items);
            summary.Text = changed.Length == 0 ? description : $"변경 {changed.Length} · {description}";
            summary.SetChangeCount(changed.Length);
        }
        summary.ForeColor = DesktopTheme.CustomColors && changed.Length > 0 && !reportMetadata
            ? DesktopTheme.AccentText : SystemColors.WindowText;
        header.AccessibleName = $"{header.Text} · {summary.Text}";
        summaryTip.SetToolTip(summary, reportMetadata && items.Count > 0 ? string.Join(" · ", items) : summary.Text);
        header.PerformLayout();
    }

    private static string ShortValue(string label, string value)
    {
        var caption = label.Split(" (", 2, StringSplitOptions.None)[0];
        var shortName = caption switch
        {
            "오르막 종단경사" or "공통 경사도" or "경사도" or "종단 경사도" => "경사",
            "경사구간 길이" or "공통 경사구간 길이" => "경사 길이",
            "측방여유폭" or "길어깨측 여유" => "측방",
            "중앙분리대측 여유" => "중앙측 여유",
            "상류 포화교통류율" => "상류 포화류율",
            "하류 포화교통류율" => "하류 포화류율",
            "차량 간 평균거리" => "차량 간 거리",
            "출입문 개폐시간" => "개폐시간",
            "버스 대기 비율" => "대기 비율",
            "KHCS 지형 분류" => "지형",
            "차감 폭" or "총 방해폭원" => "방해폭",
            _ => caption,
        };
        var unit = label.Contains("(%)", StringComparison.Ordinal) ? "%" :
            label.Contains("(시간)", StringComparison.Ordinal) ? "시간" :
            label.Contains("(초)", StringComparison.Ordinal) ? "초" : "";
        return $"{shortName} {value}{unit}";
    }

    private IEnumerable<int> ChangedIndices(string[] values) => defaults is null ? [] :
        Enumerable.Range(0, values.Length).Where(index => values[index] != defaults[index]);

    private sealed class SummaryLabel : Label
    {
        private MotionClock? pulse;
        private int changes;

        internal void SetChangeCount(int count)
        {
            if (changes == count) return;
            changes = count;
            if (count == 0 || !Visible || !MotionClock.Allowed) return;
            pulse ??= new MotionClock(Invalidate, animateTabs: true, owner: this);
            pulse.Start(MotionClock.Short);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var progress = pulse?.At(MotionClock.Short, 0, MotionClock.InOut) ?? 1;
            if (changes == 0 || progress is <= 0 or >= 1)
            {
                base.OnPaint(e);
                return;
            }

            const string prefix = "변경 ";
            const TextFormatFlags common = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            var count = changes.ToString(CultureInfo.CurrentCulture);
            var prefixWidth = TextRenderer.MeasureText(e.Graphics, prefix, Font, Size.Empty, common).Width;
            var countWidth = TextRenderer.MeasureText(e.Graphics, count, Font, Size.Empty, common).Width + 2;
            if (Width <= prefixWidth + countWidth || !Text.StartsWith(prefix + count, StringComparison.Ordinal))
            {
                base.OnPaint(e);
                return;
            }

            using var enlarged = new Font(Font.FontFamily, Font.SizeInPoints * (1 + .15f * (float)Math.Sin(Math.PI * progress)),
                Font.Style, GraphicsUnit.Point);
            TextRenderer.DrawText(e.Graphics, prefix, Font, new Rectangle(0, 0, prefixWidth, Height), ForeColor, common);
            TextRenderer.DrawText(e.Graphics, count, enlarged, new Rectangle(prefixWidth, 0, countWidth, Height),
                ForeColor, common | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(e.Graphics, Text[(prefix.Length + count.Length)..], Font,
                Rectangle.FromLTRB(prefixWidth + countWidth, 0, Width, Height), ForeColor, common | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) pulse?.Dispose();
            base.Dispose(disposing);
        }
    }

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
        var changes = new List<IReadOnlyList<SheetCell>>();
        foreach (var section in DesktopTheme.Descendants(form).OfType<FacilityDetails>())
        {
            var values = section.fields.Select(field => field.Value()).ToArray();
            changes.AddRange(section.ChangedIndices(values).Select(index =>
                (IReadOnlyList<SheetCell>)[$"{section.fields[index].Label} *", Shown(values[index]), Shown(section.defaults![index])]));
        }
        if (changes.Count == 0) return sheet;
        const string title = "세부 조건 변경";
        const string footnote = "* 기본값에서 변경";
        var sections = new SheetBlock[] { new SheetHeading(title, 1) { KeepSectionTogether = true },
            new SheetTable([["항목", "값", "기본값"], .. changes], 1), new SheetNote(footnote) };
        var updated = sheet with { Blocks = [.. sheet.Blocks, .. sections] };
        if (!sheet.FieldWorksheet || sheet.Worksheet is not { } worksheet) return updated;

        // The authored workbook grid drives both exports and therefore also needs the
        // supplemental rows. Project-only exports without modified defaults stay unchanged.
        var columns = sheet.Columns;
        var valueSpan = Math.Max(1, columns / 4);
        var labelSpan = Math.Max(1, columns - 2 * valueSpan);
        SheetCell Heading(string value, int span) => new(value, span, Header: true) { FieldStyle = FieldSheetStyle.TableHeader };
        List<IReadOnlyList<SheetCell>> printRows =
        [
            [],
            [new(title, columns, Header: true) { FieldStyle = FieldSheetStyle.Band }],
            [Heading("항목", labelSpan), Heading("값", valueSpan), Heading("기본값", valueSpan)],
        ];
        printRows.AddRange(changes.Select(row => (IReadOnlyList<SheetCell>)
        [
            row[0] with { ColumnSpan = labelSpan, FieldStyle = FieldSheetStyle.TableRowTitle },
            row[1] with { ColumnSpan = valueSpan, FieldStyle = FieldSheetStyle.TableText },
            row[2] with { ColumnSpan = valueSpan, FieldStyle = FieldSheetStyle.TableText },
        ]));
        printRows.Add([new(footnote, columns) { FieldStyle = FieldSheetStyle.Note }]);
        return updated with { Worksheet = new SheetTable([.. worksheet.Rows, .. printRows], worksheet.HeaderRows) };

        static string Shown(string value) => value.Length == 0 ? "—" : value;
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
