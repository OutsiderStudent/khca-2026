namespace Khcm.Edition2026;

public sealed record SectionProject(MultilaneInput Detail, SectionRow[] Rows)
{
    public const string Facility = "multilane-sections";

    // The table takes signals and access points as counts, so the handbook's densities become a length with whole counts.
    public static (SectionRow[] Rows, string Notice) ExampleRows(int number)
    {
        var input = MultilaneExamples.Load(number);
        var result = MultilaneAnalysis.Calculate(input);
        static string Text(double value, string format) => value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
        SectionRow Row(string name, int lanes, decimal volume, params (SectionField Field, decimal Value)[] cells)
        {
            var row = new SectionRow { [SectionField.Segment] = name, [SectionField.Road] = "일반국도", [SectionField.Area] = "지방",
                [SectionField.Flow] = "단속류", [SectionField.Lanes] = $"{2 * lanes}" };
            foreach (var (field, value) in new[] { (SectionField.Design, 80m), (SectionField.Hour, volume), (SectionField.Phf, input.Phf), (SectionField.Middle, input.Heavy) }.Concat(cells))
                if (!row.Put(field, value.ToString(System.Globalization.CultureInfo.InvariantCulture))) throw new InvalidDataException($"편람 예제 {number} · {field} {value}");
            return row;
        }
        // The table takes the displayed green and gets the effective green from it.
        static decimal Green(decimal ratio, decimal cycle) => ratio * cycle + .3m;
        // The handbook gives g/C only. The cycle does not change the result.
        const decimal Cycle = 100;
        SectionRow[] rows;
        string notice;
        switch (number)
        {
            case 1:
                return ([], "");
            case 2:
                rows = input.Segments.Select(part => Row(part.Name, part.Lanes, part.Volume, (SectionField.Length, part.LengthKm), (SectionField.Signals, part.Signals),
                    (SectionField.Cycle, part.Cycle), (SectionField.Green, Green(part.GreenRatio, part.Cycle)), (SectionField.Access, part.Accesses),
                    (SectionField.Bend, part.Bendiness), (SectionField.Hill, part.Hilliness))).ToArray();
                notice = $"두 구간을 합친 통행속도는 {Text(result.Speed!.Value, "0.0")}km/h, 서비스수준 {result.Los}입니다.";
                break;
            case 3:
                rows = new[] { 2, 3, 4 }.Select(lanes => Row($"편도 {lanes}차로", lanes, input.Ddhv, (SectionField.Length, Math.Round(1 / input.SignalDensity, 2)),
                    (SectionField.Signals, 1), (SectionField.Cycle, Cycle), (SectionField.Green, Green(input.CriticalGreen, Cycle)))).ToArray();
                notice = $"차로수별로 비교합니다. 편람은 목표 서비스 교통량으로 단로부 편도 {Math.Ceiling(result.Design!.LinkLanes):0}차로, 신호교차로 {Math.Ceiling(result.Design.SignalLanes!.Value):0}차로를 정합니다.";
                break;
            case 4:
                const decimal Length = 8;
                rows = [Row("설계안", input.PlanLanes, input.Ddhv, (SectionField.Length, Length), (SectionField.Signals, Length * input.SignalDensity),
                    (SectionField.Access, Length * input.AccessDensity), (SectionField.Cycle, Cycle), (SectionField.Green, Green(input.CriticalGreen, Cycle)))];
                notice = $"신호 밀도에 맞춰 길이 {Length}km에 신호 2개를 넣었습니다. 편람은 설계용 식 6-13으로 {Text(result.Design!.Speed!.Value, "0.0")}km/h를 구하므로 통행속도가 조금 다릅니다.";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(number));
        }
        rows[0][SectionField.Route] = input.Name;
        return (rows, notice);
    }

    public static SectionProject Open(string path)
    {
        if (!HighwayFiles.IsProjectPath(path) || !FacilityProject.IsFacility(path, Facility))
            return new(MultilaneFiles.Read(path), []);
        var project = FacilityProject.Read<SectionProject>(path, Facility, "다차로도로 분석표");
        project.Validate();
        return project;
    }

    private void Validate()
    {
        if (Detail == null || Rows == null || Rows.Length > SectionRow.Limit ||
            Rows.Any(row => row == null || row.Any(cell => string.IsNullOrWhiteSpace(cell.Value) ||
                !SectionRow.Normalize(cell.Key, cell.Value, out var text) || text != cell.Value ||
                cell is { Key: SectionField.Road, Value: "고속국도" })))
            throw new InvalidDataException("다차로도로 분석표의 행 수와 입력값을 확인하세요.");
        Detail.Validate();
    }

    public void Save(string path)
    {
        Validate();
        var length = Array.FindLastIndex(Rows, row => row.Count != 0) + 1;
        if (length == 0) MultilaneFiles.Write(path, Detail);
        else FacilityProject.Write(path, Facility, this with { Rows = Rows[..length] });
    }
}
