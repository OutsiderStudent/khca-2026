using System.Globalization;
using KHCM2019.고속도로기본구간;
using KHCM2019.고속도로엇갈림구간;
using KHCM2019.고속도로연결로접속부;
using KHCM2019.다차로도로;
using KHCM2019.대중교통;
using KHCM2019.도시및교외간선도로;
using KHCM2019.보행자시설;
using KHCM2019.비신호교차로;
using KHCM2019.신호교차로;
using KHCM2019.연결로_일반도로접속부;
using KHCM2019.이차로도로;
using KHCM2019.자전거도로;
using KHCM2019.회전교차로;

namespace Khcm.Desktop;

internal static class AnalysisDefaults
{
    internal static object Create(string extension, int segmentCount = 1)
    {
        var analysis = CreateAnalysis(extension, segmentCount);
        var today = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var type = analysis.GetType();
        type.GetField("v조사일자")!.SetValue(analysis, today);
        type.GetField("v분석일자")!.SetValue(analysis, today);
        return analysis;
    }

    private static object CreateAnalysis(string extension, int segmentCount) => extension switch
    {
        ".nks" => CreateSignal(),
        ".nku" => new 비신호교차로데이터처리
        {
            v교차로유형 = "무통제 비신호교차로", vPHF = 1, v분석시간 = 0.25m, v승용차환산계수 = 1.8m,
            v주도로선택 = "EB~WB", v차로형태 = "1X1",
            vdSB_접근로활성 = true, vdNB_접근로활성 = true, vdEB_접근로활성 = true, vdWB_접근로활성 = true,
            vSB_접근로전체차로수 = 1, vNB_접근로전체차로수 = 1, vEB_접근로전체차로수 = 1, vWB_접근로전체차로수 = 1,
        },
        ".raa" => new 회전교차로데이터처리
        {
            vPHF = 1, v분석시간 = 0.25m, v회전차로수 = 1,
            vdSB_접근로활성 = true, vdNB_접근로활성 = true, vdEB_접근로활성 = true, vdWB_접근로활성 = true,
            vSB_진입차로수 = 1, vNB_진입차로수 = 1, vEB_진입차로수 = 1, vWB_진입차로수 = 1,
        },
        ".nkf" => new 고속도로기본구간데이터처리
        {
            vPHF = 1, v지형선택 = "평지", v강우강설 = "맑음", v주간야간 = true,
            v설계속도 = "100 kph", v일방향본선차로수 = "2차로", v도로점용공사차로수 = "공사점용없음", v평균차로폭 = 3.5m,
        },
        ".nkw" => new 고속도로엇갈림구간데이터처리
        {
            v엇갈림구간형태 = "본선-연결로", vPHF = 1, v지형선택 = "평지", v일방향본선차로수 = "2차로",
        },
        ".nkr" => new 고속도로연결로접속부데이터처리
        {
            v접속부유형 = "독립연결로 우측합류부", vPHF = 1, v지형선택 = "평지",
            v본선일방향차로수 = "2차로", v연결로차로수 = "1차로", v본선평균차로폭 = 3.5m,
        },
        ".nkm" => new 다차로도로데이터처리 { v분석종류 = "다차로도로 속도추정법", v소구간수 = 1 },
        ".nk2" => new 이차로도로데이터처리 { v이차로도로형태 = "2차로도로 분석", v분석유형 = "유형1", vPHF = 1, v2PHF = 1 },
        ".nka" => CreateArterial(segmentCount),
        ".nkc" => new 연결로일반도로접속부데이터처리(),
        ".nkt" => new 대중교통데이터처리 { v대중교통형태 = "버스승객 용량 산정", v버스유형 = "입석형(도시형) 버스", v정류장수 = 1 },
        ".nkp" => new 보행자시설데이터처리 { v보행자시설분석종류 = "보행자도로", v신호_분석유형 = "평균보행자지체" },
        ".nkb" => new 자전거도로데이터처리 { v자전거도로분석형태 = "노상자전거도로 - 기본구간", vPHF = 1, v도시가로상_신호교차로수 = 1 },
        _ => throw new ArgumentException("지원하는 분석 유형을 선택하세요.", nameof(extension)),
    };

    internal static string[] Choices(string field) => field switch
    {
        "v교차로유형" => ["무통제 비신호교차로", "양방향정지 비신호교차로"],
        "v엇갈림구간형태" => ["본선-연결로", "연결로-연결로"],
        "v접속부유형" => ["독립연결로 우측합류부", "독립연결로 우측분류부", "독립연결로 좌측합류부", "독립연결로 좌측분류부",
            "연속연결로 우측합류부", "연속연결로 우측분류부", "연속연결로 좌측합류부", "연속연결로 좌측분류부"],
        "v분석종류" => ["다차로도로 속도추정법", "다차로도로 현장조사법"],
        "v이차로도로형태" => ["2차로도로 분석", "2+1차로도로 분석"],
        "v간선도로유형" => ["유형1", "유형2", "유형3"],
        "v대중교통형태" => ["버스승객 용량 산정", "버스정차면 용량 산정", "버스정류장 용량 산정",
            "정차시간 및 차내용량 산정", "운행시격 및 운행시간 산정"],
        "v보행자시설분석종류" => ["보행자도로", "계단", "대기공간", "신호횡단보도"],
        "v자전거도로분석형태" => ["노상자전거도로 - 기본구간", "노상자전거도로 - 일방통행",
            "노상자전거도로 - 양방통행", "노상자전거도로 - 신호교차로", "자전거보행자겸용도로", "도시가로상자전거도로"],
        _ => [],
    };

    private static 신호교차로데이터처리 CreateSignal()
    {
        var signal = new 신호교차로데이터처리
        {
            v지점특성 = "기타", v강우강설 = "맑음", v분석시간 = 0.25m, vPHF = 1,
            v기본포화교통량 = 2200, v우회전포화교통량 = 1900, v중앙버스포화교통량 = 1100,
            v승용차환산계수 = 1.8m, v출발지연시간 = 2.3m, v진행연장시간 = 2m,
        };
        SignalTopology.RemapApproaches(signal, [true, false, true, false, true, false, true, false]);
        for (var i = 0; i < signal.접근로.Length; i++)
        {
            var enabled = signal.v접근로활성[i];
            ref var approach = ref signal.접근로[i];
            approach.v접근로전체차로수 = enabled ? 1 : 0;
            approach.v차로유형 = new int[10];
            approach.v차로활성 = new bool[10];
            approach.v초기대기차량대수 = new decimal[10];
            approach.v평균차로폭 = 3.25m;
            approach.v좌회전기본포화교통량 = signal.v기본포화교통량;
            approach.v직진기본포화교통량 = signal.v기본포화교통량;
            approach.v우회전기본포화교통량 = signal.v우회전포화교통량;
            if (enabled)
            {
                approach.v차로유형[0] = 6;
                approach.v차로활성[0] = true;
            }
        }
        signal.v현시수 = 2;
        Array.Fill(signal.v황색시간, 3m);
        for (var phase = 0; phase < 2; phase++)
        {
            signal.v현시수활성[phase] = true;
            signal.v녹색시간[phase] = 30;
            signal.v주기 += signal.v녹색시간[phase] + signal.v황색시간[phase] + signal.vAllRed[phase];
        }
        signal.v일반현시1[0, 4] = signal.v일반현시1[4, 0] = 1;
        signal.v일반현시2[2, 6] = signal.v일반현시2[6, 2] = 1;
        return signal;
    }

    private static 도시및교외간선도로데이터처리 CreateArterial(int segmentCount)
    {
        var codes = Enumerable.Range(1, segmentCount);
        return new 도시및교외간선도로데이터처리
        {
            v간선도로유형 = "유형1", v소구간수 = segmentCount, v분석시간 = 0.25m,
            m신호교차로데이터처리_lt = [], m접근로선택_lt = [],
            m구간데이터_lt = codes.Select(code => new 구간데이터 { v구간코드 = code }).ToList(),
            m신호데이터_lt = codes.Select(code => new 일반신호데이터 { v교차로코드 = code }).ToList(),
            m중앙버스신호데이터_lt = codes.Select(code => new 중앙버스신호데이터 { v중앙버스_교차로코드 = code }).ToList(),
        };
    }
}
