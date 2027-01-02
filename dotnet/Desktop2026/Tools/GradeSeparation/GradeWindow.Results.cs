using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class GradeWindow
{
    private readonly GradeBanner banner = new();
    private readonly GradeNotice staleNotice;
    private readonly GradeChart chart = new();
    private readonly GradePlan pairPlan = new(interactive: false);
    private readonly GradeCopyButton copyText = new();
    private readonly GradeTable pairTable = new("교차 방향별 검토결과", selectable: true, new GradeColumn("교차 방향", 32, Bold: true),
        new GradeColumn("교통량 ①", 25, GradeAlign.Right), new GradeColumn("교통량 ②", 25, GradeAlign.Right), new GradeColumn("영역", 18, Bold: true));
    private readonly GradeTable capacityTable = new("접근로별 유입부 용량", selectable: false, new GradeColumn("접근로", 11, Bold: true),
        new GradeColumn("좌/우 (%)", 18, GradeAlign.Right), new GradeColumn("이동류\n보정계수", 14, GradeAlign.Right), new GradeColumn("중차량\n보정계수", 14, GradeAlign.Right),
        new GradeColumn("P", 15, GradeAlign.Right), new GradeColumn("P′", 15, GradeAlign.Right), new GradeColumn("C", 13, GradeAlign.Right));
    private readonly Label reportText = new() { UseMnemonic = false, AccessibleName = "검토결과 문구" };
    private readonly Label emptyText = new()
    {
        Text = "입력을 확인한 뒤 분석 실행(F5)을 누르세요.", TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false,
    };
    private readonly GradeActions actions = new();
    private GradeCard chartCard = null!, pairCard = null!, capacityCard = null!, textCard = null!, actionCard = null!, resultSignalCard = null!;
    private GradePage resultPage = null!;
    private GradeResult? result;
    private Control? actionHost;
    private bool stale;

    internal const string ChartNote = "P는 회전 차로를 부가하지 않은 경우, P′는 부가한 경우의 유입부 용량, C는 단로부 용량입니다.";

    private void BuildResults()
    {
        chartCard = new GradeCard("교차로 용량 관계", "교차로 설계 지침 그림 1-2", chart);
        pairCard = new GradeCard("교차 방향별 검토결과", "대/시", pairTable, pairPlan);
        capacityCard = new GradeCard("접근로별 유입부 용량", "대/녹색시간", capacityTable);
        textCard = new GradeCard("검토결과", "", reportText, copyText);
        actionCard = new GradeCard { AccessibleName = "내보내기" };
        resultSignalCard = NewSignalCard();
        chartCard.Paint += (_, e) =>
        {
            if (chartCard.Height - chart.Bottom < Font.Height) return;
            CenteredText.Draw(e.Graphics, ChartNote, Font, Rectangle.FromLTRB(Px(16), chart.Bottom, chartCard.Width - Px(16), chartCard.Height - Px(8)), DesktopTheme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        };
        resultPage = new GradePage(ArrangeResults, emptyText, banner, staleNotice, resultSignalCard, chartCard, pairCard, actionCard, capacityCard, textCard);
        resultHost.Controls.Add(resultPage);
        actionCard.Controls.Add(actions);
        pairPlan.Highlight = direction => SelectedPair is { } pair && (pair.First.Direction == direction || pair.Second.Direction == direction);
        pairTable.RowSelected += ShowPair;
        actions.Copy += () => Guard(CopyChart);
        actions.SaveOne += () => Guard(SaveChart);
        actions.SaveAll += () => Guard(SaveAllCharts);
        copyText.Click += (_, _) => Guard(() =>
        {
            if (result is null || stale) return;
            SetClipboard(new DataObject(DataFormats.UnicodeText, result.ReportText));
            AnalysisToast.Notify(this, "검토결과 문구를 복사했습니다.");
        });
    }

    internal GradePair? SelectedPair => chart.Pair;
    internal GradeResult? Result => result;
    internal bool IsStale => stale;

    private void ShowResult(GradeResult value)
    {
        result = value;
        stale = false;
        banner.Present(value);
        pairTable.Present(value.Pairs.Select(pair => new[] { pair.Name, pair.First.Volume.ToString("N0"), pair.Second.Volume.ToString("N0"), pair.Area.ToString() }).ToArray(),
            value.Pairs.ToList().IndexOf(value.Worst));
        capacityTable.Present(value.Capacities.Select(row =>
        {
            var total = Math.Max(1, row.Volume);
            return new[] { row.Direction.ToString(), $"{row.Approach.Left / total * 100:0.0}/{row.Approach.Right / total * 100:0.0}",
                row.MovementFactor.ToString("0.0000"), row.HeavyFactor.ToString("0.0000"), row.Entry.ToString("N1"), row.WithTurnLanes.ToString("N1"), row.Segment.ToString("N0") };
        }).ToArray());
        reportText.Text = value.ReportText;
        pairPlan.Present(input.Approaches);
        ShowPair(value.Pairs.ToList().IndexOf(value.Worst));
        AnalysisPresentation.Set(this, value.Area.ToString(), "교차로 설계 지침(2025.06) · 2026 도로용량편람",
            ("교차로", $"{value.Legs}지"), ("유입교통량", $"{value.Volume:N0}대/시"), ("가장 불리한 교차 방향", value.Worst.Name));
        RefreshActions();
        resultPage.Arrange();
        ShowTab(results: true);
    }

    private void ClearResult()
    {
        result = null;
        stale = false;
        chart.Pair = null;
        AnalysisPresentation.Clear(this);
        resultPage.Arrange();
    }

    private void SetStale(bool value)
    {
        if (stale == value) return;
        stale = value;
        RefreshActions();
        resultPage.Arrange();
    }

    private void ShowPair(int index)
    {
        if (result is null || index < 0 || index >= result.Pairs.Count) return;
        chart.Pair = result.Pairs[index];
        pairPlan.Invalidate();
    }

    private void RefreshActions()
    {
        actions.Present(result is not null, result is not null && !stale, legacy && result is null);
        copyText.Enabled = result is not null && !stale;
        PlaceActions();
    }

    bool IResultActions.HasResult => result is not null;

    void IResultActions.ShowActions(Control? host)
    {
        if (actionHost == host) return;
        actionHost = host;
        PlaceActions();
        resultPage.Arrange();
    }

    private void PlaceActions()
    {
        var target = actionHost ?? actionCard;
        if (actions.Parent != target)
        {
            target.Controls.Add(actions);
            actions.Compact = actionHost is null;
        }
        if (actionHost is not { } host) return;
        actions.Dock = DockStyle.None;
        actions.SetBounds(0, 0, host.ClientSize.Width, actions.HeightFor(host.ClientSize.Width));
        host.Height = actions.Height;
    }

    private int ArrangeResults(int width)
    {
        Control[] all = [banner, staleNotice, resultSignalCard, chartCard, pairCard, actionCard, capacityCard, textCard];
        foreach (var control in all) control.Visible = result is not null;
        emptyText.Visible = result is null;
        int edge = Px(16), gap = Px(12), y = Px(4), right = width - edge, full = right - edge;
        if (result is null)
        {
            emptyText.ForeColor = DesktopTheme.Muted;
            emptyText.SetBounds(edge, y, full, Px(160));
            return emptyText.Bottom;
        }
        var panel = actionHost is not null;
        var wide = panel && full >= Px(820);
        staleNotice.Visible = stale;
        actionCard.Visible = !panel;
        resultSignalCard.Visible = input.Source is not null;
        void Row(Control control, int height)
        {
            control.SetBounds(edge, y, full, height);
            y = control.Bottom + gap;
        }
        if (stale) Row(staleNotice, staleNotice.HeightFor(full));
        Row(banner, banner.HeightFor(full));
        if (input.Source is not null && (wide || panel)) Row(resultSignalCard, Px(44));

        var left = full * (wide ? 52 : 54) / 100;
        var sideWidth = full - left - gap;
        var inner = sideWidth - 2 * Px(16);
        var plan = inner >= Px(330) ? Px(124) : 0;
        pairPlan.Visible = plan > 0;
        pairCard.Hint = sideWidth >= Px(380) ? "행을 선택하면 도표가 바뀝니다 · 대/시" : "대/시";
        var pairWidth = inner - (plan > 0 ? plan + Px(4) : 0);
        var pairHeight = pairTable.HeightFor(pairWidth);
        var textWidth = (wide || panel ? sideWidth : full) - 2 * Px(16);
        var textHeight = TextRenderer.MeasureText(reportText.Text, reportText.Font, new Size(textWidth, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        var top = y;
        var sideLeft = edge + left + gap;
        void Side(Control control, int height)
        {
            control.SetBounds(sideLeft, y, sideWidth, height);
            y = control.Bottom + gap;
        }
        Side(pairCard, pairCard.Frame + Math.Max(pairHeight, plan));
        pairTable.SetBounds(Px(16), pairCard.Inner.Top, pairWidth, pairHeight);
        pairPlan.SetBounds(pairCard.Width - Px(12) - plan, pairCard.Inner.Top + Math.Max(0, (Math.Max(pairHeight, plan) - plan) / 2), plan, plan);
        if (!panel) Side(actionCard, actions.HeightFor(inner) + Px(24));
        if (wide)
        {
            Side(capacityCard, capacityCard.Frame + capacityTable.HeightFor(inner));
            Side(textCard, textCard.Frame + textHeight);
        }
        else if (panel) Side(textCard, textCard.Frame + textHeight);

        // 도표 카드는 오른쪽 열과 같은 높이로 두고, 넓은 창에서는 화면 아래까지 채운다.
        // 좁은 창에서는 도표가 첫 화면 안에 보이도록 창 높이에 맞추고 용량 설명을 뺀다.
        var noteHeight = wide ? GradeUi.TextHeight(this, ChartNote, left - 2 * Px(16)) + Px(12) : 0;
        var chartTop = chartCard.Inner.Top;
        var wanted = Math.Min(left - 2 * Px(12), Px(470));
        if (!wide) wanted = Math.Min(wanted, Math.Max(Px(340), resultPage.ClientSize.Height - top - chartTop - Px(20)));
        var bottom = Math.Max(y - gap, top + chartTop + wanted + noteHeight + Px(4));
        if (wide) bottom = Math.Max(bottom, Math.Min(resultPage.ClientSize.Height - Px(16), top + chartTop + wanted + noteHeight + Px(80)));
        chartCard.SetBounds(edge, top, left, bottom - top);
        chart.SetBounds(Px(12), chartTop, left - 2 * Px(12), chartCard.Height - chartTop - Math.Max(noteHeight, Px(4)));
        y = bottom + gap;
        if (!wide)
        {
            if (input.Source is not null && !panel) Row(resultSignalCard, Px(44));
            Row(capacityCard, capacityCard.Frame + capacityTable.HeightFor(full - 2 * Px(16)));
            if (!panel) Row(textCard, textCard.Frame + textHeight);
        }
        else
        {
            // 오른쪽 열이 짧으면 마지막 카드를 도표 카드와 같은 높이까지 늘린다.
            if (textCard.Bottom < chartCard.Bottom) textCard.Height = chartCard.Bottom - textCard.Top;
        }
        if (!wide && panel && textCard.Bottom < chartCard.Bottom) textCard.Height = chartCard.Bottom - textCard.Top;
        if (!wide && !panel && actionCard.Bottom < chartCard.Bottom) actionCard.Height = chartCard.Bottom - actionCard.Top;
        capacityTable.SetBounds(Px(16), capacityCard.Inner.Top, capacityCard.Width - 2 * Px(16), capacityTable.HeightFor(capacityCard.Width - 2 * Px(16)));
        reportText.SetBounds(Px(16), textCard.Inner.Top, textWidth, textHeight + Px(2));
        reportText.ForeColor = DesktopTheme.Text;
        var titleBox = textCard.TitleBounds;
        copyText.SetBounds(titleBox.Left + textCard.TitleWidth + Px(4), titleBox.Top, Px(24), Px(24));
        if (!panel)
        {
            var height = actions.HeightFor(inner);
            actions.SetBounds(Px(16), (actionCard.Height - height) / 2, inner, height);
        }
        foreach (var card in new[] { chartCard, pairCard, capacityCard, textCard, actionCard, resultSignalCard }) card.Invalidate();
        return y - gap + Px(16);
    }

    private static void SetClipboard(DataObject data)
    {
        try { Clipboard.SetDataObject(data, copy: true, retryTimes: 10, retryDelay: 50); }
        catch (ExternalException error) { throw new IOException("클립보드를 사용할 수 없습니다. 잠시 뒤 다시 시도하세요.", error); }
    }

    private void CopyChart()
    {
        if (stale || SelectedPair is not { } pair) return;
        using var image = GradeChart.Export(pair);
        // PNG keeps the 300 dpi size (71 mm) in Word and 한글; the bitmap is for programs that read only that.
        using var png = new MemoryStream();
        image.Save(png, ImageFormat.Png);
        var data = new DataObject();
        data.SetData("PNG", false, png);
        data.SetData(DataFormats.Bitmap, true, image);
        SetClipboard(data);
        AnalysisToast.Notify(this, $"{pair.Name} 도표를 클립보드에 복사했습니다.");
    }

    private string ChartFile(GradePair pair)
    {
        var name = path is not null ? Path.GetFileNameWithoutExtension(path) : ((IAnalysisDocument)this).DocumentName ?? ToolName;
        return $"{name}_{pair.Name.Replace('–', '-')}.png";
    }

    private void SaveChart()
    {
        if (stale || SelectedPair is not { } pair) return;
        using var dialog = SaveLocation.CreateDialog("PNG 그림|*.png", "png", ChartFile(pair));
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
        WriteChart(pair, dialog.FileName);
        SaveLocation.RememberFile(dialog.FileName);
        AnalysisToast.Notify(this, $"{pair.Name} 도표를 저장했습니다.");
    }

    private void SaveAllCharts()
    {
        if (stale || result is null) return;
        using var dialog = new FolderBrowserDialog { Description = "도표를 저장할 폴더", UseDescriptionForTitle = true, InitialDirectory = SaveLocation.Folder };
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
        SaveAllCharts(dialog.SelectedPath);
    }

    internal void SaveAllCharts(string folder)
    {
        var files = result!.Pairs.Select(pair => (Pair: pair, File: Path.Combine(folder, ChartFile(pair)))).ToArray();
        var existing = files.Count(item => File.Exists(item.File));
        if (existing > 0 && !AppMessage.Confirm(this, $"이 폴더에 같은 이름의 그림이 {existing}개 있습니다.\n덮어쓰시겠습니까?", "전체 PNG 저장", "덮어쓰기")) return;
        foreach (var (pair, file) in files) WriteChart(pair, file);
        SaveLocation.RememberFolder(folder);
        AnalysisToast.Notify(this, $"도표 {files.Length}개를 저장했습니다.");
    }

    private static void WriteChart(GradePair pair, string file)
    {
        using var image = GradeChart.Export(pair);
        using var content = new MemoryStream();
        image.Save(content, ImageFormat.Png);
        File.WriteAllBytes(file, content.ToArray());
    }
}

// 결과 머리 띠: 영역 글자와 지침의 영역 설명, 가장 불리한 교차 방향
internal sealed class GradeBanner : Control
{
    private GradeResult? result;

    internal GradeBanner()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        AccessibleRole = AccessibleRole.StaticText;
    }

    private string Detail => result is not { } value ? "" : $"가장 불리한 교차 방향 {value.Worst.Name} · 교통량 {value.Worst.First.Volume:N0} · {value.Worst.Second.Volume:N0}대/시" +
        (value.Excluded.Count == 0 ? "" : $" · 부도로 {string.Join(", ", value.Excluded)} 제외");

    internal void Present(GradeResult value)
    {
        result = value;
        AccessibleName = $"영역 {value.Area}. {value.AreaText}. {Detail}";
        Invalidate();
    }

    private int TextLeft => DesktopTheme.Px(this, 72);
    private Font TitleFont => GradeUi.Font(this, 1.35f, bold: true);
    private const TextFormatFlags Wrapped = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
    private int TitleHeight(int width) => TextRenderer.MeasureText(result?.AreaText ?? "", TitleFont, new Size(Math.Max(1, width - TextLeft - DesktopTheme.Px(this, 16)), int.MaxValue), Wrapped).Height;
    internal int HeightFor(int width) => TitleHeight(width) + Font.Height + DesktopTheme.Px(this, 28);

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? DesktopTheme.Background);
        if (result is null) return;
        var (fill, ink) = result.Area switch { 'A' => (0xE9F6EE, 0x1B6B43), 'B' => (0xEAF1FD, 0x1F4E9E), 'C' => (0xFFF6E5, 0x8A5200), _ => (0xFCEDEC, 0x9B2A25) };
        static Color Rgb(int value) => Theme.Tone(Color.FromArgb(unchecked((int)0xFF000000) | value));
        DesktopTheme.Round(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), DesktopTheme.Px(this, DesktopTheme.Radius), Rgb(fill), Rgb(ink));
        GradeUi.Text(e.Graphics, result.Area.ToString(), GradeUi.Font(this, 2.8f, bold: true), new Rectangle(0, 0, TextLeft, Height), Rgb(ink), TextFormatFlags.HorizontalCenter);
        var title = TitleHeight(Width);
        var top = (Height - title - Font.Height - DesktopTheme.Px(this, 4)) / 2;
        var width = Width - TextLeft - DesktopTheme.Px(this, 16);
        TextRenderer.DrawText(e.Graphics, result.AreaText, TitleFont, new Rectangle(TextLeft, top, width, title), Rgb(ink), Wrapped);
        GradeUi.Text(e.Graphics, Detail, Font, new Rectangle(TextLeft, top + title + DesktopTheme.Px(this, 4), width, Font.Height + 2), DesktopTheme.Text);
    }
}

// 도표 복사와 저장. 오른쪽 결과 칸에 두고, 칸이 숨겨지는 좁은 창에서는 결과 탭으로 옮긴다.
internal sealed class GradeActions : Panel
{
    private readonly RoundedButton copy = new AccentButton { Text = "클립보드에 복사하기" }, save = new() { Text = "PNG 저장" }, saveAll = new() { Text = "전체 PNG 저장" };
    private bool buttons, legacy, compact;
    internal event Action? Copy, SaveOne, SaveAll;
    internal bool Compact { get => compact; set { compact = value; PerformLayout(); Invalidate(); } }

    private static readonly string[] Missing = ["가져오지 않는 값", "현시와 포화교통류율", "차로별 교통량", "계수 출처"];
    private const string LegacyNote = "저장하면 KHCA 파일(.khca26)로 새로 만들고, 기존 파일은 바꾸지 않습니다.";

    internal GradeActions()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        BackColor = DesktopTheme.Surface;
        foreach (var button in new[] { copy, save, saveAll }) button.AccessibleName = button.Text;
        copy.AccessibleDescription = "화면에 보이는 도표 하나를 복사합니다.";
        save.AccessibleDescription = "화면에 보이는 도표 하나를 저장합니다.";
        saveAll.AccessibleDescription = "모든 교차 방향의 도표를 저장합니다.";
        copy.Click += (_, _) => Copy?.Invoke();
        save.Click += (_, _) => SaveOne?.Invoke();
        saveAll.Click += (_, _) => SaveAll?.Invoke();
        Controls.AddRange([copy, save, saveAll]);
    }

    internal void Present(bool show, bool enabled, bool legacyFile)
    {
        buttons = show;
        legacy = legacyFile;
        foreach (var button in new[] { copy, save, saveAll })
        {
            button.Visible = show;
            button.Enabled = enabled;
        }
        PerformLayout();
        Invalidate();
    }

    private int ButtonHeight => DesktopTheme.Px(this, DesktopTheme.ControlHeight);
    private int Gap => DesktopTheme.Px(this, DesktopTheme.Space8);
    private int NoteHeight(int width) => GradeUi.TextHeight(this, LegacyNote, width - 4 * Gap) + 2 * Gap;
    private int LineHeight => Font.Height + DesktopTheme.Px(this, 6);
    internal int HeightFor(int width) => buttons ? compact ? 2 * ButtonHeight + Gap : 3 * ButtonHeight + 2 * Gap
        : legacy && !compact ? 2 * LineHeight + Missing.Length * LineHeight + NoteHeight(width) + 2 * Gap : 0;

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        copy.SetBounds(0, 0, Width, ButtonHeight);
        if (compact)
        {
            var half = (Width - Gap) / 2;
            save.SetBounds(0, ButtonHeight + Gap, half, ButtonHeight);
            saveAll.SetBounds(half + Gap, ButtonHeight + Gap, Width - half - Gap, ButtonHeight);
        }
        else
        {
            save.SetBounds(0, ButtonHeight + Gap, Width, ButtonHeight);
            saveAll.SetBounds(0, 2 * (ButtonHeight + Gap), Width, ButtonHeight);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (buttons || !legacy || compact) return;
        GradeUi.Text(e.Graphics, "기존 파일 불러오기", GradeUi.Font(this, bold: true), new Rectangle(0, 0, Width, LineHeight), DesktopTheme.Text);
        var top = LineHeight + Gap / 2;
        var list = new Rectangle(0, top, Width - 1, Missing.Length * LineHeight + 2 * Gap);
        DesktopTheme.Round(e.Graphics, list, DesktopTheme.Px(this, DesktopTheme.Radius), DesktopTheme.Surface, DesktopTheme.Border);
        for (var i = 0; i < Missing.Length; i++)
            GradeUi.Text(e.Graphics, Missing[i], GradeUi.Font(this, bold: i == 0), new Rectangle(2 * Gap, top + Gap + i * LineHeight, Width - 4 * Gap, LineHeight), i == 0 ? DesktopTheme.Text : DesktopTheme.Muted);
        var note = new Rectangle(0, list.Bottom + Gap, Width - 1, NoteHeight(Width));
        DesktopTheme.Round(e.Graphics, note, DesktopTheme.Px(this, DesktopTheme.Radius), DesktopTheme.AccentTint, DesktopTheme.AccentTint);
        CenteredText.Draw(e.Graphics, LegacyNote, Font, Rectangle.Inflate(note, -2 * Gap, 0), DesktopTheme.AccentText,
            TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }
}
