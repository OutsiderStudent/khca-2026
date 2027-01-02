using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

// The result panel lists one card for each section.
internal sealed partial class SectionTableView : IThemeParts
{
    private readonly ResultCardPanel detailPanel;
    private int previousRow=-1;

    private ResultCardPanel NewPanel()
    {
        ResultCardPanel panel=new() { HighlightCaption=grade=>$"{grade} 구간 {analyses.Count(Marked)}개를 표에 표시 중입니다." };
        panel.Selected+=row=> { if(row<rows.Count) Go(row); };
        panel.HighlightChanged+=ShowHighlight;
        return panel;
    }

    public void ShowPanel(Panel? host) => detailPanel.Mount(host);
    IEnumerable<Control> IThemeParts.ThemeParts => [detailPanel];
    public void FocusTable()
    {
        if (grid.CanFocus && !grid.ContainsFocus) grid.Focus();
    }

    private static bool Has(SectionAnalysis a,string? grade) => grade!=null && a.Result is { Reference:null } result && result.Los==grade;
    private bool Marked(SectionAnalysis a) => Has(a,detailPanel.Highlighted);

    private void RefreshGrades()
    {
        detailPanel.ShowGrades(grade=>analyses.Count(a=>Has(a,grade)));
        // The bar at the left edge lies outside the area a row repaint covers.
        if(detailPanel.Highlighted!=null) grid.Invalidate(new Rectangle(0,0,Px(8),grid.Height));
    }

    private void ShowHighlight(string? before)
    {
        if(syncing) return;
        int first=-1;
        bool shown=false;
        for(int i=0;i<analyses.Count && i<grid.RowCount;i++)
        {
            if(Has(analyses[i],before) || Marked(analyses[i])) grid.InvalidateRow(i);
            if(!Marked(analyses[i])) continue;
            shown|=grid.Rows[i].Displayed;
            if(first<0) first=i;
        }
        grid.Invalidate(new Rectangle(0,0,Px(8),grid.Height));
        if(first>=0 && !shown) grid.FirstDisplayedScrollingRowIndex=first;
    }

    private void RefreshDetails()
    {
        if(syncing || Disposing || IsDisposed || rows.Count==0 || analyses.Count!=rows.Count) return;
        previousRow=Current;
        detailPanel.Present(Current,Title(Current),Enumerable.Range(0,rows.Count)
            .Where(i=>rows[i].Count>0 || i==Current).Select(Card));
    }

    private string Title(int row) => analyses[row].Applied.Text(Segment).Trim() is { Length:>0 } name ? $"{row+1}행 · {name}" : $"{row+1}행";

    // The selected card lists every figure; the others keep the two that decide the grade.
    private ResultCard Card(int row)
    {
        var analysis=analyses[row];
        var applied=analysis.Applied;
        bool active=row==previousRow;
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
                    ("차로당 용량",ResultNumber.Format(r.Capacity/(double)(applied.WorkZone ? applied.Value(OpenLanes) : applied.Value(Lanes)/2),0,ResultMeasure.Supply)+" 대/시")];
                if(applied.Interrupted) metrics=[..metrics,("g/C",r.GreenRatio?.ToString("0.000") ?? "–")];
                note=r.Reference ?? "";
            }
        }
        else note=!analysis.Invalid ? "교통량과 도로 조건을 입력하세요." : active ? analysis.Message.Trim() : "입력 중";
        return new(row,Title(row),analysis.Result?.Los,analysis.Result?.Reference!=null,metrics,note);
    }
}
