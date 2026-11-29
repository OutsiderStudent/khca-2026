using System.Drawing.Drawing2D;
using System.Globalization;

namespace Khcm.Desktop;

internal sealed class FacilityPreview : UserControl
{
    private readonly Label title = new() { Dock = DockStyle.Top, Height = 29, AutoEllipsis = true };
    private readonly Label detail = new() { Dock = DockStyle.Fill, AutoEllipsis = true };
    private readonly FlowLayoutPanel links = new() { Dock = DockStyle.Bottom, Height = 46, WrapContents = true };
    private readonly FlowLayoutPanel inputs = new() { Dock = DockStyle.Bottom, AutoSize = true, WrapContents = true };
    private readonly Diagram diagram;
    private readonly Font? koreanFont;
    private readonly Font headingFont;
    private string? focusedField;
    private TextBox? focusedEditor;
    internal string? FocusedField => focusedField;

    internal FacilityPreview(Action<LegacyFacilityDiagram> draw)
    {
        Dock = DockStyle.Top;
        Height = 264;
        BackColor = SystemColors.Window;
        Padding = new Padding(10, 6, 10, 6);
        if (Program.UiFontFamily is { } family && Font.Name != family.Name)
        {
            koreanFont = new Font(family, Font.Size);
            Font = koreanFont;
        }
        headingFont = new Font(Font, FontStyle.Bold);
        title.Font = headingFont;
        diagram = new Diagram(draw, () => focusedField, () => focusedEditor?.Text) { Dock = DockStyle.Fill };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detail.AutoEllipsis = false;
        detail.AutoSize = true;
        detail.MaximumSize = new Size(420, 0);
        foreach (var control in new Control[] { title, links, diagram, inputs, detail })
        {
            control.Dock = DockStyle.Fill;
            layout.Controls.Add(control);
        }
        Controls.Add(layout);
    }

    internal static Control Arrange(FacilityPreview preview, TabControl tabs, string caption)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(14, 4, 14, 12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 53));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        preview.Dock = DockStyle.Fill;
        preview.Margin = new Padding(0, 0, 12, 6);
        layout.Controls.Add(preview, 0, 0);
        layout.Controls.Add(tabs, 1, 0);
        void ArrangePanels()
        {
            var wide = layout.ClientSize.Width >= DesktopTheme.Px(layout, 800);
            var drawing = preview.Visible;
            layout.SuspendLayout();
            layout.ColumnStyles[0].Width = wide ? drawing ? 47 : 0 : 100;
            layout.ColumnStyles[1].Width = wide ? drawing ? 53 : 100 : 0;
            layout.RowStyles[0].SizeType = wide ? SizeType.Percent : SizeType.Absolute;
            layout.RowStyles[0].Height = wide ? 100 : drawing ? DesktopTheme.Px(layout, 260) : 0;
            layout.RowStyles[1].SizeType = wide ? SizeType.Absolute : SizeType.Percent;
            layout.RowStyles[1].Height = wide ? 0 : 100;
            layout.SetCellPosition(tabs, wide ? new TableLayoutPanelCellPosition(1, 0) : new TableLayoutPanelCellPosition(0, 1));
            layout.ResumeLayout();
        }
        layout.SizeChanged += (_, _) => ArrangePanels();
        preview.VisibleChanged += (_, _) => ArrangePanels();
        var heading = new Label { Text = caption, Dock = DockStyle.Top, Height = 42, Padding = new Padding(15, 10, 0, 0) };
        DesktopTheme.StyleTitle(heading);
        return new Panel { Dock = DockStyle.Fill, Controls = { layout, heading } };
    }

    internal NumberInput AddInput(string key, string caption, Action<string> write)
    {
        var input = new NumberInput(caption, write);
        input.Editor.Enter += (_, _) => { focusedField = key; focusedEditor = input.Editor; diagram.Invalidate(); };
        input.Editor.Leave += (_, _) => { focusedField = null; focusedEditor = null; diagram.Invalidate(); };
        inputs.Controls.Add(input.Group);
        return input;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        headingFont.Dispose();
        koreanFont?.Dispose();
    }

    internal sealed class NumberInput
    {
        private readonly Label label;
        private bool syncing;
        internal TextBox Editor { get; }
        internal FlowLayoutPanel Group { get; }

        internal NumberInput(string caption, Action<string> write)
        {
            label = new Label { Text = caption, AutoSize = true, Margin = new Padding(0, 5, 4, 0) };
            Editor = new TextBox { Width = 62, AccessibleName = caption };
            Group = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(1, 0, 6, 0) };
            Group.Controls.AddRange([label, Editor]);
            Editor.TextChanged += (_, _) =>
            {
                if (!syncing) write(Editor.Text);
            };
        }

        internal void Sync(object? value, bool visible = true, string? caption = null)
        {
            Group.Visible = visible;
            if (caption is not null) label.Text = Editor.AccessibleName = caption;
            var text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";
            if (Editor.Text == text) return;
            syncing = true;
            try { Editor.Text = text; }
            finally { syncing = false; }
        }
    }

    internal LinkLabel AddLink(string caption, Action action)
    {
        var link = new LinkLabel { Text = caption, AutoSize = true, Margin = new Padding(0, 2, 12, 2) };
        link.LinkClicked += (_, _) => action();
        links.Controls.Add(link);
        return link;
    }

    internal void UpdatePreview(string caption, string explanation)
    {
        title.Text = caption;
        detail.Text = explanation;
        diagram.AccessibleName = $"{caption}. {explanation}";
        diagram.Invalidate();
    }

    internal static double? Number(object? value) =>
        double.TryParse(Convert.ToString(value, CultureInfo.CurrentCulture), NumberStyles.Float | NumberStyles.AllowThousands,
            CultureInfo.CurrentCulture, out var number) && double.IsFinite(number) && number >= 0 ? number : null;

    internal static string Display(double? value, string unit) =>
        value is double number ? $"{number:0.##}{unit}" : "미입력";

    private sealed class Diagram(Action<LegacyFacilityDiagram> draw, Func<string?> field, Func<string?> value) : Control
    {
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(LegacyFacilityDiagram.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var width = LegacyFacilityDiagram.Width;
            var height = LegacyFacilityDiagram.Height;
            var scale = Math.Min((float)ClientSize.Width / width, (float)ClientSize.Height / height);
            if (scale <= 0) return;
            var saved = g.Save();
            g.TranslateTransform((Width - scale * width) / 2, (Height - scale * height) / 2);
            g.ScaleTransform(scale, scale);
            draw(new LegacyFacilityDiagram(g, Font.FontFamily, field(), value()));
            g.Restore(saved);
        }
    }

    internal static void Arrow(Graphics g, Color color, float x, float y, float endX, float endY)
    {
        using var pen = new Pen(color, 2.5f) { EndCap = LineCap.ArrowAnchor };
        g.DrawLine(pen, x, y, endX, endY);
    }

}
