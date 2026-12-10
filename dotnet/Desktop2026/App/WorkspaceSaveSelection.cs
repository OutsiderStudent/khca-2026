namespace Khcm.Desktop;

internal sealed class WorkspaceSaveSelection : ThemedDialog
{
    private readonly CheckedListBox list = new()
    {
        CheckOnClick = true, Dock = DockStyle.Fill, HorizontalScrollbar = true,
        AccessibleName = "저장할 분석 탭",
    };

    internal WorkspaceSaveSelection(IReadOnlyList<string> titles) : base("변경한 분석 저장")
    {
        ShowClose = true;
        Body.Controls.Add(new Label
        {
            Text = "저장할 탭을 선택하세요. 선택하지 않은 탭은 저장하지 않고 닫습니다.",
            AutoSize = true,
        });
        foreach (var title in titles) list.Items.Add(title, isChecked: true);
        list.Height = Math.Clamp(titles.Count * (list.ItemHeight + 2) + 8, 75, 270);
        Body.Controls.Add(list);
        var confirm = DialogButton("계속", DialogResult.OK, main: true);
        var cancel = DialogButton("취소", DialogResult.Cancel);
        Buttons.Controls.Add(confirm);
        Buttons.Controls.Add(cancel);
        AcceptButton = confirm;
        CancelButton = cancel;
    }

    internal IEnumerable<int> SelectedIndices => list.CheckedIndices.Cast<int>();

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        FitHeight(DesktopTheme.Px(this, 520));
    }
}
