using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal sealed partial class SectionTableView
{
    private sealed class RowButton : RoundedButton
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if(Text.Length!=0) return;
            var g=e.Graphics;
            var saved=g.Save();
            g.TranslateTransform(Width/2f,Height/2f);
            g.ScaleTransform(DeviceDpi/96f,DeviceDpi/96f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using var pen=new Pen(SystemInformation.HighContrast ? SystemColors.ControlText : DesktopTheme.Text,1.5f);
            switch(AccessibleName)
            {
                case "구간 추가": g.DrawLine(pen,-6,0,6,0); g.DrawLine(pen,0,-6,0,6); break;
                case "구간 복사": g.DrawRectangle(pen,-3,-3,9,10); g.DrawLines(pen,new Point[]{new(-6,3),new(-6,-6),new(3,-6),new(3,-4)}); break;
                case "구간 삭제": g.DrawLine(pen,-6,0,6,0); break;
                case "선택 해제": g.DrawLine(pen,-5,-5,5,5); g.DrawLine(pen,-5,5,5,-5); break;
            }
            g.Restore(saved);
        }
    }

    private sealed class ExcelButton(bool importing) : RoundedButton
    {
        private int Px(int value) => DesktopTheme.Px(this,value);
        private int TextWidth => TextRenderer.MeasureText(Text,DesktopTheme.Bold(this),Size.Empty,
            TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;


        protected override void OnPaint(PaintEventArgs e)
        {
            if(SystemInformation.HighContrast && Text.Length>0) { base.OnPaint(e); return; }
            var g=e.Graphics;
            g.Clear(DesktopTheme.Surface);
            var fill=!Enabled ? Color.FromArgb(139,161,150) : Pressed ? Color.FromArgb(15,80,44) :
                Hovered ? Color.FromArgb(22,105,58) : Color.FromArgb(29,122,70);
            if(SystemInformation.HighContrast) fill=SystemColors.Highlight;
            var box=new Rectangle(0,0,Width-1,Height-1);
            DesktopTheme.Round(g,box,Height/2,fill,fill);
            if(Focused && ShowFocusCues)
                DesktopTheme.Round(g,Rectangle.Inflate(box,-Px(3),-Px(3)),Height/2,Color.Transparent,Color.White);
            int x=Text.Length==0 ? (Width-Px(16))/2 : (Width-TextWidth-Px(24))/2;
            TextRenderer.DrawText(g,Text,DesktopTheme.Bold(this),new Rectangle(x+Px(24),0,TextWidth,Height),
                Color.White,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter);
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(x,(Height-Px(16))/2f);
            g.ScaleTransform(DeviceDpi/96f,DeviceDpi/96f);
            using var pen=new Pen(SystemInformation.HighContrast ? SystemColors.HighlightText : Color.White,1.3f) { LineJoin=LineJoin.Round };
            g.DrawLines(pen,new PointF[] { new(8,14),new(2.5f,14),new(2.5f,2),new(13.5f,2),new(13.5f,7) });
            g.DrawLine(pen,2.5f,6,13.5f,6);
            g.DrawLine(pen,2.5f,10,8,10);
            g.DrawLine(pen,6.5f,2,6.5f,14);
            g.DrawLine(pen,12,8,12,15);
            float tip=importing ? 8 : 15, tail=importing ? 11 : 12;
            g.DrawLines(pen,new PointF[] { new(9,tail),new(12,tip),new(15,tail) });
            g.Restore(state);
        }
    }
}
