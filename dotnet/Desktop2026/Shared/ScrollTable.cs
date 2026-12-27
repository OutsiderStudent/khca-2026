namespace Khcm.Desktop;

// A scrolling table fills its last row up to the display area. The native area keeps the tallest extent it ever had,
// so one narrow first layout leaves empty space under the content for good. Lay out against the visible height instead.
internal sealed class ScrollTable : TableLayoutPanel
{
    public override Rectangle DisplayRectangle
    {
        get
        {
            var area = base.DisplayRectangle;
            return new Rectangle(area.X, area.Y, area.Width, Math.Max(0, ClientSize.Height - Padding.Vertical));
        }
    }
}
