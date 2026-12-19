using System.Globalization;

namespace Khcm.Desktop;

internal sealed class SurveyTimeEditor : ComboBox
{
    internal SurveyTimeEditor(bool allowBlank = true, bool quarterHourChoices = false)
    {
        DropDownStyle = ComboBoxStyle.DropDown;
        MaxLength = 11;
        MaxDropDownItems = 8;
        if (allowBlank) Items.Add("");
        var increment = quarterHourChoices ? 15 : 60;
        for (var minute = 0; minute < 24 * 60; minute += increment)
            Items.Add(Display(new TimeOnly(minute / 60, minute % 60)));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ClearInitialHighlight();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (!ContainsFocus) ClearInitialHighlight();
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
        if (Visible) ClearInitialHighlight();
        else Application.Idle -= ClearHighlightOnIdle;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (!ContainsFocus) ClearHighlightAfterNativeMessage(allowFocus: false);
    }

    protected override void WndProc(ref Message message)
    {
        const int wmSize = 0x0005;
        const int wmWindowPosChanged = 0x0047;
        base.WndProc(ref message);
        // The native editable combo can select its text again during a resize.
        if (message.Msg is wmSize or wmWindowPosChanged)
            ClearHighlight(allowFocus: false);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Application.Idle -= ClearHighlightOnIdle;
        base.Dispose(disposing);
    }

    private void ClearInitialHighlight()
    {
        if (!IsHandleCreated || !Visible) return;
        ClearHighlightAfterNativeMessage(allowFocus: false);
        // The first window layout can restore the selection after the posted callback.
        Application.Idle -= ClearHighlightOnIdle;
        Application.Idle += ClearHighlightOnIdle;
    }

    private void ClearHighlightOnIdle(object? sender, EventArgs e)
    {
        Application.Idle -= ClearHighlightOnIdle;
        ClearHighlight(allowFocus: false);
    }

    private void ClearHighlightAfterNativeMessage(bool allowFocus)
    {
        if (IsHandleCreated) BeginInvoke(() => ClearHighlight(allowFocus));
    }

    private void ClearHighlight(bool allowFocus)
    {
        if (IsDisposed || !IsHandleCreated || !Visible || (!allowFocus && ContainsFocus) || SelectionLength == 0)
            return;
        var caret = Text.Length;
        Select(caret, 0);
        NativeChrome.ClearComboEditSelection(this, caret);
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
