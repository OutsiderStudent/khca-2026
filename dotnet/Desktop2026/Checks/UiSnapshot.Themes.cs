using System.Text;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    // Changing the theme repaints open analyses in place. Going round all themes must give back every colour and size.
    private static async Task CheckThemes(WorkspaceWindow workspace, string folder, string name, StringBuilder log)
    {
        if (!DesktopTheme.CustomColors) return;
        var controls = DesktopTheme.Descendants(workspace).Where(control => !control.IsDisposed).ToArray();
        var colors = controls.Select(control => (Back: control.BackColor.ToArgb(), Fore: control.ForeColor.ToArgb())).ToArray();
        var combos = controls.OfType<ComboBox>().Where(combo => combo.IsHandleCreated).Select(combo => (Combo: combo, combo.Height)).ToArray();
        var wrong = new List<string>();
        try
        {
            foreach (var theme in new[] { ThemeName.Dark, ThemeName.Green, ThemeName.Navy, ThemeName.Black, ThemeName.Dark })
            {
                workspace.ChangeTheme(theme);
                await Task.Delay(200);
                if (theme is ThemeName.Dark or ThemeName.Green) Save(workspace, folder, $"theme-{theme}-{name}", log);
                wrong.AddRange(combos.Where(item => item.Combo.Height != item.Height).Select(item => $"{theme} 목록 상자 높이 {item.Height}→{item.Combo.Height}"));
                if (theme == ThemeName.Dark)
                    wrong.AddRange(DesktopTheme.Descendants(workspace).Where(control => control.Visible && control.BackColor.ToArgb() == Color.White.ToArgb())
                        .Select(control => $"다크에서 흰 바탕 {control.GetType().Name} {control.AccessibleName}"));
            }
        }
        finally { workspace.ChangeTheme(ThemeName.Purple); }
        await Task.Delay(200);
        for (var i = 0; i < controls.Length; i++)
        {
            if (controls[i].IsDisposed) continue;
            var now = (controls[i].BackColor.ToArgb(), controls[i].ForeColor.ToArgb());
            if (now != colors[i]) wrong.Add($"되돌린 색 {controls[i].GetType().Name} {controls[i].AccessibleName} {colors[i].Back:X8}/{colors[i].Fore:X8}→{now.Item1:X8}/{now.Item2:X8}");
        }
        if (wrong.Count > 0) throw new InvalidOperationException($"{name}: 테마 바꾸기 · {string.Join(" · ", wrong.Distinct().Take(12))}");
        log.AppendLine($"{name}: 테마 다섯 가지 왕복 확인 ({controls.Length}개, 목록 상자 {combos.Length}개)");
    }
}
