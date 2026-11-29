using System.Reflection;

namespace Khcm.Desktop;

internal static class AnalysisInputOptions
{
    internal static string[] Metadata { get; } =
        ["v도로명", "v교차로명", "v가로명", "v조사자명", "v조사일자", "v분석자명", "v분석일자", "v분석시간대", "v비고"];

    internal static string? ModeField(string module) => module switch
    {
        "고속도로엇갈림구간" => "v엇갈림구간형태", "고속도로연결로접속부" => "v접속부유형",
        "다차로도로" => "v분석종류", "비신호교차로" => "v교차로유형", "이차로도로" => "v이차로도로형태",
        "보행자시설" => "v보행자시설분석종류", "자전거도로" => "v자전거도로분석형태", "대중교통" => "v대중교통형태",
        "도시및교외간선도로" => "v간선도로유형",
        _ => null,
    };

    internal static string[] ConditionChoices(string module, string key) => (module, key) switch
    {
        ("신호교차로", "v지점특성") => ["일반주택지역", "일반업무지구", "상업지구", "시장", "백화점",
            "버스터미널", "주요전철역환승지점", "전철역", "기타"],
        ("신호교차로", "v강우강설") => ["맑음", "강우 (0 ~ 2 mm/h)", "강우 (2 ~ 4.5 mm/h)", "강우 (4.5 mm/h이상)",
            "강설 (0.1 cm/h이하)", "강설 (0.1 ~ 2.0 cm/h)", "강설 (2.1 cm/h이상)"],
        ("고속도로기본구간", "v강우강설") => ["맑음", "강우 (0 ~ 5 mm/h)", "강우 (5 ~ 10 mm/h)", "강우 (10 mm/h이상)",
            "강설 (0.1 cm/h미만)", "강설 (0.1 ~ 2 cm/h)", "강설 (2.1 cm/h이상)"],
        ("보행자시설", "v신호_분석유형") => ["평균보행자지체", "점유공간"],
        ("대중교통", "v운행_지역구분") => ["대도시", "중소도시"],
        ("자전거도로", "v일방통행_자전거도로폭" or "v양방통행_자전거도로폭" or "v기본구간_자전거도로폭" or "v보행자_자전거도로폭")
            => ["1.5 ~ 2.0m", "2.4 ~ 3.0m"],
        ("자전거도로", "v신호교차로_자전거도로폭" or "v도시가로상_신호교차로_자전거도로폭") => ["1.0m", "1.5m", "2.0m", "2.5m이상"],
        _ => [],
    };

    internal static string Label(string key)
    {
        var name = key.StartsWith('v') ? key[1..] : key;
        return name switch
        {
            "PHF" or "2PHF" => "첨두시간계수 (PHF)",
            "경사길이" => "경사길이",
            "설계속도" => "설계속도 (km/h)",
            "공간평균속도" => "현장 공간평균속도 (km/h)",
            "분석종류" or "이차로도로형태" or "대중교통형태" or "자전거도로분석형태" => "분석 유형",
            "보행자시설분석종류" => "보행자시설 유형",
            "본선교통량_vph" or "본선교통량vph" => "본선 교통량 (대/시)",
            "교통량vph" => "총교통량 (대/시)",
            "평균차로폭" or "차로폭" => "차로 폭 (m)",
            "중앙분리대측방여유폭" => "중앙분리대 쪽 여유폭 (m)",
            "길어깨측방여유폭" => "길어깨 쪽 여유폭 (m)",
            "측방여유폭" => "측방여유폭 (m)",
            "엇갈림구간길이" => "엇갈림 구간 길이 (m)",
            "교차로사이내부링크길이" => "교차로 사이 내부링크 길이 (m)",
            "가속차로길이" => "가속차로 길이 (m)", "감속차로길이" => "감속차로 길이 (m)",
            "정류장수" => "정류장 수", "소구간수" => "소구간 수",
            "도시가로상_신호교차로수" or "신호교차로수" => "신호교차로 수",
            "도시가로상_링크길이" or "구간길이" => "길이 (km)",
            "도시가로상_자전거순행속도" => "자전거 순행속도 (km/h)",
            "도시가로상_신호교차로_주기" or "신호주기" => "신호주기 (초)",
            "도시가로상_신호교차로_유효녹색시간" => "유효녹색시간 (초)",
            "녹색시간비율" => "녹색시간비 (g/C)",
            "유효녹색시간비율" => "유효녹색시간비 (%)",
            "버스대기비율" => "버스 대기비율 (%)",
            "정류장길이" => "정류장 길이 (m)",
            "모든버스의평균승차인원" => "평균 승차인원 (인/버스)",
            "요금형태비율_버스카드" => "교통카드 (%)",
            "요금형태비율_현금_거스름없음" => "현금 · 거스름 없음 (%)",
            "요금형태비율_현금_거스름있음" => "현금 · 거스름 있음 (%)",
            "승차승객_인" => "승차 인원 (인)",
            "하차승객_인" => "하차 인원 (인)",
            "도시가로상_신호교차로_자전거도로폭" => "자전거도로 폭 (m)",
            "구간교통량" or "도시가로상_신호교차로_첨두자전거교통량" => "교통량 (대/시)",
            "계단_유효보도폭" or "신호_유효횡단보도폭" => "유효폭 (m)",
            "신호_횡단보도길이" => "횡단보도 길이 (m)",
            "신호_분석유형" => "효과척도",
            "신호_주기" => "신호주기 (초)",
            "신호_보행자녹색시간" => "보행자 녹색시간 (초)",
            "신호_보행자손실시간" => "보행자 손실시간 (초)",
            "신호_첨두15분횡단보행자수_진입" => "진입 보행자 수 (인/15분)",
            "신호_첨두15분횡단보행자수_진출" => "진출 보행자 수 (인/15분)",
            "보행자_보행자도로폭" => "보행자도로 폭 (m)",
            "보행자_방해보도폭" => "방해 폭 (m)",
            "대기공간_대기공간면적" => "대기공간 면적 (m²)",
            "대기공간_최대관측보행자수" => "최대 관측 보행자 수 (인)",
            "계단_첨두15분보행자교통량" or "보행자_첨두15분보행자교통량" => "첨두 15분 보행자 수 (인)",
            "운행_첫차시간" => "첫차 시각 (HH:mm)", "운행_막차시간" => "막차 시각 (HH:mm)",
            "운행_지역구분" => "지역 구분",
            "현장_구간별승용차평균통행속도" => "승용차 평균속도 (km/h)",
            "현장_구간별중차량평균통행속도" => "중차량 평균속도 (km/h)",
            "221차로도로상류부길이_L_up_m" => "상류부 길이 (m)",
            "221앞지르기차로구간길이_L_pl_m" => "앞지르기 구간 길이 (m)",
            "221차로도로하류부길이_L_dn_m" => "하류부 길이 (m)",
            "분석시간" => "분석시간 (시간)", "분석시간대" => "분석 시간대",
            "조사일자" => "조사일자", "분석일자" => "분석일자",
            "지점특성" => "지점 특성", "강우강설" => "강우·강설",
            "Activite접근로명" => "접근로",
            "직진차로군균일지체" => "균일지체 (초/대)",
            "직진차로군증분지체" => "증분지체 (초/대)",
            "직진차로군추가지체" => "추가지체 (초/대)",
            _ => StripPrefix(name).Replace('_', ' '),
        };
    }

    internal static string Group(string module, string key)
    {
        if (Metadata.Contains(key)) return "기본 정보";
        if (key == ModeField(module)) return "분석 조건";
        if (module is "비신호교차로" or "회전교차로" && (key.EndsWith("_접근로활성", StringComparison.Ordinal) ||
            key is "v차로형태" or "v주도로선택" or "v회전차로수"))
            return "접근로 설정";
        if (module == "고속도로연결로접속부")
        {
            if (key.StartsWith("v인접", StringComparison.Ordinal) || key is "v위치" or "v접속부형태") return "인접 연결로";
            if (key.StartsWith("v본선", StringComparison.Ordinal)) return "본선";
            if (Starts(key, "v연결로", "v가속차로", "v감속차로", "vL_")) return "연결로";
        }
        if (module is "고속도로기본구간" or "고속도로엇갈림구간" or "이차로도로" &&
            (key.Contains("교통량", StringComparison.Ordinal) || key.EndsWith("비율", StringComparison.Ordinal) || key == "v중차량구성비"))
            return "교통량";
        return "분석 조건";
    }

    private static string StripPrefix(string name)
    {
        string[] prefixes = ["일방통행_", "양방통행_", "기본구간_", "신호교차로_", "운행_", "신호_", "보행자_", "중앙버스_"];
        return prefixes.FirstOrDefault(prefix => name.StartsWith(prefix, StringComparison.Ordinal)) is { } match
            ? name[match.Length..] : name;
    }

    internal static bool Uses(string module, string key, string mode, Func<string, object?> read)
    {
        var value = mode ?? "";
        return module switch
        {
            "보행자시설" when value == "신호횡단보도" && Starts(key, "v신호_") =>
                key is "v신호_분석유형" or "v신호_주기" or "v신호_보행자녹색시간" or "v신호_보행자손실시간" or "v신호_보행자유효녹색시간" ||
                (key == "v신호_평균보행자지체") == Equals(read("v신호_분석유형"), "평균보행자지체"),
            "보행자시설" => !Starts(key, "v계단_", "v대기공간_", "v보행자_", "v신호_") ||
                key.StartsWith(value switch { "계단" => "v계단_", "대기공간" => "v대기공간_", "신호횡단보도" => "v신호_", _ => "v보행자_" }, StringComparison.Ordinal),
            "자전거도로" => !Starts(key, "v일방통행_", "v양방통행_", "v기본구간_", "v신호교차로_", "v보행자_", "v도시가로상_") ||
                key.StartsWith(value switch
                {
                    "노상자전거도로 - 일방통행" => "v일방통행_", "노상자전거도로 - 양방통행" => "v양방통행_",
                    "노상자전거도로 - 신호교차로" => "v신호교차로_", "자전거보행자겸용도로" => "v보행자_",
                    "도시가로상자전거도로" => "v도시가로상_", _ => "v기본구간_",
                }, StringComparison.Ordinal),
            "고속도로엇갈림구간" => value == "연결로-연결로"
                ? key is not ("v일방향본선차로수" or "v본선교통량vph" or "v설계속도")
                : key != "v공간평균속도",
            "고속도로연결로접속부" when Starts(key, "v인접") || key is "v위치" or "v접속부형태" =>
                value.StartsWith("연속연결로", StringComparison.Ordinal),
            "고속도로연결로접속부" when key is "v감속차로길이" or "v가속차로길이" =>
                (key == "v감속차로길이") == value.Contains("분류", StringComparison.Ordinal),
            "고속도로연결로접속부" when Starts(key, "vL_A", "vL_D") =>
                Equals(read("v연결로차로수"), "2차로") && Starts(key, value.Contains("분류", StringComparison.Ordinal) ? "vL_D" : "vL_A"),
            "다차로도로" when key is "v유출입지점수" or "v평면굴곡도" or "v종단경사도" or "v신호주기" or "v녹색시간비율" =>
                value != "다차로도로 현장조사법",
            "다차로도로" when key.StartsWith("v현장_", StringComparison.Ordinal) => value == "다차로도로 현장조사법",
            "도시및교외간선도로" when key == "m중앙버스신호데이터_lt" => read("v중앙버스전용차로유무") is true,
            "대중교통" when key.StartsWith("v운행_", StringComparison.Ordinal) => value == "운행시격 및 운행시간 산정",
            "대중교통" when key is "v버스유형" or "v정류장수" => value != "운행시격 및 운행시간 산정",
            "대중교통" when Starts(key, "v좌석형버스_", "v입석형버스_") =>
                value == "정차시간 및 차내용량 산정" &&
                key.StartsWith(Equals(read("v버스유형"), "좌석형 버스") ? "v좌석형버스_" : "v입석형버스_", StringComparison.Ordinal),
            "대중교통" when key == "v모든버스의평균승차인원" => value == "버스승객 용량 산정",
            "대중교통" when key == "v정류장길이" => value is "버스승객 용량 산정" or "버스정류장 용량 산정",
            "대중교통" when key is "v통행로특성" or "v유효녹색시간비율" or "v버스베이유무" or "v버스대기비율" =>
                value != "정차시간 및 차내용량 산정",
            "대중교통" when key is "v버스정차면용량" or "v정차면용량보정계수" or "v소거시간" =>
                value != "정차시간 및 차내용량 산정",
            "대중교통" when key is "v버스정류장용량" or "v이용효율계수" =>
                value is "버스승객 용량 산정" or "버스정류장 용량 산정",
            "대중교통" when key == "v버스승객용량" => value == "버스승객 용량 산정",
            "이차로도로" when key == "v신호교차로수" =>
                value != "2+1차로도로 분석" && Equals(read("v분석유형"), "유형2"),
            "이차로도로" => key == "v이차로도로형태" ||
                (value == "2+1차로도로 분석" ? Starts(key, "v2") : !Starts(key, "v2")),
            "비신호교차로" when key is "v차로형태" or "v주도로선택" => value == "양방향정지 비신호교차로",
            _ => true,
        };
    }

    private static bool Starts(string value, params string[] prefixes) =>
        prefixes.Any(prefix => value.StartsWith(prefix, StringComparison.Ordinal));

    internal static IEnumerable<FieldInfo> OrderedFields(Type type, IEnumerable<string> explicitKeys) =>
        explicitKeys.Select(key => type.GetField(key)).OfType<FieldInfo>();
}
