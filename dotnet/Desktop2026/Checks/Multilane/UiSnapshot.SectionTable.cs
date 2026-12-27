using System.Reflection;
using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CheckSectionState(WorkspaceWindow workspace, ISectionDocument document)
    {
        var form = (Form)document;
        var table = document.ActiveTable ?? throw new InvalidOperationException($"{form.Text} · 새 분석표가 없습니다.");
        var commands = Member<Panel>(table, "commands");
        var grid = Member<DataGridView>(table, "grid");
        var saved = table.Snapshot();
        var size = workspace.Size;
        using var bounds = new CaptureBounds(workspace);

        void CheckCommands(int expected)
        {
            var visible = commands.Controls.Cast<Control>().Where(c => c.Visible).OrderBy(c => c.Left).ToArray();
            if (visible.Length != expected || visible.Any(c => c.Width <= 0 || c.Height <= 0 ||
                c.Top != visible[0].Top || !commands.ClientRectangle.Contains(c.Bounds)) ||
                visible.Zip(visible.Skip(1)).Any(pair => pair.First.Right > pair.Second.Left))
                throw new InvalidOperationException($"{form.Text} · {workspace.Width} · 분석표 명령 한 줄 표시 {visible.Length}/{expected}");
        }

        void CheckStrips(SectionRow[] rows, string stage)
        {
            var strips = Member<System.Collections.IDictionary>(table, "strips");
            for (int i = 0; i < 3; i++)
                if (strips[rows[i]] is not Control { Visible: true } panel || panel.Parent != grid ||
                    panel.Top != grid.GetRowDisplayRectangle(i, false).Top + grid.RowTemplate.Height ||
                    panel.Bottom != grid.GetRowDisplayRectangle(i, false).Bottom)
                    throw new InvalidOperationException($"{form.Text} · {stage} · {i+1}행 상세값 위치와 표시");
        }

        CheckCommands(6);
        var sample = Enumerable.Range(1, 45).Select(i => new SectionRow { [Segment] = $"구간 {i}" }).ToArray();
        try
        {
            table.LoadRows(sample);
            var fixedCommands = commands.Controls.OfType<Button>().Where(c => c.Visible).ToDictionary(c => c, c => c.Left);
            table.CheckRows([0, 1, 2]);
            if (fixedCommands.Any(item => item.Key.Left != item.Value) && commands.Controls.OfType<Button>().All(c => c.Text == c.AccessibleName))
                throw new InvalidOperationException($"{form.Text} · 구간을 체크해도 복사·삭제 버튼 위치 유지");
            foreach (int width in new[] { 1024, 1280, 1600 })
            {
                bounds.Resize(new Size(width, 900));
                await Task.Delay(180);
                CheckCommands(8);
            }
            bounds.Resize(new Size(1024, 900));
            await Task.Delay(180);
            // An arrow that could take the focus would hand it to the first box when it hides, and scroll the strip back.
            table.ToggleOptions(0);
            await Task.Delay(180);
            var arrows = grid.Controls.OfType<Panel>().SelectMany(panel => panel.Controls.OfType<Button>())
                .Where(button => button.AccessibleName is "뒤쪽 상세값" or "앞쪽 상세값").ToArray();
            var next = arrows.Single(button => button.AccessibleName == "뒤쪽 상세값");
            if (next.Visible)
            {
                typeof(Button).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(next, [EventArgs.Empty]);
                await Task.Delay(120);
                if (next.CanSelect || !arrows.Single(button => button != next).Visible)
                    throw new InvalidOperationException($"{form.Text} · 상세값 화살표를 누르면 뒤쪽 칸 표시");
            }
            table.ToggleOptions(0);
            bounds.Resize(new Size(1600, 900));
            await Task.Delay(180);
            for (int i = 0; i < 3; i++) table.ToggleOptions(i);
            grid.FirstDisplayedScrollingRowIndex = 25;
            await Task.Delay(120);
            grid.FirstDisplayedScrollingRowIndex = 0;
            await Task.Delay(120);
            CheckStrips(sample, "스크롤 복귀");
            workspace.SnapshotTargets().Single(t => t.Name == nameof(SignalWindow)).Open();
            await Task.Delay(300);
            workspace.ShowAnalysis(form);
            await Task.Delay(300);
            CheckStrips(sample, "도구 복귀");
        }
        finally
        {
            table.LoadRows(saved);
            bounds.Resize(size);
        }
    }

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
            if (view.Controls.OfType<HScrollBar>().FirstOrDefault(s => s.Visible) is { } scroll)
            {
                view.HorizontalScrollingOffset = Math.Max(0, scroll.Maximum - scroll.LargeChange + 1);
                await Task.Delay(200);
                capture("sections-scrolled", "분석표 · 상세값을 펼치고 가로 스크롤");
                view.HorizontalScrollingOffset = 0;
            }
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
                    var totals=Member<Panel>(table,"totals");
                    var panel=Member<Panel>(table,"detailPanel");
                    var grade=totals.Controls.OfType<Button>().Single(b=>b.AccessibleName?.StartsWith("서비스수준 D ")==true);
                    grade.PerformClick();
                    panel.ScrollControlIntoView(totals);
                    await Task.Delay(250);
                    capture("sections-grade-d","분석표 · 서비스수준 D 구간 표시");
                    grade.PerformClick();
                    panel.AutoScrollPosition=Point.Empty;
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
