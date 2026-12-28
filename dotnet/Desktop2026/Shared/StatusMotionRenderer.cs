namespace Khcm.Desktop;

internal sealed class StatusMotionRenderer : ToolStripSystemRenderer
{
    private sealed class Message(ToolStripStatusLabel item)
    {
        internal string Current = item.Text ?? "";
        internal string? Previous;
    }

    private readonly Dictionary<ToolStripStatusLabel, Message> messages = new();
    private MotionClock? motion;

    internal StatusMotionRenderer(StatusStrip status)
    {
        foreach (var item in status.Items.OfType<ToolStripStatusLabel>()) Track(item);
        status.ItemAdded += (_, e) => { if (e.Item is ToolStripStatusLabel item) Track(item); };
        status.ItemRemoved += (_, e) =>
        {
            if (e.Item is ToolStripStatusLabel item && messages.Remove(item))
                item.TextChanged -= OnMessageChanged;
        };
        status.Disposed += (_, _) =>
        {
            motion?.Dispose();
            foreach (var item in messages.Keys) item.TextChanged -= OnMessageChanged;
            messages.Clear();
        };

        void Track(ToolStripStatusLabel item)
        {
            if (item.IsLink || !messages.TryAdd(item, new Message(item))) return;
            item.TextChanged += OnMessageChanged;
        }

        void OnMessageChanged(object? sender, EventArgs e)
        {
            if (sender is not ToolStripStatusLabel item || !messages.TryGetValue(item, out var message)) return;
            message.Previous = message.Current;
            message.Current = item.Text ?? "";
            if (!status.Visible || !MotionClock.Allowed)
            {
                message.Previous = null;
                return;
            }
            motion ??= new MotionClock(status.Invalidate, animateTabs: true, owner: status);
            motion.Start(MotionClock.Short);
        }
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        CenteredText.Lower(e);
        if (e.Item is ToolStripStatusLabel item && messages.TryGetValue(item, out var message) &&
            message.Previous is { } previous && motion?.At(MotionClock.Short, 0, MotionClock.Out) is < 1 and var progress)
        {
            var tint = e.TextColor;
            var background = item.BackColor;
            base.OnRenderItemText(new ToolStripItemTextRenderEventArgs(e.Graphics, item, previous,
                e.TextRectangle, DesktopTheme.Blend(tint, background, progress), e.TextFont, e.TextFormat));
            e.TextColor = DesktopTheme.Blend(background, tint, progress);
        }
        else if (e.Item is ToolStripStatusLabel label && messages.TryGetValue(label, out var finished))
        {
            finished.Previous = null;
        }
        base.OnRenderItemText(e);
    }
}
