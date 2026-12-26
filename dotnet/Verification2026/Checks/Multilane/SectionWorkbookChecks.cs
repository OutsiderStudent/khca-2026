using System.IO.Compression;
using System.Xml.Linq;
using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

internal static class SectionWorkbookChecks
{
    private const string Sheet="xl/worksheets/sheet1.xml";
    private static readonly XNamespace X="http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private static void Require(bool pass,string message)
    {
        if(!pass) throw new InvalidDataException("엑셀 분석시트 · "+message);
    }

    private static byte[] Bytes(ZipArchive zip,string part)
    {
        using var input=zip.GetEntry(part)!.Open();
        using var bytes=new MemoryStream();
        input.CopyTo(bytes);
        return bytes.ToArray();
    }

    private static XDocument Xml(ZipArchive zip,string part) => XDocument.Load(new MemoryStream(Bytes(zip,part)));

    internal static void RoundTrip(string folder,SectionRow[] rows,SectionLayout layout)
    {
        string tool=layout.IsFreeway?"highway":"multilane";
        string path=Path.Combine(folder,tool+".xlsx");
        SectionWorkbook.Save(path,rows,layout);
        var data=SectionWorkbook.Load(path,layout);
        var read=layout.IsFreeway ? data.Highway : data.Multilane;
        Require(read.Length==rows.Length && !data.Message.Contains("비운"),data.Message);
        SectionRow? above=null;
        var display=new List<string>();
        int replaced=0;
        for(int i=0;i<rows.Length;i++)
        {
            var row=rows[i];
            Require(row.OrderBy(p=>p.Key).SequenceEqual(read[i].OrderBy(p=>p.Key)),$"{tool} {i+1}행 직접 입력");
            var a=new SectionAnalysis(row,above,layout);
            var b=new SectionAnalysis(read[i],above,layout);
            Require(a.Result==b.Result && a.Message==b.Message,$"{tool} {i+1}행 계산");
            display.Add(a.Result==null ? "" : string.Join("|",a.Result.Display));
            replaced+=SectionRow.Inherited.Count(row.ContainsKey);
            if(layout.IsFreeway && (!row.Continues || above==null)) replaced+=2;
            above=a.Applied;
        }
        using var template=SectionWorkbook.Template();
        using var before=new ZipArchive(template);
        using var after=ZipFile.OpenRead(path);
        foreach(var entry in before.Entries.Where(e=>e.FullName!=Sheet))
            Require(Bytes(before,entry.FullName).SequenceEqual(Bytes(after,entry.FullName)),entry.FullName);
        var original=Xml(before,Sheet);
        var saved=Xml(after,Sheet);
        Require(original.Descendants(X+"f").Count()-saved.Descendants(X+"f").Count()==replaced,"수식 수");
        var inputs=SectionWorkbook.Inputs.SelectMany(f=>Enumerable.Range(13,rows.Length).Select(r=>f.Column+r)).ToHashSet();
        foreach(var doc in new[]{original,saved})
        {
            foreach(var cell in doc.Descendants(X+"c").ToList())
            {
                var address=cell.Attribute("r")!.Value;
                if(address is "C14" or "D14" or "E14" or "F14" or "G14")
                    Require(cell.Element(X+"f")!=null,"이어받기 "+address);
                if(inputs.Contains(address)) { cell.RemoveNodes(); cell.Attribute("t")?.Remove(); }
            }
        }
        Require(XNode.DeepEquals(original,saved),"입력값 외 시트 보존");
        if(Environment.GetEnvironmentVariable("KHCA_SECTION_REVIEW") is { Length:>0 } output)
        {
            Directory.CreateDirectory(output);
            File.Copy(path,Path.Combine(output,tool+".xlsx"),true);
            File.WriteAllLines(Path.Combine(output,tool+".txt"),display);
        }
    }

    private static void CheckVersions(string path)
    {
        const string part="docProps/core.xml";
        const string notice="프로그램보다 새 양식입니다. 최신 KHCA로 업데이트하세요.";
        foreach(var (number,keywords,warn) in new (string?,string?,bool)[] {
            ("25","v28",false),("26",null,false),("27","v27",false),("28","v27",true),
            (null,null,false),(null,"v27",false),(null,"양식, v28",true),("미상",null,false),(null,"vunknown",false) })
        {
            using(var zip=ZipFile.Open(path,ZipArchiveMode.Update))
            {
                var doc=Xml(zip,part);
                var root=doc.Root!;
                root.SetElementValue(root.Name.Namespace+"version",number);
                root.SetElementValue(root.Name.Namespace+"keywords",keywords);
                zip.GetEntry(part)!.Delete();
                using var stream=zip.CreateEntry(part).Open();
                doc.Save(stream);
            }
            var data=SectionWorkbook.Load(path,SectionLayout.Multilane);
            Require(data.Multilane.Length==1 && data.Message.Contains(notice)==warn &&
                (warn || !data.Message.Contains('\n')), $"버전 {number} 키워드 {keywords}");
        }
    }

    internal static void Run(string folder)
    {
        var layout=SectionLayout.Multilane;
        var rows=SectionSamples.Multilane();
        RoundTrip(folder,rows,layout);
        var path=Path.Combine(folder,"test.xlsx");
        SectionWorkbook.Save(path,[],layout);
        using(var template=SectionWorkbook.Template())
        using(var copy=new MemoryStream())
        {
            template.CopyTo(copy);
            Require(File.ReadAllBytes(path).SequenceEqual(copy.ToArray()),"빈 양식");
        }
        SectionWorkbook.Save(path,[rows[0]],layout);
        CheckVersions(path);
        using(var template=SectionWorkbook.Template())
        using(var original=new ZipArchive(template))
        foreach(int count in new[]{26,150})
        {
            SectionWorkbook.Save(path,Enumerable.Repeat(rows[0],count).ToArray(),layout);
            using var saved=ZipFile.OpenRead(path);
            const string book="xl/workbook.xml";
            Require(Bytes(original,book).SequenceEqual(Bytes(saved,book)),$"{count}구간 동적 인쇄 영역 보존");
        }
        var many=Enumerable.Range(0,150).Select(_=>new SectionRow()).ToArray();
        many[0]=new() { [Route]="=A1&<가>",[Segment]="=1+2" };
        many[^1]=rows[0];
        SectionWorkbook.Save(path,many,layout);
        var loaded=SectionWorkbook.Load(path,layout).Multilane;
        Require(loaded.Length==150 && loaded[0].Text(Route)=="=A1&<가>" && loaded[0].Text(Segment)=="=1+2"
            && loaded[1..149].All(r=>r.Count==0) && loaded[^1].Text(Route)==rows[0].Text(Route),"문자·빈 줄·150행");


        var prior=File.ReadAllBytes(path);
        using(var locked=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None))
        {
            try { SectionWorkbook.Save(path,[],layout); Require(false,"열린 파일 교체"); }
            catch(IOException) { }
        }
        Require(prior.SequenceEqual(File.ReadAllBytes(path)),"쓰기 실패 후 원본 보존");

        SectionWorkbook.Save(path,[rows[0],rows[1],
            new() { [Road]="고속국도",[Flow]="단속류",[Segment]="제외" },
            new() { [Road]="고속국도",[Flow]="연속류",[Segment]="포함" },
            new() { [Segment]="계속" }],layout);
        using(var zip=ZipFile.Open(path,ZipArchiveMode.Update))
        {
            var doc=Xml(zip,Sheet);
            XElement Cell(string name)=>doc.Descendants(X+"c").Single(c=>(string?)c.Attribute("r")==name);
            void Put(string name,string type,string value,XElement? f=null)
            {
                var c=Cell(name);
                c.SetAttributeValue("t",type);
                c.ReplaceNodes(f,new XElement(X+"v",value));
            }
            Put("A13","s","0");
            Put("M13","str","28,000");
            Put("S13","str","8%");
            Put("R13","n","0.93",new XElement(X+"f","93/100"));
            Put("S14","n","8.1999999999999993");
            Put("R14","n","0.92000000000000004",new XElement(X+"f","92/100"));
            Put("N14","n","7.0000000000000007E-2");
            Put("O14","str","0.60000000000000004");
            Put("E14","n","3.9999999999999999",new XElement(X+"f","E13"));
            Put("K13","n","999");
            Put("N13","e","#DIV/0!",new XElement(X+"f","1/0"));
            Put("O13","n","",new XElement(X+"f","1/2"));
            Put("D14","str","지방",new XElement(X+"f",new XAttribute("t","shared"),new XAttribute("si",1)));
            Put("G14","n","9.9999999999999999E1",new XElement(X+"f","50*2"));
            doc.Descendants(X+"row").Single(r=>(string?)r.Attribute("r")=="18").Remove();
            Cell("K14").Remove();
            zip.GetEntry(Sheet)!.Delete();
            using(var stream=zip.CreateEntry(Sheet).Open()) doc.Save(stream);
            using var strings=zip.CreateEntry("xl/sharedStrings.xml").Open();
            new XElement(X+"sst",new XElement(X+"si",new[]{"가","노선"}.Select(t=>new XElement(X+"r",new XElement(X+"t",t))))).Save(strings);
        }
        foreach(var tool in new[]{layout,SectionLayout.Freeway})
        {
            var data=SectionWorkbook.Load(path,tool);
            Require(data.Highway.Length==2 && data.Multilane.Length==2 && data.Message.Contains("엑셀 15행 · 고속국도 단속류 제외, 종류를 연속류로 고치세요"),"혼합 분리");
            var first=data.Multilane[0];
            Require(first.Text(Route)=="가노선" && first.Text(Daily)=="28000" && first.Text(Middle)=="8" &&
                first.Text(Phf)=="0.93" && !first.ContainsKey(Length) && !first.ContainsKey(K) && !first.ContainsKey(D) &&
                data.Message.Contains("13행 K") && data.Message.Contains("13행 N") && data.Message.Contains("13행 O"),"수식과 잘못된 입력");
            var second=data.Multilane[1];
            Require(second.Text(Middle)=="8.2" && second.Text(Phf)=="0.92" && second.Text(K)=="0.07" &&
                second.Text(D)=="0.60000000000000004" && !second.ContainsKey(Lanes) &&
                !data.Message.Contains("14행"),"숫자·수식 15자리 정규화, 문자 원본과 상속 유지");
            Require(!data.Multilane[1].ContainsKey(Area) && data.Multilane[1].Text(Design)=="100","캐시와 이어받기");
        }
        using(var zip=ZipFile.Open(path,ZipArchiveMode.Update))
        {
            var doc=Xml(zip,Sheet);
            doc.Descendants(X+"c").Single(c=>(string?)c.Attribute("r")=="A11").Remove();
            zip.GetEntry(Sheet)!.Delete();
            using var stream=zip.CreateEntry(Sheet).Open();
            doc.Save(stream);
        }
        void Reject()
        {
            try { SectionWorkbook.Load(path,layout); }
            catch(InvalidDataException) { return; }
            throw new InvalidOperationException("잘못된 엑셀 파일 허용");
        }
        Reject();
        File.WriteAllText(path,"broken");
        Reject();
    }
}
