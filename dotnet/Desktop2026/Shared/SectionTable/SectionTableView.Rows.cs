using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private readonly HashSet<SectionRow> checkedRows=[];
    private readonly Label selectionCount=new() { TextAlign=ContentAlignment.MiddleCenter,ForeColor=DesktopTheme.AccentText };
    private readonly RowButton clearChecks=new() { Text="선택 해제" };
    private readonly System.Windows.Forms.Timer edgeScroll=new() { Interval=120 };
    private int[]? dragging;
    private int gap=-1;
    private Point dragStart;
    private int[] CheckedIndices()=>Enumerable.Range(0,rows.Count).Where(i=>checkedRows.Contains(rows[i])).ToArray();

    private void InitRows()
    {
        commands.Controls.AddRange([selectionCount,clearChecks]);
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
        checkedRows.RemoveWhere(r=>!rows.Contains(r));
        selectionCount.Visible=clearChecks.Visible=checkedRows.Count>0;
        selectionCount.Text=$"{checkedRows.Count}개 선택";
        if(grid.IsHandleCreated) grid.InvalidateCell(0,-1);
    }

    private readonly MotionToolTip commandTips=new();
    private bool fittingCommands;

    private void FitCommands()
    {
        if(fittingCommands || commands.IsDisposed || commands.ClientSize.Width<=0) return;
        fittingCommands=true;
        commands.SuspendLayout();
        try
        {
            commands.Height=Px(48);
            var items=commands.Controls.Cast<Control>()
                .Where(c=>checkedRows.Count>0 || c!=selectionCount && c!=clearChecks).ToArray();
            int width=commands.ClientSize.Width;
            int Measure(Control c,string text)=>TextRenderer.MeasureText(text,
                c is ExcelButton ? DesktopTheme.Bold(c) : c.Font,Size.Empty,TextFormatFlags.SingleLine).Width;
            string Caption(Control c,int mode)
            {
                if(c is not Button) return c.Text;
                string full=c.AccessibleName ?? c.Text;
                return mode switch { 0=>full, 1=>full[(full.IndexOf(' ')+1)..], _=>"" };
            }
            int Desired(Control c,int mode)
            {
                if(c is not Button) return Measure(c,c.Text)+Px(4);
                if(mode==2) return Px(32);
                return Measure(c,Caption(c,mode))+Px(c is ExcelButton ? 52 : 28);
            }
            int mode=0;
            while(mode<2 && items.Sum(c=>Desired(c,mode))+Px(32+8*(items.Length-1))>width) mode++;
            int gap=Px(mode==2 ? 4 : 8),inset=Px(mode==2 ? 4 : 16);
            int x=inset;
            foreach(var item in items)
            {
                if(item==download) x=width-inset-Desired(download,mode)-gap-Desired(upload,mode);
                if(item is Button) item.Text=Caption(item,mode);
                int w=Desired(item,mode);
                item.SetBounds(x,Px(8),w,Px(32));
                x+=w+gap;
            }
        }
        finally
        {
            commands.ResumeLayout(false);
            fittingCommands=false;
        }
    }

    private void DrawNumber(Graphics g,Rectangle box,int i)
    {
        bool header=i<0;
        if(!header)
        {
            using var brush=new SolidBrush(DesktopTheme.Muted);
            for(int x=5;x<=9;x+=4)
                for(int y=-5;y<=5;y+=5)
                    g.FillEllipse(brush,box.X+Px(x),box.Y+box.Height/2+Px(y),Px(2),Px(2));
        }
        {
            int selected=header ? checkedRows.Count(r=>r.Count>0) : 0;
            bool on=header ? selected>0 : checkedRows.Contains(rows[i]);
            var check=new Rectangle(box.X+Px(16),box.Y+(box.Height-Px(16))/2,Px(16),Px(16));
            DesktopTheme.Round(g,check,Px(4),on ? DesktopTheme.Accent : Color.White,on ? DesktopTheme.Accent : DesktopTheme.Muted);
            if(on && header && selected!=rows.Count(r=>r.Count>0)) DesktopTheme.Sign(g,this,check,false,Color.White);
            else if(on)
            {
                var smoothing=g.SmoothingMode;
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var tick=new Pen(Color.White,Math.Max(1.6f,check.Width*.12f));
                g.DrawLines(tick,new PointF[] { new(check.X+check.Width*.25f,check.Y+check.Height*.52f),
                    new(check.X+check.Width*.43f,check.Y+check.Height*.70f),new(check.X+check.Width*.75f,check.Y+check.Height*.32f) });
                g.SmoothingMode=smoothing;
            }
        }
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
