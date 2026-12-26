namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow
{
    // GS-05. Project save and chart copy/PNG remain independent of report commands.
    private static bool SupportsCommand(Form? tool, string? command) => tool switch
    {
        _ => true
    };

    private void FillMenu(ToolStripMenuItem menu, Predicate<ToolStripItem> include)
    {
        foreach (var old in menu.DropDownItems.Cast<ToolStripItem>().ToArray()) old.Dispose();
        var source = ActiveAnalysis is { } active ? chrome[active].Toolbar : idleTools;
        if (source is not null)
            foreach (ToolStripItem item in source.Items)
                if (item.Available && SupportsCommand(ActiveAnalysis, item.Text) && include(item)) menu.DropDownItems.Add(MenuItem(item));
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

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!SupportsCommand(ActiveAnalysis, ShortcutCommand(keyData))) return true;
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
        "분석 실행" => "F5",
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
        return toolbar is null || !SupportsCommand(ActiveAnalysis, text) ? null : Find(toolbar.Items, text);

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

    // The result export of a tool: its 분석지 (결과 CSV was replaced by the 분석지, user decision 2026-12-01).
    private static ToolStripItem? FindCsv(ToolStrip toolbar) =>
        toolbar.Items.Cast<ToolStripItem>().FirstOrDefault(item => item.Available && (item.Text ?? "").Contains("분석지")) ??
        toolbar.Items.Cast<ToolStripItem>().FirstOrDefault(item => item.Available && (item.Text ?? "").Contains("CSV"));

    // Replace the legacy CSV action with a report built after running the tool's normal calculation.
    internal const string GenericSheetBefore = "GenericSheetBefore";
    internal const string KeepResultCsv = "KeepResultCsv";

    private void AddGenericSheet(Form analysis, ToolStrip toolbar)
    {
        if (!SupportsCommand(analysis, "분석지 내보내기")) return; // 분석지 없음(사용자 결정)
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

    internal AnalysisSheet? AnalyzeForExport(Form analysis, bool quiet = false)
    {
        if (analysis is ISectionDocument { ActiveTable: not null } document)
        {
            try { return document.SectionSheet(); }
            catch (ArgumentException error) { throw new InvalidDataException(error.Message,error); }
        }
        if (analysis is SignalWindow signal) return signal.AnalyzeForExport(quiet);
        if (!SupportsCommand(analysis, "분석지 내보내기") || chrome[analysis].Toolbar is not { } toolbar || FindAnalysisCommand(toolbar) is not { Enabled: true } run)
            return null;

        var version = AnalysisPresentation.Get(analysis)?.ResultVersion ?? 0;
        if (!AppMessage.RunForAnalysisSheet(analysis, () =>
            {
                AnalysisRunButton.RunImmediately(run);
                return AnalysisPresentation.Get(analysis) is { Basis: not null } result && result.ResultVersion != version;
            }, quiet))
            return null;

        return analysis is IAnalysisSheetSource source
            ? source.BuildAnalysisSheet()
            : GenericAnalysisSheet.Build(analysis, ToolTitle(analysis.GetType()), TabTitle(analysis));
    }
}
