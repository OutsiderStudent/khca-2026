using System.Globalization;

namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow
{
    private const string PlacementKey = "workspace.placement";

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Theme.WatchPopups();
        var area = Screen.FromControl(this).WorkingArea;
        var preferred = new Size((int)Math.Round(area.Width * .9), (int)Math.Round(area.Height * .9));

        var stored = AppSettings.Get(PlacementKey)?.Split(',');
        int[] values = [];
        if (stored is { Length: 5 } && stored.All(value =>
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)))
            values = stored.Select(value => int.Parse(value, CultureInfo.InvariantCulture)).ToArray();

        var bounds = values.Length == 5 && values[2] > 0 && values[3] > 0
            ? new Rectangle(values[0], values[1], values[2], values[3])
            : new Rectangle(area.X + (area.Width - preferred.Width) / 2, area.Y + (area.Height - preferred.Height) / 2,
                preferred.Width, preferred.Height);
        var screen = Screen.FromRectangle(bounds).WorkingArea;
        if (!screen.Contains(bounds) || bounds.Width < MinimumSize.Width || bounds.Height < MinimumSize.Height ||
            bounds.Width < screen.Width / 2 || bounds.Height < screen.Height / 2)
        {
            bounds = new Rectangle(screen.Left + screen.Width / 20, screen.Top + screen.Height / 20,
                screen.Width * 9 / 10, screen.Height * 9 / 10);
        }
        area = screen;
        var size = new Size(Math.Min(bounds.Width, area.Width), Math.Min(bounds.Height, area.Height));
        MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
        size.Width = Math.Max(size.Width, MinimumSize.Width);
        size.Height = Math.Max(size.Height, MinimumSize.Height);
        Bounds = new Rectangle(
            Math.Clamp(bounds.X, area.Left, area.Right - size.Width),
            Math.Clamp(bounds.Y, area.Top, area.Bottom - size.Height),
            size.Width, size.Height);
        if (values.Length == 5 && values[4] == 1) WindowState = FormWindowState.Maximized;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        if (bounds.Width > 0 && bounds.Height > 0)
            AppSettings.Set(PlacementKey, FormattableString.Invariant(
                $"{bounds.X},{bounds.Y},{bounds.Width},{bounds.Height},{(WindowState == FormWindowState.Maximized ? 1 : 0)}"));
        base.OnFormClosed(e);
    }
}
