namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow : Form, IMessageFilter
{
    private readonly NavigationTree navigation = new()
    {
        Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.None,
        HideSelection = false,
        HotTracking = true,
        FullRowSelect = true,
        ShowLines = false,
        ShowRootLines = false,
        ShowPlusMinus = false,
        AccessibleName = "분석 목록",
    };
    private sealed class NavigationTree : TreeView
    {
        protected override CreateParams CreateParams
        {
            get
            {
                var style = base.CreateParams;
                style.Style |= 0x8000; // TVS_NOHSCROLL. When needed, the list scrolls vertically.
                return style;
            }
        }

        // Native double buffering for the owner-drawn rows (TVS_EX_DOUBLEBUFFER), so hover changes do not flicker.
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SendMessage(Handle, 0x112C, (IntPtr)0x0004, (IntPtr)0x0004);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        // True once the user has used the keyboard in this window (Windows hides focus cues for mouse use).
        internal bool KeyboardCues => ShowFocusCues;

        // Group headings are labels, not stops: arrow keys skip over them to the next analysis.
        protected override void OnAfterSelect(TreeViewEventArgs e)
        {
            if (e.Node is { Parent: null } group && e.Action == TreeViewAction.ByKeyboard)
            {
                var previous = lastItem;
                var forward = previous is null || previous.Parent is null || previous.Parent.Index < group.Index;
                var target = forward ? group.FirstNode : group.PrevNode?.LastNode ?? group.FirstNode;
                if (target is not null) { SelectedNode = target; return; }
            }
            if (e.Node is { Parent: not null } item) lastItem = item;
            base.OnAfterSelect(e);
        }

        protected override void OnBeforeCollapse(TreeViewCancelEventArgs e)
        {
            base.OnBeforeCollapse(e);
            e.Cancel = true;
        }

        private TreeNode? lastItem;
    }

    private readonly AnalysisHost content = new() { Dock = DockStyle.Fill, BackColor = SystemColors.Window };
    private readonly Panel emptyPage = new() { Dock = DockStyle.Fill, BackColor = SystemColors.Window, AutoScroll = true };
    // Open analyses per tool in tab order (user request 2026-12-01: several analyses of a tool as bottom tabs).
    private readonly Dictionary<Type, List<Form>> documents = new();
    private readonly Dictionary<Type, Func<Form>> factories = new();
    private readonly Dictionary<Type, Form> lastActive = new();
    private readonly Dictionary<Form, int> untitledNumbers = new();
    private readonly Dictionary<Type, int> untitledCounters = new();
    private readonly DocumentTabStrip tabStrip = new();
    private readonly Panel toolEmpty = new() { Dock = DockStyle.Fill, BackColor = SystemColors.Window, Visible = false };
    private readonly Label toolEmptyTitle = new() { AutoSize = true, Anchor = AnchorStyles.None };
    private readonly System.Windows.Forms.Timer documentWatch = new() { Interval = 400 };
    private Type? currentTool;
    private readonly Dictionary<Form, AnalysisChrome> chrome = new();
    private readonly AnalysisHost toolsHost = new() { Dock = DockStyle.Fill };
    private readonly Panel statusHost = new() { Dock = DockStyle.Fill };
    private readonly Panel summaryHost = new() { Dock = DockStyle.Right };
    private readonly ToolStrip idleTools = new() { GripStyle = ToolStripGripStyle.Hidden };
    private readonly StatusStrip idleStatus = new() { Dock = DockStyle.Fill };
    private readonly ToolStripMenuItem fileMenu = new("파일"), analysisMenu = new("분석"), resultMenu = new("결과"),
        helpMenu = new("도움말");
    private readonly SlidingTabPill navigationSelection;
    private int expandedNavigationWidth;
    private readonly MotionClock navigationHover;
    private readonly Dictionary<TreeNode, double> hoverStart = new();
    private readonly SplitContainer layout;
    private readonly ResultSidebar sidebar;
    private readonly AnalysisWindows owner;
    private readonly TableLayoutPanel recentPanel = new()
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top,
        Margin = Padding.Empty, AccessibleName = "도구별 최근 분석 파일",
    };
    private readonly Label recentEmpty = new()
    {
        Text = "최근에 열거나 저장한 분석 파일이 없습니다.", AutoSize = true, Anchor = AnchorStyles.None,
    };
    private readonly TableLayoutPanel startLayout = new()
    {
        Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 3,
    };
    private readonly List<TableLayoutPanel> recentGroups = [];
    private int recentColumnCount;
    private readonly MotionToolTip workspaceTips = new();
    private TreeNode? hovered;
    private Font? navigationBold, navigationGroup;
    private readonly Label navigationHeader;
    private bool switching, fittingNavigation, compactNavigation;

    internal Form? ActiveAnalysis { get; private set; }

    internal WorkspaceWindow(AnalysisWindows windows)
    {
        owner = windows;
        if (Program.AppIcon is { } icon) Icon = icon;
        Program.UseTitleIcon(this);
        if (DesktopTheme.CustomColors) DesktopTheme.TitleBar(this);
        Text = Program.ProductName;
        var workArea = Screen.PrimaryScreen?.WorkingArea.Size ?? new Size(1440, 900);
        ClientSize = new Size(Math.Min(1440, workArea.Width - 24), Math.Min(900, workArea.Height - 54));
        MinimumSize = new Size(900, 680);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;

        // Analysis windows that accept dropped files keep their own handlers. Everywhere else
        // (start page, navigation, windows without drop support) the workspace opens the file
        // in the analysis that matches its type.
        AllowDrop = true;
        DragEnter += (_, e) => e.Effect = ProjectOpenPending || DroppedProjects(e.Data).Length == 0 ? DragDropEffects.None : DragDropEffects.Copy;
        DragDrop += (_, e) => OpenSelection(DroppedProjects(e.Data));
        Activated += (_, _) => { badgeWindowActive = true; UpdateBadgeTimer(); };
        Deactivate += (_, _) => { badgeWindowActive = false; UpdateBadgeTimer(); };
        badgeTimer.Tick += (_, _) =>
        {
            UpdateBadgeTimer();
            foreach (var pending in unreadDocuments.Select(form => form.GetType().Name).Distinct())
                InvalidateNode(navigation.Nodes.Find(pending, searchAllChildren: true).FirstOrDefault());
        };

        layout = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Size = ClientSize,
            FixedPanel = FixedPanel.Panel1,
            SplitterDistance = DesktopTheme.Px(this, DesktopTheme.NavigationWidth),
            Panel1MinSize = DesktopTheme.Px(this, 150),
            Panel2MinSize = DesktopTheme.Px(this, 550),
            SplitterWidth = 5,
        };
        navigationSelection = new SlidingTabPill();
        expandedNavigationWidth = layout.SplitterDistance;
        layout.SplitterMoving += (_, e) =>
        {
            if (!compactNavigation && !fittingNavigation)
                expandedNavigationWidth = e.SplitX;
        };
        navigationHover = new MotionClock(RefreshNavigationHover, animateTabs: true, owner: navigation);
        sidebar = new ResultSidebar { Dock = DockStyle.Fill };
        sidebar.ExportRequested += (_, _) => FindExport()?.PerformClick();
        summaryHost.Controls.Add(sidebar);
        AutoHideScroll.Attach(sidebar);
        summaryHost.Visible = false;
        layout.Panel1.Padding = new Padding(DesktopTheme.Px(this, 10), DesktopTheme.Px(this, 12), DesktopTheme.Px(this, 9), DesktopTheme.Px(this, 8));
        navigation.ShowNodeToolTips = false;
        navigation.MouseDown += (_, _) => HideNavigationHint();
        navigation.MouseLeave += (_, _) => HideNavigationHint();
        navigation.ItemHeight = NavigationRowHeight(compact: false);
        if (DesktopTheme.CustomColors)
        {
            BackColor = layout.BackColor = content.BackColor = emptyPage.BackColor = DesktopTheme.Background;
            layout.Panel1.BackColor = navigation.BackColor = toolsHost.BackColor = statusHost.BackColor = DesktopTheme.Surface;
            navigation.DrawMode = TreeViewDrawMode.OwnerDrawAll;
            navigation.DrawNode += DrawNavigationItem;
            navigation.MouseMove += (_, e) => SetNavigationHover(navigation.GetNodeAt(18, e.Y));
            navigation.MouseLeave += (_, _) => SetNavigationHover(null);
            navigationBold = new Font(navigation.Font, FontStyle.Bold);
            navigationGroup = new Font(navigation.Font.FontFamily, Math.Max(8f, navigation.Font.SizeInPoints - 1));
        }

        navigationHeader = new Label
        {
            Text = "분석 도구", Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 34),
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0),
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.AccentText : SystemColors.ControlText,
        };
        var open = new ToolStripButton("파일 열기");
        open.Click += (_, _) => OpenDocument();
        var start = new ToolStripButton("새 분석");
        start.Click += (_, _) => NewDocument();
        idleTools.Font = idleStatus.Font = Font;
        idleTools.Items.AddRange([start, open]);
        if (DesktopTheme.CustomColors) idleTools.Renderer = new AnalysisToolbarRenderer(start);
        AnalysisToolbarRenderer.Prepare(idleTools);
        AddShortcutHints(idleTools);
        idleStatus.SizingGrip = false;
        idleStatus.Items.AddRange([new ToolStripStatusLabel("준비됨"), new ToolStripStatusLabel("2026 도로용량편람")]);
        if (DesktopTheme.CustomColors) idleStatus.BackColor = DesktopTheme.Surface;

        var menu = new MenuStrip { Dock = DockStyle.Fill, AutoSize = false, AccessibleName = "주 메뉴", Font = Font };
        if (DesktopTheme.CustomColors)
        {
            menu.BackColor = DesktopTheme.Surface;
            menu.Renderer = new MenuRenderer();
        }
        var viewMenu = new ToolStripMenuItem("보기");
        menu.Items.AddRange([new ToolStripLabel(Program.ProductName) { Margin = new Padding(12, 0, 10, 0), Font = navigationHeader.Font,
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.AccentText : SystemColors.ControlText },
            fileMenu, analysisMenu, resultMenu, viewMenu, helpMenu]);
        BuildHelpMenu();
        var reduceMotion = new ToolStripMenuItem("모션 줄이기") { CheckOnClick = true, Checked = AppSettings.ReduceMotion };
        reduceMotion.CheckedChanged += (_, _) =>
        {
            AppSettings.ReduceMotion = reduceMotion.Checked;
            UpdateBadgeTimer();
        };
        viewMenu.DropDownItems.Add(reduceMotion);
        fileMenu.DropDownOpening += (_, _) => FillMenu(fileMenu, item =>
            item.Text is "파일 열기" or "열기" || (item.Text ?? "").StartsWith("새 ") || (item.Text ?? "").Contains("저장") || item.Text is Program.ConvertKhcsCommand or "KHCS 환산 조건 내보내기" or "KHCS 운영 입력 내보내기");
        fileMenu.DropDownOpening += (_, _) =>
        {
            AddRecentMenu();
            var exit = new ToolStripMenuItem("끝내기") { ShortcutKeyDisplayString = "Alt+F4" };
            exit.Click += (_, _) => Close();
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(exit);
        };
        foreach (var item in menu.Items.OfType<ToolStripMenuItem>())
            item.DropDownOpening += (_, _) => MotionToolTip.HideShown();
        Move += (_, _) => MotionToolTip.HideShown();
        Deactivate += (_, _) => MotionToolTip.HideShown();
        analysisMenu.DropDownOpening += (_, _) => FillMenu(analysisMenu, item => (item.Text ?? "").Contains("실행") ||
            (item.Text ?? "").Contains("최적화") || (item.Text ?? "").Contains("예제") || (item.Text ?? "").Contains("비교"));
        resultMenu.DropDownOpening += (_, _) => FillMenu(resultMenu, item => (item.Text ?? "").Contains("분석지") || (item.Text ?? "").Contains("CSV"));
        // WinForms exposes Invoke and ExpandCollapse before a menu opens only if it
        // has a child. The commands themselves are rebuilt for the active analysis on opening.
        foreach (var contextualMenu in new[] { fileMenu, analysisMenu, resultMenu })
            contextualMenu.DropDownClosed += (_, _) => EnsureMenuChild(contextualMenu);
        foreach (var contextualMenu in new[] { fileMenu, analysisMenu, resultMenu })
            EnsureMenuChild(contextualMenu);
        MainMenuStrip = menu;

        AddGroup("교차로",
            Item<SignalWindow>("신호교차로", () => windows.ShowSignal()),
            Item<UnsignalizedWindow>("비신호교차로", () => windows.ShowUnsignalized()),
            Item<RoundaboutWindow>("회전교차로", () => windows.ShowRoundabout()),
            Item<GradeWindow>("입체화검토", () => windows.ShowGrade()));
        AddGroup("고속도로",
            Item<HighwayWindow>("고속도로 기본구간", () => windows.ShowHighway()),
            Item<ConnectorWindow>("연결로 접속부", () => windows.ShowConnector()),
            Item<WeavingWindow>("엇갈림구간", () => windows.ShowWeaving()),
            Item<CorridorWindow>("고속도로 종합분석", () => windows.ShowCorridor()));
        AddGroup("일반도로",
            Item<MultilaneWindow>("다차로도로", () => windows.ShowMultilane()),
            Item<TwoLaneWindow>("2차로도로", () => windows.ShowTwoLane()),
            Item<ArterialWindow>("도시부 간선도로", () => windows.ShowArterial()),
            Item<DiamondWindow>("연결로–일반도로 결합부", () => windows.ShowDiamond()));
        AddGroup("기타시설",
            Item<TransitWindow>("대중교통", () => windows.ShowTransit()),
            Item<PedestrianWindow>("보행자시설", () => windows.ShowPedestrian()),
            Item<BicycleWindow>("자전거도로", () => windows.ShowBicycle()));

        // Arrow keys only move through the list, so passing over a large analysis does not build its window.
        // A click opens the item, and Enter or Space opens the focused item from the keyboard.
        // Initial focus and programmatic selections must not open an analysis either.
        navigation.AccessibleDescription = "위아래 방향키로 이동하고 Enter 키로 분석을 엽니다.";
        navigation.GotFocus += (_, _) => ShowFocusedToolTip();
        navigation.AfterSelect += (_, e) =>
        {
            if (e.Action == TreeViewAction.ByKeyboard) ShowFocusedToolTip();
        };
        navigation.KeyUp += (_, e) =>
        {
            if (e.KeyCode is Keys.Up or Keys.Down or Keys.Home or Keys.End) ShowFocusedToolTip();
        };
        navigation.Leave += (_, _) => MotionToolTip.HideShown();
        navigation.NodeMouseClick += (_, e) =>
        {
            MotionToolTip.HideShown();
            if (e.Button == MouseButtons.Left && e.Node?.Tag is Action select) select();
        };
        navigation.KeyDown += (_, e) =>
        {
            if (e.KeyCode is not (Keys.Enter or Keys.Space) || navigation.SelectedNode?.Tag is not Action select) return;
            e.Handled = e.SuppressKeyPress = true;
            select();
        };
        layout.Panel1.Controls.Add(navigation);
        layout.Panel1.Controls.Add(navigationHeader);
        layout.Panel2.Controls.Add(content);
        layout.Panel2.Controls.Add(summaryHost);
        layout.Panel2.Controls.Add(tabStrip);
        tabStrip.Visible = false;
        tabStrip.Font = Font;
        tabStrip.Selected += key => ShowAnalysis((Form)key);
        tabStrip.CloseRequested += key => CloseDocument((Form)key);
        tabStrip.NewRequested += NewDocument;
        tabStrip.Moved += (key, index) => MoveDocument((Form)key, index);
        documentWatch.Tick += (_, _) => { RefreshTabs(); sidebar.RefreshList(); };
        documentWatch.Start();
        BuildToolEmpty();
        sidebar.Source = ResultEntries;
        sidebar.EntryClicked += key =>
        {
            if (key is Form form && !form.IsDisposed) ShowAnalysis(form);
            else if (key is string file) owner.Start(file);
        };
        var inset = DesktopTheme.Px(this, 24);
        var emptyHint = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, Padding = new Padding(inset),
            Margin = Padding.Empty,
        };
        emptyHint.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var startTitle = new Label { Text = "분석을 시작하세요", AutoSize = true, Anchor = AnchorStyles.None };
        DesktopTheme.StyleTitle(startTitle, 12);
        startTitle.Padding = new Padding(0, 8, 0, 5);
        emptyHint.Controls.Add(startTitle);
        emptyHint.Controls.Add(new Label
        {
            Text = "새 분석 (Ctrl+N) 또는 파일 열기 (Ctrl+O) · 파일을 이 창에 끌어놓아도 됩니다.",
            AutoSize = true, Anchor = AnchorStyles.None, TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.WindowText,
        });
        var recentTitle = new Label
        {
            Text = "최근 분석 파일", AutoSize = true, Anchor = AnchorStyles.None, Margin = new Padding(0, inset, 0, 8),
        };
        DesktopTheme.StyleTitle(recentTitle, 11);
        recentTitle.Padding = new Padding(0, 8, 0, 5);
        emptyHint.Controls.Add(recentTitle);
        recentEmpty.ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.WindowText;
        emptyHint.Controls.Add(recentEmpty);
        emptyHint.Controls.Add(recentPanel);
        recentPanel.SizeChanged += (_, _) => LayoutRecentColumns();
        startLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        startLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        startLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        startLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        startLayout.Controls.Add(emptyHint, 0, 1);
        emptyPage.Controls.Add(startLayout);
        emptyPage.ClientSizeChanged += (_, _) => CenterStartContent();
        RecentFiles.Changed += OnRecentChanged;
        RefreshRecent();
        content.Controls.Add(emptyPage);
        toolsHost.Controls.Add(idleTools);
        statusHost.Controls.Add(idleStatus);
        var frame = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
        frame.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        frame.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopTheme.Px(this, DesktopTheme.MenuHeight)));
        frame.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopTheme.Px(this, DesktopTheme.ToolbarHeight)));
        frame.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        frame.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopTheme.Px(this, DesktopTheme.StatusHeight)));
        foreach (var control in new Control[] { menu, toolsHost, layout, statusHost })
        {
            control.Margin = Padding.Empty;
            frame.Controls.Add(control);
        }
        Controls.Add(frame);
        layout.SizeChanged += (_, _) => ResizeNavigation();
        Resize += (_, _) => { ResizeNavigation(); UpdateBadgeTimer(); };
        DpiChanged += (_, _) =>
        {
            BeginInvoke(() =>
            {
                if (IsDisposed) return;
                navigation.ItemHeight = NavigationRowHeight(compactNavigation);
                ResizeNavigation();
                layout.PerformLayout();
                content.PerformLayout();
                Invalidate(invalidateChildren: true);
            });
        };
        ResizeNavigation();
        content.ClientSizeChanged += (_, _) => SizeAnalysis();
        layout.Panel2.SizeChanged += (_, _) => UpdateSidebar();
        Shown += (_, _) =>
        {
            UpdateFlow.CheckOnStartup(this);
        };
        UpdateSidebar();
        Application.AddMessageFilter(this);
    }

    // A list button can be the one being clicked when its own file is opened, so rebuild after the click returns.
    private void OnRecentChanged(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        if (IsHandleCreated) BeginInvoke(RefreshRecent);
        else RefreshRecent();
    }

    private void RefreshRecent()
    {
        foreach (var group in recentGroups) group.Dispose();
        recentGroups.Clear();

        var filesByTool = RecentFiles.Items.ToLookup(file => AnalysisWindows.FileToolName(file) ?? "");
        var tools = navigation.Nodes.Cast<TreeNode>().SelectMany(group => group.Nodes.Cast<TreeNode>());
        foreach (var tool in tools)
            AddRecentGroup(tool.Text, filesByTool[tool.Name], Glyphs.ForAnalysis(tool.Name));
        AddRecentGroup("도구 미확인", filesByTool[""]);

        recentEmpty.Visible = recentGroups.Count == 0;
        recentPanel.Visible = recentGroups.Count > 0;
        recentColumnCount = 0;
        CenterStartContent();
        LayoutRecentColumns();
    }

    private void CenterStartContent()
    {
        var viewport = emptyPage.ClientSize;
        var width = DesktopTheme.Px(this, Math.Max(490, Math.Min(recentGroups.Count, 4) * 290 + 48));
        var left = Math.Max(0, (viewport.Width - width) / 2);
        var padding = new Padding(left, 0, left, 0);
        if (startLayout.Padding != padding) startLayout.Padding = padding;
        var minimum = new Size(0, viewport.Height);
        if (startLayout.MinimumSize != minimum) startLayout.MinimumSize = minimum;
    }

    private void AddRecentGroup(string title, IEnumerable<string> files, string? glyph = null)
    {
        var paths = files.ToArray();
        if (paths.Length == 0) return;

        var group = new TableLayoutPanel
        {
            ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty,
            Padding = new Padding(DesktopTheme.Px(this, 12), 0, DesktopTheme.Px(this, 12), DesktopTheme.Px(this, 12)),
            AccessibleName = title,
        };
        group.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var heading = new Label
        {
            Text = title, AutoEllipsis = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Height = DesktopTheme.Px(this, 32), Margin = Padding.Empty, AccessibleName = title,
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.AccentText : SystemColors.WindowText,
        };
        if (glyph is not null)
        {
            heading.Padding = new Padding(DesktopTheme.Px(this, 23), 0, 0, 0);
            heading.Paint += (_, e) =>
            {
                var size = DesktopTheme.Px(heading, 16);
                Glyphs.Draw(e.Graphics, glyph, new RectangleF(0, (heading.Height - size) / 2f, size, size), heading.ForeColor);
            };
        }
        group.Controls.Add(heading);

        for (var i = 0; i < paths.Length; i++)
        {
            var file = paths[i];
            var folder = paths.Count(other => string.Equals(Path.GetFileName(file),
                Path.GetFileName(other), StringComparison.OrdinalIgnoreCase)) > 1
                ? Path.GetFileName(Path.GetDirectoryName(file)) : null;
            var stamp = ModifiedLabel(file);
            var caption = string.Join(" · ", new[] { Path.GetFileName(file), folder, stamp }
                .Where(value => !string.IsNullOrEmpty(value)));
            var button = new RecentFileButton
            {
                Text = caption,
                AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft,
                Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 32), Width = 1,
                Margin = new Padding(0, 0, 0, 2), TabIndex = i,
                AccessibleName = $"최근 파일 {Path.GetFileName(file)}",
            };
            if (DesktopTheme.CustomColors)
            {
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = DesktopTheme.Surface;
                button.FlatAppearance.MouseDownBackColor = DesktopTheme.AccentTint;
                button.BackColor = DesktopTheme.Surface;
                button.ForeColor = DesktopTheme.Text;
            }
            if (glyph is not null)
            {
                button.Padding = new Padding(DesktopTheme.Px(button, 22), 0, 0, 0);
                button.Paint += (_, e) =>
                {
                    var size = DesktopTheme.Px(button, 14);
                    Glyphs.Draw(e.Graphics, glyph, new RectangleF(DesktopTheme.Px(button, 5),
                        (button.Height - size) / 2f, size, size), button.ForeColor);
                };
            }
            workspaceTips.SetToolTip(button, file);
            button.Click += (_, _) => { workspaceTips.Hide(button); OpenRecent(file); };
            group.Controls.Add(button);
        }
        group.Paint += (_, e) =>
        {
            var slot = recentGroups.IndexOf(group);
            if (slot < 0 || recentColumnCount == 0 || slot + 1 >= recentGroups.Count ||
                (slot + 1) % recentColumnCount == 0) return;
            using var pen = new Pen(DesktopTheme.CustomColors ? DesktopTheme.Divider : SystemColors.ControlDark);
            var x = group.ClientSize.Width - 1;
            e.Graphics.DrawLine(pen, x, 2, x, group.ClientSize.Height - DesktopTheme.Px(this, 10));
        };
        recentGroups.Add(group);
    }

    private static string? ModifiedLabel(string file)
    {
        try { return File.Exists(file) ? File.GetLastWriteTime(file).ToString("yyyy-MM-dd HH:mm") : null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private void LayoutRecentColumns()
    {
        var columns = Math.Clamp(recentPanel.ClientSize.Width / DesktopTheme.Px(this, 265), 1, 4);
        if (recentGroups.Count == 0 || columns == recentColumnCount) return;
        recentColumnCount = columns;
        recentPanel.SuspendLayout();
        recentPanel.Controls.Clear();
        recentPanel.ColumnCount = columns;
        recentPanel.RowCount = (recentGroups.Count + columns - 1) / columns;
        recentPanel.ColumnStyles.Clear();
        recentPanel.RowStyles.Clear();
        for (var column = 0; column < columns; column++)
            recentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
        for (var row = 0; row < recentPanel.RowCount; row++)
            recentPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        for (var index = 0; index < recentGroups.Count; index++)
        {
            var group = recentGroups[index];
            group.TabIndex = index;
            recentPanel.Controls.Add(group, index % columns, index / columns);
        }
        recentPanel.ResumeLayout();
        recentPanel.Invalidate();
    }

    private void AddRecentMenu()
    {
        var files = RecentFiles.Items;
        if (files.Count == 0) return;
        if (fileMenu.DropDownItems.Count > 0) fileMenu.DropDownItems.Add(new ToolStripSeparator());
        var recent = new ToolStripMenuItem("최근 파일");
        for (var i = 0; i < files.Count; i++)
        {
            var file = files[i];
            // "&" would turn the next letter of a file name into a menu access key.
            var item = new ToolStripMenuItem($"{i + 1}  {Path.GetFileName(file).Replace("&", "&&")}") { ToolTipText = file };
            item.Click += (_, _) => OpenRecent(file);
            recent.DropDownItems.Add(item);
        }
        recent.DropDownItems.Add(new ToolStripSeparator());
        var clear = new ToolStripMenuItem("목록 지우기");
        clear.Click += (_, _) => RecentFiles.Clear();
        recent.DropDownItems.Add(clear);
        fileMenu.DropDownItems.Add(recent);
    }

    private void OpenRecent(string file)
    {
        if (!File.Exists(file))
        {
            AppMessage.Show(this, $"파일을 찾을 수 없어 목록에서 지웁니다.\n{file}", Program.ProductName,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RecentFiles.Remove(file);
            return;
        }
        owner.Start(file);
    }

    private void BuildHelpMenu()
    {
        var check = new ToolStripMenuItem("업데이트 확인");
        check.Click += async (_, _) =>
        {
            check.Enabled = false;
            try { await UpdateFlow.CheckNow(this); }
            finally { if (!IsDisposed) check.Enabled = true; }
        };
        var automatic = new ToolStripMenuItem("시작할 때 업데이트 확인")
        {
            CheckOnClick = true, Checked = AppSettings.CheckUpdatesOnStart,
        };
        automatic.CheckedChanged += (_, _) => AppSettings.CheckUpdatesOnStart = automatic.Checked;
        var releases = new ToolStripMenuItem("배포 페이지 열기");
        releases.Click += (_, _) => UpdateFlow.OpenPage(UpdateService.ReleasesPage);
        var about = new ToolStripMenuItem("버전 정보");
        about.Click += (_, _) => AppMessage.Show(this,
            $"{Program.ProductName} {UpdateService.Current}\n2026 도로용량편람 준용\n.NET {Environment.Version}\n\n업데이트: {UpdateService.ReleasesPage}",
            Program.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        var keys = new ToolStripMenuItem("단축키 안내");
        keys.Click += (_, _) => AppMessage.Show(this,
            "새 분석 Ctrl+N\n파일 열기 Ctrl+O\n저장 Ctrl+S\n다른 이름으로 저장 Ctrl+Shift+S\n분석 실행 F5\n분석 탭 이동 Ctrl+Page Up / Page Down\n입력 탭 이동 Ctrl+Tab / Ctrl+Shift+Tab\n현재 분석 닫기 Ctrl+W",
            "단축키 안내", MessageBoxButtons.OK, MessageBoxIcon.Information);
        var notices = new ToolStripMenuItem("제3자 고지 (라이선스)");
        notices.Click += (_, _) =>
        {
            var file = Path.Combine(AppContext.BaseDirectory, "THIRD-PARTY-NOTICES.txt");
            try
            {
                using var dialog = new LicenseNoticeDialog(File.ReadAllText(file));
                dialog.ShowDialog(this);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                UnhandledErrors.WriteAppError(error);
                AppMessage.Show(this, "설치 폴더에서 제3자 고지 파일을 읽을 수 없습니다.", "제3자 고지",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        helpMenu.DropDownItems.AddRange([check, automatic, releases, new ToolStripSeparator(), keys, notices, about]);
    }

    // Closing asks about unsaved input in every analysis. Only when the window really closes does the
    // installer start; it waits for this process to exit before copying files.
    internal void InstallUpdateAndClose(PreparedUpdate update)
    {
        FormClosedEventHandler? launch = null;
        launch = (_, _) =>
        {
            FormClosed -= launch!;
            try
            {
                UpdateService.LaunchInstaller(update);
            }
            catch (UpdateException error)
            {
                AppMessage.Show(error.Message, Program.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        FormClosed += launch;
        Close();
        if (IsDisposed) return;
        FormClosed -= launch;
        AppMessage.Show(this, "창을 닫지 않아 업데이트를 설치하지 않았습니다. 도움말 > 업데이트 확인으로 다시 설치할 수 있습니다.",
            Program.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private ToolStripItem? FindExport() => ActiveAnalysis is { } active && chrome[active].Toolbar is { } toolbar
        ? FindCsv(toolbar) : null;

    // SplitContainer throws when the list and the analysis area cannot both meet their minimum widths
    // (seen at 150% scaling, where the scaled minimums exceed the window). Shrink the analysis minimum to
    // what is left, then clamp the list width into the allowed range.
    private void SetNavigationWidth(int minimum, int wanted)
    {
        var available = layout.Width - layout.SplitterWidth;
        if (available <= minimum) return;
        // SplitContainer lays out against the old limits before the resize event. Keep the
        // stored right minimum feasible at the smallest window, even at high DPI.
        var smallestClient = MinimumSize.Width - (Width - ClientSize.Width) - layout.SplitterWidth;
        var rightLimit = Math.Max(0, Math.Min(available, smallestClient) - minimum - 1);
        if (layout.Panel1MinSize > minimum) layout.Panel1MinSize = minimum;
        layout.Panel2MinSize = Math.Min(DesktopTheme.Px(this, 550), rightLimit);
        if (layout.SplitterDistance < minimum) layout.SplitterDistance = minimum;
        layout.Panel1MinSize = minimum;
        var maximum = Math.Max(minimum, available - layout.Panel2MinSize);
        layout.SplitterDistance = Math.Clamp(wanted, minimum, maximum);
    }

    private bool DrawCompactNavigation => compactNavigation || layout.SplitterDistance < DesktopTheme.Px(this, 150);

    private int NavigationRowHeight(bool compact) => DesktopTheme.Px(navigation, compact ? 25 : 31);

    private int ExpandedNavigationHeight =>
        (navigation.Nodes.Count + navigation.Nodes.Cast<TreeNode>().Sum(group => group.Nodes.Count)) *
        NavigationRowHeight(compact: false) + navigationHeader.Height + DesktopTheme.Px(this, 20);

    private void ResizeNavigation()
    {
        if (fittingNavigation || layout.ClientSize.Height <= 0) return;
        fittingNavigation = true;
        try
        {
            var margin = compactNavigation ? DesktopTheme.Px(this, 12) : 0;
            var fullSizeNotebook = WindowState == FormWindowState.Maximized &&
                Width >= DesktopTheme.Px(this, 950) && Height >= DesktopTheme.Px(this, 800);
            var compact = DesktopTheme.CustomColors && !fullSizeNotebook &&
                (Width <= DesktopTheme.Px(this, 950) + margin || layout.ClientSize.Height < ExpandedNavigationHeight + (compactNavigation ? DesktopTheme.Px(this, 8) : 0));
            if (compact == compactNavigation)
            {
                var minimum = DesktopTheme.Px(this, compact ? 76 : 150);
                SetNavigationWidth(minimum, compact ? minimum : layout.SplitterDistance);
                return;
            }

            compactNavigation = compact;
            layout.IsSplitterFixed = compact;
            layout.Panel1.Padding = compact
                ? new Padding(DesktopTheme.Px(this, 4), DesktopTheme.Px(this, 8), DesktopTheme.Px(this, 4), DesktopTheme.Px(this, 8))
                : new Padding(DesktopTheme.Px(this, 10), DesktopTheme.Px(this, 12), DesktopTheme.Px(this, 9), DesktopTheme.Px(this, 8));
            navigation.BeginUpdate();
            try
            {
                navigation.ItemHeight = NavigationRowHeight(compact);
                navigation.ExpandAll();
                if (navigation.Nodes.Count > 0) navigation.TopNode = navigation.Nodes[0];
            }
            finally { navigation.EndUpdate(); }
            SetNavigationWidth(DesktopTheme.Px(this, compact ? 76 : 150),
                compact ? DesktopTheme.Px(this, 76) : expandedNavigationWidth);
            navigationHeader.Visible = !DrawCompactNavigation;
            if (currentTool is { } tool) UpdateNavigationSelection(tool);
            navigation.Invalidate();
        }
        finally { fittingNavigation = false; }
    }

    private void HideNavigationHint()
    {
        workspaceTips.Hide(navigation);
        MotionToolTip.HideShown();
    }

    private void ShowFocusedToolTip()
    {
        if (!compactNavigation || !navigation.Focused || navigation.SelectedNode is not ToolNode item) return;
        workspaceTips.Show(item.Label, navigation, new Point(navigation.ClientSize.Width - 4, item.Bounds.Bottom), 2400);
    }

    private static void EnsureMenuChild(ToolStripMenuItem menu)
    {
        if (!menu.HasDropDownItems)
            menu.DropDownItems.Add(new ToolStripMenuItem("이 화면에서 사용할 명령이 없습니다.") { Enabled = false });
    }

    private void FillMenu(ToolStripMenuItem menu, Predicate<ToolStripItem> include)
    {
        foreach (var old in menu.DropDownItems.Cast<ToolStripItem>().ToArray()) old.Dispose();
        var source = ActiveAnalysis is { } active ? chrome[active].Toolbar : idleTools;
        if (source is not null)
            foreach (ToolStripItem item in source.Items)
                if (item.Available && include(item)) menu.DropDownItems.Add(MenuItem(item));
        if (menu != fileMenu) EnsureMenuChild(menu);
    }

    private static ToolStripMenuItem MenuItem(ToolStripItem source)
    {
        var item = new ToolStripMenuItem(source.Text) { Enabled = source.Enabled, Font = source.Owner?.Font ?? source.Font,
            ShortcutKeyDisplayString = ShortcutHint(source.Text) };
        if (source is ToolStripMenuItem option) item.CheckState = option.CheckState;
        if (DesktopTheme.CustomColors && Glyphs.ForCommand(source.Text) is { } glyph)
            item.Image = Glyphs.Bitmap(glyph, (source.Owner?.DeviceDpi ?? 96) * 16 / 96, DesktopTheme.Muted);
        if (source is ToolStripDropDownItem { HasDropDownItems: true } dropDown)
        {
            foreach (ToolStripItem child in dropDown.DropDownItems)
                if (child is ToolStripSeparator) item.DropDownItems.Add(new ToolStripSeparator());
                else if (child.Available) item.DropDownItems.Add(MenuItem(child));
        }
        else
            item.Click += (_, _) => source.PerformClick();
        return item;
    }

    private void UpdateSidebar()
    {
        if (switching) return;
        var view = ActiveAnalysis is { } active ? chrome[active] : null;
        var state = ActiveAnalysis is { } form ? AnalysisPresentation.Get(form) : null;
        // At narrow widths the full results stay in the central, scrollable tab.
        summaryHost.Width = DesktopTheme.Px(this, DesktopTheme.SummaryWidth);
        summaryHost.Visible = (state is not null || currentTool is not null) &&
            Width >= DesktopTheme.Px(this, DesktopTheme.SummaryWidth + 715 + 200 +
                (summaryHost.Visible ? 0 : 16));
        SizeAnalysis();
        analysisMenu.Enabled = view?.Toolbar is not null;
        resultMenu.Enabled = FindExport()?.Enabled == true;
        if (state is null)
        {
            sidebar.RefreshList();
            return;
        }
        sidebar.Update(state, view?.Tabs?.SelectedTab?.Text.Contains("결과") == true, resultMenu.Enabled);
        if (summaryHost.Visible) sidebar.Present();
    }

    private void SizeAnalysis()
    {
        if (ActiveAnalysis is { } analysis && analysis.Bounds != content.ClientRectangle)
            analysis.Bounds = content.ClientRectangle;
    }

    private static void Detach(Control control)
    {
        if (control.Parent is TableLayoutPanel table)
        {
            // WinForms treats Row with an unset Column as auto-placement. Pin both
            // coordinates before extracting chrome so the editor stays in the percent row.
            if (table.ColumnCount == 1 && table.RowCount < table.RowStyles.Count)
                table.RowCount = table.RowStyles.Count;
            for (var index = 0; index < table.Controls.Count; index++)
            {
                var sibling = table.Controls[index];
                if (table.GetRow(sibling) < 0) table.SetRow(sibling, index);
                if (table.ColumnCount == 1 && table.GetColumn(sibling) < 0) table.SetColumn(sibling, 0);
            }
        }
        control.Parent?.Controls.Remove(control);
    }

    bool IMessageFilter.PreFilterMessage(ref Message message)
    {
        // Mouse-button presses hide any visible tip without consuming the click.
        if (message.Msg is 0x0201 or 0x0204 or 0x0207 or 0x020B or 0x00A1 or 0x00A4 or 0x00A7 or 0x00AB)
            MotionToolTip.HideShown();
        const int keyDown = 0x0100;
        if (message.Msg != keyDown || (Keys)message.WParam.ToInt32() is not (Keys.PageUp or Keys.PageDown) ||
            Control.ModifierKeys != Keys.Control)
            return false;

        // Reserve the workspace shortcut before an input grid or editor handles Page Up or Page Down.
        var target = Control.FromChildHandle(message.HWnd);
        return (target == this || Contains(target)) &&
            MoveToAdjacentDocument(Keys.Control | (Keys)message.WParam.ToInt32());
    }

    private bool MoveToAdjacentDocument(Keys keyData)
    {
        if (keyData is not ((Keys.Control | Keys.PageUp) or (Keys.Control | Keys.PageDown)) ||
            ActiveAnalysis is not { } from || DocumentsOf(from.GetType()) is not { Count: > 1 } documentsForTool)
            return false;

        var step = keyData == (Keys.Control | Keys.PageUp) ? -1 : 1;
        ShowAnalysis(documentsForTool[(documentsForTool.IndexOf(from) + step + documentsForTool.Count) % documentsForTool.Count]);
        return true;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (ActiveAnalysis is UnsignalizedWindow { ContainsFocus: false } junction && junction.HandleShortcut(keyData))
            return true;
        if (MoveToAdjacentDocument(keyData)) return true;
        // Ctrl+W closes the current document. Ctrl+Tab and Ctrl+Shift+Tab are for inner tabs.
        if (keyData == (Keys.Control | Keys.W) && ActiveAnalysis is { } closing)
        {
            CloseDocument(closing);
            return true;
        }
        if (keyData is (Keys.Control | Keys.Tab) or (Keys.Control | Keys.Shift | Keys.Tab) && ActiveAnalysis is { } from)
        {
            var step = keyData.HasFlag(Keys.Shift) ? -1 : 1;
            for (var control = Control.FromChildHandle(msg.HWnd); control is not null && control != from; control = control.Parent)
            {
                if (control is not TabControl { TabCount: > 1 } tabs || !from.Contains(tabs)) continue;
                tabs.SelectedIndex = (tabs.SelectedIndex + step + tabs.TabCount) % tabs.TabCount;
                return true;
            }
        }
        if (keyData == Keys.F5 && FindCommand("분석 실행") is { Enabled: true } command)
        {
            command.PerformClick();
            return true;
        }
        // Open and save work the same way in every analysis. The unsignalized intersection
        // window already handles its own shortcuts above, so it is excluded here.
        if (ActiveAnalysis is null && currentTool is not null && keyData is (Keys.Control | Keys.N) or (Keys.Control | Keys.O))
        {
            if (keyData.HasFlag(Keys.N)) NewDocument();
            else OpenDocument();
            return true;
        }
        if (ShortcutCommand(keyData) is { } name && ActiveAnalysis is not UnsignalizedWindow &&
            FindCommand(name) is { Enabled: true } item)
        {
            item.PerformClick();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private static string? ShortcutCommand(Keys keyData) => keyData switch
    {
        Keys.Control | Keys.N => "새 분석",
        Keys.Control | Keys.O => "파일 열기",
        Keys.Control | Keys.S => "저장",
        Keys.Control | Keys.Shift | Keys.S => "다른 이름으로 저장",
        _ => null,
    };

    private static string? ShortcutHint(string? text) => text switch
    {
        "새 분석" => "Ctrl+N",
        "파일 열기" => "Ctrl+O",
        "저장" => "Ctrl+S",
        "다른 이름으로 저장" => "Ctrl+Shift+S",
        _ => null,
    };

    // Shows the shortcut in the tooltip unless the window already wrote its own tooltip.
    private static void AddShortcutHints(ToolStrip toolbar)
    {
        foreach (ToolStripItem item in toolbar.Items)
            if (ShortcutHint(item.Text) is { } hint && item.ToolTipText == item.Text)
                item.ToolTipText = $"{item.Text} ({hint})";
    }

    private ToolStripItem? FindCommand(string text)
    {
        var toolbar = ActiveAnalysis is { } active ? chrome[active].Toolbar : idleTools;
        return toolbar is null ? null : Find(toolbar.Items, text);

        static ToolStripItem? Find(ToolStripItemCollection items, string target)
        {
            foreach (ToolStripItem candidate in items)
            {
                if (candidate.Available && candidate.Text == target) return candidate;
                if (candidate is ToolStripDropDownItem { HasDropDownItems: true } menu &&
                    Find(menu.DropDownItems, target) is { } nested) return nested;
            }
            return null;
        }
    }

    private static string[] DroppedProjects(IDataObject? data) =>
        data?.GetData(DataFormats.FileDrop) is string[] files ? files.Where(file =>
            Path.GetExtension(file).ToLowerInvariant() is ".khca26" or ".khcm26" or ".khcs" or ".igr3").ToArray() : [];

    private void Mount(Form? analysis)
    {
        idleTools.Visible = idleStatus.Visible = analysis is null;
        if (analysis is null) return;
        var entry = chrome[analysis];
        if (entry.Toolbar is { } toolbar) toolsHost.Controls.Add(toolbar);
        if (entry.Status is { } status) statusHost.Controls.Add(status);
    }

    private sealed class AnalysisChrome(Form form)
    {
        internal ToolStrip? Toolbar { get; } = DesktopTheme.Descendants(form).OfType<ToolStrip>().FirstOrDefault(strip => strip is not StatusStrip);
        internal StatusStrip? Status { get; } = DesktopTheme.Descendants(form).OfType<StatusStrip>().FirstOrDefault();
        internal TabControl? Tabs { get; } = DesktopTheme.Descendants(form).OfType<TabControl>().FirstOrDefault();
    }

    private void InvalidateNode(TreeNode? node)
    {
        if (node is null || !navigation.IsHandleCreated) return;
        var bounds = node.Bounds;
        navigation.Invalidate(new Rectangle(0, bounds.Top, navigation.ClientSize.Width, bounds.Height));
    }

    private void SetNavigationHover(TreeNode? node)
    {
        if (Disposing || IsDisposed) return;
        if (node?.Parent is null) node = null;
        if (node == hovered) return;
        var affected = hoverStart.Keys.Concat(new[] { hovered, node }.OfType<TreeNode>()).Distinct().ToArray();
        // Sample the previous transition before changing its target so rapid moves do not flash a row.
        foreach (var row in affected) hoverStart[row] = NavigationHoverAmount(row);
        hovered = node;
        HideNavigationHint();
        if (compactNavigation && node is ToolNode item)
            workspaceTips.Show(item.Label, navigation, new Point(navigation.ClientSize.Width, node.Bounds.Bottom), 2400);
        navigationHover.Start(MotionClock.Short);
        RefreshNavigationHover();
    }

    private double NavigationHoverAmount(TreeNode node)
    {
        var target = node == hovered ? 1d : 0d;
        if (!hoverStart.TryGetValue(node, out var start)) return target;
        var progress = navigationHover.At(MotionClock.Short, 0, MotionClock.Out);
        return start + (target - start) * progress;
    }

    private void RefreshNavigationHover()
    {
        foreach (var row in hoverStart.Keys) InvalidateNode(row);
        if (navigationHover.At(MotionClock.Short, 0, MotionClock.Out) >= 1) hoverStart.Clear();
    }

    // Used only by UiSnapshot (CI screen check).
    internal IEnumerable<(string Title, string Name, Action Open)> SnapshotTargets() =>
        navigation.Nodes.Cast<TreeNode>().SelectMany(group => group.Nodes.Cast<TreeNode>())
            .Where(node => node.Tag is Action).Select(node => (((ToolNode)node).Label, node.Name, (Action)node.Tag!)).ToArray();
    internal static string ToolSelectionLabel(TreeNode node) => node is ToolNode tool ? tool.Label : node.Text;
    internal bool SnapshotCompactNavigation => compactNavigation;
    internal Rectangle SnapshotNavigationSelectionBounds => navigationSelection.Bounds;
    internal int SnapshotNavigationHeight => Height + ExpandedNavigationHeight - layout.ClientSize.Height;
    internal (Rectangle Icon, Rectangle Badge) SnapshotCompactBadgeBounds(string label)
    {
        var row = new Rectangle(1, 1, navigation.ClientSize.Width - 4, navigation.ItemHeight - 2);
        using var graphics = navigation.CreateGraphics();
        return (CompactNavigationIcon(row), NavigationBadgeBounds(graphics, row, label, 5));
    }
    internal Func<double> SnapshotHoverTool(string name)
    {
        var row = navigation.Nodes.Find(name, true).Single();
        SetNavigationHover(row);
        return () => NavigationHoverAmount(row);
    }
    internal void SnapshotLeaveNavigation() => SetNavigationHover(null);
    internal ToolStripItem? SnapshotCommand(string text) => FindCommand(text);
    internal ToolStrip? SnapshotToolbar() => ActiveAnalysis is { } active ? chrome[active].Toolbar : idleTools;

    private const string ValidationSuffix = "(검증 전)";

    private sealed class ToolNode(string title, bool verified) : TreeNode(verified ? title : title + ValidationSuffix)
    {
        internal string Title { get; } = title;
        internal bool Verified { get; } = verified;
        internal string Label => Verified ? Title : Title + ValidationSuffix;
    }

    private static TreeNode Item<T>(string title, Action select) where T : Form
    {
        var tool = typeof(T);
        var verified = tool == typeof(SignalWindow) || tool == typeof(UnsignalizedWindow) || tool == typeof(RoundaboutWindow);
        var node = new ToolNode(title, verified) { Name = tool.Name, Tag = select };
        node.ToolTipText = node.Text;
        return node;
    }

    private readonly HashSet<Type> acknowledgedTools = [];

    internal void ShowValidationNotice(Type tool)
    {
        if (navigation.Nodes.Find(tool.Name, searchAllChildren: true).FirstOrDefault() is not ToolNode { Verified: false } node) return;
        if (!acknowledgedTools.Add(tool)) return;
        Update();
        AppMessage.Show(this, "이 분석 도구는 아직 완성 및 검증이 끝나지 않았습니다. 결과는 기능 확인에만 사용해 주세요.",
            node.Label, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void AddGroup(string title, params TreeNode[] items)
    {
        var group = new TreeNode(title, items) { ToolTipText = title };
        navigation.Nodes.Add(group);
        group.Expand();
    }

    private Rectangle NavigationRow(Rectangle row) =>
        new(1, row.Y + 1, Math.Max(1, navigation.ClientSize.Width - 4), Math.Max(1, row.Height - 2));

    private void UpdateNavigationSelection(Type tool)
    {
        var node = navigation.Nodes.Find(tool.Name, searchAllChildren: true).FirstOrDefault();
        navigationSelection.MoveTo(node is { IsVisible: true } ? NavigationRow(node.Bounds) : Rectangle.Empty);
    }

    private void DrawNavigationItem(object? sender, DrawTreeNodeEventArgs e)
    {
        if (e.Node is not { } node || e.Bounds.Height <= 0) return;
        var group = node.Parent is null;
        var selected = !group && node.Name == (openingTool ?? currentTool)?.Name;
        var bounds = NavigationRow(e.Bounds);
        if (selected) navigationSelection.MoveTo(bounds);
        var hover = group || selected ? 0 : NavigationHoverAmount(node);
        if (hover > 0)
        {
            var color = DesktopTheme.Blend(navigation.BackColor, DesktopTheme.Hover, hover);
            DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(navigation, DesktopTheme.Radius),
                color, color);
        }
        var selection = navigationSelection.Bounds;
        if (selection.IntersectsWith(bounds))
        {
            var state = e.Graphics.Save();
            e.Graphics.SetClip(bounds, System.Drawing.Drawing2D.CombineMode.Intersect);
            DesktopTheme.Round(e.Graphics, selection, DesktopTheme.Px(navigation, DesktopTheme.Radius),
                DesktopTheme.AccentTint, DesktopTheme.AccentTint);
            e.Graphics.Restore(state);
        }
        if (group && DrawCompactNavigation)
        {
            using var divider = new Pen(DesktopTheme.Divider);
            var center = bounds.Top + bounds.Height / 2;
            var inset = DesktopTheme.Px(navigation, 12);
            e.Graphics.DrawLine(divider, bounds.Left + inset, center, bounds.Right - inset, center);
            return;
        }

        var textBounds = bounds;
        textBounds.X += DesktopTheme.Px(navigation, group ? 10 : 20);
        textBounds.Width = Math.Max(1, bounds.Right - textBounds.X - 4);
        var text = node is ToolNode tool ? tool.Title : node.Text;
        if (!group && Glyphs.ForAnalysis(node.Name) is { } glyph)
        {
            var size = DesktopTheme.Px(navigation, 17);
            var ink = selected ? DesktopTheme.Accent : DesktopTheme.Muted;
            if (DrawCompactNavigation)
                Glyphs.Draw(e.Graphics, glyph, CompactNavigationIcon(bounds), ink);
            else
                Glyphs.Draw(e.Graphics, glyph, new RectangleF(textBounds.X, bounds.Y + (bounds.Height - size) / 2f, size, size), ink);
            textBounds.X += size + DesktopTheme.Px(navigation, 9);
            textBounds.Width = Math.Max(1, bounds.Right - textBounds.X - 4);
        }
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        if (group)
        {
            // Group headings are small muted labels that sit just above their items.
            textBounds.Height = Math.Max(1, textBounds.Height - DesktopTheme.Px(navigation, 4));
            flags = (flags & ~TextFormatFlags.VerticalCenter) | TextFormatFlags.Bottom;
        }
        var font = group ? navigationGroup : selected ? navigationBold : null;
        if (node is ToolNode item)
        {
            DrawNavigationBadge(e.Graphics, item, bounds, ref textBounds);
            if (!DrawCompactNavigation && !item.Verified)
            {
                var suffixBounds = new Rectangle(textBounds.X, bounds.Top + bounds.Height / 2,
                    textBounds.Width, bounds.Height - bounds.Height / 2);
                TextRenderer.DrawText(e.Graphics, ValidationSuffix, navigationGroup ?? navigation.Font,
                    suffixBounds, DesktopTheme.Muted, flags | TextFormatFlags.SingleLine);
                textBounds.Height /= 2;
            }
        }
        if (!DrawCompactNavigation)
        {
            var ink = group ? DesktopTheme.Muted : selected ? DesktopTheme.AccentText : DesktopTheme.Text;
            TextRenderer.DrawText(e.Graphics, text, font ?? navigation.Font, textBounds,
                ink, flags);
        }
        if (!group && navigation.Focused && navigation.KeyboardCues && node == navigation.SelectedNode)
            DesktopTheme.Round(e.Graphics, Rectangle.Inflate(bounds, -1, -1), DesktopTheme.Px(navigation, DesktopTheme.Radius),
                Color.Transparent, DesktopTheme.Accent, DesktopTheme.Px(navigation, 2));
    }

    // Current: the tool's last shown analysis (a new one when it has none). Fresh: always a new tab.
    internal enum DocumentReuse { Current, Fresh }

    internal Action<string>? SwitchCheckpoint { get; set; }

    internal T GetAnalysis<T>(Func<T> create, DocumentReuse reuse = DocumentReuse.Current) where T : Form
    {
        factories[typeof(T)] = () => create();
        var current = CurrentDocument(typeof(T));
        if (current is T existing && reuse == DocumentReuse.Current)
            return existing;
        var analysis = create();
        SwitchCheckpoint?.Invoke("create");
        var containers = DesktopTheme.Descendants(analysis).Prepend(analysis)
            .Where(c => c is Form or Panel or TabControl or GroupBox or ToolStrip).ToArray();
        foreach (var c in containers) c.SuspendLayout();
        try { analysis.Font = Font; Adopt(analysis); }
        finally
        {
            foreach (var c in containers.Reverse())
                if (!c.IsDisposed) c.ResumeLayout(c is Form || c.Parent is Form);
        }
        SwitchCheckpoint?.Invoke("adopt");
        return analysis;
    }

    private Form? CurrentDocument(Type tool)
    {
        var list = DocumentsOf(tool);
        return lastActive.TryGetValue(tool, out var last) && list.Contains(last) ? last : list.LastOrDefault();
    }

    private List<Form> DocumentsOf(Type tool)
    {
        if (!documents.TryGetValue(tool, out var list)) documents[tool] = list = [];
        return list;
    }

    // An open analysis with this file, in any tool.
    internal Form? FindDocument(string file)
    {
        var full = Path.GetFullPath(file);
        return documents.Values.SelectMany(list => list).FirstOrDefault(form => form is IAnalysisDocument { DocumentPath: { } open } &&
            string.Equals(Path.GetFullPath(open), full, StringComparison.OrdinalIgnoreCase) ||
            (form as IAnalysisDocument)?.DocumentPath is null &&
            string.Equals(openSources.GetValueOrDefault(form), full, StringComparison.OrdinalIgnoreCase));
    }

    private string TabTitle(Form form)
    {
        if (form is IAnalysisDocument document)
        {
            if (!string.IsNullOrWhiteSpace(document.DocumentName)) return document.DocumentName.Trim();
            if (document.DocumentPath is { } file) return Path.GetFileNameWithoutExtension(file);
        }
        return untitledNumbers.TryGetValue(form, out var number) && number > 1 ? $"새 분석 {number}" : "새 분석";
    }

    private string WindowCaption(Form form)
    {
        var document = form as IAnalysisDocument;
        var name = document?.DocumentPath is { } path ? Path.GetFileName(path) : TabTitle(form);
        return $"{ToolTitle(form.GetType())} · {Program.ProductName} · {name}{(document?.IsDirty == true ? " *" : "")}";
    }

    private void RefreshTabs()
    {
        if (!switching && ActiveAnalysis is { } current) Text = WindowCaption(current);
        tabStrip.Visible = currentTool is not null;
        if (currentTool is null) return;
        var forms = DocumentsOf(currentTool);
        var sameNames = forms.GroupBy(TabTitle).Where(group => group.Count() > 1)
            .Select(group => group.Key).ToHashSet(StringComparer.Ordinal);
        var tabs = forms.Select(form =>
        {
            var document = form as IAnalysisDocument;
            var path = document?.DocumentPath ?? openSources.GetValueOrDefault(form);
            var title = TabTitle(form);
            if (sameNames.Contains(title))
                title += path is null ? $" · {forms.IndexOf(form) + 1}" : $" · {Path.GetFileName(path)}";
            return new DocumentTabStrip.Tab(form, title, document?.IsDirty == true, form == ActiveAnalysis,
                form.GetType().Name, path, ToolTitle(form.GetType()));
        }).ToArray();
        var duplicateTitles = tabs.GroupBy(tab => tab.Title, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        tabStrip.SetTabs(tabs.Select((tab, index) => duplicateTitles.Contains(tab.Title)
            ? tab with { Title = $"{tab.Title} · {Path.GetFileName(Path.GetDirectoryName(tab.Path))} #{index + 1}" }
            : tab).ToArray());
    }

    // The start page lets the user choose a tool. Within a tool, this command adds a tab of that tool.
    internal void NewDocument()
    {
        if (currentTool is null)
        {
            Action? open = null;
            using (var dialog = new AnalysisToolDialog(navigation.Nodes))
                if (dialog.ShowDialog(this) == DialogResult.OK) open = dialog.SelectedTool;
            open?.Invoke();
            return;
        }
        if (!factories.TryGetValue(currentTool, out var create)) return;
        var started = Environment.TickCount64;
        using var cover = StartOpening(currentTool, true);
        var analysis = create();
        analysis.SuspendLayout();
        try { analysis.Font = Font; Adopt(analysis); }
        finally { analysis.ResumeLayout(false); }
        ShowAnalysis(analysis, started, cover);
        cover?.Hide();
        ShowValidationNotice(analysis.GetType());
    }

    // "파일 열기": the file opens in a new tab of its own tool, see AnalysisWindows.Start.
    internal void OpenDocument()
    {
        if (ProjectOpenPending) return;
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter, Multiselect = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        OpenSelection(dialog.FileNames);
    }

    // Closes one tab; a changed analysis asks to save first (its own FormClosing), so it is shown before.
    private void CloseDocument(Form form)
    {
        if (form is IAnalysisDocument { IsDirty: true } && ActiveAnalysis != form) ShowAnalysis(form);
        form.Close();
    }

    private void MoveDocument(Form form, int index)
    {
        var list = DocumentsOf(form.GetType());
        if (!list.Remove(form)) return;
        list.Insert(Math.Clamp(index, 0, list.Count), form);
        RefreshTabs();
        UpdateSidebar();
    }

    private readonly Dictionary<Type, List<ResultSidebar.Entry>> batchResults = new();

    // Files of a batch run of a tool: listed under the open tabs; a click opens the file as a tab (user decision 2026-12-01).
    internal void SetBatchResults(Form source, IEnumerable<(string File, string Title, string? Grade, (string Label, string Value)[] Metrics)> results)
    {
        batchResults[source.GetType()] = results.Select(result =>
            new ResultSidebar.Entry(result.File, result.Title, result.Grade, result.Metrics, false, Batch: true)).ToList();
        UpdateSidebar();
    }

    private IReadOnlyList<ResultSidebar.Entry> ResultEntries()
    {
        if (currentTool is null) return [];
        var open = DocumentsOf(currentTool).Select(form => AnalysisPresentation.Get(form) is { } state
            ? new ResultSidebar.Entry(form, TabTitle(form), state.Grade, state.Metrics, form == ActiveAnalysis, Completed: state.Basis is not null)
            : new ResultSidebar.Entry(form, TabTitle(form), null, [], form == ActiveAnalysis));
        var openFiles = DocumentsOf(currentTool).Select(form => (form as IAnalysisDocument)?.DocumentPath).OfType<string>()
            .Select(Path.GetFullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var batch = batchResults.GetValueOrDefault(currentTool)?.Where(entry => !openFiles.Contains(Path.GetFullPath((string)entry.Key))) ?? [];
        return open.Concat(batch).ToArray();
    }

    private void BuildToolEmpty()
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        DesktopTheme.StyleTitle(toolEmptyTitle, 12);
        table.Controls.Add(toolEmptyTitle, 0, 1);
        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.None, WrapContents = false, Margin = new Padding(0, 16, 0, 0) };
        var start = new RoundedButton { Text = "새 분석 (Ctrl+N)", AutoSize = true, Margin = new Padding(0, 0, 10, 0) };
        start.Click += (_, _) => NewDocument();
        var open = new RoundedButton { Text = "파일 열기 (Ctrl+O)", AutoSize = true, Margin = Padding.Empty };
        open.Click += (_, _) => OpenDocument();
        var buttonHeight = Math.Max(start.PreferredSize.Height, open.PreferredSize.Height);
        start.MinimumSize = open.MinimumSize = new Size(0, buttonHeight);
        buttons.Controls.Add(start);
        buttons.Controls.Add(open);
        table.Controls.Add(buttons, 0, 2);
        toolEmpty.Controls.Add(table);
        if (DesktopTheme.CustomColors) toolEmpty.BackColor = DesktopTheme.Background;
        content.Controls.Add(toolEmpty);
    }

    private void ShowToolEmpty(Type tool)
    {
        currentTool = tool;
        emptyPage.Hide();
        toolEmptyTitle.Text = $"{ToolTitle(tool)} · 새 분석 또는 파일 열기";
        toolEmpty.Show();
        toolEmpty.BringToFront();
        Text = Program.ProductName;
        RefreshTabs();
        UpdateSidebar();
        UpdateNavigationSelection(tool);
        navigation.Invalidate();
    }

    internal string ToolTitle(Type tool) =>
        navigation.Nodes.Find(tool.Name, searchAllChildren: true).FirstOrDefault() is ToolNode node
            ? node.Title : Program.ProductName;

    // Replaces a window's own command with one handled here (the window's button stays, hidden).
    private static void Redirect(ToolStrip toolbar, string text, Action action)
    {
        if (toolbar.Items.Cast<ToolStripItem>().FirstOrDefault(item => item.Text == text && item is ToolStripButton) is not { } original) return;
        var proxy = new ToolStripButton(text) { Margin = original.Margin, Padding = original.Padding, ToolTipText = original.ToolTipText,
            AccessibleName = original.AccessibleName };
        proxy.Click += (_, _) => action();
        toolbar.Items.Insert(toolbar.Items.IndexOf(original), proxy);
        original.Available = false;
    }

    // Keep the tool's own command (including input validation) on the destination tab.
    private void Adopt(Form analysis)
    {
        var tool = analysis.GetType();
        var list = DocumentsOf(tool);
        untitledCounters[tool] = list.Count == 0 ? 1 : untitledCounters.GetValueOrDefault(tool) + 1;
        untitledNumbers[analysis] = untitledCounters[tool];
        analysis.AllowDrop = false; // File drops on hosted tools use the workspace's previous/new tab routing.
        analysis.TopLevel = false;
        // Controls are constructed at the current DPI. Do not rescale their physical sizes from 96.
        analysis.AutoScaleDimensions = new SizeF(analysis.DeviceDpi, analysis.DeviceDpi);
        analysis.AutoScaleMode = AutoScaleMode.Dpi;
        analysis.FormBorderStyle = FormBorderStyle.None;
        analysis.MinimumSize = Size.Empty;
        analysis.Dock = DockStyle.None;
        analysis.Bounds = content.ClientRectangle;
        foreach (var root in analysis.Controls.OfType<TableLayoutPanel>().Where(table => table.ColumnCount == 1))
        {
            root.AutoSize = false;
            root.ColumnStyles.Clear();
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            if (root.Controls.OfType<Label>().FirstOrDefault() is { } heading) DesktopTheme.StyleTitle(heading);
        }
        if (analysis is not (SignalWindow or UnsignalizedWindow or RoundaboutWindow))
            FacilityInputLayout.PrepareInputs(analysis);
        SwitchCheckpoint?.Invoke("prepare");
        DesktopTheme.Apply(analysis);
        SwitchCheckpoint?.Invoke("theme");
        if (analysis is SignalWindow or UnsignalizedWindow or RoundaboutWindow) DefaultHints.Record(analysis);
        DesktopTheme.StretchFieldGrids(analysis);
        AutoHideScroll.Wrap(analysis);
        var entry = new AnalysisChrome(analysis);
        chrome.Add(analysis, entry);
        if (entry.Toolbar is { } toolbar)
        {
            Detach(toolbar);
            toolbar.Font = Font;
            Redirect(toolbar, "새 분석", NewDocument);
            Redirect(toolbar, "파일 열기", OpenDocument);
            ProtectExamples(analysis, toolbar);
            AddGenericSheet(analysis, toolbar);
            AnalysisToolbarRenderer.Prepare(toolbar);
            AddShortcutHints(toolbar);
            if (FindCsv(toolbar) is { } csv) csv.EnabledChanged += UpdateActiveSidebar;
        }
        if (entry.Status is { } status)
        {
            Detach(status);
            status.Font = Font;
            status.Dock = DockStyle.Fill;
            status.AutoSize = false;
            status.SizingGrip = false;
            status.AccessibleName = "분석 상태";
            status.Items.Add(new ToolStripStatusLabel("2026 도로용량편람") { Alignment = ToolStripItemAlignment.Right });
        }
        if (entry.Tabs is { } tabs) tabs.SelectedIndexChanged += UpdateActiveSidebar;
        AnalysisPresentation.Ensure(analysis);
        analysis.Disposed += (_, _) =>
        {
            entry.Toolbar?.Dispose();
            entry.Status?.Dispose();
        };
        analysis.TextChanged += (_, _) =>
        {
            if (!switching && ActiveAnalysis == analysis) Text = WindowCaption(analysis);
        };
        analysis.FormClosed += (_, _) =>
        {
            var index = list.IndexOf(analysis);
            list.Remove(analysis);
            openSources.Remove(analysis);
            unreadDocuments.Remove(analysis);
            RefreshToolBadge(tool);
            chrome.Remove(analysis);
            untitledNumbers.Remove(analysis);
            if (lastActive.GetValueOrDefault(tool) == analysis) lastActive.Remove(tool);
            if (ActiveAnalysis != analysis)
            {
                RefreshTabs();
                UpdateSidebar();
                return;
            }
            ActiveAnalysis = null;
            Mount(null);
            // The next tab takes its place; the last tab leaves the tool's empty page (user decision 2026-12-01).
            if (list.Count > 0) ShowAnalysis(list[Math.Min(index, list.Count - 1)]);
            else ShowToolEmpty(tool);
        };
        list.Add(analysis);
        SwitchCheckpoint?.Invoke("chrome");
        content.Controls.Add(analysis);
        SwitchCheckpoint?.Invoke("parent");
        if (OpenInBackground)
        {
            unreadDocuments.Add(analysis);
            _ = analysis.Handle; // Closing an unseen embedded form must raise FormClosed too.
            if (tool == currentTool) RefreshTabs();
        }
        RefreshToolBadge(tool);
    }

    internal bool RestoringLayout { get; private set; }
    internal static bool Restoring(Control c) => c.TopLevelControl is WorkspaceWindow { RestoringLayout: true };

    private Type? openingTool;
    internal SwitchCover? StartOpening(Type tool, bool fresh)
    {
        if (OpenInBackground || (!fresh && CurrentDocument(tool) != null)) return null;
        var cover = SwitchCover.Hold(this, true);
        if (cover == null) return null;
        openingTool = tool;
        cover.Disposed += (_, _) => openingTool = null;
        Text = $"{ToolTitle(tool)} · {Program.ProductName} · 불러오는 중…";
        UpdateNavigationSelection(tool);
        navigation.Update();
        if (cover.WaitingPainted) SwitchCheckpoint?.Invoke("waiting");
        return cover;
    }

    internal void ShowAnalysis(Form analysis, long started = 0, SwitchCover? opening = null)
    {
        HideNavigationHint();
        if (unreadDocuments.Remove(analysis)) RefreshToolBadge(analysis.GetType());
        if (ActiveAnalysis == analysis) return;
        if (started == 0) started = Environment.TickCount64;
        var previous = ActiveAnalysis;
        using var returning = opening == null ? SwitchCover.Hold(this) : null;
        var cover = opening ?? returning;
        var tool = analysis.GetType();
        void Progress()
        {
            if (Environment.TickCount64 - started < 150 || cover is null || !cover.ShowWaiting()) return;
            Text = WindowCaption(analysis);
            UpdateNavigationSelection(tool);
            navigation.Update();
        }
        var reuseLayout = analysis.Created && analysis.Bounds == content.ClientRectangle &&
            analysis.DeviceDpi == content.DeviceDpi;
        switching = true;
        statusHost.SuspendLayout();
        try
        {
            toolsHost.Present(() => content.Present(() =>
            {
                if (previous is not null)
                {
                    var entry = chrome[previous];
                    if (entry.Toolbar is { } toolbar) toolsHost.Controls.Remove(toolbar);
                    if (entry.Status is { } status) statusHost.Controls.Remove(status);
                }

                ActiveAnalysis = analysis;
                currentTool = tool;
                lastActive[tool] = analysis;
                Progress();
                RefreshTabs();
                Mount(analysis);
                var initial = !analysis.Created || reuseLayout
                    ? DesktopTheme.Descendants(analysis).Where(c => c is Panel or GroupBox or TabControl).ToArray()
                    : Array.Empty<Control>();
                analysis.SuspendLayout();
                foreach (var child in initial) child.SuspendLayout();
                try
                {
                    if (!reuseLayout) analysis.Bounds = content.ClientRectangle;
                    Progress();
                    // Keep native handles of unselected pages lazy. Reuse the hosted document on return.
                    RestoringLayout = reuseLayout;
                    SwitchCheckpoint?.Invoke("before-show");
                    analysis.Show();
                    SwitchCheckpoint?.Invoke("show");
                    analysis.BringToFront();
                    previous?.Hide();
                    emptyPage.Hide();
                    toolEmpty.Hide();
                }
                finally
                {
                    RestoringLayout = false;
                    foreach (var child in initial.Reverse())
                        if (!child.IsDisposed) child.ResumeLayout(!reuseLayout);
                    analysis.ResumeLayout(performLayout: !reuseLayout);
                    SwitchCheckpoint?.Invoke("layout");
                    Progress();
                }
            }));
        }
        finally
        {
            statusHost.ResumeLayout(performLayout: true);
            switching = false;
        }
        UpdateSidebar();
        Progress();
        Text = WindowCaption(analysis);
        navigation.SelectedNode = navigation.Nodes.Find(tool.Name, searchAllChildren: true)[0];
        UpdateNavigationSelection(tool);
        navigation.Invalidate();
        if (cover != null)
        {
            // Flush only outstanding paint regions under the cover.
            SwitchCheckpoint?.Invoke("before-paint");
            FlushPendingPaint(Handle, IntPtr.Zero, IntPtr.Zero, 0x0180);
            // WM_SETREDRAW suppressed the returning child HWNDs' show paints.
            // Invalidate the visible page, not the full workspace or hidden tabs.
            if (returning != null)
            {
                const uint invalidateChildrenNow = 0x0001 | 0x0080 | 0x0100;
                FlushPendingPaint(analysis.Handle, IntPtr.Zero, IntPtr.Zero, invalidateChildrenNow);
                FlushPendingPaint(toolsHost.Handle, IntPtr.Zero, IntPtr.Zero, invalidateChildrenNow);
                GdiFlush();
            }
            SwitchCheckpoint?.Invoke("painted");
        }
    }

    // The result export of a tool: its 분석지 (결과 CSV was replaced by the 분석지, user decision 2026-12-01).
    private static ToolStripItem? FindCsv(ToolStrip toolbar) =>
        toolbar.Items.Cast<ToolStripItem>().FirstOrDefault(item => item.Available && (item.Text ?? "").Contains("분석지")) ??
        toolbar.Items.Cast<ToolStripItem>().FirstOrDefault(item => item.Available && (item.Text ?? "").Contains("CSV"));

    // Replace the legacy CSV action with a report built after running the tool's normal calculation.
    internal const string GenericSheetBefore = "GenericSheetBefore";
    internal const string KeepResultCsv = "KeepResultCsv";

    private void AddGenericSheet(Form analysis, ToolStrip toolbar)
    {
        if (analysis is GradeWindow) return; // No worksheet until the report stage.
        if (toolbar.Items.Cast<ToolStripItem>().Any(item => (item.Text ?? "").Contains("분석지"))) return;
        var csv = toolbar.Items.Cast<ToolStripItem>().FirstOrDefault(item => item is ToolStripButton && (item.Text ?? "").Contains("CSV"));
        var run = FindAnalysisCommand(toolbar);
        var sheet = new ToolStripButton("분석지 내보내기") { ToolTipText = "현재 입력을 분석하고 분석지를 저장합니다 (Excel·PDF)." };
        sheet.Enabled = run?.Enabled == true;
        if (csv?.Name == KeepResultCsv) sheet.Overflow = ToolStripItemOverflow.Never;
        if (run is not null) run.EnabledChanged += (_, _) => sheet.Enabled = run.Enabled;
        sheet.Click += async (_, _) =>
        {
            if (AnalysisSheetExport.Cancel(sheet)) return;
            try
            {
                if (AnalyzeForExport(analysis) is not { } built) return;
                var written = await AnalysisSheetExport.SaveAsync(this, built, TabTitle(analysis), sheet);
                if (written is not null && chrome.TryGetValue(analysis, out var entry) && entry.Status is { } status && status.Items.Count > 0)
                    status.Items[0].Text = $"분석지 저장 완료 · {Path.GetFileName(written)}";
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                if (!IsDisposed) AppMessage.Show(this, error.Message, "분석지 내보내기", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        if (csv is not null)
        {
            toolbar.Items.Insert(toolbar.Items.IndexOf(csv), sheet);
            if (csv.Name != KeepResultCsv) csv.Available = false;
        }
        else if (toolbar.Items.IndexOfKey(GenericSheetBefore) is var position && position >= 0)
            toolbar.Items.Insert(position, sheet);
        else toolbar.Items.Add(sheet);
    }

    private static ToolStripItem? FindAnalysisCommand(ToolStrip toolbar) => toolbar.Items.Cast<ToolStripItem>()
        .FirstOrDefault(item => item.Available && item.Text == "분석 실행");

    internal AnalysisSheet? AnalyzeForExport(Form analysis)
    {
        if (chrome[analysis].Toolbar is not { } toolbar || FindAnalysisCommand(toolbar) is not { Enabled: true } run)
            return null;

        var version = AnalysisPresentation.Get(analysis)?.ResultVersion ?? 0;
        if (!AppMessage.RunForAnalysisSheet(analysis, () =>
            {
                AnalysisRunButton.RunImmediately(run);
                return AnalysisPresentation.Get(analysis) is { Basis: not null } result && result.ResultVersion != version;
            }))
            return null;

        return analysis is IAnalysisSheetSource source
            ? source.BuildAnalysisSheet()
            : GenericAnalysisSheet.Build(analysis, ToolTitle(analysis.GetType()), TabTitle(analysis));
    }

    private void UpdateActiveSidebar(object? sender, EventArgs e) => UpdateSidebar();

    internal void PresentationChanged(Form analysis)
    {
        if (analysis == ActiveAnalysis || analysis.GetType() == currentTool) UpdateSidebar();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Application.RemoveMessageFilter(this);
            // Stop native custom-draw notifications before WinForms destroys the tree's handle.
            navigation.DrawNode -= DrawNavigationItem;
            if (navigation.IsHandleCreated) navigation.DrawMode = TreeViewDrawMode.Normal;
            badgeTimer.Dispose();
            foreach (var countMotion in badgeCountMotions.Values) countMotion.Dispose();
            navigationBold?.Dispose();
            navigationGroup?.Dispose();
            navigationHover.Dispose();
            RecentFiles.Changed -= OnRecentChanged;
            workspaceTips.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel) return;

        var all = documents.Values.SelectMany(list => list).ToArray();
        var changed = all.Where(form => form is IAnalysisDocument { IsDirty: true }).ToArray();
        HashSet<Form>? selected = null;
        if (changed.Length > 1 && AppMessage.Automatic is null)
        {
            using var dialog = new WorkspaceSaveSelection(changed.Select(form =>
                $"{ToolTitle(form.GetType())} · {TabTitle(form)}").ToArray());
            if (dialog.ShowDialog(this) != DialogResult.OK) { e.Cancel = true; return; }
            selected = dialog.SelectedIndices.Select(index => changed[index]).ToHashSet();
        }
        // Attempt selected saves before discarding or closing other documents.
        foreach (var analysis in selected is null ? all.AsEnumerable() : all.OrderByDescending(selected.Contains))
        {
            if (selected is null) analysis.Close();
            else AppMessage.CloseWithSaveChoice(analysis, selected.Contains(analysis));
            if (analysis.IsDisposed) continue;
            ShowAnalysis(analysis);
            e.Cancel = true;
            break;
        }
    }
}
