using Khcm.Edition2026;

namespace Khcm.Desktop;

// The first page of the tool: two analysed signalised junctions. The detail page stays for lane groups that are typed by hand.
internal sealed partial class DiamondWindow
{
    private readonly DiamondPairView pair = new();

    IResultTable? ITableDocument.ResultTable => mainTabs.OnSheet ? pair : null;
    void ITableDocument.MarkImported(string title) { }
    AnalysisSheet? ITableDocument.SectionSheet() => pair.Sheet();

    private TabPage PairPage()
    {
        var page = new TabPage("← 두 교차로") { Padding = new Padding(16), Controls = { pair } };
        SectionTableView.PrepareDetailPage(page);
        pair.Edited += edits.MarkChanged;
        pair.Status += message => status.Text = message;
        edits.Pending = () => pair.Pending;
        return page;
    }

    private void NewPair() => ShowPair(new(), null);

    // Checks of the detail page open the same example with its lane groups.
    internal void OpenExample(int number, bool detail)
    {
        if (detail) { LoadInput(DiamondExamples.Load(number)); return; }
        ShowPair(DiamondPairExamples.Load(number), null);
        if (pair.Result.Result is null) status.Text = $"편람 예제를 열었습니다. {pair.Result.Message}";
    }

    internal void ShowPair(DiamondPairInput input, string? file)
    {
        FillDetail(DiamondExamples.Blank(), file, true);
        pair.LoadInput(input);
        mainTabs.Present(true);
        status.Text = file is not null ? $"{Path.GetFileName(file)} 열기 완료" : input.First is null ? "교차로 두 개를 고르세요." : "편람 예제를 열었습니다.";
        edits.Reset(replaceInput: true);
    }

    private DiamondInput PairExchange()
    {
        pair.Finish();
        if (pair.Result.Input is not { } input) throw new InvalidDataException(pair.Result.Message);
        if (input.Approaches.Any(approach => approach.PeakHourFactor is not null || approach.HeavyShare is not null))
            throw new InvalidDataException("접근로마다 PHF나 중차량 비율이 달라 KHCS 결합부 파일에 담을 수 없습니다. 분석지로 내보내세요.");
        return input with { Name = pair.Title };
    }
}
