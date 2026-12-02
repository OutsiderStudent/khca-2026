namespace Khcm.Desktop;

internal sealed class DocumentEdits
{
    private readonly List<DataGridView> grids = [];
    private bool changed;

    internal bool IsDirty => changed || grids.Any(grid => grid.IsCurrentCellDirty);
    internal event Action? Changed;

    internal void MarkChanged()
    {
        changed = true;
        Changed?.Invoke();
    }
    internal void Reset() => changed = false;

    internal void Attach(Form form, Action save, params Control[] inputs)
    {
        foreach (var input in inputs)
        {
            switch (input)
            {
                case DataGridView grid:
                    grids.Add(grid);
                    grid.CellValueChanged += (_, _) => MarkChanged();
                    grid.UserAddedRow += (_, _) => MarkChanged();
                    grid.UserDeletedRow += (_, _) => MarkChanged();
                    break;
                case CheckBox check:
                    check.CheckedChanged += (_, _) => MarkChanged();
                    break;
                case NumericUpDown number:
                    number.ValueChanged += (_, _) => MarkChanged();
                    break;
                case ComboBox choice:
                    choice.SelectedIndexChanged += (_, _) => MarkChanged();
                    break;
                case TextBoxBase text:
                    text.TextChanged += (_, _) => MarkChanged();
                    break;
            }
        }
        form.FormClosing += (_, e) =>
        {
            if (e.Cancel || !IsDirty) return;
            var answer = AppMessage.Show(form, "변경한 입력값을 저장할까요?", Program.ProductName,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Yes) save();
            e.Cancel = answer == DialogResult.Cancel || answer == DialogResult.Yes && IsDirty;
        };
    }
}
