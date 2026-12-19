namespace Khcm.Desktop;

internal sealed class WorkspaceSaveSelection : ThemedDialog
{
    private readonly Panel frame = new() { Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly Label instructions = new()
    {
        Text = "저장할 탭을 선택하세요. 선택하지 않은 탭은 저장하지 않고 닫습니다.",
        AutoSize = true,
    };
    private readonly SaveList list = new()
    {
        CheckOnClick = true, Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.None,
        AccessibleName = "저장할 분석 탭",
    };
    private readonly CheckBox selectAll = new() { Text = "전체 선택", AutoSize = true, AutoCheck = false };
    private readonly RoundedButton confirm = DialogButton("저장하지 않고 닫기", DialogResult.OK, main: true);
    private readonly RoundedButton cancel = DialogButton("취소", DialogResult.Cancel);
    private bool updating;

    internal WorkspaceSaveSelection(IReadOnlyList<string> titles) : base("변경한 분석 저장")
    {
        ShowClose = true;
        Body.RowCount = 3;
        Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Body.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        Body.Controls.Add(instructions);
        Body.Controls.Add(selectAll);
        foreach (var title in titles) list.Items.Add(title, isChecked: true);
        frame.Controls.Add(list);
        frame.Paint += (_, e) => DesktopTheme.Round(e.Graphics,
            new Rectangle(0, 0, frame.Width - 1, frame.Height - 1),
            DesktopTheme.Px(frame, DesktopTheme.Radius), frame.BackColor,
            DesktopTheme.CustomColors ? DesktopTheme.Border : SystemColors.WindowText);
        Body.Controls.Add(frame);
        Buttons.Controls.Add(confirm);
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
        FitLayout();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        FitLayout();
    }

    private void FitLayout()
    {
        int Px(int value) => DesktopTheme.Px(this, value);
        var small = Px(DesktopTheme.Space4);
        var gap = Px(DesktopTheme.Space8);
        var inset = Px(DesktopTheme.Space16);
        var side = Px(DesktopTheme.Space24);
        Body.Padding = new Padding(side, inset, side, 0);
        FooterPadding = new Padding(side, inset, side, inset);
        instructions.Margin = new Padding(0, 0, 0, gap);
        selectAll.Margin = new Padding(gap, 0, 0, gap);
        selectAll.MinimumSize = new Size(0, Px(DesktopTheme.ControlHeight));
        frame.Padding = new Padding(gap, small, gap, small);
        Body.RowStyles[2].Height = Math.Min(list.Items.Count, 6) * list.ItemHeight + frame.Padding.Vertical;
        confirm.Height = cancel.Height = Px(DesktopTheme.ControlHeight);
        confirm.Margin = new Padding(gap, 0, 0, 0);
        FitHeight(Px(520));
    }

    private sealed class SaveList : CheckedListBox
    {
        internal event Action? SelectAllRequested;

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (!DesktopTheme.CustomColors)
            {
                base.OnDrawItem(e);
                return;
            }
            if (e.Index < 0 || e.Index >= Items.Count) return;

            var selected = Focused && (e.State & DrawItemState.Selected) != 0;
            using var fill = new SolidBrush(selected ? DesktopTheme.AccentTint : BackColor);
            e.Graphics.FillRectangle(fill, e.Bounds);
            var size = DesktopTheme.Px(this, DesktopTheme.Space16);
            var gap = DesktopTheme.Px(this, DesktopTheme.Space8);
            var glyph = new Rectangle(e.Bounds.Left, e.Bounds.Top + (e.Bounds.Height - size) / 2, size, size);
            DesktopTheme.PaintCheckBox(e.Graphics, this, glyph, GetItemCheckState(e.Index), selected);

            var textBounds = Rectangle.FromLTRB(glyph.Right + gap, e.Bounds.Top, e.Bounds.Right, e.Bounds.Bottom);
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), e.Font, textBounds,
                DesktopTheme.Text, TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            if (ShowFocusCues) e.DrawFocusRectangle();
        }

        protected override bool ProcessCmdKey(ref Message message, Keys keys)
        {
            if (keys != (Keys.Control | Keys.A)) return base.ProcessCmdKey(ref message, keys);
            SelectAllRequested?.Invoke();
            return true;
        }

        protected override void OnMeasureItem(MeasureItemEventArgs e)
        {
            base.OnMeasureItem(e);
            e.ItemHeight = ItemHeight;
        }

        public override int ItemHeight
        {
            get => DesktopTheme.Px(this, DesktopTheme.ControlHeight);
            set { }
        }
    }
}
