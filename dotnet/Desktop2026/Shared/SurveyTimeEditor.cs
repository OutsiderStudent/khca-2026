using System.Globalization;

namespace Khcm.Desktop;

internal sealed class SurveyTimeEditor : ComboBox
{
    internal SurveyTimeEditor(bool allowBlank = true)
    {
        DropDownStyle = ComboBoxStyle.DropDown;
        MaxLength = 11;
        MaxDropDownItems = 8;
        if (allowBlank) Items.Add("");
        for (var hour = 0; hour < 24; hour++) Items.Add(Display(new TimeOnly(hour, 0)));
    }

    protected override void OnSelectionChangeCommitted(EventArgs e)
    {
        base.OnSelectionChangeCommitted(e);
        ClearHighlightAfterNativeMessage(allowFocus: true);
    }

    protected override void OnLeave(EventArgs e)
    {
        base.OnLeave(e);
        ClearHighlightAfterNativeMessage(allowFocus: false);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible) ClearHighlightAfterNativeMessage(allowFocus: false);
    }

    private void ClearHighlightAfterNativeMessage(bool allowFocus)
    {
        if (!IsHandleCreated) return;
        BeginInvoke(() =>
        {
            if (IsDisposed || (!allowFocus && ContainsFocus)) return;
            Select(Text.Length, 0);
            NativeChrome.ClearComboEditSelection(this, Text.Length);
        });
    }

    internal static string Display(TimeOnly? time)
    {
        if (time is not { } start) return "";
        var end = start == new TimeOnly(23, 0) ? "24:00" : start.AddHours(1).ToString("HH:mm", CultureInfo.InvariantCulture);
        return $"{start.ToString("HH:mm", CultureInfo.InvariantCulture)}~{end}";
    }

    internal static bool TryReadStart(string text, out TimeOnly start)
    {
        var parts = text.Trim().Split('~', StringSplitOptions.TrimEntries);
        if (!TimeOnly.TryParseExact(parts[0], "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out start))
            return false;
        // Existing files store a start time. Accept the equivalent one-hour display without adding a field.
        return parts.Length == 1 || parts.Length == 2 && parts[1] == Display(start)[6..];
    }
}
