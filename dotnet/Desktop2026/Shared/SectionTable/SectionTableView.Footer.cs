namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private int hovered=-1;
    private bool noticeExpanded, collapsed;
    private Font? boldNotice;

    private static void SetBold(Control control,int pixels)
    {
        var font=new Font(control.Font.FontFamily,pixels*.75f,FontStyle.Bold);
        control.Font=font;
        control.Disposed+=(_,_)=>font.Dispose();
    }

    private void InitFooter()
    {
        notices.DrawMode=DrawMode.OwnerDrawFixed;
        notices.BackColor=DesktopTheme.Surface;
        notices.DrawItem+=DrawNotice;
        notices.MouseMove+=(_,e)=>
        {
            int next=notices.IndexFromPoint(e.Location);
            if(next==hovered) return;
            hovered=next;
            notices.Invalidate();
        };
        notices.MouseLeave+=(_,_)=> { hovered=-1; notices.Invalidate(); };
        notices.MouseClick+=(_,e)=>ActivateNotice(notices.IndexFromPoint(e.Location));
        notices.KeyDown+=(_,e)=>
        {
            if(e.KeyCode is Keys.Enter or Keys.Space)
            {
                e.SuppressKeyPress=true;
                ActivateNotice(Math.Max(0,notices.SelectedIndex));
            }
        };
        notices.FontChanged+=(_,_)=> { boldNotice?.Dispose(); boldNotice=null; };
        notices.Disposed+=(_,_)=>boldNotice?.Dispose();
        legend.Paint+=PaintLegend;
        SizeChanged+=(_,_)=>FitNotices();
    }

    internal void ActivateNotice(int index)
    {
        if(index<0 || index>=targets.Count) return;
        if(collapsed) { noticeExpanded=true; FitNotices(); }
        else Go(targets[index]);
    }

    private void FitNotices()
    {
        if(notices.IsDisposed) return;
        bool compact=!noticeExpanded && targets.Count>1 && (Height<Px(520) || Width<Px(960));
        if(compact!=collapsed || notices.Items.Count!=(compact ? 1 : targets.Count))
        {
            collapsed=compact;
            notices.BeginUpdate();
            notices.Items.Clear();
            foreach(int i in targets.Take(compact ? 1 : targets.Count))
                notices.Items.Add($"{i+1}행 · {analyses[i].Message.Trim()}");
            notices.EndUpdate();
        }
        notices.ItemHeight=Px(24);
        notices.Height=notices.ItemHeight*Math.Min(3,notices.Items.Count);
        notices.Visible=targets.Count>0;
        FitDrawer();
        notices.Invalidate();
    }

    private void DrawNotice(object? sender,DrawItemEventArgs e)
    {
        if(e.Index<0 || e.Index>=targets.Count) return;
        int i=targets[e.Index];
        if(i>=analyses.Count) return;
        boldNotice??=new Font(notices.Font,FontStyle.Bold);
        var box=e.Bounds;
        using var brush=new SolidBrush(hovered==e.Index || notices.Focused && e.Index==notices.SelectedIndex
            ? DesktopTheme.Hover : DesktopTheme.Surface);
        e.Graphics.FillRectangle(brush,box);
        DrawText(e.Graphics,$"{i+1}행",new Rectangle(Px(16),box.Y,Px(52),box.Height),DesktopTheme.Text,boldNotice,TextFormatFlags.Left);
        var suffix=collapsed ? $"   외 {targets.Count-1}건" : "";
        DrawText(e.Graphics,analyses[i].Message.Trim()+suffix,new Rectangle(Px(72),box.Y,Math.Max(1,box.Width-Px(80)),box.Height),
            DesktopTheme.Muted,notices.Font,TextFormatFlags.Left);
    }

    private void PaintLegend(object? sender,PaintEventArgs e)
    {
        int x=Px(12),h=legend.Height;
        bool small=legend.Width-(expand.Visible ? expand.Width : 0)<Px(660);
        void Item(string sample,string description,Color fill,Color edge)
        {
            int width=Px(sample=="" ? 16 : 36);
            if(sample=="")
            {
                var box=new Rectangle(x,(h-Px(16))/2,width,width);
                using var brush=new SolidBrush(fill);
                using var pen=new Pen(edge);
                e.Graphics.FillRectangle(brush,box);
                e.Graphics.DrawRectangle(pen,box);
            }
            else DrawText(e.Graphics,sample,new Rectangle(x,0,width,h),fill,
                sample=="기울임" ? italic ?? Font : Font,TextFormatFlags.Left);
            x+=width+Px(4);
            int w=TextRenderer.MeasureText(description,Font).Width;
            DrawText(e.Graphics,description,new Rectangle(x,0,w,h),DesktopTheme.Muted,Font,TextFormatFlags.Left);
            x+=w+Px(small ? 4 : 16);
        }
        Item("","꼭 넣을 칸",Color.FromArgb(255,241,220),Color.FromArgb(224,160,74));
        Item("","계산 결과",DesktopTheme.HeaderFill,DesktopTheme.Divider);
        Item("기울임",small ? "이어짐" : "윗줄에서 이어진 값",DesktopTheme.Muted,Color.Empty);
        Item("0.95",small ? "기본값" : "비워서 적용한 기본값",Color.FromArgb(102,112,128),Color.Empty);
        Item("","안 쓰는 칸",DesktopTheme.DisabledFill,DesktopTheme.Divider);
        if(!small && !expand.Visible) Item("＋•","상세값을 넣은 행",DesktopTheme.Accent,Color.Empty);
        if(legend.Width-x>Px(360) && !expand.Visible)
            DrawText(e.Graphics,"엑셀에서 복사한 여러 칸을 Ctrl+V로 붙여 넣을 수 있습니다.",
                new Rectangle(x,0,legend.Width-x-Px(16),h),DesktopTheme.Muted,Font,TextFormatFlags.Right);
    }
}
