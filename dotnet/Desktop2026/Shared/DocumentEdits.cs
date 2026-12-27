namespace Khcm.Desktop;

internal sealed class DocumentEdits
{
    private readonly List<DataGridView> grids = [];
    private bool changed;

    // Input that an analysis table has not taken over yet.
    internal Func<bool>? Pending { get; set; }
    internal bool IsDirty => changed || grids.Any(grid => grid.IsCurrentCellDirty) || Pending?.Invoke() == true;
    internal int Revision { get; private set; }
    internal event Action? Changed;

    internal void MarkChanged()
    {
        changed = true;
        Revision++;
        Changed?.Invoke();
    }
    internal void Reset(bool replaceInput = false)
    {
        changed = false;
        if (replaceInput) Revision++;
    }

    internal void Attach(Form form, Action save, params Control[] inputs)
    {
        foreach (var input in inputs)
        {
            switch (input)
            {
                case DataGridView grid:
                    grids.Add(grid);
                    grid.CellValueChanged += (_, _) => MarkChanged();
                    grid.CurrentCellDirtyStateChanged += (_, _) => { if (grid.IsCurrentCellDirty) Revision++; };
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
            var answer = AppMessage.AskToSaveChanges(form);
            if (answer == DialogResult.Yes) save();
            e.Cancel = answer == DialogResult.Cancel || answer == DialogResult.Yes && IsDirty;
        };
    }
}
