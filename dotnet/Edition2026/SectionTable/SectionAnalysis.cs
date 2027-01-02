using static Khcm.Edition2026.SectionField;
using static Khcm.Edition2026.ResultMeasure;

namespace Khcm.Edition2026;

public sealed record SectionResult(double Fhv, double PeakFlow, double Capacity, double Vc, double? DensityValue,
    double? TravelSpeed, string Los, string? Reference, decimal? GreenRatio, int AppliedSpeed)
{
    public string[] Display => [ResultNumber.Format(Fhv, 2, Supply), ResultNumber.Format(PeakFlow, 0, LowerInclusive),
        ResultNumber.Format(Capacity, 0, Supply), ResultNumber.Format(Vc, 2, LowerInclusive),
        ResultNumber.Format(DensityValue, 1, LowerInclusive, missing: TravelSpeed == null && Reference == null ? "–" : ""),
        ResultNumber.Format(TravelSpeed, 1, Supply, missing: ""), Reference == null ? Los : $"참고 {Los}"];
}

public sealed class SectionAnalysis
{
    public SectionRow Applied { get; }
    public SectionResult? Result { get; }
    public List<SectionField> Missing { get; } = [];
    public string Message { get; } = "";
    public decimal? Volume { get; }
    public bool Invalid => Result == null && (Applied.HasTraffic || Missing.Count != 0);
    public SectionAnalysis(SectionRow source, SectionRow? above = null, SectionLayout? layout = null)
    {
        var row = Applied = (layout ?? SectionLayout.Multilane).Resolve(source,above);
        decimal N(SectionField f) => row.Value(f);
        var highway = row.Text(Road) == "고속국도";
        if (row.ContainsKey(Area))
        {
            var urban = row.Text(Area) == "도시";
            if (row.ContainsKey(Road)) row.TryAdd(K, urban ? "0.10" : highway || row.Text(Area) == "관광" ? "0.14" : "0.12");
            row.TryAdd(D, urban ? "0.60" : "0.65");
            row.TryAdd(Phf, urban ? "0.90" : "0.95");
        }
        row.TryAdd(Width,"3.5");
        row.TryAdd(Clearance,"1.5");
        row.TryAdd(Obstacle,highway ? "한쪽" : "양쪽");
        row.TryAdd(Other,"1");
        if (!row.HasTraffic)
        {
            // Values that only matter with a volume show that the row was started, so its empty volume is an open input.
            if (source.Keys.Any(f => f is Middle or K or D or Phf or Cycle or Green or Length or Signals))
            {
                Missing.Add(Daily);
                Message = "일교통량이나 시간교통량을 넣으세요.";
            }
            return;
        }
        if (highway && row.Interrupted)
        {
            if (!row.ContainsKey(Lanes))
            {
                Missing.Add(Lanes);
                Message = "차로수를 넣으세요";
            }
            else Message = "고속국도는 종류를 연속류로 고르세요";
            return;
        }
        foreach (var (f, text) in source)
            if (!row.Unused(f) && (!SectionRow.Normalize(f, text, out var normalized) || normalized == ""))
            { Message = "허용 범위와 입력 형식을 확인하세요."; return; }
        Volume = row.ContainsKey(Hour) ? N(Hour) : row.ContainsKey(K) && row.ContainsKey(D) ? N(Daily)*N(K)*N(D) : null;
        void Need(SectionField field) { if (!row.ContainsKey(field)) Missing.Add(field); }
        foreach (var field in SectionRow.Inherited) Need(field);
        Need(Middle);
        var noSignal = row.ContainsKey(Signals) && N(Signals) == 0;
        if (row.Interrupted && !noSignal) { Need(Cycle); Need(Green); }
        if (!row.Interrupted && N(Slope) >= 2) Need(SlopeLength);
        if (row.WorkZone) { Need(OpenLanes); Need(WorkLength); }
        bool blocked = Missing.Count != 0;
        if (row.Interrupted) { Need(Length); Need(Signals); }
        if (blocked)
        {
            var labels = string.Join(", ", Missing.Select(f => SectionRow.Labels[(int)f]));
            Message = row.Interrupted && !noSignal && (!row.ContainsKey(Cycle) || !row.ContainsKey(Green))
                ? $"단속류에 필요한 {labels}를 넣으세요." : $"{labels} 입력이 필요합니다.";
            return;
        }
        if (N(Light)+N(Middle)+N(Heavy)>100) { Message = "소형·중형·대형 합은 100% 이하여야 합니다."; return; }
        var design = N(Design);
        var lanes = (int)N(Lanes)/2;
        var volume = Volume!.Value;
        if (row.WorkZone && (lanes > 4 || N(OpenLanes) >= lanes))
        { Message = "공사구간은 왕복 4~8차로이며 개방차로는 편도 차로수보다 적어야 합니다(표 2-14)."; return; }
        var peak = (double)volume/(double)N(Phf);
        var fhv = HighwayAnalysis.HeavyVehicles(row.Interrupted ? 0 : N(Slope), N(SlopeLength), N(Light), N(Middle), N(Heavy)).Factor;
        var tunnel = N(Tunnel)>0 ? HighwayAnalysis.TunnelLengthFactor(N(Tunnel)) : 1;
        if (!row.Interrupted)
        {
            if (design < 80) { Message = layout?.IsFreeway==true ? "고속도로는 설계속도 80 이상만 분석합니다." : "연속류는 설계속도 80 이상만 분석합니다."; return; }
            int speed = design >= 120 ? 120 : design >= 100 ? 100 : 80;
            var width = HighwayAnalysis.WidthFactor(new HighwayInput { LaneWidth=N(Width), MedianClearance=N(Clearance),
                ShoulderClearance=N(Clearance), Obstacle=row.Text(Obstacle)=="양쪽" ? HighwayObstacle.Both : HighwayObstacle.Shoulder }, lanes);
            var capacity = row.WorkZone
                ? HighwayAnalysis.WorkLaneCapacity(speed)*(double)N(OpenLanes)*width*fhv*tunnel*(double)N(Other)*
                    HighwayAnalysis.WorkClosureFactor(lanes,(int)N(OpenLanes))*HighwayAnalysis.WorkLengthFactor(speed,N(WorkLength))
                : HighwayAnalysis.BasicLaneCapacity(speed)*lanes*width*fhv*tunnel*(double)N(Other);
            var traffic = HighwayAnalysis.EvaluateTraffic((double)volume,peak,capacity,(speed-80)/20);
            if (speed != design) Message = $"설계속도 {design}→{speed} 적용";
            if (traffic.VolumeCapacityRatio>1) Message += " 용량 초과. 차로 추가나 교통량 분산을 검토하세요.";
            Result = new(fhv,peak,capacity,traffic.VolumeCapacityRatio,traffic.VolumeCapacityRatio>1 ? null : traffic.Density,
                null,traffic.Grade,null,null,speed);
            return;
        }
        var length = N(Length);
        int signals = (int)N(Signals);
        if (noSignal)
        {
            if (design >= 80) Message = "신호가 없으면 종류를 연속류로 바꾸세요";
            else if (length == 0) { Message = "구간 길이를 넣으세요"; }
            else if (design < 70) Message = "신호가 없는 단속류는 설계속도 70 이상만 분석합니다";
            if (Message.Length > 0) return;
        }
        if (row.Interrupted && N(Green)>N(Cycle) && row.ContainsKey(Cycle))
        { Message = "직진 녹색이 주기보다 깁니다."; return; }
        decimal? gc = noSignal ? null : (N(Green)-.3m)/N(Cycle);
        string? reason = gc < .60m ? "g/C 0.6 미만, 대략적인 용량만 참고" :
            design is <70 or >80 ? "설계속도 70~80만 정식 판정" :
            length == 0 || !row.ContainsKey(Signals) ? "구간 길이와 신호 수를 넣으면 정식 판정" :
            3*signals > length ? $"신호 간격 {length/signals:F1}km, 도시부 간선도로에서 판정" : null;
        var supply = (double)(gc*2200 ?? 2000)*lanes*fhv*tunnel;
        var ratio = HighwayAnalysis.CapacityRatio(peak,supply);
        int speedClass = design < 80 ? 70 : 80;
        if (reason != null)
        {
            Message = reason;
            var band = ResultNumber.Band(ratio,[.20,.45,.70,.85,1],LowerInclusive);
            Result = new(fhv,peak,supply,ratio,null,null,"ABCDEF"[band].ToString(),reason,gc,speedClass);
            return;
        }
        var segment = new MultilaneSegment(row.Text(Segment),length,lanes,volume,(int)N(Access),N(Bend),N(Hill),
            signals,gc ?? 1,N(Cycle),row.ContainsKey(Maximum) ? N(Maximum) : null,N(Tunnel));
        var evaluated = MultilaneAnalysis.SectionSpeed(new MultilaneInput { DesignSpeed=speedClass, Phf=N(Phf),
            LaneWidth=N(Width),Shoulder=N(Clearance) },segment,(double)(N(Middle)+N(Heavy))/100,fhv);
        Result = new(fhv,peak,supply,ratio,null,evaluated.Speed,evaluated.Los,null,gc,speedClass);
    }
}
