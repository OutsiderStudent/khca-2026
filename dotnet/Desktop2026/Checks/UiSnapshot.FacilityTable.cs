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
            ArterialTable =>
            [
                "route=다로;from=가사거리;to=나사거리;length=420;limit=60;volume=900;lanes=2;heavy=5;cycle=140;green=62", "volume=760;lanes=2;heavy=5;cycle=140;green=62",
                "to=다사거리;length=380;volume=1010;lanes=2;heavy=4;cycle=140;green=58", "volume=840;lanes=2;heavy=4;cycle=140;green=58",
                "to=라사거리;length=510;delay=38.4", "delay=31.2",
                "to=마사거리;length=300;end=신호횡단보도;volume=880;lanes=2;heavy=5;cycle=140;green=80", "end=신호횡단보도;volume=700;lanes=2;heavy=5;cycle=140;green=80",
                "route=라로;from=바사거리;to=사사거리;length=600;limit=50;survey=212", "volume=520;lanes=2;heavy=6;cycle=120;green=50",
                "to=아사거리;length=450", "volume=560;lanes=2;heavy=6;cycle=120;green=46",
            ],
            PedestrianTable =>
            [
                "point=가상가 앞 보도;kind=보행자도로;width=3.5;curb=0.2;obstruction=0.9;people=420;target=C", "point=나역 2번 출구;width=4;curb=0.2;obstruction=1.4;people=2260;target=C",
                "point=다육교;kind=계단;width=2.4;obstruction=0.3;people=510;target=D", "point=라횡단보도;kind=대기공간;waiting=24;people=30;target=C",
                "point=마정류장;waiting=9;people=28",
            ],
            BicycleTable =>
            [
                "name=강변 가마을~나마을;way=양방;width=3;left=0.5;right=0.3;bike=120;pmd=18;walker=40;bikeMean=18.2;bikeDeviation=3.4;pmdMean=20.1;pmdDeviation=2.8;walkerMean=4.6;walkerDeviation=0.8", "bike=95;pmd=12;walker=30",
                "name=나마을~다공원;width=2.4;bike=210;pmd=35", "bike=180;pmd=20",
                "name=다공원~라학교;way=일방;width=1.8;bike=160;pmd=24", "",
            ],
            BicycleStreetTable =>
            [
                "route=다로;from=공원 입구;to=가사거리;length=420;speed=18;width=1.5;bike=90;pmd=20;signal=차량신호;cycle=140;green=62", "bike=70;pmd=15;signal=차량신호;cycle=140;green=62",
                "to=나사거리;length=380;width=1.5;bike=110;pmd=24;signal=횡단보도신호;cycle=140;green=40;crossing=20", "width=1.5;bike=80;pmd=18;signal=횡단보도신호;cycle=140;green=40;crossing=20",
                "to=다사거리;length=350;signal=없음", "signal=없음",
            ],
            TransitTable =>
            [
                "stop=가시청;route=101;bus=입석;onboard=22;boarding=9;alighting=4;headway=8;city=대도시;hours=18", "stop=나시장;route=101;bus=입석;headway=8;city=대도시;hours=18;onboard=27;boarding=14;alighting=6",
                "stop=다역;route=101;onboard=35;boarding=18;alighting=11", "stop=라터미널;route=9001;bus=좌석;city=대도시;onboard=20;boarding=11;alighting=2;headway=25;hours=16",
                "stop=마대학;route=9001;onboard=29;boarding=6;alighting=3",
            ],
            TransitStopTable =>
            [
                "stop=가시청;bus=입석;flow=단속류;bay=있음;berths=3;boarding=9;alighting=4;standing=있음;cycle=140;green=62", "stop=나시장;bus=입석;flow=단속류;bay=없음;length=36;boarding=14;alighting=6;cycle=140;green=58",
                "stop=다터미널;bus=좌석;flow=연속류;bay=있음;berths=4;boarding=11;alighting=2",
            ],
            ConnectorTable =>
            [
                "ic=가IC;region=지방;speed=100;type=유출;direction=→;lanes=3;rampLanes=1;rampSpeed=50;length=180;main=2650;ramp=360;middle=6",
                "type=유출;direction=←;lanes=3;rampLanes=1;rampSpeed=50;length=180;main=3120;ramp=520;middle=6",
                "type=유입;direction=→;rampLanes=1;length=250;distance=420;ramp=410;middle=6", "type=유입;direction=←;rampLanes=1;length=220;distance=460;ramp=330;middle=6",
                "ic=나JC;region=지방;speed=110;type=유출;direction=→;lanes=3;rampLanes=2;rampSpeed=60;length=300;secondLength=200;main=3900;ramp=1450;middle=12",
            ],
            WeavingTable =>
            [
                "ic=가IC;point=휴게소 출구~가IC;direction=→;region=지방;shape=본선–연결로;up=3;down=4;rampIn=2;rampOut=1;speed=100;length=450;main=2600;exit=420;entry=510;through=60;middle=9",
                "point=가IC~휴게소 입구;direction=←;up=3;down=3;rampIn=1;rampOut=1;length=520;main=2380;exit=460;entry=390;middle=8",
                "ic=나JC;point=나JC 집산로;direction=→;region=지방;shape=연결로–연결로;length=180;exit=520;entry=430;middle=11", "ic=다IC;point=다IC~라JC;direction=→;region=지방;speed=100;shape=본선–연결로;up=2;down=2;rampIn=1;rampOut=1;length=900;main=1500;exit=300;entry=280;middle=10",
            ],
            CorridorTable =>
            [
                "route=가나선;direction=상행;name=나JC 앞;type=기본구간;region=지방;length=3000;speed=100;lanes=3;main=5050;middle=6;phf=0.95", "name=나JC 유입;type=합류;rampLanes=1;rampSpeed=60;aux=250;entry=380",
                "name=나JC~가IC;type=기본구간;length=1500", "name=가IC 유출;type=분류;aux=250;exit=390", "name=가IC 안;type=기본구간;length=700", "name=가IC 유입;type=합류;aux=180;entry=1150", "name=가IC 뒤;type=기본구간;length=3000",
                "route=가나선;direction=하행;name=가IC 앞;type=기본구간;region=지방;length=2400;speed=100;lanes=3;main=4150;middle=9", "name=가IC 유출;type=분류;rampLanes=1;rampSpeed=50;aux=180;exit=420",
                "name=가IC 안;type=기본구간;length=650", "name=가IC 유입;type=합류;aux=250;entry=760", "name=가IC~나JC;type=기본구간;length=1800", "name=나JC 엇갈림;type=엇갈림;length=520;rampLanes=1;entry=210;exit=640", "name=나JC 뒤;type=기본구간;length=2100",
            ],
            _ => [],
        };
        return lines.Select(Row).ToArray();
    }

    // The result of the sheet and the table agree to the last digit that the table shows.
    internal static void RequireSheetFigures(IFacilityTableDocument document, FacilityTableView table)
    {
        // The later sizes show the detail page of an example.
        if (document.ResultTable is null) return;
        static double[] Numbers(string text) => System.Text.RegularExpressions.Regex.Matches(text, @"\d[\d,]*(\.\d+)?")
            .Select(match => double.Parse(match.Value.Replace(",", ""), System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        static bool Agrees(string shown, double number) => Numbers(shown) is [var value, ..] &&
            Math.Abs(value - number) < .999 * Math.Pow(10, -(System.Text.RegularExpressions.Regex.Match(shown, @"\.(\d+)").Groups[1].Length));
        for (var row = 0; row < table.Lines.Length; row++)
        {
            if (table.Lines[row] is not { Calculated: true, Grade: { } grade } line) continue;
            table.Select(row);
            var result = document.SectionSheet()!.Blocks.OfType<SheetResult>().Last().Text;
            var numbers = Numbers(result);
            if (!result.Contains(grade) || numbers.Length > 0 && !line.Metrics.Any(metric => numbers.Any(number => Agrees(metric.Value, number))))
                throw new InvalidOperationException($"{table.Table.Title} {line.Name} 표 {string.Join(" · ", line.Metrics)} {grade} / 분석지 {result}");
        }
        table.Select(0);
    }

    private static async Task CaptureTables(IFacilityTableDocument document, Action<string> capture)
    {
        foreach (var table in document.Tables.Views)
        {
            document.Tables.Show(table);
            var saved = table.Snapshot();
            try
            {
                table.LoadRows(TableSample(table.Table));
                await Task.Delay(300);
                RequireSheetFigures(document, table);
                capture(table.Table.Facility);
                table.ToggleDetails(2);
                table.CheckSections([0, 1]);
                await Task.Delay(300);
                capture(table.Table.Facility + "-details");
                table.ToggleDetails(2);
            }
            finally { table.LoadRows(saved); }
        }
    }
}
