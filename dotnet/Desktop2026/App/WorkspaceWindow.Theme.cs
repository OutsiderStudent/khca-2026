namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow
{
    // 라이트에서는 색 네 가지 중 하나를 고르고, 다크는 색이 하나뿐이다(사용자 결정 2026-12-29).
    private void BuildThemeMenu(ToolStripMenuItem view)
    {
        var light = new ToolStripMenuItem("라이트 모드");
        var dark = new ToolStripMenuItem("다크 모드");
        light.Click += (_, _) => ChangeTheme(Theme.Light);
        dark.Click += (_, _) => ChangeTheme(ThemeName.Dark);
        var colors = Theme.Choices.Where(choice => choice.Name != ThemeName.Dark).Select(choice =>
        {
            var item = new ToolStripMenuItem($"테마 색 · {choice.Text}") { Tag = choice.Name, Image = Swatch(choice.Sample) };
            item.Click += (_, _) => ChangeTheme(choice.Name);
            return item;
        }).ToArray();
        view.DropDownItems.AddRange([light, dark, new ToolStripSeparator(), .. colors, new ToolStripSeparator()]);
        void Update()
        {
            light.Checked = Theme.Current != ThemeName.Dark;
            dark.Checked = Theme.Current == ThemeName.Dark;
            foreach (var item in colors)
            {
                item.Checked = Theme.Current == (ThemeName)item.Tag!;
                item.Enabled = Theme.Current != ThemeName.Dark;
                item.ToolTipText = item.Enabled ? "" : "테마 색은 라이트 모드에서 바꿀 수 있습니다.";
            }
        }
        Update();
        view.DropDownOpening += (_, _) => Update();
        view.Enabled = true;
    }

    private Bitmap Swatch(Color color)
    {
        var size = DesktopTheme.Px(this, 16);
        var picture = new Bitmap(size, size);
        using var graphics = Graphics.FromImage(picture);
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(color);
        graphics.FillEllipse(brush, 1, 1, size - 3, size - 3);
        return picture;
    }

    internal void ChangeTheme(ThemeName name)
    {
        if (Theme.Current == name) return;
        // Analyses in other tabs are not in the window at the moment but keep their colours, so they change too.
        // Take the pages first: they lose their parent's colours when they are shown.
        Theme.Select(name, [this, .. chrome.Keys, .. chrome.Values.SelectMany(entry => new Control?[] { entry.Toolbar, entry.Status }).OfType<Control>(),
            emptyPage, toolEmpty, idleTools, idleStatus, .. Application.OpenForms.Cast<Form>()]);
        Refresh();
    }
}
