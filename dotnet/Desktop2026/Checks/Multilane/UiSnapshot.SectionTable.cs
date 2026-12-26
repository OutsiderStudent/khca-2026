using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureSections(ISectionDocument window, Action<string,string> capture)
    {
        var tabs=Member<TabControl>((Form)window,"tabs");
        var original=tabs.SelectedTab;
        tabs.SelectedIndex=0;
        var table=window.ActiveTable!;
        var saved=table.Snapshot();
        async Task CaptureEditing(DataGridView view,bool highway)
        {
            table.ToggleOptions(2);
            await Task.Delay(200);
            capture("sections-options","분석표 · 3행 상세값 펼침");
            table.ToggleOptions(2);
            table.CheckRows(highway ? [0,1,2] : [5,8,9]);
            await Task.Delay(200);
            capture("sections-checked","분석표 · 3개 구간 체크");
            table.CheckRows([]);
            view.CurrentCell=view[nameof(Area),2];
            table.ShowChoices(view.CurrentCell.ColumnIndex,2);
            try
            {
                await Task.Delay(220);
                capture("sections-area","분석표 · 지역 선택");
            }
            finally { Member<ContextMenuStrip>(table,"choices").Close(); }
        }

        try
        {
            if(window is HighwayWindow)
            {
                table.LoadRows([]);
                await Task.Delay(250);
                capture("sections-empty","고속도로 기본구간 · 빈 분석표");
                table.LoadRows(SectionSamples.Highway());
                var highwayGrid=Member<DataGridView>(table,"grid");
                highwayGrid.CurrentCell=highwayGrid[nameof(Daily),2];
                await Task.Delay(250);
                capture("sections","고속도로 기본구간 · 분석표 7개 구간");
                await CaptureEditing(highwayGrid,true);
                return;
            }
            table.LoadRows(SectionSamples.Multilane());
            var grid=Member<DataGridView>(table,"grid");
            foreach(int i in new[] {2,3})
            {
                grid.CurrentCell=grid[(int)Daily,i];
                if(i==2)
                {
                    var expand=Member<Button>(table,"expand");
                    bool drawer=expand.Visible;
                    if(drawer) expand.PerformClick();
                    var totals=Member<Panel>(table,"totals");
                    var panel=Member<Panel>(table,"detailPanel");
                    var grade=totals.Controls.OfType<Button>().Single(b=>b.AccessibleName?.StartsWith("서비스수준 D ")==true);
                    grade.PerformClick();
                    if(drawer) expand.PerformClick();
                    else panel.ScrollControlIntoView(totals);
                    await Task.Delay(250);
                    capture("sections-grade-d","분석표 · 서비스수준 D 구간 표시");
                    if(drawer) expand.PerformClick();
                    grade.PerformClick();
                    panel.AutoScrollPosition=Point.Empty;
                    if(drawer) expand.PerformClick();
                }
                if(i==3)
                {
                    var messages=Member<ListBox>(table,"notices");
                    if(messages.Items.Count==1) table.ActivateNotice(0);
                    if(grid.Visible) grid.FirstDisplayedScrollingRowIndex=Math.Max(0,11-Math.Max(1,grid.DisplayedRowCount(false)));
                }
                await Task.Delay(250);
                capture(i==2 ? "sections" : "sections-interrupted", $"분석표 11개 구간 · {i+1}행 선택");
                if(i==2) await CaptureEditing(grid,false);
            }
            tabs.SelectedIndex=1;
            await Task.Delay(250);
            capture("sections-detail","다차로도로 · 상세 입력");
        }
        finally
        {
            table.LoadRows(saved);
            tabs.SelectedTab=original;
        }
    }
}
