using System.Globalization;
using KHCM2019.신호교차로;

namespace Khcm.Desktop;

internal sealed class ApproachPlan : UserControl
{
    private static readonly string[] MarkingNames =
    [
        "미지정", "중앙버스 좌회전", "중앙버스 직진", "좌회전·유턴", "직진·유턴",
        "좌회전", "직진", "우회전", "좌회전·직진", "좌회전·직진·우회전", "직진·우회전", "좌회전·우회전",
    ];
    private static readonly string[] CompactMarkingNames =
        ["", "버스 좌", "버스 직", "좌·U", "직·U", "좌회전", "직진", "우회전", "좌·직", "좌·직·우", "직·우", "좌·우"];
    private readonly IntersectionDrawing diagram;
    private readonly 신호교차로데이터처리 signal;
    private readonly ContextMenuStrip markingMenu = new();
    private readonly int[][] markings = new int[8][];
    private readonly int[] counts = new int[8];
    private readonly bool[] channelized = new bool[8];
    private readonly decimal[] deceleration = new decimal[8];
    private readonly decimal[] acceleration = new decimal[8];
    private readonly Dictionary<(int Source, int Destination), (string Turn, decimal Volume)> movementEdits = new();
    private readonly bool[] active;
    private readonly Label total = new() { AutoSize = true, Margin = new Padding(12, 6, 3, 3) };
    private readonly CheckBox enabled = new() { Text = "이 접근로 사용", AutoSize = true };
    private readonly NumberInput count = new() { Minimum = 1, Maximum = 10, Width = 60 };
    private readonly CheckBox channelization = new() { Text = "우회전 도류화", AutoSize = true };
    private readonly Label channelizationExit = new() { AutoSize = true, Margin = new Padding(4, 6, 3, 3) };
    private readonly NumberInput decelerationLength = LaneLengthInput("진입 감속차로 길이 (m)");
    private readonly NumberInput accelerationLength = LaneLengthInput("진출 가속차로 길이 (m)");
    private readonly RoundedButton detailsButton = new() { Text = "접근로 세부 입력…", AutoSize = true };
    private const int LaneCardMargin = 3;
    private const int LaneCardHeight = 78;
    private const int QueueCardHeight = LaneCardHeight + 29;
    private const int MaximumLaneCardWidth = 132;
    private readonly Label laneHeading = new() { AutoSize = true, Padding = new Padding(6, 4, 0, 2) };
    private readonly FlowLayoutPanel cards = LaneRow(LaneCardHeight);
    private readonly FlowLayoutPanel queueCards = LaneRow(QueueCardHeight);
    private readonly ToolTip laneCardTips = new();
    private readonly TabControl approachTabs = new() { Dock = DockStyle.Fill, Multiline = true };
    private readonly TabControl inputApproachTabs = new() { Dock = DockStyle.Fill, Multiline = true };
    private readonly TableLayoutPanel approachEditor;
    private readonly ApproachQuickInputs quickInputs;
    private readonly Func<int, int, RoadMovement> movement;
    private int selected = -1;
    private int markingSource;
    private int markingLane;
    private bool refreshing;

    internal event EventHandler? TopologyChanged;
    internal event EventHandler? InputValidationFailed;
    internal event EventHandler? LaneValidationFailed;
    internal Control InputsView => inputApproachTabs;

    internal ApproachPlan(신호교차로데이터처리 signal)
    {
        this.signal = signal;
        active = (bool[])signal.v접근로활성.Clone();
        quickInputs = new ApproachQuickInputs(signal, queueCards, detailsButton);
        movement = (source, destination) => movementEdits.TryGetValue((source, destination), out var edit)
            ? SignalTopology.Classify(edit.Turn) : SignalTopology.ReceivingMovement(signal, source, destination);
        for (var i = 0; i < counts.Length; i++)
        {
            var approach = signal.접근로[i];
            counts[i] = Math.Clamp((int)approach.v접근로전체차로수, 0, 10);
            channelized[i] = approach.v우회전도류화여부;
            deceleration[i] = Math.Clamp(approach.v감속차로길이, 0, decelerationLength.Maximum);
            acceleration[i] = Math.Clamp(approach.v가속차로길이, 0, accelerationLength.Maximum);
            var codes = approach.v차로유형 ?? [];
            markings[i] = new int[Math.Max(10, codes.Length)];
            codes.CopyTo(markings[i], 0);
        }
        diagram = new IntersectionDrawing(active, counts, markings, movement, channelized, deceleration, acceleration) { Dock = DockStyle.Fill };
        for (var i = 1; i < MarkingNames.Length; i++)
        {
            var option = i;
            markingMenu.Items.Add(MarkingNames[i], null, (_, _) => SetMarking(option));
        }
        diagram.ApproachClicked += index =>
        {
            if (IsActive(index)) SelectApproach(index);
            else SetApproachActive(index, true);
        };
        diagram.LaneClicked += (source, lane, position) =>
        {
            SelectApproach(source);
            if (selected == source)
                ShowMarkings(source, lane, diagram, position);
        };
        enabled.CheckedChanged += (_, _) =>
        {
            if (refreshing) return;
            if (!SetApproachActive(selected, enabled.Checked))
            {
                refreshing = true;
                enabled.Checked = active[selected];
                refreshing = false;
                return;
            }
        };
        count.ValueChanged += (_, _) =>
        {
            if (refreshing) return;
            if (!TryCommitQuickInputs())
            {
                refreshing = true;
                count.Value = Math.Max(1, counts[selected]);
                refreshing = false;
                return;
            }
            var newCount = (int)count.Value;
            if (newCount > counts[selected])
                Array.Clear(markings[selected], counts[selected], newCount - counts[selected]);
            counts[selected] = newCount;
            RefreshApproach();
        };
        channelization.CheckedChanged += (_, _) =>
        {
            if (refreshing) return;
            channelized[selected] = channelization.Checked;
            diagram.Invalidate();
        };
        decelerationLength.ValueChanged += (_, _) =>
        {
            if (refreshing) return;
            deceleration[selected] = decelerationLength.Value;
            diagram.Invalidate();
        };
        accelerationLength.ValueChanged += (_, _) =>
        {
            if (refreshing) return;
            acceleration[selected] = accelerationLength.Value;
            diagram.Invalidate();
        };
        detailsButton.Click += (_, _) => EditDetails(signal);

        var details = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(8) };
        details.Controls.AddRange([enabled, new Label { Text = "차로 수", AutoSize = true, Margin = new Padding(16, 6, 3, 3) }, count, total]);
        var geometryDetails = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 4, Padding = new Padding(8, 0, 8, 6) };
        geometryDetails.Controls.Add(GeometryRow(channelization, channelizationExit), 0, 0);
        geometryDetails.Controls.Add(GeometryRow(LaneLengthLabel("진입 감속차로 (m)"), decelerationLength), 0, 1);
        geometryDetails.Controls.Add(GeometryRow(LaneLengthLabel("진출 가속차로 (m)"), accelerationLength), 0, 2);
        geometryDetails.Controls.Add(new Label { Text = "길이 0 m는 가감속차로 없음", AutoSize = true, ForeColor = SystemColors.GrayText }, 0, 3);
        var right = approachEditor = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, RowCount = 2, Padding = new Padding(6, 6, 6, 6),
        };
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.Controls.Add(details, 0, 0);
        right.Controls.Add(geometryDetails, 0, 1);
        cards.ClientSizeChanged += (_, _) => ResizeLaneRow(cards);
        queueCards.ClientSizeChanged += (_, _) => ResizeLaneRow(queueCards);
        BindApproachTabs(approachTabs);
        BindApproachTabs(inputApproachTabs);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(diagram, 0, 0);
        layout.Controls.Add(approachTabs, 1, 0);
        layout.Controls.Add(laneHeading, 0, 1);
        layout.SetColumnSpan(laneHeading, 2);
        layout.Controls.Add(cards, 0, 2);
        layout.SetColumnSpan(cards, 2);
        Controls.Add(layout);
        SyncApproachTabs(Array.IndexOf(active, true));
    }

    internal bool IsActive(int approach) => active[approach];

    internal bool IsLeftTurn(int source, int destination) => movement(source, destination) == RoadMovement.Left;

    internal bool HasGeneralLeftTurnLane(int source) =>
        markings[source].Take(counts[source]).Any(marking => marking is 3 or 5 or 8 or 9 or 11);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            markingMenu.Dispose();
            laneCardTips.Dispose();
            if (approachEditor.Parent is null)
                approachEditor.Dispose();
            if (quickInputs.Parent is null)
                quickInputs.Dispose();
        }
        base.Dispose(disposing);
    }

    private static NumberInput LaneLengthInput(string name) => new()
    {
        Maximum = 9999, DecimalPlaces = 1, Increment = 5, Width = 76, AccessibleName = name,
    };

    private static Label LaneLengthLabel(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(3, 6, 3, 3) };

    private static FlowLayoutPanel GeometryRow(Control label, Control input)
    {
        var row = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        row.Controls.AddRange([label, input]);
        return row;
    }

    internal void Apply(신호교차로데이터처리 signal)
    {
        CommitApproachInputs();
        CommitLaneLengths();
        if (active.Count(value => value) < 3)
            throw new InvalidDataException("신호교차로에는 접근로를 3개 이상 선택하세요.");

        for (var source = 0; source < active.Length; source++)
        {
            if (!active[source]) continue;
            var lane = Array.IndexOf(markings[source], 0, 0, counts[source]);
            if (lane < 0) continue;
            LaneValidationFailed?.Invoke(this, EventArgs.Empty);
            SelectApproach(source);
            cards.Controls[lane].Focus();
            throw new InvalidDataException($"{SignalTopology.Directions[source]} 접근로의 {lane + 1}차로 이동류를 선택하세요.");
        }

        SignalTopology.RemapApproaches(signal, active);
        for (var i = 0; i < active.Length; i++)
        {
            ref var approach = ref signal.접근로[i];
            if (active[i])
            {
                var destinations = SignalTopology.Destinations(active, i).ToArray();
                for (var index = 0; index < destinations.Length; index++)
                {
                    if (!movementEdits.TryGetValue((i, destinations[index]), out var edit)) continue;
                    if ((approach.v회전타입?.Length ?? 0) < destinations.Length)
                        Array.Resize(ref approach.v회전타입, destinations.Length);
                    if ((approach.v교통량?.Length ?? 0) < destinations.Length)
                        Array.Resize(ref approach.v교통량, destinations.Length);
                    approach.v회전타입![index] = edit.Turn;
                    approach.v교통량![index] = edit.Volume;
                }
            }
            approach.v접근로전체차로수 = active[i] ? counts[i] : 0;
            approach.v우회전도류화여부 = channelized[i];
            approach.v감속차로길이 = deceleration[i];
            approach.v가속차로길이 = acceleration[i];
            var previousSlots = approach.v차로유형?.Length ?? 0;
            var slots = Math.Max(counts[i], previousSlots);
            approach.v차로유형 = markings[i].Take(slots).ToArray();
            approach.v차로활성 = Enumerable.Range(0, slots).Select(lane => active[i] && lane < counts[i]).ToArray();
            var waiting = approach.v초기대기차량대수;
            if (waiting is null || waiting.Length < slots)
            {
                Array.Resize(ref waiting, slots);
                approach.v초기대기차량대수 = waiting;
            }
        }
    }

    private void EditDetails(신호교차로데이터처리 signal)
    {
        if (!TryCommitQuickInputs()) return;
        var source = selected;
        var original = signal.접근로[source];
        var draft = original;
        draft.v접근로전체차로수 = counts[source];

        var destinations = SignalTopology.Destinations(active, source).ToArray();
        var before = destinations.Select(destination =>
            movementEdits.TryGetValue((source, destination), out var edit)
                ? edit : SignalTopology.ReadMovement(signal, source, destination)).ToArray();
        draft.v회전타입 = before.Select(value => value.Turn).ToArray();
        draft.v교통량 = before.Select(value => value.Volume).ToArray();

        object boxedDraft = draft;
        using var editor = new InputEditor($"{SignalTopology.Directions[source]} 접근로 · 세부 입력", boxedDraft,
            destinations.Select(destination => SignalTopology.Directions[destination]).ToArray());
        if (editor.ShowDialog(this) != DialogResult.OK) return;

        draft = (접근로데이터)boxedDraft;
        for (var i = 0; i < destinations.Length; i++)
        {
            var edit = (draft.v회전타입[i], draft.v교통량[i]);
            if (edit != before[i])
                movementEdits[(source, destinations[i])] = edit;
        }
        // Movement edits stay keyed by direction until the final approach layout is applied.
        draft.v회전타입 = original.v회전타입;
        draft.v교통량 = original.v교통량;
        draft.v접근로전체차로수 = original.v접근로전체차로수;
        signal.접근로[source] = draft;
        RefreshApproach();
        TopologyChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SelectApproach(int index)
    {
        var page = FindApproachTab(approachTabs, index);
        if (page is not null && index != selected) approachTabs.SelectedTab = page;
    }

    private static TabPage? FindApproachTab(TabControl tabs, int index) =>
        tabs.TabPages.Cast<TabPage>().FirstOrDefault(tab => Equals(tab.Tag, index));

    private void BindApproachTabs(TabControl tabs)
    {
        tabs.Selecting += (_, e) =>
        {
            if (!refreshing && e.TabPage?.Tag is int index && index != selected && !TryCommitQuickInputs())
                e.Cancel = true;
        };
        tabs.SelectedIndexChanged += (_, _) =>
        {
            if (refreshing || tabs.SelectedTab?.Tag is not int index || index == selected) return;
            CommitLaneLengths();
            refreshing = true;
            selected = index;
            AttachApproachEditor(approachTabs, approachEditor);
            AttachApproachEditor(inputApproachTabs, quickInputs);
            RefreshApproach();
        };
    }

    private void AttachApproachEditor(TabControl tabs, Control editor)
    {
        if (FindApproachTab(tabs, selected) is not { } page) return;
        tabs.SelectedTab = page;
        page.Controls.Add(editor);
    }

    private bool SetApproachActive(int index, bool isActive)
    {
        if (!TryCommitQuickInputs()) return false;
        CommitLaneLengths();
        active[index] = isActive;
        if (isActive && counts[index] == 0) counts[index] = 1;
        var next = isActive ? index : Array.FindIndex(active, index, value => value);
        SyncApproachTabs(next >= 0 ? next : Array.FindLastIndex(active, value => value));
        TopologyChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void SyncApproachTabs(int preferred)
    {
        refreshing = true;
        selected = preferred;
        RebuildApproachTabs(approachTabs, approachEditor);
        RebuildApproachTabs(inputApproachTabs, quickInputs);
        RefreshApproach();
    }

    private void RebuildApproachTabs(TabControl tabs, Control editor)
    {
        tabs.SuspendLayout();
        editor.Parent?.Controls.Remove(editor);
        while (tabs.TabPages.Count > 0)
        {
            var oldPage = tabs.TabPages[0];
            tabs.TabPages.RemoveAt(0);
            oldPage.Dispose();
        }
        for (var index = 0; index < active.Length; index++)
        {
            if (active[index])
                tabs.TabPages.Add(new TabPage(SignalTopology.Directions[index]) { Tag = index, AutoScroll = true });
        }
        AttachApproachEditor(tabs, editor);
        tabs.ResumeLayout();
    }

    private bool TryCommitQuickInputs()
    {
        try
        {
            CommitApproachInputs();
            return true;
        }
        catch (InvalidDataException error)
        {
            MessageBox.Show(this, error.Message, "입력값 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private void CommitApproachInputs()
    {
        if (selected < 0) return;

        var waiting = signal.접근로[selected].v초기대기차량대수?.ToArray() ?? [];
        if (waiting.Length < queueCards.Controls.Count)
            Array.Resize(ref waiting, queueCards.Controls.Count);
        for (var lane = 0; lane < queueCards.Controls.Count; lane++)
        {
            var input = ((QueueEntry)queueCards.Controls[lane]).Input;
            if (!ApproachQuickInputs.TryReadNonnegative(input.Text, out waiting[lane]))
            {
                InputValidationFailed?.Invoke(this, EventArgs.Empty);
                input.Focus();
                throw new InvalidDataException($"{lane + 1}차로 초기 대기차량 대수에 0 이상의 숫자를 입력하세요.");
            }
        }

        try { quickInputs.Commit(); }
        catch (InvalidDataException)
        {
            InputValidationFailed?.Invoke(this, EventArgs.Empty);
            throw;
        }
        signal.접근로[selected].v초기대기차량대수 = waiting;
    }

    private void CommitLaneLengths()
    {
        if (selected < 0) return;
        deceleration[selected] = decelerationLength.Value;
        acceleration[selected] = accelerationLength.Value;
    }

    private void RefreshApproach()
    {
        refreshing = true;
        diagram.Selected = selected;
        RefreshDrawing();
        laneHeading.Visible = cards.Visible = selected >= 0;
        if (selected < 0)
        {
            ClearLaneRow(cards);
            ClearLaneRow(queueCards);
            quickInputs.LoadApproach(-1, 0);
            refreshing = false;
            return;
        }
        laneHeading.Text = $"{SignalTopology.Directions[selected]} 차로별 이동류";
        enabled.Checked = active[selected];
        detailsButton.Enabled = active[selected];
        count.Enabled = active[selected];
        count.Value = Math.Max(1, counts[selected]);
        var turnExit = RoadLaneRules.RightTurnDestination(selected, active, movement);
        channelization.Checked = channelized[selected];
        channelization.Enabled = active[selected] && (turnExit.HasValue || channelization.Checked);
        channelizationExit.Text = turnExit is int destination
            ? $"{SignalTopology.Directions[destination]} 진출"
            : active[selected] ? "우회전 진출부 없음" : "";
        decelerationLength.Enabled = accelerationLength.Enabled = active[selected];
        decelerationLength.Value = deceleration[selected];
        accelerationLength.Value = acceleration[selected];
        cards.SuspendLayout();
        queueCards.SuspendLayout();
        ClearLaneRow(cards);
        ClearLaneRow(queueCards);
        if (active[selected])
        {
            for (var lane = 0; lane < counts[selected]; lane++)
            {
                cards.Controls.Add(LaneCard(selected, lane));
                queueCards.Controls.Add(QueueCard(selected, lane));
            }
        }
        ResizeLaneRow(cards);
        ResizeLaneRow(queueCards);
        cards.ResumeLayout();
        queueCards.ResumeLayout();
        quickInputs.LoadApproach(selected, active[selected] ? counts[selected] : 0);
        refreshing = false;
    }

    private void RefreshDrawing()
    {
        total.Text = selected < 0 ? "접근로 0개"
            : $"접근로 {active.Count(value => value)}개 · 선택 진출 {diagram.ReceivingLaneCounts()[selected]}차로";
        diagram.Invalidate();
    }

    private static FlowLayoutPanel LaneRow(int cardHeight) => new()
    {
        Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false,
        Padding = new Padding(6, 0, 6, 6),
        Margin = Padding.Empty,
        MinimumSize = new Size(0, cardHeight + 2 * LaneCardMargin + 6),
    };

    private void ClearLaneRow(FlowLayoutPanel row)
    {
        while (row.Controls.Count > 0)
        {
            var entry = row.Controls[0];
            if (entry is QueueEntry queue)
            {
                laneCardTips.SetToolTip(queue.Input, null);
                laneCardTips.SetToolTip(queue.Marking, null);
            }
            else laneCardTips.SetToolTip(entry, null);
            entry.Dispose();
        }
    }

    private Control LaneCard(int source, int lane)
    {
        var button = new LaneMarkingButton(this, source, lane)
        {
            Size = new Size(MaximumLaneCardWidth, LaneCardHeight), Margin = new Padding(LaneCardMargin), TabIndex = lane,
            BackColor = Color.FromArgb(53, 65, 77), ForeColor = Color.White, UseVisualStyleBackColor = false,
            Padding = new Padding(1, 1, 1, 3),
            TextAlign = ContentAlignment.BottomCenter,
        };
        button.Click += (_, _) => ShowMarkings(source, lane, button, new Point(0, button.Height));
        return button;
    }

    private sealed class LaneMarkingButton(ApproachPlan plan, int source, int lane) : RoundedButton
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            plan.PaintLaneMarking(this, e.Graphics, source, lane);
        }
    }

    private Control QueueCard(int source, int lane)
    {
        var name = $"{lane + 1}차로";
        var entry = new QueueEntry { TabIndex = lane };
        entry.Marking.Paint += (_, e) => PaintLaneMarking(entry.Marking, e.Graphics, source, lane);
        var waiting = signal.접근로[source].v초기대기차량대수 ?? [];
        entry.Input.Text = (lane < waiting.Length ? waiting[lane] : 0m).ToString(CultureInfo.CurrentCulture);
        entry.Input.AccessibleName = $"{name} 초기 대기차량 (대)";
        laneCardTips.SetToolTip(entry.Input, entry.Input.AccessibleName);
        return entry;
    }

    private void ResizeLaneRow(FlowLayoutPanel row)
    {
        if (Disposing || IsDisposed) return;
        var laneCount = row.Controls.Count;
        if (laneCount == 0) return;
        var availableWidth = row.ClientSize.Width - row.Padding.Horizontal;
        row.SuspendLayout();
        for (var lane = 0; lane < laneCount; lane++)
        {
            var card = row.Controls[lane];
            var width = availableWidth * (lane + 1) / laneCount - availableWidth * lane / laneCount - card.Margin.Horizontal;
            card.Width = Math.Clamp(width, 1, row.LogicalToDeviceUnits(MaximumLaneCardWidth));
            var marking = card is QueueEntry queue ? queue.Marking : card;
            UpdateLaneCardLabel(marking, card.Width, selected, lane);
        }
        row.ResumeLayout();
    }

    private void PaintLaneMarking(Control card, Graphics graphics, int source, int lane)
    {
        if (IntersectionDrawing.ArrowImage(markings[source][lane]) is not { } symbol) return;
        var textHeight = card.Font.Height * (card.Text.Contains('\n') ? 2 : 1);
        var height = Math.Min(card.LogicalToDeviceUnits(36), card.ClientSize.Height - textHeight - 14);
        var width = Math.Min(height * 32 / 36, card.ClientSize.Width - 8);
        if (height > 0 && width > 0)
            graphics.DrawImage(symbol, new Rectangle((card.ClientSize.Width - width) / 2, 7, width, height));
    }

    private void UpdateLaneCardLabel(Control card, int width, int source, int lane)
    {
        var type = Math.Clamp(markings[source][lane], 0, MarkingNames.Length - 1);
        var laneName = $"{lane + 1}차로";
        var movementName = MarkingNames[type];
        var fullName = $"{laneName} · {movementName}";
        var available = width - 8;
        card.Text = type == 0 ? laneName
            : TextRenderer.MeasureText(fullName, card.Font).Width <= available ? fullName
            : $"{laneName}\n{(TextRenderer.MeasureText(movementName, card.Font).Width <= available ? movementName : CompactMarkingNames[type])}";
        card.AccessibleName = fullName;
        laneCardTips.SetToolTip(card, fullName);
    }

    private void ShowMarkings(int source, int lane, Control owner, Point position)
    {
        markingSource = source;
        markingLane = lane;
        // Keep the menu associated with the drawing, which outlives the lane cards.
        markingMenu.Show(diagram, diagram.PointToClient(owner.PointToScreen(position)));
    }

    private void SetMarking(int option)
    {
        markings[markingSource][markingLane] = option;
        if (selected == markingSource && markingLane < cards.Controls.Count)
        {
            var card = cards.Controls[markingLane];
            UpdateLaneCardLabel(card, card.Width, markingSource, markingLane);
            card.Invalidate();
            var queue = (QueueEntry)queueCards.Controls[markingLane];
            UpdateLaneCardLabel(queue.Marking, queue.Width, markingSource, markingLane);
            queue.Marking.Invalidate();
        }
        RefreshDrawing();
    }

    private sealed class QueueEntry : TableLayoutPanel
    {
        internal Label Marking { get; } = new LaneMarkingLabel
        {
            Dock = DockStyle.Fill, Margin = Padding.Empty, TextAlign = ContentAlignment.BottomCenter,
            BackColor = Color.FromArgb(53, 65, 77), ForeColor = Color.White,
        };
        internal TextBox Input { get; } = new()
        {
            Dock = DockStyle.Fill, Margin = new Padding(0, 3, 0, 0), TextAlign = HorizontalAlignment.Center,
        };

        internal QueueEntry()
        {
            ColumnCount = 1;
            RowCount = 2;
            Size = new Size(MaximumLaneCardWidth, QueueCardHeight);
            Margin = new Padding(LaneCardMargin);
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            RowStyles.Add(new RowStyle(SizeType.Absolute, LaneCardHeight));
            RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(Marking, 0, 0);
            Controls.Add(Input, 0, 1);
        }
    }

    private sealed class LaneMarkingLabel : Label
    {
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
            RoundedChrome.Draw(e.Graphics, ClientRectangle, DeviceDpi, BackColor, BackColor);
        }
    }
}
