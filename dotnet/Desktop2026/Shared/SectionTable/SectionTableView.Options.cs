using Khcm.Edition2026;
using static Khcm.Edition2026.SectionField;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private readonly Dictionary<SectionRow,TableDetailStrip> strips=[];
    private bool placing, pinQueued;
    private DetailField[] StripFields=>Details.Where(item=>schema.Accepts(item.Field)).Select(item=>new DetailField(item.Field.ToString(),item.Name,item.Unit,
        item.Field is SlopeLength or Tunnel ? "00000" : "0.00",SectionRow.Choices(item.Field),item.Field is SectionField.Width or Slope or Other or Bend or OpenLanes)).ToArray();
    private static readonly (SectionField Field,string Name,string Unit)[] Details=[
        (Light,"소형","%"),(Heavy,"대형","%"),(SectionField.Width,"차로폭","m"),(Clearance,"측방여유","m"),
        (Obstacle,"장애물",""),(Slope,"종단경사","%"),(SlopeLength,"경사 길이","m"),(Tunnel,"터널","m"),
        (Other,"보정계수",""),(Bend,"굴곡도","°/km"),(Hill,"경사도","m/km"),(Access,"유출입","개"),(Maximum,"관측속도","km/h"),
        (OpenLanes,"공사 개방차로",""),(WorkLength,"공사 연장","km")];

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
            var strip=new TableDetailStrip(new DetailLine(this,row),StripFields,"구간");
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
                    height+=strip.Arrange(StripWidth,checkedRows.Any(r=>r.Count>0 && r!=rows[i]));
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

    private sealed class DetailLine(SectionTableView table,SectionRow row) : IDetailLine
    {
        private static SectionField Field(string key)=>Enum.Parse<SectionField>(key);
        private SectionRow Resolved=>table.analyses[table.rows.IndexOf(row)].Applied;
        public string Own(string key)=>row.Text(Field(key));
        public string Applied(string key)=>Resolved.Text(Field(key)) is { Length:>0 } text ? text : Field(key)==OpenLanes ? "없음" : "0";
        public bool Uses(string key)=>!Resolved.Unused(Field(key)) && (Resolved.Interrupted || Field(key) is <=Other or >Maximum);
        public void Commit(string key,Control editor,string text)=>table.CommitOption(row,Field(key),editor,text);
        public void ApplyToChecked()=>table.ApplyOptions(row);
        public void Leave()=>table.grid.Focus();

        public void Reset()
        {
            int i=table.rows.IndexOf(row);
            if(i<0) return;
            foreach(var item in Details)
                if(table.schema.Accepts(item.Field)) row.Remove(item.Field);
            table.UpdateRows([i]);
        }
    }
}
