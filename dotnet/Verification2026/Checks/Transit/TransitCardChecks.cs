using System.Net;
using System.Text;
using Khcm.Edition2026;

// The transit card service answers from made-up text in the form of its published specification. No connection is made.
internal static partial class VerificationRunner
{
    private static void RunTransitCardChecks()
    {
        var day = new DateOnly(2026, 12, 15);
        var province = TransitCardRegions.For(day).Single(item => item.Name == "경상남도");
        var region = province.Regions.Single(item => item.Name == "창원시");
        Check(region.Codes.Length == 6 && province.CitySize(region) == "중소도시", "창원시의 구 코드와 도시 규모");
        Check(TransitCardRegions.For(new(2026, 6, 30)).Any(item => item.Name == "광주광역시") &&
            TransitCardRegions.For(new(2026, 7, 1)).All(item => item.Name != "광주광역시"), "2026년 7월 행정구역 변경");

        var asked = new List<Uri>();
        TransitCardService Service(Func<Uri, (HttpStatusCode, string)> answer, string key = "a+b/c==") => new(key, new CardAnswer(uri =>
        {
            asked.Add(uri);
            return answer(uri);
        }));
        T Wait<T>(Task<T> task) => task.GetAwaiter().GetResult();
        string Page(string items, int total) => """{"response":{"header":{"resultCode":"00","resultMsg":"NORMAL SERVICE."},"body":{"items":ITEMS,"totalCount":"TOTAL","pageNo":"1","numOfRows":"1000"}}}"""
            .Replace("ITEMS", items).Replace("TOTAL", total.ToString());
        string Row(string stop, int order, string hour, string value) =>
            "{\"rte_id\":\"R1\",\"sttn_seq\":" + order + ",\"sttn_nm\":\"" + stop + "\",\"tzon\":\"" + hour + "\"," + value + "}";

        using (var service = Service(uri => (HttpStatusCode.OK, uri.Query.Contains("pageNo=1&")
            ? Page("""{"item":[{"rte_id":"R2","rte_no":"1100","dptre_sttn_nm":"가","arvl_sttn_nm":"나"},{"rte_id":"R1","rte_no":100,"dptre_sttn_nm":"다","arvl_sttn_nm":"라"}]}""", 3)
            : Page("""{"item":{"rte_id":"R3","rte_no":"200"}}""", 3))))
        {
            var routes = Wait(service.Routes(day, province, default));
            Check(routes.Length == 3 && asked.Count == 2, "여러 쪽과 한 건짜리 응답");
            Check(string.Join(",", TransitCardService.Find(routes, "100").Select(route => route.Id)) == "R1,R2", "노선번호가 같은 노선이 먼저");
            Check(asked[0].OriginalString.Contains("serviceKey=a%2Bb%2Fc%3D%3D&"), "인증키 인코딩");
        }
        asked.Clear();
        var line = new TransitCardRoute("R1", "100", "다", "라");
        (HttpStatusCode, string) Day(Uri uri)
        {
            if (!uri.Query.Contains("sgg_cd=48121&")) return (HttpStatusCode.OK, Page("\"\"", 0));
            return (HttpStatusCode.OK, uri.AbsolutePath.Contains("OnBoard")
                ? Page($$"""{"item":[{{Row("나시장", 2, "08", "\"avg_scdtm_nope\":21.04")}},{{Row("가시청", 1, "07", "\"avg_scdtm_nope\":\"8\"")}},{{Row("가시청", 1, "8", "\"avg_scdtm_nope\":12.5")}},{"rte_id":"R9","sttn_seq":1,"sttn_nm":"다른 노선","tzon":"08","avg_scdtm_nope":99}]}""", 4)
                : Page($$"""{"item":[{{Row("나시장", 2, "08", "\"users_type_nm\":\"일반\",\"ride_nope\":50,\"goff_nope\":10")}},{{Row("나시장", 2, "08", "\"users_type_nm\":\"청소년\",\"ride_nope\":4,\"goff_nope\":8")}}]}""", 2));
        }
        using (var service = Service(Day, "a%2Bb%2Fc%3D%3D"))
        {
            var (stops, missing) = Wait(service.Stops(day, province, region, line, null, default));
            Check(asked[0].OriginalString.Contains("serviceKey=a%2Bb%2Fc%3D%3D&"), "이미 인코딩한 인증키");
            Check(stops.Length == 2 && stops[0].Name == "가시청" && missing == "", "정류장 순서와 다른 노선 제외");
            Check(stops[0].Peak is { Hour: 8, Onboard: 12.5m, Boarding: 0 } && stops[0].At(7)!.Onboard == 8 && stops[1].At(7) is null, "정류장별 최대 시간대");
            var busy = stops[1].Peak!;
            Check(busy is { Boarding: 54, Alighting: 18 }, "이용자 유형 합계");
            Check(TransitCardService.PerBus(busy, 10) == (15m, 9m, 3m) && TransitCardService.PerBus(busy, null) == (21m, 0m, 0m), "버스 1대당 인원");
            Check(TransitCardService.PerBus(busy, 60) == (0m, 39m, 18m), "승차가 재차인원보다 많을 때");
            var people = TransitCardService.PerBus(busy, 10);
            var table = new TransitTable();
            var row = new TableRow();
            foreach (var (key, value) in new (string, object)[] { ("bus", "입석"), ("onboard", people.Onboard), ("boarding", people.Boarding), ("alighting", people.Alighting) })
                Check(table.Put(row, key, value), $"표에 {key} 넣기");
            Check(table.Analyze([row])[0].Results["persons"] == "21", "표의 출발 후 재차인원이 자료의 평균과 같음");
        }
        using (var service = Service(uri => uri.AbsolutePath.Contains("OnBoard") ? Day(uri) : (HttpStatusCode.Forbidden, "Forbidden")))
        {
            var (stops, missing) = Wait(service.Stops(day, province, region, line, null, default));
            Check(stops.Length == 2 && stops[1].Peak!.Boarding is null && missing.Contains("활용신청"), "승차·하차만 받지 못할 때");
        }
        foreach (var (status, text, expected) in new[]
        {
            (HttpStatusCode.OK, "<OpenAPI_ServiceResponse><cmmMsgHeader><returnReasonCode>30</returnReasonCode></cmmMsgHeader></OpenAPI_ServiceResponse>", "인증키"),
            (HttpStatusCode.OK, "<OpenAPI_ServiceResponse><cmmMsgHeader><returnReasonCode>22</returnReasonCode></cmmMsgHeader></OpenAPI_ServiceResponse>", "횟수"),
            (HttpStatusCode.Unauthorized, "Unauthorized", "인증키"), (HttpStatusCode.OK, "<html></html>", "읽지 못했습니다"),
            (HttpStatusCode.OK, "{\"response\":", "읽지 못했습니다"), (HttpStatusCode.BadGateway, "", "읽지 못했습니다"),
            (HttpStatusCode.OK, """{"response":{"header":{"resultCode":"99"}}}""", "99"),
        })
            using (var service = Service(_ => (status, text), "SECRETKEY"))
            {
                string? said = null;
                try { Wait(service.Routes(day, province, default)); }
                catch (TransitCardException error) { said = error.ToString(); }
                Check(said is not null && said.Contains(expected) && !said.Contains("SECRETKEY"), $"오류 안내 {status} {text}: {said}");
            }
        using (var service = Service(_ => (HttpStatusCode.OK, """{"response":{"header":{"resultCode":"03","resultMsg":"NODATA_ERROR"}}}""")))
            Check(Wait(service.Routes(day, province, default)).Length == 0, "자료 없음");
        // The real service answered with 200 on 2026-12-28.
        using (var service = Service(_ => (HttpStatusCode.OK, Page("""{"item":[{"rte_id":"R1","rte_no":"342"}]}""", 1).Replace("\"00\"", "\"200\""))))
            Check(Wait(service.Routes(day, province, default)).Single().Number == "342", "정상 응답 코드 200");
        foreach (var text in new[] { """{"response":{"header":{"resultCode":"200"},"data":[]}}""", Page("""{"item":[{"routeId":"R1"}]}""", 1) })
            using (var service = Service(_ => (HttpStatusCode.OK, text)))
            {
                var said = "";
                try { Wait(service.Routes(day, province, default)); }
                catch (TransitCardException error) { said = error.Message; }
                Check(said.Contains(text.Contains("routeId") ? "routeId" : "data"), $"다른 응답 형식 안내: {said}");
            }
    }

    private sealed class CardAnswer(Func<Uri, (HttpStatusCode Status, string Text)> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var (status, text) = answer(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(text, Encoding.UTF8, "application/json") });
        }
    }
}
