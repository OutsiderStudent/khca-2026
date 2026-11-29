using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using Khcm.Calculations;
using Khcm.LegacyFiles;
using KHCM2019.신호교차로;

namespace Khcm.Desktop;

internal sealed class AnalysisWindow : Form
{
    private readonly DataGridView results = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, RowHeadersVisible = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells,
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True },
        DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True, Padding = new Padding(3, 2, 3, 2) },
        BackgroundColor = SystemColors.Window,
        SelectionMode = DataGridViewSelectionMode.CellSelect,
    };
    private readonly ToolStripStatusLabel status = new() { Text = "분석 메뉴를 선택하거나 파일을 끌어 놓으세요." };
    private readonly ToolStripButton execute = new("분석 실행") { Enabled = false, ToolTipText = "분석 실행 (F5)" };
    private readonly ToolStripButton optimize = new("신호 최적화") { Enabled = false };
    private readonly ToolStripButton export = new("CSV 내보내기") { Enabled = false, ToolTipText = "현재 표의 항목을 CSV로 내보내기" };
    private readonly ToolStripButton open = new("파일 열기") { ToolTipText = "파일 열기 (Ctrl+O)" };
    private readonly ToolStripTextBox search = new() { AccessibleName = "결과 항목 검색", Width = 145 };
    private readonly ToolStripButton changes = new("변경값만") { CheckOnClick = true, Enabled = false };
    private readonly ToolStripLabel resultCount = new();
    private const string AllGroups = "전체 항목";
    private const string AllApproaches = "전체 접근로";
    private static readonly string[] DetailGroups =
        ["주요 결과", "접근로별 결과", "구간·이동류별 결과", "현시 시간", "기본 정보", "분석 조건", "접근로 입력", "구간·이동류 입력", "계산 상세"];
    private static readonly string[] PrimaryResultTerms =
        ["서비스수준", "평균제어지체", "교차로지체", "평균밀도", "평균통행속도", "교차로교통량", "전체교통량", "상충횟수"];
    private readonly ToolStripComboBox detailGroup = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, AccessibleName = "상세 비교 항목 구분" };
    private readonly ToolStripComboBox detailApproach = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 116, AccessibleName = "상세 비교 접근로" };
    private readonly Label emptyResults = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
    private readonly AnalysisResultsView summary = new();
    private readonly TabControl resultTabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage summaryPage = new("분석 결과");
    private readonly TabPage detailPage = new("상세 비교표");
    private ResultRow[] resultRows = [];
    private readonly TreeView menu = new() { Dock = DockStyle.Fill, HideSelection = false, ShowRootLines = false };
    private readonly Dictionary<AnalysisMenu, TreeNode> menuNodes = new();
    private readonly Panel filePanel = new() { Dock = DockStyle.Fill };
    private readonly FacilityPanel facilityPanel = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly Label heading = new()
    {
        AutoSize = true, Font = new Font("맑은 고딕", 14, FontStyle.Bold), Margin = new Padding(4, 2, 4, 8),
    };
    private readonly Label document = new()
    {
        Dock = DockStyle.Fill, AutoEllipsis = true, MinimumSize = new Size(0, 30), Height = 30,
        TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 8, 0),
        BackColor = Color.FromArgb(228, 239, 249), ForeColor = Color.FromArgb(26, 56, 86), Visible = false,
    };
    private AnalysisMenu? currentMenu;
    private string? currentFile;
    private object? currentData;
    private object? calculatedData;
    private readonly ToolStripButton newAnalysis = new("새 분석") { ToolTipText = "새 분석 (Ctrl+N)" };
    private readonly ToolStripButton edit = new("조건 편집") { Enabled = false, ToolTipText = "조건 편집 (Ctrl+E)" };
    private readonly ToolStripSplitButton save = new("저장") { Enabled = false, ToolTipText = "저장 (Ctrl+S)" };
    private bool dirty;
    private bool selectingForOpen;
    private bool calculating;
    private bool updatingDetailFilters;

    public AnalysisWindow(string? startupFile)
    {
        Text = "KHCM 2013";
        Font = new Font("맑은 고딕", 10);
        MinimumSize = new Size(800, 520);
        ClientSize = new Size(1120, 700);
        StartPosition = FormStartPosition.CenterScreen;

        var toolbarRenderer = new AnalysisToolbarRenderer(execute);
        open.Click += (_, _) => OpenFile();
        newAnalysis.Click += (_, _) => NewAnalysis();
        edit.Click += (_, _) => EditAnalysis();
        save.ButtonClick += (_, _) => SaveProject();
        save.DropDownItems.Add("다른 이름으로 저장…", null, (_, _) => SaveProject(saveAs: true));
        var register = new ToolStripButton("확장자 연결");
        register.Click += (_, _) => RegisterAssociation();
        var commands = CreateToolbar(toolbarRenderer, newAnalysis, open, edit, save, new ToolStripSeparator(), register);
        execute.Click += async (_, _) => await CalculateAsync();
        optimize.Click += (_, _) => OptimizeSignal();
        export.Click += (_, _) => Export();
        search.TextBox.PlaceholderText = "결과 항목 검색";
        search.TextChanged += (_, _) => RenderResults();
        search.TextBox.KeyDown += (_, e) =>
        {
            if (RunShortcut(e.KeyData)) e.Handled = e.SuppressKeyPress = true;
        };
        changes.CheckedChanged += (_, _) => RenderResults();
        var toolbar = CreateToolbar(toolbarRenderer, execute, optimize);
        summary.EditRequested += (_, _) => EditAnalysis();
        summary.CalculateRequested += async (_, _) => await CalculateAsync();
        var detailToolbar = CreateToolbar(toolbarRenderer, export, new ToolStripSeparator(), search, changes);
        var detailFilters = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Dock = DockStyle.Fill };
        detailFilters.Items.AddRange([new ToolStripLabel("상세 항목"), detailGroup, detailApproach, resultCount]);
        detailGroup.SelectedIndexChanged += (_, _) =>
        {
            if (updatingDetailFilters) return;
            RefreshApproachFilter();
            RenderResults();
        };
        detailApproach.SelectedIndexChanged += (_, _) =>
        {
            if (!updatingDetailFilters) RenderResults();
        };

        results.Columns.Add("name", "항목");
        results.Columns.Add("stored", "저장값");
        results.Columns.Add("calculated", "재계산값");
        results.Columns["name"].FillWeight = 210;
        var fileLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty,
        };
        fileLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        fileLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        fileLayout.Controls.Add(toolbar, 0, 0);
        var resultBody = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        resultBody.Controls.Add(results);
        resultBody.Controls.Add(emptyResults);
        var detailLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        detailLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detailLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detailLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        detailLayout.Controls.Add(detailToolbar, 0, 0);
        detailLayout.Controls.Add(detailFilters, 0, 1);
        detailLayout.Controls.Add(resultBody, 0, 2);
        summaryPage.Controls.Add(summary);
        detailPage.Controls.Add(detailLayout);
        resultTabs.TabPages.AddRange([summaryPage, detailPage]);
        fileLayout.Controls.Add(resultTabs, 0, 1);
        filePanel.Controls.Add(fileLayout);

        var content = new Panel { Dock = DockStyle.Fill };
        content.Controls.Add(facilityPanel);
        content.Controls.Add(filePanel);
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(10, 10, 10, 4) };
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.Controls.Add(heading, 0, 0);
        right.Controls.Add(document, 0, 1);
        right.Controls.Add(commands, 0, 2);
        right.Controls.Add(content, 0, 3);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 218));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(menu, 0, 0);
        layout.Controls.Add(right, 1, 0);

        foreach (var group in AnalysisMenu.Items.GroupBy(item => item.Group))
        {
            var parent = menu.Nodes.Add(group.Key);
            foreach (var item in group)
            {
                var node = parent.Nodes.Add(item.Title);
                node.Tag = item;
                menuNodes.Add(item, node);
            }
            parent.Expand();
        }
        menu.BeforeSelect += (_, e) => e.Cancel = e.Node?.Tag is not AnalysisMenu target ||
            (!selectingForOpen && target != currentMenu && (calculating || !CanLeave()));
        menu.AfterSelect += (_, e) =>
        {
            if (e.Node?.Tag is AnalysisMenu selected)
            {
                SelectMenu(selected);
            }
        };

        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(status);
        Controls.Add(layout);
        Controls.Add(statusStrip);
        menu.SelectedNode = menuNodes[AnalysisMenu.Items[0]];
        RegisterFileDrop(this);
        facilityPanel.ProjectChanged += (_, _) => SetDirty(true);
        FormClosing += (_, e) => e.Cancel = calculating || !CanLeave();

        if (startupFile is not null)
        {
            Shown += (_, _) => LoadFile(startupFile);
        }
    }

    private static ToolStrip CreateToolbar(ToolStripRenderer renderer, params ToolStripItem[] items)
    {
        var strip = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Dock = DockStyle.Fill, Padding = new Padding(4, 2, 4, 2) };
        if (!SystemInformation.HighContrast)
        {
            strip.Renderer = renderer;
            strip.BackColor = Color.FromArgb(236, 240, 244);
        }
        foreach (var item in items)
        {
            if (item is not (ToolStripButton or ToolStripSplitButton)) continue;
            item.Padding = new Padding(8, 3, 8, 3);
            item.Margin = new Padding(0, 2, 5, 2);
        }
        strip.Items.AddRange(items);
        return strip;
    }

    private void SelectMenu(AnalysisMenu selected)
    {
        if (currentMenu == selected)
        {
            return;
        }

        currentMenu = selected;
        heading.Text = selected.Title;
        facilityPanel.Visible = selected.Extension is null;
        filePanel.Visible = selected.Extension is not null;
        currentFile = null;
        currentData = calculatedData = null;
        optimize.Available = selected.Extension == ".nks";
        optimize.Enabled = false;
        execute.Enabled = export.Enabled = edit.Enabled = save.Enabled = false;
        save.Enabled = selected.Extension is null;
        if (selected.Extension is null)
            facilityPanel.StartNew();
        SetDirty(false);
        ResetResults();
        status.Text = selected.Extension is null
            ? "2013 도로용량편람 제5장"
            : "새 분석을 시작하거나 기존 분석 파일을 끌어 놓으세요.";
    }

    private void RegisterFileDrop(Control control)
    {
        control.AllowDrop = true;
        control.DragEnter += (_, e) =>
            e.Effect = DroppedFile(e) is null ? DragDropEffects.None : e.AllowedEffect & DragDropEffects.Copy;
        control.DragDrop += (_, e) =>
        {
            if (DroppedFile(e) is { } path)
            {
                LoadFile(path);
            }
        };
        foreach (Control child in control.Controls)
        {
            RegisterFileDrop(child);
        }
    }

    private static string? DroppedFile(DragEventArgs e) =>
        e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } paths &&
        (AnalysisMenu.ForFile(paths[0]) is not null || AnalysisProjectFile.IsProject(paths[0])) && File.Exists(paths[0])
            ? paths[0]
            : null;

    private void OpenFile()
    {
        if (calculating) return;
        var supported = string.Join(";", AnalysisMenu.Items.Where(item => item.Extension is not null).Select(item => $"*{item.Extension}").Prepend("*.khcm"));
        using var dialog = new OpenFileDialog
        {
            Title = "분석 파일 열기",
            Filter = $"지원하는 분석 파일|{supported}|KHCM 분석 프로젝트|*.khcm",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadFile(dialog.FileName);
        }
    }

    private void LoadFile(string path)
    {
        if (calculating) return;
        try
        {
            var (extension, data, result) = AnalysisProjectFile.IsProject(path)
                ? AnalysisProjectFile.Read(path)
                : (Path.GetExtension(path), LegacyAnalysisFile.Read(path), null);
            var target = data is FacilityProject
                ? AnalysisMenu.Items.Single(item => item.Extension is null)
                : AnalysisMenu.ForExtension(extension) ?? throw new InvalidDataException("지원하는 분석 파일을 선택하세요.");
            if (data is FacilityProject facilityData)
                facilityPanel.ValidateProject(facilityData);
            if (!CanLeave()) return;

            selectingForOpen = true;
            try { menu.SelectedNode = menuNodes[target]; }
            finally { selectingForOpen = false; }
            if (data is FacilityProject project)
            {
                facilityPanel.LoadProject(project);
                currentFile = path;
            }
            else
            {
                SetData(path, data, result);
            }
            SetDirty(false);
            status.Text = $"{DisplayText.WithoutLegacyBrand(Path.GetFileName(path))} 열기 완료";
        }
        catch (Exception error)
        {
            ShowError(error);
        }
    }

    private void SetData(string? path, object data, object? result = null)
    {
        currentFile = path;
        currentData = data;
        calculatedData = result;
        execute.Enabled = edit.Enabled = save.Enabled = true;
        optimize.Enabled = data is 신호교차로데이터처리;
        ResetResults();
        Populate(data, result);
    }

    private void NewAnalysis()
    {
        if (currentMenu is null || calculating || !CanLeave())
            return;
        if (currentMenu.Extension is null)
        {
            facilityPanel.StartNew();
            currentFile = null;
            SetDirty(false);
            status.Text = "새 종합분석 · 소구간 또는 시간대별 교통량을 입력하세요.";
            return;
        }
        try
        {
            var data = AnalysisDefaults.Create(currentMenu.Extension);
            using var editor = new InputEditor(currentMenu.Title, data);
            if (editor.ShowDialog(this) == DialogResult.OK)
            {
                SetData(null, data);
                SetDirty(true);
                status.Text = "입력 완료 · 분석 실행을 누르세요.";
            }
        }
        catch (Exception error)
        {
            ShowError(error);
        }
    }

    private void EditAnalysis()
    {
        if (currentMenu is null || currentData is null || calculating)
            return;
        try
        {
            var data = AnalysisProjectFile.Copy(currentData);
            using var editor = new InputEditor(currentMenu.Title, data);
            if (editor.ShowDialog(this) == DialogResult.OK)
            {
                SetData(currentFile, data);
                SetDirty(true);
                status.Text = "조건 편집 완료 · 분석 실행을 누르세요.";
            }
        }
        catch (Exception error)
        {
            ShowError(error);
        }
    }

    private bool SaveProject(bool saveAs = false)
    {
        if (currentMenu is null || currentMenu.Extension is not null && currentData is null)
            return false;
        var extension = currentMenu.Extension ?? AnalysisProjectFile.Facility;
        var destination = currentFile;
        if (saveAs || destination is null || !AnalysisProjectFile.IsProject(destination))
        {
            using var dialog = new SaveFileDialog
            {
                Title = "분석 프로젝트 저장",
                Filter = "KHCM 분석 프로젝트|*.khcm", DefaultExt = "khcm",
                FileName = DisplayText.WithoutLegacyBrand(Path.GetFileNameWithoutExtension(currentFile) ?? currentMenu.Title),
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            destination = dialog.FileName;
        }
        try
        {
            var data = currentMenu.Extension is null ? facilityPanel.ReadProject() : currentData!;
            AnalysisProjectFile.Write(destination, extension, data, calculatedData);
            currentFile = destination;
            SetDirty(false);
            status.Text = $"{DisplayText.WithoutLegacyBrand(Path.GetFileName(destination))} 저장 완료";
            return true;
        }
        catch (Exception error)
        {
            ShowError(error);
            return false;
        }
    }

    private void SetDirty(bool changed)
    {
        dirty = changed;
        var name = Path.GetFileName(currentFile) ?? currentMenu?.Title;
        Text = name is null ? "KHCM 2013" : $"{DisplayText.WithoutLegacyBrand(name)}{(dirty ? " *" : "")} · KHCM 2013";
        document.Text = currentFile is null ? "새 분석 · 저장되지 않음"
            : $"열린 파일  {Path.GetFileName(currentFile)}{(dirty ? "  ·  저장되지 않은 변경 사항" : "")}";
        document.AccessibleDescription = currentFile;
        document.Visible = currentFile is not null || currentData is not null;
    }

    private bool CanLeave() => !dirty ||
        (MessageBox.Show(this, "현재 분석을 저장하시겠습니까?", "저장하지 않은 변경 사항",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1) switch
        {
            DialogResult.Yes => SaveProject(),
            DialogResult.No => true,
            _ => false,
        });

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) =>
        RunShortcut(keyData) || base.ProcessCmdKey(ref msg, keyData);

    private bool RunShortcut(Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.N: NewAnalysis(); return true;
            case Keys.Control | Keys.O: OpenFile(); return true;
            case Keys.Control | Keys.S when save.Enabled: SaveProject(); return true;
            case Keys.Control | Keys.Shift | Keys.S when save.Enabled: SaveProject(saveAs: true); return true;
            case Keys.Control | Keys.E when edit.Enabled: EditAnalysis(); return true;
            case Keys.Control | Keys.F when filePanel.Visible:
                resultTabs.SelectedTab = detailPage;
                if (detailGroup.Items.Contains(AllGroups)) detailGroup.SelectedItem = AllGroups;
                search.Focus();
                return true;
            case Keys.F5 when execute.Enabled: _ = CalculateAsync(); return true;
            default: return false;
        }
    }

    private void RegisterAssociation()
    {
        try
        {
            ProjectAssociation.Register();
            MessageBox.Show(this, ".khcm 파일 연결을 등록했습니다. 더블클릭 시 앱 선택이 표시되면 KHCM 2013을 선택하세요.",
                "KHCM 2013", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error)
        {
            ShowError(error);
        }
    }

    private async Task CalculateAsync()
    {
        if (currentData is not { } input || calculating) return;
        calculating = true;
        execute.Enabled = edit.Enabled = save.Enabled = newAnalysis.Enabled = open.Enabled = optimize.Enabled = false;
        status.Text = "분석 실행 중…";
        if (calculatedData is null) summary.ShowResult(null, input, calculating: true);
        try
        {
            var calculated = await Task.Run(() =>
            {
                var data = AnalysisProjectFile.Copy(input);
                AnalysisRunner.Calculate(data);
                return data;
            });
            calculatedData = calculated;
            Populate(input, calculated);
            SetDirty(true);
            status.Text = "분석 완료";
        }
        catch (Exception error)
        {
            ShowError(error);
        }
        finally
        {
            calculating = false;
            if (calculatedData is null) summary.ShowResult(null, input);
            execute.Enabled = edit.Enabled = save.Enabled = newAnalysis.Enabled = open.Enabled = true;
            optimize.Enabled = currentData is 신호교차로데이터처리;
        }
    }

    private void OptimizeSignal()
    {
        if (calculating || currentData is not 신호교차로데이터처리 signal) return;
        try
        {
            using var dialog = new SignalOptimizationDialog(signal);
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result is not { Candidate: var plan }) return;
            var updated = SignalTimingOptimizer.Copy(signal);
            SignalTimingOptimizer.SetTiming(updated, plan.Cycle, plan.Green);
            SetData(currentFile, updated, plan.Results);
            SetDirty(true);
            status.Text = $"신호 현시 적용 완료 · 주기 {plan.Cycle:0.##}초";
        }
        catch (Exception error)
        {
            ShowError(error);
        }
    }

    private void Populate(object stored, object? calculated)
    {
        var before = ReadFields(stored, stored);
        var after = calculated is null ? null : ReadFields(calculated, stored);
        resultRows = before.Select(pair =>
        {
            var field = pair.Value;
            var computed = after is not null && after.TryGetValue(pair.Key, out var value) ? value.Value : null;
            var isResult = field.Group is "주요 결과" or "접근로별 결과" or "구간·이동류별 결과" or "계산 상세";
            var savedText = isResult ? ResultNumberFormat.Display(field.Value) : FormatValue(field.Value);
            var computedText = isResult ? ResultNumberFormat.Display(computed) : FormatValue(computed);
            return new ResultRow(field.Name, field.Group, field.Direction, savedText, computedText,
                after is not null && FormatValue(field.Value) != FormatValue(computed));
        }).ToArray();
        changes.Enabled = after is not null;
        RefreshDetailFilters();
        RenderResults();
        summary.ShowResult(calculated, stored);
        resultTabs.SelectedTab = summaryPage;
    }

    private void ResetResults()
    {
        resultRows = [];
        changes.Enabled = changes.Checked = false;
        search.Text = "";
        RefreshDetailFilters();
        RenderResults();
        summary.ShowResult(null);
        resultTabs.SelectedTab = summaryPage;
    }

    private void RenderResults()
    {
        var query = search.Text.Trim();
        var group = detailGroup.SelectedItem as string;
        var direction = detailApproach.Available ? detailApproach.SelectedItem as string : null;
        var scoped = resultRows.Where(row => (group is null or AllGroups || row.Group == group) &&
            (direction is null or AllApproaches || row.Direction == direction)).ToArray();
        var shown = scoped.Where(row =>
            (row.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
             row.Group.Contains(query, StringComparison.CurrentCultureIgnoreCase)) &&
            (!changes.Checked || row.Changed)).ToArray();
        results.SuspendLayout();
        try
        {
            results.Rows.Clear();
            var rows = new DataGridViewRow[shown.Length];
            for (var index = 0; index < shown.Length; index++)
            {
                var item = shown[index];
                var row = new DataGridViewRow();
                row.CreateCells(results, item.Name, item.Stored, item.Computed);
                if (item.Changed)
                    row.Cells[2].Style.BackColor = Color.LemonChiffon;
                rows[index] = row;
            }
            if (rows.Length > 0) results.Rows.AddRange(rows);
            results.ClearSelection();
            emptyResults.Text = resultRows.Length > 0 ? "선택한 조건에 맞는 항목이 없습니다."
                : "왼쪽에서 분석 유형을 선택한 뒤 ‘새 분석’ 또는 ‘파일 열기’를 누르세요.";
            emptyResults.Visible = rows.Length == 0;
            results.Visible = rows.Length > 0;
            resultCount.Text = resultRows.Length == 0 ? "" : $"{rows.Length:N0} / {scoped.Length:N0}";
            export.Enabled = rows.Length > 0;
        }
        finally { results.ResumeLayout(); }
    }

    private void RefreshDetailFilters()
    {
        var groups = resultRows.Select(row => row.Group).ToHashSet();
        var selected = detailGroup.SelectedItem as string;
        updatingDetailFilters = true;
        try
        {
            detailGroup.Items.Clear();
            detailGroup.Items.AddRange(DetailGroups.Where(groups.Contains).Append(AllGroups).ToArray());
            if (groups.Count > 0)
                detailGroup.SelectedItem = selected is not null && detailGroup.Items.Contains(selected) ? selected : detailGroup.Items[0];
            RefreshApproachFilter();
            detailGroup.Enabled = resultRows.Length > 0;
        }
        finally { updatingDetailFilters = false; }
    }

    private void RefreshApproachFilter()
    {
        var group = detailGroup.SelectedItem as string;
        var selected = detailApproach.SelectedItem as string;
        var available = resultRows.Where(row => row.Group == group && row.Direction is not null)
            .Select(row => row.Direction).ToHashSet();
        var all = SignalTopology.Directions.Where(available.Contains).Prepend(AllApproaches).ToArray();
        var wasUpdating = updatingDetailFilters;
        updatingDetailFilters = true;
        try
        {
            detailApproach.Items.Clear();
            detailApproach.Items.AddRange(all);
            detailApproach.SelectedItem = selected is not null && detailApproach.Items.Contains(selected) ? selected : AllApproaches;
            detailApproach.Available = available.Count > 0;
        }
        finally { updatingDetailFilters = wasUpdating; }
    }

    private sealed record ResultRow(string Name, string Group, string? Direction, string Stored, string Computed, bool Changed);
    private sealed record DetailValue(string Name, string Group, string? Direction, object? Value);

    private static Dictionary<string, DetailValue> ReadFields(object source, object input)
    {
        var fields = new Dictionary<string, DetailValue>();
        var type = input.GetType();
        var module = type.Name.Replace("데이터처리", "", StringComparison.Ordinal);
        var signal = input as 신호교차로데이터처리;
        object? ReadInput(string field) => type.GetField(field)?.GetValue(input);
        var mode = AnalysisInputOptions.ModeField(module) is { } modeField ? ReadInput(modeField) as string ?? "" : "";
        var sequenceLimit = module switch
        {
            "대중교통" => mode == "운행시격 및 운행시간 산정" ? 0 : Count("v정류장수"),
            "다차로도로" or "도시및교외간선도로" => Count("v소구간수"),
            "이차로도로" => AnalysisInputOptions.Uses(module, "v신호교차로수", mode, ReadInput) ? Count("v신호교차로수") : 0,
            "자전거도로" => Count("v도시가로상_신호교차로수"),
            _ => int.MaxValue,
        };
        int Count(string field) => (int)Math.Clamp(Convert.ToDecimal(ReadInput(field), CultureInfo.CurrentCulture), 0, 100);
        bool InactiveDirection(string direction) => ReadInput($"vd{direction}_접근로활성") is false;
        void Read(object value, string keyPrefix, string labelPrefix, int depth, string? inheritedGroup, string? inheritedDirection)
        {
            if (depth > 3)
            {
                return;
            }
            foreach (var field in value.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (depth == 0 && !AnalysisInputOptions.Uses(module, field.Name, mode, ReadInput))
                    continue;
                var item = field.GetValue(value);
                var name = keyPrefix + field.Name;
                var isInput = InputEditor.IsAnalysisInput(value.GetType(), field.Name);
                var direction = inheritedDirection ?? SignalTopology.Directions.FirstOrDefault(code =>
                    field.Name.StartsWith($"v{code}_", StringComparison.Ordinal) ||
                    field.Name.StartsWith($"vd{code}_", StringComparison.Ordinal));
                if (direction is not null && depth == 0)
                {
                    if (InactiveDirection(direction)) continue;
                    if (module == "회전교차로" && field.Name[1..].Split('_') is [_, var destination] &&
                        SignalTopology.Directions.Contains(destination) &&
                        (InactiveDirection(destination) || direction == destination && ReadInput(field.Name) is 0))
                        continue;
                }
                var group = inheritedGroup ?? DetailGroupFor(value, field.Name, isInput, direction);
                if (sequenceLimit != int.MaxValue && item is IList && isInput && group == "분석 조건")
                    group = "구간·이동류 입력";
                var label = labelPrefix + DetailFieldLabel(value, field.Name);
                if (direction is not null && inheritedDirection is null)
                {
                    var separator = field.Name.IndexOf('_');
                    label = labelPrefix + $"{direction} / {AnalysisInputOptions.Label(field.Name[(separator + 1)..])}";
                }
                if (field.FieldType == typeof(string) || field.FieldType.IsPrimitive || field.FieldType == typeof(decimal) ||
                    AnalysisInputOptions.Metadata.Contains(field.Name))
                {
                    fields.Add(name, new DetailValue(label, group, direction, item));
                }
                else if (item is IList sequence && item is not Array { Rank: > 1 })
                {
                    var limit = depth == 0 ? sequenceLimit : int.MaxValue;
                    if (module == "자전거도로" && field.Name is "v도시가로상_링크길이" or "v도시가로상_자전거순행속도" or "v도시가로상_링크_순행시간")
                        limit = sequenceLimit + 1;
                    for (var i = 0; i < Math.Min(sequence.Count, limit); i++)
                    {
                        if (!IsActiveDetailElement(value, field.Name, i, inheritedDirection, signal) || sequence[i] is not { } entry)
                        {
                            continue;
                        }
                        var elementName = $"{name} ({i + 1})";
                        var elementLabel = $"{label} ({i + 1})";
                        if (entry.GetType().Assembly == typeof(AnalysisRunner).Assembly)
                        {
                            if (value is 신호교차로데이터처리 && field.Name is "접근로" or "접근로결과" && i < SignalTopology.Directions.Length)
                            {
                                var code = SignalTopology.Directions[i];
                                Read(entry, elementName + " / ", code + " / ", depth + 1,
                                    field.Name == "접근로" ? "접근로 입력" : "접근로별 결과", code);
                            }
                            else if (module == "도시및교외간선도로" && depth == 0)
                            {
                                var section = field.Name switch
                                {
                                    "m신호데이터_lt" => "교차로",
                                    "m중앙버스신호데이터_lt" => "중앙버스 교차로",
                                    "m구간데이터_lt" => "소구간",
                                    _ => label,
                                };
                                Read(entry, elementName + " / ", $"{i + 1} {section} / ", depth + 1, null, direction);
                            }
                            else
                                Read(entry, elementName + " / ", elementLabel + " / ", depth + 1, null, direction);
                        }
                        else if (entry is string or decimal or int or bool or double)
                        {
                            var elementDirection = value is 신호교차로데이터처리 && field.Name == "v접근로활성"
                                ? SignalTopology.Directions[i] : direction;
                            var displayName = field.Name == "v접근로활성" && elementDirection is not null
                                ? $"{elementDirection} / 접근로 사용" : elementLabel;
                            fields.Add(elementName, new DetailValue(displayName, group, elementDirection, entry));
                        }
                    }
                }
            }
        }

        Read(source, "", "", 0, null, null);
        return fields;
    }

    private static bool IsActiveDetailElement(object owner, string field, int index, string? direction, 신호교차로데이터처리? signal)
    {
        if (signal is null) return true;
        if (owner is 신호교차로데이터처리)
        {
            if (field is "접근로" or "접근로결과" or "v접근로활성")
                return index < SignalTopology.Directions.Length && index < signal.v접근로활성.Length && signal.v접근로활성[index];
            if (field is "v현시수활성" or "v녹색시간" or "v황색시간" or "vAllRed" or "v최소녹색시간")
                return index < signal.v현시수활성.Length && signal.v현시수활성[index];
        }
        if (owner is 접근로데이터 && direction is not null && field is "v차로활성" or "v차로유형" or "v초기대기차량대수")
        {
            var approach = signal.접근로[Array.IndexOf(SignalTopology.Directions, direction)];
            return index < approach.v접근로전체차로수 &&
                (approach.v차로활성 is not { } lanes || !lanes.Any(active => active) || index < lanes.Length && lanes[index]);
        }
        return true;
    }

    private static string DetailGroupFor(object owner, string field, bool isInput, string? direction)
    {
        if (AnalysisInputOptions.Metadata.Contains(field) || field == "v분석파일종류") return "기본 정보";
        if (owner is 신호교차로데이터처리)
        {
            if (field == "v접근로활성") return "접근로 입력";
            if (SignalLayoutEditor.Handles(owner, field)) return "현시 시간";
        }
        if (direction is not null) return isInput ? "접근로 입력" : "접근로별 결과";
        if (owner.GetType().Name is "일반신호데이터" or "중앙버스신호데이터" or "구간데이터" ||
            field.StartsWith("v교차로1_", StringComparison.Ordinal) || field.StartsWith("v교차로2_", StringComparison.Ordinal))
            return isInput ? "구간·이동류 입력" : "구간·이동류별 결과";
        if (isInput) return "분석 조건";
        if (field.Contains("구간별", StringComparison.Ordinal) || field.StartsWith("v정류장", StringComparison.Ordinal))
            return "구간·이동류별 결과";
        return PrimaryResultTerms.Any(term => field.Contains(term, StringComparison.Ordinal)) || field is "v밀도" or "v용량" or "v교통량대용량비"
            ? "주요 결과" : "계산 상세";
    }

    private static string DetailFieldLabel(object owner, string field) => (owner, field) switch
    {
        (신호교차로데이터처리, "v교차로교통량") or (_, "v교차로전체교통량pcph") => "교차로 보정교통량 (pcph)",
        (접근로결과데이터, "v접근로교통량") => "접근로 보정교통량 (pcph)",
        (_, "v교차로전체교통량") when owner.GetType().Name == "회전교차로데이터처리" => "지체 산정용 교통량 (대/시)",
        _ => AnalysisInputOptions.Label(field),
    };

    private static string FormatValue(object? value) =>
        DisplayText.WithoutLegacyBrand(Convert.ToString(value, CultureInfo.CurrentCulture));

    private void ShowError(Exception error)
    {
        status.Text = "작업을 완료하지 못했습니다.";
        MessageBox.Show(this, DisplayText.WithoutLegacyBrand(error.Message), "KHCM 분석", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void Export()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "분석표 CSV 내보내기",
            Filter = "CSV 파일|*.csv",
            FileName = $"{DisplayText.WithoutLegacyBrand(Path.GetFileNameWithoutExtension(currentFile) ?? currentMenu?.Title)}-분석표.csv",
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            using var output = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true));
            output.WriteLine("항목,저장값,재계산값");
            foreach (DataGridViewRow row in results.Rows)
            {
                output.WriteLine(string.Join(',', row.Cells.Cast<DataGridViewCell>().Select(cell => Csv(cell.Value))));
            }
            status.Text = $"CSV 저장 완료 · {DisplayText.WithoutLegacyBrand(Path.GetFileName(dialog.FileName))}";
        }
        catch (Exception error)
        {
            ShowError(error);
        }
    }

    private static string Csv(object? value)
    {
        var text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";
        if (text.Length > 0 && "=+-@\t\r".Contains(text[0]) &&
            !decimal.TryParse(text, CultureInfo.CurrentCulture, out _))
        {
            text = "'" + text;
        }
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
}
