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
            var toggle = Member<ToggleSwitch>(roundabout, "bypassToggle");
            var choices = DesktopTheme.Descendants(roundabout)
                .Single(control => control.AccessibleName == "우회로 형식");
            var choiceButtons = choices.Controls.OfType<ButtonBase>().ToDictionary(button => button.Text);
            Require(choiceButtons.Keys.ToHashSet().SetEquals(["양보형", "비양보형"]),
                "The bypass selector offers both saved bypass types");
            var widthInputs = strip.Controls.OfType<TextBox>().Where(box => box.Visible &&
                box.AccessibleName is { } name && name.EndsWith("차로 폭 (m)", StringComparison.Ordinal));
            Require(!widthInputs.Any(), "차로폭 입력 행 없음");
            var expectedLanes = input.Approaches[0].EntryLanes;
            var pavement = typeof(LaneRoadStrip).GetProperty("Road", flags)!;
            geometry[4, 0].Value = "없음";
            foreach (var (captionText, bypass, state) in new[]
            {
                ("없음", RoundaboutBypass.None, "none"),
                ("양보형", RoundaboutBypass.Yield, "yield"),
                ("비양보형", RoundaboutBypass.Free, "free"),
            })
            {
                scroll.AutoScrollPosition = Point.Empty;
                if (bypass != RoundaboutBypass.None)
                {
                    toggle.Checked = true;
                    typeof(Control).GetMethod("OnClick", flags)!.Invoke(choiceButtons[captionText], [EventArgs.Empty]);
                }
                roundabout.Update();
                plan.Refresh();
                var visibleLegs = Member<(RoadArm Entry, RoadArm Exit, RoundaboutPlan.Leg Leg)[]>(plan, "arms");
                Require(toggle.Visible && toggle.Enabled && toggle.Checked == (bypass != RoundaboutBypass.None) &&
                    choices.Visible == toggle.Checked && Equals(geometry[4, 0].Value, captionText) &&
                    visibleLegs[0].Leg.Bypass == bypass, $"The {state} selector still updates the plan");

                // A bypass used to add another asphalt rectangle to this strip without adding a width editor.
                var roadBounds = (RectangleF)pavement.GetValue(strip)!;
                using var image = new Bitmap(strip.Width, strip.Height);
                using var pixels = Graphics.FromImage(image);
                using var paint = new PaintEventArgs(pixels, strip.ClientRectangle);
                typeof(LaneRoadStrip).GetMethod("OnPaint", flags)!.Invoke(strip, [paint]);
                // Sample just inside the top edge, above the lane markings. Antialiased
                // pavement pixels may blend with the selection highlight at high DPI.
                var y = (int)roadBounds.Top + 2;
                bool AsphaltAt(int x)
                {
                    var color = image.GetPixel(x, y);
                    return color.R < 85 && color.G < 150 && color.B < 170 && color.R < color.G && color.G < color.B;
                }
                var laneCenters = Enumerable.Range(0, expectedLanes)
                    .Select(lane => (int)(roadBounds.Left + roadBounds.Width * (lane + .5f) / expectedLanes)).ToArray();
                Require(laneCenters.All(AsphaltAt) &&
                    !Enumerable.Range((int)Math.Ceiling(roadBounds.Right), image.Width - (int)Math.Ceiling(roadBounds.Right))
                        .Any(AsphaltAt), $"Exactly {expectedLanes} entry lanes are painted for bypass {state} · " +
                    $"road {roadBounds}, lane centers {string.Join(", ", laneCenters.Select(x => image.GetPixel(x, y)))}");
                scroll.ScrollControlIntoView(strip);
                await capture($"roundabout-input-{dpi}-{width}-{type}-bypass-{state}");
            }
        }
        scroll.AutoScrollPosition = Point.Empty;

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
