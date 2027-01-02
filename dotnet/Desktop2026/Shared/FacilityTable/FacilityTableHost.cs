using Khcm.Edition2026;

namespace Khcm.Desktop;

// The table page of a tool window: one table, or two under their own tabs. The tables share one Excel file and one project file.
internal class FacilityTableHost
{
    private readonly FacilityTableView[] views;
    private readonly TabControl? inner;
    private SectionTabs? pages;

    internal ExampleNotice Example { get; } = new();
    internal TabPage Page { get; } = new("← 분석표") { Padding = new Padding(16) };
    // The name of the workbook the rows came from, until the document is saved.
    internal string? ImportedTitle { get; set; }
    internal event Action? Edited;
    internal event Action<string>? Status;
    // Raised when another table of the page is shown. The result panel follows it.
    internal event Action? ActiveChanged;
    // The visible table, unless the detail page is open.
    internal FacilityTableView? Active => pages is null || !pages.OnSheet ? null : views[inner?.SelectedIndex ?? 0];
    internal bool Pending => views.Any(view => view.Pending);
    internal FacilityTableView this[int index] => views[index];
    internal IReadOnlyList<FacilityTableView> Views => views;
    internal void Show(FacilityTableView view) { if (inner is not null) inner.SelectedIndex = Array.IndexOf(views, view); }

    internal FacilityTableHost(params (string Title, FacilityTable Table)[] tables)
    {
        views = tables.Select(item => new FacilityTableView(item.Table)).ToArray();
        foreach (var view in views)
        {
            view.Edited += () => Edited?.Invoke();
            view.Status += message => Status?.Invoke(message);
        }
        if (views.Length == 1) { views[0].Mount(Page); Page.Controls.Add(Example); return; }
        inner = new TabControl { Dock = DockStyle.Fill };
        for (var i = 0; i < views.Length; i++)
        {
            var page = new TabPage(tables[i].Title);
            views[i].Mount(page);
            inner.TabPages.Add(page);
        }
        SectionTableView.PrepareDetailPage(Page);
        inner.SelectedIndexChanged += (_, _) =>
        {
            ActiveChanged?.Invoke();
            // The keys go to the table that was opened. A tab chosen with the arrow keys keeps them.
            if (inner.IsHandleCreated && inner.Visible && (Control.MouseButtons != MouseButtons.None || !inner.Focused))
                inner.BeginInvoke(() => { if (!inner.IsDisposed && inner.Visible) views[Math.Max(0, inner.SelectedIndex)].FocusTable(); });
        };
        Page.Controls.AddRange([inner, Example]);
    }

    protected void RaiseEdited() => Edited?.Invoke();
    protected void Report(string message) => Status?.Invoke(message);

    internal void Attach(SectionTabs tabs) => pages = tabs;

    internal virtual (FacilityTable Table, TableRow[] Rows)[] Contents => views.Select(view => (view.Table, view.Snapshot())).ToArray();

    internal virtual void Load(TableRow[][] rows)
    {
        Example.Set(null);
        for (var i = 0; i < views.Length; i++) views[i].LoadRows(i < rows.Length ? rows[i] : []);
        if (inner is not null) inner.SelectedIndex = Math.Max(0, Array.FindIndex(rows, part => part.Length > 0));
    }

    internal void Clear() => Load([]);
    internal bool IsTable(string file) => FacilityTableProject.IsTable(file, Contents[0].Table);
    internal void Open(string file) => Load(FacilityTableProject.Open(file, Contents.Select(item => item.Table).ToArray()));
    internal void Save(string file)
    {
        FacilityTableProject.Save(file, Contents);
        ImportedTitle = null;
    }

    // The input of the current line for the detail engine, which the exchange file needs.
    internal T Exchange<T>() where T : class
    {
        var view = Active ?? throw new InvalidOperationException();
        var line = view.CurrentLine;
        if (!line.Calculated) throw new InvalidDataException(Missing(view, line));
        return line.Source switch
        {
            T input => input,
            System.Runtime.CompilerServices.ITuple pair when pair[0] is T input => input,
            _ => throw new InvalidDataException("이 줄의 조건은 KHCS 파일에 담을 수 없습니다. 엑셀 분석시트나 분석지로 내보내세요."),
        };
    }

    private static string Missing(FacilityTableView view, TableLine line) =>
        line.Message is { Length: > 0 } message ? message : $"값을 넣어 계산된 {KoreanParticle.Object(view.Table.Unit)} 선택하세요.";

    // The sheet of the detail engine where its figures are those of the table, otherwise a sheet of the table's own figures.
    internal AnalysisSheet Sheet(Func<object, object, AnalysisSheet?>? detailed = null)
    {
        var view = Active ?? throw new InvalidOperationException();
        var line = view.CurrentLine;
        if (!line.Calculated) throw new InvalidDataException(Missing(view, line));
        return view.Table.Detail(line) is { } detail && detailed?.Invoke(detail.Input, detail.Result) is { } sheet
            ? sheet : FacilityTableReport.Build(view.Table, view.Lines, line).Sheet();
    }
}
