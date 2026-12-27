using System.Globalization;

namespace Khcm.Edition2026;

public static class TransitFiles
{
    internal const string Facility = "transit";
    private const string Header = "2026KHCS";
    private const string Label = "대중교통시설";
    public static bool IsTransit(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.ReadFacility(path) is Facility or TransitTable.Name;
        using var reader = File.OpenText(path);
        return reader.ReadLine()?.Trim() == Header && reader.ReadLine()?.Trim() == Label;
    }

    public static TransitInput Read(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.Read<TransitInput>(path, Facility, "대중교통");
        using var reader = File.OpenText(path);
        if (reader.ReadLine()?.Trim() != Header || reader.ReadLine()?.Trim() != Label)
            throw new InvalidDataException("공식 2026 KHCS 대중교통 파일인지 확인하세요.");
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('=');
            if (separator > 0 && !fields.TryAdd(line[..separator], line[(separator + 1)..]))
                throw new InvalidDataException("공식 대중교통 파일에 중복 항목이 있습니다.");
        }
        string Text(string key, string fallback = "") => fields.GetValueOrDefault(key, fallback);
        double Number(string key, double fallback = 0)
        {
            var text = Text(key);
            if (string.IsNullOrWhiteSpace(text)) return fallback;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value))
                return value;
            throw new InvalidDataException($"공식 대중교통 파일의 {key} 값을 확인하세요.");
        }
        static int Count(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value >= 0) return value;
            throw new InvalidDataException("대중교통 파일의 인원 또는 정차면 수를 확인하세요.");
        }
        int Integer(string key, string fallback = "0") => Count(Text(key, fallback));
        var count = Integer("STOPCOUNT");
        if (count > 60) throw new InvalidDataException("정류장은 60개까지 입력하세요.");
        var stops = new List<TransitStop>();
        for (var i = 1; i <= count; i++)
        {
            var line = Text($"STOP{i}", ",,");
            var last = line.LastIndexOf(',');
            var previous = last > 0 ? line.LastIndexOf(',', last - 1) : -1;
            if (previous < 0) throw new InvalidDataException($"{i}번 정류장 자료의 형식을 확인하세요.");
            var board = line[(previous + 1)..last];
            var alight = line[(last + 1)..];
            var boardBlank = string.IsNullOrWhiteSpace(board);
            var alightBlank = string.IsNullOrWhiteSpace(alight);
            stops.Add(new(line[..previous], Count(board), Count(alight), !boardBlank || !alightBlank)
            {
                BoardingBlank = boardBlank && !alightBlank,
                AlightingBlank = alightBlank && !boardBlank,
            });
        }
        var bus = Text("BusType") switch { "S" => TransitBus.Seated, "R" => TransitBus.Circular, _ => TransitBus.Standing };
        var vehicle = TransitAnalysis.StandardVehicle(bus);
        return new()
        {
            Name = Text("RouteName"), Bus = bus, Interrupted = Text("FlowType") != "C", Metro = Text("Region") != "S",
            DwellMode = Text("DwellMode") switch { "S" => TransitDwell.FromStops, "P" => TransitDwell.PeakAverage, _ => TransitDwell.Observed },
            Standees = Text("PeakStanding") switch { "Y" => TransitStandee.Present, "N" => TransitStandee.Absent, _ => TransitStandee.Automatic },
            TableClearance = Text("UseTableClearance") == "1", BusBay = Text("HasBusBay") == "1",
            BerthsFromLength = Text("UseLengthForBerth") == "1", Seats = Integer("SeatCount", vehicle.Seats.ToString(CultureInfo.InvariantCulture)),
            Onboard = Integer("Onboard"),
            Area = Number("VehArea", vehicle.Area), DoorTime = Number("DoorSec", vehicle.DoorTime),
            StandingArea = string.IsNullOrWhiteSpace(Text("StandArea")) ? null : Number("StandArea"),
            AlightRate = Number("AlightSec", 1.5), Card = Number("FareCard"), ExactCash = Number("FareNoChange"), ChangeCash = Number("FareChange"),
            Headway = Number("Headway"), RouteCount = Integer("RouteCount", "1"), FirstBus = Text("FirstBus"),
            LastBus = Text("LastBus"), OperatingHours = Number("OperHours"),
            OperatingHoursBlank = string.IsNullOrWhiteSpace(Text("OperHours")), PeakBoarding = Integer("PeakBoard"),
            PeakAlighting = Integer("PeakAlight"), ObservedDwell = Number("Dwell"), Clearance = Number("Clearance"), GreenRatio = Number("GreenRatio"),
            QueuePercentage = Number("Queue"), StopLength = Number("StopLength"), BerthLength = Number("BerthLength", 12),
            Berths = Integer("Berth", "1"), PassengersPerBus = Number("Passengers"), TargetStop = Integer("TARGETSTOP"), Stops = stops,
        };
    }

    public static void Write(string path, TransitInput input) => FacilityProject.Write(path, Facility, input);

    public static void WriteOfficial(string path, TransitInput input)
    {
        if (!string.Equals(Path.GetExtension(path), ".khcs", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("KHCS 파일은 .khcs 확장자로 저장하세요.");
        _ = TransitAnalysis.CalculateBetaComparison(input);
        if (input.TargetStop > input.Stops.Count)
            throw new InvalidDataException("지정한 대상 정류장이 정류장 목록에 없습니다. KHCS 내보내기 전에 대상을 선택하거나 자동으로 변경하세요. 원래 번호는 .khcm26에 저장할 수 있습니다.");
        if (input.PassengersPerBus != Math.Truncate(input.PassengersPerBus))
            throw new InvalidDataException("KHCS 베타에서 재저장하면 소수로 입력한 차량당 승객 수가 지워집니다. KHCS로 내보낼 때는 정수를 입력하세요. 소수 원본은 .khcm26에 저장할 수 있습니다.");
        static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);
        static string Flag(bool value) => value ? "1" : "0";
        static string SingleLine(string value) => value.Contains('\n') || value.Contains('\r')
            ? throw new InvalidDataException("노선명, 정류장명 및 시각을 한 줄로 입력하세요.") : value;
        var bus = input.Bus switch { TransitBus.Seated => "S", TransitBus.Circular => "R", _ => "U" };
        var dwell = input.DwellMode switch { TransitDwell.FromStops => "S", TransitDwell.PeakAverage => "P", _ => "D" };
        var standing = input.Standees switch { TransitStandee.Present => "Y", TransitStandee.Absent => "N", _ => "A" };
        var hours = input.OperatingHoursBlank && input.OperatingHours == 0 ? "" : FacilityProject.KhcsDecimal(input.OperatingHours);
        var lines = new List<string>
        {
            Header, Label, "FMT=2", $"BusType={bus}", $"FlowType={(input.Interrupted ? "I" : "C")}", $"Region={(input.Metro ? "M" : "S")}",
            $"DwellMode={dwell}", $"PeakStanding={standing}", $"UseTableClearance={Flag(input.TableClearance)}", $"HasBusBay={Flag(input.BusBay)}",
            $"UseLengthForBerth={Flag(input.BerthsFromLength)}", $"RouteName={SingleLine(input.Name)}", $"VehArea={Number(input.Area)}",
            $"StandArea={Number(input.StandingArea ?? TransitAnalysis.StandardVehicle(input.Bus).StandingArea)}", $"SeatCount={Number(input.Seats)}",
            $"DoorSec={Number(input.DoorTime)}", $"AlightSec={Number(input.AlightRate)}", $"FareCard={Number(input.Card)}",
            $"FareNoChange={Number(input.ExactCash)}", $"FareChange={Number(input.ChangeCash)}", $"Onboard={Number(input.Onboard)}",
            $"Headway={Number(input.Headway)}", $"RouteCount={Number(input.RouteCount)}", $"FirstBus={SingleLine(input.FirstBus)}",
            $"LastBus={SingleLine(input.LastBus)}", $"OperHours={hours}", $"PeakBoard={Number(input.PeakBoarding)}",
            $"PeakAlight={Number(input.PeakAlighting)}", $"Dwell={Number(input.ObservedDwell)}", $"Clearance={Number(input.Clearance)}",
            $"GreenRatio={Number(input.GreenRatio)}", $"Queue={Number(input.QueuePercentage)}", $"StopLength={Number(input.StopLength)}",
            $"BerthLength={Number(input.BerthLength)}", $"Berth={Number(input.Berths)}", $"Passengers={Number(input.PassengersPerBus)}",
            $"STOPCOUNT={input.Stops.Count}",
        };
        for (var index = 0; index < input.Stops.Count; index++)
        {
            var stop = input.Stops[index];
            var boarding = stop.Included && !stop.BoardingBlank ? Number(stop.Boarding) : "";
            var alighting = stop.Included && !stop.AlightingBlank ? Number(stop.Alighting) : "";
            lines.Add($"STOP{index + 1}={SingleLine(stop.Name)},{boarding},{alighting}");
        }
        lines.Add($"TARGETSTOP={input.TargetStop}");
        FacilityProject.WriteOfficial(path, lines);
    }
}
