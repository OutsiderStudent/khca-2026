using Khcm.Edition2026.GradeSeparation;
using System.Globalization;
using Route = Khcm.Edition2026.GradeSeparation.Route;

namespace Khcm.Desktop;

internal sealed partial class GradeWindow : Form, IAnalysisDocument
{
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly DataGridView traffic = Grid(), settings = Grid(), conflicts = Grid(), results = Grid();
    private readonly ToolStripStatusLabel status = new();
    private readonly CheckBox[] conditions = new[] { "정형 4지", "대향축 둘", "대향 통행", "회전 분리" }
        .Select(t => new CheckBox { Text = t, AutoSize = true }).ToArray();
    private readonly TextBox evidence = new() { Width = 260, PlaceholderText = "동시 통행·합류 허용 근거", AccessibleName = "동시 통행·합류 허용 근거" };
    private readonly TextBox basis = new() { Width = 240, PlaceholderText = "사업별 가정 출처", AccessibleName = "사업별 가정 출처" };
    private readonly GradeIntersectionView diagram = new();
    private readonly GradeChart plot = new() { Dock = DockStyle.Fill };
    private readonly GradeIntersectionView decisive = new() { Dock = DockStyle.Left, Width = 230 };
    private readonly Panel illustrations = new() { Dock = DockStyle.Top, Visible = false };
    private readonly Label correction = new() { Dock = DockStyle.Top, AutoSize = true };
    private readonly Panel cards = new() { AutoSize = true, Dock = DockStyle.Top };
    private readonly Label reason = new() { AutoSize = true, Dock = DockStyle.Top };

    private GradeProject? original;
    private bool loading;
    public string? DocumentPath { get; private set; }
    public bool IsDirty { get; private set; }

    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
        AllowUserToOrderColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
    };

    private static void Columns(DataGridView grid, params string[] labels)
    {
        foreach (var label in labels)
        {
            var col = grid.Columns[grid.Columns.Add("c" + grid.Columns.Count, label)];
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            col.MinimumWidth = DesktopTheme.Px(grid, 64);
        }
    }

    internal GradeWindow(AnalysisWindows windows)
    {

        Text = "입체화검토";
        var tools = new ToolStrip();
        ToolStripButton Command(string label, Action action) => new(label, null, (_, _) => action());
        var examples = AnalysisToolbarRenderer.HandbookExamples();
        examples.DropDownItems.Add("정형 4지 · 합성 검산", null, (_, _) => LoadModel(Example(true), null, true));
        tools.Items.AddRange(new ToolStripItem[] {
            Command("새 분석", () => windows.ShowGrade()), Command("파일 열기", () => Open(null)),
            Command("저장", () => SaveProject(false)), Command("다른 이름으로 저장", () => SaveProject(true)),
            new ToolStripSeparator(), examples, Command("분석 실행", () => Guard(Analyze)),
            new ToolStripButton(Program.ConvertKhcsCommand) { Enabled = false, ToolTipText = "입체화검토는 KHCS 교환을 지원하지 않습니다." }
        });
        var bar = new StatusStrip();
        bar.Items.Add(status);
        var input = new TabPage("입력");
        var output = new TabPage("분석 결과");
        tabs.TabPages.AddRange([input, output]);
        var sections = new TabControl { Dock = DockStyle.Fill };
        input.Controls.Add(sections);
        var road = new TabPage("접근로·교통량");
        var assumptions = new TabPage("지침 예제 가정");
        var phase = new TabPage("상충 확인");
        sections.TabPages.AddRange([road, assumptions, phase]);
        Columns(traffic, "방위", "차로 수", "좌 승용", "좌 중차량", "직 승용", "직 중차량", "우 승용", "우 중차량");
        traffic.Columns[0].ReadOnly = true;
        traffic.Columns[0].Frozen = true;
        traffic.Columns.Add(new DataGridViewComboBoxColumn { HeaderText = "보정", Items = { "자동", "직접", "보호좌회전", "저장 보정" } });
        Columns(traffic, "차로폭 (m)", "경사 (%)", "좌회전 반경 (m)", "직접 보정곱", "출처");
        traffic.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        foreach (DataGridViewColumn col in traffic.Columns)
            col.Width = DesktopTheme.Px(traffic, col.Index switch { 0 or 1 => 74, 8 or 11 or 12 => 138, 13 => 190, _ => 106 });
        foreach (var (label, position) in new[] { ("−",1), ("+",3), ("차로별 상세",4) })
        {
            var button = new DataGridViewButtonColumn
            {
                HeaderText = label, Text = label, UseColumnTextForButtonValue = true,
                Width = DesktopTheme.Px(traffic,position == 4 ? 108 : 42)
            };
            traffic.Columns.Add(button);
            button.DisplayIndex = position;
        }
        traffic.CellContentClick += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 14 || !traffic.EndEdit()) return;
            var arm = (Bearing)traffic.Rows[e.RowIndex].Cells[0].Value!;
            Guard(() =>
            {
                if (e.ColumnIndex == 16) EditLane(arm,0);
                else ChangeArm(arm, e.ColumnIndex == 14 ? -1 : 1);
            });
        };
        var row = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top };
        row.Controls.AddRange(conditions);
        var code = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = DesktopTheme.Px(this, 82),
            AccessibleName = "편집 방위", DataSource = Enum.GetValues<Bearing>() };
        row.Controls.Add(code);
        void Edit(string name, Action<Bearing> action)
        {
            var button = new RoundedButton { Text = name, AutoSize = true };
            button.Click += (_, _) => Guard(() => action((Bearing)code.SelectedItem!));
            row.Controls.Add(button);
        }
        Edit("방향 추가·제외", b => ChangeArm(b, 0));
        var defaults = new ContextMenuStrip();
        foreach (var count in new[] { 3,4,5,6 })
            defaults.Items.Add($"{count}지 기본 배치",null,(_,_) => Guard(() => SelectCount(count)));
        Edit("기본 배치", _ => defaults.Show(row,0,row.Height));
        Disposed += (_,_) => defaults.Dispose();
        diagram.Change = (code, delta) => Guard(() => ChangeArm(code, delta));
        correction.MaximumSize = new Size(600,0);
        road.SizeChanged += (_,_) => correction.MaximumSize = new Size(Math.Max(100,road.ClientSize.Width-12),0);
        row.TabIndex = 0;
        diagram.TabStop = false;
        traffic.TabIndex = 1;
        road.Controls.AddRange([traffic, correction, diagram, row]);
        Columns(settings, "항목", "값", "구분");
        settings.Columns[0].ReadOnly = settings.Columns[2].ReadOnly = true;
        var parameters = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        parameters.Controls.AddRange([new Label { AutoSize = true, Text = "교차로 설계 지침 235~238쪽" }, basis]);
        parameters.TabIndex = 0;
        settings.TabIndex = 1;
        assumptions.Controls.AddRange([settings, parameters]);
        Columns(conflicts, "현시", "이동 1", "이동 2", "검토 내용");
        conflicts.ReadOnly = true;
        var proof = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        proof.Controls.AddRange([new Label { AutoSize = true, Text = "불러온 신호계획 · 동시 통행 근거" }, evidence]);
        proof.TabIndex = 0;
        conflicts.TabIndex = 1;
        phase.Controls.AddRange([conflicts, proof]);
        results.ReadOnly = true;
        Columns(results, "방위·차로군", "포화교통류율", "용량", "수요", "포화도");
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        void Add(string label, Action action)
        {
            var button = new RoundedButton { AutoSize = true, Text = label };
            button.Click += (_, _) => Guard(action);
            buttons.Controls.Add(button);
        }
        Add("차트 복사", () => { using var bitmap = plot.Export(); Clipboard.SetImage(bitmap); });
        Add("PNG 저장", () =>
        {
            using var dialog = SaveLocation.CreateDialog("PNG|*.png", "png");
            if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
            using var bitmap = plot.Export();
            bitmap.Save(dialog.FileName, System.Drawing.Imaging.ImageFormat.Png);
            SaveLocation.RememberFile(dialog.FileName);
        });
        Add("상세 차트", () =>
        {
            using var bitmap = plot.Export(true);
            using var dialog = new Form { Text = "상세 차트 · 1800px", StartPosition = FormStartPosition.CenterParent,
                Size = new Size(760,760), AutoScroll = true };
            dialog.Controls.Add(new PictureBox { SizeMode = PictureBoxSizeMode.AutoSize, Image = bitmap });
            dialog.ShowDialog(ThemedDialog.TopLevelOwner(this));
        });
        illustrations.Controls.AddRange([plot, decisive]);
        illustrations.Height = DesktopTheme.Px(this,260);
        decisive.Width = DesktopTheme.Px(this,230);
        buttons.Visible = false;
        illustrations.VisibleChanged += (_, _) => buttons.Visible = illustrations.Visible;
        reason.SizeChanged += (_, _) => reason.Invalidate();
        output.SizeChanged += (_, _) => reason.MaximumSize = new Size(Math.Max(100,output.ClientSize.Width-10), 0);
        output.AutoScroll = true;
        results.Dock = DockStyle.Top;
        results.Height = DesktopTheme.Px(this,210);
        output.Controls.AddRange([results, illustrations, buttons, reason, cards]);
        Controls.AddRange([tabs, tools, bar]);
        foreach (var check in conditions) check.CheckedChanged += (_, _) => Changed();
        basis.TextChanged += (_, _) => Changed();
        evidence.TextChanged += (_, _) => { Changed(); ReviewConflicts(); };
        traffic.CellValueChanged += (_, e) =>
        {
            if (loading || e.RowIndex < 0) return;
            Changed();
            if (e.ColumnIndex == 1) DrawArms();
            if (e.ColumnIndex is 8 or 11 or 12) ShowCorrection();
        };
        settings.CellValueChanged += (_, e) =>
        {
            if (loading || e.ColumnIndex != 1 || e.RowIndex < 0) return;
            Mark(e.RowIndex);
            Changed();
        };
        FormClosing += (_, e) => e.Cancel = IsDirty && AppMessage.AskToSaveChanges(this) switch
        {
            DialogResult.Yes => !SaveProject(false), DialogResult.No => false, _ => true
        };
        LoadModel(Example(false), null, false);
    }

    private void Changed()
    {
        if (loading) return;
        IsDirty = true;
        status.Text = "입력 변경 · F5로 분석";
        AnalysisPresentation.Clear(this);
        Text = "입체화검토 · " + (DocumentPath == null ? "새 분석" : Path.GetFileName(DocumentPath)) + " *";
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action);

    private static GradeProject Example(bool populated)
    {
        var codes = new[] { Bearing.SB, Bearing.WB, Bearing.NB, Bearing.EB };
        return new(new(codes, codes.Select(code => new Approach(code, 2,
            new(new(populated ? 100 : 0), new(populated ? 1800 : 0), new(populated ? 120 : 0)),
            Correction.Automatic("도로용량편람 2026"))), new(populated, populated, populated, populated)));
    }

    internal void Open(string? requested)
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        Guard(() =>
        {
            var import = Path.GetExtension(file).Equals(".igr3", StringComparison.OrdinalIgnoreCase);
            GradeProject model;
            if (import)
            {
                var test = new Preconditions(false, false, false, false);
                var read = IgrImport.Read(file, test);
                if (read.Project == null && read.Reentry.Any(t => t.Contains("녹색시간·실시간")))
                {
                    var answer = MessageBox.Show(this, "우회전 부가용량 단위를 확인하세요.\n예 = 녹색시간당, 아니요 = 실제 시간당",
                        "단위 확인", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button3);
                    if (answer == DialogResult.Cancel) return;
                    read = IgrImport.Read(file, test, answer == DialogResult.Yes ? RightUnit.PerGreenHour : RightUnit.PerClockHour);
                }
                model = read.Project ?? throw new ArgumentException("지원하지 않는 .igr3 형식 또는 필수 입력 누락 · " + string.Join(", ", read.Reentry));
            }
            else model = GradeFiles.Read(file);
            LoadModel(model, import ? null : file, import);
            RecentFiles.AddOpened(file);
        });
    }

    private bool SaveProject(bool choose)
    {
        var path = DocumentPath;
        if (path == null || choose)
        {
            using var dialog = SaveLocation.CreateDialog(Program.SaveProjectFilter, "khca26");
            if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return false;
            path = dialog.FileName;
        }
        if (ProjectSavePath.Resolve(this, path, out _) is not { } target) return false;
        return Guard(() =>
        {
            GradeFiles.Write(target, ReadModel());
            DocumentPath = target;
            RecentFiles.Add(target);
            SaveLocation.RememberFile(target);
            IsDirty = false;
            Text = "입체화검토 · " + Path.GetFileName(target);
            status.Text = "저장 완료";
        });
    }
}
