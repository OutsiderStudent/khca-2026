using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Khcm.Desktop;

// The service key of the user for the public data portal, kept for this Windows user only.
internal static class TransitCardKey
{
    private const string Setting = "transit.cardKey";

    internal static string Read()
    {
        try
        {
            return AppSettings.Get(Setting) is { Length: > 0 } saved
                ? Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(saved), null, DataProtectionScope.CurrentUser)) : "";
        }
        catch (Exception error) when (error is CryptographicException or FormatException) { return ""; }
    }

    internal static void Save(string key) => AppSettings.Set(Setting, key.Length == 0 ? ""
        : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser)));
}

internal sealed class TransitCardKeyDialog : ThemedDialog
{
    private static readonly (string Name, string Page)[] Services =
        [("노선별 차내 재차인원", "15142063"), ("버스노선", "15142030"), ("노선별 경유 정류장별 이용량", "15142057")];
    private readonly TextBox key = new() { UseSystemPasswordChar = true, MaxLength = 300, AccessibleName = "인증키" };

    internal TransitCardKeyDialog() : base("공공데이터포털 인증키")
    {
        ShowClose = true;
        key.Text = TransitCardKey.Read();
        foreach (var text in new[] { "공공데이터포털(data.go.kr)에 로그인해 아래 세 자료를 각각 활용신청하세요.", "인증키는 세 자료에 같은 것 하나만 넣습니다(마이페이지의 일반 인증키)." })
            Body.Controls.Add(new Label { AutoSize = true, UseMnemonic = false, Margin = new Padding(0, 0, 0, 8), Text = text });
        foreach (var (name, page) in Services)
        {
            var link = new LinkLabel { Text = name, AutoSize = true, Margin = new Padding(0, 0, 0, 8), LinkColor = DesktopTheme.AccentText };
            link.LinkClicked += (_, _) =>
            {
                try { Process.Start(new ProcessStartInfo($"https://www.data.go.kr/data/{page}/openapi.do") { UseShellExecute = true })?.Dispose(); }
                catch (System.ComponentModel.Win32Exception) { }
            };
            Body.Controls.Add(link);
        }
        var field = new ReferenceField("인증키", key, 0) { Margin = new Padding(0, 4, 0, 4) };
        field.SetSupportingMessage("이 컴퓨터에 암호화해 저장합니다. 분석 파일에는 들어가지 않습니다.");
        Body.Controls.Add(field);
        var save = DialogButton("저장", DialogResult.OK, main: true);
        save.Click += (_, _) => TransitCardKey.Save(key.Text.Trim());
        var cancel = DialogButton("취소", DialogResult.Cancel);
        Buttons.Controls.AddRange([save, cancel]);
        AcceptButton = save;
        CancelButton = cancel;
        ActiveControl = key;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        FitHeight(DesktopTheme.Px(this, 520));
    }
}
