using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// A plan of a road with the values of the table on it. A white box is typed in place and goes to the table.
internal abstract class RoadDrawing : Control, IThemeParts
{
    internal const int MinimumWidth = 900;
    // Row -1 is a label that cannot be edited.
    protected sealed record Box(RectangleF Bounds, int Row, string Key, string Text, bool Own, Color Ink);

    protected static Color Ground => Theme.Tone(Color.FromArgb(0xF0, 0xF6, 0xF8));
    protected static Color LeavingInk => Theme.Tone(Color.FromArgb(0x1F, 0x5F, 0xA8));
    protected static Color JoiningInk => Theme.Tone(Color.FromArgb(0xA4, 0x48, 0x0F));
    protected static readonly Color Road = Color.FromArgb(0x25, 0x37, 0x44),
        Leaving = Color.FromArgb(0x8E, 0xC5, 0xFF), Joining = Color.FromArgb(0xFF, 0xB2, 0x7D);

    protected readonly FacilityTableView View;
    protected readonly List<Box> Boxes = [];
    // Areas that select a row or open a menu.
    protected readonly List<(RectangleF Bounds, Action Clicked)> Areas = [];
    private readonly TextBox editor = new() { BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Center, Visible = false };
    private Box? editing;
    // The drawing as it was last painted. Coming back to the tool shows it again without drawing the roads.
    // It is kept in a memory device context: GDI text on a Bitmap loses its smooth edges in Windows.
    private BufferedGraphics? picture;
    private Size drawn;
    private readonly BufferedGraphicsContext pictures = new();
    private bool closing;

    // A lower form for a page without much height.
    internal bool Low { get; set; }
    internal abstract int HeightFor(bool low);
    internal int LogicalHeight => HeightFor(Low);
    private float Scaling => DeviceDpi / 96f;
    protected float LogicalWidth => Width / Scaling;

    protected RoadDrawing(FacilityTableView view)
    {
        View = view;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Ground;
        TabStop = false;
        Controls.Add(editor);
        view.Shown += Rebuild;
        SizeChanged += (_, _) => Rebuild();
        editor.Leave += (_, _) => Close(true);
        editor.KeyDown += (_, e) =>
        {
            if (e.KeyCode is not (Keys.Enter or Keys.Escape)) return;
            e.SuppressKeyPress = true;
            Close(e.KeyCode == Keys.Enter);
        };
    }

    protected abstract void Arrange();
    protected abstract void DrawRoads(Graphics g);
    protected virtual void DrawText(Graphics g) { }

    private void Rebuild()
    {
        if (IsDisposed || Width <= 0) return;
        if (editing is not null) Close(false);
        Boxes.Clear();
        Areas.Clear();
        Arrange();
        Redraw();
    }

    void IThemeParts.ThemeChanged() => Rebuild();

    private void Redraw()
    {
        picture?.Dispose();
        picture = null;
        Invalidate();
    }

    // The value that the line uses, and whether it was typed on the line itself.
    protected void AddValue(RectangleF bounds, int row, string key, string unit = "", string missing = "", Color? ink = null)
    {
        var line = View.Lines[row];
        if (line.Unused.Contains(key)) return;
        var own = View.RowAt(row).Has(key);
        var text = View.Table.Column(key).Display(line.T(key));
        Boxes.Add(new(bounds, row, key, text.Length == 0 ? missing : text + unit, own || text.Length == 0, text.Length == 0 ? DesktopTheme.Muted : ink ?? DesktopTheme.Text));
    }

    protected void AddLabel(RectangleF bounds, string text, bool derived = false) =>
        Boxes.Add(new(bounds, -1, derived ? "derived" : "", text, false, DesktopTheme.Muted));

    protected Rectangle Device(RectangleF box) => Rectangle.Round(new RectangleF(box.X * Scaling, box.Y * Scaling, box.Width * Scaling, box.Height * Scaling));

    protected void Write(Graphics g, string text, RectangleF box, Color ink, TextFormatFlags align = TextFormatFlags.Left, bool bold = false) =>
        TablePaint.DrawText(g, text, Device(box), ink, bold ? DesktopTheme.Bold(this) : Font, align);

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width <= 0 || Height <= 0) return;
        if (picture is null || drawn != Size)
        {
            picture?.Dispose();
            pictures.MaximumBuffer = new Size(Width + 1, Height + 1);
            picture = pictures.Allocate(e.Graphics, new Rectangle(Point.Empty, Size));
            drawn = Size;
            Render(picture.Graphics);
        }
        picture.Render(e.Graphics);
        DrawOver(e.Graphics);
    }

    // What moves with the pointer, over the picture.
    protected virtual void DrawOver(Graphics g) { }
    protected PointF Logical(Point point) => new(point.X / Scaling, point.Y / Scaling);
    protected bool OnValue(Point point) => Boxes.Any(box => box.Row >= 0 && Device(box.Bounds).Contains(point));

    private void Render(Graphics g)
    {
        g.Clear(Ground);
        var saved = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(Scaling, Scaling);
        DrawRoads(g);
        g.Restore(saved);
        DrawText(g);
        using var italic = new Font(Font, FontStyle.Italic);
        foreach (var box in Boxes)
        {
            var bounds = Device(box.Bounds);
            var editable = box.Row >= 0;
            var missing = editable && box != editing && View.Lines[box.Row].Needed.Contains(box.Key);
            var fill = missing ? TablePaint.MissingFill : editable && box.Own ? DesktopTheme.Surface : Theme.Tone(Color.FromArgb(0xE9, 0xEB, 0xEF));
            DesktopTheme.Round(g, bounds, (int)(8 * Scaling), fill, missing ? TablePaint.MissingEdge : editable ? DesktopTheme.InputBorder : DesktopTheme.Border);
            TablePaint.DrawText(g, box.Text, Rectangle.Inflate(bounds, -(int)(6 * Scaling), 0), box.Own && editable ? box.Ink : DesktopTheme.Muted,
                editable && !box.Own || box.Key == "derived" ? italic : Font, TextFormatFlags.HorizontalCenter);
        }
    }

    protected static void Dashes(Graphics g, float x1, float y1, float x2, float y2)
    {
        using var pen = new Pen(Color.White, 1.5f) { DashPattern = [8, 6.7f] };
        g.DrawLine(pen, x1, y1, x2, y2);
    }

    // A line along the points with an open arrow at its end.
    protected static void Flow(Graphics g, PointF[] points, Color color, float width)
    {
        using var pen = new Pen(color, width) { LineJoin = LineJoin.Round };
        g.DrawLines(pen, points);
        PointF tip = points[^1], from = points[^2];
        var angle = Math.Atan2(tip.Y - from.Y, tip.X - from.X);
        PointF Wing(double turn) => new((float)(tip.X - 11 * Math.Cos(angle + turn)), (float)(tip.Y - 11 * Math.Sin(angle + turn)));
        g.DrawLines(pen, [Wing(.6), tip, Wing(-.6)]);
    }

    protected static PointF[] Curve(PointF a, PointF b, PointF c, PointF d, float until = 1) => Enumerable.Range(0, 25).Select(i =>
    {
        float t = until * i / 24, s = 1 - t;
        return new PointF(s * s * s * a.X + 3 * s * s * t * b.X + 3 * s * t * t * c.X + t * t * t * d.X,
            s * s * s * a.Y + 3 * s * s * t * b.Y + 3 * s * t * t * c.Y + t * t * t * d.Y);
    }).ToArray();

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = Boxes.Any(box => box.Row >= 0 && Device(box.Bounds).Contains(e.Location)) ? Cursors.IBeam
            : Areas.Any(area => Device(area.Bounds).Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (editing is not null) Close(true);
        if (Boxes.FirstOrDefault(box => box.Row >= 0 && Device(box.Bounds).Contains(e.Location)) is { } hit) { Edit(hit.Row, hit.Key); return; }
        foreach (var (bounds, clicked) in Areas)
            if (Device(bounds).Contains(e.Location)) { clicked(); return; }
    }

    // Selecting the row draws the boxes again, so the box is found by its value.
    private void Edit(int row, string key)
    {
        if (View.CurrentRow != row) View.Select(row);
        if (Boxes.FirstOrDefault(box => box.Row == row && box.Key == key) is not { } box) return;
        editing = box;
        var bounds = Device(box.Bounds);
        editor.Text = View.RowAt(row).Text(key);
        editor.PlaceholderText = View.Lines[row].T(key);
        editor.SetBounds(bounds.X + (int)(8 * Scaling), bounds.Y + (bounds.Height - editor.PreferredHeight) / 2 + CenteredText.EditShift(this), bounds.Width - (int)(16 * Scaling), editor.PreferredHeight);
        editor.AccessibleName = View.Table.Column(key).Label;
        editor.Visible = true;
        Redraw();
        editor.Focus();
        editor.SelectAll();
    }

    private void Close(bool keep)
    {
        if (closing || editing is not { } box) return;
        closing = true;
        try
        {
            editing = null;
            var text = editor.Text;
            var focused = editor.Focused;
            editor.Visible = false;
            Redraw();
            if (keep) View.Type(box.Row, box.Key, text);
            if (focused) View.Focus();
        }
        finally { closing = false; }
    }

    // Tab goes through the boxes in the order they are listed, then back to the table.
    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (editing is not { } box || (keyData & Keys.KeyCode) != Keys.Tab || (keyData & (Keys.Control | Keys.Alt)) != 0) return base.ProcessDialogKey(keyData);
        var fields = Boxes.Where(item => item.Row >= 0).Select(item => (item.Row, item.Key)).ToList();
        var next = fields.IndexOf((box.Row, box.Key)) + (keyData.HasFlag(Keys.Shift) ? -1 : 1);
        Close(true);
        if (next >= 0 && next < fields.Count) Edit(fields[next].Row, fields[next].Key);
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            View.Shown -= Rebuild;
            picture?.Dispose();
            pictures.Dispose();
        }
        base.Dispose(disposing);
    }
}
