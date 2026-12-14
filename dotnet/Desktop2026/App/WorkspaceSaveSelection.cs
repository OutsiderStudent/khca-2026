using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal sealed class WorkspaceSaveSelection : ThemedDialog
{
    private readonly SaveList list = new()
    {
        CheckOnClick = true, Dock = DockStyle.Fill, HorizontalScrollbar = true, BorderStyle = BorderStyle.None,
        AccessibleName = "저장할 분석 탭",
    };
    private readonly CheckBox selectAll = new() { Text = "전체 선택", AutoSize = true, AutoCheck = false };
    private readonly RoundedButton confirm = DialogButton("저장하지 않고 닫기", DialogResult.OK, main: true);
    private bool updating;

    internal WorkspaceSaveSelection(IReadOnlyList<string> titles) : base("변경한 분석 저장")
    {
        ShowClose = true;
        Body.Controls.Add(new Label
        {
            Text = "저장할 탭을 선택하세요. 선택하지 않은 탭은 저장하지 않고 닫습니다.",
            AutoSize = true,
        });
        Body.Controls.Add(selectAll);
        foreach (var title in titles) list.Items.Add(title, isChecked: true);
        var frame = new RoundedGroupBox
        {
            Dock = DockStyle.Fill, Padding = new Padding(10, 4, 10, 0),
            Height = Math.Clamp(titles.Count * 32 + 20, 75, 270), Controls = { list },
        };
        Body.Controls.Add(frame);
        Buttons.Controls.Add(confirm);
        var cancel = DialogButton("취소", DialogResult.Cancel);
        Buttons.Controls.Add(cancel);
        AcceptButton = confirm;
        CancelButton = cancel;

        selectAll.Enabled = titles.Count > 0;
        selectAll.Click += (_, _) => SetAll(selectAll.CheckState != CheckState.Checked);
        list.SelectAllRequested += () => SetAll(true);
        list.ItemCheck += (_, e) =>
        {
            if (updating) return;
            var count = list.CheckedItems.Count + (e.NewValue == CheckState.Checked ? 1 : 0)
                - (e.CurrentValue == CheckState.Checked ? 1 : 0);
            UpdateSelection(count);
        };
        UpdateSelection(list.CheckedItems.Count);
    }

    internal IEnumerable<int> SelectedIndices => list.CheckedIndices.Cast<int>();

    private void SetAll(bool selected)
    {
        updating = true;
        list.BeginUpdate();
        try
        {
            for (var i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, selected);
        }
        finally
        {
            list.EndUpdate();
            updating = false;
        }
        UpdateSelection(list.CheckedItems.Count);
    }

    private void UpdateSelection(int count)
    {
        selectAll.CheckState = count == 0 ? CheckState.Unchecked :
            count == list.Items.Count ? CheckState.Checked : CheckState.Indeterminate;
        confirm.Text = count == 0 ? "저장하지 않고 닫기" : $"{count}개 저장 후 닫기";
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        list.UpdateRowHeight();
        FitHeight(DesktopTheme.Px(this, 520));
    }

    private sealed class SaveList : CheckedListBox
    {
        internal event Action? SelectAllRequested;

        protected override bool ProcessCmdKey(ref Message message, Keys keys)
        {
            if (keys != (Keys.Control | Keys.A)) return base.ProcessCmdKey(ref message, keys);
            SelectAllRequested?.Invoke();
            return true;
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            UpdateRowHeight();
        }

        // CheckedListBox derives its native height from the font and ignores ItemHeight assignments.
        internal void UpdateRowHeight() => SendMessage(Handle, 0x01A0, 0, DesktopTheme.Px(this, 32));

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessage(IntPtr window, int message, nint wParam, nint lParam);
    }
}
