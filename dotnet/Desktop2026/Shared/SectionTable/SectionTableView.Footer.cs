namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private int hovered=-1;
    private readonly Panel noticeCard=new() { BackColor=DesktopTheme.Background };
    private readonly Panel footerHost=new() { Dock=DockStyle.Bottom,Visible=false,BackColor=DesktopTheme.Background };
    private static readonly Color NoticeFill=Color.FromArgb(255,251,244);
    private bool below;

    internal void Mount(TabPage page)
    {
        page.Controls.AddRange([this,footerHost]);
    }

    private void LocateNotices(bool underTable)
    {
        below=underTable;
        var parent=below ? footerHost : detailPanel;
        if(noticeCard.Parent!=parent) parent.Controls.Add(noticeCard);
        FitNotices();
        ResizeCards();
    }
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
        noticeCard.Controls.Add(notices);
        notices.Dock=DockStyle.None;
        notices.BackColor=NoticeFill;
        noticeCard.Paint+=(_,e)=>
        {
            if(noticeCard.Width<4 || noticeCard.Height<4) return;
            var box=noticeCard.ClientRectangle;
            DesktopTheme.Round(e.Graphics,box,Px(10),NoticeFill,Color.FromArgb(224,160,74));
            DrawText(e.Graphics,$"확인할 구간 {targets.Count}개",new Rectangle(Px(16),0,box.Width-Px(32),Px(36)),
                Color.FromArgb(148,75,9),DesktopTheme.Bold(this),TextFormatFlags.Left);
        };
        noticeCard.SizeChanged+=(_,_)=>noticeCard.Invalidate();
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
        Go(targets[index]);
    }

    private int NoticeHeight=>Px(44)+notices.ItemHeight*Math.Min(below ? 2 : 5,targets.Count);

    private void FitNotices()
    {
        if(notices.IsDisposed || noticeCard.IsDisposed) return;
        if(notices.Items.Count!=targets.Count)
        {
            notices.BeginUpdate();
            notices.Items.Clear();
            foreach(int i in targets) notices.Items.Add($"{i+1}행 · {analyses[i].Message.Trim()}");
            notices.EndUpdate();
        }
        notices.ItemHeight=Px(below ? 24 : 56);
        noticeCard.Visible=targets.Count>0;
        if(below)
        {
            // Set the reservation before making a previously empty docked footer visible.
            int required=NoticeHeight+Px(16);
            footerHost.MinimumSize=new Size(0,required);
            footerHost.Height=required;
            noticeCard.SetBounds(0,Px(16),footerHost.ClientSize.Width,NoticeHeight);
            noticeCard.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        }
        else noticeCard.Anchor=AnchorStyles.Top|AnchorStyles.Left;
        footerHost.Visible=below && targets.Count>0;
        PositionNotices();
        notices.Invalidate();
        noticeCard.Invalidate();
        FitDrawer();
    }

    private void PositionNotices()
    {
        notices.SetBounds(Px(8),Px(36),Math.Max(1,noticeCard.Width-Px(16)),Math.Max(1,NoticeHeight-Px(44)));
    }

    private void DrawNotice(object? sender,DrawItemEventArgs e)
    {
        if(e.Index<0 || e.Index>=targets.Count) return;
        int i=targets[e.Index];
        if(i>=analyses.Count) return;
        boldNotice??=new Font(notices.Font,FontStyle.Bold);
        var box=e.Bounds;
        using var brush=new SolidBrush(hovered==e.Index || notices.Focused && e.Index==notices.SelectedIndex
            ? DesktopTheme.Hover : NoticeFill);
        e.Graphics.FillRectangle(brush,box);
        var a=analyses[i];
        var chip=new Rectangle(Px(4),box.Y+(box.Height-Px(20))/2,Px(44),Px(20));
        var color=a.Invalid ? Color.FromArgb(255,224,174) : DesktopTheme.GradeColor(a.Result?.Reference==null ? a.Result?.Los : null) ?? DesktopTheme.DisabledFill;
        DesktopTheme.Round(e.Graphics,chip,Px(6),color,color);
        DrawText(e.Graphics,$"{i+1}행",chip,DesktopTheme.Text,boldNotice,TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(e.Graphics,a.Message.Trim(),Font,new Rectangle(Px(56),box.Y,Math.Max(1,box.Width-Px(60)),box.Height),
            DesktopTheme.Text,TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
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
