using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private bool refreshingApproach;
    private int? trafficOrigin;
    private int? ApproachIndex { get; set; }

    private void ConfigureTraffic()
    {
        FacilityInputLayout.InputGrid(traffic);
        traffic.SelectionMode = DataGridViewSelectionMode.CellSelect;
        // The movement meaning belongs to the column title. Over a cell it would cover the value being entered.
        traffic.ShowCellToolTips = false;
        var tips = new MotionToolTip();
        traffic.Disposed += (_, _) => tips.Dispose();
        traffic.CellMouseEnter += (_, e) => tips.SetToolTip(traffic, e.ColumnIndex < 0 ? null
            : e.RowIndex < 0 || traffic.Columns[e.ColumnIndex].ReadOnly ? traffic.Columns[e.ColumnIndex].ToolTipText
            : traffic[e.ColumnIndex, e.RowIndex].ErrorText);
        traffic.CellMouseLeave += (_, _) => tips.SetToolTip(traffic, null);
        traffic.CellValueChanged += (_, e) =>
        {
            if (refreshingApproach || trafficOrigin is not int origin || e.RowIndex < 0 || e.ColumnIndex < 0 ||
                traffic.Rows.Count != 2 || traffic.Columns[e.ColumnIndex].Tag is not ValueTuple<int, bool> key) return;
            for (var row = 0; row < 2; row++)
            {
                var text = Convert.ToString(traffic[e.ColumnIndex, row].Value);
                if (VolumeEntryGrid.Problem(text) is null) invalidVolumes.Remove((origin, key.Item1, key.Item2, row));
                else invalidVolumes[(origin, key.Item1, key.Item2, row)] = text!;
            }
            var passenger = ParseVolume(traffic[e.ColumnIndex, 0].Value);
            var heavy = ParseVolume(traffic[e.ColumnIndex, 1].Value);
            var entries = movements[origin];
            var index = entries.FindIndex(move => (move.Destination, move.Bypass) == key);
            if (passenger is null && heavy is null)
            {
                if (index >= 0) entries.RemoveAt(index);
            }
            else
            {
                var movement = new RoundaboutMovement(key.Item1, passenger ?? 0, heavy ?? 0, key.Item2);
                if (index >= 0) entries[index] = movement;
                else entries.Add(movement);
            }
            edits.MarkChanged();
            UpdateLaneCard();
        };
    }

    // Text that is not a volume stays in its cell and blocks the analysis. It must never hold the focus: a grid that
    // cancels its own validation keeps the focus from every other document and the program stops responding.
    private readonly Dictionary<(int Origin, int Destination, bool Bypass, int Row), string> invalidVolumes = [];

    private void CheckVolumes()
    {
        if (invalidVolumes.Count == 0) return;
        var (origin, destination, bypass, row) = invalidVolumes.Keys.OrderBy(key => key.Origin).ThenBy(key => key.Row).First();
        var movement = bypass ? "우회전(우회로)" : MovementColumn(origin, destination).Title;
        var approach = ApproachLabel(origin);
        if (!approach.Contains("접근로", StringComparison.Ordinal)) approach += " 접근로";
        throw new InvalidDataException(
            $"{approach} {movement} {(row == 0 ? "승용차" : "중차량")} 교통량에 0 이상의 숫자를 입력하세요.");
    }

    private static double? ParseVolume(object? value) =>
        double.TryParse(Convert.ToString(value), NumberStyles.Float | NumberStyles.AllowThousands,
            CultureInfo.CurrentCulture, out var number) && double.IsFinite(number) && number >= 0 ? number : null;

    private bool SelectApproach(int index)
    {
        if (index < 0 || index >= geometry.Rows.Count || !traffic.EndEdit() || !geometry.EndEdit() || !lanes.EndEdit())
            return false;
        ApproachIndex = index;
        RefreshApproachEditors();
        InputPlan.Invalidate();
        return true;
    }

    private string ApproachLabel(int index)
    {
        var direction = DirectionAt(index);
        var label = Convert.ToString(geometry.Rows[index].Cells[0].Value);
        return DisplayApproach(direction, label);
    }

    private static string DisplayApproach(string direction, string? label)
    {
        label = label?.Trim();
        if (string.IsNullOrEmpty(label) || label == direction) return direction;
        var suffix = $" ({direction})";
        if (label.EndsWith(suffix, StringComparison.Ordinal)) label = label[..^suffix.Length];
        else
        {
            const string legacyPrefix = "접근로 ";
            var legacySuffix = label.LastIndexOf(" (", StringComparison.Ordinal);
            if (label.StartsWith(legacyPrefix, StringComparison.Ordinal) && legacySuffix > legacyPrefix.Length &&
                int.TryParse(label.AsSpan(legacyPrefix.Length, legacySuffix - legacyPrefix.Length), out _) &&
                label[(legacySuffix + 2)..] is "북)" or "동)" or "남)" or "서)")
                label = label[..legacySuffix];
        }
        return label.StartsWith($"{direction} · ", StringComparison.Ordinal) ? label : $"{direction} · {label}";
    }

    private void RefreshApproachEditors()
    {
        if (refreshingApproach || geometry.Rows.Count != movements.Count || !traffic.EndEdit()) return;
        refreshingApproach = true;
        try
        {
            var count = geometry.Rows.Count;
            SyncApproachTabs();
            UpdateRoadCard();
            if (trafficOrigin != ApproachIndex) FilterLaneRows();
            for (var i = 0; i < count; i++) lanes.Columns[4 + i].ToolTipText = ApproachLabel(i);
            var selected = traffic.CurrentCell?.OwningColumn.Tag;
            var vehicle = traffic.CurrentCell?.RowIndex ?? 0;
            trafficOrigin = ApproachIndex;
            traffic.Rows.Clear();
            traffic.Columns.Clear();
            if (trafficOrigin is not int origin) return;
            var entries = movements[origin];
            var bypassExit = (origin + count - 1) % count;
            var bypassEnabled = !Equals(geometry.Rows[origin].Cells[4].Value, BypassTypes[0]);
            foreach (var destination in Enumerable.Range(0, count).Where(destination => destination != origin)
                         .OrderBy(destination => MovementColumn(origin, destination).Order).ThenBy(destination => BearingAt(destination)))
            {
                var routes = entries.Where(move => move.Destination == destination).ToArray();
                var diverted = destination == bypassExit &&
                    (routes.Length == 0 ? bypassEnabled : routes.All(move => move.Bypass));
                Add(destination, diverted);
                if (!diverted && routes.Any(move => move.Bypass)) Add(destination, true);
            }
            if (LanesFor(origin).Any(lane => lane.Cells[3].Value is true) ||
                entries.Any(move => move.Destination == origin && !move.Bypass))
                Add(origin, false);
            if (entries.Any(move => move.Bypass && move.Destination == origin)) Add(origin, true);

            traffic.Rows.Add(2);
            traffic.Rows[0].HeaderCell.Value = "승용차";
            traffic.Rows[1].HeaderCell.Value = "중차량";
            foreach (DataGridViewColumn column in traffic.Columns)
            {
                var (destination, bypass) = ((int, bool))column.Tag!;
                var entry = entries.FirstOrDefault(move => move.Destination == destination && move.Bypass == bypass);
                for (var row = 0; row < 2; row++)
                {
                    var cell = traffic[column.Index, row];
                    cell.Value = invalidVolumes.TryGetValue((origin, destination, bypass, row), out var text) ? text
                        : row == 0 ? entry?.Passenger : entry?.Heavy;
                    if (!column.ReadOnly) cell.Style.NullValue = "0";
                }
                if (Equals(column.Tag, selected)) traffic.CurrentCell = traffic[column.Index, vehicle];
            }

            void Add(int destination, bool bypass)
            {
                var excluded = MovementExcluded(origin, destination);
                var reason = excluded ? "분석 제외" : bypass && !bypassEnabled
                    ? "우회로 꺼짐 · 같은 진출로의 회전부 교통량에 합산" : "";
                var label = bypass ? "우회전(우회로)" : destination == bypassExit && entries.Any(m => m.Destination == destination && m.Bypass)
                    ? "우회전(회전부)" : MovementColumn(origin, destination).Title;
                var tooltip = $"{label} · {BearingMeaning(BearingAt(destination))}";
                if (reason.Length > 0) tooltip += $" · {reason}";
                var column = new DataGridViewTextBoxColumn
                {
                    Name = $"exit{destination}{(bypass ? "Bypass" : "")}", HeaderText = label + (reason.Length > 0 ? " ⓘ" : ""),
                    ToolTipText = tooltip, Tag = (destination, bypass), ReadOnly = excluded,
                    SortMode = DataGridViewColumnSortMode.NotSortable, MinimumWidth = 24,
                };
                if (excluded && DesktopTheme.CustomColors) column.DefaultCellStyle.BackColor = DesktopTheme.DisabledFill;
                traffic.Columns.Add(column);
            }
        }
        finally { refreshingApproach = false; }
    }

    private (int Order, string Title) MovementColumn(int origin, int destination)
    {
        if (destination == origin) return (5, "유턴");
        if (geometry.Rows.Count >= 5)
        {
            var legs = Enumerable.Range(0, geometry.Rows.Count).Select(index =>
            {
                var clock = (int)BearingAt(index);
                return new SignalFileLeg(index, clock, SignalFiveLegGeometry.DirectionAt(clock));
            }).ToArray();
            var exits = SignalFiveLegGeometry.Exits(legs, legs[origin]);
            if (destination == exits.Left) return (0, "좌회전");
            if (destination == exits.Through) return (1, "직진");
            if (destination == exits.Right) return (2, "우회전");
            return destination == exits.ThroughLeft ? (3, "직진(좌)") : (4, "직진(우)");
        }
        return DrawingTurn(origin, destination) switch
        {
            SignalTurn.Left => (0, "좌회전"),
            SignalTurn.Through => (1, "직진"),
            SignalTurn.Right => (2, "우회전"),
            _ => (5, "유턴"),
        };
    }

    private static string BearingMeaning(RoundaboutBearing bearing) => bearing switch
    {
        RoundaboutBearing.North => "SB = 북측 접근로",
        RoundaboutBearing.Northeast => "SWB = 북동측 접근로",
        RoundaboutBearing.East => "WB = 동측 접근로",
        RoundaboutBearing.Southeast => "NWB = 남동측 접근로",
        RoundaboutBearing.South => "NB = 남측 접근로",
        RoundaboutBearing.Southwest => "NEB = 남서측 접근로",
        RoundaboutBearing.West => "EB = 서측 접근로",
        _ => "SEB = 북서측 접근로",
    };

    private bool MovementExcluded(int origin, int destination) =>
        Equals(geometry.Rows[origin].Cells[5].Value, Operations[(int)RoundaboutApproachOperation.ExitOnly]) ||
        Equals(geometry.Rows[destination].Cells[5].Value, Operations[(int)RoundaboutApproachOperation.EntryOnly]);

    private (int Origin, int Destination, bool Bypass, double Volume)? SelectedMovement()
    {
        if (!traffic.ContainsFocus || trafficOrigin is not int origin || traffic.CurrentCell?.OwningColumn.Tag is not ValueTuple<int, bool> key ||
            MovementExcluded(origin, key.Item1)) return null;
        var move = movements[origin].FirstOrDefault(entry => (entry.Destination, entry.Bypass) == key);
        var bypass = key.Item2 && !Equals(geometry.Rows[origin].Cells[4].Value, BypassTypes[0]);
        return (origin, key.Item1, bypass, (move?.Passenger ?? 0) + (move?.Heavy ?? 0));
    }
}
