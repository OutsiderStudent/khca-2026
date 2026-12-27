using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private readonly Panel detailPanel = new() { Dock=DockStyle.Fill, AutoScroll=true, BackColor=DesktopTheme.Background };
    private readonly Panel drawer = new() { Dock=DockStyle.Bottom, Visible=false };
    private readonly RoundedButton expand = new() { Dock=DockStyle.Right, Text="선택 구간 결과 펼치기", Visible=false };
    private readonly Panel heading=new(), summary=new(), numbers=new(), totals=new();
    private bool expanded, arranging;
    private int previousRow=-1;
    private SectionAnalysis? selected;


    private void InitPanel()
    {
        InitGrades();
        Controls.Add(drawer);
        legend.Controls.Add(expand);
        expand.Click+=(_,_)=> { expanded=!expanded; ShowPanel(null); };
        detailPanel.Controls.AddRange([heading,summary,numbers,totals]);
        foreach(Panel card in detailPanel.Controls)
        {
            card.Paint+=PaintCard;
            card.SizeChanged+=(_,_)=>card.Invalidate();
        }
        detailPanel.ClientSizeChanged+=(_,_)=>ResizeCards();
        detailPanel.DpiChangedAfterParent+=(_,_)=>ResizeCards();
    }

    internal void ShowPanel(Panel? host)
    {
        LocateNotices(host==null);
        expand.Visible=host==null;
        drawer.Visible=host==null && expanded;
        FitDrawer();
        expand.Width=Px(152);
        expand.Text=expanded ? "선택 구간 결과 접기" : "선택 구간 결과 펼치기";
        var destination=host ?? drawer;
        // The panel moves together with the host that hides its native scroll bar.
        var view=AutoHideScroll.LayoutHost(detailPanel);
        if(view.Parent!=destination)
        {
            destination.Controls.Add(view);
            view.Dock=DockStyle.Fill;
            view.BringToFront();
            AutoHideScroll.Attach(detailPanel);
        }
        FitDrawer();
        ResizeCards();
    }

    private void FitDrawer()
    {
        if(!expanded || !below) return;
        // Keep two complete rows above the drawer even when there are notices.
        int reserved=Padding.Vertical+commands.Height+legend.Height+grid.ColumnHeadersHeight+
            (narrow ? SystemInformation.HorizontalScrollBarHeight : 0)+2*Px(40);
        int height=Math.Clamp(Height-reserved,Px(96),Math.Max(Px(96),Math.Min(Height/2,Px(320))));
        if(drawer.Height!=height) drawer.Height=height;
    }

    private void RefreshDetails()
    {
        if(syncing || Disposing || IsDisposed || detailPanel.IsDisposed || rows.Count==0 || analyses.Count!=rows.Count) return;
        if(Current!=previousRow)
        {

            detailPanel.AutoScrollPosition=Point.Empty;
        }
        if(previousRow!=Current || selected?.Applied.Text(Segment)!=analyses[Current].Applied.Text(Segment))
            heading.Invalidate();
        if(selected?.Result!=analyses[Current].Result || selected?.Message!=analyses[Current].Message ||
            selected?.Applied.Text(Lanes)!=analyses[Current].Applied.Text(Lanes))
        {
            summary.Invalidate();
            numbers.Invalidate();
        }
        previousRow=Current;

        selected=analyses[Current];
        ResizeCards();
    }

    private void ResizeCards()
    {
        if(arranging || selected==null || detailPanel.IsDisposed || detailPanel.Disposing) return;
        arranging=true;
        detailPanel.SuspendLayout();
        try
        {
            var row=selected.Applied;
            // Reserve the scrollbar before showing more editors can change ClientSize.
            int inset=Px(16);
            // Measure the host: the panel itself is wider while its native scroll bar is hidden behind the edge.
            int viewport=AutoHideScroll.LayoutHost(detailPanel).Width-SystemInformation.VerticalScrollBarWidth;
            int w=Math.Max(1,viewport-2*inset);
            if(w<=2*inset) return;
            int y=detailPanel.AutoScrollPosition.Y+inset;
            void Place(Panel card,int height)
            {
                card.SetBounds(inset,y,w,height);

                y+=height+inset;
            }
            Place(heading,Px(40));
            Place(summary,Px(selected.Result?.Reference==null ? 96 : 136));
            numbers.Visible=selected.Result!=null;
            if(selected.Result!=null) Place(numbers,Px(row.Interrupted ? 192 : 160));
            Place(totals,LayoutGrades(w));
            if(!below && targets.Count>0)
            {
                Place(noticeCard,NoticeHeight);
                PositionNotices();
            }
        }
        finally
        {
            detailPanel.ResumeLayout(true);
            arranging=false;
        }
    }

    private void PaintCard(object? sender,PaintEventArgs e)
    {
        if(selected==null || sender is not Panel card || card.Width<Px(96)) return;
        var g=e.Graphics;
        int w=card.Width,p=Px(16);
        var r=selected.Result;
        var row=selected.Applied;
        using var bold=new Font(Font,FontStyle.Bold);
        using var title=new Font(Font.FontFamily,12,FontStyle.Bold);
        using var metric=new Font(Font.FontFamily,13.5f,FontStyle.Bold);
        using var grade=new Font(Font.FontFamily,24,FontStyle.Bold);
        void Label(string text,int x,int y,int width,int height,Font font,Color color,TextFormatFlags align=TextFormatFlags.Left)
            =>DrawText(g,text,new Rectangle(x,Px(y),width,Px(height)),color,font,align);
        if(card==heading)
        {
            Label("분석 결과",0,0,w,22,title,DesktopTheme.Text);
            Label(row.Text(Segment).Trim() is { Length:>0 } name ? $"{previousRow+1}행 · {name}" : $"{previousRow+1}행",0,22,w,18,Font,DesktopTheme.Muted);
            return;
        }
        DesktopTheme.Round(g,new Rectangle(0,0,w-1,card.Height-1),Px(10),DesktopTheme.Surface,DesktopTheme.Border);
        if(card==summary)
        {
            if(r==null)
            {
                SpacedText.Draw(g,this,selected.Invalid ? selected.Message : "교통량과 도로 조건을 입력하세요.",Font,
                    Rectangle.Inflate(card.ClientRectangle,-p,-p),DesktopTheme.Muted,center:true);
                return;
            }
            bool reference=r.Reference!=null;
            var box=new Rectangle(p,Px(20),Px(56),Px(56));
            var fill=reference ? DesktopTheme.HeaderFill : DesktopTheme.GradeColor(r.Los) ?? DesktopTheme.HeaderFill;
            DesktopTheme.Round(g,box,Px(10),fill,fill);
            DrawText(g,reference ? "참고" : r.Los,box,DesktopTheme.Text,reference ? title : grade,TextFormatFlags.HorizontalCenter);
            int x=Px(88),room=w-x-p;
            Label(reference ? "V/c 기준 참고 등급" : "서비스수준",x,16,room,20,Font,DesktopTheme.Muted);
            Label(reference ? r.Los : row.Interrupted ? "통행속도 "+r.Display[5] : "밀도 "+r.Display[4],x,36,room,24,metric,DesktopTheme.Text);
            if(reference) SpacedText.Draw(g,this,r.Reference!,Font,new Rectangle(p,Px(84),w-2*p,Px(44)),DesktopTheme.Muted);
            else Label(row.Interrupted ? "km/h" : "pc/km/차로",x,60,room,20,Font,DesktopTheme.Muted);
        }
        else if(card==numbers && r!=null)
        {
            void Pair(int line,string caption,string value)
            {
                Label(caption,p,16+line*32,w/2-p,32,Font,DesktopTheme.Muted);
                Label(value,w/2,16+line*32,w/2-p,32,bold,DesktopTheme.Text,TextFormatFlags.Right);
            }
            var values=r.Display;
            Pair(0,"V/c",values[3]);
            Pair(1,"첨두교통류율",values[1]+" 대/시");
            Pair(2,"용량(한 방향)",values[2]+" 대/시");
            Pair(3,"차로당 용량",ResultNumber.Format(r.Capacity*2/(double)row.Value(Lanes),0,ResultMeasure.Supply)+" 대/시");
            if(row.Interrupted) Pair(4,"g/C",r.GreenRatio?.ToString("0.000") ?? "–");
        }
        else if(card==totals)
        {
            Label("전체 구간",p,16,w-2*p,24,bold,DesktopTheme.AccentText);
            Label($"참고 {analyses.Count(a=>a.Result?.Reference!=null)}개 · 입력 중 {analyses.Count(a=>a.Invalid)}개",
                p,totalsCaptionTop,w-2*p,24,Font,DesktopTheme.Muted);
            if(highlighted!=null)
            {
                int n=analyses.Count(Marked);
                TextRenderer.DrawText(g,$"{highlighted} 구간 {n}개를 표에 표시 중. 다시 누르면 해제됩니다.",Font,
                    new Rectangle(p,Px(totalsCaptionTop+24),w-2*p,Px(40)),DesktopTheme.AccentText,
                    TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);
            }
        }
    }
}
