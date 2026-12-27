using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal interface ISectionDocument
{
    SectionTableView? ActiveTable { get; }
    void MarkImported(string title);
    AnalysisSheet? SectionSheet();
}

internal sealed partial class SectionTableView : UserControl
{
    // AutoHideScroll reparents the grid. Its type remains stable when its parent changes.
    internal sealed class SectionGrid : DataGridView
    {
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if(Table?.RowMouseDown(e)!=true) base.OnMouseDown(e);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if(Table?.dragging!=null) Table.DragAt(e.Location,false);
            else base.OnMouseMove(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if(Table?.dragging!=null) Table.EndDrag(true);
            else base.OnMouseUp(e);
        }
        protected override bool ProcessDialogKey(Keys keyData)
        {
            if(keyData==Keys.Tab && Focused && Table is { } table && CurrentCell?.ColumnIndex==table.DetailColumn &&
                table.strips.TryGetValue(table.rows[table.Current],out var strip))
                return strip.SelectNextControl(null,true,true,true,false);
            return base.ProcessDialogKey(keyData);
        }
        internal SectionGrid() => DoubleBuffered=true;
        internal SectionTableView? Table { get; set; }
    }

    private sealed class SectionCell : DataGridViewTextBoxCell
    {
        public SectionCell() { }
        public override Type EditType => typeof(SectionEditor);
    }

    private sealed class SectionEditor : DataGridViewTextBoxEditingControl
    {
        public SectionEditor() { }

        private bool PasteIntoSelection()
        {
            if(EditingControlDataGridView is not SectionGrid { Table: { } table, CurrentCell: { } cell }
                || Clipboard.GetDataObject() is not { } source) return false;
            table.Paste([cell],source,this);
            return true;
        }

        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            if(keyData is (Keys.Control | Keys.V) or (Keys.Shift | Keys.Insert) && PasteIntoSelection()) return true;
            return base.ProcessCmdKey(ref msg,keyData);
        }

        protected override void WndProc(ref Message m)
        {
            const int WmPaste=0x0302; // Native edit context menu
            if(m.Msg==WmPaste && PasteIntoSelection()) return;
            base.WndProc(ref m);
        }
    }

    internal static void PrepareDetailPage(TabPage page)
    {
        if (!DesktopTheme.CustomColors) return;
        // Scroll hosts copy their target's colour before the inactive page is styled.
        page.UseVisualStyleBackColor = false;
        page.BackColor = DesktopTheme.Background;
        foreach (var child in DesktopTheme.Descendants(page))
        {
            if (child is TabPage nested) nested.UseVisualStyleBackColor = false;
            if (child is TabPage or Panel { AutoScroll: true }) child.BackColor = DesktopTheme.Background;
        }
    }

    internal const string DetailRequired = "구간을 상세 입력으로 연 뒤 만들 수 있습니다.";
    private readonly SectionLayout schema;
    private readonly SectionGrid grid = new()
    {
        Dock = DockStyle.Fill, RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false, AllowUserToResizeColumns = false, SelectionMode = DataGridViewSelectionMode.CellSelect,
        BackgroundColor = DesktopTheme.Surface, BorderStyle = BorderStyle.None, GridColor = DesktopTheme.Divider,
        EnableHeadersVisualStyles = false, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None, ShowCellToolTips = false, EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2
    };
    private readonly SectionHistory history=new();
    private readonly List<SectionRow> rows = [];
    private readonly List<SectionAnalysis> analyses = [];
    private readonly Label count = new() { TextAlign = ContentAlignment.MiddleLeft, ForeColor = DesktopTheme.Text };
    private readonly ListBox notices = new() { Dock = DockStyle.Bottom, IntegralHeight = false, BorderStyle = BorderStyle.None };
    private readonly List<int> targets = [];
    private readonly Panel commands = new() { Dock = DockStyle.Top, Height=48 };
    private readonly Panel legend = new() { Dock=DockStyle.Bottom };
    private readonly ContextMenuStrip choices = MenuRenderer.Context();
    private Point hoverCell=new(-1,-1);
    private bool syncing;
    private int Current => Math.Clamp(grid.CurrentCell?.RowIndex ?? 0,0,rows.Count-1);
    internal event Action? Edited;
    internal event Action<string>? Status;
    internal SectionAnalysis CurrentAnalysis { get { FinishInput(); return analyses[Current]; } }
    internal static bool ConfirmConversion(Form owner,List<string> warnings) =>
        warnings.Count==0 || AppMessage.Show(owner,string.Join("\n",warnings)+"\n\n이 조건으로 계속할까요?",
            "선택한 구간 변환",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;

    internal static InvalidDataException MissingInput(SectionAnalysis item) =>
        new(item.Message.Length>0 ? item.Message : "교통량과 도로 조건을 입력한 구간을 선택하세요.");
    internal string SelectedRoute
    {
        get
        {
            for(int i=Current;i>=0 && rows[i].Count>0;i--)
                if(rows[i].TryGetValue(Route,out var value)) return value;
            return "";
        }
    }
    internal bool Pending => grid.IsCurrentCellDirty || strips.Values.Any(strip=>strip.Pending);

    private void FinishInput()
    {
        grid.EndEdit();
        strips.Values.FirstOrDefault(strip=>strip.ContainsFocus)?.Commit();
    }

    internal SectionRow[] Snapshot() { FinishInput(); return rows.Take(rows.FindLastIndex(r=>r.Count>0)+1).ToArray(); }

    internal SectionTableView(SectionLayout schema)
    {
        this.schema=schema;
        grid.Table=this;
        Dock = DockStyle.Fill;
        DoubleBuffered=true;
        BackColor = DesktopTheme.Surface;
        SizeChanged+=(_,_)=>ClipCard();
        DpiChangedAfterParent+=(_,_)=>ClipCard();
        Padding=new Padding(1,4,1,4);
        SetBold(count,16);
        commands.Controls.Add(count);
        foreach (string text in new[] { "구간 추가","구간 복사","구간 삭제" })
        {
            var button = new RowButton { Text = text, AutoSize = false };
            button.Click += (_,_) => ChangeRows(text);
            commands.Controls.Add(button);
        }
        InitRows();
        InitRefusals();
        commands.Controls.AddRange([download,upload]);
        foreach(var button in commands.Controls.OfType<Button>())
        {
            button.AccessibleName=button.Text;
            commandTips.SetToolTip(button,button.Text);
        }
        commands.ClientSizeChanged+=(_,_)=>FitCommands();
        commands.VisibleChanged+=(_,_)=> { if(commands.Visible) FitCommands(); };
        commands.HandleCreated+=(_,_)=>FitCommands();
        commands.Disposed+=(_,_)=>commandTips.Dispose();
        download.Click += async (_,_) => await TransferAsync(false);
        upload.Click += async (_,_) => await TransferAsync(true);
        for (int i=0;i<schema.Fields.Count;i++)
            grid.Columns.Add(new DataGridViewTextBoxColumn { CellTemplate = new SectionCell(), HeaderText = Titles[(int)schema.Fields[i]], Name = schema.Fields[i].ToString(),
                SortMode = DataGridViewColumnSortMode.NotSortable, Frozen = i < 3, ReadOnly = i == 0 || i >= schema.FirstResult });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name="Details", HeaderText="상세", ReadOnly=true,
            SortMode=DataGridViewColumnSortMode.NotSortable });
        grid.Columns[DetailColumn].DisplayIndex=Array.IndexOf(schema.Fields.ToArray(),Design)+1;
        Controls.AddRange([grid,legend,commands]);
        OutlineOn(commands);
        OutlineOn(legend);
        InitPanel();
        grid.CellPainting += PaintCell;
        grid.Paint += PaintGroups;
        grid.Scroll += (_,e) =>
        {
            PinOptions();
            QueuePin();
            if(e.ScrollOrientation==ScrollOrientation.HorizontalScroll)
                grid.Invalidate(); // discard divider pixels copied by native horizontal scrolling
        };
        grid.HandleDestroyed+=(_,_)=>pinQueued=false;
        grid.HandleCreated += (_,_) => Fit();
        grid.VisibleChanged += (_,_) => { if(grid.Visible) Fit(); };
        grid.SizeChanged += (_,_) => Fit();
        DpiChangedAfterParent += (_,_) => Fit();
        VisibleChanged += (_,_) => { if (Visible) Fit(); };
        grid.CurrentCellChanged += (_,_) =>
        {
            if(syncing || rows.Count==0 || Current==previousRow) return;
            if(previousRow>=0 && previousRow<grid.RowCount) grid.InvalidateRow(previousRow);
            grid.InvalidateRow(Current);
            RefreshDetails();
        };
        grid.CellBeginEdit += (_,_) => ClearRefusals();
        grid.CellBeginEdit += (_,e) => e.Cancel = e.ColumnIndex==DetailColumn || analyses[e.RowIndex].Applied.Unused(schema.Fields[e.ColumnIndex]);
        grid.CellEndEdit += (_,e) =>
        {
            if (syncing) return;
            FillViewport();
            int i=e.RowIndex;
            var f=schema.Fields[e.ColumnIndex];
            string value=grid[e.ColumnIndex,i].Value?.ToString() ?? "";
            if (value == rows[i].Text(f)) return;
            if (!Set(i,f,value))
            {
                grid[e.ColumnIndex,i].Value = rows[i].Text(f);
                Refuse(i,f,value);
                return;
            }
            UpdateRows([i]);
        };
        grid.CellMouseClick += (_,e) =>
        {
            if (e.RowIndex<0 || e.ColumnIndex<1 || grid.IsCurrentCellInEditMode) return;
            if(e.ColumnIndex==DetailColumn) { ToggleOptions(e.RowIndex); return; }
            ShowChoices(e.ColumnIndex,e.RowIndex);
        };
        grid.CellMouseEnter+=(_,e)=>
        {
            hoverCell=new(e.ColumnIndex,e.RowIndex);
            if(e.ColumnIndex>=0 && e.RowIndex>=0) grid.InvalidateCell(e.ColumnIndex,e.RowIndex);
        };
        grid.CellMouseLeave+=(_,e)=>
        {
            hoverCell=new(-1,-1);
            if(e.ColumnIndex>=0 && e.RowIndex>=0 && e.RowIndex<grid.RowCount) grid.InvalidateCell(e.ColumnIndex,e.RowIndex);
        };
        grid.CurrentCellDirtyStateChanged += (_,_) => { if (!syncing && grid.IsCurrentCellDirty) Edited?.Invoke(); };
        grid.ClipboardCopyMode=DataGridViewClipboardCopyMode.Disable;
        grid.KeyDown += GridKey;
        InitFooter();
        Disposed += (_,_) => { choices.Dispose(); italic?.Dispose(); AutoHideScroll.LayoutHost(detailPanel).Dispose(); };
        LoadRows([]);
    }

    internal void LoadRows(IEnumerable<SectionRow> source)
    {
        ClearRefusals();
        syncing=true;
        grid.CancelEdit();
        checkedRows.Clear();
        highlighted=null;
        rows.Clear();
        rows.AddRange(source);
        Rebuild(0);
        history.Reset(rows);
    }

    private void EnsureBlank()
    {
        if (rows.Count < SectionRow.Limit && (rows.Count==0 || rows[^1].Count!=0)) rows.Add(new());
    }

    private void Rebuild(int focus,int first=0)
    {
        syncing=true;
        EnsureBlank();
        analyses.RemoveRange(first,analyses.Count-first);
        if (grid.RowCount!=rows.Count) grid.RowCount=rows.Count;
        for(int i=first;i<rows.Count;i++) RefreshRow(i);
        syncing=false;
        Go(Math.Clamp(focus,0,rows.Count-1));
        RefreshSummary();
    }

    private void RefreshRow(int i)
    {
        var analysis=new SectionAnalysis(rows[i],i>0 ? analyses[i-1].Applied : null,schema);
        if (i==analyses.Count) analyses.Add(analysis); else analyses[i]=analysis;
        for(int c=1;c<schema.FirstResult;c++)
        {
            var cell=grid[c,i];
            string value=rows[i].Text(schema.Fields[c]);
            if(cell.Value as string!=value) cell.Value=value;
            cell.ReadOnly=analysis.Applied.Unused(schema.Fields[c]);
        }
        grid.InvalidateRow(i);
    }

    private void UpdateRows(HashSet<int> edits)
    {
        ClearRefusals();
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
        history.Record(rows,Current,Math.Max(1,grid.CurrentCell?.ColumnIndex ?? 1));
        Edited?.Invoke();
        RefreshSummary();
    }

    internal void Run()
    {
        FinishInput();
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
        RefreshChecks();
        count.Text=$"구간 {rows.Count(row=>row.Count>0)}개";
        FitCommands();
        PositionOptions();
        RefreshGrades();
        targets.Clear();
        for(int i=0;i<rows.Count;i++)
            if(analyses[i].Message.Length>0) targets.Add(i);
        notices.Items.Clear();

        FitNotices();
        FillViewport();
        RefreshDetails();
    }

    private void ChangeRows(string action)
    {
        grid.EndEdit();
        var selected=grid.SelectedCells.Cast<DataGridViewCell>().Select(c=>c.RowIndex).Distinct().Order().ToArray();
        if(action!="구간 추가" && checkedRows.Count>0) selected=CheckedIndices();
        if (selected.Length==0) return;
        var operation=action switch { "구간 삭제"=>RowOperation.Delete, "구간 추가"=>RowOperation.Add, _=>RowOperation.Copy };
        ChangeRows(operation,selected,selected[^1]+1);
    }

    private void ChangeRows(RowOperation operation,int[] selected,int destination)
    {
        var error=SectionRows.Change(rows,schema,operation,selected,destination,out int index);
        if(error!=null) { Status?.Invoke(error); return; }
        Rebuild(index,Math.Min(selected[0],index));
        history.Record(rows,Current);
        Edited?.Invoke();
        if(operation==RowOperation.Delete) Status?.Invoke($"{selected.Length}개 구간을 삭제했습니다. Ctrl+Z로 되돌릴 수 있습니다.");
    }

    internal bool ShowChoices(int column,int index)
    {
        if(!schema.DataColumn(column) || index<0) return false;
        var field=schema.Fields[column];
        var list=SectionRow.Choices(field);
        if(list.Length==0 || analyses[index].Applied.Unused(field)) return false;
        grid.EndEdit();
        foreach(var old in choices.Items.Cast<ToolStripItem>().ToArray()) old.Dispose();
        foreach(string label in list.Where(v=>v!="고속국도"))
            choices.Items.Add(new ToolStripMenuItem(label,null,(_,_)=> { Set(index,field,label); UpdateRows([index]); })
                { Checked=analyses[index].Applied.Text(field)==label });
        var cell=grid.GetCellDisplayRectangle(column,index,true);
        choices.MinimumSize=new Size(grid.Columns[column].Width,0);
        choices.Show(grid,cell.Left,cell.Top+Px(40));
        choices.Items.OfType<ToolStripMenuItem>().FirstOrDefault(item=>item.Checked)?.Select();
        return true;
    }

    private bool Set(int i, SectionField f, string text)
    {
        if (f==Road && text.Trim()=="고속국도") return false;
        return rows[i].Put(f,text);
    }

    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        if(grid.Focused && grid.CurrentCell?.ColumnIndex==DetailColumn && keyData is Keys.Enter or Keys.Space)
        {
            ToggleOptions(Current);
            return true;
        }
        if(keyData==Keys.Escape && dragging!=null) { EndDrag(false); return true; }
        if(grid.Focused && keyData==(Keys.Alt|Keys.Down) && grid.CurrentCell is { } current &&
            ShowChoices(current.ColumnIndex,current.RowIndex)) return true;
        if(grid.Focused && keyData is (Keys.Alt|Keys.Up) or (Keys.Alt|Keys.Down))
        {
            grid.EndEdit();
            MoveRows(keyData==(Keys.Alt|Keys.Up) ? -1 : 1);
            return true;
        }
        if(keyData is (Keys.Control|Keys.Z) or (Keys.Control|Keys.Y))
        {
            if(grid.IsCurrentCellInEditMode || strips.Values.Any(s=>s.Editing))
                return base.ProcessCmdKey(ref msg,keyData);
            if(history.Restore(rows,keyData==(Keys.Control|Keys.Y),out int focus,out int column))
            {
                ClearRefusals();
                Rebuild(focus);
                if(column<grid.ColumnCount) grid.CurrentCell=grid[column,Current];
                Edited?.Invoke();
            }
            return true;
        }
        return base.ProcessCmdKey(ref msg,keyData);
    }

    private void GridKey(object? sender, KeyEventArgs e)
    {
        if (!grid.Focused || grid.CurrentCell==null || grid.IsCurrentCellInEditMode) return;
        if(grid.CurrentCell.ColumnIndex==DetailColumn && e.KeyCode is Keys.Space or Keys.Enter)
        {
            e.SuppressKeyPress=true;
            ToggleOptions(Current);
            return;
        }
        if(grid.CurrentCell.ColumnIndex==0 && e.KeyCode==Keys.Space)
        {
            e.SuppressKeyPress=true;
            CheckRows(checkedRows.Contains(rows[Current]) ? CheckedIndices().Except([Current]).ToArray() : [..CheckedIndices(),Current]);
            return;
        }
        var cells=grid.SelectedCells.Cast<DataGridViewCell>().Where(c=>schema.DataColumn(c.ColumnIndex)).ToArray();
        if(cells.Length==0) return;
        if (e.Control && e.KeyCode==Keys.C)
        {
            e.SuppressKeyPress=true;
            var values=cells.ToDictionary(c=>(c.RowIndex,c.ColumnIndex),c=>Display(c.RowIndex,schema.Fields[c.ColumnIndex]));
            int left=cells.Min(c=>c.ColumnIndex), right=cells.Max(c=>c.ColumnIndex);
            var copy=string.Join("\r\n",cells.GroupBy(c=>c.RowIndex).OrderBy(g=>g.Key).Select(g=>
                string.Join("\t",Enumerable.Range(left,right-left+1).Select(c=>values.GetValueOrDefault((g.Key,c),"")))));
            var data=new DataObject();
            data.SetData(DataFormats.UnicodeText,copy);
            var bytes=SectionClipboard.Copy(rows,cells.Select(c=>(c.RowIndex,c.ColumnIndex)),schema);
            data.SetData(SectionClipboard.Format,false,new MemoryStream(bytes));
            Clipboard.SetDataObject(data,true);
            return;
        }
        if (e.KeyCode!=Keys.Delete && e.KeyData is not ((Keys.Control | Keys.V) or (Keys.Shift | Keys.Insert))) return;
        e.SuppressKeyPress=true;
        if(e.KeyCode==Keys.Delete) Paste(cells,null,null);
        else if(Clipboard.GetDataObject() is { } source) Paste(cells,source,null);
    }

    private void Paste(DataGridViewCell[] cells, IDataObject? source, SectionEditor? editor)
    {
        var stream=source?.GetData(SectionClipboard.Format,false) as MemoryStream;
        var text=source?.GetData(DataFormats.UnicodeText) as string;
        if(source!=null && stream==null && string.IsNullOrEmpty(text)) return;
        if(editor!=null)
        {
            if(!SectionClipboard.PasteAsTable(text ?? "",stream!=null,out var single))
            {
                editor.SelectedText=single;
                return;
            }
            syncing=true;
            try
            {
                grid.CancelEdit();
                grid.EndEdit();
                grid.Focus();
            }
            finally { syncing=false; }
        }
        var edits=new HashSet<int>();
        string message="";
        var refusedCells=new List<(int Row,SectionField Field)>();
        int rejected=SectionClipboard.Paste(rows,cells.Select(c=>(c.RowIndex,c.ColumnIndex)).ToArray(),
            text ?? "",stream?.ToArray(),edits,schema,value=>message=value,refusedCells);
        if(edits.Count>0) UpdateRows(edits);
        if(editor!=null)
        {
            // Finish after the native paste message and any queued edit activation.
            var start=cells[0];
            grid.BeginInvoke((Action)(()=>
            {
                if(grid.IsDisposed || grid.CurrentCell!=start) return;
                if(grid.IsCurrentCellInEditMode && !grid.IsCurrentCellDirty) grid.EndEdit();
                grid.InvalidateCell(start);
            }));
        }
        if(rejected>0) message+=" "+RefusedPaste(rejected,refusedCells);
        if(message.Length>0) Status?.Invoke(message.Trim());
    }
}
