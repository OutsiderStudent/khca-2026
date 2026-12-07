namespace Khcm.Desktop;

internal sealed class SurveyTimeEditor : ComboBox
{
    internal SurveyTimeEditor()
    {
        DropDownStyle = ComboBoxStyle.DropDown;
        MaxLength = 5;
        MaxDropDownItems = 8;
        Items.Add("");
        for (var hour = 0; hour < 24; hour++) Items.Add($"{hour:00}:00");
    }
}
