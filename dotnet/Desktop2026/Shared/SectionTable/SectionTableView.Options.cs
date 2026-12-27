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
    // The host clips the native bar, so its width is the visible width with and without the bar.
    private int StripWidth=>Math.Max(1,AutoHideScroll.LayoutHost(grid) is var host && host!=grid ? host.ClientSize.Width :
        grid.ClientSize.Width-SystemInformation.VerticalScrollBarWidth);

    internal void ToggleOptions(int i)
    {
        if(i<0 || i>=rows.Count) return;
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
                if(!rows.Contains(row))
                {
                    strips.Remove(row);
                    strip.Dispose();
                }
            for(int i=0;i<rows.Count;i++)
            {
                int height=Px(40);
                if(strips.TryGetValue(rows[i],out var strip))
                    height+=strip.Arrange(StripWidth,analyses[i].Applied,checkedRows.Any(r=>r.Count>0 && r!=rows[i]));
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
            int bottom=grid.ClientSize.Height-(grid.Controls.OfType<HScrollBar>().FirstOrDefault(bar=>bar.Visible)?.Height ?? 0);
            int height=Math.Min(grid.Rows[i].Height-Px(40),bottom-y);
            if(height>0) strip.SetBounds(0,y,StripWidth,height);
            strip.Visible=y>=grid.ColumnHeadersHeight && height>0;
        }
    }

    private void ApplyOptions(SectionRow source)
    {
        var edits=new HashSet<int>();
        foreach(int i in CheckedIndices())
            if(rows[i]!=source && rows[i].Count>0 && SectionRows.ApplyOptions(source,rows[i],analyses[i].Applied)) edits.Add(i);
        if(edits.Count>0) UpdateRows(edits);
    }

    private void CommitOption(SectionRow row,SectionField field,Control editor,string text)
    {
        int i=rows.IndexOf(row);
        if(syncing || placing || i<0 || Disposing || IsDisposed) return;
        if(!SectionRow.Normalize(field,text,out var value))
        {
            editor.Text=row.Text(field);
            Refuse(i,field,text,editor);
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
        private sealed class BufferedPanel : Panel
        {
            internal BufferedPanel() { DoubleBuffered=true; BackColor=OptionFill; }
        }
        private readonly BufferedPanel viewport=new(), content=new();
        private readonly ArrowButton back=new(ArrowDirection.Left) { AccessibleName="앞쪽 상세값", TabStop=false };
        private readonly ArrowButton forward=new(ArrowDirection.Right) { AccessibleName="뒤쪽 상세값", TabStop=false };
        private int first, limit;

        // An arrow hides at the last page. If it held the focus, the first box would take it and scroll the strip back.
        private sealed class ArrowButton : RoundedButton
        {
            private readonly ArrowDirection direction;

            internal ArrowButton(ArrowDirection direction)
            {
                this.direction=direction;
                SetStyle(ControlStyles.Selectable,false);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                DesktopTheme.Chevron(e.Graphics,this,new Rectangle(0,0,Width-1,Height-1),direction,DesktopTheme.Text);
            }
        }

        // The native placeholder disappears with the focus, exactly when the value in use matters most.
        private sealed class ValueBox : TextBox
        {
            protected override void OnTextChanged(EventArgs e)
            {
                base.OnTextChanged(e);
                Invalidate();
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if(m.Msg!=0x000F || !Focused || TextLength>0 || PlaceholderText.Length==0) return;
                using var g=Graphics.FromHwnd(Handle);
                TextRenderer.DrawText(g,PlaceholderText,Font,ClientRectangle,DesktopTheme.Muted,BackColor,
                    TextFormatFlags.Right|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
            }
        }
        private readonly SectionTableView table;
        private readonly SectionRow source;
        private readonly Dictionary<SectionField,Control> inputs=[];
        private readonly RoundedButton apply=new() { Text="체크한 구간에도 적용" };
        private readonly RoundedButton reset=new() { Text="기본값으로" };
        private readonly List<(string Caption,Rectangle Label,Rectangle Frame,string Unit,bool Direct,bool Rule,bool Boxed)> labels=[];
        private int P(int n)=>table.Px(n);

        internal OptionStrip(SectionTableView owner,SectionRow row)
        {
            table=owner;
            source=row;
            DoubleBuffered=true;
            BackColor=OptionFill;
            viewport.Controls.Add(content);
            Controls.AddRange([viewport,back,forward]);
            content.Paint+=PaintFields;
            back.Click+=(_,_)=>
            {
                int last=first;
                while(first>0 && Fits(first-1,last-1,true)) first--;
                if(first==last && first>0) first--;
                ShowFields();
            };
            forward.Click+=(_,_)=> { first=LastShown()+1; ShowFields(); };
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
                    var text=new ValueBox { BorderStyle=BorderStyle.None,TextAlign=HorizontalAlignment.Right };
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
                content.Controls.Add(editor);
                editor.Enter+=(_,_)=>Reveal(editor);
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
                var current=inputs.Values.Concat([apply,reset]).FirstOrDefault(c=>c.Focused);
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

        // Whole fields only: a page starts at a field name and ends after a value box.
        private bool Fits(int from,int to,bool more)
        {
            int room=limit-P(4)-(from>0 ? P(36) : 0)-(more || to<labels.Count-1 ? P(36) : 0);
            return labels[to].Frame.Right-labels[from].Label.Left+P(5)<=room;
        }

        private int LastShown()
        {
            if(Fits(first,labels.Count-1,false)) return labels.Count-1;
            int last=first;
            while(last<labels.Count-1 && Fits(first,last+1,false)) last++;
            return last;
        }

        private void ShowFields()
        {
            if(labels.Count==0) return;
            first=Math.Clamp(first,0,labels.Count-1);
            while(first>0 && Fits(first-1,labels.Count-1,false)) first--; // no empty room after the last field
            int last=LastShown(),left=first>0 ? P(36) : 0;
            int start=labels[first].Label.Left-P(4),width=labels[last].Frame.Right-start+P(1);
            back.Visible=first>0;
            forward.Visible=last<labels.Count-1;
            back.SetBounds(P(6),P(6),P(32),P(32));
            forward.SetBounds(limit-P(32),P(6),P(32),P(32));
            viewport.SetBounds(P(4)+left,0,Math.Max(1,width),P(44)-1);
            content.Left=-start;
        }

        private void Reveal(Control editor)
        {
            int index=labels.FindIndex(item=>item.Frame.Contains(editor.Bounds.Location));
            if(index<0) return;
            if(index<first) first=index;
            else while(index>LastShown()) first++;
            ShowFields();
        }

        internal bool Editing=>inputs.Values.Any(c=>c is TextBox && c.Focused);

        internal int Arrange(int width,SectionRow applied,bool hasChecks)
        {
            labels.Clear();
            var fields=Fields.Where(f=>inputs.ContainsKey(f.Field) && !applied.Unused(f.Field) &&
                (applied.Interrupted || f.Field<=Other)).ToArray();
            foreach(var (key,control) in inputs) control.Visible=fields.Any(f=>f.Field==key);
            int Measure(string text)=>TextRenderer.MeasureText(text,Font,Size.Empty,TextFormatFlags.NoPadding).Width;
            int applyWidth=Math.Max(P(136),Measure(apply.Text)+P(28));
            int resetWidth=Math.Max(P(88),Measure(reset.Text)+P(28));
            limit=width-applyWidth-resetWidth-P(20);
            int height=P(44);
            int shift=P(2); // the digits of the program font are drawn 2px above the middle of their line
            int FieldWidth(SectionField f,string unit)
            {
                if(f==Obstacle) return Measure("양쪽 ▾")+P(24);
                string value=source.ContainsKey(f) ? source.Text(f) : applied.Text(f);
                return Math.Max(Measure(value),Measure(f is SlopeLength or Tunnel ? "00000" : "0.00"))+P(16)+Measure(unit);
            }
            int minimum=fields.Sum(f=>Measure(f.Name)+FieldWidth(f.Field,f.Unit)+P(8))+P(12);
            int extra=Math.Clamp((limit-minimum)/fields.Length,0,P(20));
            int gap=P(6)+extra/3;
            int x=P(6);
            foreach(var (field,name,unit) in fields)
            {
                int caption=Measure(name)+P(2)+extra/4;
                var label=new Rectangle(x,0,caption,height);
                var frame=new Rectangle(x+caption,P(8),FieldWidth(field,unit)+extra-extra/3-extra/4,P(28));
                bool direct=source.ContainsKey(field);
                labels.Add((name,label,frame,unit,direct,field is SectionField.Width or Slope or Other or Bend,field!=Obstacle));
                var input=inputs[field];
                input.ForeColor=direct ? DesktopTheme.Text : DesktopTheme.Muted;
                if(input is TextBox text)
                {
                    text.PlaceholderText=applied.Text(field)=="" ? "0" : applied.Text(field);
                    if(!text.Focused && text.Text!=source.Text(field)) text.Text=source.Text(field);
                    text.SetBounds(frame.Left+P(4),(height-text.PreferredHeight)/2+shift,
                        frame.Width-P(10)-Measure(unit),text.PreferredHeight);
                }
                else
                {
                    input.Text=applied.Text(field)+" ▾";
                    input.Bounds=frame;
                }
                x=frame.Right+gap;
            }
            content.Size=new Size(x,height-1);
            ShowFields();
            if(inputs.Values.FirstOrDefault(c=>c.Focused) is { } focused) Reveal(focused);
            apply.Enabled=hasChecks;
            apply.SetBounds(limit+P(4),P(8),applyWidth,P(28));
            reset.SetBounds(width-resetWidth-P(8),P(8),resetWidth,P(28));
            content.Invalidate();
            return height;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using var accent=new SolidBrush(DesktopTheme.Accent);
            using var line=new Pen(DesktopTheme.Divider);
            e.Graphics.FillRectangle(accent,0,0,P(4),Height);
            e.Graphics.DrawLine(line,0,Height-1,Width,Height-1);
        }

        private void PaintFields(object? sender,PaintEventArgs e)
        {
            var g=e.Graphics;
            using var line=new Pen(DesktopTheme.Divider);
            int shift=P(2);
            Rectangle Lower(Rectangle box)=>new(box.X,box.Y+shift,box.Width,box.Height);
            foreach(var item in labels)
            {
                if(item.Rule) g.DrawLine(line,item.Label.Left-P(3),item.Frame.Top,item.Label.Left-P(3),item.Frame.Bottom);
                table.DrawText(g,item.Caption,Lower(item.Label),DesktopTheme.Muted,Font,TextFormatFlags.Left);
                // The obstacle button draws its own outline.
                if(item.Boxed) DesktopTheme.Round(g,item.Frame,P(6),Color.White,item.Direct ? DesktopTheme.Accent : DesktopTheme.InputBorder);
                table.DrawText(g,item.Unit,Lower(Rectangle.Inflate(item.Frame,-P(4),0)),DesktopTheme.Muted,Font,TextFormatFlags.Right);
            }
        }
    }
}
