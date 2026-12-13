namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow
{
    // Run the newly created tab's command directly, even if its defaults raised a change event.
    private sealed class ExampleItem : ToolStripMenuItem
    {
        internal Action LoadHere { get; }

        internal ExampleItem(ToolStripMenuItem original, Action load) : base(original.Text)
        {
            Tag = original;
            ToolTipText = original.ToolTipText;
            LoadHere = load;
        }
    }

    private void ProtectExamples(Form owner, ToolStrip toolbar)
    {
        var examples = toolbar.Items.OfType<ToolStripDropDownItem>().FirstOrDefault(item => item.Text == "편람 예제");
        if (examples is null) return;
        var used = false;
        for (int i = 0; i < examples.DropDownItems.Count; i++)
        {
            if (examples.DropDownItems[i] is not ToolStripMenuItem original || original.HasDropDownItems) continue;
            var index = i;
            var proxy = new ExampleItem(original, () =>
            {
                used = true;
                original.PerformClick();
            });
            examples.DropDownItems.RemoveAt(i);
            examples.DropDownItems.Insert(i, proxy);
            proxy.Disposed += (_, _) => original.Dispose();
            proxy.Click += (_, _) =>
            {
                if (owner != ActiveAnalysis) return;
                if (used || openSources.ContainsKey(owner) ||
                    owner is IAnalysisDocument document && (document.IsDirty || document.DocumentPath != null))
                {
                    NewDocument();
                    if (ActiveAnalysis != owner && FindCommand("편람 예제") is ToolStripDropDownItem target &&
                        index < target.DropDownItems.Count && target.DropDownItems[index] is ExampleItem fresh)
                        fresh.LoadHere();
                    return;
                }
                proxy.LoadHere();
            };
        }
    }
}
