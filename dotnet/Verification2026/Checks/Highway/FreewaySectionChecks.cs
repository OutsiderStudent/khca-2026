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

    internal static void Run(string folder)
    {
        SectionRow[] rows=[
            new() { [Route]="가고속도로",[Segment]="가IC~나IC",[Area]="지방",[Lanes]="4",[Design]="100",[Daily]="38000",[Middle]="12" },
            new() { [Segment]="나IC~다JC",[Daily]="46000",[Middle]="12" },
            new() { [Segment]="다JC~라IC",[Lanes]="6",[Daily]="61000",[K]="0.12",[Middle]="14",[Slope]="3",[SlopeLength]="1200" },
            new() { [Segment]="라IC~마IC",[Design]="120",[Daily]="52000",[Phf]="0.92",[Middle]="13" },
            new() { [Route]="나고속도로",[Segment]="바IC~사IC",[Area]="도시",[Lanes]="8",[Design]="110",[Daily]="98000",[Middle]="9" },
            new() { [Segment]="사IC~아JC",[Design]="90",[Hour]="3900",[Middle]="10",[Tunnel]="1500" },
            new() { [Segment]="아JC~자IC",[Design]="70",[Daily]="60000",[Middle]="9" }
        ];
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
        Require(failures.Count==0,string.Join(Environment.NewLine,failures));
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
