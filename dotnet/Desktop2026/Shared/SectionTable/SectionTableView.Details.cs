using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private readonly Panel detailPanel = new() { Dock=DockStyle.Fill, AutoScroll=true, BackColor=DesktopTheme.Background };
    private readonly Panel drawer = new() { Dock=DockStyle.Bottom, Visible=false };
    private readonly RoundedButton expand = new() { Dock=DockStyle.Right, Text="선택 구간 결과 펼치기", Visible=false };
    private bool expanded, showDefaults;
    private int previousRow=-1;
    private void InitPanel()
    {
        Controls.Add(drawer);
        legend.Controls.Add(expand);
        expand.Click+=(_,_)=> { expanded=!expanded; ShowPanel(null); };
        detailPanel.ClientSizeChanged+=(_,_)=>ResizeCards();
    }

    internal void ShowPanel(Panel? host)
    {
        expand.Visible=host==null;
        drawer.Visible=host==null && expanded;
        drawer.Height=Math.Min(Height/2,Px(320));
        expand.Height=Px(32);
        expand.Text=expanded ? "선택 구간 결과 접기" : "선택 구간 결과 펼치기";
        var destination=host ?? drawer;
        if (detailPanel.Parent!=destination)
        {
            destination.Controls.Add(detailPanel);
            detailPanel.BringToFront();
        }
        ResizeCards();
    }

    private void ResizeCards()
    {
        if (detailPanel.IsDisposed || detailPanel.Disposing) return;
        foreach(Control card in detailPanel.Controls)
            card.Width=Math.Max(1,detailPanel.ClientSize.Width-Px(32));
    }

    private void RefreshDetails()
    {
        if (syncing || Disposing || IsDisposed || detailPanel.IsDisposed || rows.Count==0 || analyses.Count!=rows.Count) return;
        int index=Current;
        if (index!=previousRow) showDefaults=false;
        previousRow=index;
        var raw=rows[index];
        var a=analyses[index];
        var row=a.Applied;
        var result=a.Result;
        detailPanel.SuspendLayout();
        while(detailPanel.Controls.Count>0) detailPanel.Controls[0].Dispose();
        detailPanel.AutoScrollPosition=Point.Empty;
        int y=Px(16);
        TableLayoutPanel Card()
        {
            var card=new TableLayoutPanel { ColumnCount=2, RowCount=0, BackColor=DesktopTheme.Surface,
                Padding=new Padding(Px(16)), Left=Px(16), Top=y, AutoSize=false };
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));
            detailPanel.Controls.Add(card);
            ResizeCards();
            return card;
        }
        Label LabelFor(string text, bool right=false) => new() { Text=text, Dock=DockStyle.Fill, AutoEllipsis=true,
            Margin=Padding.Empty, TextAlign=right ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft,
            ForeColor=right ? DesktopTheme.Text : DesktopTheme.Muted };
        void Add(TableLayoutPanel card,Control left,Control? right=null,int height=32)
        {
            int r=card.RowCount++;
            card.RowStyles.Add(new RowStyle(SizeType.Absolute,Px(height)));
            card.Controls.Add(left,0,r);
            if(right==null) card.SetColumnSpan(left,2); else card.Controls.Add(right,1,r);
            card.Height=Px(32)+(int)card.RowStyles.Cast<RowStyle>().Sum(s=>s.Height);
            y=card.Bottom+Px(16);
        }
        var top=Card();
        Add(top,LabelFor($"{index+1}행 · {row.Text(Segment)}"));
        if (result is { } r)
        {
            var labels=r.Display;
            var badge=LabelFor(r.Reference==null ? r.Los : $"참고 · V/c 기준 {r.Los}");
            badge.TextAlign=ContentAlignment.MiddleCenter;
            badge.BackColor=r.Reference==null ? DesktopTheme.GradeColor(r.Los) ?? DesktopTheme.HeaderFill : DesktopTheme.HeaderFill;
            Add(top,badge,LabelFor(r.Reference!=null ? "" : row.Interrupted ? $"{labels[5]} km/h" : $"{labels[4]} pc/km/차로",true),48);
            if (r.Reference!=null) Add(top,LabelFor(r.Reference),height:56);
            var numbers=Card();
            Add(numbers,LabelFor("V/c"),LabelFor(labels[3],true));
            Add(numbers,LabelFor("첨두교통류율"),LabelFor(labels[1]+" 대/시",true));
            Add(numbers,LabelFor("용량(한 방향)"),LabelFor(labels[2]+" 대/시",true));
            Add(numbers,LabelFor("차로당 용량"),LabelFor(ResultNumber.Format(r.Capacity*2/(double)row.Value(Lanes),0,ResultMeasure.Supply)+" 대/시",true));
            if(row.Interrupted) Add(numbers,LabelFor("g/C"),LabelFor(r.GreenRatio?.ToString("0.000") ?? "–",true));
        }
        else Add(top,LabelFor(a.Invalid ? a.Message : "교통량과 도로 조건을 입력하세요."),height:56);
        var options=Card();
        Add(options,LabelFor("필요할 때만 넣는 값"));
        var fields=Enum.GetValues<SectionField>().Where(f=>f>=Light && !row.Unused(f) &&
            (row.Interrupted || f<=Other)).ToArray();
        foreach(var f in fields.Where(f=>showDefaults || raw.ContainsKey(f)))
        {
            var input=new TextBox { Text=raw.Text(f),PlaceholderText=row.ContainsKey(f) ? row.Text(f) :
                f==Maximum ? "추정" : "0", Dock=DockStyle.Fill, AccessibleName=SectionRow.Labels[(int)f] };
            if(f==Obstacle)
            {
                input.AutoCompleteMode=AutoCompleteMode.SuggestAppend;
                input.AutoCompleteSource=AutoCompleteSource.CustomSource;
                input.AutoCompleteCustomSource.AddRange(SectionRow.Choices(f));
            }
            input.Validating+=(_,e)=>
            {
                if (!SectionRow.Normalize(f,input.Text,out var value))
                {
                    e.Cancel=true;
                    Status?.Invoke($"{index+1}행 · {input.AccessibleName} 입력 범위를 확인하세요.");
                    return;
                }
                if(value==raw.Text(f)) return;
                raw.Put(f,value);
                Edited?.Invoke();
                BeginInvoke((Action)(()=> { if(!IsDisposed && rows.Contains(raw)) UpdateRows([rows.IndexOf(raw)]); }));
            };
            input.KeyDown+=(_,e)=> { if(e.KeyCode==Keys.Enter) { e.SuppressKeyPress=true; grid.Focus(); } };
            Add(options,LabelFor(SectionRow.Labels[(int)f]),input);
        }
        var toggle=new RoundedButton { Text=showDefaults ? "기본값 접기" : $"나머지 {fields.Count(f=>!raw.ContainsKey(f))}개 · 기본값",
            Dock=DockStyle.Fill, Margin=Padding.Empty };
        toggle.Click+=(_,_)=> { showDefaults=!showDefaults; RefreshDetails(); };
        Add(options,toggle);
        var open=new RoundedButton { Text="상세 입력 열기", Dock=DockStyle.Fill, Enabled=result!=null, Margin=Padding.Empty };
        open.Click+=(_,_)=>OpenDetail?.Invoke(new SectionAnalysis(raw,index==0 ? null : analyses[index-1].Applied));
        Add(options,open);
        var totals=Card();
        Add(totals,LabelFor("전체 구간"));
        var counts=analyses.Where(item=>item.Result is { Reference:null }).GroupBy(item=>item.Result!.Los)
            .OrderBy(g=>g.Key).Select(g=>$"{g.Key}  {g.Count()}");
        Add(totals,LabelFor(string.Join("    ",counts)));
        Add(totals,LabelFor($"참고 {analyses.Count(item=>item.Result?.Reference!=null)}개 · 입력 중 {analyses.Count(item=>item.Invalid)}개"));
        detailPanel.ResumeLayout(true);
    }
}
