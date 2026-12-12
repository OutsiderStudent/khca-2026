using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace Khcm.Desktop;

internal static class ExcelReportPdf
{
    internal const string WorkerArgument = "--excel-report-pdf-worker";
    private static readonly TimeSpan PrintTimeout = TimeSpan.FromSeconds(45);

    internal static bool TryPrint(AnalysisSheet sheet, string pdf, CancellationToken cancellation, string? savedWorkbook = null)
    {
        cancellation.ThrowIfCancellationRequested();
        var excelPath = FindExcel();
        if (excelPath is null) return false;

        DirectoryInfo? directory = null;
        try
        {
            directory = Directory.CreateTempSubdirectory("KHCA-Excel-");
            var workbook = Path.Combine(directory.FullName, "Report.xlsx");
            if (savedWorkbook is null) XlsxSheetWriter.Write(sheet, workbook);
            else File.Copy(savedWorkbook, workbook);
            cancellation.ThrowIfCancellationRequested();

            // /x starts a separate instance. Neither the worker nor cleanup uses the running-object table.
            var launch = new ProcessStartInfo(excelPath)
            {
                UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden,
            };
            launch.ArgumentList.Add("/x");
            launch.ArgumentList.Add(workbook);
            using var excel = Process.Start(launch);
            if (excel is null) return false;
            try
            {
                return RunWorker(excel.Id, workbook, pdf, cancellation);
            }
            finally { StopOwnedProcess(excel); }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            Trace.TraceWarning("Excel report PDF export: {0}", error.GetType().Name);
            return false;
        }
        finally
        {
            try { directory?.Delete(recursive: true); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Trace.TraceWarning("Excel report PDF temporary files: {0}", error.GetType().Name);
            }
        }
    }

    private static bool RunWorker(int excelId, string workbook, string pdf, CancellationToken cancellation)
    {
        var executable = Environment.ProcessPath;
        if (executable is null) return false;
        var launch = new ProcessStartInfo(executable)
        {
            UseShellExecute = false, CreateNoWindow = true,
        };
        if (Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            launch.ArgumentList.Add(typeof(ExcelReportPdf).Assembly.Location);
        launch.ArgumentList.Add(WorkerArgument);
        launch.ArgumentList.Add(excelId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        launch.ArgumentList.Add(workbook);
        launch.ArgumentList.Add(pdf);
        using var worker = Process.Start(launch);
        if (worker is null) return false;

        try
        {
            var elapsed = Stopwatch.StartNew();
            while (!worker.WaitForExit(100) && elapsed.Elapsed < PrintTimeout)
                cancellation.ThrowIfCancellationRequested();
            cancellation.ThrowIfCancellationRequested();
            if (!worker.HasExited)
            {
                Trace.TraceWarning("Excel report PDF export timed out.");
                return false;
            }
            if (worker.ExitCode != 0 || !File.Exists(pdf)) return false;
            using var result = File.OpenRead(pdf);
            Span<byte> signature = stackalloc byte[5];
            return result.ReadAtLeast(signature, signature.Length, false) == signature.Length &&
                signature.SequenceEqual("%PDF-"u8);
        }
        finally { StopOwnedProcess(worker); }
    }

    internal static int RunWorker(string[] args)
    {
        if (args.Length != 4 || !int.TryParse(args[1], out var id)) return 2;
        try
        {
            using var excel = Process.GetProcessById(id);
            while (!excel.HasExited)
            {
                var window = FindWorkbookWindow(id);
                try
                {
                    if (window != IntPtr.Zero && PrintWorkbook(window, id, args[2], args[3])) return 0;
                }
                catch (COMException error) when (error.HResult is unchecked((int)0x80010001) or unchecked((int)0x8001010A))
                {
                    // Excel can reject calls while its initial workbook is opening.
                }
                Thread.Sleep(100);
            }
        }
        catch (Exception error) when (error is ArgumentException or COMException or InvalidOperationException or
            Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            Trace.TraceWarning("Excel report PDF worker: {0}", error.GetType().Name);
        }
        return 1;
    }

    private static bool PrintWorkbook(IntPtr handle, int processId, string expectedWorkbook, string pdf)
    {
        const uint nativeObjectModel = 0xFFFFFFF0;
        var dispatch = new Guid("00020400-0000-0000-C000-000000000046");
        if (AccessibleObjectFromWindow(handle, nativeObjectModel, ref dispatch, out var window) < 0 || window is null)
            return false;

        object? application = null;
        object? workbook = null;
        try
        {
            application = ((dynamic)window).Application;
            var frame = new IntPtr((int)((dynamic)application).Hwnd);
            GetWindowThreadProcessId(frame, out var owner);
            if (owner != processId) return false;
            workbook = ((dynamic)application).ActiveWorkbook;
            if (workbook is null ||
                !StringComparer.OrdinalIgnoreCase.Equals((string)((dynamic)workbook).FullName, expectedWorkbook))
                return false;

            ((dynamic)application).DisplayAlerts = false;
            ((dynamic)application).Visible = false;
            ((dynamic)workbook).ExportAsFixedFormat(0, pdf, IgnorePrintAreas: false, OpenAfterPublish: false);
            ((dynamic)workbook).Close(false);
            ((dynamic)application).Quit();
            return true;
        }
        finally
        {
            if (workbook is not null) Marshal.FinalReleaseComObject(workbook);
            if (application is not null) Marshal.FinalReleaseComObject(application);
            Marshal.FinalReleaseComObject(window);
        }
    }

    private static IntPtr FindWorkbookWindow(int processId)
    {
        IntPtr result = IntPtr.Zero;
        EnumWindows((frame, _) =>
        {
            GetWindowThreadProcessId(frame, out var owner);
            if (owner != processId) return true;
            EnumChildWindows(frame, (child, _) =>
            {
                var name = new StringBuilder(32);
                GetClassName(child, name, name.Capacity);
                if (name.ToString() != "EXCEL7") return true;
                GetWindowThreadProcessId(child, out var childOwner);
                if (childOwner != processId) return true;
                result = child;
                return false;
            }, IntPtr.Zero);
            return result == IntPtr.Zero;
        }, IntPtr.Zero);
        return result;
    }

    private static string? FindExcel()
    {
        const string keyName = @"Software\Microsoft\Windows\CurrentVersion\App Paths\excel.exe";
        try
        {
            foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
                foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
                {
                    using var root = RegistryKey.OpenBaseKey(hive, view);
                    using var key = root.OpenSubKey(keyName);
                    if (key?.GetValue(null) is string value && File.Exists(value.Trim('"'))) return value.Trim('"');
                }
        }
        catch (Exception error) when (error is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            Trace.TraceWarning("Excel report PDF registry lookup: {0}", error.GetType().Name);
        }
        return null;
    }

    private static void StopOwnedProcess(Process process)
    {
        try
        {
            if (process.HasExited) return;
            process.Kill();
            process.WaitForExit(3000);
        }
        catch (InvalidOperationException) { } // The dedicated process exited between the check and Kill.
    }

    private delegate bool VisitWindow(IntPtr handle, IntPtr state);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(VisitWindow visitor, IntPtr state);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr frame, VisitWindow visitor, IntPtr state);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr handle, StringBuilder name, int capacity);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr handle, out int processId);

    [DllImport("oleacc.dll")]
    private static extern int AccessibleObjectFromWindow(IntPtr handle, uint objectId, ref Guid interfaceId,
        [MarshalAs(UnmanagedType.Interface)] out object? result);
}
