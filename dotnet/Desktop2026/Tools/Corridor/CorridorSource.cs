using Khcm.Edition2026;

namespace Khcm.Desktop;

// Sections of one analysis, from an open tab or from a file. An interchange gives the points of one direction together.
// A problem says why the table of the route cannot hold them with the same result.
internal sealed record CorridorSource(string Kind, string Name, string Los, CorridorTable.Import Import, string From, string Road = "")
{
    internal TableRow[] Rows => Import.Rows;
    internal string Problem => Import.Problem;
    internal const string Tab = "열린 탭";
    private static readonly string[] Extensions = [".khca26", ".khcs"];

    private static string Join(params string[] parts) => string.Join(" ", parts.Where(part => part.Length > 0));
    private static string Named(string name) => name.Length > 0 ? name : "이름 없는 구간";

    internal static IEnumerable<CorridorSource> Sections(IEnumerable<SectionAnalysis> sections, string from) =>
        sections.Where(section => section.Result is not null).Select(section => new CorridorSource(CorridorTable.Basic,
            Named(Join(section.Applied.Text(SectionField.Route), section.Applied.Text(SectionField.Segment))), section.Result!.Los, CorridorTable.FromSection(section), from, section.Applied.Text(SectionField.Route)));

    internal static IEnumerable<CorridorSource> Points(IEnumerable<TableLine> lines, string from) =>
        lines.Where(line => line.Has("type") && line.Calculated).GroupBy(line => (Ic: line.T("ic"), Direction: line.T("direction"))).Select(points =>
            new CorridorSource(string.Join("·", points.Select(point => point.T("type") == ConnectorTable.Merge ? CorridorTable.Merge : CorridorTable.Diverge)),
                Named(Join(points.Key.Ic, points.Key.Direction)), points.Max(point => point.Grade) ?? "", CorridorTable.FromPoints(points.ToArray()), from));

    internal static IEnumerable<CorridorSource> Weaving(IEnumerable<TableLine> lines, string from) =>
        lines.Where(line => line.Calculated).Select(line => new CorridorSource(line.T("shape") == WeavingTable.RampRamp ? CorridorTable.Side : CorridorTable.Weaving,
            Named(Join(CorridorTable.Place(line.T("ic"), line.T("point")), line.T("direction"))), line.Grade ?? "", CorridorTable.FromWeaving(line), from));

    // Whether a drop can hold analyses. The folders are read only after the drop.
    internal static bool Accepts(IEnumerable<string> paths) => paths.Any(path => IsAnalysis(path) || Path.GetExtension(path).Length == 0 || Directory.Exists(path));
    private static bool IsAnalysis(string path) => Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    internal sealed record Reading(CorridorSource[] Found, string[] Files, string[] Problems, int Again);

    // Everything in the dropped files and folders, away from the window. A folder gives the files directly in it, and a file is read once.
    internal static Reading ReadAll(IReadOnlyList<string> paths, IReadOnlySet<string> before, IProgress<(int Done, int All)>? progress, CancellationToken stop)
    {
        var files = new List<string>();
        var problems = new List<string>();
        foreach (var path in paths)
        {
            stop.ThrowIfCancellationRequested();
            try
            {
                if (!Directory.Exists(path)) { if (IsAnalysis(path)) files.Add(path); else problems.Add($"{Path.GetFileName(path)}: 분석 파일이 아닙니다"); continue; }
                var inside = Directory.EnumerateFiles(path).Where(IsAnalysis).Order(StringComparer.CurrentCultureIgnoreCase).ToArray();
                if (inside.Length == 0) problems.Add($"{Path.GetFileName(path)}: 폴더에 분석 파일이 없습니다");
                files.AddRange(inside);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException) { problems.Add($"{Path.GetFileName(path)}: 폴더를 열 수 없습니다"); }
        }
        var found = new List<CorridorSource>();
        var read = new HashSet<string>(before, StringComparer.OrdinalIgnoreCase);
        var fresh = new List<string>();
        var again = 0;
        for (var i = 0; i < files.Count; i++)
        {
            stop.ThrowIfCancellationRequested();
            progress?.Report((i, files.Count));
            var file = Path.GetFullPath(files[i]);
            if (read.Contains(file)) { again++; continue; }
            var (sections, problem) = Read(file);
            if (problem.Length > 0) { problems.Add($"{Path.GetFileName(file)}: {problem}"); continue; }
            read.Add(file);
            fresh.Add(file);
            found.AddRange(sections);
        }
        return new(found.ToArray(), fresh.ToArray(), problems.ToArray(), again);
    }

    // The analysed sections of a file, or the reason that it gives none. The file is only read.
    internal static (CorridorSource[] Found, string Problem) Read(string file)
    {
        var from = Path.GetFileNameWithoutExtension(file);
        try
        {
            if (HighwayFiles.IsHighway(file))
            {
                var project = FreewaySectionProject.Open(file);
                var rows = project.Rows.Length > 0 ? project.Rows : FreewaySectionProject.FromDetail(project.Detail) is { } single ? [single] : [];
                if (rows.Length == 0) return ([], "상세 입력에만 있는 조건이라 이을 수 없습니다");
                var analyses = new List<SectionAnalysis>();
                foreach (var row in rows) analyses.Add(new SectionAnalysis(row, analyses.LastOrDefault()?.Applied, SectionLayout.Freeway));
                return Checked(Sections(analyses, from));
            }
            if (ConnectorFiles.IsConnector(file))
            {
                var table = new ConnectorTable();
                return (FacilityTableProject.IsTable(file, table) ? FacilityTableProject.Open(file, table)[0] : ConnectorTable.FromDetail(ConnectorFiles.Read(file))) is { } rows
                    ? Checked(Points(table.Analyze(rows), from)) : ([], "상세 입력에만 있는 조건이라 이을 수 없습니다");
            }
            if (WeavingFiles.IsWeaving(file))
            {
                var table = new WeavingTable();
                return (FacilityTableProject.IsTable(file, table) ? FacilityTableProject.Open(file, table)[0] : WeavingTable.FromDetail(WeavingFiles.Read(file))) is { } rows
                    ? Checked(Weaving(table.Analyze(rows), from)) : ([], "상세 입력에만 있는 조건이라 이을 수 없습니다");
            }
            return ([], "기본구간·연결로 접속부·엇갈림구간 파일이 아닙니다");
        }
        // A damaged file must not stop the others.
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return ([], "파일을 읽지 못했습니다");
        }

        static (CorridorSource[], string) Checked(IEnumerable<CorridorSource> sources) =>
            sources.ToArray() is { Length: > 0 } found ? (found, "") : ([], "빈칸이 있어 분석된 구간이 없습니다");
    }
}
