using System.IO.Compression;
using System.Xml.Linq;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Edition2026;

internal static partial class SectionWorkbook
{
    internal static string DownloadName(string stem)
    {
        const string suffix = "엑셀 분석시트";
        stem = stem.TrimEnd();
        return (stem.EndsWith(suffix, StringComparison.Ordinal) ? stem : $"{stem} {suffix}") + ".xlsx";
    }

    internal const string Sheet="용량분석", ReferenceSheet="기준표";
    internal const int Version=27, Header=11, First=13, Last=162;
    internal static readonly (string Column, SectionField Field, string Title)[] Inputs =
    [
        ("A",Route,"노선"), ("B",Segment,"구간"), ("C",Road,"도로구분"), ("D",Area,"지역"),
        ("E",Lanes,"차로수(왕복)"), ("F",Flow,"종류"), ("G",Design,"설계속도(km/h)"),
        ("H",Cycle,"주기 C(초)"), ("I",Green,"직진 녹색 시간(초)"), ("K",Length,"구간 길이(km)"),
        ("L",Signals,"신호 수(개)"), ("M",Daily,"일교통량(양방향)"), ("N",K,"K"), ("O",D,"D"),
        ("P",Hour,"시간교통량 직접입력"), ("R",Phf,"PHF"), ("S",Middle,"중차량(%)"),
        ("AE",Light,"소형 중차량(%)"), ("AF",Heavy,"대형 중차량(%)"), ("AG",Width,"차로폭(m)"),
        ("AH",Clearance,"측방여유(m)"), ("AI",Obstacle,"장애물 위치"), ("AJ",Slope,"종단경사(%)"),
        ("AK",SlopeLength,"경사 길이(m)"), ("AL",Tunnel,"터널 연장(m)"), ("AM",Other,"기타 보정계수"),
        ("AN",Bend,"굴곡도(°/km)"), ("AO",Hill,"경사도(m/km)"), ("AP",Access,"유출입 지점수(개)"),
        ("AQ",Maximum,"관측 최대 통행속도(km/h)")
    ];
    internal static readonly XNamespace X="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    internal static Stream Template() => typeof(SectionWorkbook).Assembly.GetManifestResourceStream("capacity-sections.xlsx")!;

    internal static void Save(string path, SectionRow[] rows, SectionLayout layout)
    {
        int count=Array.FindLastIndex(rows,r=>r.Count!=0)+1;
        if(count>Last-First+1) throw new InvalidDataException("구간은 150개까지 저장할 수 있습니다.");
        int work=Array.FindIndex(rows,r=>r.WorkZone);
        if(work>=0) throw new InvalidDataException($"{work+1}행에 공사 조건이 있습니다. 엑셀 분석시트에는 공사 칸이 없어 내려받을 수 없습니다.");
        SaveForm(path,Template,file=> { if(count>0) Fill(file,rows,count,layout); });
    }

    // Fills a copy of a form next to the destination, then replaces the destination in one step.
    internal static void SaveForm(string path,Func<Stream> form,Action<Stream> fill)
    {
        var temp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!,Path.GetRandomFileName());
        try
        {
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None))
            {
                using var template=form();
                template.CopyTo(file);
                fill(file);
                file.Flush(true);
            }
            if(File.Exists(path))
            {
                using var probe=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None);
            }
            File.Move(temp,path,true);
        }
        catch(IOException ex) when((ex.HResult & 0xffff) is 32 or 33 or 11)
        {
            throw new IOException("엑셀에서 파일을 닫은 뒤 다시 저장하세요.",ex);
        }
        finally { File.Delete(temp); }
    }

    private static void Fill(Stream file, SectionRow[] rows, int count, SectionLayout layout)
    {
        file.Position=0;
        using var zip=new ZipArchive(file,ZipArchiveMode.Update,true);
        var book=ReadXml(zip,"xl/workbook.xml");
        string part=SheetPart(zip,book,Sheet);
        var sheet=ReadXml(zip,part);
        var cells=Cells(sheet);
        SectionRow? above=null;
        for(int i=0;i<count;i++)
        {
            var source=rows[i];
            var applied=layout.Resolve(source,above);
            // The template inherits only from the preceding physical row, never from the example.
            var inherited=source.Resolve(above);
            foreach(var (column,field,_) in Inputs)
            {
                var value=source.Text(field);
                if(source.Count>0 && SectionRow.Inherited.Contains(field) && inherited.Text(field)!=applied.Text(field))
                    value=applied.Text(field);
                if(value=="") continue;
                var cell=cells[column+(First+i)];
                bool text=field is Route or Segment or Road or Area or Flow or Obstacle;
                cell.SetAttributeValue("t",text?"inlineStr":"n");
                cell.ReplaceNodes(text?new XElement(X+"is",new XElement(X+"t",value)):new XElement(X+"v",value));
            }
            above=source.Count==0 ? null : applied;
        }
        // v27 defines a dynamic print range. Only the visible worksheet needs rewriting.
        using var stream=zip.GetEntry(part)!.Open();
        stream.SetLength(0);
        sheet.Save(stream,SaveOptions.DisableFormatting);
    }
}
