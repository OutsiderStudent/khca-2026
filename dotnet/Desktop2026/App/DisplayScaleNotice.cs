using System.Globalization;

namespace Khcm.Desktop;

internal static class DisplayScaleNotice
{
    private const int SupportedDpi = 144;
    private const string Setting = "appearance.displayScaleNotice";
    internal static bool AutomatedSession { get; set; }

    internal static bool ShouldWarn(int dpi, bool automated) => dpi > SupportedDpi && !automated;

    internal static void Attach(Form workspace)
    {
        if (AutomatedSession) return;
        var lastDpi = 0;
        var showing = false;

        void Check()
        {
            if (workspace.IsDisposed || showing || workspace.DeviceDpi == lastDpi) return;
            var dpi = lastDpi = workspace.DeviceDpi;
            var recorded = AppSettings.Get(Setting);
            var dpiKey = dpi.ToString(CultureInfo.InvariantCulture);
            if (!ShouldWarn(dpi, AutomatedSession))
            {
                if (!string.IsNullOrEmpty(recorded)) AppSettings.Set(Setting, "");
                return;
            }
            if (recorded == dpiKey + ",1") return;

            var percent = (int)Math.Round(dpi * 100d / 96);
            var message = $"현재 화면 배율({percent}%)은 지원 범위(150% 이하)를 넘습니다. 일부 화면이 잘리거나 정상적으로 작동하지 않을 수 있습니다. Windows 설정에서 배율을 150% 이하로 낮추는 것을 권장합니다.";
            showing = true;
            try
            {
                using var dialog = new AppMessage.MessageDialog(message, "화면 배율", MessageBoxButtons.OK,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1, rememberLabel: "다시 표시하지 않음");
                dialog.ShowDialog(workspace);
                AppSettings.Set(Setting, dpiKey + (dialog.RememberChecked ? ",1" : ",0"));
            }
            finally { showing = false; }
            if (!workspace.IsDisposed && workspace.DeviceDpi != lastDpi) workspace.BeginInvoke(Check);
        }

        workspace.DpiChanged += (_, _) => workspace.BeginInvoke(Check);
        workspace.BeginInvoke(Check);
    }
}
