using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private static readonly int[] Widths = [66,82,112,70,42,46,62,54,42,42,42,44,64,44,44,68,44,46,76,46,72,54,54];
    private static readonly string[] Titles = ["","노선","구간","도로구분","지역","차로수\n(왕복)","종류","설계속도\n(km/h)",
        "주기\n(초)","녹색\n(초)","길이\n(km)","신호 수\n(개)","일교통량\n(대/일)","K","D","시간교통량\n(대/시)","PHF",
        "중차량\n(%)","첨두교통류율\n(대/시)","V/c","밀도\n(pc/km/차로)","통행속도\n(km/h)","서비스\n수준"];
    private static readonly (int First,int Last,string Label)[] Groups =
        [(0,4,"구간"),(5,7,"① 도로 조건"),(8,11,"② 단속류만 넣는 값"),(12,18,"③ 교통량"),(19,22,"④ 분석 결과")];
    private static readonly (int First,int Last,string Label)[] FreewayGroups =
        [(0,3,"구간"),(4,5,"① 도로 조건"),(6,11,"② 교통량"),(12,15,"③ 분석 결과")];
    private Font? italic;
    private bool fitting, narrow, fillQueued;

    private void FillViewport()
    {
        if(fillQueued || !grid.IsHandleCreated || grid.IsDisposed) return;
        fillQueued=true;
        grid.BeginInvoke((Action)(()=>
        {
            fillQueued=false;
            if(grid.IsDisposed || syncing || grid.IsCurrentCellInEditMode) return;
            int available=grid.ClientSize.Height-Px(68)-(narrow ? SystemInformation.HorizontalScrollBarHeight : 0);
            int target=Math.Clamp(available/Px(40),1,SectionRow.Limit);
            if(target<=rows.Count) return;
            syncing=true;
            while(rows.Count<target) rows.Add(new());
            history.IncludeBlankRows(rows);
            grid.RowCount=target;
            while(analyses.Count<target) RefreshRow(analyses.Count);
            syncing=false;
        }));
    }

    private void ClipCard()
    {
        if(Width<2 || Height<2) return;
        using var path=DesktopTheme.RoundedPath(ClientRectangle,Px(10));
        Region=new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(DesktopTheme.Background);
        DesktopTheme.Round(e.Graphics,new Rectangle(0,0,Width-1,Height-1),Px(10),DesktopTheme.Surface,DesktopTheme.Divider);
    }

    // The bars at the top and bottom of the card lie over its rounded corners, so they draw that part of the outline.
    private void OutlineOn(Panel bar)
    {
        bar.Paint+=(_,e)=>
        {
            var state=e.Graphics.Save();
            e.Graphics.TranslateTransform(-bar.Left,-bar.Top);
            DesktopTheme.Round(e.Graphics,new Rectangle(0,0,Width-1,Height-1),Px(10),DesktopTheme.Surface,DesktopTheme.Divider);
            e.Graphics.Restore(state);
        };
        bar.SizeChanged+=(_,_)=>bar.Invalidate();
    }

    private int Px(int value) => DesktopTheme.Px(this,value);

    private void Fit()
    {
        if (fitting || grid.Columns.Count!=schema.Fields.Count+1) return;
        fitting=true;
        try
        {
            grid.ColumnHeadersHeight=Px(68);
            int rowHeight=Px(40);
            grid.RowTemplate.MinimumHeight=rowHeight;
            grid.RowTemplate.Height=rowHeight;
            foreach (DataGridViewRow row in grid.Rows)
            {
                if(row.MinimumHeight!=rowHeight) row.MinimumHeight=rowHeight;

            }
            PositionOptions();
            grid.Columns[DetailColumn].Width=Px(38);
            int available=StripWidth-2-Px(38);
            int original=schema.Fields.Sum(field=>Widths[(int)field]);
            int minimum=Px(original-(schema.IsFreeway ? 40 : 56));
            int width=available<minimum ? Px(original) : available;
            int basis=Math.Max(Px(original),width);
            // Reserve the whole unit first, before distributing space to the two text columns.
            int title=TextRenderer.MeasureText(Titles[(int)Density].Split('\n')[1],grid.Font,
                Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix).Width;
            int densityExtra=Math.Max(0,title+Px(6)-Widths[(int)Density]*basis/original);
            int sum=0;
            for(int i=0;i<schema.Fields.Count;i++)
            {
                int logical=Widths[(int)schema.Fields[i]];
                int size=(sum+logical)*basis/original-sum*basis/original;
                int extra=width-basis-densityExtra;
                if(schema.Fields[i]==Density) size+=densityExtra;
                if(i==1) size+=extra*2/5;
                if(i==2) size+=extra-extra*2/5;
                if(grid.Columns[i].Width!=size) grid.Columns[i].Width=size;
                sum+=logical;
            }
            narrow=available<width;
            FillViewport();
            FitCommands();
            FitNotices();
            legend.Height=Px(40);
            italic?.Dispose();
            italic=new Font(grid.Font,FontStyle.Italic);
        }
        finally { fitting=false; }
    }

    private string Display(int i, SectionField field)
    {
        var a=analyses[i];
        var applied=a.Applied;
        if(field==Number) return (i+1).ToString();
        if(applied.Unused(field)) return "";
        if(field is >=Peak and <=Grade)
        {
            if(a.Result is not { } result) return "";
            if(field==Grade) return result.Reference==null ? result.Los : "참고";
            return result.Display[field switch { Peak=>1, Ratio=>3, Density=>4, _=>5 }];
        }
        if(field==Hour && a.Volume.HasValue) return a.Volume.Value.ToString("N0");
        if(field==Daily && applied.ContainsKey(field)) return applied.Value(field).ToString("N0");
        if(field is K or D or Phf && applied.ContainsKey(field)) return applied.Value(field).ToString("0.00####");
        if(field==Middle && applied.ContainsKey(field)) return applied.Value(field).ToString("0.0###");
        return applied.Text(field);
    }

    private void DrawText(Graphics graphics,string text,Rectangle box,Color ink,Font font,TextFormatFlags align)
    {
        var flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.PreserveGraphicsClipping;
        var lines=text.Split('\n');
        var width=lines.Max(s=>TextRenderer.MeasureText(graphics,s,font,Size.Empty,TextFormatFlags.NoPadding).Width);
        using var small=width>box.Width && box.Width>0
            ? new Font(font.FontFamily,font.Size*Math.Max(.74f,(float)box.Width/width),font.Style) : null;
        font=small ?? font;
        int h=box.Height/lines.Length;
        for(int i=0;i<lines.Length;i++)
            TextRenderer.DrawText(graphics,lines[i],font,new Rectangle(box.X,box.Y+i*h,box.Width,h),ink,
                flags|align|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter);
    }

    private int GroupIndex(int column)
    {
        if(column==DetailColumn) return 1;
        return Array.FindIndex(schema.IsFreeway ? FreewayGroups : Groups,
            group=>column>=group.First && column<=group.Last);
    }

    private void PaintGroups(object? sender, PaintEventArgs e)
    {
        var groups=schema.IsFreeway ? FreewayGroups : Groups;
        var columns=grid.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible)
            .OrderBy(c=>c.DisplayIndex).ToArray();
        if(columns.Length==0) return;
        int last=grid.Rows.GetLastRow(DataGridViewElementStates.Displayed);
        int bottom=last<0 ? grid.ColumnHeadersHeight : grid.GetRowDisplayRectangle(last,true).Bottom;
        int x=grid.GetCellDisplayRectangle(columns[0].Index,-1,false).Left;
        int pinned=x+columns.Where(c=>c.Frozen).Sum(c=>c.Width);
        int offset=grid.HorizontalScrollingOffset;
        using var divider=new SolidBrush(Color.FromArgb(140,116,224));
        // Lay out complete groups in document coordinates. Only the viewport clips the title.
        foreach(var group in columns.GroupBy(c=>GroupIndex(c.Index)))
        {
            int width=group.Sum(c=>c.Width);
            bool anchored=group.First().Frozen;
            int left=x-(anchored ? 0 : offset);
            int right=Math.Max(pinned,x+width-offset);
            int start=anchored ? x : Math.Max(left,pinned);
            x+=width;
            if(right<=start || start>=grid.ClientSize.Width) continue;
            bool dark=group.Key%2==1;
            using var brush=new SolidBrush(dark ? Color.FromArgb(216,205,250) : Color.FromArgb(239,234,253));
            var band=new Rectangle(start,0,right-start,Px(28));
            e.Graphics.FillRectangle(brush,band);
            var ink=dark ? Color.FromArgb(56,33,143) : Color.FromArgb(75,47,184);
            var saved=e.Graphics.Save();
            e.Graphics.SetClip(band,System.Drawing.Drawing2D.CombineMode.Intersect);
            // A partly scrolled group keeps its title centred in the visible part while it fits there.
            int visible=Math.Min(right,grid.ClientSize.Width)-start;
            int needed=TextRenderer.MeasureText(groups[group.Key].Label,DesktopTheme.Bold(grid),Size.Empty,TextFormatFlags.NoPadding).Width+Px(8);
            if(visible>=Math.Min(width,needed)) TextRenderer.DrawText(e.Graphics,groups[group.Key].Label,DesktopTheme.Bold(grid),
                new Rectangle(start,0,visible,band.Height),ink,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.PreserveGraphicsClipping);
            e.Graphics.Restore(saved);
            if(group.Key!=0 && left>=pinned)
                e.Graphics.FillRectangle(divider,left-1,0,Px(2),bottom);
        }
        if(gap>=0 && dragging!=null)
        {
            using var veil=new SolidBrush(Color.FromArgb(155,Color.White));
            foreach(int index in dragging)
                if(grid.Rows[index].Displayed) e.Graphics.FillRectangle(veil,grid.GetRowDisplayRectangle(index,true));
            using var line=new SolidBrush(DesktopTheme.Accent);
            e.Graphics.FillRectangle(line,0,GapY()-Px(1),grid.Width,Px(3));
        }
    }

    private void PaintCell(object? sender,DataGridViewCellPaintingEventArgs e)
    {
        int i=e.RowIndex,c=e.ColumnIndex;
        if(c<0 || i>=analyses.Count || syncing) return;
        e.Handled=true;
        var g=e.Graphics!;
        var rect=e.CellBounds;
        bool detail=c==DetailColumn;
        var field=detail ? Number : schema.Fields[c];
        if(i>=0)
        {
            int height=Px(40);
            if(rect.Height>height)
            {
                using var background=new SolidBrush(OptionFill);
                g.FillRectangle(background,rect.X,rect.Y+height,rect.Width,rect.Height-height);
            }
            rect.Height=height;
        }
        var a=i<0 ? null : analyses[i];
        bool missing=a?.Missing.Contains(field)==true;
        bool inherited=i>=0 && SectionRow.Inherited.Contains(field) && !rows[i].ContainsKey(field);
        bool fallback=i>=0 && field is K or D or Phf && !rows[i].ContainsKey(field);
        bool focus=i>=0 && grid.CurrentCellAddress==new Point(c,i);
        bool marked=a!=null && Marked(a);
        var fill=i<0 ? (GroupIndex(c)%2==1 ? Color.FromArgb(243,239,253) : DesktopTheme.HeaderFill) :
            a!.Applied.Unused(field) ? DesktopTheme.DisabledFill :
            missing ? Color.FromArgb(255,241,220) : focus ? Color.White :
            i==Current || grid[c,i].Selected ? DesktopTheme.AccentTint :
            marked ? highlightFill :
            field>=Peak || field==Hour && !rows[i].ContainsKey(Hour) ? DesktopTheme.HeaderFill : DesktopTheme.Surface;
        using var brush=new SolidBrush(fill);
        g.FillRectangle(brush,rect);
        bool wrong=refused.Count>0 && i>=0 && refused.Contains((rows[i],field)) && !detail;
        using var pen=new Pen(wrong ? Color.Firebrick : focus ? DesktopTheme.Accent : missing ? Color.FromArgb(224,160,74) : Color.FromArgb(225,229,235),
            focus || wrong ? Px(2) : 1) { Alignment=System.Drawing.Drawing2D.PenAlignment.Inset };
        if(focus || missing || wrong) g.DrawRectangle(pen,rect.X,rect.Y,rect.Width-1,rect.Height-1);
        else
        {
            g.DrawLine(pen,rect.Right-1,rect.Top,rect.Right-1,rect.Bottom-1);
            g.DrawLine(pen,rect.Left,rect.Bottom-1,rect.Right-1,rect.Bottom-1);
        }
        if(marked && c==0)
        {
            using var bar=new SolidBrush(highlightBar);
            g.FillRectangle(bar,rect.Left,rect.Top,Px(4),rect.Height);
        }
        if(i<0) { rect.Y+=Px(28);rect.Height-=Px(28); }
        if(detail)
        {
            if(i<0) DrawText(g,"상세",rect,DesktopTheme.Muted,grid.Font,TextFormatFlags.HorizontalCenter);
            else
            {
                bool shown=strips.ContainsKey(rows[i]);
                var box=new Rectangle(rect.X+(rect.Width-Px(20))/2,rect.Y+Px(10),Px(20),Px(20));
                DesktopTheme.Round(g,box,Px(6),shown ? DesktopTheme.Accent : Color.White,DesktopTheme.InputBorder);
                DesktopTheme.Sign(g,this,box,!shown,shown ? Color.White : DesktopTheme.AccentText);
                if(rows[i].Keys.Any(f=>f>=Light))
                {
                    using var dot=new SolidBrush(DesktopTheme.Accent);
                    g.FillEllipse(dot,box.Right-Px(6),box.Top-Px(2),Px(8),Px(8));
                }
            }
            return;
        }
        if(field==Number) { DrawNumber(g,rect,i); return; }
        rect.Inflate(-Px(i<0 ? 2 : 6),0);
        var text=i<0 ? Titles[(int)field] : Display(i,field);
        if(i>=0 && field==Grade && DesktopTheme.GradeColor(text) is { } color)
        {
            var chip=Rectangle.Inflate(rect,-Px(4),-Px(8));
            DesktopTheme.Round(g,chip,Px(6),color,color);
        }

        if(i>=0 && field==Flow && text=="단속류")
        {
            var pill=Rectangle.Inflate(rect,0,-Px(8));
            DesktopTheme.Round(g,pill,pill.Height/2,DesktopTheme.AccentTint,
                fill==DesktopTheme.AccentTint ? DesktopTheme.Accent : DesktopTheme.AccentTint);
        }
        var ink=field==Flow && text=="단속류" ? DesktopTheme.AccentText : fallback ? Color.FromArgb(102,112,128) : inherited || i<0 ? DesktopTheme.Muted : DesktopTheme.Text;
        var align=i<0 || field is Number or Flow or Area or Grade ? TextFormatFlags.HorizontalCenter :
            field is Route or Segment or Road ? TextFormatFlags.Left : TextFormatFlags.Right;
        if(i>=0 && (focus || rows[i].Count>0 && hoverCell==new Point(c,i)) && SectionRow.Choices(field).Length>0)
        {
            int center=e.CellBounds.Right-Px(8), y=rect.Top+rect.Height/2;
            using var arrow=new SolidBrush(focus ? DesktopTheme.AccentText : DesktopTheme.Muted);
            g.FillPolygon(arrow,new Point[] { new(center-Px(4),y-Px(2)),new(center+Px(4),y-Px(2)),new(center,y+Px(3)) });
            rect.X=e.CellBounds.Left+Px(2);
            rect.Width=center-Px(5)-rect.X;
        }
        if(inherited && italic!=null)
        {
            var state=g.Save();
            g.SetClip(Rectangle.Inflate(e.CellBounds,-1,-1),System.Drawing.Drawing2D.CombineMode.Intersect);
            if(align==TextFormatFlags.Right) rect.Offset(-Px(3),0);
            DrawText(g,text,rect,ink,italic,align|TextFormatFlags.NoClipping);
            g.Restore(state);
        }
        else if(i>=0 && field is Route or Segment) DrawName(g,text,rect,ink);
        else DrawText(g,text,rect,ink,grid.Font,align);
    }

    // Long names take two lines at the normal size. The full name is in the tooltip when even that is short.
    private void DrawName(Graphics g,string text,Rectangle box,Color ink)
    {
        if(SpacedText.Width(text,grid.Font)<=box.Width) { DrawText(g,text,box,ink,grid.Font,TextFormatFlags.Left); return; }
        int line=Math.Min(SpacedText.LineHeight(this,grid.Font),box.Height/2);
        var lines=SpacedText.Wrap(text,grid.Font,box.Width);
        var flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|
            TextFormatFlags.EndEllipsis|TextFormatFlags.PreserveGraphicsClipping;
        int y=box.Y+(box.Height-2*line)/2;
        TextRenderer.DrawText(g,lines[0],grid.Font,new Rectangle(box.X,y,box.Width,line),ink,flags);
        TextRenderer.DrawText(g,string.Join(" ",lines.Skip(1)),grid.Font,new Rectangle(box.X,y+line,box.Width,line),ink,flags);
    }
}
