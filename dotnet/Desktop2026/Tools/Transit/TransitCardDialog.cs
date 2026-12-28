using System.Globalization;
using System.Net;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Reads the people on the buses of one route from the transit card data and hands the chosen stops to the table.
internal sealed class TransitCardDialog : ThemedDialog
{
    // The data of a day is published about two weeks later.
    private const int PublishDays = 14;
    private const string PeakHour = "가장 붐비는 시간";

    // Replaced by a check that has no connection.
    internal static Func<string, TransitCardService> Connect { get; set; } = key =>
        new TransitCardService(key, new HttpClientHandler { DefaultProxyCredentials = CredentialCache.DefaultCredentials });

    private static (DateOnly Date, string Province, TransitCardRoute[] Routes)? known;

    private readonly SurveyDateEditor date = new();
    private readonly ComboBox province = Choice("시·도"), region = Choice("시·군·구"), route = Choice("노선"), hour = Choice("시간대"), bus = Choice("버스유형");
    private readonly TextBox number = new() { MaxLength = 30, AccessibleName = "노선번호" }, headway = new() { MaxLength = 6, AccessibleName = "배차간격" };
    private readonly RoundedButton find = DialogButton("노선 찾기", DialogResult.None), keyButton = DialogButton("인증키", DialogResult.None);
    private readonly RoundedButton add = DialogButton("표에 넣기", DialogResult.None, main: true), cancel = DialogButton("취소", DialogResult.Cancel);
    private readonly BufferedInputGrid stops = new()
    {
        Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false,
        MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AccessibleName = "정류장",
    };
    private readonly Label message = new() { AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
    private TransitCardStop[] loaded = [];
    private string missing = "";
    private CancellationTokenSource? work;
    private bool filling;

    internal (string Key, string Text)[][] Rows { get; private set; } = [];
    internal bool WithoutPassengers { get; private set; }

    internal TransitCardDialog() : base("교통카드 자료 가져오기")
    {
        ShowClose = true;
        Body.AutoSize = false;
        Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Body.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        Body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        date.SetDate(Recent(DateOnly.FromDateTime(DateTime.Today)));
        bus.Items.AddRange(["입석", "순환", "좌석"]);
        bus.SelectedIndex = 0;
        var search = new ReferenceField("노선번호", number, 0);
        find.Margin = new Padding(8, 4, 0, 4);
        search.AddRestoreButton(find);
        Body.Controls.Add(Line(("조사일", date, 1), ("시·도", province, 1.3f), ("시·군·구", region, 1)), 0, 0);
        var second = Line(("노선번호", null, 1.2f), ("노선", route, 2.1f));
        second.Controls.Add(search, 0, 0);
        var third = Line(("시간대", hour, 1.3f), ("버스유형", bus, 1), ("배차간격 (분)", headway, 1));
        var choices = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, Margin = Padding.Empty };
        choices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        choices.Controls.Add(second, 0, 0);
        choices.Controls.Add(third, 0, 1);
        Body.Controls.Add(choices, 0, 1);
        Body.Controls.Add(message, 0, 2);
        Body.Controls.Add(stops, 0, 3);

        stops.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "선택", FillWeight = 42 });
        foreach (var (title, weight) in new[] { ("순번", 42), ("정류장", 190), ("시간대", 58), ("재차인원", 66), ("승차", 50), ("하차", 50) })
            stops.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, FillWeight = weight, ReadOnly = true });
        foreach (DataGridViewColumn column in stops.Columns) column.SortMode = DataGridViewColumnSortMode.NotSortable;

        Buttons.Controls.AddRange([add, cancel]);
        LeftButtons.Controls.Add(keyButton);
        CancelButton = cancel;
        add.Click += (_, _) => Accept();
        find.Click += async (_, _) => await FindRoutes();
        keyButton.Click += (_, _) => AskKey();
        number.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await FindRoutes();
        };
        date.TextChanged += (_, _) => { FillProvinces(); ClearRoutes(); };
        province.SelectedIndexChanged += (_, _) => { if (!filling) { FillRegions(); ClearRoutes(); } };
        region.SelectedIndexChanged += async (_, _) => { if (!filling) await LoadStops(); };
        route.SelectedIndexChanged += async (_, _) => { if (!filling) await LoadStops(); };
        hour.SelectedIndexChanged += (_, _) => { if (!filling) ShowStops(); };
        headway.TextChanged += (_, _) => { if (loaded.Length > 0) ShowStops(); };
        stops.CellContentClick += (_, e) => { if (e.ColumnIndex == 0) stops.CommitEdit(DataGridViewDataErrorContexts.Commit); };
        stops.CellClick += (_, e) =>
        {
            // The whole row is the check box.
            if (e.RowIndex >= 0 && e.ColumnIndex > 0) stops[0, e.RowIndex].Value = stops[0, e.RowIndex].Value is not true;
        };
        stops.CellValueChanged += (_, e) => { if (e.ColumnIndex == 0 && !filling) ShowCount(); };
        FormClosed += (_, _) => work?.Cancel();
        FillProvinces();
        ShowStops();
        ActiveControl = number;
    }

    private static ComboBox Choice(string name) => new() { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = name };

    private static TableLayoutPanel Line(params (string Label, Control? Editor, float Share)[] fields)
    {
        var line = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = fields.Length, RowCount = 1, Margin = Padding.Empty };
        for (var i = 0; i < fields.Length; i++)
        {
            line.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, fields[i].Share));
            if (fields[i].Editor is { } editor) line.Controls.Add(new ReferenceField(fields[i].Label, editor, i), i, 0);
        }
        return line;
    }

    // The last weekday that is likely to be published.
    internal static DateOnly Recent(DateOnly today)
    {
        var day = today.AddDays(-PublishDays);
        while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) day = day.AddDays(-1);
        return day;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Body.RowStyles[2].Height = DesktopTheme.Px(this, 32);
        var screen = Screen.FromControl(Owner ?? this).WorkingArea.Size;
        var margin = DesktopTheme.Px(this, 32);
        ClientSize = new Size(Math.Min(DesktopTheme.Px(this, 760), screen.Width - margin), Math.Min(DesktopTheme.Px(this, 680), screen.Height - margin));
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (TransitCardKey.Read().Length > 0) return;
        await Task.Yield();
        if (!IsDisposed) AskKey();
    }

    private void AskKey()
    {
        using var dialog = new TransitCardKeyDialog();
        dialog.ShowDialog(this);
        ShowCount();
    }

    private void FillProvinces()
    {
        if (!date.TryGetDate(out var day)) return;
        var chosen = (province.SelectedItem as Item<TransitCardProvince>)?.Value.Name ?? AppSettings.Get("transit.cardProvince");
        filling = true;
        province.Items.Clear();
        province.Items.AddRange(TransitCardRegions.For(day).Select(item => new Item<TransitCardProvince>(item.Name, item)).ToArray<object>());
        province.SelectedIndex = Math.Max(0, province.FindStringExact(chosen ?? ""));
        filling = false;
        FillRegions();
    }

    private void FillRegions()
    {
        var chosen = (region.SelectedItem as Item<TransitCardRegion>)?.Value.Name ?? AppSettings.Get("transit.cardRegion");
        filling = true;
        region.Items.Clear();
        region.Items.AddRange(Province.Regions.OrderBy(item => item.Name, StringComparer.Ordinal).Select(item => new Item<TransitCardRegion>(item.Name, item)).ToArray<object>());
        region.SelectedIndex = Math.Max(0, region.FindStringExact(chosen ?? ""));
        filling = false;
    }

    private TransitCardProvince Province => ((Item<TransitCardProvince>)province.SelectedItem!).Value;

    private void ClearRoutes()
    {
        work?.Cancel();
        filling = true;
        route.Items.Clear();
        filling = false;
        loaded = [];
        ShowStops();
    }

    private async Task FindRoutes()
    {
        if (!date.TryGetDate(out var day)) { Say("조사일을 YYYY-MM-DD로 넣으세요.", true); return; }
        if (number.Text.Trim().Length == 0) { Say("노선번호를 넣으세요.", true); number.Focus(); return; }
        ClearRoutes();
        var place = Province;
        await Run("노선을 찾는 중입니다.", async (service, token) =>
        {
            var routes = known is { } saved && saved.Date == day && saved.Province == place.Code ? saved.Routes : await service.Routes(day, place, token);
            token.ThrowIfCancellationRequested();
            if (routes.Length == 0) { Say("이 날짜의 자료가 없습니다. 다른 날짜로 찾아보세요.", true); return; }
            known = (day, place.Code, routes);
            var found = TransitCardService.Find(routes, number.Text);
            if (found.Length == 0) { Say($"{place.Name}에서 '{number.Text.Trim()}' 노선을 찾지 못했습니다.", true); return; }
            filling = true;
            route.Items.AddRange(found.Take(200).Select(item => new Item<TransitCardRoute>(item.ToString(), item)).ToArray<object>());
            if (found.Length == 1) route.SelectedIndex = 0;
            filling = false;
            Say($"노선 {found.Length}개를 찾았습니다. 노선을 고르세요.");
        });
        if (IsDisposed) return;
        if (route.Items.Count == 1) await LoadStops();
        else if (route.Items.Count > 1) route.Focus();
    }

    private async Task LoadStops()
    {
        loaded = [];
        ShowStops();
        if (route.SelectedItem is not Item<TransitCardRoute> line || region.SelectedItem is not Item<TransitCardRegion> area || !date.TryGetDate(out var day)) return;
        var place = Province;
        await Run("재차인원을 받는 중입니다.", async (service, token) =>
        {
            var (found, reason) = await service.Stops(day, place, area.Value, line.Value, null, token);
            token.ThrowIfCancellationRequested();
            if (found.Length == 0) { Say($"{area.Value.Name}에는 이 노선의 자료가 없습니다. 시·군·구나 날짜를 바꿔 보세요.", true); return; }
            (loaded, missing) = (found, reason);
            AppSettings.Set("transit.cardProvince", place.Name);
            AppSettings.Set("transit.cardRegion", area.Value.Name);
            filling = true;
            hour.Items.Clear();
            hour.Items.Add(new Item<int?>(PeakHour, null));
            foreach (var value in found.SelectMany(stop => stop.Hours).Select(item => item.Hour).Distinct().OrderBy(item => (item + 20) % 24))
                hour.Items.Add(new Item<int?>($"{value:00}~{value + 1:00}시", value));
            hour.SelectedIndex = 0;
            filling = false;
            ShowStops();
        });
    }

    private async Task Run(string doing, Func<TransitCardService, CancellationToken, Task> action)
    {
        var key = TransitCardKey.Read();
        if (key.Length == 0) { Say("인증키를 먼저 넣으세요.", true); return; }
        work?.Cancel();
        var source = work = new CancellationTokenSource();
        find.Enabled = false;
        Say(doing);
        try
        {
            using var service = Connect(key);
            await action(service, source.Token);
        }
        catch (OperationCanceledException) { }
        catch (TransitCardException error) { if (work == source && !IsDisposed) Say(error.Message, true); }
        finally
        {
            if (work == source) { work = null; if (!IsDisposed) find.Enabled = true; }
            source.Dispose();
        }
    }

    private decimal? Headway => decimal.TryParse(headway.Text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) &&
        value is >= .1m and <= 1440 ? value : null;
    private int? Hour => (hour.SelectedItem as Item<int?>)?.Value;

    private void ShowStops()
    {
        var kept = stops.Rows.Cast<DataGridViewRow>().Where(row => row.Cells[0].Value is true).Select(row => row.Tag).ToHashSet();
        var top = stops.FirstDisplayedScrollingRowIndex;
        filling = true;
        stops.Rows.Clear();
        foreach (var stop in loaded)
        {
            if (stop.At(Hour) is not { } at) continue;
            var people = TransitCardService.PerBus(at, Headway);
            var known = at.Boarding is not null && Headway is not null;
            string Shown(decimal value) => value.ToString("0.0", CultureInfo.InvariantCulture);
            var index = stops.Rows.Add(kept.Contains(stop), stop.Order.ToString(CultureInfo.InvariantCulture), stop.Name, $"{at.Hour:00}시",
                Shown(Math.Round(at.Onboard, 1, MidpointRounding.AwayFromZero)), known ? Shown(people.Boarding) : "–", known ? Shown(people.Alighting) : "–");
            stops.Rows[index].Tag = stop;
        }
        // 편람 15장: the section with the largest load is surveyed.
        if (stops.Rows.Count > 0 && !stops.Rows.Cast<DataGridViewRow>().Any(row => row.Cells[0].Value is true))
        {
            var busiest = stops.Rows.Cast<DataGridViewRow>().MaxBy(row => ((TransitCardStop)row.Tag!).At(Hour)!.Onboard)!;
            busiest.Cells[0].Value = true;
            stops.CurrentCell = busiest.Cells[0];
            top = Math.Max(0, busiest.Index - 3);
        }
        if (top >= 0 && top < stops.Rows.Count) stops.FirstDisplayedScrollingRowIndex = top;
        filling = false;
        ShowCount();
    }

    private void ShowCount()
    {
        var count = stops.Rows.Cast<DataGridViewRow>().Count(row => row.Cells[0].Value is true);
        add.Enabled = count > 0;
        if (loaded.Length == 0) { Say(TransitCardKey.Read().Length == 0 ? "왼쪽 아래에서 인증키를 먼저 넣으세요." : "노선번호를 넣고 찾으세요."); return; }
        Say($"정류장 {stops.Rows.Count}곳 중 {count}곳 선택. " +
            (missing.Length > 0 ? "승차·하차는 0으로 넣습니다. " + missing : Headway is null ? "배차간격을 넣으면 버스 1대당 승차·하차도 들어갑니다." : "승차·하차는 배차간격으로 나눈 1대당 값입니다."));
    }

    private void Say(string text, bool problem = false)
    {
        message.Text = text;
        message.AccessibleDescription = text;
        message.ForeColor = !DesktopTheme.CustomColors ? SystemColors.WindowText : problem ? Color.Firebrick : DesktopTheme.Muted;
    }

    private void Accept()
    {
        if (headway.Text.Trim().Length > 0 && Headway is null) { Say("배차간격은 0.1~1,440분으로 넣으세요.", true); headway.Focus(); return; }
        if (route.SelectedItem is not Item<TransitCardRoute> line || region.SelectedItem is not Item<TransitCardRegion> area) return;
        string Number(decimal value) => value.ToString(CultureInfo.InvariantCulture);
        WithoutPassengers = Headway is null || missing.Length > 0;
        Rows = stops.Rows.Cast<DataGridViewRow>().Where(row => row.Cells[0].Value is true).Select(row =>
        {
            var stop = (TransitCardStop)row.Tag!;
            var at = stop.At(Hour)!;
            var people = TransitCardService.PerBus(at, Headway);
            return new[]
            {
                ("stop", $"{stop.Name} ({at.Hour:00}시)"), ("route", line.Value.Number), ("bus", bus.Text),
                ("onboard", Number(people.Onboard)), ("boarding", Number(people.Boarding)), ("alighting", Number(people.Alighting)),
                ("headway", Headway is { } minutes ? Number(minutes) : ""), ("city", Headway is null ? "" : Province.CitySize(area.Value)),
            };
        }).ToArray();
        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed record Item<T>(string Text, T Value)
    {
        public override string ToString() => Text;
    }
}
