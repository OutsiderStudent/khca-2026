using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

// The result panel of a table: the same white panel and cards as the intersection tools (ResultSidebar), one card per section.
// The cards are painted on the panel, so a table of 150 sections needs no 150 controls and only visible cards are drawn.
internal sealed partial class SectionTableView
{
    private sealed class CardPanel : Panel
    {
        internal CardPanel() => SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            Invalidate();
        }

        // A click on a grade button must not scroll the panel.
        protected override Point ScrollToControl(Control activeControl) => AutoScrollPosition;
    }

    private sealed record ResultCard(int Row,int Top,int Height,string Title,string? Grade,bool Reference,
        (string Label,string Value)[] Metrics,string Note,int NoteHeight);

    private readonly CardPanel detailPanel = new() { Dock=DockStyle.Fill, AutoScroll=true, BackColor=DesktopTheme.Surface,
        AccessibleName="분석 결과", AccessibleRole=AccessibleRole.Grouping };
    private readonly List<ResultCard> cards=[];
    private bool arranging;
    private int previousRow=-1,hoveredCard=-1,cardWidth,captionTop;

    private void InitPanel()
    {
        InitGrades();
        detailPanel.Paint+=PaintPanel;
        detailPanel.ClientSizeChanged+=(_,_)=>ArrangeCards();
        detailPanel.DpiChangedAfterParent+=(_,_)=>ArrangeCards();
        detailPanel.FontChanged+=(_,_)=>ArrangeCards();
        detailPanel.MouseMove+=(_,e)=>HoverCard(CardAt(e.Location));
        detailPanel.MouseLeave+=(_,_)=>HoverCard(-1);
        detailPanel.MouseClick+=(_,e)=>
        {
            int index=CardAt(e.Location);
            if(e.Button==MouseButtons.Left && index>=0 && cards[index].Row<rows.Count) Go(cards[index].Row);
        };
    }

    // The cards need a wide window. A narrow window leaves them out: the table shows every result.
    internal void ShowPanel(Panel? host)
    {
        // The panel moves together with the host that hides its native scroll bar.
        var view=AutoHideScroll.LayoutHost(detailPanel);
        if(host==null)
        {
            view.Parent?.Controls.Remove(view);
            // The button that clears the grade marks is on the hidden panel.
            if(highlighted!=null) ToggleGrade(highlighted);
        }
        else if(view.Parent!=host)
        {
            host.Controls.Add(view);
            view.Dock=DockStyle.Fill;
            view.BringToFront();
            AutoHideScroll.Attach(detailPanel);
        }
        ArrangeCards();
    }

    private void RefreshDetails()
    {
        if(syncing || Disposing || IsDisposed || detailPanel.IsDisposed || rows.Count==0 || analyses.Count!=rows.Count) return;
        bool moved=Current!=previousRow;
        previousRow=Current;
        ArrangeCards();
        if(moved) ShowCard(Current);
    }

    private int LineHeight=>detailPanel.Font.Height+Px(4);
    private int CardHeader=>Math.Max(LineHeight,Px(32));

    private void ArrangeCards()
    {
        if(arranging || detailPanel.IsDisposed || detailPanel.Disposing || rows.Count==0 || analyses.Count!=rows.Count) return;
        int inset=Px(16);
        // Measure the host: the panel itself is wider while its native scroll bar is hidden behind the edge.
        int width=AutoHideScroll.LayoutHost(detailPanel).Width-SystemInformation.VerticalScrollBarWidth-2*inset;
        if(width<=2*inset) return;
        arranging=true;
        detailPanel.SuspendLayout();
        try
        {
            cardWidth=width;
            int y=inset+2*LineHeight+Px(8);
            y=LayoutGrades(y,width);
            cards.Clear();
            for(int i=0;i<rows.Count;i++)
            {
                if(rows[i].Count==0 && i!=previousRow) continue;
                var card=Card(i,y);
                cards.Add(card);
                y+=card.Height+Px(8);
            }
            hoveredCard=-1;
            detailPanel.AutoScrollMinSize=new Size(0,y+Px(8));
        }
        finally
        {
            detailPanel.ResumeLayout(true);
            arranging=false;
        }
        detailPanel.Invalidate();
    }

    // The selected card lists every figure; the others keep the two that decide the grade.
    private ResultCard Card(int row,int top)
    {
        var analysis=analyses[row];
        var applied=analysis.Applied;
        bool active=row==previousRow;
        string title=applied.Text(Segment).Trim() is { Length:>0 } name ? $"{row+1}행 · {name}" : $"{row+1}행";
        (string,string)[] metrics=[];
        string note="";
        if(analysis.Result is { } r)
        {
            var values=r.Display;
            var measure=r.Reference!=null ? ("참고 등급 (V/c 기준)",r.Los)
                : applied.Interrupted ? ("통행속도",values[5]+" km/h") : ("밀도",values[4]+" pc/km/차로");
            metrics=[measure,("V/c",values[3])];
            if(active)
            {
                metrics=[..metrics,("첨두교통류율",values[1]+" 대/시"),("용량 (한 방향)",values[2]+" 대/시"),
                    ("차로당 용량",ResultNumber.Format(r.Capacity*2/(double)applied.Value(Lanes),0,ResultMeasure.Supply)+" 대/시")];
                if(applied.Interrupted) metrics=[..metrics,("g/C",r.GreenRatio?.ToString("0.000") ?? "–")];
                note=r.Reference ?? "";
            }
        }
        else note=!analysis.Invalid ? "교통량과 도로 조건을 입력하세요." : active ? analysis.Message.Trim() : "입력 중";
        int noteHeight=note.Length==0 ? 0 :
            SpacedText.Wrap(note,detailPanel.Font,cardWidth-Px(16)).Count*SpacedText.LineHeight(this,detailPanel.Font);
        int height=2*Px(8)+CardHeader+Px(4)+metrics.Length*LineHeight+noteHeight;
        return new(row,top,height,title,analysis.Result?.Los,analysis.Result?.Reference!=null,metrics,note,noteHeight);
    }

    private void ShowCard(int row)
    {
        var card=cards.Find(card=>card.Row==row);
        int view=detailPanel.ClientSize.Height,scroll=-detailPanel.AutoScrollPosition.Y;
        if(card==null || view<=0) return;
        int margin=Px(16);
        // The first card also shows the panel title.
        int target=card==cards[0] ? 0 : card.Top<scroll+margin ? card.Top-margin
            : card.Top+card.Height>scroll+view-margin ? card.Top+card.Height-view+margin : scroll;
        if(target!=scroll) detailPanel.AutoScrollPosition=new Point(0,Math.Max(0,target));
        detailPanel.Invalidate();
    }

    private Rectangle CardBounds(ResultCard card) => new(Px(16),card.Top+detailPanel.AutoScrollPosition.Y,cardWidth,card.Height);

    private int CardAt(Point point) => cards.FindIndex(card=>CardBounds(card).Contains(point));

    private void HoverCard(int index)
    {
        if(index==hoveredCard) return;
        int before=hoveredCard;
        hoveredCard=index;
        detailPanel.Cursor=index>=0 ? Cursors.Hand : Cursors.Default;
        foreach(int i in new[] { before,index })
            if(i>=0 && i<cards.Count) detailPanel.Invalidate(CardBounds(cards[i]));
    }

    private void PaintPanel(object? sender,PaintEventArgs e)
    {
        if(cardWidth<=0 || previousRow<0 || previousRow>=analyses.Count) return;
        var g=e.Graphics;
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var font=detailPanel.Font;
        var bold=DesktopTheme.Bold(detailPanel);
        int x=Px(16),y=Px(16)+detailPanel.AutoScrollPosition.Y,line=LineHeight;
        DrawText(g,"분석 결과",new Rectangle(x,y,cardWidth,line),DesktopTheme.Text,bold,TextFormatFlags.Left);
        string name=analyses[previousRow].Applied.Text(Segment).Trim();
        DrawText(g,name.Length>0 ? $"{previousRow+1}행 · {name}" : $"{previousRow+1}행",
            new Rectangle(x,y+line,cardWidth,line),DesktopTheme.Text,font,TextFormatFlags.Left);
        if(highlighted!=null)
            DrawText(g,$"{highlighted} 구간 {analyses.Count(Marked)}개를 표에 표시 중입니다.",
                new Rectangle(x,captionTop+detailPanel.AutoScrollPosition.Y,cardWidth,line),DesktopTheme.AccentText,font,TextFormatFlags.Left);
        for(int i=0;i<cards.Count;i++)
        {
            var bounds=CardBounds(cards[i]);
            if(bounds.Top>e.ClipRectangle.Bottom) break;
            if(bounds.Bottom>=e.ClipRectangle.Top) PaintResult(g,cards[i],bounds,i==hoveredCard,font,bold);
        }
    }

    private void PaintResult(Graphics g,ResultCard card,Rectangle bounds,bool hover,Font font,Font bold)
    {
        bool active=card.Row==previousRow;
        int pad=Px(8),chip=Px(32);
        DesktopTheme.Round(g,new Rectangle(bounds.X,bounds.Y,bounds.Width-1,bounds.Height-1),Px(DesktopTheme.Radius),
            active ? DesktopTheme.AccentTint : hover ? DesktopTheme.Hover : DesktopTheme.Surface,active ? DesktopTheme.Accent : DesktopTheme.Border);
        int right=bounds.Right-pad;
        if(card.Grade!=null)
        {
            var box=new Rectangle(right-chip,bounds.Y+pad+(CardHeader-chip)/2,chip,chip);
            var fill=card.Reference ? DesktopTheme.HeaderFill : DesktopTheme.GradeColor(card.Grade) ?? DesktopTheme.HeaderFill;
            DesktopTheme.Round(g,box,Px(5),fill,DesktopTheme.Blend(fill,Color.Black,.25f)); // grid-exempt: 선·글리프 내부 및 그림자
            DrawText(g,card.Reference ? "참고" : card.Grade,box,DesktopTheme.Text,card.Reference ? font : bold,TextFormatFlags.HorizontalCenter);
            right=box.X-pad;
        }
        int x=bounds.X+pad,y=bounds.Y+pad;
        DrawText(g,card.Title,new Rectangle(x,y,Math.Max(1,right-x),CardHeader),DesktopTheme.Text,bold,TextFormatFlags.Left);
        y+=CardHeader+Px(4);
        int width=bounds.Width-2*pad;
        foreach(var (label,value) in card.Metrics)
        {
            var row=new Rectangle(x,y,width,LineHeight);
            DrawText(g,label,row,DesktopTheme.Muted,font,TextFormatFlags.Left);
            DrawText(g,value,row,DesktopTheme.Text,font,TextFormatFlags.Right);
            y+=LineHeight;
        }
        if(card.NoteHeight>0) SpacedText.Draw(g,this,card.Note,font,new Rectangle(x,y,width,card.NoteHeight),DesktopTheme.Muted);
    }
}
