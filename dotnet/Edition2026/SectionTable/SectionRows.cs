using static Khcm.Edition2026.SectionField;

namespace Khcm.Edition2026;

internal enum RowOperation { Add, Copy, Delete, Move }

internal static class SectionRows
{
    internal static bool ApplyOptions(SectionRow source,SectionRow target,SectionRow applied)
    {
        bool changed=false;
        foreach(var (field,value) in source)
        {
            if(field<Light || applied.Unused(field) || target.Text(field)==value) continue;
            target[field]=value;
            changed=true;
        }
        return changed;
    }

    // Destination is a gap in the original table. Keep row identity for check marks and editors.
    internal static string? Change(List<SectionRow> rows, SectionLayout layout, RowOperation action,
        int[] indices, int destination, out int focus)
    {
        focus=indices[0];
        var next=rows.ToList();
        var originals=new Dictionary<SectionRow,(string Route,SectionRow Applied)>();
        string route="";
        SectionRow? above=null;
        foreach(var row in rows)
        {
            if(row.Count==0 || row.ContainsKey(Route)) route=row.Text(Route);
            above=layout.Resolve(row,above);
            originals[row]=(route,above);
        }
        var block=indices.Select(i=>rows[i]).ToList();
        if(action is RowOperation.Move or RowOperation.Delete)
        {
            foreach(int i in indices.Reverse()) next.RemoveAt(i);
            destination-=indices.Count(i=>i<destination);
        }
        if(action!=RowOperation.Delete)
        {
            if(action==RowOperation.Add) block=[new()];
            if(action==RowOperation.Copy)
                for(int i=0;i<block.Count;i++)
                {
                    var copy=new SectionRow(block[i]);
                    originals[copy]=originals[block[i]];
                    block[i]=copy;
                }
            focus=destination;
            next.InsertRange(destination,block);
            if(next.Count>SectionRow.Limit)
            {
                if(destination+block.Count>SectionRow.Limit || next.Skip(SectionRow.Limit).Any(r=>r.Count>0))
                    return "최대 150행입니다.";
                next.RemoveRange(SectionRow.Limit,next.Count-SectionRow.Limit);
            }
        }

        // Stage repairs first. A blank has no explicit 'do not inherit' representation.
        var repairs=new List<(SectionRow Row,SectionField Field,string Value)>();
        route="";
        above=null;
        foreach(var row in next)
        {
            if(row.Count==0) { above=null; route=""; continue; }
            var original=originals[row];
            var restored=new SectionRow(row);
            if(original.Route!="" && !row.ContainsKey(Route) && route!=original.Route)
            {
                restored[Route]=original.Route;
                repairs.Add((row,Route,original.Route));
            }
            if(restored.ContainsKey(Route)) route=restored.Text(Route);
            var applied=layout.Resolve(restored,above);
            foreach(var field in SectionRow.Inherited)
            {
                if(!layout.Accepts(field) || applied.Text(field)==original.Applied.Text(field)) continue;
                if(!original.Applied.TryGetValue(field,out var value))
                    return $"빈 {SectionRow.Labels[(int)field]} 칸이 새 값을 이어받습니다. 먼저 입력하거나 빈 줄로 구분하세요.";
                applied[field]=value;
                repairs.Add((row,field,value));
            }
            above=applied;
        }
        foreach(var item in repairs) item.Row[item.Field]=item.Value;
        rows.Clear();
        rows.AddRange(next);
        return null;
    }
}
