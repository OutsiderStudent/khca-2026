using System.Drawing.Drawing2D;
using System.Reflection;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task CaptureRoundaboutInput(RoundaboutWindow roundabout, int dpi, int width,
        Func<string, Task> capture)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var load = typeof(RoundaboutWindow).GetMethod("LoadInput", flags)!;
        var plan = Member<RoundaboutPlan>(roundabout, "InputPlan");
        var tabs = Member<TabControl>(roundabout, "tabs");
        var field = Member<ComboBox>(roundabout, "circulation");
        var scroll = roundabout.Controls.Find("roundaboutInputScroll", true).OfType<Panel>().Single();
        var badgeBounds = typeof(RoundaboutPlan).GetMethod("BadgeBounds", flags)!;
        var steppers = typeof(RoundaboutPlan).GetMethod("StepperBounds", flags)!;
        var addButtons = typeof(RoundaboutPlan).GetMethod("AddButtons", flags)!;
        foreach (var (example, type) in new[] { (1, "single"), (2, "double") })
        {
            var input = RoundaboutExamples.Load(example);
            load.Invoke(roundabout, [input, null, false]);
            tabs.SelectedIndex = 0;
            scroll.AutoScrollPosition = Point.Empty;
            var geometry = Member<DataGridView>(roundabout, "geometry");
            geometry[4, 0].Value = "양보형";
            roundabout.Update();
            plan.Refresh();
            var arms = Member<(RoadArm Entry, RoadArm Exit, RoundaboutPlan.Leg Leg)[]>(plan, "arms");
            var additions = ((IEnumerable<(RoundaboutBearing Bearing, RectangleF Bounds)>)addButtons.Invoke(plan, null)!)
                .Select(item => item.Bounds).ToArray();
            var controls = new List<RectangleF>();
            using var road = new Region();
            road.MakeEmpty();
            foreach (var (entry, exit, _) in arms)
            {
                using var polygon = new GraphicsPath();
                polygon.AddPolygon([entry.Map(-entry.InboundWidth, entry.Junction), entry.Map(-entry.InboundWidth, entry.End),
                    exit.Map(exit.OutboundWidth, exit.End), exit.Map(exit.OutboundWidth, exit.Junction)]);
                road.Union(polygon);
            }
            for (var i = 0; i < arms.Length; i++)
            {
                var arm = arms[i].Entry;
                if (Math.Min(Math.Abs(arm.Outward.X), Math.Abs(arm.Outward.Y)) > .001f) continue;
                var badge = (RectangleF)badgeBounds.Invoke(plan, [i])!;
                var buttons = ((RectangleF Minus, RectangleF Plus))steppers.Invoke(plan, [i])!;
                foreach (var bounds in new[] { badge, buttons.Minus, buttons.Plus })
                {
                    Require(plan.ClientRectangle.Contains(Rectangle.Round(bounds)), $"Control outside the plan at {dpi} DPI: {bounds}");
                    Require(!road.IsVisible(bounds), $"Approach control overlaps pavement at {dpi} DPI: {bounds}");
                    Require(!controls.Concat(additions).Any(other => other.IntersectsWith(bounds)),
                        $"Approach control overlaps a button at {dpi} DPI: {bounds}");
                    controls.Add(bounds);
                }
            }
            Require(controls.Count == 12, "The four cardinal names and their lane buttons are present");
            if (example == 1) Require(!field.Enabled && field.Text == "1", "Single-lane circulation stays fixed at one");
            var caption = ReferenceField.Of(field).Controls.OfType<Label>().Single();
            var labelWidth = TextRenderer.MeasureText(caption.Text, caption.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            if (width == 1280) Require(labelWidth + caption.Padding.Horizontal <= caption.ClientSize.Width,
                "The circulation caption fits one line in the wide layout");
            await capture($"roundabout-input-{dpi}-{width}-{type}-plan");

            var strip = Member<LaneRoadStrip>(roundabout, "laneStrip");
            var bypass = DesktopTheme.Descendants(strip).OfType<ToggleSwitch>().Single();
            var choice = DesktopTheme.Descendants(strip).OfType<ComboBox>().Single();
            scroll.ScrollControlIntoView(strip);
            Require(bypass.Checked && choice.Visible && choice.Width == strip.BypassLaneWidth,
                "The bypass dropdown matches the bypass lane card");
            Require(!bypass.Bounds.IntersectsWith(choice.Bounds), "Bypass toggle and dropdown do not overlap");
            var widthInput = DesktopTheme.Descendants(strip).OfType<TextBox>().First(box => box.AccessibleName == "1차로 폭 (m)");
            var inputCenterY = widthInput.PointToScreen(new Point(0, widthInput.Height / 2)).Y;
            var bypassCenterY = bypass.PointToScreen(new Point(0, bypass.Height / 2)).Y;
            await capture($"roundabout-input-{dpi}-{width}-{type}-bypass");
            Require(Math.Abs(inputCenterY - bypassCenterY) <= strip.LogicalToDeviceUnits(2),
                $"Width input center {inputCenterY}; bypass toggle center {bypassCenterY}; strip width {strip.Width} ({dpi} DPI, {width}, {type})");
        }
        scroll.AutoScrollPosition = Point.Empty;

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
