using System.Globalization;
using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

internal static class FreewaySectionChecks
{
    private static readonly SectionLayout Freeway=SectionLayout.Freeway;

    private static void Require(bool condition,string message)
    {
        if(!condition) throw new InvalidDataException($"고속도로 분석표 · {message}");
    }

    private static void CheckHighwayGuidance()
    {
        var row=new SectionRow { [Road]="고속국도",[Area]="지방",[Lanes]="4",[Flow]="연속류",
            [Design]="70",[Daily]="20000",[Middle]="10" };
        var slow=new SectionAnalysis(row,layout:Freeway);
        Require(slow.Result==null && slow.Message=="고속도로는 설계속도 80 이상만 분석합니다.","70km/h 안내");
        row[Flow]="단속류";
        row[Design]="100";
        row[Cycle]="150";
        row[Green]="105";
        row[Length]="8";
        void Interrupted()
        {
            var a=new SectionAnalysis(row);
            Require(a.Result==null && a.Message=="고속국도는 종류를 연속류로 고르세요","고속국도 단속류 우선 안내");
        }
        Interrupted();
        row[Design]="70";
        row[Signals]="0";
        row.Remove(Cycle);
        row.Remove(Green);
        Interrupted();
        row[Flow]="연속류";
        row[Design]="100";
        row[Signals]="2";
        var values=new SectionAnalysis(row).Result?.Display;
        Require(values!=null && values[3]=="0.46" && values[4]=="10.2" && values[6]=="C","신호 2개 연속류");
    }

    internal static void Run(string folder)
    {
        var rows=SectionSamples.Highway();
        SectionWorkbookChecks.RoundTrip(folder,rows,Freeway);
        SectionReportChecks.Run(Freeway,folder);
        string[] expected=[
            "3458|3640|4150|0.88|22.5|E", "4186|4407|4150|1.07|–|F",
            "4758|5009|5756|0.88|22.2|E", "4732|5144|6478|0.80|18.0|D",
            "5880|6534|8421|0.78|18.4|D", "3900|4334|7108|0.61|14.9|D",
            "고속도로는 설계속도 80 이상만 분석합니다."
        ];
        var failures=new List<string>();
        var culture=CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            CheckHighwayGuidance();
            SectionRow? above=null;
            for(int i=0;i<rows.Length;i++)
            {
                var a=new SectionAnalysis(rows[i],above,Freeway);
                above=a.Applied;
                var v=a.Result?.Display;
                var actual=v==null ? a.Message : $"{a.Volume:N0}|{v[1]}|{v[2]}|{v[3]}|{v[4]}|{v[6]}".Replace(",","");
                if(actual!=expected[i]) failures.Add($"v26 {i+1}행 {actual} (기대 {expected[i]})");
                if(i is 4 or 5) Require(a.Message==(i==4 ? "설계속도 110→100 적용" : "설계속도 90→80 적용"),"속도 안내");
                if(i==5)
                {
                    var detail=FreewaySectionProject.ToDetail(a,"나고속도로");
                    Require(detail is { RouteName:"나고속도로", Name:"사IC~아JC", Lanes:4, DesignSpeed:80,
                        Volume:3900, Tunnel:true, TunnelLengthM:1500, MiddlePercent:10, Phf:.90m },"상세 입력 복사");
                }
            }
        }
        finally { CultureInfo.CurrentCulture=culture; }
        var twelve=new SectionAnalysis(new SectionRow(rows[0]) { [Lanes]="12" },null,Freeway);
        Require(twelve.Result!=null,"왕복 12차로 표 계산");
        try { FreewaySectionProject.ToDetail(twelve,""); throw new InvalidOperationException("12차로 상세 복사"); }
        catch(InvalidDataException error) when(error.Message.Contains("5차로")) { }

        var path=Path.Combine(folder,"sections.khca26");
        var old=Path.Combine(folder,"basic.khca26");
        var input=HighwayExamples.Load(1);
        HighwayFiles.Write(old,input);
        new FreewaySectionProject(input,[new()]).Save(path);
        Require(File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(old)) &&
            FreewaySectionProject.Open(old).Rows.Length==0,"빈 표 기존 형식");
        new FreewaySectionProject(input,rows).Save(path);
        var reopened=FreewaySectionProject.Open(path);
        Require(FreewaySectionProject.IsTable(path) && HighwayFiles.IsHighway(path) && reopened.Detail==input &&
            reopened.Rows.Length==rows.Length && reopened.Rows.Zip(rows).All(pair=>pair.First.SequenceEqual(pair.Second)),
            "직접 입력과 상세 입력 저장 왕복");
        CheckPaste();
        CheckExamples(folder);
        Require(failures.Count==0,string.Join(Environment.NewLine,failures));
    }

    private static SectionAnalysis[] Analyze(SectionRow[] rows)
    {
        var found=new List<SectionAnalysis>();
        foreach(var row in rows) found.Add(new(row,found.LastOrDefault()?.Applied,Freeway));
        return found.ToArray();
    }

    // Every handbook example opens in the table with the figures of the original input.
    private static void CheckExamples(string folder)
    {
        string Shown(int number)=>string.Join(" ",Analyze(FreewaySectionProject.ExampleRows(number)).Select(a=>a.Result?.Los ?? a.Message));
        foreach(int n in new[]{1,2,5,6})
        {
            var row=FreewaySectionProject.FromDetail(HighwayExamples.Load(n));
            var original=HighwayAnalysis.Calculate(HighwayExamples.Load(n));
            Require(row!=null && Shown(n)==original.Grade,$"편람 예제 {n} 한 구간으로 열기");
            SectionReport.Freeway(Analyze([row!])[0],"");
        }
        Require(Shown(3)=="C D D D D D E",$"편람 예제 3 확장 시기 5.6년 · {Shown(3)}");
        Require(Shown(4)=="F D C",$"편람 예제 4 편도 4차로 · {Shown(4)}");

        var work=FreewaySectionProject.ExampleRows(6)[0];
        string Problem(SectionField field,string? value)
        {
            var row=new SectionRow(work);
            if(value==null) row.Remove(field); else row[field]=value;
            var a=Analyze([row])[0];
            Require(a.Result==null,$"공사 조건 {field}={value}");
            return a.Message;
        }
        Require(Problem(WorkLength,null).Contains("공사 연장") && Problem(OpenLanes,null).Contains("공사 개방차로") &&
            Problem(OpenLanes,"3").Contains("표 2-14") && Problem(Lanes,"10").Contains("표 2-14"),"공사 조건 안내");
        var path=Path.Combine(folder,"work.khca26");
        new FreewaySectionProject(HighwayExamples.Load(6),[work]).Save(path);
        Require(FreewaySectionProject.Open(path).Rows[0].SequenceEqual(work),"공사 조건 저장 왕복");
        var old=Path.Combine(folder,"work-detail.khca26");
        HighwayFiles.Write(old,HighwayExamples.Load(6));
        Require(Math.Abs(CorridorFiles.ImportSpillbackCapacity(path)-CorridorFiles.ImportSpillbackCapacity(old))<1e-6m,"종합분석 공사구간 용량");
        var copied=new List<SectionRow> { new() };
        var data=SectionClipboard.Copy([work],Enumerable.Range(1,Freeway.FirstResult-1).Select(c=>(0,c)),Freeway);
        Require(SectionClipboard.Paste(copied,[(0,1)],"",data,[],Freeway)==0 && copied[0].Value(OpenLanes)==2 && copied[0].Value(WorkLength)==6,"공사 조건 복사");
        try { SectionWorkbook.Save(Path.Combine(folder,"work.xlsx"),[work],Freeway); throw new InvalidOperationException("공사 구간 엑셀 저장"); }
        catch(InvalidDataException error) when(error.Message.Contains("공사 칸")) { }
        foreach(var other in new[]{ HighwayExamples.Load(1) with { Night=true }, HighwayExamples.Load(1) with { Bridge=true },
            HighwayExamples.Load(1) with { Weather=HighwayWeather.RainLight }, HighwayExamples.Load(3), HighwayExamples.Load(4) })
            Require(FreewaySectionProject.FromDetail(other)==null,"표에 없는 조건은 상세 화면");
    }

    private static void CheckPaste()
    {
        string SheetLine(string prefix)=>prefix.Replace('|','\t')+"\t100\t75\t무시\t5\t1\t20000\t\t\t\t무시\t\t8";
        string sheet=string.Join("\n",new[]{
            SheetLine("가|A|고속국도|지방|4|연속류|100"),
            SheetLine("|B|||||"),
            SheetLine("나|C|일반국도|도시|6|단속류|70"),
            SheetLine("|D|||||"),
            SheetLine("다|E|고속국도|관광|8|단속류|100"),
            SheetLine("|F||||연속류|"),
            new string('\t',18),
            SheetLine("라|G|고속국도|지방|4|연속류|80")
        });
        List<SectionRow> highways=[], roads=[];
        string notice="";
        Require(SectionClipboard.Paste(highways,[(0,1)],sheet,null,[],Freeway,s=>notice=s)==0 &&
            notice.Contains("2개") && notice.Contains("단속류") &&
            string.Join(",",highways.Select(row=>row.Text(Segment)))=="A,B,F,,G" &&
            highways.All(r=>r.Keys.All(Freeway.Accepts)) && highways[2].Text(Route)=="다" &&
            highways[2].Text(Area)=="관광" && highways[2].Value(Lanes)==8 && highways[3].Count==0,
            "혼합 시트 · 고속국도 필터와 원본 상속");
        Require(SectionClipboard.Paste(roads,[(0,1)],sheet,null,[],SectionLayout.Multilane,s=>notice=s)==0 &&
            notice.Contains("5개") && string.Join(",",roads.Select(row=>row.Text(Segment)))=="C,D," &&
            roads[0].Value(Cycle)==100 && roads[0].Value(Signals)==1 && roads[1].Text(Road)=="",
            "혼합 시트 · 다차로도로 필터");
        roads[0][Heavy]="3";
        roads[0][Bend]="20";
        var data=SectionClipboard.Copy(roads,Enumerable.Range(1,22).Select(c=>(0,c)));
        Require(SectionClipboard.Paste(highways,[(0,1)],"",data,[],Freeway)==0 &&
            highways[0].Text(Area)=="도시" && highways[0].Value(Daily)==20000 && highways[0].Value(Heavy)==3 &&
            highways[0].Keys.All(Freeway.Accepts),"다차로도로 → 고속도로 항목 대응");
        data=SectionClipboard.Copy(highways,Enumerable.Range(1,15).Select(c=>(0,c)),Freeway);
        Require(SectionClipboard.Paste(roads,[(1,1)],"",data,[])==0 &&
            roads[1].Text(Area)=="도시" && roads[1].Value(Heavy)==3 && !roads[1].ContainsKey(Road) &&
            roads[1].Value(Middle)==8,"고속도로 → 다차로도로 항목 대응");
    }
}
