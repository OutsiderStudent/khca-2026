using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private readonly HashSet<SectionRow> checkedRows=[];
    private readonly System.Windows.Forms.Timer edgeScroll=new() { Interval=120 };
    private int[]? dragging;
    private int gap=-1;
    private Point dragStart;
    private int[] CheckedIndices()=>Enumerable.Range(0,rows.Count).Where(i=>checkedRows.Contains(rows[i])).ToArray();

    private void InitRows()
    {
        commands.ClearRequested+=()=>CheckRows([]);
        edgeScroll.Tick+=(_,_)=>DragAt(grid.PointToClient(Cursor.Position),true);
        grid.MouseCaptureChanged+=(_,_)=> { if(!grid.Capture) EndDrag(false); };
        Disposed+=(_,_)=>edgeScroll.Dispose();
    }

    internal void CheckRows(int[] indices)
    {
        foreach(int index in CheckedIndices().Union(indices)) grid.InvalidateRow(index);
        checkedRows.Clear();
        foreach(int index in indices) checkedRows.Add(rows[index]);
        RefreshChecks();
        PositionOptions();
    }

    private void RefreshChecks()
    {
        checkedRows.RemoveWhere(r=>!rows.Contains(r));
        commands.ShowChecks(checkedRows.Count);
        if(grid.IsHandleCreated) grid.InvalidateCell(0,-1);
    }

    private void DrawNumber(Graphics g,Rectangle box,int i)
    {
        bool header=i<0;
        if(!header) TablePaint.DrawGrip(g,this,box);
        int selected=header ? checkedRows.Count(r=>r.Count>0) : 0;
        TablePaint.DrawCheck(g,this,box,header ? selected>0 : checkedRows.Contains(rows[i]),
            header && selected!=rows.Count(r=>r.Count>0));
        // One step lower for the row number: its line then matches the values of the row.
        int lower=header ? 0 : Px(1);
        var label=Rectangle.FromLTRB(box.Left+Px(34),box.Top+lower,box.Right-1,box.Bottom+lower);
        DrawText(g,header ? "선택" : (i+1).ToString(),label,i==Current ? DesktopTheme.AccentText : DesktopTheme.Muted,
            grid.Font,TextFormatFlags.HorizontalCenter);
    }

    private bool RowMouseDown(MouseEventArgs e)
    {
        if(e.Button!=MouseButtons.Left) return false;
        var hit=grid.HitTest(e.X,e.Y);
        if(hit.ColumnIndex!=0) return false;
        int i=hit.RowIndex;
        if(i<0 && e.Y<Px(28)) return false;
        if(i>=0 && e.X>Px(36)) return false;
        if(!grid.EndEdit()) return true;
        grid.Focus();
        if(i<0)
        {
            bool all=rows.Where(r=>r.Count>0).All(checkedRows.Contains);
            CheckRows(Enumerable.Range(0,rows.Count)
                .Where(j=>rows[j].Count==0 ? checkedRows.Contains(rows[j]) : !all).ToArray());
        }
        else if(e.X>=Px(14))
            CheckRows(checkedRows.Contains(rows[i]) ? CheckedIndices().Except([i]).ToArray() : [..CheckedIndices(),i]);
        else
        {
            dragging=checkedRows.Contains(rows[i]) ? CheckedIndices() : [i];
            dragStart=e.Location;
            grid.Capture=true;
        }
        return true;
    }

    private void DragAt(Point point,bool scroll)
    {
        if(dragging==null || gap<0 && Math.Abs(point.Y-dragStart.Y)<Px(4)) return;
        int direction=point.Y<grid.ColumnHeadersHeight+Px(20) ? -1 : point.Y>grid.Height-Px(36) ? 1 : 0;
        edgeScroll.Enabled=direction!=0;
        if(scroll && direction!=0)
            grid.FirstDisplayedScrollingRowIndex=Math.Clamp(grid.FirstDisplayedScrollingRowIndex+direction,0,rows.Count-1);
        int next=Math.Max(0,grid.FirstDisplayedScrollingRowIndex);
        while(next<rows.Count && grid.Rows[next].Displayed)
        {
            var box=grid.GetRowDisplayRectangle(next,false);
            if(point.Y<box.Top+box.Height/2) break;
            next++;
        }
        if(gap==next) return;
        if(gap<0) foreach(int index in dragging) grid.InvalidateRow(index);
        InvalidateGap();
        gap=next;
        InvalidateGap();
    }

    private int GapY()=>gap<0 ? -1 : gap<rows.Count ? grid.GetRowDisplayRectangle(gap,false).Top :
        grid.GetRowDisplayRectangle(rows.Count-1,false).Bottom;

    private void InvalidateGap()
    {
        if(gap>=0) grid.Invalidate(new Rectangle(0,GapY()-Px(4),grid.Width,Px(8)));
    }

    private void EndDrag(bool drop)
    {
        if(dragging is not { } indices) return;
        int destination=gap;
        edgeScroll.Stop();
        InvalidateGap();
        gap=-1;
        dragging=null;
        grid.Capture=false;
        foreach(int i in indices) grid.InvalidateRow(i);
        if(drop && destination>=0) ChangeRows(RowOperation.Move,indices,destination);
    }

    private void MoveRows(int step)
    {
        var indices=CheckedIndices();
        if(indices.Length==0) indices=[Current];
        int destination=step<0 ? indices[0]-1 : indices[^1]+2;
        if(destination>=0 && destination<=rows.Count) ChangeRows(RowOperation.Move,indices,destination);
    }
}
