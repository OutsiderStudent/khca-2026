using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Edition2026;

internal sealed record SectionImport(SectionRow[] Highway, SectionRow[] Multilane, string Message);

// A readable workbook that is another form or an older one.
internal sealed class FormMismatchException(string message) : IOException(message);

internal static partial class SectionWorkbook
{
    internal const string WrongForm="KHCA 용량분석 엑셀 분석시트가 아닙니다.";
    private const long MaxBytes=64L*1024*1024;

    internal static XDocument ReadXml(ZipArchive zip,string name)
    {
        var entry=zip.GetEntry(name) ?? throw new InvalidDataException(WrongForm);
        using var stream=entry.Open();
        using var reader=XmlReader.Create(stream,new XmlReaderSettings {
            DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null, MaxCharactersInDocument=MaxBytes });
        return XDocument.Load(reader,LoadOptions.PreserveWhitespace);
    }

    internal static string SheetPart(ZipArchive zip,XDocument book,string name)
    {
        var sheet=book.Descendants(X+"sheet").FirstOrDefault(s=>(string?)s.Attribute("name")==name);
        XNamespace rel="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        string id=(string?)sheet?.Attribute(rel+"id") ?? throw new InvalidDataException(WrongForm);
        var link=ReadXml(zip,"xl/_rels/workbook.xml.rels").Root?.Elements()
            .FirstOrDefault(r=>(string?)r.Attribute("Id")==id);
        string target=(string?)link?.Attribute("Target") ?? throw new InvalidDataException(WrongForm);
        if((string?)link?.Attribute("TargetMode")=="External" || target.Contains(':') || target.Contains(".."))
            throw new InvalidDataException(WrongForm);
        return target.StartsWith('/') ? target[1..] : "xl/"+target;
    }

    internal static Dictionary<string,XElement> Cells(XDocument sheet) =>
        sheet.Descendants(X+"sheetData").Elements(X+"row").Elements(X+"c")
            .Where(c=>c.Attribute("r")!=null).ToDictionary(c=>c.Attribute("r")!.Value);

    internal static SectionImport Load(string path,SectionLayout fallback) => Open(path,zip=>Parse(zip,fallback));

    internal static T Open<T>(string path,Func<ZipArchive,T> parse)
    {
        if(!Path.GetExtension(path).Equals(".xlsx",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("엑셀 분석시트는 .xlsx 파일만 열 수 있습니다. .xls는 .xlsx로 다시 저장하세요.");
        using var file=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        if(file.Length>MaxBytes) throw new InvalidDataException("파일 크기가 64MB를 초과합니다.");
        if(file.ReadByte()==0xd0 && file.ReadByte()==0xcf)
            throw new InvalidDataException("암호화된 파일 또는 이전 형식입니다. 암호를 해제하고 .xlsx로 저장하세요.");
        file.Position=0;
        try
        {
            using var zip=new ZipArchive(file,ZipArchiveMode.Read);
            if(zip.Entries.Count>2048 || zip.Entries.Sum(e=>e.Length)>MaxBytes)
                throw new InvalidDataException("압축을 푼 크기 또는 항목 수가 허용 범위를 넘습니다.");
            return parse(zip);
        }
        catch(Exception ex) when(ex is InvalidDataException or XmlException or ArgumentException or OverflowException or NotSupportedException)
        {
            if(ex.Message==WrongForm || ex.Message.StartsWith("압축을 푼")) throw;
            throw new InvalidDataException("엑셀 파일이 손상되었거나 지원하지 않는 형식입니다.",ex);
        }
    }

    internal static int? FormVersion(ZipArchive zip)
    {
        const string part="docProps/core.xml";
        if(zip.GetEntry(part)==null) return null;
        var properties=ReadXml(zip,part).Root;
        string? Property(string name)=>properties?.Elements().FirstOrDefault(e=>e.Name.LocalName==name)?.Value.Trim();
        var text=Property("version");
        if(string.IsNullOrEmpty(text))
            text=Regex.Match(Property("keywords")??"", @"\b[vV]([0-9]+)\b").Groups[1].Value;
        return int.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out int version) ? version : null;
    }

    internal static string Compact(string? s)=>string.Concat((s??"").Where(c=>!char.IsWhiteSpace(c)));

    // The text of a cell, or null for an error value.
    internal static Func<XElement,string?> CellReader(ZipArchive zip)
    {
        static string Rich(XElement? item) => item==null ? "" : string.Concat(item.Elements()
            .Where(e=>e.Name==X+"t" || e.Name==X+"r").Select(e=>e.Name==X+"t"?e.Value:e.Element(X+"t")?.Value));
        string[] shared=zip.GetEntry("xl/sharedStrings.xml")==null ? [] :
            ReadXml(zip,"xl/sharedStrings.xml").Descendants(X+"si").Select(Rich).ToArray();
        string? Value(XElement cell)
        {
            string raw=cell.Element(X+"v")?.Value ?? "";
            switch((string?)cell.Attribute("t"))
            {
                case "s": return int.TryParse(raw,out var i) && i>=0 && i<shared.Length ? shared[i] : null;
                case "inlineStr": return Rich(cell.Element(X+"is"));
                case "e": return null;
                case "str": return raw;
                case null:
                case "n":
                    // Match Excel's 15 significant figures, then expand any exponent for SectionRow.Put.
                    var culture=CultureInfo.InvariantCulture;
                    if(!decimal.TryParse(raw,NumberStyles.Float,culture,out var n)) return raw;
                    return decimal.Parse(n.ToString("G15",culture),NumberStyles.Float,culture)
                        .ToString("0.############################",culture);
                default: return raw;
            }
        }
        return Value;
    }

    private static SectionImport Parse(ZipArchive zip,SectionLayout fallback)
    {
        var sheet=ReadXml(zip,SheetPart(zip,ReadXml(zip,"xl/workbook.xml"),Sheet));
        var cells=Cells(sheet);
        var Value=CellReader(zip);
        foreach(var (column,_,title) in Inputs)
            if(!cells.TryGetValue(column+Header,out var cell) || Compact(Value(cell))!=Compact(title))
                throw new InvalidDataException(WrongForm);

        var issues=new List<string>();
        var source=new List<SectionRow>();
        SectionRow? above=null;
        for(int number=First;number<=Last;number++)
        {
            var row=new SectionRow();
            var inherited=new List<SectionField>();
            foreach(var (column,field,_) in Inputs)
            {
                if(!cells.TryGetValue(column+number,out var cell)) continue;
                string? value=Value(cell);
                bool formula=cell.Element(X+"f")!=null;
                bool inherits=formula && SectionRow.Inherited.Contains(field);
                if(value==null || (formula && !inherits && string.IsNullOrWhiteSpace(value)) || !row.Put(field,value))
                {
                    issues.Add($"엑셀 {number}행 {column} · "+(value==null || value=="" ? "수식 오류 또는 계산값 없음" : "입력 범위 또는 형식 오류"));
                    continue;
                }
                // C–G precede traffic in the workbook. Decide after M and P are known.
                if(inherits && row.Text(field)==above?.Text(field)) inherited.Add(field);
            }
            if(row.Continues) foreach(var field in inherited) row.Remove(field);
            above=row.Resolve(above);
            source.Add(row);
        }

        SectionRow[] Split(SectionLayout layout)
        {
            var filter=new SectionSheetFilter(layout);
            var result=new List<SectionRow>();
            SectionRow? last=null;
            for(int i=0;i<source.Count;i++)
            {
                var raw=source[i];
                if(raw.Count==0)
                {
                    filter.Blank();
                    result.Add(new());
                    last=null;
                    continue;
                }
                int skipped=filter.Interrupted;
                if(!filter.Keep(raw,raw.Text(Road)))
                {
                    if(filter.Interrupted!=skipped && (filter.RoadName!="" || fallback==layout))
                        issues.Add($"엑셀 {i+First}행 · 고속국도 단속류 제외, 종류를 연속류로 고치세요");
                    continue;
                }
                if(filter.RoadName=="" && fallback!=layout) continue;
                var row=new SectionRow(raw);
                foreach(var f in raw.Keys.Where(f=>!layout.Accepts(f))) row.Remove(f);
                if(!layout.IsFreeway && filter.RoadName!="" && row.Resolve(last).Text(Road)=="")
                    row.Put(Road,filter.RoadName);
                filter.Restore(row,last);
                result.Add(row);
                last=layout.Resolve(row,last);
            }
            return result.Take(result.FindLastIndex(r=>r.Count!=0)+1).ToArray();
        }
        var highway=Split(SectionLayout.Freeway);
        var multi=Split(SectionLayout.Multilane);
        var message=$"고속도로 기본구간 {highway.Count(r=>r.Count!=0)}개, 다차로도로 {multi.Count(r=>r.Count!=0)}개 구간을 불러왔습니다.";
        if(FormVersion(zip)>Version) message+="\n프로그램보다 새 양식입니다. 최신 KHCA로 업데이트하세요.";
        if(issues.Count>0) message+=$"\n제외하거나 비운 항목 {issues.Count}건\n"+string.Join("\n",issues.Take(6));
        return new(highway,multi,message);
    }
}
