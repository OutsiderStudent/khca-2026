using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private readonly ComboBox approachPicker = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private bool refreshingApproach;
    private int? trafficOrigin;
    private int? ApproachIndex { get; set; }
    private bool selectingOverview;

    private void ConfigureTraffic()
    {
        traffic.Columns[0].ReadOnly = true;
        traffic.Columns[0].FillWeight = 125;
        traffic.SelectionMode = DataGridViewSelectionMode.CellSelect;
        traffic.CellValidating += (_, e) =>
        {
            if (e.ColumnIndex is not (1 or 2) || e.RowIndex < 0) return;
            var text = Convert.ToString(e.FormattedValue);
            e.Cancel = !string.IsNullOrWhiteSpace(text) && ParseVolume(text) is null;
            traffic.Rows[e.RowIndex].ErrorText = e.Cancel ? "교통량은 0 이상의 숫자를 입력하세요." : "";
        };
        traffic.CellValueChanged += (_, e) =>
        {
            if (refreshingApproach || trafficOrigin is not int origin || e.RowIndex < 0 || e.ColumnIndex is not (1 or 2)) return;
            var row = traffic.Rows[e.RowIndex];
            if (row.Tag is not ValueTuple<int, bool> key) return;
            var passenger = ParseVolume(row.Cells[1].Value);
            var heavy = ParseVolume(row.Cells[2].Value);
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
        approachPicker.SelectedIndexChanged += (_, _) =>
        {
            if (refreshingApproach || approachPicker.SelectedIndex < 0) return;
            if (!SelectApproach(approachPicker.SelectedIndex)) RefreshApproachEditors();
        };
    }

    private static double? ParseVolume(object? value) =>
        double.TryParse(Convert.ToString(value), NumberStyles.Float | NumberStyles.AllowThousands,
            CultureInfo.CurrentCulture, out var number) && double.IsFinite(number) && number >= 0 ? number : null;

    private bool SelectApproach(int index)
    {
        if (index < 0 || index >= geometry.Rows.Count || !traffic.EndEdit() || !geometry.EndEdit() || !lanes.EndEdit())
            return false;
        ApproachIndex = index;
        SyncOverview();
        RefreshApproachEditors();
        InputPlan.Invalidate();
        return true;
    }

    private void SyncOverview()
    {
        if (!geometry.Visible || ApproachIndex is not int index || geometry.CurrentRow?.Index == index) return;
        selectingOverview = true;
        try { geometry.CurrentCell = geometry.Rows[index].Cells[0]; }
        finally { selectingOverview = false; }
    }

    private string ApproachLabel(int index)
    {
        var direction = RoundaboutPlan.DirectionLabel(index, geometry.Rows.Count);
        var label = Convert.ToString(geometry.Rows[index].Cells[0].Value);
        return DisplayApproach(direction, label);
    }

    private static string DisplayApproach(string direction, string? label)
    {
        label = label?.Trim();
        if (string.IsNullOrEmpty(label) || label == direction) return direction;
        var suffix = $" ({direction})";
        if (label.EndsWith(suffix, StringComparison.Ordinal)) label = label[..^suffix.Length];
        return label.StartsWith($"{direction} · ", StringComparison.Ordinal) ? label : $"{direction} · {label}";
    }

    private void RefreshApproachEditors()
    {
        if (refreshingApproach || geometry.Rows.Count != movements.Count || !traffic.EndEdit()) return;
        refreshingApproach = true;
        try
        {
            var count = geometry.Rows.Count;
            string[] labels = Enumerable.Range(0, count).Select(ApproachLabel).ToArray();
            if (!approachPicker.Items.Cast<string>().SequenceEqual(labels))
            {
                approachPicker.Items.Clear();
                approachPicker.Items.AddRange(labels);
            }
            approachPicker.SelectedIndex = ApproachIndex ?? -1;
            UpdateRoadCard();
            if (trafficOrigin != ApproachIndex) FilterLaneRows();
            for (var i = 0; i < count; i++) lanes.Columns[4 + i].ToolTipText = labels[i];
            trafficOrigin = ApproachIndex;
            var selected = traffic.CurrentRow?.Tag;
            var column = traffic.CurrentCell?.ColumnIndex ?? 1;
            traffic.Rows.Clear();
            if (trafficOrigin is not int origin) return;
            var entries = movements[origin];
            var bypassExit = (origin + count - 1) % count;
            var bypassEnabled = !Equals(geometry.Rows[origin].Cells[4].Value, BypassTypes[0]);
            DataGridViewRow? preferred = null;
            void Add(int destination, bool bypass)
            {
                var entry = entries.FirstOrDefault(move => move.Destination == destination && move.Bypass == bypass);
                var excluded = MovementExcluded(origin, destination);
                var reason = excluded ? "분석 제외" : bypass && !bypassEnabled ? "우회로 꺼짐 · 같은 진출로의 회전부 교통량에 합산" : "";
                var suffix = bypass ? " (우회로)" : destination == origin ? " (유턴)" : "";
                var row = traffic.Rows[traffic.Rows.Add(
                    $"{labels[destination]}{suffix}{(reason.Length > 0 ? " ⓘ" : "")}", entry?.Passenger, entry?.Heavy)];
                row.Tag = (destination, bypass);
                row.Cells[0].ToolTipText = reason;
                row.Cells[1].ReadOnly = row.Cells[2].ReadOnly = excluded;
                if (excluded && DesktopTheme.CustomColors)
                    row.DefaultCellStyle.BackColor = DesktopTheme.DisabledFill;
                if (Equals(row.Tag, selected)) preferred = row;
            }
            for (var destination = 0; destination < count; destination++) Add(destination, false);
            foreach (var destination in entries.Where(move => move.Bypass).Select(move => move.Destination)
                .Concat(bypassEnabled ? [bypassExit] : Array.Empty<int>()).Distinct())
                Add(destination, true);
            if (preferred is not null) traffic.CurrentCell = preferred.Cells[column];
        }
        finally { refreshingApproach = false; }
    }

    private bool MovementExcluded(int origin, int destination) =>
        Equals(geometry.Rows[origin].Cells[5].Value, Operations[(int)RoundaboutApproachOperation.ExitOnly]) ||
        Equals(geometry.Rows[destination].Cells[5].Value, Operations[(int)RoundaboutApproachOperation.EntryOnly]);

    private (int Origin, int Destination, bool Bypass, double Volume)? SelectedMovement()
    {
        if (approachTabs.SelectedIndex != TrafficTab || trafficOrigin is not int origin || traffic.CurrentRow?.Tag is not ValueTuple<int, bool> key ||
            MovementExcluded(origin, key.Item1)) return null;
        var move = movements[origin].FirstOrDefault(entry => (entry.Destination, entry.Bypass) == key);
        var bypass = key.Item2 && !Equals(geometry.Rows[origin].Cells[4].Value, BypassTypes[0]);
        return (origin, key.Item1, bypass, (move?.Passenger ?? 0) + (move?.Heavy ?? 0));
    }
}
