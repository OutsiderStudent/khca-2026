using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private Action<RoundaboutBypass, bool>? syncBypassEditor;
    private ToggleSwitch? bypassToggle;
    private readonly MotionToolTip bypassHints = new();
    private LaneRoadStrip? laneStrip;
    private LaneCountEditor? laneStepper;
    private Action<string>? showLaneTrafficWarning;
    private bool syncingLanes;
    private int? displayedLaneApproach;

    private Control BuildLaneCard()
    {
        var strip = laneStrip = new LaneRoadStrip(showLaneInputs: false) { MarkingStyle = RoadMarkingStyle.General };
        strip.SelectedLaneChanged += () => InputPlan.Invalidate();
        strip.LaneClicked += lane =>
        {
            if (ApproachIndex is int index) Guard(() => OpenLaneMarking(index, lane));
        };
        var stepper = laneStepper = new LaneCountEditor(strip, () => Step(-1), () => Step(1));
        void Step(int direction)
        {
            if (ApproachIndex is int index)
                Guard(() => ChangeLaneCount(index, Convert.ToInt32(geometry.Rows[index].Cells[1].Value) + direction));
        }
        var heading = BuildLaneHeading();
        var warning = new Label
        {
            AccessibleName = "허용 진입 차로 없음", Dock = DockStyle.Top, Height = 0,
            AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(4, 0, 4, 0), Visible = false,
            BackColor = DesktopTheme.CustomColors ? Color.FromArgb(0xFF, 0xF4, 0xE0) : SystemColors.Info,
        };
        var warningTarget = "";
        var warningStart = 0;
        MotionClock warningMotion = null!;
        void LayoutWarning()
        {
            var height = warningTarget.Length > 0 ? DesktopTheme.Px(warning, 32) : 0;
            var progress = warningMotion.At(MotionClock.Normal, 0, MotionClock.Out);
            warning.Height = (int)Math.Round(warningStart + (height - warningStart) * progress);
            warning.Visible = warningTarget.Length > 0 || warning.Height > 0;
            if (progress >= 1 && height == 0) warning.Text = "";
        }
        warningMotion = new MotionClock(LayoutWarning, animateTabs: true, owner: warning);
        warning.Disposed += (_, _) => warningMotion.Dispose();
        showLaneTrafficWarning = text =>
        {
            if (text == warningTarget) return;
            var visibilityChanged = (text.Length > 0) != (warningTarget.Length > 0);
            warningTarget = text;
            if (text.Length > 0) warning.Text = text;
            bypassHints.SetToolTip(warning, text);
            if (!visibilityChanged) return;
            warningStart = warning.Height;
            warningMotion.Start(MotionClock.Normal);
            LayoutWarning();
        };
        var body = InputStack();
        body.BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window;
        stepper.BackColor = strip.BackColor = body.BackColor;
        body.Controls.Add(heading);
        body.Controls.Add(warning);
        body.Controls.Add(stepper);
        var card = new RoundedGroupBox
        {
            Text = "차로 구성", AccessibleName = "차로 구성", InlineHeading = true, Dock = DockStyle.Top, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(DesktopTheme.CardPadding), Controls = { body },
        };
        var title = new Label
        {
            Name = "laneCardTitle", Text = card.Text, AutoSize = true, BackColor = body.BackColor,
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.AccentText : SystemColors.WindowText,
        };
        card.Controls.Add(title);
        title.BringToFront();
        card.Layout += (_, _) =>
        {
            title.Font = card.Font;
            title.Location = new Point(DesktopTheme.Px(card, 16), DesktopTheme.GroupTitleTop(card));
        };
        Control? viewport = null;
        void FitCardWidth(object? sender, EventArgs e)
        {
            if (viewport is null || viewport.ClientSize.Width <= 0) return;
            var width = viewport.ClientSize.Width - viewport.Padding.Horizontal;
            if (viewport is TableLayoutPanel table)
            {
                var column = table.GetColumn(card);
                var columns = table.GetColumnWidths();
                if (column >= 0 && column < columns.Length && columns[column] > 0)
                    width = Math.Min(width, columns[column]);
            }
            var maximum = new Size(Math.Max(1, width - card.Margin.Horizontal), 0);
            if (card.MaximumSize != maximum) card.MaximumSize = maximum;
        }
        card.ParentChanged += (_, _) =>
        {
            if (viewport is not null)
            {
                viewport.Layout -= FitCardWidth;
                viewport.ClientSizeChanged -= FitCardWidth;
            }
            viewport = card.Parent;
            if (viewport is not null)
            {
                viewport.Layout += FitCardWidth;
                viewport.ClientSizeChanged += FitCardWidth;
            }
            FitCardWidth(card, EventArgs.Empty);
        };
        card.SizeChanged += FitCardWidth;
        return card;
    }

    private Control BuildLaneHeading()
    {
        var header = new LaneCardHeading
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window, Margin = new Padding(0, 0, 0, DesktopTheme.Space8),
        };
        var enabled = bypassToggle = new ToggleSwitch { Boxed = true, Text = "우회로", AutoSize = true, Margin = Padding.Empty };
        var types = new FlowLayoutPanel
        {
            AutoSize = false, WrapContents = false, Margin = Padding.Empty, AccessibleName = "우회로 형식",
        };
        var yield = JunctionInputLayout.ChoiceCard(BypassTypes[(int)RoundaboutBypass.Yield]);
        var free = JunctionInputLayout.ChoiceCard(BypassTypes[(int)RoundaboutBypass.Free]);
        types.Controls.AddRange([yield, free]);
        types.Visible = false;
        header.Controls.AddRange([enabled, types]);

        var fitting = false;
        void FitHeading()
        {
            var available = header.ClientSize.Width;
            if (fitting || available <= 0) return;
            fitting = true;
            try
            {
                var gap = DesktopTheme.Px(header, DesktopTheme.Space8);
                var titleWidth = TextRenderer.MeasureText("차로 구성", header.Font).Width;
                var toggleSize = enabled.GetPreferredSize(Size.Empty);
                var typeSize = types.Visible ? types.GetPreferredSize(Size.Empty) : Size.Empty;
                var stacked = types.Visible && titleWidth + toggleSize.Width + typeSize.Width + 2 * gap > available;
                var rowHeight = Math.Max(DesktopTheme.Px(header, DesktopTheme.ControlHeight),
                    Math.Max(toggleSize.Height, stacked ? 0 : typeSize.Height));
                var typeWidth = Math.Min(available, typeSize.Width);
                var toggleRight = available - (types.Visible && !stacked ? typeWidth + gap : 0);
                var toggleLeft = Math.Max(0, toggleRight - toggleSize.Width);
                enabled.Location = new Point(toggleLeft, (rowHeight - toggleSize.Height) / 2);
                if (types.Visible)
                    types.SetBounds(available - typeWidth, stacked ? rowHeight + gap : (rowHeight - typeSize.Height) / 2,
                        typeWidth, typeSize.Height);
                var height = rowHeight + (stacked ? gap + typeSize.Height : 0);
                if (header.Height != height) header.Height = height;
            }
            finally { fitting = false; }
        }
        header.Layout += (_, _) => FitHeading();
        types.VisibleChanged += (_, _) => FitHeading();
        void FitHeight()
        {
            var height = DesktopTheme.Px(header, DesktopTheme.ControlHeight);
            enabled.MinimumSize = new Size(0, height);
            yield.MinimumSize = new Size(yield.MinimumSize.Width, height);
            free.MinimumSize = new Size(free.MinimumSize.Width, height);
            FitHeading();
        }
        header.DpiChangedAfterParent += (_, _) => FitHeight();
        FitHeight();
        enabled.CheckedChanged += (_, _) =>
        {
            if (syncingLanes || ApproachIndex is not int index) return;
            var requested = enabled.Checked ? RoundaboutBypass.Yield : RoundaboutBypass.None;
            if (requested == RoundaboutBypass.None && !ConfirmBypassOff(index))
            {
                UpdateLaneCard();
                return;
            }
            SetBypass(index, requested);
        };
        yield.CheckedChanged += (_, _) => SelectType(RoundaboutBypass.Yield, yield.Checked);
        free.CheckedChanged += (_, _) => SelectType(RoundaboutBypass.Free, free.Checked);
        void SelectType(RoundaboutBypass type, bool selected)
        {
            if (selected && !syncingLanes && enabled.Checked && ApproachIndex is int index)
                SetBypass(index, type);
        }
        syncBypassEditor = (type, entry) =>
        {
            enabled.Enabled = entry;
            enabled.Checked = type != RoundaboutBypass.None;
            types.Visible = enabled.Checked;
            types.Enabled = entry;
            yield.Checked = type == RoundaboutBypass.Yield;
            free.Checked = type == RoundaboutBypass.Free;
            bypassHints.ShowAlways = true;
            bypassHints.SetToolTip(enabled, entry ? null : "진출 전용 접근로에는 진입 우회로를 설정할 수 없습니다.");
        };
        return header;
    }

    // The card gives the heading its width. Only the row heights contribute
    // to the card's preferred size, regardless of the controls in the heading.
    private sealed class LaneCardHeading : Panel
    {
        public override Size GetPreferredSize(Size proposedSize) => new(0, Height);
    }

    private void SetBypass(int approach, RoundaboutBypass value) => geometry.Rows[approach].Cells[4].Value = BypassTypes[(int)value];

    private bool ConfirmBypassOff(int approach)
    {
        var bypass = movements[approach].Where(move => move.Bypass).ToArray();
        if (bypass.Length == 0) return true;
        const string caption = "우회전 우회로 끄기";
        const string explanation = "우회로를 끄면 해당 교통량을 같은 진출로의 회전부 우회전 교통량에 합산합니다. 입력은 프로젝트에 보존되며 다시 켜면 우회로에 적용됩니다.";
        var rows = LanesFor(approach);
        var missing = bypass.Where(move => move.Passenger + move.Heavy > 0 &&
            !AllowsDestination(rows, approach, move.Destination)).Select(move => move.Destination).Distinct().ToArray();
        if (missing.Length == 0 || rows.Length == 0)
            return AppMessage.Show(this, explanation + " 우회로를 끌까요?", caption,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        var targets = string.Join(", ", missing.Select(DirectionAt));
        var outside = rows.MaxBy(row => ((ValueTuple<DataGridViewRow, int>)row.Tag!).Item2)!;
        var laneNumber = ((ValueTuple<DataGridViewRow, int>)outside.Tag!).Item2 + 1;
        var choice = AppMessage.ChooseYesNoCancel(this, $"{KoreanParticle.Direction(targets)} 향하는 우회전 교통량을 받을 진입 차로가 없습니다.\n\n" +
            $"우회로를 끄면 해당 교통량을 같은 진출로의 회전부에 합산합니다. 차로 설정을 그대로 두면 기본 차로 배분을 적용합니다.\n" +
            "여기서 추가한 진출 방향은 우회로를 다시 켜도 유지됩니다.", caption,
            $"{laneNumber}차로에 {targets} 진출 추가(권장)", "차로 설정 그대로 두기");
        if (choice == DialogResult.Cancel) return false;
        if (choice == DialogResult.Yes)
        {
            foreach (var destination in missing)
                outside.Cells[destination == approach ? 3 : 4 + destination].Value = true;
        }
        return choice is DialogResult.Yes or DialogResult.No;
    }

    private static bool AllowsDestination(DataGridViewRow[] rows, int approach, int destination) =>
        rows.Any(row => row.Cells[destination == approach ? 3 : 4 + destination].Value is true);

    private void UpdateLaneTrafficWarning(int approach, bool bypassEnabled, DataGridViewRow[] rows)
    {
        if (showLaneTrafficWarning is null) return;
        string[] messages = movements[approach].Where(move => (!move.Bypass || !bypassEnabled) &&
            !MovementExcluded(approach, move.Destination)).GroupBy(move => move.Destination)
            .Where(group => !AllowsDestination(rows, approach, group.Key))
            .Select(group => (Destination: group.Key, Volume: group.Sum(move => move.Passenger + move.Heavy)))
            .Where(missing => missing.Volume > 0)
            .Select(missing => $"{KoreanParticle.Direction(ApproachLabel(missing.Destination))} 가는 교통량 {missing.Volume:#,##0.##}대/시를 받을 차로가 없습니다")
            .ToArray();
        var notice = messages.Length > 0 ? string.Join(" · ", messages) + " · 기본 차로 배분 적용" : "";
        if (movements[approach].GroupBy(m => m.Destination).Any(g => g.Any(m => m.Bypass) && g.Any(m => !m.Bypass)))
            notice = ("편람은 우회로 설치 시 우회전 전량을 우회교통으로 봄(식 11-13·11-17) " + notice).TrimEnd();
        showLaneTrafficWarning(notice);
    }

    private DataGridViewRow[] LanesFor(int approach) => lanes.Rows.Cast<DataGridViewRow>()
        .Where(row => row.Tag is (DataGridViewRow source, int _) && source.Index == approach).ToArray();

    private SignalTurn LaneMarking(int approach, DataGridViewRow lane)
    {
        var count = geometry.Rows.Count;
        var marking = lane.Cells[3].Value is true ? SignalTurn.UTurn : SignalTurn.None;
        for (var destination = 0; destination < count; destination++)
            if (destination != approach && lane.Cells[4 + destination].Value is true)
                marking |= DrawingTurn(approach, destination);
        return marking;
    }

    private void UpdateLaneCard()
    {
        if (syncingLanes || ApproachIndex is not int index || laneStrip is not { } strip || laneStepper is not { } stepper) return;
        syncingLanes = true;
        try
        {
            var source = geometry.Rows[index];
            var count = Convert.ToInt32(source.Cells[1].Value);
            var bypass = Array.IndexOf(BypassTypes, Convert.ToString(source.Cells[4].Value));
            var entry = !Equals(source.Cells[5].Value, Operations[(int)RoundaboutApproachOperation.ExitOnly]);
            syncBypassEditor?.Invoke(bypass > 0 ? (RoundaboutBypass)bypass : RoundaboutBypass.None, entry);
            var rows = LanesFor(index);
            UpdateLaneTrafficWarning(index, bypass > 0, rows);
            var settings = rows.Select(row => RoundaboutPlan.DiagramMarking(LaneMarking(index, row))).ToArray();
            var selected = lanes.Visible && lanes.CurrentRow?.Tag is (DataGridViewRow parent, int rowIndex) && parent.Index == index
                ? rowIndex : displayedLaneApproach == index ? strip.SelectedIndex : 0;
            displayedLaneApproach = index;
            strip.SetLanes(settings, Math.Clamp(selected, 0, Math.Max(0, rows.Length - 1)), ApproachLabel(index), rows, -1, 2);
            var exits = Enumerable.Range(0, geometry.Rows.Count).Where(exit => exit != index).ToArray();
            strip.SetDetails(rows.Select(row =>
            {
                var custom = exits.GroupBy(exit => DrawingTurn(index, exit))
                    .Any(group => group.Select(exit => row.Cells[4 + exit].Value is true).Distinct().Count() > 1);
                return custom ? string.Join(", ", exits.Where(exit => row.Cells[4 + exit].Value is true).Select(ApproachLabel)) : null;
            }).ToArray());
            stepper.SetCount(count, 1, available: entry, canIncrease: count == 1 && kind.SelectedIndex == (int)RoundaboutForm.TwoLanes);
        }
        finally { syncingLanes = false; }
    }
}
