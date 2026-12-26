using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private readonly HashSet<SectionRow> checkedRows=[];
    private readonly Label selectionCount=new() { TextAlign=ContentAlignment.MiddleCenter,ForeColor=DesktopTheme.AccentText };
    private readonly RoundedButton clearChecks=new() { Text="선택 해제" };
    private readonly System.Windows.Forms.Timer edgeScroll=new() { Interval=120 };
    private int[]? dragging;
    private int gap=-1;
    private Point dragStart;
    private int[] CheckedIndices()=>Enumerable.Range(0,rows.Count).Where(i=>rows[i].Count>0 && checkedRows.Contains(rows[i])).ToArray();

    private void InitRows()
    {
        commands.Controls.AddRange([selectionCount,clearChecks]);
        commands.Controls.SetChildIndex(selectionCount,2);
        clearChecks.Click+=(_,_)=>CheckRows([]);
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
        FitCommands();
    }

    private void RefreshChecks()
    {
        checkedRows.RemoveWhere(r=>r.Count==0 || !rows.Contains(r));
        selectionCount.Visible=clearChecks.Visible=checkedRows.Count>0;
        selectionCount.Text=$"{checkedRows.Count}개 선택";
        if(grid.IsHandleCreated) grid.InvalidateCell(0,-1);
    }

    private void FitCommands()
    {
        count.Size=new Size(Px(88),Px(32));
        count.Margin=new Padding(Px(16),Px(8),Px(4),0);
        selectionCount.Size=new Size(Px(80),Px(32));
        selectionCount.Margin=new Padding(0,Px(8),0,0);
        foreach(Button button in commands.Controls.OfType<Button>())
        {
            int width=button is ExcelButton excel ? excel.RequiredWidth : Px(88);
            button.Size=new Size(width,Px(32));
            button.Margin=new Padding(0,Px(8),Px(8),0);
        }
        int used=commands.Controls.Cast<Control>().Where(c=>checkedRows.Count>0 || c!=selectionCount && c!=clearChecks)
            .Sum(c=>c.Width+c.Margin.Horizontal);
        // The docked flow panel can still have its previous width during the grid resize.
        int widthAvailable=ClientSize.Width-Padding.Horizontal;
        int space=widthAvailable-used-Px(8);
        bool wrap=space<0;
        commands.WrapContents=wrap;
        commands.SetFlowBreak(clearChecks,wrap && checkedRows.Count>0);
        commands.SetFlowBreak(commands.Controls[4],wrap && checkedRows.Count==0);
        int height=Px(wrap ? 88 : 48);
        commands.MinimumSize=new Size(0,height);
        commands.MaximumSize=new Size(0,height);
        commands.Height=height;
        if(wrap) space=widthAvailable-download.Width-upload.Width-Px(24);
        download.Margin=new Padding(Math.Max(0,space),Px(8),Px(8),0);
    }

    private void DrawNumber(Graphics g,Rectangle box,int i)
    {
        bool header=i<0;
        bool used=!header && rows[i].Count>0;
        if(used)
        {
            using var brush=new SolidBrush(DesktopTheme.Muted);
            for(int x=5;x<=9;x+=4)
                for(int y=-5;y<=5;y+=5)
                    g.FillEllipse(brush,box.X+Px(x),box.Y+box.Height/2+Px(y),Px(2),Px(2));
        }
        if(header || used)
        {
            bool on=header ? checkedRows.Count>0 : checkedRows.Contains(rows[i]);
            var check=new Rectangle(box.X+Px(16),box.Y+(box.Height-Px(16))/2,Px(16),Px(16));
            DesktopTheme.Round(g,check,Px(4),on ? DesktopTheme.Accent : Color.White,on ? DesktopTheme.Accent : DesktopTheme.Muted);
            if(on) DrawText(g,header && checkedRows.Count!=rows.Count(r=>r.Count>0) ? "−" : "✓",check,Color.White,
                DesktopTheme.Bold(grid),TextFormatFlags.HorizontalCenter);
        }
        var label=Rectangle.FromLTRB(box.Left+Px(34),box.Top,box.Right-1,box.Bottom);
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
        if(i>=0 && (rows[i].Count==0 || e.X>Px(36))) return false;
        if(!grid.EndEdit()) return true;
        grid.Focus();
        if(i<0)
            CheckRows(checkedRows.Count==rows.Count(r=>r.Count>0) ? [] :
                Enumerable.Range(0,rows.Count).Where(j=>rows[j].Count>0).ToArray());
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
        if(indices.Length==0 && rows[Current].Count>0) indices=[Current];
        if(indices.Length==0) return;
        int destination=step<0 ? indices[0]-1 : indices[^1]+2;
        if(destination>=0 && destination<=rows.Count) ChangeRows(RowOperation.Move,indices,destination);
    }
}
