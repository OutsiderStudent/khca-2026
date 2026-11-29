using Microsoft.Data.Sqlite;

namespace Khcm.Calculations;

public static class AnalysisStandards
{
    public const string DefaultFileName = "KHCM-2013-Standards.db";

    private static string databasePath = Path.Combine(AppContext.BaseDirectory, DefaultFileName);

    public static void UseDatabase(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var absolutePath = Path.GetFullPath(path);
        if (!File.Exists(absolutePath))
        {
            throw new FileNotFoundException("도로용량 분석 기준 DB를 찾을 수 없습니다.", absolutePath);
        }

        databasePath = absolutePath;
    }

    internal static string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        Mode = SqliteOpenMode.ReadOnly,
    }.ToString();

    internal static void ReportError(Exception cause) =>
        throw new InvalidOperationException(cause.Message, cause);
}
