using System.Globalization;
using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

internal static class SectionTableChecks
{
    internal static void Run(string folder)
    {
        var errors = new List<string>();
        void Assert(bool pass,string label) { if (!pass) errors.Add(label); }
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
}
