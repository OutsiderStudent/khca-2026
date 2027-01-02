using System.Globalization;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Edition2026;

// First 23 fields follow the visible column order. Computed cells are never serialized.
public enum SectionField
{
    Number, Route, Segment, Road, Area, Lanes, Flow, Design, Cycle, Green, Length, Signals,
    Daily, K, D, Hour, Phf, Middle, Peak, Ratio, Density, Speed, Grade,
    Light, Heavy, Width, Clearance, Obstacle, Slope, SlopeLength, Tunnel, Other, Bend, Hill, Access, Maximum,
    OpenLanes, WorkLength // work zone of a freeway section
}

public sealed class SectionRow : Dictionary<SectionField, string>
{
    public const int Limit = 150;
    public static readonly SectionField[] Inherited = [Road, Area, Lanes, Flow, Design];
    public static readonly string[] Labels = ["번호","노선","구간","도로구분","지역","차로수","종류","설계속도",
        "주기","녹색","길이","신호 수","일교통량","K","D","시간교통량","PHF","중차량","첨두교통류율","V/c","밀도","통행속도","서비스수준",
        "소형 (%)","대형 (%)","차로폭 (m)","측방여유 (m)","장애물","종단경사 (%)","경사 길이 (m)","터널 연장 (m)","기타 보정계수",
        "굴곡도 (°/km)","경사도 (m/km)","유출입 지점수","관측 최대속도 (km/h)",
        "공사 개방차로 (편도)","공사 연장 (km)"];
    public SectionRow() { }
    public SectionRow(SectionRow source) : base(source) { }
    public string Text(SectionField f) => this.GetValueOrDefault(f) ?? "";
    public decimal Value(SectionField f) => TryNumber(Text(f), out var n) ? n : 0;
    public bool HasTraffic => ContainsKey(Hour) || ContainsKey(Daily);
    public bool Continues => !ContainsKey(Route) && (ContainsKey(Segment) || HasTraffic);
    public bool WorkZone => ContainsKey(OpenLanes) || ContainsKey(WorkLength);
    public bool Interrupted => Text(Flow) == "단속류";
    public bool Unused(SectionField f) => f switch
    {
        K or D => ContainsKey(Hour),
        Cycle or Green or Length or Signals or Speed or Bend or Hill or Access or Maximum => Text(Flow) == "연속류",
        Density or Slope or SlopeLength or Other => Interrupted,
        _ => false
    };

    public static string[] Choices(SectionField f) => f switch
    {
        Road => ["일반국도","지방도","시가지도로","고속국도"],
        Area => ["도시","지방","관광"],
        Lanes => ["4","6","8","10","12"],
        Flow => ["연속류","단속류"],
        Obstacle => ["한쪽","양쪽"],
        OpenLanes => ["1","2","3"],
        _ => []
    };

    private static bool TryNumber(string text, out decimal n) =>
        decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out n);

    public static bool Normalize(SectionField f, string input, out string text)
    {
        text = input.Trim();
        if (!Enum.IsDefined(f) || f == Number || f is >= Peak and <= Grade) return false;
        if (text == "" || f is Route or Segment) return true;
        var list = Choices(f);
        if (list.Length > 0) return list.Contains(text);
        bool percent = text.EndsWith('%');
        if (percent && f is not (K or D or Phf or Light or Middle or Heavy or Slope)) return false;
        var numeric = percent ? text[..^1].Trim() : text;
        if (numeric.Contains(',') && !System.Text.RegularExpressions.Regex.IsMatch(numeric, @"^\d{1,3}(,\d{3})+(\.\d+)?$")) return false;
        if (!TryNumber(numeric.Replace(",", ""), out var value)) return false;
        if (percent && f is K or D or Phf) value /= 100;
        var (min, max) = Range(f);
        text = value.ToString("0.############################", CultureInfo.InvariantCulture);
        return value >= min && value <= max && (f is not (Access or Signals) || decimal.Truncate(value) == value);
    }

    // Shown with a refused entry.
    public static string Accepted(SectionField f)
    {
        if (Choices(f) is { Length: > 0 } list) return string.Join(", ", list.Where(item => item != "고속국도"));
        var (min, max) = Range(f);
        return $"{min:#,0.####}~{max:#,0.####}{(f is Access or Signals ? " 정수" : "")}";
    }

    private static (decimal Min, decimal Max) Range(SectionField f) => f switch
        {
            Design => (40,140), Cycle => (20,400), Green => (1,400), Length => (.01m,300), Signals => (0,200),
            Daily => (0,500000), Hour => (0,30000), K => (.01m,1), D => (.5m,1), Phf => (.25m,1),
            Light or Middle or Heavy => (0,100), Width => (2.75m,10), Clearance => (0,20), Slope => (0,30),
            SlopeLength => (0,20000), Tunnel => (0,30000), Other => (.1m,1), Maximum => (1,150), WorkLength => (.01m,100),
            _ => (0,1000)
        };

    public bool Put(SectionField field, string input)
    {
        if (!Normalize(field, input, out var text)) return false;
        if (text.Length == 0) Remove(field);
        else this[field] = text;
        return true;
    }

    public SectionRow Resolve(SectionRow? above)
    {
        var row = new SectionRow(this);
        if (Continues && above != null)
            foreach (var field in Inherited)
                if (above.TryGetValue(field, out var value)) row.TryAdd(field, value);
        return row;
    }

    // Spreadsheet columns J and Q contain formula results. A blank P means use AADT.
    public int PasteSheet(string[] cells, SectionRow? above, SectionLayout? layout=null, Action<SectionField>? refused=null)
    {
        layout ??= SectionLayout.Multilane;
        SectionField?[] map = [Route,Segment,Road,Area,Lanes,Flow,Design,Cycle,Green,null,Length,Signals,Daily,K,D,Hour,null,Phf,Middle];
        int rejected = 0;
        for (int i = 0; i < map.Length; i++)
        {
            if (map[i] is not { } f || !layout.Accepts(f)) continue;
            var value = cells[i].Trim();
            if (f == Road && value == "고속국도" || !Put(f, value)) { rejected++; refused?.Invoke(f); continue; }
            if (!ContainsKey(Route) && Inherited.Contains(f) && Text(f) == above?.Text(f)) Remove(f);
        }
        return rejected;
    }
}
