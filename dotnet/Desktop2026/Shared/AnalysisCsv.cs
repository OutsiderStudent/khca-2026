using System.Text;

namespace Khcm.Desktop;

internal static class AnalysisCsv
{
    internal static StreamWriter Open(string path) => new(path, false, new UTF8Encoding(true));

    internal static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    internal static void WriteRow(TextWriter writer, IEnumerable<string> values) =>
        writer.WriteLine(string.Join(',', values.Select(Quote)));
}
