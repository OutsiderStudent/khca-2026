using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class BicycleFieldForm
{
    private readonly string title, subtitle;
    private readonly List<IReadOnlyList<SheetCell>> rows;
    private readonly List<SheetBlock> print = [];
    private readonly List<IReadOnlyList<SheetCell>> fields = [];
    private int number;
    private const int Columns = 6;

    internal void GradeNote(BicycleMode mode, string grade)
    {
        var (measure, unit) = mode switch
        {
            BicycleMode.Basic => ("통행속도비", ""),
            BicycleMode.Signal => ("제어지체", "초"),
            _ => ("평균 통행속도", "km/h"),
        };
        var (previous, current) = BicycleAnalysis.ServiceBand(mode, grade);
        string Boundary(double value, char band) => $"{FacilityReport.Value(value, "0.##")}{unit}({band})";
        var currentGrade = grade[0];
        var previousGrade = (char)(currentGrade - 1);
        var relation = (previous, current) switch
        {
            (null, double end) => $"{Boundary(end, currentGrade)}보다 {(mode == BicycleMode.Signal ? "작으므로" : "크므로")}",
            (double start, null) => $"{Boundary(start, previousGrade)} {(mode == BicycleMode.Signal ? "이상이므로" : "이하이므로")}",
            (double start, double end) when mode == BicycleMode.Basic =>
                $"{Boundary(end, currentGrade)}와 {Boundary(start, previousGrade)} 사이이므로",
            (double start, double end) => $"{Boundary(start, previousGrade)}와 {Boundary(end, currentGrade)} 사이이므로",
            _ => throw new InvalidOperationException("자전거도로 서비스수준의 경계가 없습니다."),
        };
        Equation($"· {measure}가 {relation} 서비스수준은 {grade}", FieldSheetStyle.Note);
    }

    internal BicycleFieldForm(BicycleInput input, string title, string mode, DateTime? analyzedAt)
    {
        this.title = title;
        var name = string.IsNullOrWhiteSpace(input.Name) ? input.SegmentName : input.Name;
        subtitle = $"2026 도로용량편람 · {name}";
        rows = [[new SheetCell(title) { FieldStyle = FieldSheetStyle.Title }],
            [new SheetCell(subtitle) { FieldStyle = FieldSheetStyle.Subtitle }]];
        Heading("일반사항");
        Fields("분석 구간", name, "분석일시", (analyzedAt ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm"));
        Fields("분석 유형", mode, "분석 시간대", Choice(input.TimePeriod, "오전 첨두", "오후 첨두", "비첨두", "주말"));
        Fields("자전거도로 형태", Choice(input.BikeType, "자전거 전용도로", "자전거 전용차로", "자전거·보행자 겸용도로 (분리형)"),
            "설치 유형", Choice(input.InstallType, "독립 설치형", "차도 설치형", "보도 설치형"));
    }

    internal void Heading(string text, bool numbered = true, bool startsPdfPage = false)
    {
        Flush();
        rows.Add([]);
        var label = numbered ? $"{++number}. {text}" : text;
        rows.Add([new SheetCell(label, ColumnSpan: Columns, Header: true) { FieldStyle = FieldSheetStyle.Band }]);
        print.Add(new SheetHeading(label, 1) { StartsPdfPage = startsPdfPage });
    }

    internal void Section(string text)
    {
        Flush();
        rows.Add([]);
        rows.Add([new SheetCell(text, ColumnSpan: Columns, Header: true) { FieldStyle = FieldSheetStyle.Band }]);
        print.Add(new SheetHeading(text, 1));
    }

    internal void Fields(string left, SheetCell value, string right, SheetCell other) =>
        Add(Label(left), Data(value), Label(right) with { ColumnSpan = 2 }, Data(other) with { ColumnSpan = 2 });

    internal void Single(string label, SheetCell value) => Add(Label(label), Data(value) with { ColumnSpan = 5 });

    internal void Equation(string text, FieldSheetStyle style = FieldSheetStyle.Equation) =>
        Add(new SheetCell(SheetFormula.WithScripts(text)) { FitText = true, FieldStyle = style });

    internal void Table(IReadOnlyList<SheetCell> header, IEnumerable<IReadOnlyList<SheetCell>> data)
    {
        Flush();
        var tableRows = new List<IReadOnlyList<SheetCell>>
        {
            header.Select(cell => cell with { Value = cell.Value is string label ? SheetFormula.WithScripts(label) : cell.Value, Header = true,
                FieldStyle = cell.ColumnSpan > 1 ? FieldSheetStyle.TableMergedHeader : FieldSheetStyle.TableHeader }).ToArray(),
        };
        tableRows.AddRange(data.Select(row => (IReadOnlyList<SheetCell>)row.Select(cell =>
            cell with { FieldStyle = TableStyle(cell) }).ToArray()));
        rows.AddRange(tableRows);
        print.Add(new SheetTable(tableRows, 1));
    }

    internal AnalysisSheet Finish(string summary, IReadOnlyList<double> widths)
    {
        Heading("결과", numbered: false);
        rows.Add([new SheetCell(summary, ColumnSpan: Columns, Header: true) { FieldStyle = FieldSheetStyle.Result }]);
        print.Add(new SheetResult(summary));
        return new(title, subtitle, print)
        {
            GroupNumbers = true, KhcsExcelPrint = true, CompactPdfTables = true, FitNotes = true,
            Worksheet = new SheetTable(rows, 0), FieldWorksheet = true, ColumnWidths = widths,
        };
    }

    private void Add(params SheetCell[] cells)
    {
        rows.Add(cells);
        fields.Add(cells);
    }

    private void Flush()
    {
        if (fields.Count == 0) return;
        print.Add(new SheetTable(fields.Select(row => row is [{ FitText: true } note]
            ? (IReadOnlyList<SheetCell>)[note with { ColumnSpan = Columns }] : row).ToArray(), 0));
        fields.Clear();
    }

    private static FieldSheetStyle TableStyle(SheetCell cell) => cell switch
    {
        { FieldStyle: not FieldSheetStyle.Default } => cell.FieldStyle,
        { ColumnSpan: > 1, RowSpan: > 1 } => FieldSheetStyle.TableGroupRightBottomBorder,
        { RowSpan: > 1 } => FieldSheetStyle.TableGroupBottomBorder,
        { ColumnSpan: > 1, IsNumber: false } => FieldSheetStyle.TableGroupRightBorder,
        { ColumnSpan: > 1, Format: "0", Value: double number } when Math.Abs(number) >= 1000 => FieldSheetStyle.TableRightMergedGroupedInteger,
        { ColumnSpan: > 1, Format: "0" } => FieldSheetStyle.TableRightMergedInteger,
        { ColumnSpan: > 1, Format: "0.0" } => FieldSheetStyle.TableRightMergedDecimal,
        { ColumnSpan: > 1, Format: "0.00" } => FieldSheetStyle.TableRightMergedHundredths,
        { IsNumber: false, Text: "-" or "" } => FieldSheetStyle.TableMissing,
        { IsNumber: false } => FieldSheetStyle.TableText,
        { Format: "0", Value: double number } when Math.Abs(number) >= 1000 => FieldSheetStyle.TableGroupedInteger,
        { Format: "0" } => FieldSheetStyle.TableInteger,
        { Format: "0.0", Value: double number } when Math.Abs(number) >= 999.95 => FieldSheetStyle.TableGroupedDecimal,
        { Format: "0.0" } => FieldSheetStyle.TableDecimal,
        { Format: "0.00" } => FieldSheetStyle.TableHundredths,
        { Format: "0.000" } => FieldSheetStyle.TableThousandths,
        _ => FieldSheetStyle.TableOptionalDecimals,
    };

    private static SheetCell Label(string text) => new(SheetFormula.WithScripts(text)) { FieldStyle = FieldSheetStyle.Label };
    private static SheetCell Data(SheetCell value) => value with { FieldStyle = value.IsNumber ? FieldSheetStyle.Ratio : FieldSheetStyle.Value };
    private static string Choice(int selected, params string[] names) => selected >= 0 && selected < names.Length ? names[selected] : "-";
}
