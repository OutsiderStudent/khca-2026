using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Khcm.Edition2026;

public sealed class TransitCardException(string message) : Exception(message);

public sealed record TransitCardRoute(string Id, string Number, string From, string To)
{
    public override string ToString() => From.Length + To.Length == 0 ? Number : $"{Number}   {From} → {To}";
}

// The average number of people on a bus as it leaves a stop, and the hour's boardings and alightings of all buses.
public sealed record TransitCardHour(int Hour, decimal Onboard, decimal? Boarding = null, decimal? Alighting = null);
public sealed record TransitCardStop(int Order, string Name, TransitCardHour[] Hours)
{
    public TransitCardHour? Peak => Hours.MaxBy(hour => hour.Onboard);
    public TransitCardHour? At(int? hour) => hour is null ? Peak : Hours.FirstOrDefault(item => item.Hour == hour);
}

// 국토교통부 교통카드 자료 of the public data portal (data.go.kr): 15142030 버스노선, 15142063 노선별 차내 재차인원,
// 15142057 노선별 경유 정류장별 이용량. The user's own service key is needed. No message carries the key or the address.
public sealed class TransitCardService(string key, HttpMessageHandler handler) : IDisposable
{
    private const string Root = "https://apis.data.go.kr/1613000/";
    private const int PageSize = 1000, PageLimit = 100;
    // The portal is slow to answer, so a few questions are asked at the same time.
    private readonly SemaphoreSlim line = new(4);
    private readonly HttpClient http = new(handler) { Timeout = TimeSpan.FromSeconds(40) };
    // The portal shows the key both as it is and encoded for an address.
    private readonly string key = Uri.EscapeDataString(key.Contains('%') ? Uri.UnescapeDataString(key.Trim()) : key.Trim());

    public void Dispose()
    {
        http.Dispose();
        line.Dispose();
    }

    public async Task<TransitCardRoute[]> Routes(DateOnly date, TransitCardProvince province, CancellationToken token)
    {
        var rows = await Read("BusRoute/getBusRoute", "버스노선", $"opr_ymd={date:yyyyMMdd}&ctpv_cd={province.Code}", null, token);
        if (rows.Count > 0 && rows.All(row => Text(row, "rte_id").Length == 0)) throw Unknown(rows[0]);
        return rows.Select(row => new TransitCardRoute(Text(row, "rte_id"),
                Text(row, "rte_no") is { Length: > 0 } number ? number : Text(row, "rte_nm"), Text(row, "dptre_sttn_nm"), Text(row, "arvl_sttn_nm")))
            .Where(route => route.Id.Length > 0).DistinctBy(route => route.Id).ToArray();
    }

    // The routes whose number holds the typed text. The number itself comes first.
    public static TransitCardRoute[] Find(IEnumerable<TransitCardRoute> routes, string text) => routes
        .Where(route => route.Number.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase))
        .OrderBy(route => route.Number.Trim() != text.Trim()).ThenBy(route => route.Number.Length)
        .ThenBy(route => route.Number, StringComparer.Ordinal).ThenBy(route => route.From, StringComparer.Ordinal).ToArray();

    // The missing part names the reason when only the boardings and alightings could not be read.
    public async Task<(TransitCardStop[] Stops, string Missing)> Stops(DateOnly date, TransitCardProvince province, TransitCardRegion region, TransitCardRoute route,
        Action<int>? progress, CancellationToken token)
    {
        async Task<List<JsonElement>> All(string path, string title)
        {
            var parts = await Together(region.Codes.Select(code => Read(path, title,
                $"opr_ymd={date:yyyyMMdd}&ctpv_cd={province.Code}&sgg_cd={code}&rte_id={Uri.EscapeDataString(route.Id)}", progress, token)));
            return parts.SelectMany(part => part).ToList();
        }

        var onboard = new Dictionary<(int Order, string Name), Dictionary<int, decimal>>();
        var ridingTask = All("NumberofOnBoardPassengersbyRoute/getNumberofOnBoardPassengersbyRoute", "노선별 차내 재차인원");
        var movingTask = All("RoutebyStopTripVolume/getDailyRoutebyStopTripVolume", "노선별 경유 정류장별 이용량");
        List<JsonElement> riding;
        try { riding = await ridingTask; }
        catch
        {
            // The other question ends before its connection is closed. Its own error does not matter any more.
            try { await movingTask; } catch (Exception error) when (error is TransitCardException or OperationCanceledException) { }
            throw;
        }
        if (riding.Count > 0 && riding.All(row => Hour(row) is null || Part(row, "avg_scdtm_nope") is null)) throw Unknown(riding[0]);
        foreach (var row in riding)
        {
            // A service that ignores the route would mix the stops of others.
            if (Other(row, route) || Hour(row) is not { } hour || Value(row, "avg_scdtm_nope") is not { } value) continue;
            var stop = Stop(row);
            if (!onboard.TryGetValue(stop, out var hours)) onboard[stop] = hours = [];
            hours[hour] = value;
        }
        var moved = new Dictionary<(int Order, string Name, int Hour), (decimal On, decimal Off)>();
        var missing = "";
        try
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            // One row for each kind of passenger.
            foreach (var row in await movingTask)
            {
                if (Other(row, route) || Hour(row) is not { } hour || !seen.Add(row.GetRawText())) continue;
                var (order, name) = Stop(row);
                var sum = moved.GetValueOrDefault((order, name, hour));
                moved[(order, name, hour)] = (sum.On + (Value(row, "ride_nope") ?? 0), sum.Off + (Value(row, "goff_nope") ?? 0));
            }
            if (onboard.Count > 0 && moved.Count == 0) missing = "승차·하차 자료가 없습니다.";
        }
        catch (TransitCardException error)
        {
            missing = error.Message;
            moved.Clear();
        }
        return (onboard.OrderBy(item => item.Key.Order).Select(item => new TransitCardStop(item.Key.Order, item.Key.Name,
            item.Value.OrderBy(hour => (hour.Key + 20) % 24).Select(hour =>
            {
                // No row in an answer that has rows means that nobody got on or off.
                (decimal On, decimal Off)? sum = moved.Count > 0 ? moved.GetValueOrDefault((item.Key.Order, item.Key.Name, hour.Key)) : null;
                return new TransitCardHour(hour.Key, hour.Value, sum?.On, sum?.Off);
            }).ToArray())).ToArray(), missing);
    }

    // The people of one bus for the table. The table adds the boardings to those on the bus before the stop, so that number is
    // found backwards and the result is the average of the card data.
    public static (decimal Onboard, decimal Boarding, decimal Alighting) PerBus(TransitCardHour hour, decimal? headway)
    {
        var after = Math.Round(hour.Onboard, 1, MidpointRounding.AwayFromZero);
        if (headway is not > 0 || hour.Boarding is not { } on || hour.Alighting is not { } off) return (after, 0, 0);
        var buses = Math.Max(1, 60 / headway.Value);
        decimal boarding = Math.Round(on / buses, 1, MidpointRounding.AwayFromZero), alighting = Math.Round(off / buses, 1, MidpointRounding.AwayFromZero);
        boarding = Math.Min(boarding, after + alighting);
        return (after + alighting - boarding, boarding, alighting);
    }

    private async Task<List<JsonElement>> Read(string path, string title, string query, Action<int>? progress, CancellationToken token)
    {
        var got = 0;
        var (first, total) = await Page(1);
        if (first.Length == 0 || first.Length >= total) return [.. first];
        // The service can give fewer rows to a page than were asked for.
        var pages = (total + first.Length - 1) / first.Length;
        if (pages > PageLimit) throw new TransitCardException("자료가 너무 많아 모두 받지 못했습니다. 노선과 지역을 확인하세요.");
        var rest = await Together(Enumerable.Range(2, pages - 1).Select(async page => (await Page(page)).Items));
        return [.. first, .. rest.SelectMany(items => items)];

        async Task<(JsonElement[] Items, int Total)> Page(int page)
        {
            await line.WaitAsync(token);
            string text;
            try
            {
                token.ThrowIfCancellationRequested();
                using var response = await http.GetAsync($"{Root}{path}?serviceKey={key}&pageNo={page}&numOfRows={PageSize}&dataType=JSON&{query}", token);
                text = await response.Content.ReadAsStringAsync(token);
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) throw Refused(title);
                if (response.StatusCode == HttpStatusCode.TooManyRequests) throw Limit();
                if (!response.IsSuccessStatusCode) throw Failure(text, title) ?? new TransitCardException($"공공데이터포털이 응답하지 않습니다({(int)response.StatusCode}). 잠시 뒤 다시 하세요.");
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { throw new TransitCardException("응답이 늦어 중단했습니다. 잠시 뒤 다시 하세요."); }
            catch (HttpRequestException) { throw new TransitCardException("공공데이터포털에 연결하지 못했습니다. 인터넷 연결을 확인하세요."); }
            finally { line.Release(); }
            if (Failure(text, title) is { } failure) throw failure;
            var answer = Items(text);
            progress?.Invoke(Interlocked.Add(ref got, answer.Items.Length));
            return answer;
        }
    }

    // Every question is over before an error goes on, so none is left on a closed connection.
    private static async Task<T[]> Together<T>(IEnumerable<Task<T>> questions)
    {
        var all = questions.ToArray();
        try { return await Task.WhenAll(all); }
        catch { await Task.WhenAll(all.Select(task => task.ContinueWith(_ => { }, TaskScheduler.Default))); throw; }
    }

    private static TransitCardException Refused(string title) =>
        new($"인증키가 맞지 않거나 '{title}' 활용신청이 되어 있지 않습니다. 방금 신청했다면 잠시 뒤 다시 하세요.");
    private static TransitCardException Limit() => new("오늘 조회할 수 있는 횟수를 넘었습니다. 내일 다시 하세요.");

    // The portal reports its own errors in XML or plain text, whatever format was asked for.
    private static TransitCardException? Failure(string text, string title)
    {
        var code = Regex.Match(text, @"<(?:returnReasonCode|resultCode)>\s*(\w+)\s*<|""(?:returnReasonCode|resultCode)""\s*:\s*""?(\w+)");
        var value = code.Groups[1].Success ? code.Groups[1].Value : code.Groups[2].Value;
        if (value.TrimStart('0') is "" && code.Success) return null;
        return value.TrimStart('0') switch
        {
            "3" => null, // No data.
            "200" => null, // These services answer with the number of a successful web request.
            "20" or "30" or "31" or "32" => Refused(title),
            "22" => Limit(),
            "" when text.TrimStart().StartsWith('{') => null,
            "" => new TransitCardException("공공데이터포털의 응답을 읽지 못했습니다. 잠시 뒤 다시 하세요."),
            _ => new TransitCardException($"공공데이터포털에서 오류를 보냈습니다(코드 {value}). 잠시 뒤 다시 하세요."),
        };
    }

    private static (JsonElement[] Items, int Total) Items(string text)
    {
        if (!text.TrimStart().StartsWith('{')) return ([], 0);
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (Part(root, "response") is { } inner) root = inner;
            if (Part(root, "body") is not { } body)
            {
                // An answer without data has only its header.
                var header = Part(root, "header") ?? root;
                if (Text(header, "resultCode").TrimStart('0') != "200") return ([], 0);
                throw Unknown(root);
            }
            var items = Part(body, "items") ?? default;
            if (items.ValueKind == JsonValueKind.Object) items = Part(items, "item") ?? default;
            JsonElement[] rows = items.ValueKind switch
            {
                JsonValueKind.Array => items.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object).Select(item => item.Clone()).ToArray(),
                JsonValueKind.Object => [items.Clone()],
                _ => [],
            };
            return (rows, (int)(Value(body, "totalCount") ?? rows.Length));
        }
        catch (JsonException) { throw new TransitCardException("공공데이터포털의 응답을 읽지 못했습니다. 잠시 뒤 다시 하세요."); }
    }

    // The names of the parts, without their values, tell how the answer differs from the published form.
    private static TransitCardException Unknown(JsonElement part) =>
        new($"공공데이터포털의 응답 형식이 예상과 다릅니다(항목: {string.Join(", ", part.EnumerateObject().Take(12).Select(item => item.Name))}). 이 문구를 제작자에게 알려 주세요.");

    private static JsonElement? Part(JsonElement owner, string name)
    {
        if (owner.ValueKind != JsonValueKind.Object) return null;
        if (owner.TryGetProperty(name, out var value)) return value;
        foreach (var item in owner.EnumerateObject())
            if (item.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return item.Value;
        return null;
    }
    private static string Text(JsonElement row, string name) => Part(row, name) switch
    {
        { ValueKind: JsonValueKind.String } value => value.GetString()!.Trim(),
        { ValueKind: JsonValueKind.Number } value => value.GetRawText(),
        _ => "",
    };
    private static decimal? Value(JsonElement row, string name) =>
        decimal.TryParse(Text(row, name), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value >= 0 ? value : null;
    private static bool Other(JsonElement row, TransitCardRoute route) => Text(row, "rte_id") is { Length: > 0 } id && id != route.Id;
    private static (int, string) Stop(JsonElement row) => ((int)(Value(row, "sttn_seq") ?? 0), Text(row, "sttn_nm"));
    // "07", "7시" and "07~08" are the hour from 7.
    private static int? Hour(JsonElement row) =>
        Regex.Match(Text(row, "tzon"), @"^\d{1,2}") is { Success: true } hour && int.Parse(hour.Value, CultureInfo.InvariantCulture) is <= 28 and var value ? value % 24 : null;
}
