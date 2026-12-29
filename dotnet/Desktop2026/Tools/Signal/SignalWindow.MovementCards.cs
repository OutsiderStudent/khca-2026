namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private static RoundedGroupBox BuildMovementCard(Control table, ToggleSwitch left, ToggleSwitch right,
        Control? details = null, Control? tools = null, Control? notice = null)
    {
        var card = PhaseSection(DockStyle.Fill);
        card.AccessibleName = "이동 설정";
        card.Padding = new Padding(16, 4, 16, DesktopTheme.CardPadding);
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty,
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var scrollableMatrix = table.Dock == DockStyle.Top;
        var matrixRow = new RowStyle(scrollableMatrix ? SizeType.Absolute : SizeType.Percent, scrollableMatrix ? table.Height : 100);
        content.RowStyles.Add(matrixRow);
        if (scrollableMatrix)
            table.SizeChanged += (_, _) =>
            {
                if (matrixRow.Height != table.Height) matrixRow.Height = table.Height;
            };
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var title = new Label { Text = "이동 설정", AutoSize = true, Margin = new Padding(0, 4, 8, 0) };
        DesktopTheme.StyleTitle(title, 11);
        title.Padding = Padding.Empty;
        var toggles = new FlowLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false,
            Anchor = AnchorStyles.Right, Margin = Padding.Empty,
        };
        left.Anchor = right.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        left.Margin = Padding.Empty;
        right.Margin = new Padding(DesktopTheme.Space8, 0, 0, 0);
        toggles.Controls.AddRange([left, right]);
        var header = new TableLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top,
            ColumnCount = 2, RowCount = 3, Margin = Padding.Empty,
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.Controls.Add(title, 0, 0);
        header.Controls.Add(toggles, 1, 0);
        var hint = new Label
        {
            Text = "이동 칸을 선택하세요.", AutoSize = true, Margin = new Padding(0, 4, 0, 4),
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.WindowText,
        };
        Control guidance = hint;
        if (notice is not null)
        {
            var messages = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            hint.Dock = DockStyle.Top;
            messages.Controls.AddRange([notice, hint]);
            notice.VisibleChanged += (_, _) => hint.Visible = !notice.Visible;
            guidance = messages;
        }
        header.Controls.Add(guidance, 0, 2);
        header.SetColumnSpan(guidance, 2);
        header.SizeChanged += (_, _) =>
        {
            var sameLine = header.ClientSize.Width >= title.PreferredWidth + title.Margin.Horizontal + toggles.PreferredSize.Width;
            var position = sameLine ? new TableLayoutPanelCellPosition(1, 0) : new TableLayoutPanelCellPosition(0, 1);
            if (header.GetPositionFromControl(toggles) == position) return;
            header.SuspendLayout();
            header.SetCellPosition(toggles, position);
            header.SetColumnSpan(toggles, sameLine ? 1 : 2);
            header.ResumeLayout();
        };

        var legend = new FlowLayoutPanel
        {
            AccessibleName = "이동 설정 범례", AutoSize = true, Dock = DockStyle.Top, WrapContents = true,
            Margin = new Padding(0, 0, 0, 4),
        };
        legend.Controls.AddRange([
            Chip("정지", DesktopTheme.DisabledFill, DesktopTheme.Muted),
            Chip("통행", Color.FromArgb(0x13, 0x72, 0x56), Color.White),
            Chip("비보호 좌회전·우회전", Theme.Tone(Color.FromArgb(0xFF, 0xF1, 0xD6)), Theme.Tone(Color.FromArgb(0x9A, 0x5B, 0x00))),
            Chip("보호·비보호 겸용 좌회전", Theme.Tone(Color.FromArgb(0xDF, 0xF3, 0xF4)), Theme.Tone(Color.FromArgb(0x0B, 0x62, 0x6A))),
            RightProhibitionLegend(),
        ]);
        foreach (Control chip in legend.Controls) chip.Margin = new Padding(0, 4, 4, 4);
        content.Controls.Add(header, 0, 0);
        content.Controls.Add(legend, 0, 1);
        if (!scrollableMatrix && table is TableLayoutPanel matrix)
        {
            void LimitRows()
            {
                var fixedRows = matrix.RowStyles.Cast<RowStyle>().Where(row => row.SizeType == SizeType.Absolute);
                var limit = (int)fixedRows.Sum(row => row.Height) +
                    Math.Max(1, matrix.RowCount - fixedRows.Count()) * DesktopTheme.Px(table, 64);
                if (matrix.MaximumSize.Height != limit) matrix.MaximumSize = new Size(0, limit);
            }
            matrix.Layout += (_, _) => LimitRows();
            matrix.DpiChangedAfterParent += (_, _) => LimitRows();
        }
        content.Controls.Add(table, 0, 2);
        if (details is not null && tools is not null)
        {
            var footer = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            footer.Controls.AddRange([details, tools]);
            content.Controls.Add(footer, 0, 3);
        }
        card.Controls.Add(content);
        return card;

        static Label Chip(string label, Color fill, Color ink) => new()
        {
            Text = label, AutoSize = true, BackColor = fill, ForeColor = ink, Padding = new Padding(8, 4, 8, 4),
        };
    }

    private static TableLayoutPanel PairMovementCard(RoundedGroupBox card, SignalPlanSketch plan)
    {
        var editor = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty,
        };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
        editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        plan.Dock = DockStyle.Fill;
        plan.Margin = Padding.Empty;
        var planCard = PhaseSection(DockStyle.Fill);
        planCard.Padding = new Padding(DesktopTheme.CardPadding);
        planCard.Margin = new Padding(DesktopTheme.Space8, 0, 0, 0);
        planCard.Controls.Add(plan);
        editor.Controls.Add(card, 0, 0);
        editor.Controls.Add(planCard, 1, 0);
        var switches = DesktopTheme.Descendants(card).OfType<ToggleSwitch>().ToArray();
        foreach (var toggle in switches) toggle.SizeChanged += (_, _) => Fit();
        editor.ClientSizeChanged += (_, _) => Fit();
        Fit();
        return editor;

        void Fit()
        {
            var width = editor.ClientSize.Width;
            var planWidth = Math.Min(DesktopTheme.Px(editor, 424), Math.Max(width * .32f,
                width - DesktopTheme.Px(editor, 528)));
            // Reserve the switch row before allocating the sketch column.
            var reserved = switches.Sum(toggle => toggle.PreferredSize.Width + toggle.Margin.Horizontal)
                + card.Padding.Horizontal + card.Margin.Horizontal + DesktopTheme.Px(editor, 16);
            planWidth = Math.Min(planWidth, Math.Max(0, width - reserved));
            if (editor.ColumnStyles[1].Width != planWidth) editor.ColumnStyles[1].Width = planWidth;
        }
    }

    private static void StyleMovementMatrix(TableLayoutPanel table)
    {
        table.AccessibleName = "진입 → 진출 이동 허용";
        table.BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window;
        table.CellPaint += (_, e) =>
        {
            if (e.Row != 0 && e.Column != 0) return;
            using var divider = new SolidBrush(DesktopTheme.CustomColors ? DesktopTheme.Divider : SystemColors.WindowText);
            if (e.Row == 0) e.Graphics.FillRectangle(divider, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Width, 1);
            if (e.Column == 0) e.Graphics.FillRectangle(divider, e.CellBounds.Right - 1, e.CellBounds.Top, 1, e.CellBounds.Height);
        };
    }

    private static Label MovementHeading(string text, bool row = false, bool column = false) => new()
    {
        Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
        ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.WindowText,
        BackColor = DesktopTheme.CustomColors ? DesktopTheme.HeaderFill : SystemColors.Control,
        Margin = new Padding(0, 0, row ? 1 : 0, column ? 1 : 0),
    };

    private static Label MovementDiagonal() => new()
    {
        Text = "—", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(4),
        BackColor = DesktopTheme.CustomColors ? DesktopTheme.Background : SystemColors.Control,
        ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.GrayText,
        TabStop = false,
    };
}
