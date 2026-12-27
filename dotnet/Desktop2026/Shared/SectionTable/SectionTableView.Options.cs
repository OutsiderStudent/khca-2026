using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private readonly Dictionary<SectionRow,OptionStrip> strips=[];
    private static readonly Color OptionFill=Color.FromArgb(249,248,255);
    private bool placing, pinQueued;

    // Scrolling and restoring a cached tool can finish moving child windows after Scroll.
    private void QueuePin()
    {
        if(pinQueued || strips.Count==0 || !grid.IsHandleCreated || grid.IsDisposed) return;
        pinQueued=true;
        grid.BeginInvoke((Action)(()=>
        {
            pinQueued=false;
            if(grid.IsDisposed || !grid.Visible) return;
            PinOptions();
            foreach(var strip in strips.Values)
                if(strip.Visible) strip.Invalidate(true);
        }));
    }

    private int DetailColumn=>schema.Fields.Count;
    private int StripWidth=>Math.Max(1,grid.ClientSize.Width-SystemInformation.VerticalScrollBarWidth);

    internal void ToggleOptions(int i)
    {
        if(i<0 || i>=rows.Count || rows[i].Count==0) return;
        grid.EndEdit();
        var row=rows[i];
        if(strips.Remove(row,out var existing)) existing.Dispose();
        else
        {
            var strip=new OptionStrip(this,row);
            strips.Add(row,strip);
            grid.Controls.Add(strip);
            strip.BringToFront();
        }
        PositionOptions();
        if(strips.ContainsKey(row) && grid.Rows[i].Displayed)
        {
            int bottom=grid.ClientSize.Height-(narrow ? SystemInformation.HorizontalScrollBarHeight : 0);
            int first=grid.FirstDisplayedScrollingRowIndex;
            int excess=grid.GetRowDisplayRectangle(i,false).Bottom-bottom;
            int next=first;
            while(excess>0 && next>=0 && next<i) excess-=grid.Rows[next++].Height;
            if(next>first) grid.FirstDisplayedScrollingRowIndex=next;
            PinOptions();
        }
        grid.InvalidateRow(i);
        FillViewport();
    }

    private void PositionOptions()
    {
        if(syncing || placing || grid.IsDisposed || grid.RowCount!=analyses.Count || rows.Count!=analyses.Count) return;
        placing=true;
        try
        {
            foreach(var (row,strip) in strips.ToArray())
                if(!rows.Contains(row) || row.Count==0)
                {
                    strips.Remove(row);
                    strip.Dispose();
                }
            for(int i=0;i<rows.Count;i++)
            {
                int height=Px(40);
                if(strips.TryGetValue(rows[i],out var strip))
                    height+=strip.Arrange(StripWidth,analyses[i].Applied,checkedRows.Count>0);
                var line=grid.Rows[i];
                if(line.Height!=height) line.Height=height;
                var padding=new Padding(0,0,0,height-Px(40));
                if(line.DefaultCellStyle.Padding!=padding) line.DefaultCellStyle.Padding=padding;
            }
            PinOptions();
            QueuePin();
        }
        finally { placing=false; }
    }

    private void PinOptions()
    {
        if(syncing || !grid.IsHandleCreated) return;
        foreach(var (row,strip) in strips)
        {
            int i=rows.IndexOf(row);
            if(i<0 || i>=grid.RowCount || !grid.Rows[i].Displayed) { strip.Visible=false; continue; }
            int y=grid.GetRowDisplayRectangle(i,false).Y+Px(40);
            strip.SetBounds(0,y,StripWidth,grid.Rows[i].Height-Px(40));
            strip.Visible=y>=grid.ColumnHeadersHeight && y<grid.ClientSize.Height;
        }
    }

    private void ApplyOptions(SectionRow source)
    {
        var edits=new HashSet<int>();
        foreach(int i in CheckedIndices())
            if(rows[i]!=source && SectionRows.ApplyOptions(source,rows[i],analyses[i].Applied)) edits.Add(i);
        if(edits.Count>0) UpdateRows(edits);
    }

    private void CommitOption(SectionRow row,SectionField field,Control editor,string text)
    {
        int i=rows.IndexOf(row);
        if(syncing || placing || i<0 || Disposing || IsDisposed) return;
        if(!SectionRow.Normalize(field,text,out var value))
        {
            editor.Text=row.Text(field);
            Status?.Invoke($"{i+1}행 · {SectionRow.Labels[(int)field]} 입력 범위를 확인하세요.");
            return;
        }
        if(row.Text(field)==value) return;
        row.Put(field,value);
        UpdateRows([i]);
    }

    private sealed class OptionStrip : Panel
    {
        private static readonly (SectionField Field,string Name,string Unit)[] Fields=[
            (Light,"소형","%"),(Heavy,"대형","%"),(SectionField.Width,"차로폭","m"),(Clearance,"측방여유","m"),
            (Obstacle,"장애물",""),(Slope,"종단경사","%"),(SlopeLength,"경사 길이","m"),(Tunnel,"터널","m"),
            (Other,"보정계수",""),(Bend,"굴곡도","°/km"),(Hill,"경사도","m/km"),(Access,"유출입","개"),(Maximum,"관측속도","km/h")];
        private readonly SectionTableView table;
        private readonly SectionRow source;
        private readonly Dictionary<SectionField,Control> inputs=[];
        private readonly RoundedButton apply=new() { Text="체크한 구간에도 적용" };
        private readonly RoundedButton reset=new() { Text="기본값으로" };
        private readonly List<(string Caption,Rectangle Label,Rectangle Frame,string Unit,bool Direct,bool Rule)> labels=[];
        private int P(int n)=>table.Px(n);

        internal OptionStrip(SectionTableView owner,SectionRow row)
        {
            table=owner;
            source=row;
            DoubleBuffered=true;
            BackColor=OptionFill;
            foreach(var (field,name,_) in Fields)
            {
                if(!table.schema.Accepts(field)) continue;
                Control editor;
                if(field==Obstacle)
                {
                    var button=new RoundedButton();
                    button.Click+=(_,_)=>ShowObstacles(button);
                    button.KeyDown+=(_,e)=> { if(e.Alt && e.KeyCode==Keys.Down) { e.SuppressKeyPress=true; ShowObstacles(button); } };
                    editor=button;
                }
                else
                {
                    var text=new TextBox { BorderStyle=BorderStyle.None,TextAlign=HorizontalAlignment.Right };
                    text.Enter+=(_,_)=>text.SelectAll();
                    text.Leave+=(_,_)=>table.CommitOption(row,field,text,text.Text);
                    text.KeyDown+=(_,e)=>
                    {
                        if(e.KeyCode==Keys.Escape) text.Text=source.Text(field);
                        if(e.KeyCode is Keys.Escape or Keys.Enter) { e.SuppressKeyPress=true; table.grid.Focus(); }
                    };
                    editor=text;
                }
                editor.TabIndex=(int)field;
                editor.AccessibleName=name;
                inputs.Add(field,editor);
                Controls.Add(editor);
            }
            apply.TabIndex=100;
            reset.TabIndex=101;
            apply.Click+=(_,_)=>table.ApplyOptions(row);
            reset.Click+=(_,_)=>
            {
                int i=table.rows.IndexOf(source);
                if(i<0) return;
                foreach(var field in inputs.Keys) source.Remove(field);
                table.UpdateRows([i]);
            };
            Controls.AddRange([apply,reset]);
        }

        internal bool Pending => inputs.Any(pair=>pair.Value is TextBox { Focused:true } box && box.Text!=source.Text(pair.Key));

        internal void Commit()
        {
            foreach(var (field,editor) in inputs)
                if(editor is TextBox { Focused:true } box) table.CommitOption(source,field,box,box.Text);
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if((keyData & Keys.KeyCode)==Keys.Tab && !keyData.HasFlag(Keys.Control))
            {
                var current=Controls.Cast<Control>().FirstOrDefault(c=>c.Focused);
                if(!SelectNextControl(current,!keyData.HasFlag(Keys.Shift),true,true,false)) table.grid.Focus();
                return true;
            }
            return base.ProcessDialogKey(keyData);
        }

        private void ShowObstacles(Button button)
        {
            var menu=MenuRenderer.Context();
            menu.MinimumSize=new Size(button.Width,0);
            foreach(var label in new[] { "기본값","한쪽","양쪽" })
                menu.Items.Add(new ToolStripMenuItem(label,null,(_,_)=>table.CommitOption(source,Obstacle,button,label=="기본값" ? "" : label))
                    { Checked=source.Text(Obstacle)==(label=="기본값" ? "" : label) });
            menu.Closed+=(_,_)=>BeginInvoke(menu.Dispose);
            menu.Show(button,0,button.Height);
        }

        internal int Arrange(int width,SectionRow applied,bool hasChecks)
        {
            labels.Clear();
            var fields=Fields.Where(f=>inputs.ContainsKey(f.Field) && !applied.Unused(f.Field) &&
                (applied.Interrupted || f.Field<=Other)).ToArray();
            foreach(var (key,control) in inputs) control.Visible=fields.Any(f=>f.Field==key);
            int actions=P(236);
            int x=P(12),y=0;
            int Measure(string text)=>TextRenderer.MeasureText(text,Font,Size.Empty,TextFormatFlags.NoPadding).Width;
            int need=fields.Sum(f=>Measure(f.Name)+P(80)+(f.Unit.Length>1 ? P(20) : 0));
            bool two=width<need+actions+P(16);
            int split=two ? Math.Clamp((fields.Length+2)/2,1,fields.Length) : fields.Length;
            for(int i=0;i<fields.Length;i++)
            {
                if(i==split) { x=P(12); y=P(44); }
                var (field,name,unit)=fields[i];
                int end=i<split ? split : fields.Length;
                int right=width-(end==fields.Length ? actions : P(8));
                int slot=Math.Min(Measure(name)+P(unit.Length>1 ? 100 : 80),(right-x)/(end-i));
                int caption=Math.Min(Measure(name)+P(4),slot/2);
                var label=new Rectangle(x,y,caption,P(44));
                var frame=new Rectangle(x+caption,y+P(8),Math.Max(P(24),slot-caption-P(12)),P(28));
                bool direct=source.ContainsKey(field);
                labels.Add((name,label,frame,unit,direct,field is SectionField.Width or Slope or Other or Bend));
                var input=inputs[field];
                input.ForeColor=direct ? DesktopTheme.Text : DesktopTheme.Muted;
                if(input is TextBox text)
                {
                    text.PlaceholderText=applied.Text(field)=="" ? "0" : applied.Text(field);
                    if(!text.Focused && text.Text!=source.Text(field)) text.Text=source.Text(field);
                    text.SetBounds(frame.Left+P(4),y+(P(44)-text.PreferredHeight)/2,
                        Math.Max(P(18),frame.Width-P(10)-Measure(unit)),text.PreferredHeight);
                }
                else
                {
                    input.Text=applied.Text(field)+" ▾";
                    input.Bounds=frame;
                }
                x+=slot;
            }
            apply.Enabled=hasChecks;
            apply.SetBounds(width-actions,y+P(8),P(136),P(28));
            reset.SetBounds(width-P(96),y+P(8),P(88),P(28));
            Invalidate();
            return y+P(44);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            using var line=new Pen(DesktopTheme.Divider);
            using var accent=new SolidBrush(DesktopTheme.Accent);
            g.FillRectangle(accent,0,0,P(4),Height);
            g.DrawLine(line,0,Height-1,Width,Height-1);
            foreach(var item in labels)
            {
                if(item.Rule) g.DrawLine(line,item.Label.Left-P(6),item.Frame.Top,item.Label.Left-P(6),item.Frame.Bottom);
                table.DrawText(g,item.Caption,item.Label,DesktopTheme.Muted,Font,TextFormatFlags.Left);
                DesktopTheme.Round(g,item.Frame,P(6),Color.White,item.Direct ? DesktopTheme.Accent : DesktopTheme.InputBorder);
                table.DrawText(g,item.Unit,Rectangle.Inflate(item.Frame,-P(4),0),DesktopTheme.Muted,Font,TextFormatFlags.Right);
            }
        }
    }
}
