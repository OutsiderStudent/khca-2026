namespace Khcm.Desktop;

internal sealed class SignalPhaseOverview : TableLayoutPanel
{
    internal SignalPhaseOverview(SignalPhaseTiming timing, PhaseMovementPlan movements)
    {
        Dock = DockStyle.Fill;
        MinimumSize = new Size(0, 91);
        ColumnCount = movements.General.Length;
        RowCount = 1;
        for (var index = 0; index < ColumnCount; index++)
        {
            var phase = index;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / ColumnCount));
            var card = new PhaseCard(timing, movements, phase);
            card.Click += (_, _) => timing.SelectPhase(phase);
            Controls.Add(card, index, 0);
        }
        timing.TimingChanged += (_, _) => Invalidate(true);
        timing.PhaseChanged += _ => Invalidate(true);
        movements.MovementsChanged += (_, _) => Invalidate(true);
    }

    private sealed class PhaseCard(SignalPhaseTiming timing, PhaseMovementPlan movements, int index) : RoundedButton
    {
        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            Dock = DockStyle.Fill;
            FlatStyle = FlatStyle.Flat;
            AccessibleName = $"{index + 1}현시 선택";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var used = timing.IsUsed(index);
            var selected = timing.SelectedIndex == index;
            var highContrast = SystemInformation.HighContrast;
            var fill = selected && !highContrast ? Color.FromArgb(227, 240, 249)
                : used ? SystemColors.Window : SystemColors.Control;
            var border = selected ? SystemColors.Highlight : highContrast ? SystemColors.WindowText : Color.Silver;
            RoundedChrome.Draw(e.Graphics, ClientRectangle, DeviceDpi, fill, border);
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
            void Caption(string text, int top, int height, Color color) =>
                TextRenderer.DrawText(e.Graphics, text, Font, new Rectangle(3, top, Width - 6, height), color, flags);
            Caption($"{index + 1}현시", 3, 15, ForeColor);
            if (used)
            {
                movements.DrawPhasePreview(e.Graphics, index, new PointF(Width / 2f, 39), 14);
                Caption($"녹 {timing.PreviewTime(index, 0)} · 황 {timing.PreviewTime(index, 1)}", 56, 14, highContrast ? ForeColor : Color.DarkGreen);
                Caption($"적 {timing.PreviewTime(index, 2)} · 최 {timing.PreviewTime(index, 3)}", 70, 14, ForeColor);
            }
            else Caption("미사용", 25, 38, SystemColors.GrayText);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4));
        }
    }
}
