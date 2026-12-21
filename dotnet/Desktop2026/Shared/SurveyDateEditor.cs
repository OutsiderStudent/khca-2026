using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Khcm.Desktop;

internal sealed class SurveyDateEditor : Panel
{
    private const string DateFormat = "yyyy-MM-dd";
    private readonly MonthCalendar calendar = new() { MaxSelectionCount = 1 };
    private readonly ToolStripDropDown popup = new() { Padding = Padding.Empty };
    private readonly CalendarButton button = new();

    internal TextBox TextInput { get; } = new()
    {
        BorderStyle = BorderStyle.None, PlaceholderText = "YYYY-MM-DD", MaxLength = 10, AccessibleName = "조사일자",
        AccessibleDescription = "날짜를 YYYY-MM-DD 형식으로 입력하거나 Alt+아래쪽 화살표로 달력을 엽니다.",
    };

    internal SurveyDateEditor()
    {
        TabStop = false;
        BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window;
        TextInput.BackColor = BackColor;
        Controls.AddRange([TextInput, button]);
        TextInput.TextChanged += (_, _) => OnTextChanged(EventArgs.Empty);
        TextInput.KeyDown += (_, e) =>
        {
            if (e.KeyData != (Keys.Alt | Keys.Down)) return;
            e.SuppressKeyPress = true;
            OpenCalendar();
        };
        popup.Items.Add(new ToolStripControlHost(calendar) { Margin = Padding.Empty, Padding = Padding.Empty });
        button.Click += (_, _) => OpenCalendar();
        calendar.DateSelected += (_, e) => SelectDate(e.Start);
        calendar.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            SelectDate(calendar.SelectionStart);
        };
    }

    [AllowNull]
    public override string Text
    {
        get => TextInput.Text;
        set => TextInput.Text = value;
    }

    internal void SetDate(DateOnly? date) => Text = date?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? "";

    internal bool TryGetDate(out DateOnly date) =>
        DateOnly.TryParseExact(Text.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    public override Size GetPreferredSize(Size proposedSize) =>
        new(proposedSize.Width, Math.Max(TextInput.PreferredHeight, DesktopTheme.Px(this, 22))); // grid-exempt: 네이티브 편집 영역 보정

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (TextInput is null || button is null) return;
        var buttonWidth = Math.Min(Width, DesktopTheme.Px(this, 22)); // grid-exempt: 네이티브 편집 영역 보정
        var textHeight = Math.Min(TextInput.PreferredHeight, Height);
        button.SetBounds(Width - buttonWidth, 0, buttonWidth, Height);
        // Native edit text sits above the center of its line box; compensate without moving the calendar.
        var space = Height - textHeight;
        var top = Math.Min(space, space / 2 + DesktopTheme.Px(this, 2)); // grid-exempt: 네이티브 편집 영역 보정
        TextInput.SetBounds(0, top, Math.Max(0, Width - buttonWidth), textHeight);
    }

    private void OpenCalendar()
    {
        if (popup.Visible) return;
        var date = TryGetDate(out var entered) ? entered.ToDateTime(TimeOnly.MinValue) : DateTime.Today;
        calendar.SetDate(date < calendar.MinDate || date > calendar.MaxDate ? DateTime.Today : date);
        popup.Show(this, new Point(0, Height));
        calendar.Focus();
    }

    private void SelectDate(DateTime date)
    {
        SetDate(DateOnly.FromDateTime(date));
        popup.Close();
        TextInput.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) popup.Dispose();
        base.Dispose(disposing);
    }

    private sealed class CalendarButton : RoundedButton
    {
        internal CalendarButton()
        {
            TabStop = false;
            AccessibleName = "조사일자 달력 열기";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? SystemColors.Window);
            var size = DesktopTheme.Px(this, 17); // grid-exempt: 네이티브 편집 영역 보정
            var bounds = new RectangleF((Width - size) / 2f, (Height - size) / 2f, size, size);
            Glyphs.Draw(e.Graphics, "calendar", bounds, DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.ControlText);
        }
    }
}
