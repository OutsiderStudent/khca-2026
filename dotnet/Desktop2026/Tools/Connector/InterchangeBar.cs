using Khcm.Edition2026;

namespace Khcm.Desktop;

// The interchanges of the document, and the region and the mainline speed of the one that is shown.
internal sealed class InterchangeBar : Panel
{
    private sealed class Pill : RoundedButton
    {
        internal bool Chosen { get; init; }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!Chosen || SystemInformation.HighContrast) { base.OnPaint(e); return; }
            e.Graphics.Clear(DesktopTheme.Surface);
            DesktopTheme.Round(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), Height / 2, DesktopTheme.Accent, DesktopTheme.Accent);
            TablePaint.DrawText(e.Graphics, Text, ClientRectangle, Color.White, DesktopTheme.Bold(this), TextFormatFlags.HorizontalCenter);
            if (Focused && ShowFocusCues) DesktopTheme.Round(e.Graphics, Rectangle.Inflate(new Rectangle(0, 0, Width - 1, Height - 1), -3, -3), Height / 2, Color.Transparent, Color.White);
        }
    }

    private readonly List<Pill> tabs = [];
    private readonly RoundedButton add = new() { Text = "IC 추가", AccessibleName = "IC 추가" };
    private readonly RoundedButton region = new() { AccessibleName = "지역" };
    private readonly TextBox speed = new() { BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Right, AccessibleName = "본선 속도 (km/h)" };
    private readonly TextBox rename = new() { BorderStyle = BorderStyle.None, Visible = false, MaxLength = 100, AccessibleName = "IC(JC) 이름" };
    private readonly string[] regions;
    private string[] names = [];
    private int current;
    private Rectangle regionLabel, speedLabel, speedFrame, unitLabel, renameFrame;
    private int rule;
    private bool renaming;

    internal event Action<int>? Selected;
    internal event Action<int>? RemoveRequested;
    internal event Action? AddRequested;
    internal event Action<int, string>? Renamed;
    internal event Action<string>? RegionChosen;
    internal event Action<string>? SpeedTyped;

    internal InterchangeBar(string[] regions)
    {
        this.regions = regions;
        DoubleBuffered = true;
        BackColor = DesktopTheme.Surface;
        Controls.AddRange([add, region, speed, rename]);
        add.Click += (_, _) => AddRequested?.Invoke();
        region.Click += (_, _) => ChooseRegion();
        speed.Leave += (_, _) => SpeedTyped?.Invoke(speed.Text);
        speed.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; SpeedTyped?.Invoke(speed.Text); } };
        rename.Leave += (_, _) => EndRename(true);
        rename.KeyDown += (_, e) =>
        {
            if (e.KeyCode is not (Keys.Enter or Keys.Escape)) return;
            e.SuppressKeyPress = true;
            EndRename(e.KeyCode == Keys.Enter);
        };
    }

    private int P(int value) => DesktopTheme.Px(this, value);
    private int Measure(string text, bool bold = false) => TextRenderer.MeasureText(text, bold ? DesktopTheme.Bold(this) : Font, Size.Empty, TextFormatFlags.NoPadding).Width;

    internal void Present(string[] names, int current, string regionName, string speedText)
    {
        if (!speed.Focused || speed.Text.Length == 0) speed.Text = speedText;
        region.Text = (regionName.Length == 0 ? "고르기" : regionName) + " ▾";
        if (!this.names.SequenceEqual(names) || this.current != current)
        {
            this.names = names;
            this.current = current;
            foreach (var old in tabs) old.Dispose();
            tabs.Clear();
            for (var i = 0; i < names.Length; i++)
            {
                var index = i;
                var tab = new Pill { Text = names[i] + (i == current ? " ▾" : ""), Chosen = i == current, AccessibleName = names[i], TabIndex = i };
                tab.Click += (_, _) => { if (index == this.current) OpenMenu(tab); else Selected?.Invoke(index); };
                tabs.Add(tab);
                Controls.Add(tab);
            }
        }
        Refit();
    }

    // The name and removal of the interchange that is shown.
    private void OpenMenu(Control tab)
    {
        var menu = MenuRenderer.Context();
        menu.Items.Add(new ToolStripMenuItem("이름 바꾸기", null, (_, _) => StartRename()));
        var remove = new ToolStripMenuItem($"{names[current]} 삭제", null, (_, _) => RemoveRequested?.Invoke(current)) { Enabled = names.Length > 1 };
        menu.Items.Add(remove);
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(tab, 0, tab.Height);
    }

    internal void StartRename()
    {
        rename.Text = names[current];
        renaming = true;
        Refit();
        rename.Visible = true;
        rename.Focus();
        rename.SelectAll();
    }

    private void EndRename(bool keep)
    {
        if (!renaming) return;
        renaming = rename.Visible = false;
        Refit();
        if (keep && rename.Text.Trim() is { Length: > 0 } text && text != names[current]) Renamed?.Invoke(current, text);
    }

    private void Refit()
    {
        (Parent as TableCommandBar)?.Fit();
        Arrange();
        Invalidate();
    }

    private void ChooseRegion()
    {
        var menu = MenuRenderer.Context();
        foreach (var name in regions) menu.Items.Add(new ToolStripMenuItem(name, null, (_, _) => RegionChosen?.Invoke(name)) { Checked = region.Text.StartsWith(name, StringComparison.Ordinal) });
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(region, 0, region.Height);
    }

    private int TabWidth(Pill tab) => Math.Max(P(renaming && tab.Chosen ? 160 : 56), Measure(tab.Text, bold: true) + P(28));
    private int FieldsWidth => P(17) + Measure("지역") + P(8 + 72 + 16) + Measure("본선 속도") + P(8 + 64 + 8) + Measure("km/h") + P(17);

    public override Size GetPreferredSize(Size proposed) =>
        new(Math.Min(proposed.Width, tabs.Sum(TabWidth) + P(8 * tabs.Count) + Measure(add.Text) + P(28) + FieldsWidth), P(32));

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Arrange();
        Invalidate();
    }

    private void Arrange()
    {
        // Tabs that do not fit are left out from the far end, never the one that is shown.
        var room = Width - Measure(add.Text) - P(28) - FieldsWidth;
        var first = 0;
        while (first < current && tabs.Skip(first).Take(current - first + 1).Sum(tab => TabWidth(tab) + P(8)) > room) first++;
        var x = 0;
        for (var i = 0; i < tabs.Count; i++)
        {
            var width = TabWidth(tabs[i]);
            var shown = i >= first && (i == current || x + width + P(8) <= room);
            tabs[i].Visible = shown && !(renaming && i == current);
            if (!shown) continue;
            tabs[i].SetBounds(x, 0, width, Height);
            if (renaming && i == current)
            {
                // The name is typed in a box in place of the tab.
                renameFrame = new(x, 0, width - 1, Height - 1);
                rename.SetBounds(x + P(12), (Height - rename.PreferredHeight) / 2 + CenteredText.EditShift(this), width - P(24), rename.PreferredHeight);
            }
            x += width + P(8);
        }
        add.SetBounds(x, 0, Measure(add.Text) + P(28), Height);
        x = add.Right + P(16);
        rule = x;
        x += P(1 + 0);
        regionLabel = new(x + P(16), 0, Measure("지역"), Height);
        region.SetBounds(regionLabel.Right + P(8), 0, P(72), Height);
        speedLabel = new(region.Right + P(16), 0, Measure("본선 속도"), Height);
        speedFrame = new(speedLabel.Right + P(8), 0, P(64), Height - 1);
        speed.SetBounds(speedFrame.X + P(8), (Height - speed.PreferredHeight) / 2 + CenteredText.EditShift(this), speedFrame.Width - P(16), speed.PreferredHeight);
        unitLabel = new(speedFrame.Right + P(8), 0, Measure("km/h"), Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using var pen = new Pen(DesktopTheme.Border);
        if (renaming) DesktopTheme.Round(e.Graphics, renameFrame, Height / 2, DesktopTheme.Surface, DesktopTheme.Accent);
        e.Graphics.DrawLine(pen, rule, P(4), rule, Height - P(4));
        TablePaint.DrawText(e.Graphics, "지역", regionLabel, DesktopTheme.Muted, Font, TextFormatFlags.Left);
        TablePaint.DrawText(e.Graphics, "본선 속도", speedLabel, DesktopTheme.Muted, Font, TextFormatFlags.Left);
        DesktopTheme.Round(e.Graphics, speedFrame, P(8), DesktopTheme.Surface, DesktopTheme.InputBorder);
        TablePaint.DrawText(e.Graphics, "km/h", unitLabel, DesktopTheme.Muted, Font, TextFormatFlags.Left);
    }
}
