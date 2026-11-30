using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class SignalGuidePathDialog : Form
{
    private readonly ComboBox movements = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 275 };
    private readonly NumericUpDown exitLane = new() { Minimum = 1, Maximum = 8, Width = 55 };
    private readonly ListBox saved = new() { Dock = DockStyle.Right, Width = 260 };
    private readonly GuideCanvas canvas;
    private readonly List<SignalGuidePoint> bends = [];
    private readonly List<SignalGuidePath> paths;
    private readonly HashSet<SignalGuideMovement> validMovements;
    private bool loading;

    public IReadOnlyList<SignalGuidePath> Paths => paths.ToArray();

    public SignalGuidePathDialog(SignalInput input)
    {
        Load += (_, _) => DesktopTheme.Apply(this);
        var geometry = input.FiveLegGeometry!;
        paths = geometry.GuidePaths?.ToList() ?? [];
        var choices = geometry.GuideMovements(input);
        validMovements = choices.ToHashSet();
        Text = "차로별 유도선";
        ClientSize = new Size(990, 650);
        MinimumSize = new Size(840, 560);
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Font;

        foreach (var move in choices)
            movements.Items.Add(new MovementChoice(move));
        canvas = new GuideCanvas(geometry.Legs, paths, Draft) { Dock = DockStyle.Fill, TabStop = false };
        canvas.BendAdded += point => { if (movements.SelectedIndex >= 0 && bends.Count < 24) bends.Add(point); };
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(7) };
        toolbar.Controls.AddRange([Caption("진입 차로·이동류"), movements, Caption("진출 차로"), exitLane]);
        AddButton(toolbar, "점 되돌리기", () => { if (bends.Count > 0) bends.RemoveAt(bends.Count - 1); canvas.Invalidate(); });
        AddButton(toolbar, "유도선 추가·수정", StorePath);
        AddButton(toolbar, "선택 삭제", () =>
        {
            if (saved.SelectedIndex < 0) return;
            paths.RemoveAt(saved.SelectedIndex);
            bends.Clear();
            RefreshPaths();
        });
        movements.SelectedIndexChanged += (_, _) =>
        {
            if (!loading) bends.Clear();
            canvas.Invalidate();
        };
        exitLane.ValueChanged += (_, _) => canvas.Invalidate();
        saved.SelectedIndexChanged += (_, _) =>
        {
            if (saved.SelectedIndex < 0) return;
            var path = paths[saved.SelectedIndex];
            loading = true;
            try
            {
                movements.SelectedIndex = movements.Items.IndexOf(new MovementChoice(path.Movement));
                exitLane.Value = path.ToLane;
                bends.Clear();
                if (movements.SelectedIndex >= 0) bends.AddRange(path.Bends);
            }
            finally { loading = false; }
            canvas.Invalidate();
        };
        var help = new Label
        {
            Dock = DockStyle.Top, Height = 64, Padding = new Padding(10, 5, 10, 0),
            Text = "진입 이동류와 진출 차로를 고른 뒤 도면을 클릭해 실제 주행 경로를 따라 중간점을 찍으세요. 차로는 중앙선 쪽부터 1차로입니다.\n‘유도선 추가·수정’을 누른 뒤 적용하세요. 회색 실선은 저장된 연결, 파란 점선은 편집 중인 연결입니다.\n목록에 필요한 이동류가 없으면 ‘차로 구성’에서 해당 차로의 허용 방향을 먼저 지정하세요.",
        };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true,
            // Button edges line up with the help text (10px; each button keeps a 3px margin).
            FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(7, 8, 7, 8) };
        CancelButton = AddButton(actions, "취소", () => DialogResult = DialogResult.Cancel);
        AcceptButton = AddButton(actions, "적용", () =>
        {
            if (paths.Any(path => !validMovements.Contains(path.Movement)))
            {
                Notice("방위나 노면표시가 바뀐 연결을 삭제하고 다시 지정하세요.");
                return;
            }
            if (Draft() is { } draft && bends.Count > 0 && !paths.Any(path => SameConnection(path, draft) &&
                path.Bends.SequenceEqual(draft.Bends)))
            {
                Notice("편집한 유도선을 ‘유도선 추가·수정’으로 저장한 뒤 적용하세요.");
                return;
            }
            DialogResult = DialogResult.OK;
        });
        Controls.AddRange([canvas, saved, help, toolbar, actions]);
        if (movements.Items.Count > 0) movements.SelectedIndex = 0;
        RefreshPaths();
    }

    private SignalGuidePath? Draft() => movements.SelectedItem is MovementChoice choice
        ? new(choice.Movement, (int)exitLane.Value, bends.ToArray()) : null;

    private void StorePath()
    {
        if (Draft() is not { } draft) return;
        var index = paths.FindIndex(path => SameConnection(path, draft));
        if (index >= 0) paths[index] = draft;
        else { index = paths.Count; paths.Add(draft); }
        RefreshPaths();
        saved.SelectedIndex = index;
    }

    private static bool SameConnection(SignalGuidePath a, SignalGuidePath b) => a.Movement == b.Movement && a.ToLane == b.ToLane;

    private void RefreshPaths()
    {
        saved.Items.Clear();
        foreach (var path in paths)
            saved.Items.Add($"{(validMovements.Contains(path.Movement) ? "" : "재지정 · ")}{new MovementChoice(path.Movement)} {path.ToLane}차로");
        canvas.Invalidate();
    }

    private void Notice(string message) => AppMessage.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(4, 7, 3, 0) };
    private static Button AddButton(FlowLayoutPanel panel, string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += (_, _) => action();
        panel.Controls.Add(button);
        return button;
    }

    private sealed record MovementChoice(SignalGuideMovement Movement)
    {
        public override string ToString() => $"{Movement.From}번 {Movement.FromLane}차로 · {Movement.DirectionLabel} → {Movement.To}번";
    }

    private sealed class GuideCanvas : Control
    {
        private readonly IReadOnlyList<SignalFileLeg> legs;
        private readonly IReadOnlyList<SignalGuidePath> paths;
        private readonly Func<SignalGuidePath?> draft;
        public event Action<SignalGuidePoint>? BendAdded;

        public GuideCanvas(IReadOnlyList<SignalFileLeg> legs, IReadOnlyList<SignalGuidePath> paths, Func<SignalGuidePath?> draft)
        {
            this.legs = legs;
            this.paths = paths;
            this.draft = draft;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        private float Radius => Math.Max(1, Math.Min(ClientSize.Width, ClientSize.Height) * .34f);
        private PointF ToPixels(SignalGuidePoint point) => new(ClientSize.Width / 2f + Radius * (float)point.X,
            ClientSize.Height / 2f + Radius * (float)point.Y);

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var point = new SignalGuidePoint((e.X - ClientSize.Width / 2f) / Radius, (e.Y - ClientSize.Height / 2f) / Radius);
            if (point.X * point.X + point.Y * point.Y >= 1) return;
            BendAdded?.Invoke(point);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var graphic = e.Graphics;
            graphic.SmoothingMode = SmoothingMode.AntiAlias;
            var r = Radius;
            using var boundary = new Pen(Color.FromArgb(190, 205, 214));
            graphic.DrawEllipse(boundary, ClientSize.Width / 2f - r, ClientSize.Height / 2f - r, 2 * r, 2 * r);
            using var road = new Pen(Color.FromArgb(215, 222, 228), .42f * r);
            using var divider = new Pen(Color.FromArgb(150, 133, 90));
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            foreach (var leg in legs)
            {
                var angle = leg.Clock * Math.PI / 6;
                PointF Radial(double distance) => ToPixels(new(Math.Sin(angle) * distance, -Math.Cos(angle) * distance));
                graphic.DrawLine(road, Radial(1), Radial(1.23));
                graphic.DrawLine(divider, Radial(1), Radial(1.23));
                graphic.DrawString($"{leg.Id}번", Font, SystemBrushes.ControlText, Radial(1.35), center);
            }
            foreach (var path in paths)
                DrawPath(path, Color.FromArgb(105, 119, 131), false);
            if (draft() is { } current) DrawPath(current, Color.FromArgb(0, 92, 161), true);

            void DrawPath(SignalGuidePath path, Color color, bool editing)
            {
                var pixels = path.Points().Select(ToPixels).ToArray();
                using var arrow = new AdjustableArrowCap(4, 5);
                using var line = new Pen(color, editing ? 2.4f : 1.5f) { CustomEndCap = arrow };
                if (editing) line.DashStyle = DashStyle.Dash;
                graphic.DrawLines(line, pixels);
                if (!editing) return;
                using var dot = new SolidBrush(color);
                foreach (var point in pixels)
                    graphic.FillEllipse(dot, point.X - 3, point.Y - 3, 6, 6);
                graphic.DrawString($"진입 {path.Movement.FromLane}", Font, dot, pixels[0]);
                graphic.DrawString($"진출 {path.ToLane}", Font, dot, pixels[^1]);
            }
        }
    }
}
