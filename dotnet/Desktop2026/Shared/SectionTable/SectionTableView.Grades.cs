using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private readonly List<GradeButton> gradeButtons=[];
    private string? highlighted;
    private Color highlightFill,highlightBar;
    private int totalsCaptionTop;

    private bool Marked(SectionAnalysis a) =>
        highlighted!=null && a.Result is { Reference:null } result && result.Los==highlighted;

    private void InitGrades()
    {
        foreach(char letter in "ABCDEF")
        {
            var button=new GradeButton(letter.ToString()) { Visible=false, BackColor=DesktopTheme.Surface };
            button.Click+=(_,_)=>ToggleGrade(button.Grade);
            totals.Controls.Add(button);
            gradeButtons.Add(button);
        }
    }

    private void RefreshGrades()
    {
        foreach(var button in gradeButtons)
        {
            int n=analyses.Count(a=>a.Result is { Reference:null } result && result.Los==button.Grade);
            if(button.Count==n && button.Active==(highlighted==button.Grade)) continue;
            button.Count=n;
            button.Visible=n>0;
            button.AccessibleName=$"서비스수준 {button.Grade} {n}개 구간 표시";
            if(n==0 && highlighted==button.Grade) highlighted=null;
            button.Active=highlighted==button.Grade;
            button.Invalidate();
        }
        totals.Invalidate();
        // The bar at the left edge lies outside the area a row repaint covers.
        if(highlighted!=null) grid.Invalidate(new Rectangle(0,0,Px(8),grid.Height));
    }

    private void ToggleGrade(string grade)
    {
        string? before=highlighted;
        highlighted=highlighted==grade ? null : grade;
        for(int i=0;i<analyses.Count;i++)
            if(analyses[i].Result is { Reference:null } result && (result.Los==before || result.Los==highlighted))
                grid.InvalidateRow(i);
        var color=DesktopTheme.GradeColor(grade) ?? DesktopTheme.HeaderFill;
        highlightFill=DesktopTheme.Blend(Color.White,color,.36);
        highlightBar=grade switch
        {
            "A"=>Color.FromArgb(34,135,95), "B"=>Color.FromArgb(120,155,40),
            "C"=>Color.FromArgb(206,155,20), "D"=>Color.FromArgb(243,135,32),
            "E"=>Color.FromArgb(220,93,60), _=>Color.FromArgb(184,49,78)
        };
        RefreshGrades();
        grid.Invalidate(new Rectangle(0,0,Px(8),grid.Height));
        ResizeCards();
        if(highlighted==null) return;
        int first=-1;
        for(int i=0;i<analyses.Count;i++)
        {
            if(!Marked(analyses[i])) continue;
            if(grid.Rows[i].Displayed) return;
            if(first<0) first=i;
        }
        if(first>=0) grid.FirstDisplayedScrollingRowIndex=first;
    }

    private int LayoutGrades(int width)
    {
        int available=width-Px(32),gap=Px(6);
        int visible=gradeButtons.Count(b=>b.Count>0);
        int minimum=Px(52);
        foreach(var button in gradeButtons.Where(b=>b.Count>0))
            minimum=Math.Max(minimum,Px(40)+TextRenderer.MeasureText(button.Count.ToString(),button.Font,Size.Empty,TextFormatFlags.NoPadding).Width);
        int columns=Math.Max(1,Math.Min(visible,(available+gap)/(minimum+gap)));
        int step=Math.Min(Px(96),(available+gap)/columns);
        int index=0;
        foreach(var button in gradeButtons.Where(b=>b.Count>0))
        {
            button.SetBounds(Px(16)+index%columns*step,Px(48+index/columns*44),
                Math.Max(1,Math.Min(Px(88),step-gap)),Px(36));
            index++;
        }
        totalsCaptionTop=48+44*((visible+columns-1)/columns);
        return Px(totalsCaptionTop+40+(highlighted==null ? 0 : 40));
    }

    private sealed class GradeButton(string grade) : RoundedButton
    {
        internal string Grade { get; }=grade;
        internal int Count { get; set; }
        internal bool Active { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            int ScalePx(int value)=>DesktopTheme.Px(this,value);
            e.Graphics.Clear(DesktopTheme.Surface);
            var box=ClientRectangle;
            var fill=Active ? DesktopTheme.AccentTint : Hovered ? DesktopTheme.Hover : DesktopTheme.Surface;
            DesktopTheme.Round(e.Graphics,box,ScalePx(10),fill,Active || Focused ? DesktopTheme.Accent : DesktopTheme.Border,
                Active ? ScalePx(2) : 1);
            var chip=new Rectangle(ScalePx(5),ScalePx(6),Math.Min(ScalePx(32),Width/2),ScalePx(24));
            var color=DesktopTheme.GradeColor(Grade) ?? DesktopTheme.HeaderFill;
            DesktopTheme.Round(e.Graphics,chip,ScalePx(6),color,color);
            const TextFormatFlags flags=TextFormatFlags.NoPadding|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter;
            TextRenderer.DrawText(e.Graphics,Grade,DesktopTheme.Bold(this),chip,DesktopTheme.Text,flags);
            TextRenderer.DrawText(e.Graphics,Count.ToString(),Font,Rectangle.FromLTRB(chip.Right,0,Width-ScalePx(2),Height),
                DesktopTheme.Text,flags);
            if(Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(box,-ScalePx(4),-ScalePx(4)));
        }
    }
}
