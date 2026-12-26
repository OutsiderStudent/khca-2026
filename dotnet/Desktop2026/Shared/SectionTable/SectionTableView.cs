using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView : UserControl
{
    private sealed class SectionGrid : DataGridView
    {
        // Reapply after DesktopTheme has fitted standard data rows.
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible && Parent is SectionTableView view) view.Fit();
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (Parent is SectionTableView view) view.Fit();
        }
    }

    private readonly SectionGrid grid = new()
    {
        Dock = DockStyle.Fill, RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false, AllowUserToResizeColumns = false, SelectionMode = DataGridViewSelectionMode.CellSelect,
        BackgroundColor = DesktopTheme.Surface, BorderStyle = BorderStyle.None, GridColor = DesktopTheme.Divider,
        EnableHeadersVisualStyles = false, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None, EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2
    };
    private readonly List<SectionRow> rows = [];
    private readonly List<SectionAnalysis> analyses = [];
    private readonly Label count = new() { AutoSize = true, ForeColor = DesktopTheme.Text };
    private readonly ListBox notices = new() { Dock = DockStyle.Bottom, IntegralHeight = false, BorderStyle = BorderStyle.None };
    private readonly List<int> targets = [];
    private readonly FlowLayoutPanel commands = new() { Dock = DockStyle.Top, WrapContents = false };
    private readonly Label legend = new() { Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = DesktopTheme.Muted, Text = "  🟧 꼭 넣을 칸    ▧ 계산 결과    기울임  윗줄에서 이어진 값    0.95  비웠을 때 기본값    ■ 안 쓰는 칸    ·    Ctrl+V 여러 칸 붙여넣기" };
    private readonly ContextMenuStrip choices = new();
    private bool syncing;
    private int Current => Math.Clamp(grid.CurrentCell?.RowIndex ?? 0,0,rows.Count-1);
    internal event Action? Edited;
    internal event Action<string>? Status;
    internal event Action<SectionAnalysis>? OpenDetail;
    internal bool Pending => grid.IsCurrentCellDirty;
    internal SectionRow[] Snapshot() { grid.EndEdit(); return rows.ToArray(); }

    internal SectionTableView()
    {
        Dock = DockStyle.Fill;
        BackColor = DesktopTheme.Surface;
        commands.Controls.Add(count);
        foreach (string text in new[] { "구간 추가","구간 복사","구간 삭제" })
        {
            var button = new RoundedButton { Text = text, AutoSize = false };
            button.Click += (_,_) => ChangeRows(text);
            commands.Controls.Add(button);
        }
        for (int i=0;i<Widths.Length;i++)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Titles[i], Name = ((SectionField)i).ToString(),
                SortMode = DataGridViewColumnSortMode.NotSortable, Frozen = i < 3, ReadOnly = i == 0 || i >= (int)Peak });
        Controls.AddRange([grid,notices,legend,commands]);
        InitPanel();
        grid.CellPainting += PaintCell;
        grid.Paint += PaintGroups;
        grid.Scroll += (_,_) => grid.Invalidate();
        grid.SizeChanged += (_,_) => Fit();
        DpiChangedAfterParent += (_,_) => Fit();
        VisibleChanged += (_,_) => { if (Visible) Fit(); };
        grid.CurrentCellChanged += (_,_) => { if (!syncing && rows.Count>0) { grid.Invalidate(); RefreshDetails(); } };
        grid.CellBeginEdit += (_,e) => e.Cancel = analyses[e.RowIndex].Applied.Unused((SectionField)e.ColumnIndex);
        grid.CellEndEdit += (_,e) =>
        {
            if (syncing) return;
            int i=e.RowIndex;
            var f=(SectionField)e.ColumnIndex;
            string value=grid[e.ColumnIndex,i].Value?.ToString() ?? "";
            if (value == rows[i].Text(f)) return;
            if (!Set(i,f,value))
            {
                grid[e.ColumnIndex,i].Value = rows[i].Text(f);
                Status?.Invoke($"{i+1}행 · {SectionRow.Labels[(int)f]} 입력값을 확인하세요.");
                return;
            }
            UpdateRows([i]);
        };
        grid.CellMouseClick += (_,e) =>
        {
            if (e.RowIndex<0 || e.ColumnIndex<1 || grid.IsCurrentCellInEditMode) return;
            var f=(SectionField)e.ColumnIndex;
            var list=SectionRow.Choices(f);
            if (list.Length==0 || analyses[e.RowIndex].Applied.Unused(f)) return;
            choices.Items.Clear();
            foreach (var label in list.Where(v=>v!="고속국도"))
                choices.Items.Add(label,null,(_,_)=> { Set(e.RowIndex,f,label); UpdateRows([e.RowIndex]); });
            var cell=grid.GetCellDisplayRectangle(e.ColumnIndex,e.RowIndex,true);
            choices.Show(grid,cell.Left,cell.Bottom);
        };
        grid.CurrentCellDirtyStateChanged += (_,_) => { if (!syncing && grid.IsCurrentCellDirty) Edited?.Invoke(); };
        grid.KeyDown += GridKey;
        notices.Click += (_,_) => { if (notices.SelectedIndex>=0) Go(targets[notices.SelectedIndex]); };
        Disposed += (_,_) => { choices.Dispose(); italic?.Dispose(); detailPanel.Dispose(); };
        LoadRows([]);
    }

    internal void LoadRows(IEnumerable<SectionRow> source)
    {
        syncing=true;
        grid.CancelEdit();
        rows.Clear();
        rows.AddRange(source);
        Rebuild(0);
    }

    private void EnsureBlank()
    {
        if (rows.Count < SectionRow.Limit && (rows.Count==0 || rows[^1].Count!=0)) rows.Add(new());
    }

    private void Rebuild(int focus)
    {
        syncing=true;
        EnsureBlank();
        analyses.Clear();
        if (grid.RowCount!=rows.Count) grid.RowCount=rows.Count;
        for(int i=0;i<rows.Count;i++) RefreshRow(i);
        syncing=false;
        Go(Math.Clamp(focus,0,rows.Count-1));
        RefreshSummary();
    }

    private void RefreshRow(int i)
    {
        var analysis=new SectionAnalysis(rows[i],i>0 ? analyses[i-1].Applied : null);
        if (i==analyses.Count) analyses.Add(analysis); else analyses[i]=analysis;
        for(int c=1;c<(int)Peak;c++)
        {
            var cell=grid[c,i];
            cell.Value=rows[i].Text((SectionField)c);
            cell.ReadOnly=analysis.Applied.Unused((SectionField)c);
        }
        grid.InvalidateRow(i);
    }

    private void UpdateRows(HashSet<int> edits)
    {
        syncing=true;
        EnsureBlank();
        if (grid.RowCount!=rows.Count) grid.RowCount=rows.Count;
        bool propagate=false;
        for (int i=0;i<rows.Count;i++)
        {
            if (i<analyses.Count && !edits.Contains(i) && !(propagate && rows[i].Continues)) { propagate=false; continue; }
            var old=i<analyses.Count ? analyses[i].Applied : null;
            RefreshRow(i);
            propagate=old==null || SectionRow.Inherited.Any(f=>old.Text(f)!=analyses[i].Applied.Text(f));
        }
        syncing=false;
        Edited?.Invoke();
        RefreshSummary();
    }

    internal void Run()
    {
        grid.EndEdit();
        int i=Current;
        Rebuild(i);
        int first=analyses.FindIndex(a=>a.Invalid);
        if (first>=0) Go(first);
        Status?.Invoke($"{analyses.Count(a=>a.Result!=null)}개 구간을 분석했습니다.");
    }

    private void Go(int row)
    {
        grid.CurrentCell=grid[1,row];
        if (Visible) grid.Focus();
    }

    private void RefreshSummary()
    {
        count.Text=$"구간 {rows.Count(row=>row.Count>0)}개";
        notices.BeginUpdate();
        targets.Clear();
        notices.Items.Clear();
        for (int i=0;i<rows.Count;i++)
            if (analyses[i].Message.Length>0)
            {
                targets.Add(i);
                notices.Items.Add($"  {i+1}행     {analyses[i].Message.Trim()}");
            }
        notices.EndUpdate();
        notices.Visible=targets.Count>0;
        RefreshDetails();
    }

    private void ChangeRows(string action)
    {
        grid.EndEdit();
        var selected=grid.SelectedCells.Cast<DataGridViewCell>().Select(c=>c.RowIndex).Distinct().Order().ToArray();
        if (selected.Length==0) return;
        int index=selected[0];
        if(action=="구간 삭제")
            foreach(int i in selected.Reverse()) rows.RemoveAt(i);
        else
        {
            index=selected[^1]+1;
            var insert=action=="구간 추가" ? [new SectionRow()] : selected.Select(i=>new SectionRow(rows[i])).ToArray();
            if(rows.Count+insert.Length>SectionRow.Limit) { Status?.Invoke("최대 150행입니다."); return; }
            rows.InsertRange(index,insert);
        }
        Rebuild(index);
        Edited?.Invoke();
    }

    private bool Set(int i, SectionField f, string text)
    {
        if (f==Road && text.Trim()=="고속국도") return false;
        return rows[i].Put(f,text);
    }

    private void GridKey(object? sender, KeyEventArgs e)
    {
        if (grid.CurrentCell==null || grid.IsCurrentCellInEditMode) return;
        var cells=grid.SelectedCells.Cast<DataGridViewCell>().ToArray();
        if (e.Control && e.KeyCode==Keys.C)
        {
            e.SuppressKeyPress=true;
            var values=cells.ToDictionary(c=>(c.RowIndex,c.ColumnIndex),c=>Display(c.RowIndex,(SectionField)c.ColumnIndex));
            int left=cells.Min(c=>c.ColumnIndex), right=cells.Max(c=>c.ColumnIndex);
            var copy=string.Join("\r\n",cells.GroupBy(c=>c.RowIndex).OrderBy(g=>g.Key).Select(g=>
                string.Join("\t",Enumerable.Range(left,right-left+1).Select(c=>values.GetValueOrDefault((g.Key,c),"")))));
            if (copy.Length>0) Clipboard.SetText(copy);
            return;
        }
        if (e.KeyCode!=Keys.Delete && !(e.Control && e.KeyCode==Keys.V)) return;
        e.SuppressKeyPress=true;
        string text=e.KeyCode==Keys.Delete ? "" : Clipboard.GetText().ReplaceLineEndings("\n").TrimEnd('\n');
        var edits=new HashSet<int>();
        int rejected=0;
        void Write(int i,int c,string value, SectionRow? previous)
        {
            if (c<=0 || c>=(int)Peak || rows[i].Resolve(previous).Unused((SectionField)c)) return;
            if (!Set(i,(SectionField)c,value)) rejected++;
            else edits.Add(i);
        }
        if (!text.Contains('\t') && !text.Contains('\n'))
        {
            foreach (var cell in cells)
                Write(cell.RowIndex,cell.ColumnIndex,text,cell.RowIndex==0 ? null : analyses[cell.RowIndex-1].Applied);
        }
        else
        {
            int i=cells.Min(c=>c.RowIndex), left=cells.Min(c=>c.ColumnIndex);
            SectionRow? above=i==0 ? null : analyses[i-1].Applied;
            foreach(string line in text.Split('\n'))
            {
                var fields=line.Split('\t');
                if (i>=SectionRow.Limit) { rejected+=fields.Length; continue; }
                if (i==rows.Count) rows.Add(new());
                if (left==1 && fields.Length>=19)
                {
                    rejected+=rows[i].PasteSheet(fields,above);
                    edits.Add(i);
                }
                else for(int j=0;j<fields.Length;j++) Write(i,left+j,fields[j],above);
                above=rows[i++].Resolve(above);
            }
        }
        if(edits.Count>0) UpdateRows(edits);
        if(rejected>0) Status?.Invoke($"{rejected}개 칸을 넣지 못했습니다. 입력 범위와 형식을 확인하세요.");
    }
}
