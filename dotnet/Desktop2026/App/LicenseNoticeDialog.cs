namespace Khcm.Desktop;

internal sealed class LicenseNoticeDialog : ThemedDialog
{
    internal LicenseNoticeDialog(string text) : base("제3자 고지 (라이선스)")
    {
        ShowClose = true;
        ClientSize = new Size(664, 512);
        Body.AutoSize = false;
        Body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var notice = new RichTextBox
        {
            Text = text, ReadOnly = true, DetectUrls = false, WordWrap = true,
            AccessibleName = "제3자 구성요소와 라이선스 고지",
            BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window,
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText,
            BorderStyle = BorderStyle.None, Dock = DockStyle.Fill,
            ScrollBars = RichTextBoxScrollBars.Vertical,
        };
        Body.Controls.Add(notice, 0, 0);
        var close = DialogButton("닫기", DialogResult.OK, main: true);
        Buttons.Controls.Add(close);
        AcceptButton = CancelButton = close;
        ActiveControl = close;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var available = Screen.FromControl(Owner ?? this).WorkingArea.Size;
        var margin = DesktopTheme.Px(this, 32);
        Size = new Size(Math.Min(Width, available.Width - margin), Math.Min(Height, available.Height - margin));
    }
}
