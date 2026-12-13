using Khcm.Edition2026.GradeSeparation;

internal static partial class GradeChecks
{
    static void CheckProjects()
    {
        string FileFor(string name) => Path.Combine(AppContext.BaseDirectory, "Checks", "GradeSeparation", "Fixtures", name + ".igr3");
        ImportResult Import(string name) => IgrImport.Read(FileFor(name), Regular, RightUnit.PerGreenHour);
        var folder = Directory.CreateTempSubdirectory("grade-").FullName;
        void Roundtrip(GradeProject item)
        {
            var a = Path.Combine(folder, "원본 ~ 1.khca26");
            var b = Path.Combine(folder, "사본.khca26");
            GradeFiles.Write(a, item);
            var copy = GradeFiles.Read(a);
            GradeFiles.Write(b, copy);
            Require(File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b)), "파일 왕복");
            Require(Screening.Calculate(copy.Input).Value!.Kind == Screening.Calculate(item.Input).Value!.Kind, "판정 왕복");
        }

        var currentProject = Import("regular").Project!;
        var chart = Screening.Calculate(currentProject.Input).Value!.Aggregate!;
        Near(chart.F, 3300d / 3240);
        Near(chart.H, 3300d / 3980);
        Require(chart.Grade == 'B', "합성 도표");
        Roundtrip(currentProject);
        Require(IgrImport.Read(FileFor("regular"), Regular).Project == null, "단위 미확인");
        foreach (var name in new[] { "unit", "duplicate", "missing", "decimal", "group" })
        {
            var result = Import(name);
            Require(result.Project == null && result.Reentry.Count > 0, name);
            Require(Screening.Calculate(currentProject.Input).Value!.Aggregate!.Grade == 'B', "기존 문서 유지");
        }
        var legacy = Import("legacy").Project!;
        Require(legacy.Notice != null, "구판 표식");
        Roundtrip(legacy);
        var plan = Import("plan").Project!;
        Near(Screening.Calculate(plan.Input).Value!.Plan!.Groups[0].Required, 40);
        Roundtrip(plan);
        var arms = Cardinal.Select((b, i) => i == 0 ?
            new Approach(b, 2, Straight(100), Basic, [Straight(40), Straight(60)]) :
            new Approach(b, 1, Straight(100), Correction.Direct(.98, .9, "외부 보정")));
        Roundtrip(new(new Intersection(Cardinal, arms, Regular, new("합성", 80, 35, 38, 1800, 600, 2, .9))));
        Console.WriteLine("입체화검토 파일 4회 왕복, 단위·중복·누락·소수·현시 검사 통과");
    }
}
