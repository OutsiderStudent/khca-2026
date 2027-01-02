using System.Globalization;
using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

internal static class SectionTableChecks
{
    internal static void Run(string folder)
    {
        SectionWorkbookChecks.Run(folder);
        SectionReportChecks.Run(SectionLayout.Multilane,folder);
        var errors = new List<string>();
        void Assert(bool pass,string label) { if (!pass) errors.Add(label); }
        CheckRowEditing(Assert);
        Assert(SectionClipboard.PasteAsTable("서울\t시점\r\n부산\t종점\r\n",false,out _) &&
            SectionClipboard.PasteAsTable("10\n20",false,out _) && SectionClipboard.PasteAsTable("10\t20",false,out _) &&
            SectionClipboard.PasteAsTable("10",true,out _),"편집 중 여러 칸과 내부 형식은 표에 붙여넣기");
        Assert(!SectionClipboard.PasteAsTable("10\r\n",false,out var cell) && cell=="10" &&
            !SectionClipboard.PasteAsTable("한 칸",false,out _),"편집 중 엑셀 한 칸과 일반 글자는 칸에 붙여넣기");
        Assert(SectionWorkbook.DownloadName("가호선")=="가호선 엑셀 분석시트.xlsx" &&
            SectionWorkbook.DownloadName("가호선 엑셀 분석시트")=="가호선 엑셀 분석시트.xlsx","내려받기 이름 중복 방지");
        var country = new SectionRow { [Road]="일반국도",[Area]="지방",[Lanes]="4",[Flow]="연속류",[Design]="80" };
        int index=0;
        void Case(string expected, string daily, string middle, params (SectionField Key,string Value)[] values)
        {
            index++;
            var input = new SectionRow(country) { [Middle]=middle };
            input.Put(Daily,daily);
            foreach (var (key,value) in values) Assert(input.Put(key,value),$"{index} 입력 {key}");
            var a = new SectionAnalysis(input);
            var actual = a.Result == null ? a.Message : string.Join("|",a.Result.Display).Replace(",","");
            Assert(actual==expected,$"{index} 기대 {expected} / 실제 {actual}");
        }
        var culture=CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Case("0.94|4407|4150|1.07|–||F","46000","12",(Road,"고속국도"),(Design,"100"));
            Case("0.65|8430|4518|1.87|–||F","88000","8",(Road,"고속국도"),(Lanes,"6"),(Design,"120"),(Light,"5"),(Heavy,"6"),(Slope,"4"),(SlopeLength,"1500"));
            Case("0.95|2827|3234|0.88|23.5||E","","10",(Road,"고속국도"),(Hour,"2600"),(Phf,"0.92"),(Width,"3.25"),(Clearance,"0.5"),(Obstacle,"양쪽"),(Tunnel,"1500"));
            Case("0.97|6706|7726|0.87|22.1||E","70000","5",(Road,"고속국도"),(Area,"관광"),(Lanes,"8"),(Design,"110"),(Other,"0.9"));
            Case("0.96|2299|3807|0.61|14.7||D","28000","8");
            Case("0.95|2925|3789|0.78|19.8||E","34500","9",(Phf,"0.92"));
            Case("0.94|3383|5625|0.61|14.7||D","41200","9",(Lanes,"6"),(Slope,"3"),(SlopeLength,"800"));
            Case("0.94|1495|3753|0.40|10.0||B","","11",(Road,"지방도"),(Hour,"1420"));
            Case("0.97|2627|3945|0.67|15.5||D","39400","6",(Design,"100"),(Area,"도시"),(Tunnel,"1200"));
            Case("0.97|2514|6343|0.40|8.9||B","45700","6",(Design,"100"),(Area,"도시"),(Lanes,"6"),(K,"0.09"),(D,"0.55"));
            Case("0.96|2000|3826|0.53|12.8||C","30000","7",(Design,"90"),(Area,"도시"));
            country[Flow]="단속류";
            Case("0.96|2020|2967|0.69||75.2|D","24600","7",(Cycle,"150"),(Green,"105"),(Length,"7.2"),(Signals,"2"));
            Case("0.96|1790|2754|0.65||58.6|D","21800","7",(Design,"70"),(Cycle,"140"),(Green,"91"),(Length,"6.4"),(Signals,"2"));
            Case("0.92|1819|2965|0.62||54.1|D","24000","9",(Area,"도시"),(Design,"70"),(Cycle,"150"),(Green,"110"),(Length,"7"),(Signals,"2"),(K,".11"),(D,".62"),(Heavy,"4"),(Bend,"25"),(Hill,"18"),(Access,"30"));
            Case("0.95|1000|3827|0.27||70.9|A","15000","9",(Area,"도시"),(Design,"70"),(Length,"5"),(Signals,"0"));
            Case("0.96|1790|2420|0.74|||참고 D","21800","7",(Design,"70"),(Cycle,"140"),(Green,"80"),(Length,"6.4"),(Signals,"2"));
            Case("0.96|1600|2914|0.55|||참고 C","24000","7",(Area,"도시"),(Cycle,"160"),(Green,"110"),(Length,"4"),(Signals,"2"));
            Case("0.95|1643|3079|0.54|||참고 C","20000","9",(Design,"100"),(Cycle,"150"),(Green,"110"),(Length,"7"),(Signals,"2"));
        }
        finally { CultureInfo.CurrentCulture=culture; }

        var row=new SectionRow { [Daily]="15000",[Middle]="9",[Signals]="0" };
        SectionAnalysis Eval() => new(row,country);
        Assert(Eval().Invalid && Eval().Message.Contains("연속류"),"무신호 80");
        country[Design]="70";
        Assert(Eval().Invalid && Eval().Message.Contains("구간 길이"),"무신호 길이");
        row[Length]="5";
        row[Design]="60";
        Assert(Eval().Invalid && Eval().Message.Contains("70 이상"),"무신호 60");
        row.Remove(Design);
        Assert(Eval().Result!=null && Eval().Applied.Value(Design)==70,"개별 삭제 후 상속");
        row[Route]="새 노선";
        Assert(Eval().Missing.Contains(Road),"노선 단절");
        row.Remove(Route);
        foreach(var (field,value) in new[]{(K,".08"),(D,".88"),(Phf,".82")})
        {
            row.Put(field,value);
            Assert(Eval().Applied.Value(field)==row.Value(field) && !country.ContainsKey(field),"직접 적용 "+field);
            row.Remove(field);
        }
        Assert(Eval().Applied.Value(K)==.12m && Eval().Applied.Value(D)==.65m && Eval().Applied.Value(Phf)==.95m,"지방 기본값");
        country[Area]="도시";
        Assert(Eval().Applied.Value(K)==.1m && Eval().Applied.Value(D)==.6m && Eval().Applied.Value(Phf)==.9m,"도시 기본값");
        var paste=new SectionRow();
        Assert(paste.PasteSheet("| 다음 |일반국도|도시|4|단속류|70|140|91|무시|6.4|2|28,000|8%|.65||무시|95%|8%".Split('|'),country)==0 &&
            !paste.ContainsKey(Road) && !paste.ContainsKey(Hour) && paste.Value(K)==.08m && paste.Value(Middle)==8 &&
            new SectionAnalysis(paste,country).Volume==1456m,"19열 붙여넣기");
        var source=new SectionRow { [Segment]="구간",[Middle]="9",[Daily]="15000",[Length]="5",[Signals]="0",[Bend]="25" };
        var parent=new SectionRow(country) { [Area]="지방" };
        var inputs=new List<SectionRow> { parent, source, new() { [K]="0.1",[Hour]="100",[Road]="지방도",[Other]="0.8" } };
        var selection=Enumerable.Range(1,22).Select(c=>(1,c)).ToArray();
        var copy=SectionClipboard.Copy(inputs,selection);
        var moved=selection.OrderBy(p=>p.Item2==(int)Grade ? 2.5 : p.Item2);
        Assert(SectionClipboard.Copy(inputs,moved).SequenceEqual(copy),"서비스수준 이동 전후 논리 열 순서");
        const string sheet="| 다음 |일반국도|도시|4|단속류|70|140|91|무시|6.4|2|28,000|8%|.65||무시|95%|8%";
        Assert(SectionClipboard.Paste(inputs,[(2,1)],sheet.Replace('|','\t')+"\t\t\t",copy,[])==0 &&
            inputs[2].Count==source.Count && source.All(pair=>inputs[2].Text(pair.Key)==pair.Value),
            "22열 전용 형식 우선 · 추가 입력 복사 · 상속과 기본값과 계산값은 빈칸");
        var restored=new SectionAnalysis(inputs[2],new SectionAnalysis(source,parent).Applied);
        inputs[2][Daily]="20000";
        Assert(restored.Volume==1170 && new SectionAnalysis(inputs[2],restored.Applied).Volume==1560,"복사 뒤 일교통량 재계산");
        var partial=SectionClipboard.Copy(inputs,[(1,(int)Daily),(1,(int)K)]);
        inputs[2][K]="0.1";
        inputs[2][Bend]="10";
        Assert(SectionClipboard.Paste(inputs,[(2,(int)Daily)],"15000\t0.12",partial,[])==0 &&
            inputs[2].Value(Daily)==15000 && !inputs[2].ContainsKey(K) && inputs[2].Value(Bend)==10,"부분 붙여넣기와 빈칸");
        var single=SectionClipboard.Copy(inputs,[(1,(int)K)]);
        Assert(SectionClipboard.Paste(inputs,[(1,(int)K),(2,(int)K)],"0.12",single,[])==0 &&
            inputs[1].Value(K)==.12m && inputs[2].Value(K)==.12m,"한 기본값을 여러 칸에 직접 입력");
        Assert(SectionClipboard.Paste(inputs,[(3,1)],sheet.Replace('|','\t'),null,[])==0 &&
            inputs[3].Value(Length)==6.4m && inputs[3].Value(K)==.08m && !inputs[3].ContainsKey(Hour),"외부 글자 19열");

        var zero=new SectionRow(parent) { [Daily]="15000",[Middle]="9",[Signals]="0",[Length]="5" };
        var formal=new SectionAnalysis(zero).Result?.Display;
        Assert(formal!=null && formal[3]=="0.33" && formal[5]=="69.8" && formal[6]=="B","v26 무신호 70 · 5km");
        void Guidance(string design,string length,string expected)
        {
            zero.Put(Design,design);
            zero.Put(Length,length);
            var check=new SectionAnalysis(zero);
            Assert(check.Invalid && check.Message==expected,"v26 "+expected);
        }
        Guidance("80","5","신호가 없으면 종류를 연속류로 바꾸세요");
        Guidance("70","","구간 길이를 넣으세요");
        Guidance("60","5","신호가 없는 단속류는 설계속도 70 이상만 분석합니다");
        zero[Cycle]="100";
        zero[Green]="120";
        Guidance("80","5","신호가 없으면 종류를 연속류로 바꾸세요");
        Guidance("70","5","직진 녹색이 주기보다 깁니다.");
        zero.Remove(Signals);
        zero.Remove(Cycle);
        zero.Remove(Green);
        Guidance("70","","단속류에 필요한 주기, 녹색, 길이, 신호 수를 넣으세요.");
        zero[Cycle]="100";
        zero[Green]="70";
        var estimate=new SectionAnalysis(zero);
        Assert(estimate.Result?.Reference!=null && estimate.Missing.SequenceEqual([Length,Signals]),"누락 표시와 참고 계산");
        foreach(var (number,levels,notice) in new[] { (2,"D D","74.6km/h"),(3,"E D D","신호교차로 4차로"),(4,"D","70.6km/h") })
        {
            var example=SectionProject.ExampleRows(number);
            var found=new List<SectionAnalysis>();
            foreach(var part in example.Rows) found.Add(new(part,found.LastOrDefault()?.Applied));
            Assert(found.All(a=>a.Result is { Reference: null }) && string.Join(" ",found.Select(a=>a.Result?.Los))==levels && example.Notice.Contains(notice),
                $"편람 예제 {number} 분석표 · {string.Join(" ",found.Select(a=>a.Result?.Los ?? a.Message))} · {example.Notice}");
            // Example 2 gives the speed of each section. Its overall speed joins them by travel time.
            if(number==2)
                Assert(found.Zip(MultilaneAnalysis.Calculate(MultilaneExamples.Load(2)).Rows).All(pair=>Math.Abs(pair.First.Result!.TravelSpeed!.Value-pair.Second.Speed!.Value)<1e-9),"편람 예제 2 구간별 통행속도");
        }
        var detail=MultilaneExamples.Load(1);
        string file=Path.Combine(folder,"sections.khca26"), baseline=Path.Combine(folder,"single.khca26");
        MultilaneFiles.Write(baseline,detail);
        new SectionProject(detail,[new()]).Save(file);
        Assert(File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(baseline)),"기존 형식 불변");
        new SectionProject(detail,[country,row,paste,new()]).Save(file);
        var reopened=SectionProject.Open(file);
        Assert(MultilaneFiles.IsMultilane(file) && reopened.Rows.Length==3 &&
            reopened.Rows[1].SequenceEqual(row) && reopened.Rows[2].SequenceEqual(paste) &&
            reopened.Detail.Segments.SequenceEqual(detail.Segments),"표·상세 왕복");
        if(errors.Count>0) throw new InvalidDataException(string.Join(Environment.NewLine,errors));
    }

    private static void CheckRowEditing(Action<bool,string> assert)
    {
        var layout=SectionLayout.Multilane;
        SectionRow First()=>new() { [Route]="국도",[Segment]="A",[Road]="일반국도",[Area]="지방",
            [Lanes]="4",[Flow]="연속류",[Design]="80",[Daily]="28000",[Middle]="8" };
        foreach(var op in Enum.GetValues<RowOperation>())
        {
            List<SectionRow> rows=[First(),new() { [Segment]="B",[Daily]="20000",[Middle]="7" },
                new() { [Segment]="C",[Daily]="30000",[Middle]="6" }];
            Dictionary<SectionRow,SectionResult?> Results()
            {
                var results=new Dictionary<SectionRow,SectionResult?>();
                SectionRow? previous=null;
                foreach(var row in rows)
                {
                    var a=new SectionAnalysis(row,previous);
                    previous=a.Applied;
                    results.Add(row,a.Result);
                }
                return results;
            }
            var before=Results();
            var history=new SectionHistory();
            history.Reset(rows);
            string? error=SectionRows.Change(rows,layout,op,[0],op==RowOperation.Move ? 3 : 1,out int focus);
            history.Record(rows,focus);
            var after=Results();
            assert(error==null && before.All(p=>p.Value!=null && (after.TryGetValue(p.Key,out var v)
                ? p.Value==v : op==RowOperation.Delete && p.Key.Text(Segment)=="A")) &&
                (op!=RowOperation.Copy || after[rows[1]]==before[rows[0]]) &&
                rows.First(r=>r.Count>0).Text(Route)=="국도",op+" 적용값과 결과 보존");
            assert(history.Restore(rows,false,out _) && rows.SequenceEqual(before.Keys) && rows[1].Count==3 &&
                history.Restore(rows,true,out _) && rows.SequenceEqual(after.Keys) &&
                Results().SequenceEqual(after),op+" 행 작업 한 단계 취소와 복원");
        }

        var edits=new SectionHistory();
        List<SectionRow> targets=[First(),First()];
        targets[1][Flow]="단속류";
        edits.Reset(targets);
        var source=new SectionRow { [Slope]="3",[Bend]="15",[Heavy]="2" };
        foreach(var row in targets) SectionRows.ApplyOptions(source,row,new SectionAnalysis(row).Applied);
        edits.Record(targets,0);
        assert(targets[0].ContainsKey(Slope) && !targets[1].ContainsKey(Slope) &&
            !targets[0].ContainsKey(Bend) && targets[1].ContainsKey(Bend) &&
            targets.All(r=>r.Text(Heavy)=="2" && !r.ContainsKey(Obstacle)) &&
            edits.Restore(targets,false,out _) && targets.All(r=>!r.ContainsKey(Heavy)) &&
            edits.Restore(targets,true,out _) && targets.All(r=>r.Text(Heavy)=="2"),"체크한 구간별 상세값 적용과 취소");
        // The cursor returns to the undone edit, and a started row without a volume is an open input.
        edits.Record(targets,0,2);
        targets[1][Daily]="31000";
        edits.Record(targets,1,12);
        assert(edits.Restore(targets,false,out int undone,out int column) && undone==1 && column==12 &&
            edits.Restore(targets,true,out undone,out column) && undone==1 && column==12 &&
            edits.Restore(targets,false,out _),"취소와 복원 뒤 고친 칸으로 이동");
        var open=new SectionAnalysis(new SectionRow { [Middle]="8" });
        assert(open.Missing.SequenceEqual([Daily]) && open.Invalid && !new SectionAnalysis(new SectionRow { [Segment]="A" }).Invalid,
            "교통량을 비운 행 표시");
        var cells=new List<(int Row,SectionField Field)>();
        assert(SectionClipboard.Paste([new(),new()],[(0,12)],"100\nabc",null,[],layout,null,cells)==1 &&
            cells.SequenceEqual([(1,Daily)]),"붙여넣지 못한 칸의 위치");
        for(int i=1;i<=50;i++) { targets[0][Daily]=i.ToString(); edits.Record(targets,0); }
        for(int i=50;i>0;i--) assert(edits.Restore(targets,false,out _) &&
            targets[0].Value(Daily)==(i==1 ? 28000 : i-1),"50단계 실행 취소 "+i);

        foreach(var schema in new[]{layout,SectionLayout.Freeway})
        {
            var row=First();
            if(schema.IsFreeway) { row.Remove(Road); row.Remove(Flow); }
            row[Phf]="0.91";
            row[Slope]="3";
            var columns=Enumerable.Range(1,schema.Fields.Count-1).ToList();
            columns.Insert(columns.IndexOf(Array.IndexOf(schema.Fields.ToArray(),Design))+1,schema.Fields.Count);
            var data=SectionClipboard.Copy([row],columns.Where(schema.DataColumn).Select(c=>(0,c)),schema);
            List<SectionRow> copy=[new()];
            assert(SectionClipboard.Paste(copy,[(0,1)],"",data,[],schema)==0 &&
                copy[0].Count==row.Count && row.All(p=>copy[0].Text(p.Key)==p.Value),"상세 열을 건너뛰고 열 대응 유지");
        }
    }
}
