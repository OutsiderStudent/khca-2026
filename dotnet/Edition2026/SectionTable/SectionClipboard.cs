using System.Text.Json;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Edition2026;

// Null is an unselected cell. An empty string clears a selected input.
public sealed record SectionClipboard(int First, string?[][] Cells, SectionRow?[] Options, bool Freeway=false)
{
    public const string Format = "KHCA.SectionTable.v1";

    // Excel terminates even a single copied cell with one line break.
    internal static bool PasteAsTable(string text, bool internalFormat, out string cellText)
    {
        cellText = text.EndsWith("\r\n", StringComparison.Ordinal) ? text[..^2]
            : text.EndsWith('\n') || text.EndsWith('\r') ? text[..^1] : text;
        return internalFormat || cellText.IndexOfAny(['\t','\r','\n']) >= 0;
    }

    public static byte[] Copy(IReadOnlyList<SectionRow> rows, IEnumerable<(int Row,int Column)> selection, SectionLayout? layout=null)
    {
        layout ??= SectionLayout.Multilane;
        var cells=selection.ToHashSet();
        int first=cells.Min(p=>p.Column), last=cells.Max(p=>p.Column);
        var lines=new List<string?[]>();
        var options=new List<SectionRow?>();
        foreach(int i in cells.Select(p=>p.Row).Distinct().Order())
        {
            var row=rows[i];
            lines.Add(Enumerable.Range(first,last-first+1)
                .Select(c=>cells.Contains((i,c)) ? row.Text(layout.Fields[c]) : null).ToArray());
            SectionRow? extras=null;
            if(Enumerable.Range(1,layout.FirstResult-1).All(c=>cells.Contains((i,c))))
            {
                extras=new();
                foreach(var (field,value) in row)
                    if(field>Grade) extras[field]=value;
            }
            options.Add(extras);
        }
        return JsonSerializer.SerializeToUtf8Bytes(new SectionClipboard(first,lines.ToArray(),options.ToArray(),layout.IsFreeway));
    }

    public static int Paste(List<SectionRow> rows, (int Row,int Column)[] targets, string text,
        byte[]? data, HashSet<int> edits, SectionLayout? layout=null, Action<string>? notice=null,
        ICollection<(int Row,SectionField Field)>? refused=null)
    {
        layout ??= SectionLayout.Multilane;
        if(targets.Length==0) return 0;
        SectionClipboard? clip=null;
        if(data!=null)
        {
            try { clip=JsonSerializer.Deserialize<SectionClipboard>(data); }
            catch(JsonException) { return 1; }
            if(clip?.Cells is not { Length: >0 and <=SectionRow.Limit } || clip.Options?.Length!=clip.Cells.Length ||
                clip.First is <0 or >(int)Grade || clip.Cells.Any(line=>line==null || line.Length==0 ||
                    line.Length>(int)Grade+1-clip.First)) return 1;
        }
        int rejected=0;
        void Write(int i,SectionField f,string value)
        {
            if(!layout.Accepts(f)) return;
            if(f==Road && value.Trim()=="고속국도" || !rows[i].Put(f,value)) { rejected++; refused?.Add((i,f)); }
            else edits.Add(i);
        }
        var origin=clip?.Freeway==true ? SectionLayout.Freeway : SectionLayout.Multilane;
        bool across=clip!=null && origin!=layout;
        if(clip!=null && clip.Cells.Any(line=>clip.First+line.Length>origin.Fields.Count)) return 1;
        text=text.ReplaceLineEndings("\n").TrimEnd('\n');
        if(clip==null ? !text.Contains('\t') && !text.Contains('\n') :
           !across && targets.Length>1 && clip.Cells.Length==1 && clip.Cells[0].Length==1)
        {
            var selection=targets.ToLookup(t=>t.Row);
            SectionRow? previous=null;
            for(int i=0;i<=targets.Max(t=>t.Row);i++)
            {
                var applied=layout.Resolve(rows[i],previous);
                foreach(var (_,c) in selection[i])
                    if(c>0 && c<layout.FirstResult && !applied.Unused(layout.Fields[c])) Write(i,layout.Fields[c],text);
                previous=layout.Resolve(rows[i],previous);
            }
            return rejected;
        }
        int start=targets.Min(p=>p.Row), left=targets.Min(p=>p.Column);
        var lines=clip?.Cells ?? text.Split('\n').Select(line=>line.Split('\t')).ToArray();
        SectionRow? above=null;
        for(int r=0;r<start;r++) above=layout.Resolve(rows[r],above);
        int destination=start;
        var filter=new SectionSheetFilter(layout);
        for(int n=0;n<lines.Length;n++)
        {
            var line=lines[n];
            bool sheet=clip==null && left==1 && line.Length>=19;
            bool blank=line.All(string.IsNullOrWhiteSpace);
            if(sheet && !blank)
            {
                var original=new SectionRow();
                foreach(var (f,j) in new[]{(Route,0),(Segment,1),(Road,2),(Area,3),(Lanes,4),(Flow,5),(Design,6),(Daily,12),(Hour,15)})
                    original.Put(f,line[j]!);
                if(!filter.Keep(original,line[2]!.Trim())) continue;
            }
            if(blank && clip==null) filter.Blank();
            int i=destination++;
            if(i>=SectionRow.Limit) { rejected+=line.Length; continue; }
            if(i==rows.Count) rows.Add(new());
            var row=rows[i];
            if(sheet)
            {
                if(blank) row.Clear();
                else
                {
                    var fields=line.Select(s=>s!).ToArray();
                    if(fields[2].Trim()=="" && filter.RoadName!="") fields[2]=filter.RoadName;
                    rejected+=row.PasteSheet(fields,above,layout,f=>refused?.Add((i,f)));
                    filter.Restore(row,above);
                }
                edits.Add(i);
            }
            else
            {
                bool whole=clip?.Options[n]!=null && (left<=1 || across);
                for(int j=0;j<line.Length;j++)
                {
                    if(line[j] is not string value) continue;
                    if(clip!=null && (clip.First+j==0 || clip.First+j>=origin.FirstResult)) continue;
                    if(!whole && !across && left+j>=layout.FirstResult) continue;
                    var f=whole || across ? origin.Fields[clip!.First+j] : layout.Fields[left+j];
                    if(clip==null && layout.Resolve(row,above).Unused(f)) continue;
                    Write(i,f,value);
                }
                if(whole)
                    for(var f=Light;f<=WorkLength;f++)
                        if(origin.Accepts(f)) Write(i,f,clip!.Options[n]!.Text(f));
            }
            above=layout.Resolve(row,above);
        }
        var reasons=new List<string>();
        if(filter.WrongRoad>0) reasons.Add($"{(layout.IsFreeway ? "고속국도가 아닌" : "고속국도")} {filter.WrongRoad}개 줄");
        if(filter.Interrupted>0) reasons.Add($"단속류 고속국도 {filter.Interrupted}개 줄");
        if(reasons.Count>0) notice?.Invoke(string.Join(", ",reasons)+"은 제외했습니다.");
        return rejected;
    }
}
