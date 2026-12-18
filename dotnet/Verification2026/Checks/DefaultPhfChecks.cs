using System.Text;
using System.Text.Json.Nodes;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunDefaultPhfChecks()
    {
        Check(new RoundaboutInput().PeakHourFactor == 1 && new DiamondInput().PeakHourFactor == 1 &&
            new HighwayInput().Phf == 1 && new ConnectorInput().Phf == 1 &&
            new WeavingInput().Phf == 1 && new MultilaneInput().Phf == 1,
            "새 분석 PHF 기본값 1.00");
        using var folder = new TempFiles();
        CheckFile(RoundaboutExamples.Load(1), "peakHourFactor", .95m, RoundaboutFiles.Write,
            RoundaboutFiles.WriteOfficial, RoundaboutFiles.Read, input => (decimal)input.PeakHourFactor);
        CheckFile(DiamondExamples.Load(1), "peakHourFactor", .95m, DiamondFiles.Write,
            (path, input) => DiamondFiles.WriteOfficial(path, input), DiamondFiles.Read, input => (decimal)input.PeakHourFactor);
        CheckFile(HighwayExamples.Load(1), "phf", .95m, HighwayFiles.Write, HighwayFiles.WriteOfficial, HighwayFiles.Read, input => input.Phf);
        CheckFile(ConnectorExamples.Load(1), "phf", .95m, ConnectorFiles.Write, ConnectorFiles.WriteOfficial, ConnectorFiles.Read, input => input.Phf);
        CheckFile(WeavingExamples.Load(2), "phf", .90m, WeavingFiles.Write, WeavingFiles.WriteOfficial, WeavingFiles.Read, input => input.Phf);
        CheckFile(MultilaneExamples.Load(2), "phf", .95m, MultilaneFiles.Write, MultilaneFiles.WriteOfficial, MultilaneFiles.Read, input => input.Phf);

        void CheckFile<T>(T input, string property, decimal legacy, Action<string, T> writeProject,
            Action<string, T> writeOfficial, Func<string, T> read, Func<T, decimal> factor)
        {
            var tool = typeof(T).Name;
            var path = Path.Combine(folder.Path, tool + ".khca26");
            writeProject(path, input);
            Check(factor(read(path)) == factor(input), $"{tool} 자체 파일에 기록한 PHF");
            var project = JsonNode.Parse(File.ReadAllText(path))!;
            Check(project["input"]!.AsObject().Remove(property), $"{tool} 자체 파일 PHF 필드");
            foreach (var extension in new[] { ".khca26", ".khcm26" })
            {
                var legacyPath = Path.ChangeExtension(path, extension);
                File.WriteAllText(legacyPath, project.ToJsonString());
                Check(factor(read(legacyPath)) == legacy, $"{tool} {extension} 누락 PHF {legacy}");
            }

            var official = Path.ChangeExtension(path, ".khcs");
            writeOfficial(official, input);
            Check(factor(read(official)) == factor(input), $"{tool} KHCS에 기록한 PHF");
            var lines = File.ReadAllLines(official);
            var withoutPhf = lines.Where(line => !line.StartsWith("PHF=", StringComparison.OrdinalIgnoreCase)).ToArray();
            Check(withoutPhf.Length == lines.Length - 1, $"{tool} KHCS PHF 필드");
            File.WriteAllLines(official, withoutPhf, new UTF8Encoding(true));
            Check(factor(read(official)) == legacy, $"{tool} KHCS 누락 PHF {legacy}");
        }
    }

    private sealed class TempFiles : IDisposable
    {
        private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("khca-phf-");
        public string Path => folder.FullName;
        public void Dispose() => folder.Delete(recursive: true);
    }
}
