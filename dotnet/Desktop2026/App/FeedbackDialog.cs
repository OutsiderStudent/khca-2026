using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal sealed class FeedbackDialog : ThemedDialog
{
    private const int BodyWidth = 560;
    private readonly ChoicePill error = new() { Text = "오류", Checked = true, TabIndex = 0 };
    private readonly ChoicePill opinion = new() { Text = "의견", TabIndex = 1 };
    private readonly Label question = new() { AutoSize = true, UseMnemonic = false };
    private readonly TextBox message = new()
    {
        Multiline = true, AcceptsReturn = true, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, AccessibleName = "내용",
    };
    private readonly Panel frame = new() { Dock = DockStyle.Fill };
    private readonly CheckBox screenBox = new() { Text = "지금 화면 캡처", AutoSize = true, Checked = true };
    private readonly CheckBox projectBox = new() { AutoSize = true, UseMnemonic = false };
    private readonly CheckBox errorsBox = new() { Text = "프로그램이 남긴 최근 오류 기록", AutoSize = true };
    private readonly TableLayoutPanel details = new() { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 2 };
    private readonly Label subject = new() { AutoSize = true, UseMnemonic = false };
    private readonly Label note = new() { AutoSize = true, UseMnemonic = false };
    private readonly RoundedButton mail = DialogButton("메일 쓰기", DialogResult.None, main: true);
    private readonly RoundedButton gmail = DialogButton("Gmail로 쓰기", DialogResult.None);
    private readonly RoundedButton copy = DialogButton("내용 복사", DialogResult.None);
    private readonly Bitmap? screen;
    private readonly string? project;
    private readonly string? errors;
    private readonly string tool;
    private string? collected;
    private string? collectedFor;

    internal FeedbackDialog(string tool, Bitmap? screen, string? project, bool unsaved) : base("오류·의견 보내기")
    {
        this.tool = tool;
        this.screen = screen;
        this.project = project;
        errors = FeedbackReport.RecentErrors();
        ShowClose = true;
        details.Padding = new Padding(8);
        note.ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.WindowText;
        void Detail(string name, Label value)
        {
            var row = details.RowCount++;
            details.Controls.Add(new Label { Text = name, AutoSize = true, ForeColor = note.ForeColor, Margin = new Padding(4, 4, 16, 4) }, 0, row);
            value.Margin = new Padding(0, 4, 4, 4);
            details.Controls.Add(value, 1, row);
        }
        Detail("받는 사람", new Label { Text = FeedbackReport.Address, AutoSize = true });
        Detail("제목", subject);
        Detail("자동 기록", new Label { Text = FeedbackReport.Environment(DeviceDpi), AutoSize = true });
        message.BackColor = frame.BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window;
        frame.Controls.Add(message);
        frame.Paint += (_, e) => DesktopTheme.Round(e.Graphics, new Rectangle(0, 0, frame.Width - 1, frame.Height - 1),
            DesktopTheme.Px(frame, DesktopTheme.Radius), frame.BackColor,
            !DesktopTheme.CustomColors ? SystemColors.WindowText : message.Focused ? DesktopTheme.Accent : DesktopTheme.InputBorder);
        message.GotFocus += (_, _) => frame.Invalidate();
        message.LostFocus += (_, _) => frame.Invalidate();
        frame.Click += (_, _) => message.Focus();
        details.BackColor = DesktopTheme.CustomColors ? DesktopTheme.Background : SystemColors.Control;

        var kinds = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 0, 0, 12) };
        kinds.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        kinds.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        error.Dock = opinion.Dock = DockStyle.Fill;
        error.Margin = new Padding(0, 0, 4, 0);
        opinion.Margin = new Padding(4, 0, 0, 0);
        kinds.Controls.Add(error, 0, 0);
        kinds.Controls.Add(opinion, 1, 0);

        question.Margin = new Padding(0, 0, 0, 4);
        frame.Margin = new Padding(0, 0, 0, 12);
        projectBox.Text = $"지금 분석 파일 ({Path.GetFileName(project)}{(unsaved ? ", 마지막으로 저장한 내용" : "")})";
        foreach (var box in new[] { screenBox, projectBox, errorsBox }) box.Margin = new Padding(0, 0, 0, 4);
        details.Margin = new Padding(0, 8, 0, 8);
        note.Margin = new Padding(0, 0, 0, 4);

        Body.Controls.Add(kinds);
        Body.Controls.Add(question);
        Body.Controls.Add(frame);
        if (screen is not null) Body.Controls.Add(screenBox);
        if (project is not null) Body.Controls.Add(projectBox);
        if (errors is not null) Body.Controls.Add(errorsBox);
        Body.Controls.Add(details);
        Body.Controls.Add(note);
        Buttons.Controls.Add(mail);
        Buttons.Controls.Add(gmail);
        LeftButtons.Controls.Add(copy);
        error.CheckedChanged += (_, _) => UpdateText();
        message.TextChanged += (_, _) => UpdateText();
        foreach (var box in new[] { screenBox, projectBox, errorsBox }) box.CheckedChanged += (_, _) => UpdateText();
        mail.Click += (_, _) => Write(gmailPage: false);
        gmail.Click += (_, _) => Write(gmailPage: true);
        copy.Click += (_, _) =>
        {
            if (!CopyText()) return;
            Tell($"내용을 복사했습니다. {FeedbackReport.Address}로 보내 주세요.");
            ShowFiles();
        };
        UpdateText();
        ActiveControl = message;
    }

    internal FeedbackReport Report => new(error.Checked, message.Text, tool);

    private bool Attaches => screen is not null && screenBox.Checked || project is not null && projectBox.Checked || errors is not null && errorsBox.Checked;

    private void UpdateText()
    {
        question.Text = error.Checked ? "어떤 문제가 있었나요? 하던 일과 나온 결과를 적어 주세요." : "바라는 점이나 불편한 점을 적어 주세요.";
        subject.Text = Report.Subject;
        note.Text = Attaches
            ? "메일 쓰기 창과 첨부할 파일이 든 폴더가 함께 열립니다. 파일을 메일에 끌어 놓고 직접 보내세요."
            : "메일 쓰기 창이 열립니다. 내용을 확인하고 직접 보내세요.";
        mail.Enabled = gmail.Enabled = copy.Enabled = message.Text.Trim().Length > 0;
    }

    private void Tell(string text)
    {
        note.Text = text;
        AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
    }

    private bool CopyText(bool bodyOnly = false)
    {
        try
        {
            Clipboard.SetText(bodyOnly ? Report.Body(DeviceDpi) : $"받는 사람: {FeedbackReport.Address}\r\n제목: {Report.Subject}\r\n\r\n{Report.Body(DeviceDpi)}");
            return true;
        }
        catch (ExternalException)
        {
            Tell("다른 프로그램이 클립보드를 쓰고 있습니다. 잠시 뒤 다시 눌러 주세요.");
            return false;
        }
    }

    private void Write(bool gmailPage)
    {
        var report = Report;
        if (report.Shortened(DeviceDpi) && !CopyText(bodyOnly: true)) return;
        if (!FeedbackReport.Open(gmailPage ? report.GmailLink(DeviceDpi) : report.MailLink(DeviceDpi)))
        {
            Tell(gmailPage ? "인터넷 브라우저를 열 수 없습니다. ‘내용 복사’를 눌러 주세요."
                : "이 PC에 메일 프로그램이 없습니다. ‘Gmail로 쓰기’나 ‘내용 복사’를 눌러 주세요.");
            return;
        }
        ShowFiles();
    }

    private void ShowFiles()
    {
        if (!Attaches) return;
        try
        {
            var chosen = $"{screenBox.Checked}{projectBox.Checked}{errorsBox.Checked}";
            if (collected is null || collectedFor != chosen || !Directory.Exists(collected))
                collected = Report.Collect(screenBox.Checked ? screen : null, projectBox.Checked ? project : null, errorsBox.Checked ? errors : null);
            collectedFor = chosen;
            if (collected is not null && !FeedbackReport.Open(collected)) Tell($"첨부할 파일: {collected}");
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ExternalException)
        {
            Tell("첨부할 파일을 준비하지 못했습니다. 메일은 그대로 보낼 수 있습니다.");
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var width = DesktopTheme.Px(this, BodyWidth);
        var inner = width - Body.Padding.Horizontal - Padding.Horizontal;
        question.MaximumSize = note.MaximumSize = new Size(inner, 0);
        frame.Padding = new Padding(DesktopTheme.Px(this, DesktopTheme.Space8));
        frame.MinimumSize = new Size(0, DesktopTheme.Px(this, 120));
        frame.Height = frame.MinimumSize.Height;
        note.MinimumSize = new Size(0, note.Font.Height * 2);
        FitHeight(width);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) screen?.Dispose();
        base.Dispose(disposing);
    }

    // One of a pair of equal choices, drawn like a pill button that stays filled while it is chosen.
    private sealed class ChoicePill : RadioButton
    {
        private bool hovered;

        internal ChoicePill()
        {
            Appearance = Appearance.Button;
            AutoSize = false;
            Height = DesktopTheme.ControlHeight;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; base.OnMouseLeave(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!DesktopTheme.CustomColors) { base.OnPaint(e); return; }
            e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Surface);
            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            DesktopTheme.Round(e.Graphics, bounds, bounds.Height / 2,
                Checked ? DesktopTheme.AccentTint : hovered ? DesktopTheme.Hover : DesktopTheme.Surface,
                Checked || hovered ? DesktopTheme.Accent : DesktopTheme.InputBorder);
            if (Focused && ShowFocusCues) DesktopTheme.FocusRing(e.Graphics, this, bounds);
            CenteredText.Draw(e.Graphics, Text, Checked ? DesktopTheme.Bold(this) : Font, bounds, Checked ? DesktopTheme.AccentText : DesktopTheme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
