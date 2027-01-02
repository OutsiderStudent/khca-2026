using Khcm.Edition2026;

namespace Khcm.Desktop;

// Entries the table could not take: say which cell and why where it happened, and keep the cell outlined
// until the next edit.
internal sealed partial class SectionTableView
{
    private readonly HashSet<(SectionRow Row,SectionField Field)> refused=[];
    private readonly MotionToolTip refusalTip=new();
    private readonly MotionToolTip nameTip=new();
    private Control? refusalOwner;

    private void InitRefusals()
    {
        Disposed+=(_,_)=> { refusalTip.Dispose(); nameTip.Dispose(); };
        grid.CellMouseEnter+=(_,e)=>
        {
            string? name=null;
            if(e.RowIndex>=0 && e.RowIndex<rows.Count && e.ColumnIndex>0 && e.ColumnIndex<schema.Fields.Count &&
                schema.Fields[e.ColumnIndex] is SectionField.Route or SectionField.Segment)
            {
                name=rows[e.RowIndex].Text(schema.Fields[e.ColumnIndex]);
                if(SpacedText.Wrap(name,grid.Font,Math.Max(1,grid.Columns[e.ColumnIndex].Width-Px(12))).Count<=2) name=null;
            }
            else if(e.RowIndex>=0 && e.RowIndex<analyses.Count && e.ColumnIndex>0 && e.ColumnIndex<schema.Fields.Count &&
                schema.Fields[e.ColumnIndex]==SectionField.Grade && analyses[e.RowIndex].Result is { Reference:{ } reason } result)
                name=$"V/c 기준 참고 등급 {result.Los}\n{reason}";
            nameTip.SetToolTip(grid,name);
        };
        grid.CellMouseLeave+=(_,_)=>nameTip.SetToolTip(grid,null);
    }

    private static string Place(int row,SectionField field)
    {
        var label=SectionRow.Labels[(int)field];
        return $"{row+1}행 {(label.IndexOf(" (",StringComparison.Ordinal) is > 0 and var unit ? label[..unit] : label)}";
    }

    private void Refuse(int row,SectionField field,string text,Control? editor=null)
    {
        ClearRefusals();
        refused.Add((rows[row],field));
        grid.InvalidateRow(row);
        text=text.Trim();
        if(text.Length>12) text=text[..12]+"…";
        string message=$"{Place(row,field)}에 '{text}'은(는) 넣을 수 없어 이전 값을 유지했습니다.\n입력 범위 {SectionRow.Accepted(field)}";
        int column=Array.IndexOf(schema.Fields.ToArray(),field);
        refusalOwner=editor ?? grid;
        var box=editor?.ClientRectangle ?? grid.GetCellDisplayRectangle(column,row,true);
        if(!box.IsEmpty) refusalTip.Show(message,refusalOwner,box.Left,editor==null ? box.Top+Px(42) : box.Bottom+Px(8),6000);
        else Status?.Invoke(message);
    }

    private void RefusedPaste(int count,List<(int Row,SectionField Field)> cells)
    {
        foreach(var (row,field) in cells)
            if(row<rows.Count) refused.Add((rows[row],field));
        grid.Invalidate();
        if (cells.Count == 0)
        {
            Status?.Invoke($"{count}개 칸을 넣지 못했습니다. 입력 범위와 형식을 확인하세요.");
            return;
        }
        var places=string.Join(", ",cells.Take(3).Select(cell=>Place(cell.Row,cell.Field)))+(count>3 ? " 등" : "");
        string message=$"{places} {count}개 칸을 넣지 못했습니다. 빨간 테두리로 표시했습니다.";
        refusalOwner=grid;
        if(grid.IsHandleCreated) refusalTip.Show(message,grid,Px(16),grid.ColumnHeadersHeight+Px(8),6000);
    }

    private void ClearRefusals()
    {
        if(refused.Count==0) return;
        refused.Clear();
        if(refusalOwner is { IsDisposed:false } owner) refusalTip.Hide(owner);
        refusalOwner=null;
        grid.Invalidate();
    }
}
