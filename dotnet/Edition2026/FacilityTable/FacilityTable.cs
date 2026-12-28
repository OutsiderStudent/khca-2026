using System.Globalization;
using System.Text.RegularExpressions;

namespace Khcm.Edition2026;

public enum TableCell { Text, Number, Choice, Fixed, Result }

// One column of an analysis table. Cell and Offset locate the same value in the Excel form.
public sealed record TableColumn(string Key, string Title, int Width, TableCell Kind)
{
    public string Cell { get; init; } = "";
    public int Offset { get; init; }
    public double Min { get; init; }
    public double Max { get; init; }
    public bool Whole { get; init; }
    public string[] Choices { get; init; } = [];
    // One cell for every line of a section, such as the two directions of a road.
    public bool Shared { get; init; }
    // Shown in the row that opens under the section.
    public bool Detail { get; init; }
    // Kept in the rows but edited outside the table, such as the values an interchange shares.
    public bool Hidden { get; init; }
    public string Heading { get; init; } = "";
    public string Label => Regex.Replace(Title, @"\s+", " ").Trim();
    // The label without its unit.
    public string Caption => (Label.IndexOf('(') is > 0 and var unit ? Label[..unit].Trim() : Label).Replace("→ ", "→") +
        (Label.EndsWith("(대/시)", StringComparison.Ordinal) && !Label.Contains("교통량") ? " 교통량" : "");

    public static TableColumn Text(string key, string title, int width, string cell) => new(key, title, width, TableCell.Text) { Cell = cell };
    public static TableColumn Number(string key, string title, int width, string cell, double min, double max) =>
        new(key, title, width, TableCell.Number) { Cell = cell, Min = min, Max = max };
    public static TableColumn Choice(string key, string title, int width, string cell, params string[] choices) =>
        new(key, title, width, TableCell.Choice) { Cell = cell, Choices = choices };
    public static TableColumn Fixed(string key, string title, int width) => new(key, title, width, TableCell.Fixed);
    public static TableColumn Result(string key, string title, int width) => new(key, title, width, TableCell.Result);

    public bool IsInput => Kind is TableCell.Text or TableCell.Number or TableCell.Choice;

    // The text a user, a clipboard or a workbook gives, in the one form that is stored.
    public bool Normalize(string input, out string text)
    {
        text = input.Trim();
        if (!IsInput) return false;
        if (text.Length == 0) return true;
        if (Kind == TableCell.Text) return text.Length <= 300;
        if (Kind == TableCell.Choice)
        {
            var typed = text;
            text = Array.Find(Choices, choice => string.Equals(choice, typed, StringComparison.OrdinalIgnoreCase)) ?? "";
            return text.Length > 0;
        }
        if (text.Contains(',') && !Regex.IsMatch(text, @"^\d{1,3}(,\d{3})+(\.\d+)?$")) return false;
        if (!decimal.TryParse(text.Replace(",", ""), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var value)) return false;
        text = value.ToString("0.############################", CultureInfo.InvariantCulture);
        return (double)value >= Min && (double)value <= Max && (!Whole || decimal.Truncate(value) == value);
    }

    // The stored text as the table shows it.
    public string Display(string text) => Kind == TableCell.Number &&
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
        ? value.ToString(Max <= 1 ? "0.00##" : OneDecimal ? "0.0###" : Rounded ? "#,0.#" : "#,0.####", CultureInfo.InvariantCulture) : text;
    public bool OneDecimal { get; init; }
    // Shown with one decimal at most. The stored value keeps the rest.
    public bool Rounded { get; init; }
    // A column of service levels, drawn as a coloured chip.
    public bool IsGrade => Kind == TableCell.Result && Key.EndsWith("los", StringComparison.OrdinalIgnoreCase);
    public bool Centered => IsGrade || Key is "source" or "type";

    // Shown with a refused entry.
    public string Accepted => Kind == TableCell.Choice ? string.Join(", ", Choices)
        : Kind == TableCell.Number ? $"{Min:#,0.####}~{Max:#,0.####}{(Whole ? " 정수" : "")}" : "300자 이하";
}

public sealed class TableRow : Dictionary<string, string>
{
    public TableRow() : base(StringComparer.Ordinal) { }
    public TableRow(IDictionary<string, string> source) : base(source, StringComparer.Ordinal) { }
    public string Text(string key) => GetValueOrDefault(this, key);
    public bool Has(string key) => ContainsKey(key);
    public double Value(string key, double missing = 0) =>
        TryGetValue(key, out var text) && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : missing;
    private static string GetValueOrDefault(TableRow row, string key) => row.TryGetValue(key, out var text) ? text : "";
}

// What the table shows for one line: the applied inputs, the results and one message.
public sealed class TableLine
{
    private readonly FacilityTable table;
    internal TableLine(FacilityTable table, TableRow source) => (this.table, Applied) = (table, new TableRow(source));
    public TableRow Applied { get; }
    // Values taken from an earlier line, and handbook values used for an empty cell.
    public HashSet<string> Inherited { get; } = new(StringComparer.Ordinal);
    public HashSet<string> Defaults { get; } = new(StringComparer.Ordinal);
    public HashSet<string> Unused { get; } = new(StringComparer.Ordinal);
    public HashSet<string> Needed { get; } = new(StringComparer.Ordinal);
    // Text of the result columns. An input column appears here when an empty cell shows a calculated value.
    public Dictionary<string, string> Results { get; } = new(StringComparer.Ordinal);
    public string Name { get; internal set; } = "";
    public string? Grade { get; internal set; }
    // An error stops the line. Notes accompany a result.
    public string Error { get; internal set; } = "";
    public string Note { get; internal set; } = "";
    public bool Calculated { get; internal set; }
    // The same input for the engine of the detail page, when it has every condition of the line.
    internal object? Source { get; set; }
    // Lines with the same key share one result card, such as every section of a route in one direction.
    public string Group { get; internal set; } = "";
    public string Message => Error.Length > 0 ? Error : Note;
    public IReadOnlyList<(string Label, string Value)> Metrics { get; internal set; } = [];
    // The first figures are enough for a line that is not selected.
    public int KeyMetrics { get; internal set; } = 2;
    // The ramp beside this one along a freeway, the share of the section that a queue fills and the capacity in passenger cars.
    internal TableLine? Neighbour { get; set; }
    internal double Queue { get; set; }
    internal double Capacity { get; set; }

    internal bool Has(string key) => Applied.Has(key);
    internal double N(string key) => Applied.Value(key);
    internal string T(string key) => Applied.Text(key);

    internal void Inherit(string key, string? value)
    {
        if (string.IsNullOrEmpty(value) || !Applied.TryAdd(key, value)) return;
        Inherited.Add(key);
    }

    internal double Default(string key, double value)
    {
        if (Applied.Has(key)) return Applied.Value(key);
        Applied[key] = value.ToString("0.####", CultureInfo.InvariantCulture);
        Defaults.Add(key);
        return value;
    }

    internal string Fail(string message, params string[] needed)
    {
        Error = message;
        Needed.UnionWith(needed);
        return message;
    }

    // Names the empty cells only. A share of vehicles that does not occur is entered as 0.
    internal void FailEmpty(params string[] keys) =>
        Fail(string.Join(", ", keys.Select(key => table.Column(key).Caption)) + " 칸을 넣으세요" +
            (keys.All(key => table.Column(key) .Label.EndsWith("(%)", StringComparison.Ordinal)) ? "(없으면 0)." : "."), keys);

    internal void AddNote(bool when, string text)
    {
        if (when) Note = Note.Length == 0 ? text : Note + " · " + text;
    }
}

public abstract class FacilityTable
{
    public abstract string Facility { get; }
    public abstract string Title { get; }
    public abstract string Unit { get; }
    public abstract IReadOnlyList<(string Title, int Count)> Groups { get; }
    public abstract IReadOnlyList<TableColumn> Columns { get; }
    // 1, or 2 when a section has a line for each direction.
    public virtual int Lines => 1;
    public abstract int Limit { get; }
    public virtual string Hint => "";
    public virtual string Counter => "개";
    // What one result stands for.
    public virtual string Graded => Lines > 1 ? "방향" : Unit;
    // The mark of each line, and whether the line needs it beside the row number.
    public virtual string[] LineMarks => ["→", "←"];
    public virtual bool NamesLines => Lines > 1;
    // Rows named by letters are the points of one interchange.
    public virtual bool Letters => false;
    public virtual string RowName(int section) => $"{section + 1}";
    // The line as the detail page would calculate it. Null when the two differ or the page lacks a condition.
    public virtual (object Input, object Result)? Detail(TableLine line) => null;
    protected static T? Try<T>(Func<T> calculate) where T : class
    {
        try { return calculate(); }
        catch (Exception error) when (error is InvalidDataException or ArgumentException) { return null; }
    }

    // Columns that say the same on every line of a route, which a sheet of the route gives once.
    public virtual IReadOnlyList<string> RouteColumns => ["route", "routeSpeed", "los"];

    // Empty when the table has no Excel form.
    public abstract string Form { get; }
    public abstract string Sheet { get; }
    public abstract int FirstRow { get; }
    public virtual int SheetRows => Lines;
    // Cells that identify the form, as (address, title without spaces).
    public abstract IReadOnlyList<(string Cell, string Title)> Marks { get; }

    protected abstract void Resolve(TableLine[] lines);

    // Differences between the table and the form: other cells, the order of the sections and rows of another facility.
    internal virtual IEnumerable<(string Cell, int Offset, string Value)> FormExtras(TableLine line) => [];
    internal virtual int[] FormOrder(TableLine[] lines) => Enumerable.Range(0, lines.Length / Lines).ToArray();
    internal virtual TableRow FormRow(TableLine[] lines, IReadOnlyList<TableRow> rows, int index) => rows[index];
    internal virtual bool ReadForm(TableRow row, Func<string, int, string> cell) => true;
    internal virtual List<TableRow> ArrangeForm(List<TableRow> rows) => rows;
    // The form tells an older layout by its titles.
    internal virtual string? OldForm(Func<string, string> title) => null;

    // Writes a value of the detail page into a row. False when the column does not take it.
    internal bool Put(TableRow row, string key, object value)
    {
        if (!Column(key).Normalize(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "", out var text)) return false;
        if (text.Length > 0) row[key] = text;
        return true;
    }

    public TableColumn Column(string key) => Columns.First(column => column.Key == key);

    // Rows are in table order, Lines of them for each section.
    public TableLine[] Analyze(IReadOnlyList<TableRow> rows)
    {
        if (rows.Count % Lines != 0) throw new ArgumentException("구간의 줄 수를 확인하세요.", nameof(rows));
        var lines = rows.Select(row => new TableLine(this, row)).ToArray();
        for (var i = 0; i < lines.Length; i++)
            foreach (var column in Columns)
                if (column.Shared && i % Lines != 0 && rows[i - i % Lines].TryGetValue(column.Key, out var value)) lines[i].Applied[column.Key] = value;
        Resolve(lines);
        return lines;
    }

    public void Validate(IReadOnlyList<TableRow>? rows)
    {
        if (rows is null || rows.Count % Lines != 0 || rows.Count / Lines > Limit ||
            rows.Where((row, i) => row is null || row.Any(cell =>
                Columns.FirstOrDefault(column => column.Key == cell.Key) is not { IsInput: true } column ||
                column.Shared && i % Lines != 0 || cell.Value is null or "" ||
                !column.Normalize(cell.Value, out var text) || text != cell.Value)).Any())
            throw new InvalidDataException($"{Title} 분석표의 행 수와 입력값을 확인하세요.");
    }

    protected static string Up(double value, int digits) => ResultNumber.Format(value, digits, ResultMeasure.LowerInclusive);
    protected static string Down(double value, int digits) => ResultNumber.Format(value, digits, ResultMeasure.Supply);
    protected static double Round9(double value) => ResultNumber.Judgment(value);
    protected static string Letter(double value, double[] limits, ResultMeasure measure = ResultMeasure.LowerInclusive) =>
        "ABCDEF"[ResultNumber.Band(value, limits, measure)].ToString();
    protected const string None = "–";
    protected static string Arrow(int line) => line % 2 == 0 ? "→" : "←";

    // Sections continue the route above until another route is named.
    protected static string[] Routes(TableLine[] lines, string key, int size)
    {
        var routes = new string[lines.Length];
        for (var i = 0; i < lines.Length; i++)
            routes[i] = lines[i].T(key).Trim() is { Length: > 0 } name ? name : i >= size ? routes[i - size] : "";
        return routes;
    }
}
