using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    // The names and volumes are made up for the pictures.
    internal static TableRow[] TableSample(FacilityTable table)
    {
        TableRow Row(string text)
        {
            var row = new TableRow();
            foreach (var cell in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var parts = cell.Split('=');
                if (!table.Column(parts[0]).Normalize(parts[1], out var value)) throw new InvalidOperationException($"{table.Title} 견본 {cell}");
                row[parts[0]] = value;
            }
            return row;
        }
        string[] lines = table switch
        {
            TwoLaneTable =>
            [
                "route=지방도 나호선;from=가마을;to=나마을;region=지방;passing=40;daily=3300;middle=6", "passing=40",
                "to=다마을;passing=20;hour=410;phf=0.9;middle=8", "passing=20;hour=365;phf=0.9",
                "to=라고개;slope=5;slopeLength=1200;hour=385;phf=0.9;middle=8", "passing=0;hour=340",
                "to=마마을;passing=60;hour=290;middle=7", "passing=60;hour=255",
                "route=국도 다호선;from=바삼거리;to=사교차로;region=도시;passing=0;hour=690;phf=0.92;middle=9", "passing=0;hour=540;phf=0.92",
                "to=아교차로;passing=20;hour=820;phf=0.94;middle=10", "passing=20;hour=610;phf=0.92",
                "to=자터널;slope=4;slopeLength=900;hour=760;phf=0.92;middle=12;width=3.25;clearance=1", "passing=0;hour=590;phf=0.9",
                "to=차마을", "",
            ],
            _ => [],
        };
        return lines.Select(Row).ToArray();
    }

    private static async Task CaptureTables(IFacilityTableDocument document, Action<string> capture)
    {
        foreach (var table in document.Tables)
        {
            var saved = table.Snapshot();
            try
            {
                table.LoadRows(TableSample(table.Table));
                await Task.Delay(300);
                capture("table");
                table.ToggleDetails(4);
                table.CheckSections([0, 3]);
                await Task.Delay(300);
                capture("table-details");
                table.ToggleDetails(4);
            }
            finally { table.LoadRows(saved); }
        }
    }
}
