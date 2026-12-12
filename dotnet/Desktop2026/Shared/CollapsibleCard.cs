namespace Khcm.Desktop;

// A mode-dependent card stays in the normal layout when open. During a transition
// the host clips its height so the card's input layout can stay at its natural size.
internal sealed class CollapsibleCard : Panel
{
    private readonly Control card;
    private readonly MotionClock motion;
    private bool expanded = true;
    private int from;
    private int to;

    internal CollapsibleCard(Control card)
    {
        this.card = card;
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Margin = card.Margin;
        card.Margin = Padding.Empty;
        Controls.Add(card);
        motion = new MotionClock(UpdateHeight, animateTabs: true, owner: this);
        card.Enter += (_, _) => Settle();
        Disposed += (_, _) => motion.Dispose();
    }

    internal void SetExpanded(bool value, bool animate)
    {
        if (expanded == value)
        {
            if (!animate) Settle();
            return;
        }
        from = Visible ? Height : 0;
        expanded = value;
        card.Enabled = value;
        if (!animate || !MotionClock.Allowed || Parent?.IsHandleCreated != true || !MotionClock.IsOwnerActive(this))
        {
            Settle();
            return;
        }
        AutoSize = false;
        Height = Math.Max(1, from);
        Visible = true;
        to = expanded ? card.GetPreferredSize(new Size(ClientSize.Width, 0)).Height : 0;
        motion.Start(MotionClock.Normal);
        UpdateHeight();
    }

    private void UpdateHeight()
    {
        if (AutoSize) return;
        var progress = motion.At(MotionClock.Normal, 0, MotionClock.InOut);
        if (progress >= 1) Settle();
        else Height = Math.Max(1, (int)Math.Round(from + (to - from) * progress));
    }

    private void Settle()
    {
        Visible = expanded;
        AutoSize = true;
    }
}
