using System.Text.Json;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Edition2026;

// Null is an unselected cell. An empty string clears a selected input.
public sealed record SectionClipboard(int First, string?[][] Cells, SectionRow?[] Options)
{
    public const string Format = "KHCA.SectionTable.v1";

    public static byte[] Copy(IReadOnlyList<SectionRow> rows, IEnumerable<(int Row,int Column)> selection)
    {
        var cells=selection.ToHashSet();
        int first=cells.Min(p=>p.Column), last=cells.Max(p=>p.Column);
        var lines=new List<string?[]>();
        var options=new List<SectionRow?>();
        foreach(int i in cells.Select(p=>p.Row).Distinct().Order())
        {
            var row=rows[i];
            lines.Add(Enumerable.Range(first,last-first+1)
                .Select(c=>cells.Contains((i,c)) ? row.Text((SectionField)c) : null).ToArray());
            SectionRow? extras=null;
            if(Enumerable.Range(1,(int)Middle).All(c=>cells.Contains((i,c))))
            {
                extras=new();
                foreach(var (field,value) in row)
                    if(field>Grade) extras[field]=value;
            }
            options.Add(extras);
        }
        return JsonSerializer.SerializeToUtf8Bytes(new SectionClipboard(first,lines.ToArray(),options.ToArray()));
    }

    public static int Paste(List<SectionRow> rows, (int Row,int Column)[] targets, string text,
        byte[]? data, HashSet<int> edits)
    {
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
            if(f==Road && value.Trim()=="고속국도" || !rows[i].Put(f,value)) rejected++;
            else edits.Add(i);
        }
        text=text.ReplaceLineEndings("\n").TrimEnd('\n');
        if(clip==null ? !text.Contains('\t') && !text.Contains('\n') :
           targets.Length>1 && clip.Cells.Length==1 && clip.Cells[0].Length==1)
        {
            var selection=targets.ToLookup(t=>t.Row);
            SectionRow? previous=null;
            for(int i=0;i<=targets.Max(t=>t.Row);i++)
            {
                var applied=rows[i].Resolve(previous);
                foreach(var (_,c) in selection[i])
                    if(c>0 && c<(int)Peak && !applied.Unused((SectionField)c)) Write(i,(SectionField)c,text);
                previous=rows[i].Resolve(previous);
            }
            return rejected;
        }
        int start=targets.Min(p=>p.Row), left=targets.Min(p=>p.Column);
        var lines=clip?.Cells ?? text.Split('\n').Select(line=>line.Split('\t')).ToArray();
        SectionRow? above=null;
        for(int r=0;r<start;r++) above=rows[r].Resolve(above);
        for(int n=0;n<lines.Length;n++)
        {
            int i=start+n;
            var line=lines[n];
            if(i>=SectionRow.Limit) { rejected+=line.Length; continue; }
            if(i==rows.Count) rows.Add(new());
            var row=rows[i];
            if(clip==null && left==1 && line.Length>=19)
            {
                rejected+=row.PasteSheet(line.Select(s=>s!).ToArray(),above);
                edits.Add(i);
            }
            else
            {
                bool whole=clip?.Options[n]!=null && left<=1;
                for(int j=0;j<line.Length;j++)
                {
                    if(line[j] is not string value) continue;
                    if(clip!=null && (clip.First+j==0 || clip.First+j>=(int)Peak)) continue;
                    var f=(SectionField)(whole ? clip!.First+j : left+j);
                    if(f<=Number || f>=Peak || clip==null && row.Resolve(above).Unused(f)) continue;
                    Write(i,f,value);
                }
                if(whole)
                    for(var f=Light;f<=Maximum;f++) Write(i,f,clip!.Options[n]!.Text(f));
            }
            above=row.Resolve(above);
        }
        return rejected;
    }
}
