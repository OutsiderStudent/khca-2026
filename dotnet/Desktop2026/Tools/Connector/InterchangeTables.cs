using Khcm.Edition2026;

namespace Khcm.Desktop;

// The table of the connector tool. It shows one interchange at a time. A file and the Excel form hold all of them in one list.
internal sealed class InterchangeTables : FacilityTableHost
{
    private sealed class Interchange
    {
        internal string Name = "", Region = "", Speed = "";
        internal TableRow[] Rows = [];
    }

    private static readonly string[] SharedKeys = ["ic", "region", "speed"];
    private readonly TableRow shared;
    private readonly ConnectorTable whole = new();
    private readonly List<Interchange> interchanges = [new() { Name = "IC 1" }];
    private readonly InterchangeBar bar;
    private int current;
    private bool showing;

    internal InterchangeTables() : this(new TableRow()) { }

    private InterchangeTables(TableRow shared) : base(("연결로 접속부", new ConnectorTable(shared)))
    {
        this.shared = shared;
        bar = new InterchangeBar(whole.Column("region").Choices);
        this[0].StartWith(4);
        this[0].AddDrawing(new InterchangeDrawing(this[0]));
        this[0].CommandBar.Lead(bar);
        this[0].Edited += TakeShared;
        bar.Selected += index => Show(index, keep: true);
        bar.AddRequested += AddInterchange;
        bar.RemoveRequested += Remove;
        bar.Renamed += (index, name) => { interchanges[index].Name = name; Share(); };
        bar.RegionChosen += region => { interchanges[current].Region = region; Share(); };
        bar.SpeedTyped += TypeSpeed;
        Share(edited: false);
    }

    // An untouched document has no name of its own.
    private bool Untouched => interchanges.Count == 1 && interchanges[0] is { Name: "IC 1", Region: "", Speed: "" } &&
        Enumerable.Range(0, this[0].RowCount).All(row => this[0].RowAt(row).Count == 0);
    internal string Title => Untouched ? "" : string.Join("·", interchanges.Take(2).Select(item => item.Name)) + (interchanges.Count > 2 ? " 등" : "");

    // The values of the bar go to the rows through the table.
    private void Share(bool edited = true)
    {
        var item = interchanges[current];
        foreach (var (key, value) in new[] { ("ic", item.Name), ("region", item.Region), ("speed", item.Speed) })
            if (value.Length == 0) shared.Remove(key); else shared[key] = value;
        bar.Present(interchanges.Select(other => other.Name).ToArray(), current, item.Region, item.Speed);
        this[0].Recalculate();
        if (edited) RaiseEdited();
    }

    // The first point has no region or speed of its own: a value typed there is the value of the interchange.
    private void TakeShared()
    {
        if (showing) return;
        var points = this[0].Lines.Count(line => line.Has("type")) + interchanges.Where((_, i) => i != current).Sum(item => item.Rows.Count(row => row.Has("type")));
        if (points > whole.Limit) Report($"지점이 모두 {points}개입니다. 한 문서에는 {whole.Limit}개까지 저장할 수 있으니 나머지 IC는 새 분석에 넣으세요.");
        var head = this[0].RowAt(0);
        if (!head.Has("region") && !head.Has("speed")) return;
        if (head.Remove("region", out var region)) interchanges[current].Region = region;
        if (head.Remove("speed", out var speed)) interchanges[current].Speed = speed;
        Share(edited: false);
    }

    private void TypeSpeed(string typed)
    {
        var item = interchanges[current];
        if (!whole.Column("speed").Normalize(typed, out var value))
        {
            Report($"본선 속도에 '{typed}'은(는) 넣을 수 없어 이전 값을 유지했습니다. 입력 범위 {whole.Column("speed").Accepted}");
            bar.Present(interchanges.Select(other => other.Name).ToArray(), current, item.Region, item.Speed);
            return;
        }
        if (value == item.Speed) return;
        item.Speed = value;
        Share();
    }

    private void Keep() => interchanges[current].Rows = this[0].Snapshot();

    private void Show(int index, bool keep)
    {
        if (keep) Keep();
        current = index;
        showing = true;
        try
        {
            Share(edited: false);
            this[0].LoadRows(interchanges[current].Rows.Select(row => new TableRow(row)));
        }
        finally { showing = false; }
    }

    private void AddInterchange()
    {
        Keep();
        var number = interchanges.Count + 1;
        while (interchanges.Any(item => item.Name == $"IC {number}")) number++;
        interchanges.Add(new() { Name = $"IC {number}", Region = interchanges[current].Region, Speed = interchanges[current].Speed });
        Show(interchanges.Count - 1, keep: false);
        RaiseEdited();
        bar.StartRename();
    }

    private void Remove(int index)
    {
        Keep();
        if (interchanges[index].Rows.Length > 0 && AppMessage.Show(bar, $"{interchanges[index].Name}의 지점을 모두 삭제합니다. 되돌릴 수 없습니다.", "IC 삭제",
            MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;
        interchanges.RemoveAt(index);
        Show(Math.Min(index, interchanges.Count - 1), keep: false);
        RaiseEdited();
    }

    internal override (FacilityTable Table, TableRow[] Rows)[] Contents
    {
        get
        {
            Keep();
            var rows = new List<TableRow>();
            foreach (var item in interchanges)
            {
                var points = item.Rows.Where(row => row.Count > 0).Select(row => new TableRow(row)).ToList();
                if (points.Count == 0)
                {
                    if (interchanges.Count == 1 && item.Region.Length == 0 && item.Speed.Length == 0) continue;
                    points.Add([]);
                }
                points[0]["ic"] = item.Name;
                if (item.Region.Length > 0) points[0].TryAdd("region", item.Region);
                if (item.Speed.Length > 0) points[0].TryAdd("speed", item.Speed);
                rows.AddRange(points);
            }
            return [(whole, rows.ToArray())];
        }
    }

    internal override void Load(TableRow[][] rows)
    {
        Example.Set(null);
        interchanges.Clear();
        foreach (var source in rows.Length > 0 ? rows[0] : [])
        {
            var row = new TableRow(source);
            if (interchanges.Count == 0 || row.Has("ic"))
            {
                interchanges.Add(new() { Name = row.Has("ic") ? row.Text("ic") : "IC 1", Region = row.Text("region"), Speed = row.Text("speed") });
                foreach (var key in SharedKeys) row.Remove(key);
            }
            var item = interchanges[^1];
            if (row.Count > 0) item.Rows = [..item.Rows, row];
        }
        if (interchanges.Count == 0) interchanges.Add(new() { Name = "IC 1" });
        current = 0;
        Show(0, keep: false);
    }
}
