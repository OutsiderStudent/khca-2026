using System.Text;
using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

// A report made from a table row must carry the numbers the table shows, whichever optional values are filled.
internal static class SectionReportChecks
{
    internal static void Run(SectionLayout layout,string folder)
    {
        var random=new Random(2026);
        string Pick(params string[] values)=>values[random.Next(values.Length)];
        int compared=0,references=0;
        for(int i=0;i<4000;i++)
        {
            bool interrupted=!layout.IsFreeway && i%2==1;
            var row=new SectionRow { [Road]=layout.IsFreeway ? "고속국도" : Pick("일반국도","지방도","시가지도로"),
                [Area]=Pick("도시","지방","관광"), [Lanes]=layout.IsFreeway ? Pick("4","6","8","10") : Pick("4","6","8","10","12"),
                [Flow]=interrupted ? "단속류" : "연속류", [Design]=interrupted ? Pick("70","75","80") : Pick("80","90","100","110","120"),
                [Hour]=random.Next(200,9000).ToString(), [Middle]=random.Next(0,40).ToString() };
            void Maybe(SectionField field,params string[] values) { if(random.Next(2)==0) row.Put(field,Pick(values)); }
            Maybe(Phf,"0.85","0.92","1");
            Maybe(Light,"3","12"); Maybe(Heavy,"2","9");
            Maybe(Width,"3","3.25","3.4","2.9","3.6"); Maybe(Clearance,"0","0.5","0.7","1","2");
            Maybe(Obstacle,"한쪽","양쪽"); Maybe(Tunnel,"800","1500","2500");
            if(interrupted)
            {
                row.Put(Length,Pick("4","7.2","15","250"));
                row.Put(Signals,row.Text(Design)=="70" ? Pick("0","1") : "1");
                if(row.Text(Signals)!="0") { row.Put(Cycle,Pick("120","150")); row.Put(Green,Pick("76","100","112")); }
                Maybe(Bend,"15","70"); Maybe(Hill,"8","55"); Maybe(Access,"3","60"); Maybe(Maximum,"82");
            }
            else
            {
                Maybe(Other,"0.93","0.5");
                if(layout.IsFreeway && i%3==0 && row.Value(Lanes)<=8) { row.Put(OpenLanes,"1"); row.Put(WorkLength,Pick("2","6")); }
                if(random.Next(2)==0) { row.Put(Slope,Pick("1.5","3","5")); row.Put(SlopeLength,Pick("400","1200")); }
            }
            var analysis=new SectionAnalysis(row,null,layout);
            if(analysis.Result==null) throw new InvalidDataException("분석지 대조 · 계산되지 않은 시험 행: "+analysis.Message);
            string label=string.Join(", ",row.Select(pair=>$"{pair.Key}={pair.Value}"));
            if(analysis.Result.Reference!=null)
            {
                references++;
                try { SectionReport.Multilane(analysis,""); }
                catch(InvalidDataException error) when(error.Message.StartsWith("참고 등급")) { continue; }
                throw new InvalidDataException("분석지 대조 · 참고 등급 분석지: "+label);
            }
            try
            {
                if(layout.IsFreeway) SectionReport.Freeway(analysis,"노선");
                else SectionReport.Multilane(analysis,"노선");
            }
            catch(InvalidDataException error) { throw new InvalidDataException($"분석지 대조 · {error.Message} · {label}"); }
            compared++;
        }
        if(compared<2000 || !layout.IsFreeway && references==0) throw new InvalidDataException($"분석지 대조 표본 {compared}/{references}");

        var path=Path.Combine(folder,"table-terms.khca26");
        if(layout.IsFreeway) HighwayFiles.Write(path,HighwayExamples.Load(1) with { OtherFactor=.5m });
        else MultilaneFiles.Write(path,MultilaneExamples.Load(1) with { Table=new(HighwayObstacle.Both,1,1,0,0,.5m) });
        var text=File.ReadAllText(path,Encoding.UTF8);
        if(text.Contains("otherFactor",StringComparison.OrdinalIgnoreCase) || text.Contains("\"table\"",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("분석지 전용 값이 프로젝트 파일에 저장되었습니다.");
    }
}
