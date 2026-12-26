namespace Khcm.Edition2026;

public sealed record SectionProject(MultilaneInput Detail, SectionRow[] Rows)
{
    public const string Facility = "multilane-sections";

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
