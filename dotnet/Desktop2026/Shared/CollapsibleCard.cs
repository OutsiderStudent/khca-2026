namespace Khcm.Desktop;

// A mode-dependent card participates in layout only when it is visible.
internal sealed class CollapsibleCard : Panel
{
    private readonly Control card;

    internal CollapsibleCard(Control card)
    {
        this.card = card;
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Margin = card.Margin;
        card.Margin = Padding.Empty;
        Controls.Add(card);
    }

    internal void SetExpanded(bool value)
    {
        card.Enabled = value;
        Visible = value;
    }
}
