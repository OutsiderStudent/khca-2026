using System.Globalization;
using Khcm.Calculations;

namespace Khcm.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("ko-KR");
        ApplicationConfiguration.Initialize();

        var database = Path.Combine(AppContext.BaseDirectory, AnalysisStandards.DefaultFileName);
        if (!File.Exists(database))
        {
            var legacyDatabase = Path.Combine(AppContext.BaseDirectory, "KHCM2019.db");
            if (File.Exists(legacyDatabase))
                database = legacyDatabase;
        }
        if (!File.Exists(database))
        {
            using var dialog = new OpenFileDialog
            {
                Title = "KHCM 2013 기준 DB 선택",
                Filter = "분석 기준 DB|*.db",
            };
            if (dialog.ShowDialog() != DialogResult.OK)
            {
                return;
            }
            database = dialog.FileName;
        }

        try
        {
            AnalysisStandards.UseDatabase(database);
            Application.Run(new AnalysisWindow(args.FirstOrDefault()));
        }
        catch (Exception error)
        {
            MessageBox.Show(DisplayText.WithoutLegacyBrand(error.Message), "KHCM 2013", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
