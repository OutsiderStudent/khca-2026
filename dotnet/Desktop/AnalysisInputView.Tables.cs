using System.Globalization;
using System.Reflection;
using Khcm.Calculations;
using Khcm.LegacyFiles;
using KHCM2019.도시및교외간선도로;
using KHCM2019.신호교차로;

namespace Khcm.Desktop;

internal sealed partial class AnalysisInputView
{
    private readonly Dictionary<string, RepeatedTable> approachTables = [];

    private void AddTables()
    {
        switch (module)
        {
            case "다차로도로":
                AddArrayTable("도로·교통 조건", "소구간", "v소구간수",
                    ["v설계속도", "v차로폭", "v측방여유폭", "vPHF", "v중차량구성비"]);
                AddArrayTable("소구간 데이터", "소구간", "v소구간수",
                    ["v구간길이", "v차로수", "v구간교통량", "v유출입지점수", "v평면굴곡도", "v종단경사도", "v신호주기", "v녹색시간비율",
                     "v현장_구간별승용차평균통행속도", "v현장_구간별중차량평균통행속도"]);
                break;
            case "대중교통":
                AddArrayTable("정류장별 데이터", "정류장", "v정류장수",
                    ["v하차승객_인", "v승차승객_인", "v요금형태비율_버스카드", "v요금형태비율_현금_거스름없음",
                     "v요금형태비율_현금_거스름있음", "v통행로특성", "v유효녹색시간비율", "v버스베이유무",
                     "v버스대기비율", "v정류장길이", "v모든버스의평균승차인원"],
                    () => Mode != "운행시격 및 운행시간 산정");
                break;
            case "이차로도로":
                AddArrayTable("신호교차로 데이터", "교차로", "v신호교차로수",
                    ["v진행방향좌회전전용차로유무", "v진행방향좌회전교통량", "v진행방향유효녹색시간비", "v진행방향제어지체", "v진행방향교통량_교차로"],
                    () => Mode != "2+1차로도로 분석" && Convert.ToString(Read("v분석유형")) == "유형2");
                break;
            case "자전거도로":
                AddArrayTable("신호교차로 데이터", "교차로", "v도시가로상_신호교차로수",
                    ["v도시가로상_신호교차로_자전거도로폭", "v도시가로상_신호교차로_첨두자전거교통량",
                     "v도시가로상_신호교차로_유효녹색시간", "v도시가로상_신호교차로_주기"],
                    () => Mode == "도시가로상자전거도로");
                AddArrayTable("링크 데이터", "링크", "v도시가로상_신호교차로수",
                    ["v도시가로상_링크길이", "v도시가로상_자전거순행속도"],
                    () => Mode == "도시가로상자전거도로", extra: 1);
                break;
            case "도시및교외간선도로":
                AddListTable<일반신호데이터>("신호교차로", "교차로", "m신호데이터_lt", "v교차로코드",
                    ["v교차로코드", "v교차로명", "vActivite접근로명", "v직진차로군녹색시간비", "voffset",
                     "v접근로옵셋편의율", "v직진차로군교통량", "v직진차로군용량", "v직진차로군포화도",
                     "v직진차로군균일지체", "v직진차로군증분지체", "v직진차로군추가지체", "v직진차로군연동계수",
                     "v신호제어유형", "v도착형태"]);
                AddListTable<중앙버스신호데이터>("중앙버스전용차로", "교차로", "m중앙버스신호데이터_lt", "v중앙버스_교차로코드",
                    ["v중앙버스_교차로코드", "v중앙버스_교차로명", "v중앙버스_직진차로군녹색시간비", "v중앙버스_offset",
                     "v중앙버스_옵셋편의율", "v중앙버스_직진차로군교통량", "v중앙버스_직진차로군용량", "v중앙버스_직진차로군편도차로수",
                     "v중앙버스_직진차로군초기차량대수", "v중앙버스_직진차로군포화도", "v중앙버스_직진차로군균일지체",
                     "v중앙버스_직진차로군증분지체", "v중앙버스_직진차로군추가지체", "v중앙버스_직진차로군연동계수", "v중앙버스_앞지르기유무"],
                    () => IsChecked("v중앙버스전용차로유무"));
                AddListTable<구간데이터>("소구간", "소구간", "m구간데이터_lt", "v구간코드",
                    ["v구간코드", "v구간길이", "v구간편도차로수", "v구간자유속도", "v길이당버스정류장수",
                     "v길이당진출입로수", "v구간신호횡단보도수", "v구간신호횡단보도연동여부"]);
                break;
            case "비신호교차로":
                foreach (var direction in new[] { "SB", "WB", "NB", "EB" }) AddUnsignalizedTable(direction);
                break;
            case "회전교차로":
                foreach (var direction in SignalTopology.Directions) AddRoundaboutTable(direction);
                break;
            case "연결로일반도로접속부":
                AddConnectorTable(1);
                AddConnectorTable(2);
                break;
        }
    }

    private bool IsChecked(string key) => Read(key) is true;

    private void SelectApproach(string direction)
    {
        if (!approachTables.TryGetValue(direction, out var table)) return;
        if (scalars.TryGetValue($"vd{direction}_접근로활성", out var active) && active.Value is not true)
            active.Value = true;
        if (table.Page.Parent == tableTabs) tableTabs.SelectedTab = table.Page;
    }

    private void AddArrayTable(string title, string rowName, string countKey, string[] keys,
        Func<bool>? available = null, int extra = 0)
    {
        var fields = AnalysisInputOptions.OrderedFields(analysis.GetType(), keys).ToArray();
        var grid = NewGrid();
        AddColumn(grid, rowName);
        foreach (var field in fields)
        {
            var array = (Array?)field.GetValue(analysis);
            var capacity = 30 + extra;
            if (array is null || array.Length < capacity)
            {
                var storage = Array.CreateInstance(field.FieldType.GetElementType()!, capacity);
                array?.CopyTo(storage, 0);
                field.SetValue(analysis, storage);
            }
            AddColumn(grid, AnalysisInputOptions.Label(field.Name), readOnly: false, key: field.Name);
        }
        AddTable(title, grid, available ?? (() => true), () => Count(countKey, 30) + extra, count =>
        {
            while (grid.Rows.Count < count)
            {
                var index = grid.Rows.Count;
                var row = grid.Rows[grid.Rows.Add($"{index + 1} {rowName}")];
                for (var column = 0; column < fields.Length; column++)
                {
                    var field = fields[column];
                    var array = (Array)field.GetValue(analysis)!;
                    SetCell(row, column + 1, new Binding(field.Name, field.FieldType.GetElementType()!, array.GetValue(index),
                        value => array.SetValue(value, index)));
                }
            }
        });
    }

    private void AddListTable<T>(string title, string rowName, string listKey, string codeKey, string[] keys,
        Func<bool>? available = null) where T : class, new()
    {
        var field = analysis.GetType().GetField(listKey)!;
        var rows = ((IEnumerable<T>?)field.GetValue(analysis))?.ToList() ?? [];
        var columns = AnalysisInputOptions.OrderedFields(typeof(T), keys).ToArray();
        var grid = NewGrid();
        AddColumn(grid, rowName);
        var importColumn = listKey == "m신호데이터_lt" ? 1 : -1;
        if (importColumn >= 0)
        {
            grid.Columns.Add(new DataGridViewButtonColumn
            {
                HeaderText = "불러오기", Text = "교차로 파일", UseColumnTextForButtonValue = true,
                MinimumWidth = 92, SortMode = DataGridViewColumnSortMode.NotSortable,
            });
            grid.CellContentClick += (_, args) =>
            {
                if (args.ColumnIndex == importColumn && args.RowIndex >= 0)
                    ImportArterialSignal(grid.Rows[args.RowIndex]);
            };
        }
        foreach (var column in columns)
            AddColumn(grid, AnalysisInputOptions.Label(column.Name), readOnly: false, key: column.Name);

        void Ensure(int count)
        {
            while (rows.Count < count)
            {
                var entry = new T();
                typeof(T).GetField(codeKey)!.SetValue(entry, rows.Count + 1);
                rows.Add(entry);
            }
        }

        AddTable(title, grid, available ?? (() => true), () => Count("v소구간수", 100), count =>
        {
            Ensure(count);
            while (grid.Rows.Count < count)
            {
                var index = grid.Rows.Count;
                var row = grid.Rows[grid.Rows.Add($"{index + 1} {rowName}")];
                for (var column = 0; column < columns.Length; column++)
                    SetCell(row, column + (importColumn >= 0 ? 2 : 1), ForField(rows[index], columns[column]));
            }
        });
        finalize.Add(() =>
        {
            var count = Count("v소구간수", 100);
            Ensure(count);
            field.SetValue(analysis, rows.Take(count).ToList());
        });
    }

    private void ImportArterialSignal(DataGridViewRow row)
    {
        using var file = new OpenFileDialog { Filter = "신호교차로 분석 파일|*.khcm;*.nks", CheckFileExists = true };
        if (file.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var data = AnalysisProjectFile.IsProject(file.FileName)
                ? AnalysisProjectFile.Read(file.FileName).Data : LegacyAnalysisFile.Read(file.FileName);
            if (data is not 신호교차로데이터처리 signal)
                throw new InvalidDataException("신호교차로 분석 파일을 선택하세요.");
            AnalysisRunner.Calculate(signal);
            var approaches = SignalTopology.Directions.Select((direction, index) =>
                (Direction: direction, Index: index, Group: StraightGroup(signal.접근로결과[index])))
                .Where(item => signal.v접근로활성[item.Index] && item.Group != 0).ToArray();
            if (approaches.Length == 0)
                throw new InvalidDataException("직진을 포함하는 차로군이 있는 접근로가 없습니다.");

            using var dialog = new Form
            {
                Text = "간선도로에 사용할 접근로", StartPosition = FormStartPosition.CenterParent,
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false,
            };
            var directions = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 92, AccessibleName = "접근로 방향" };
            directions.Items.AddRange(approaches.Select(item => item.Direction).Cast<object>().ToArray());
            directions.SelectedIndex = 0;
            var use = new RoundedButton { Text = "반영", AutoSize = true, DialogResult = DialogResult.OK };
            var cancel = new RoundedButton { Text = "취소", AutoSize = true, DialogResult = DialogResult.Cancel };
            var bar = new FlowLayoutPanel { AutoSize = true, Padding = new Padding(10), WrapContents = false };
            bar.Controls.AddRange([directions, use, cancel]);
            dialog.Controls.Add(bar);
            dialog.AcceptButton = use;
            dialog.CancelButton = cancel;
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            var chosen = approaches[directions.SelectedIndex];
            var source = signal.접근로[chosen.Index];
            var result = signal.접근로결과[chosen.Index];
            decimal Calculated(string field) =>
                (decimal)typeof(접근로결과데이터).GetField(field + chosen.Group)!.GetValue(result)!;
            void Set(string key, object? value)
            {
                var cell = row.Cells.Cast<DataGridViewCell>().First(cell => (cell.Tag as Binding)?.Key == key);
                cell.Value = value;
            }
            Set("v교차로명", DisplayText.WithoutLegacyBrand(signal.v교차로명));
            Set("vActivite접근로명", chosen.Direction);
            Set("voffset", source.v옵셋);
            Set("v접근로옵셋편의율", result.vTVO);
            foreach (var (target, field) in new[]
            {
                ("v직진차로군녹색시간비", "v차로군녹색시간비"), ("v직진차로군교통량", "v차로군교통량"),
                ("v직진차로군용량", "v차로군용량"), ("v직진차로군포화도", "v차로군포화도"),
                ("v직진차로군균일지체", "v차로군균일지체"), ("v직진차로군증분지체", "v차로군증분지체"),
                ("v직진차로군추가지체", "v차로군추가지체"), ("v직진차로군연동계수", "v차로군연동계수"),
            })
                Set(target, Calculated(field));
        }
        catch (Exception error)
        {
            MessageBox.Show(this, DisplayText.WithoutLegacyBrand(error.Message), "신호교차로 불러오기",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static int StraightGroup(접근로결과데이터 result)
    {
        string?[] groups = [result.v접근로구분1, result.v접근로구분2, result.v접근로구분3];
        return Array.FindIndex(groups, name => name?.Contains("직", StringComparison.Ordinal) == true) + 1;
    }

    private DataGridViewCell Bind(DataGridViewRow row, int column, string key)
    {
        var field = analysis.GetType().GetField(key) ?? throw new InvalidOperationException(key);
        var cell = SetCell(row, column, ForField(analysis, field));
        sketchValues.Add(key, cell);
        return cell;
    }

    private void AddUnsignalizedTable(string direction)
    {
        var grid = NewGrid();
        AddColumn(grid, "항목");
        foreach (var turn in new[] { "좌회전", "직진", "우회전" }) AddColumn(grid, turn, readOnly: false);
        string[] moves = ["LT", "TH", "RT"];
        foreach (var (label, key) in new[]
        {
            ("소형 교통량 (대/시)", "소형교통량"), ("대형 교통량 (대/시)", "대형교통량"),
            ("이동류 전용차로 수", "이동류전용차로수"), ("이동류 전체차로 수", "이동류전체차로수"),
        })
        {
            var row = grid.Rows[grid.Rows.Add(label)];
            for (var i = 0; i < moves.Length; i++) Bind(row, i + 1, $"v{direction}_{moves[i]}_{key}");
            if (key.Contains("차로수", StringComparison.Ordinal))
                row.Tag = row.Cells[1].Tag;
        }
        var lanes = grid.Rows[grid.Rows.Add("접근로 전체차로 수")];
        lanes.Tag = Bind(lanes, 1, $"v{direction}_접근로전체차로수").Tag;
        lanes.Cells[2].ReadOnly = lanes.Cells[3].ReadOnly = true;

        var total = grid.Rows[grid.Rows.Add("총교통량 (대/시)")];
        var share = grid.Rows[grid.Rows.Add("중차량 구성비 (%)")];
        total.ReadOnly = share.ReadOnly = true;
        void UpdateTotals()
        {
            decimal Sum(int index) => grid.Rows[index].Cells.Cast<DataGridViewCell>().Skip(1)
                .Sum(cell => decimal.TryParse(Convert.ToString(cell.Value, CultureInfo.CurrentCulture), out var value) ? value : 0m);
            var heavy = Sum(1);
            var combined = Sum(0) + heavy;
            total.Cells[1].Value = combined;
            share.Cells[1].Value = combined > 0 ? (heavy / combined * 100).ToString("0.##") : "0";
        }
        UpdateTotals();
        grid.CellValueChanged += (_, args) =>
        {
            if (args.RowIndex is 0 or 1) UpdateTotals();
        };
        approachTables.Add(direction, AddTable(direction, grid, () => IsChecked($"vd{direction}_접근로활성"),
            () => grid.Rows.Count, _ => { }));
    }

    private void AddRoundaboutTable(string direction)
    {
        var grid = NewScalarGrid();
        DataGridViewCell Row(string label, string key)
        {
            var row = grid.Rows[grid.Rows.Add(label)];
            var cell = Bind(row, 1, key);
            row.Tag = cell.Tag;
            return cell;
        }
        Row("진입차로 수", $"v{direction}_진입차로수");
        Row("횡단보행량 (인/시)", $"v{direction}_횡단보행량");
        Row("우회전 전용차로", $"v{direction}_우회전전용차로");
        var uTurnRow = grid.Rows[grid.Rows.Add("유턴 교통량 입력")];
        var uTurn = Row("유턴 교통량 (대/시)", $"v{direction}_{direction}");
        var enableUTurn = new DataGridViewCheckBoxCell { Value = uTurn.Value is int volume && volume > 0 };
        uTurnRow.Cells[1] = enableUTurn;
        uTurn.ReadOnly = enableUTurn.Value is not true;
        var movements = new List<(string Direction, DataGridViewCell Cell)> { (direction, uTurn) };
        var source = Array.IndexOf(SignalTopology.Directions, direction);
        foreach (var offset in Enumerable.Range(1, 7))
        {
            var destination = SignalTopology.Directions[(source + offset) % 8];
            movements.Add((destination, Row($"{destination} 진출 (대/시)", $"v{direction}_{destination}")));
        }
        var total = grid.Rows[grid.Rows.Add("총 진입교통량 (대/시)")];
        total.ReadOnly = true;
        void UpdateTotal() => total.Cells[1].Value = movements
            .Where(move => IsChecked($"vd{move.Direction}_접근로활성"))
            .Sum(move => int.TryParse(Convert.ToString(move.Cell.Value), out var value) ? value : 0);
        grid.CellValueChanged += (_, args) =>
        {
            if (args.RowIndex == uTurnRow.Index)
            {
                uTurn.ReadOnly = enableUTurn.Value is not true;
                if (uTurn.ReadOnly) uTurn.Value = 0;
            }
            if (args.RowIndex >= uTurn.RowIndex && args.RowIndex < total.Index) UpdateTotal();
        };
        var table = AddTable(direction, grid, () => IsChecked($"vd{direction}_접근로활성"), () => grid.Rows.Count, _ => UpdateTotal());
        approachTables.Add(direction, table);
        finalize.Add(() =>
        {
            if (!IsChecked($"vd{direction}_접근로활성")) return;
            analysis.GetType().GetField($"v{direction}_교통량")!.SetValue(analysis, Convert.ToInt32(total.Cells[1].Value));
        });
    }

    private void AddConnectorTable(int junction)
    {
        var grid = NewGrid();
        AddColumn(grid, "접근로");
        AddColumn(grid, "이동류");
        AddColumn(grid, "교통량 (대/시)", readOnly: false);
        AddColumn(grid, "평균 제어지체 (초/대)", readOnly: false);
        var inputs = Fields(analysis.GetType()).Where(field => field.Name.StartsWith($"v교차로{junction}_", StringComparison.Ordinal) &&
            field.Name.EndsWith("_교통량", StringComparison.Ordinal)).ToArray();
        foreach (var direction in new[] { "EB", "WB", "NB", "SB" })
        foreach (var turn in new[] { "LT", "TH", "RT", "UT" })
        foreach (var field in inputs.Where(field => field.Name.Contains($"_{direction}_", StringComparison.Ordinal) &&
                     field.Name.EndsWith($"_{turn}_교통량", StringComparison.Ordinal)))
        {
            var move = field.Name.Split('_');
            var suffix = move.Length == 5 ? move[2] + "_" : "";
            var row = grid.Rows[grid.Rows.Add(direction, suffix + turn)];
            Bind(row, 2, field.Name);
            Bind(row, 3, field.Name.Replace("_교통량", "_평균제어지체", StringComparison.Ordinal));
        }
        AddTable($"교차로 {junction}", grid, () => true, () => grid.Rows.Count, _ => { });
    }
}
