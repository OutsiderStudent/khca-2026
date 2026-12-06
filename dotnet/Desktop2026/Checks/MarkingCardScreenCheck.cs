using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class MarkingCardScreenCheck
{
    internal static void Capture(WorkspaceWindow workspace, string folder)
    {
        Directory.CreateDirectory(folder);
        workspace.WindowState = FormWindowState.Normal;
        workspace.Location = Screen.FromControl(workspace).WorkingArea.Location;
        Cursor.Position = workspace.PointToScreen(new Point(4, 4));
        foreach (var size in new[] { new Size(1024, 720), new Size(1280, 800) })
        {
            workspace.Size = size;
            foreach (var (_, name, open) in workspace.SnapshotTargets().Where(target =>
                         target.Name is nameof(SignalWindow) or nameof(UnsignalizedWindow) or nameof(RoundaboutWindow)))
            {
                open();
                Application.DoEvents();
                var output = Path.Combine(folder, $"{size.Width}x{size.Height}", name);
                Directory.CreateDirectory(output);
                var choices = name == nameof(UnsignalizedWindow)
                    ? LaneMarkingDialog.StandardChoices
                    : [SignalTurn.UTurn | SignalTurn.Left, SignalTurn.UTurn, ..LaneMarkingDialog.StandardChoices];

                using var host = new ThemedDialog("차로 구성") { ClientSize = new Size(820, 150) };
                using var card = new LaneRoadStrip(showLaneInputs: false) { Width = 796, Dock = DockStyle.None, Location = new Point(12, 50) };
                card.SetMarkings(choices, "SB");
                if (name == nameof(RoundaboutWindow)) card.SetDetails("비양보", []);
                host.Controls.Add(card);
                host.Controls.SetChildIndex(card, 0);
                CaptureDialog(host, () =>
                {
                    Save(workspace.Bounds, "lane-card.png");
                    if (size.Width == 1280)
                        Save(card.RectangleToScreen(card.ClientRectangle), "lane-card-region.png");
                });

                using var picker = new LaneMarkingDialog("SB", 1, 0, false, choices, _ => SignalTurn.Right, (_, _) => { },
                    columns: name == nameof(UnsignalizedWindow) ? 4 : 5);
                CaptureDialog(picker, () =>
                {
                    Save(workspace.Bounds, "picker.png");
                    if (size.Width != 1280) return;
                    var buttons = DesktopTheme.Descendants(picker).Where(control =>
                        control.Parent is FlowLayoutPanel && control.AccessibleRole == AccessibleRole.PushButton &&
                        control.AccessibleName is { Length: >= 2 } label && char.IsAsciiDigit(label[0])).ToArray();
                    if (buttons.Length != choices.Length + 1) throw new InvalidOperationException($"노면표시 카드 수: {name}, {buttons.Length}");
                    foreach (var button in buttons)
                    {
                        // Match each picture by the same numeric shortcut. Crop only its painted road, above the text.
                        var crop = Rectangle.FromLTRB((int)Math.Ceiling(button.Width * .3), 8,
                            (int)Math.Floor(button.Width * .7), button.Height - button.Font.Height - 12);
                        Save(button.RectangleToScreen(crop), $"picker-region-{button.AccessibleName![0]}.png");
                    }
                });

                void CaptureDialog(Form dialog, Action capture)
                {
                    dialog.StartPosition = FormStartPosition.CenterParent;
                    using var timer = new System.Windows.Forms.Timer { Interval = 180 };
                    Exception? failure = null;
                    timer.Tick += (_, _) =>
                    {
                        timer.Stop();
                        try { capture(); }
                        catch (Exception error) { failure = error; }
                        finally { dialog.Close(); }
                    };
                    timer.Start();
                    dialog.ShowDialog(workspace);
                    if (failure is not null) throw new InvalidOperationException(name, failure);
                }

                void Save(Rectangle area, string file)
                {
                    if (!Screen.FromControl(workspace).Bounds.Contains(area))
                        throw new InvalidOperationException($"Windows 화면 밖 캡처 영역: {area}");
                    using var image = new Bitmap(area.Width, area.Height);
                    using var graphics = Graphics.FromImage(image);
                    graphics.CopyFromScreen(area.Location, Point.Empty, area.Size);
                    image.Save(Path.Combine(output, file));
                }
            }
        }
    }
}
