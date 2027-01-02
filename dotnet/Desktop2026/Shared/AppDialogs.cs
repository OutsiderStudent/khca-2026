using System.Media;
using System.Runtime.InteropServices;

namespace Khcm.Desktop;

// Program-styled dialogs in place of the Windows ones (user request 2026-11-30: no Windows default layout or
// design elements in the program). ThemedDialog draws its own frame: no Windows title bar, a title row with
// the app icon and a close button, rounded corners and a shadow, white surface, pill buttons with the accent
// button for the main action. AppMessage replaces MessageBox with the same arguments and results.
// High contrast keeps the Windows look (DesktopTheme.CustomColors is off there).

// Main action of a dialog: accent fill and white text (DesktopTheme.PaintButton).
internal class AccentButton : RoundedButton;

internal partial class ThemedDialog : Form
{
    private const int WM_NCLBUTTONDOWN = 0xA1, HTCAPTION = 2;
    private readonly Panel header = new() { Dock = DockStyle.Top };
    private readonly Label title = new() { AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
    private readonly CloseGlyph close = new() { Dock = DockStyle.Right };
    private readonly MotionClock entrance;
    private readonly MotionClock exit;
    private DialogResult pendingResult;
    private double exitOpacity;
    private bool fadingOut;
    private bool committingClose;

    // Body of the dialog and its button row. The row has the same side insets as the body, so the outer
    // buttons line up with the edges of the body's content (user request 2026-11-30). Buttons: right group,
    // the first added is rightmost; LeftButtons: left group, the first added is leftmost.
    protected const int Inset = 24;
    protected TableLayoutPanel Body { get; } = new()
    {
        Dock = DockStyle.Fill, ColumnCount = 1, AutoSize = true, GrowStyle = TableLayoutPanelGrowStyle.AddRows,
    };
    protected FlowLayoutPanel Buttons { get; } = new()
    {
        AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Margin = Padding.Empty, Padding = Padding.Empty,
        Anchor = AnchorStyles.Right | AnchorStyles.Top,
    };
    protected FlowLayoutPanel LeftButtons { get; } = new()
    {
        AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = Padding.Empty, Padding = Padding.Empty,
        Anchor = AnchorStyles.Left | AnchorStyles.Top,
    };
    private readonly TableLayoutPanel footer = new() { Dock = DockStyle.Bottom, AutoSize = true, ColumnCount = 2, RowCount = 1 };

    protected Padding FooterPadding
    {
        get => footer.Padding;
        set => footer.Padding = value;
    }

    internal bool ShowClose
    {
        get => close.Visible;
        set => close.Visible = value;
    }

    internal ThemedDialog(string caption)
    {
        entrance = new MotionClock(DrawEntrance, animateTabs: true, owner: this, sampleInCapture: true);
        exit = new MotionClock(UpdateExit, animateTabs: true, owner: this, sampleInCapture: true);
        Text = caption;
        if (Program.AppIcon is { } icon) Icon = icon;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        KeyPreview = true;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = DesktopTheme.Surface;
        ForeColor = DesktopTheme.Text;
        Padding = new Padding(1); // grid-exempt: 선·글리프 내부 및 그림자
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        header.Height = 40;
        header.Padding = new Padding(48, 0, 8, 0);
        header.BackColor = DesktopTheme.Surface;
        title.Text = caption;
        TextChanged += (_, _) => title.Text = Text;
        title.ForeColor = DesktopTheme.Muted;
        close.Width = 40;
        close.Click += (_, _) =>
        {
            DialogResult = CancelButton is System.Windows.Forms.Button cancel ? cancel.DialogResult : DialogResult.Cancel;
            if (!Modal || DialogResult == DialogResult.None) Close();
        };
        header.Controls.Add(title);
        header.Controls.Add(close);
        header.Paint += (_, e) =>
        {
            if (Program.AppIcon is not { } appIcon) return;
            var size = DesktopTheme.Px(this, 18); // grid-exempt: 선·글리프 내부 및 그림자
            var bounds = new Rectangle(DesktopTheme.Px(this, 16), (header.Height - size) / 2, size, size);
            using var image = appIcon.ToBitmap();
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(image, bounds, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel);
        };
        foreach (var part in new Control[] { header, title })
            part.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            };

        Body.Padding = new Padding(Inset, 4, Inset, 8);
        Body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.Padding = new Padding(Inset, 8, Inset, 16);
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.Controls.Add(LeftButtons, 0, 0);
        footer.Controls.Add(Buttons, 1, 0);
        // Docking runs from the back: header first (top), then the buttons (bottom), then the body.
        Controls.Add(Body);
        Controls.Add(footer);
        Controls.Add(header);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            const int CS_DROPSHADOW = 0x20000;
            var parameters = base.CreateParams;
            parameters.ClassStyle |= CS_DROPSHADOW;
            return parameters;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Windows 11: rounded corners for this frameless window (ignored on Windows 10).
        var round = 2;
        _ = DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int));
    }

    protected override void OnLoad(EventArgs e)
    {
        fadingOut = false;
        committingClose = false;
        Opacity = 1;
        var gap = DesktopTheme.Px(this, DesktopTheme.Space8);
        // 8px between neighbouring buttons, none at the outer edges.
        for (var i = 0; i < Buttons.Controls.Count; i++)
            Buttons.Controls[i].Margin = new Padding(i == Buttons.Controls.Count - 1 ? 0 : gap, 0, 0, 0);
        for (var i = 0; i < LeftButtons.Controls.Count; i++)
            LeftButtons.Controls[i].Margin = new Padding(0, 0, i == LeftButtons.Controls.Count - 1 ? 0 : gap, 0);
        DesktopTheme.Apply(this);
        foreach (var button in Buttons.Controls.OfType<Button>().Concat(LeftButtons.Controls.OfType<Button>()))
        {
            var width = TextRenderer.MeasureText(button.Text, button.Font).Width + 4 * gap;
            button.Size = new Size(Math.Max(button.Width, (width + gap - 1) / gap * gap),
                DesktopTheme.Px(this, DesktopTheme.ControlHeight));
        }
        BackColor = DesktopTheme.Surface;
        base.OnLoad(e);
    }

    protected override void OnShown(EventArgs e)
    {
        if (StartPosition == FormStartPosition.CenterParent && Owner is { } owner)
        {
            var workspace = TopLevelOwner(owner) as Form ?? owner;
            var visible = Rectangle.Intersect(workspace.Bounds, Screen.FromControl(workspace).WorkingArea);
            if (visible.Width < Width || visible.Height < Height) visible = Screen.FromControl(workspace).WorkingArea;
            Location = new Point(visible.Left + Math.Max(0, (visible.Width - Width) / 2),
                visible.Top + Math.Max(0, (visible.Height - Height) / 2));
        }
        base.OnShown(e);
        if (this is CalculationDialog)
        {
            // Keep the live controls in their final positions during the first click.
            Opacity = 1;
            return;
        }
        if (Modal && MotionClock.Allowed && MotionClock.IsOwnerActive(this)) StartEntrancePreview();
        entrance.Start(MotionClock.Normal);
        DrawEntrance();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (committingClose) return;
        if (e.CloseReason is not (CloseReason.None or CloseReason.UserClosing))
        {
            base.OnFormClosing(e);
            return;
        }
        if (fadingOut)
        {
            e.Cancel = true;
            return;
        }

        base.OnFormClosing(e);
        if (e.Cancel) return;
        EndEntrancePreview(restoreVisible: true);
        if (this is CalculationDialog || !Modal || !Visible || !MotionClock.Allowed || !MotionClock.IsOwnerActive(this)) return;

        // Keep the first accepted modal response while the window fades. WinForms clears
        // DialogResult when this close is deferred, so restore it on the final close.
        pendingResult = DialogResult;
        exitOpacity = Opacity;
        fadingOut = true;
        e.Cancel = true;
        exit.Start(MotionClock.Short);
    }

    private void UpdateExit()
    {
        if (!fadingOut || committingClose || !Visible) return;
        var progress = exit.At(MotionClock.Short, 0, MotionClock.Out);
        Opacity = exitOpacity * (1 - progress);
        if (progress < 1) return;

        committingClose = true;
        DialogResult = pendingResult;
        Close();
    }

    internal static IWin32Window TopLevelOwner(IWin32Window owner)
    {
        if (owner is not Control control || control.FindForm() is not { } form) return owner;
        while (!form.TopLevel && form.Parent?.FindForm() is { } outer) form = outer;
        return form;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            EndEntrancePreview(restoreVisible: false);
            entrance.Dispose();
            exit.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var line = new Pen(DesktopTheme.Border);
        e.Graphics.DrawRectangle(line, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape && CancelButton is null && ShowClose)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    // Fits the window to its body for the given client width.
    protected void FitHeight(int width)
    {
        var buttonWidth = LeftButtons.PreferredSize.Width + Buttons.PreferredSize.Width;
        if (LeftButtons.Controls.Count > 0 && Buttons.Controls.Count > 0)
            buttonWidth += DesktopTheme.Px(this, DesktopTheme.Space8);
        width = Math.Max(width, buttonWidth + footer.Padding.Horizontal + Padding.Horizontal);
        var bodyWidth = width - Padding.Horizontal;
        var bodyHeight = Body.GetPreferredSize(new Size(bodyWidth, 0)).Height;
        var buttonsHeight = footer.GetPreferredSize(new Size(bodyWidth, 0)).Height;
        var fixedHeight = header.Height + buttonsHeight + Padding.Vertical;
        var limit = Screen.FromControl(Owner ?? this).WorkingArea.Height - DesktopTheme.Px(this, 24);
        MinimumSize = SizeFromClientSize(new Size(buttonWidth + footer.Padding.Horizontal + Padding.Horizontal,
            Math.Min(limit, fixedHeight + DesktopTheme.Px(this, DesktopTheme.ControlHeight))));
        if (bodyHeight + fixedHeight > limit)
        {
            Body.AutoSize = false;
            Body.AutoScroll = true;
        }
        ClientSize = new Size(width, Math.Min(limit, fixedHeight + bodyHeight));
    }

    protected static RoundedButton DialogButton(string text, DialogResult result, bool main = false)
    {
        RoundedButton button = main ? new AccentButton() : new RoundedButton();
        button.Text = text;
        button.DialogResult = result;
        button.AutoSize = false;
        button.Size = new Size(Math.Max(88, TextRenderer.MeasureText(text, Control.DefaultFont).Width + 40), DesktopTheme.ControlHeight);
        // Gaps go between buttons only (see Buttons/LeftButtons), so the outer buttons sit on the row's edges.
        button.Margin = Padding.Empty;
        return button;
    }

    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, int message, int wParam, int lParam);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private sealed class CloseGlyph : Control
    {
        private bool hovered;

        internal CloseGlyph()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = "닫기";
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var size = DesktopTheme.Px(this, 28); // grid-exempt: 선·글리프 내부 및 그림자
            var circle = new Rectangle((Width - size) / 2, (Height - size) / 2, size, size);
            if (hovered) DesktopTheme.Round(e.Graphics, circle, size / 2, DesktopTheme.Hover, DesktopTheme.Hover);
            var half = DesktopTheme.Px(this, 5); // grid-exempt: 선·글리프 내부 및 그림자
            var center = new Point(circle.X + size / 2, circle.Y + size / 2);
            using var pen = new Pen(hovered ? DesktopTheme.AccentText : DesktopTheme.Muted, Math.Max(1.4f, DesktopTheme.Px(this, 1) * 1.5f)); // grid-exempt: 선·글리프 내부 및 그림자
            e.Graphics.DrawLine(pen, center.X - half, center.Y - half, center.X + half, center.Y + half);
            e.Graphics.DrawLine(pen, center.X + half, center.Y - half, center.X - half, center.Y + half);
        }
    }
}

// MessageBox replacement: same arguments and DialogResult values, program style.
internal static class AppMessage
{
    internal static Func<string, MessageBoxButtons, DialogResult>? Automatic { get; set; }

    internal const string AnalysisSheetFailure = "분석에 실패해 분석지를 내보내지 않았습니다.";

    [ThreadStatic]
    private static (Form Owner, Action<string, string?, MessageBoxIcon, MessageBoxDefaultButton> Capture)? analysisWarning;

    internal static bool RunForAnalysisSheet(Form owner, Func<bool> analyze, bool quiet = false)
    {
        var previous = analysisWarning;
        var messages = new List<(string Text, string? Caption, MessageBoxIcon Icon, MessageBoxDefaultButton DefaultButton)>();
        bool succeeded;
        analysisWarning = (owner, (text, caption, icon, button) => messages.Add((text, caption, icon, button)));
        try { succeeded = analyze(); }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException or
            ArgumentException or System.Text.Json.JsonException)
        {
            messages.Add((error.Message, null, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1));
            succeeded = false;
        }
        finally { analysisWarning = previous; }
        if (quiet)
        {
            if (!succeeded && messages.Count > 0)
                throw new InvalidDataException(string.Join(" · ", messages.Select(message => message.Text).Distinct()));
            return succeeded;
        }

        if (succeeded)
        {
            foreach (var message in messages)
                Show(owner, message.Text, message.Caption, MessageBoxButtons.OK, message.Icon, message.DefaultButton);
        }
        else
        {
            var details = string.Join("\n", messages.Select(message => message.Text).Where(text => !string.IsNullOrWhiteSpace(text)).Distinct());
            var text = details.Length == 0 ? AnalysisSheetFailure : AnalysisSheetFailure + "\n\n" + details;
            Show(owner, text, "분석지 내보내기 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        return succeeded;
    }

    internal static DialogResult Show(string text, string? caption = null, MessageBoxButtons buttons = MessageBoxButtons.OK,
        MessageBoxIcon icon = MessageBoxIcon.None, MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Button1) =>
        Show(null, text, caption, buttons, icon, defaultButton);

    internal static DialogResult Show(IWin32Window? owner, string text, string? caption = null, MessageBoxButtons buttons = MessageBoxButtons.OK,
        MessageBoxIcon icon = MessageBoxIcon.None, MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Button1)
    {
        if (analysisWarning is { } warning && ReferenceEquals(owner, warning.Owner) && buttons == MessageBoxButtons.OK &&
            icon is MessageBoxIcon.Warning or MessageBoxIcon.Error)
        {
            warning.Capture(text, caption, icon, defaultButton);
            return DialogResult.OK;
        }

        // Screen-check mode answers without showing the window (as closing a Windows message box would).
        if (Automatic is { } answer) return answer(text, buttons);
        if (!DesktopTheme.CustomColors)
            return owner is null ? MessageBox.Show(text, caption, buttons, icon, defaultButton) : MessageBox.Show(owner, text, caption, buttons, icon, defaultButton);
        using var dialog = new MessageDialog(text, caption ?? Program.ProductName, buttons, icon, defaultButton);
        if (icon is MessageBoxIcon.Warning or MessageBoxIcon.Error) SystemSounds.Exclamation.Play();
        var parent = owner ?? Form.ActiveForm;
        return parent is null ? dialog.ShowDialog() : dialog.ShowDialog(ThemedDialog.TopLevelOwner(parent));
    }

    internal static DialogResult ChooseYesNoCancel(IWin32Window owner, string text, string caption, string yes, string no)
    {
        if (Automatic is { } answer) return answer(text, MessageBoxButtons.YesNoCancel);
        using var dialog = new MessageDialog(text, caption, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button1, yes, no);
        return dialog.ShowDialog(ThemedDialog.TopLevelOwner(owner));
    }

    internal static bool Confirm(IWin32Window owner, string text, string caption, string action)
    {
        if (Automatic is { } answer) return answer(text, MessageBoxButtons.OKCancel) == DialogResult.OK;
        using var dialog = new MessageDialog(text, caption, MessageBoxButtons.OKCancel, MessageBoxIcon.None,
            MessageBoxDefaultButton.Button2, action);
        return dialog.ShowDialog(ThemedDialog.TopLevelOwner(owner)) == DialogResult.OK;
    }

    [ThreadStatic]
    private static (IWin32Window Owner, DialogResult Reply)? saveChoice;

    internal static DialogResult AskToSaveChanges(IWin32Window owner)
    {
        if (saveChoice is { } choice && ReferenceEquals(owner, choice.Owner)) return choice.Reply;
        var caption = owner is IAnalysisDocument document
            ? document.DocumentPath is { } path ? Path.GetFileName(path) : document.DocumentName
            : null;
        return Show(owner, "변경한 입력값을 저장할까요?", string.IsNullOrWhiteSpace(caption) ? Program.ProductName : caption,
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
    }

    internal static void CloseWithSaveChoice(Form document, bool save)
    {
        var previous = saveChoice;
        saveChoice = (document, save ? DialogResult.Yes : DialogResult.No);
        try { document.Close(); }
        finally { saveChoice = previous; }
    }

    internal static bool TryInputAction(IWin32Window owner, Action action, Action<string>? report = null)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or
            ArgumentException or System.Text.Json.JsonException)
        {
            report?.Invoke(error.Message);
            var answer = Show(owner, error.Message, "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (answer == DialogResult.OK)
            {
                if (error is FacilityInputError input) input.FocusField();
                else if (error is InvalidDataException && owner is Control form)
                    FacilityDetails.RevealForError(form, error.Message);
            }
            return false;
        }
    }

    internal static bool ShowWarningWithAction(Form owner, string text, string caption, string action)
    {
        if (analysisWarning is { } warning && ReferenceEquals(owner, warning.Owner))
        {
            warning.Capture(text, caption, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1);
            return false;
        }
        if (Automatic is { } answer) return answer(text, MessageBoxButtons.OKCancel) == DialogResult.OK;
        using var dialog = new MessageDialog(text, caption, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button1, action, "닫기");
        SystemSounds.Exclamation.Play();
        return dialog.ShowDialog(ThemedDialog.TopLevelOwner(owner)) == DialogResult.OK;
    }

    internal sealed class MessageDialog : ThemedDialog
    {
        private readonly MessageBoxIcon icon;
        private readonly bool customChoices;
        private readonly SpacedLabel message;
        private readonly CheckBox? remember;
        internal bool RememberChecked => remember?.Checked == true;

        internal MessageDialog(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton,
            string? yes = null, string? no = null, string? rememberLabel = null)
            : base(caption)
        {
            this.icon = icon;
            customChoices = yes is not null || no is not null;
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 4, 0, 4) };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, icon == MessageBoxIcon.None ? 0 : 56));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            // Mark and text are centred on each other (no top/bottom anchor = vertical centre of the row).
            var mark = new Panel { Size = new Size(40, 40), Margin = new Padding(0, 0, 16, 0), Anchor = AnchorStyles.Left };
            mark.Paint += PaintMark;
            message = new SpacedLabel
            {
                Text = text, AutoSize = true, MaximumSize = new Size(440, 0), UseMnemonic = false,
                Margin = Padding.Empty, Anchor = AnchorStyles.Left, ForeColor = DesktopTheme.Text,
            };
            row.Controls.Add(mark, 0, 0);
            row.Controls.Add(message, 1, 0);
            Body.Controls.Add(row);
            if (rememberLabel is not null)
            {
                remember = new CheckBox { Text = rememberLabel, AutoSize = true, Margin = new Padding(0, 8, 0, 0), Anchor = AnchorStyles.Left };
                Body.Controls.Add(remember);
            }

            (string Text, DialogResult Result)[] choices = buttons switch
            {
                MessageBoxButtons.OKCancel => [(yes ?? "확인", DialogResult.OK), (no ?? "취소", DialogResult.Cancel)],
                MessageBoxButtons.YesNo => [("예", DialogResult.Yes), ("아니요", DialogResult.No)],
                MessageBoxButtons.YesNoCancel => [(yes ?? "예", DialogResult.Yes), (no ?? "아니요", DialogResult.No), ("취소", DialogResult.Cancel)],
                MessageBoxButtons.RetryCancel => [("다시 시도", DialogResult.Retry), ("취소", DialogResult.Cancel)],
                MessageBoxButtons.AbortRetryIgnore => [("중단", DialogResult.Abort), ("다시 시도", DialogResult.Retry), ("무시", DialogResult.Ignore)],
                _ => [("확인", DialogResult.OK)],
            };
            var main = defaultButton switch { MessageBoxDefaultButton.Button2 => 1, MessageBoxDefaultButton.Button3 => 2, _ => 0 };
            main = Math.Min(main, choices.Length - 1);
            var made = choices.Select((choice, i) => DialogButton(choice.Text, choice.Result, i == (customChoices ? 0 : main))).ToArray();
            // Right to left: the last choice is added first so the buttons read in Windows order.
            foreach (var button in made.Reverse()) Buttons.Controls.Add(button);
            if (customChoices)
                for (var i = 0; i < made.Length; i++) made[i].TabIndex = i;
            AcceptButton = made[main];
            CancelButton = made.FirstOrDefault(b => b.DialogResult == DialogResult.Cancel) ??
                (choices.Length <= 2 ? made[^1] : null);
            ShowClose = CancelButton is not null;
            Shown += (_, _) => made[main].Focus();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            var bodyWidth = Math.Max(DesktopTheme.Px(this, 400), Math.Min(DesktopTheme.Px(this, 560), Body.PreferredSize.Width + Padding.Horizontal));
            if (customChoices)
            {
                var maximum = Math.Min(DesktopTheme.Px(this, 624), (Owner?.ClientSize.Width ?? bodyWidth) - DesktopTheme.Px(this, 24));
                var footerInset = DesktopTheme.Px(this, Inset * 2);
                if (Buttons.PreferredSize.Width + footerInset > maximum)
                {
                    var order = Buttons.Controls.Cast<Control>().Reverse().ToArray();
                    Buttons.Controls.Clear();
                    Buttons.FlowDirection = FlowDirection.TopDown;
                    Buttons.WrapContents = false;
                    foreach (var button in order)
                    {
                        button.Margin = new Padding(0, 0, 0, DesktopTheme.Px(this, 8));
                        Buttons.Controls.Add(button);
                    }
                }
                bodyWidth = Math.Min(maximum, Math.Max(bodyWidth, Buttons.PreferredSize.Width + footerInset));
            }
            var markWidth = icon == MessageBoxIcon.None ? 0 : DesktopTheme.Px(this, 56);
            if (message.Text.Contains(UpdateService.ReleasesPage, StringComparison.Ordinal))
            {
                var needed = TextRenderer.MeasureText(UpdateService.ReleasesPage, message.Font).Width +
                    Body.Padding.Horizontal + Padding.Horizontal + markWidth + DesktopTheme.Px(this, 32);
                bodyWidth = Math.Max(bodyWidth, Math.Min(needed, Screen.FromControl(this).WorkingArea.Width - DesktopTheme.Px(this, 24)));
            }
            var textWidth = bodyWidth - Body.Padding.Horizontal - Padding.Horizontal - markWidth;
            message.Text = string.Join(Environment.NewLine, SpacedText.Wrap(message.Text, message.Font, Math.Max(1, textWidth - 2)));
            message.MaximumSize = new Size(Math.Max(1, textWidth), 0);
            FitHeight(bodyWidth);
        }

        private void PaintMark(object? sender, PaintEventArgs e)
        {
            if (icon == MessageBoxIcon.None || sender is not Control mark) return;
            e.Graphics.Clear(mark.Parent?.BackColor ?? DesktopTheme.Surface);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var (fill, ink, glyph) = icon switch
            {
                MessageBoxIcon.Warning => (Theme.Tone(Color.FromArgb(0xFF, 0xF4, 0xE0)), Theme.Tone(Color.FromArgb(0xB4, 0x6A, 0x00)), (string?)null),
                MessageBoxIcon.Error => (Theme.Tone(Color.FromArgb(0xFD, 0xEB, 0xEC)), Theme.Tone(Color.FromArgb(0xC2, 0x2B, 0x36)), "×"),
                MessageBoxIcon.Question => (DesktopTheme.AccentTint, DesktopTheme.AccentText, "?"),
                _ => (DesktopTheme.AccentTint, DesktopTheme.AccentText, (string?)null),
            };
            var circle = new Rectangle(0, 0, mark.Width - 1, mark.Height - 1);
            DesktopTheme.Round(e.Graphics, circle, circle.Width / 2, fill, fill);
            using var brush = new SolidBrush(ink);
            if (icon == MessageBoxIcon.Question)
            {
                // Drawn, not typed: a stroked glyph outline closes the gap between the stem and the dot.
                float X(double value) => (float)(circle.Width * value);
                using var hook = new System.Drawing.Drawing2D.GraphicsPath();
                hook.AddArc(X(.36), X(.24), X(.28), X(.28), 190, 220);
                hook.AddBezier(X(.59), X(.487), X(.545), X(.525), X(.5), X(.525), X(.5), X(.575));
                using var line = new Pen(ink, X(.09)) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
                line.StartCap = line.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                e.Graphics.DrawPath(line, hook);
                e.Graphics.FillEllipse(brush, X(.44), X(.70), X(.12), X(.12));
                return;
            }
            if (glyph is null)
            {
                var warning = icon == MessageBoxIcon.Warning;
                var center = circle.Width / 2f;
                var dot = circle.Width * .13f;
                e.Graphics.FillEllipse(brush, center - dot / 2, circle.Height * (warning ? .68f : .23f), dot, dot);
                using var stem = new Pen(ink, circle.Width * .095f);
                stem.StartCap = stem.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                e.Graphics.DrawLine(stem, center, circle.Height * (warning ? .23f : .49f),
                    center, circle.Height * (warning ? .55f : .77f));
                return;
            }
            // The glyph is an outline path centred on its own drawn bounds (text metrics left it off-centre),
            // filled and stroked so it reads heavier than the bold font alone.
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            // The bundled program font lives in a private collection: use the font's own family object (a new
            // FontFamily by name cannot find it and threw, which drew the red-cross error box instead).
            var family = mark.Font.FontFamily;
            var style = family.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular;
            path.AddString(glyph, family, (int)style, circle.Height * 0.62f, PointF.Empty, StringFormat.GenericTypographic);
            var drawn = path.GetBounds();
            using (var move = new System.Drawing.Drawing2D.Matrix())
            {
                move.Translate(circle.X + (circle.Width - drawn.Width) / 2f - drawn.X, circle.Y + (circle.Height - drawn.Height) / 2f - drawn.Y);
                path.Transform(move);
            }
            using var stroke = new Pen(ink, Math.Max(1.4f, circle.Width * 0.05f)) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
            e.Graphics.FillPath(brush, path);
            e.Graphics.DrawPath(stroke, path);
        }
    }
}

// Thin pill progress bar in the accent colour.
internal sealed class ProgressLine : Control
{
    private double value;

    internal ProgressLine()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.ProgressBar;
    }

    internal double Value
    {
        get => value;
        set { this.value = Math.Clamp(value, 0, 1); AccessibleDescription = $"{this.value:P0}"; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var track = new Rectangle(0, 0, Width - 1, Height - 1);
        DesktopTheme.Round(e.Graphics, track, track.Height / 2, DesktopTheme.DisabledFill, DesktopTheme.DisabledFill);
        var filled = (int)Math.Round(track.Width * value);
        if (filled < track.Height) return;
        DesktopTheme.Round(e.Graphics, new Rectangle(0, 0, filled, track.Height), track.Height / 2, DesktopTheme.Accent, DesktopTheme.Accent);
    }
}
