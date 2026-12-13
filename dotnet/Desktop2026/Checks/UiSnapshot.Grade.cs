using System.Text;
using System.Text.Json;
using Khcm.Edition2026.GradeSeparation;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void CheckGradeInputs(WorkspaceWindow workspace, string folder, StringBuilder log)
    {
        var path = Path.Combine("dotnet", "Verification2026", "Checks", "GradeSeparation", "Fixtures", "review.json");
        if (!File.Exists(path)) throw new FileNotFoundException("입체화검토 화면 검사용 합성 입력", path);
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        using var windows = new AnalysisWindows();
        using var form = new GradeWindow(windows);
        var count = 0;
        foreach (var c in json.RootElement.GetProperty("charts").EnumerateArray())
        {
            var id = c.GetProperty("id").ToString();
            var codes = new[] { Bearing.SB, Bearing.WB, Bearing.NB, Bearing.EB };
            var arms = codes.Select((code,i) => new Approach(code,c.GetProperty("lanes").GetInt32(),
                new(new(0),new(c.GetProperty("q")[i].GetDouble()),new(0)),
                Correction.Direct(c.GetProperty("factors")[i%2].GetDouble(),1,id)));
            var green = c.GetProperty("green").GetDouble();
            form.LoadModel(new(new(codes,arms,new(true,true,true,true),
                new(id,id.StartsWith("R1-G") ? 100 : 80,green,green,1800,600,2,.9))), null,false);
            var file = Path.Combine(folder, $"chart-{count}.khca26");
            GradeFiles.Write(file, form.ReadModel());
            form.LoadModel(GradeFiles.Read(file),file,false);
            var chart = form.AnalyzeModel().Aggregate!;
            if (chart.Grade.ToString()!=c.GetProperty("grade").GetString() ||
                Math.Abs(chart.F-c.GetProperty("F").GetDouble())>1e-8 ||
                Math.Abs(chart.H-c.GetProperty("H").GetDouble())>1e-8) throw new InvalidOperationException(id);
            count++;
        }
        if (count != 15) throw new InvalidOperationException($"입체화검토 화면 검산 수 {count}");
        log.AppendLine("입체화검토 화면 입력 → 저장·재열기 → 도표 15건 일치");
    }
}
