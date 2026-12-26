using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private readonly Panel detailPanel = new() { Dock=DockStyle.Fill, AutoScroll=true, BackColor=DesktopTheme.Background };
    private readonly Panel drawer = new() { Dock=DockStyle.Bottom, Visible=false };
    private readonly RoundedButton expand = new() { Dock=DockStyle.Right, Text="선택 구간 결과 펼치기", Visible=false };
    private readonly RoundedButton defaults=new(), open=new() { Text="상세 입력 열기" };
    private readonly Panel heading=new(), summary=new(), numbers=new(), options=new(), totals=new();
    private readonly Dictionary<SectionField,ReferenceField> frames=[];
    private readonly Dictionary<SectionField,Control> editors=[];
    private bool expanded, showDefaults, arranging;
    private int previousRow=-1;
    private SectionAnalysis? selected;
    private SectionRow? direct;

    private void InitPanel()
    {
        InitGrades();
        Controls.Add(drawer);
        legend.Controls.Add(expand);
        expand.Click+=(_,_)=> { expanded=!expanded; ShowPanel(null); };
        detailPanel.Controls.AddRange([heading,summary,numbers,options,totals]);
        foreach(Panel card in detailPanel.Controls)
        {
            card.Paint+=PaintCard;
            card.SizeChanged+=(_,_)=>card.Invalidate();
        }
        // RoundedButton clears its corners with the parent colour.
        options.BackColor=DesktopTheme.Surface;
        options.Controls.AddRange([defaults,open]);
        defaults.Click+=(_,_)=> { showDefaults=!showDefaults; RefreshDetails(); };
        open.Click+=(_,_)=> { if(selected!=null) OpenDetail?.Invoke(selected); };
        for(var field=Light;field<=(schema.IsFreeway ? Other : Maximum);field++)
        {
            var f=field;
            Control input;
            if(f==Obstacle)
            {
                var list=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList };
                list.Items.AddRange(["기본값","한쪽","양쪽"]);
                list.SelectionChangeCommitted+=(_,_)=>CommitOption(f,list.SelectedIndex==0 ? "" : list.Text);
                input=list;
            }
            else
            {
                var text=new TextBox { TextAlign=HorizontalAlignment.Right };
                text.Leave+=(_,_)=>CommitOption(f,text.Text);
                text.KeyDown+=(_,e)=> { if(e.KeyCode==Keys.Enter) { e.SuppressKeyPress=true; grid.Focus(); } };
                input=text;
            }
            editors[f]=input;
            frames[f]=new ReferenceField(SectionRow.Labels[(int)f],input,(int)f)
                { AutoSize=false, Dock=DockStyle.None, Visible=false, BackColor=DesktopTheme.Surface };
            options.Controls.Add(frames[f]);
        }
        detailPanel.ClientSizeChanged+=(_,_)=>ResizeCards();
        detailPanel.DpiChangedAfterParent+=(_,_)=>ResizeCards();
    }

    private void CommitOption(SectionField field,string text)
    {
        if(syncing || arranging || direct==null || IsDisposed || Disposing) return;
        int index=rows.IndexOf(direct);
        if(index<0) return;
        if(!SectionRow.Normalize(field,text,out var value))
        {
            editors[field].Text=direct.Text(field);
            Status?.Invoke($"{index+1}행 · {SectionRow.Labels[(int)field]} 입력 범위를 확인하세요.");
            return;
        }
        if(value==direct.Text(field)) return;
        direct.Put(field,value);
        UpdateRows([index]);
    }

    internal void ShowPanel(Panel? host)
    {
        expand.Visible=host==null;
        drawer.Visible=host==null && expanded;
        FitDrawer();
        expand.Width=Px(152);
        expand.Text=expanded ? "선택 구간 결과 접기" : "선택 구간 결과 펼치기";
        var destination=host ?? drawer;
        if(detailPanel.Parent==destination) return;
        destination.Controls.Add(detailPanel);
        detailPanel.BringToFront();
        ResizeCards();
    }

    private void FitDrawer()
    {
        if(!expanded || !drawer.Visible) return;
        // Keep two complete rows above the drawer even when there are notices.
        int reserved=Padding.Vertical+commands.Height+legend.Height+grid.ColumnHeadersHeight+
            (notices.Visible ? notices.Height : 0)+(narrow ? SystemInformation.HorizontalScrollBarHeight : 0)+2*Px(40);
        int height=Math.Clamp(Height-reserved,Px(96),Math.Max(Px(96),Math.Min(Height/2,Px(320))));
        if(drawer.Height!=height) drawer.Height=height;
    }

    private void RefreshDetails()
    {
        if(syncing || Disposing || IsDisposed || detailPanel.IsDisposed || rows.Count==0 || analyses.Count!=rows.Count) return;
        if(Current!=previousRow)
        {
            showDefaults=false;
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
        direct=rows[Current];
        selected=analyses[Current];
        ResizeCards();
    }

    private void ResizeCards()
    {
        if(arranging || selected==null || direct==null || detailPanel.IsDisposed || detailPanel.Disposing) return;
        arranging=true;
        detailPanel.SuspendLayout();
        try
        {
            var row=selected.Applied;
            // Reserve the scrollbar before showing more editors can change ClientSize.
            int inset=Px(16);
            int viewport=detailPanel.Width-SystemInformation.VerticalScrollBarWidth;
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
            int top=Px(48), remaining=0;
            foreach(var (f,frame) in frames)
            {
                bool used=!row.Unused(f) && (row.Interrupted || f<=Other);
                bool blank=!direct.ContainsKey(f);
                if(used && blank) remaining++;
                frame.Visible=used && (!blank || showDefaults);
                if(!used || blank && !showDefaults) continue;
                frame.SetBounds(inset,top,w-2*inset,Px(64));
                var editor=editors[f];
                if(editor is ComboBox list) list.SelectedIndex=blank ? 0 : list.FindStringExact(direct.Text(f));
                else if(!editor.Focused) editor.Text=direct.Text(f);
                top+=Px(72);
            }
            defaults.Visible=remaining>0 || showDefaults;
            defaults.Text=showDefaults ? "기본값 접기" : $"나머지 {remaining}개 · 기본값";
            defaults.SetBounds(inset,top,w-2*inset,Px(32));
            if(remaining>0 || showDefaults) top+=Px(40);

            open.SetBounds(inset,top,w-2*inset,Px(32));
            Place(options,top+Px(48));
            Place(totals,LayoutGrades(w));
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
            Label($"{previousRow+1}행 · {row.Text(Segment)}",0,22,w,18,Font,DesktopTheme.Muted);
            return;
        }
        if(card==options) g.Clear(detailPanel.BackColor);
        DesktopTheme.Round(g,new Rectangle(0,0,w-1,card.Height-1),Px(10),DesktopTheme.Surface,DesktopTheme.Border);
        if(card==summary)
        {
            if(r==null)
            {
                TextRenderer.DrawText(g,selected.Invalid ? selected.Message : "교통량과 도로 조건을 입력하세요.",Font,
                    Rectangle.Inflate(card.ClientRectangle,-p,-p),DesktopTheme.Muted,TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter);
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
            if(reference) TextRenderer.DrawText(g,r.Reference,Font,new Rectangle(p,Px(84),w-2*p,Px(44)),DesktopTheme.Muted,TextFormatFlags.WordBreak);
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
        else if(card==options) Label("필요할 때만 넣는 값",p,16,w-2*p,24,bold,DesktopTheme.AccentText);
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
