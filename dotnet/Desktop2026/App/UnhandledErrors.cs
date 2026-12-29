namespace Khcm.Desktop;

internal static class UnhandledErrors
{
    private static bool showingError;

    internal static void Install(string? checkFolder)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            if (checkFolder is not null)
            {
                WriteCheckError(checkFolder, e.Exception);
                Environment.Exit(1);
            }

            var logged = WriteAppError(e.Exception);
            if (showingError) return;
            showingError = true;
            try { Show(e.Exception, logged, terminating: false); }
            finally { showingError = false; }
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            var error = e.ExceptionObject as Exception
                ?? new InvalidOperationException(Convert.ToString(e.ExceptionObject));
            if (checkFolder is not null)
            {
                WriteCheckError(checkFolder, error);
                return;
            }

            var logged = WriteAppError(error);
            if (!e.IsTerminating) return;
            // The CLR terminates after this callback. Use a separate STA so a failed UI thread isn't needed.
            var alert = new Thread(() => Show(error, logged, terminating: true));
            alert.SetApartmentState(ApartmentState.STA);
            alert.Start();
            alert.Join();
        };
    }

    private static void Show(Exception error, string? log, bool terminating)
    {
        var heading = terminating ? "프로그램이 종료됩니다." : "작업 중 오류가 발생했습니다. 작업 내용을 확인해 주세요.";
        var details = log is null ? "" : $"\n\n오류 기록: {log}";
        if (!terminating) details += "\n\n도움말 > 오류·의견 보내기로 알려 주시면 고치겠습니다.";
        try { AppMessage.Show($"{heading}\n\n{error.Message}{details}", "KHCA 2026 오류", icon: MessageBoxIcon.Error); }
        catch (Exception dialogError) { WriteAppError(dialogError); }
    }

    internal static string? WriteAppError(Exception error)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Program.ProductName);
        return WriteError(folder, "errors.log", error);
    }

    private static void WriteCheckError(string folder, Exception error) =>
        WriteError(folder, "unhandled-exception.txt", error);

    private static string? WriteError(string folder, string file, Exception error)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, file);
            File.AppendAllText(path, $"{DateTimeOffset.Now:O}\n{error}\n");
            return path;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }
}
