using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureSections(MultilaneWindow window, Action<string,string> capture)
    {
        var tabs=Member<TabControl>(window,"tabs");
        var original=tabs.SelectedTab;
        tabs.SelectedIndex=0;
        var table=window.ActiveTable!;
        var saved=table.Snapshot();
        try
        {
            table.LoadRows([
                new() { [Route]="국도 가호선",[Segment]="가교차로~나교차로",[Road]="일반국도",[Area]="지방",[Lanes]="4",[Flow]="연속류",[Design]="80",[Daily]="28000",[Middle]="8" },
                new() { [Segment]="나교차로~다IC",[Daily]="34500",[Phf]="0.92",[Middle]="9" },
                new() { [Segment]="다IC~라교차로",[Lanes]="6",[Daily]="41200",[Middle]="9",[Slope]="3",[SlopeLength]="800" },
                new() { [Segment]="라교차로~마교차로",[Lanes]="4",[Flow]="단속류",[Cycle]="150",[Green]="105",[Length]="7.2",[Signals]="2",[Daily]="24600",[Middle]="7" },
                new() { [Segment]="마교차로~바시 경계",[Design]="70",[Cycle]="140",[Green]="80",[Length]="6.4",[Signals]="2",[Daily]="21800",[Middle]="7" },
                new() { [Route]="지방도 나호선",[Segment]="사교차로~아삼거리",[Road]="지방도",[Area]="지방",[Lanes]="4",[Flow]="단속류",[Design]="70",[Cycle]="120",[Green]="78",[Length]="3.8",[Signals]="1",[Daily]="17300",[Middle]="10" },
                new() { [Segment]="아삼거리~자IC",[Flow]="연속류",[Design]="80",[Hour]="1420",[Middle]="11" },
                new() { [Segment]="자IC~차교차로",[Daily]="52800",[Middle]="8" },
                new() { [Route]="우회 다호선",[Segment]="카IC~타IC",[Road]="일반국도",[Area]="도시",[Lanes]="4",[Flow]="연속류",[Design]="100",[Daily]="39400",[Middle]="6",[Tunnel]="1200" },
                new() { [Segment]="타IC~파교차로",[Lanes]="6",[Daily]="45700",[K]="0.09",[D]="0.55",[Middle]="6" },
                new() { [Segment]="파교차로~하교차로",[Flow]="단속류",[Design]="80",[Daily]="38200",[Middle]="6" }
            ]);
            var grid=Member<DataGridView>(table,"grid");
            foreach(int i in new[] {2,3})
            {
                grid.CurrentCell=grid[(int)Daily,i];
                if(i==3)
                {
                    var messages=Member<ListBox>(table,"notices");
                    if(messages.Items.Count==1)
                    {
                        messages.Focus();
                        SendKeys.SendWait("{ENTER}");
                        grid.Focus();
                    }
                    grid.FirstDisplayedScrollingRowIndex= Math.Max(0,11-grid.DisplayedRowCount(false));
                }
                await Task.Delay(250);
                capture(i==2 ? "sections" : "sections-interrupted", $"분석표 11개 구간 · {i+1}행 선택");
            }
        }
        finally
        {
            table.LoadRows(saved);
            tabs.SelectedTab=original;
        }
    }
}
