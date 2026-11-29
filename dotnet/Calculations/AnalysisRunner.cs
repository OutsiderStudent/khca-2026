using 고속도로기본구간데이터처리 = KHCM2019.고속도로기본구간.고속도로기본구간데이터처리;
using 고속도로엇갈림구간데이터처리 = KHCM2019.고속도로엇갈림구간.고속도로엇갈림구간데이터처리;
using 고속도로연결로접속부데이터처리 = KHCM2019.고속도로연결로접속부.고속도로연결로접속부데이터처리;
using 다차로도로데이터처리 = KHCM2019.다차로도로.다차로도로데이터처리;
using 대중교통데이터처리 = KHCM2019.대중교통.대중교통데이터처리;
using 도시및교외간선도로데이터처리 = KHCM2019.도시및교외간선도로.도시및교외간선도로데이터처리;
using 보행자시설데이터처리 = KHCM2019.보행자시설.보행자시설데이터처리;
using 비신호교차로데이터처리 = KHCM2019.비신호교차로.비신호교차로데이터처리;
using 신호교차로데이터처리 = KHCM2019.신호교차로.신호교차로데이터처리;
using 연결로일반도로접속부데이터처리 = KHCM2019.연결로_일반도로접속부.연결로일반도로접속부데이터처리;
using 이차로도로데이터처리 = KHCM2019.이차로도로.이차로도로데이터처리;
using 자전거도로데이터처리 = KHCM2019.자전거도로.자전거도로데이터처리;
using 회전교차로데이터처리 = KHCM2019.회전교차로.회전교차로데이터처리;

namespace Khcm.Calculations;

public static class AnalysisRunner
{
    public static void Calculate(object data)
    {
        switch (data)
        {
            case 고속도로기본구간데이터처리 record:
                Run(record);
                break;
            case 고속도로엇갈림구간데이터처리 record:
                Run(record);
                break;
            case 고속도로연결로접속부데이터처리 record:
                Run(record);
                break;
            case 다차로도로데이터처리 record:
                Run(record);
                break;
            case 대중교통데이터처리 record:
                Run(record);
                break;
            case 도시및교외간선도로데이터처리 record:
                Run(record);
                break;
            case 보행자시설데이터처리 record:
                Run(record);
                break;
            case 비신호교차로데이터처리 record:
                Run(record);
                break;
            case 신호교차로데이터처리 record:
                Run(record);
                break;
            case 연결로일반도로접속부데이터처리 record:
                Run(record);
                break;
            case 이차로도로데이터처리 record:
                Run(record);
                break;
            case 자전거도로데이터처리 record:
                Run(record);
                break;
            case 회전교차로데이터처리 record:
                Run(record);
                break;
            default:
                throw new ArgumentException("지원하는 분석 입력 형식이 아닙니다.", nameof(data));
        }
    }

    public static void Run(고속도로기본구간데이터처리 record)
    {
        record.보정계수산출();
        record.중차량보정계수산출();
        record.날씨보정계수산출();
        record.주야보정계수산출();
        record.첨두시간환산교통량산출();
        record.기본용량산출();
        record.용량산출();
        record.교통량대용량비산출();
        record.밀도산출();
        record.최종서비스수준산출();
    }

    public static void Run(고속도로엇갈림구간데이터처리 record)
    {
        switch (record.v엇갈림구간형태)
        {
            case "본선-연결로":
                record.중차량보정계수산출();
                record.첨두시간환산교통량산출();
                record.분석변수한계점검();
                record.엇갈림구간속도산출();
                record.평균속도산출();
                record.밀도산출();
                record.서비스수준산출();
                break;
            case "연결로-연결로":
                record.중차량보정계수산출();
                record.첨두시간환산교통량산출();
                record.분석변수한계점검();
                record.밀도산출();
                record.서비스수준산출();
                break;
            default:
                throw new ArgumentException($"분석 유형을 확인하세요. {record.v엇갈림구간형태}");
        }
    }

    public static void Run(고속도로연결로접속부데이터처리 record)
    {
        record.중차량보정계수산출();
        record.첨두시간환산교통량산출();
        record.영향권비산출();
        record.영향권교통량산출();
        record.용량점검();
        record.밀도산출();
        record.서비스수준();
    }

    public static void Run(다차로도로데이터처리 record)
    {
        switch (record.v분석종류)
        {
            case "다차로도로 속도추정법":
                record.구간교통량및최대통행속도산출();
                record.속도보정계수산출();
                record.교통량속도보정계수산출();
                record.구간별평균통행속도산출();
                record.구간별서비스수준산출();
                record.전체구간통행속도및서비스수준산출();
                break;
            case "다차로도로 현장조사법":
                record.구간교통량및최대통행속도산출();
                record.구간별평균통행속도산출();
                record.구간별서비스수준산출();
                record.전체구간통행속도및서비스수준산출();
                break;
            default:
                throw new ArgumentException($"분석 유형을 확인하세요. {record.v분석종류}");
        }
    }

    public static void Run(대중교통데이터처리 record)
    {
        switch (record.v대중교통형태)
        {
            case "버스승객 용량 산정":
                record.탑승인원산정();
                record.입석여부판정();
                record.승차하차정차시간산정();
                record.소거시간산정();
                record.정차면용량보정계수및버스정차면용량산정();
                record.버스정차대수에따른이용효율산정및버스정류장용량산출();
                record.버스승객용량산정();
                break;
            case "버스정차면 용량 산정":
                record.탑승인원산정();
                record.입석여부판정();
                record.승차하차정차시간산정();
                record.소거시간산정();
                record.정차면용량보정계수및버스정차면용량산정();
                break;
            case "버스정류장 용량 산정":
                record.탑승인원산정();
                record.입석여부판정();
                record.승차하차정차시간산정();
                record.소거시간산정();
                record.정차면용량보정계수및버스정차면용량산정();
                record.버스정차대수에따른이용효율산정및버스정류장용량산출();
                break;
            case "정차시간 및 차내용량 산정":
                record.탑승인원산정();
                record.입석여부판정();
                record.승차하차정차시간산정();
                record.서비스수준산정();
                break;
            case "운행시격 및 운행시간 산정":
                record.운행시격산정();
                record.운행시간산정();
                break;
            default:
                throw new ArgumentException($"분석 유형을 확인하세요. {record.v대중교통형태}");
        }
    }

    public static void Run(도시및교외간선도로데이터처리 record)
    {
        record.분석();
    }

    public static void Run(보행자시설데이터처리 record)
    {
        switch (record.v보행자시설분석종류)
        {
            case "계단":
                record.계단분석결과산출();
                break;
            case "대기공간":
                record.대기공간분석결과산출();
                break;
            case "신호횡단보도":
                record.신호횡단보도분석결과산출();
                break;
            case "보행자도로":
                record.보행자도로분석결과산출();
                break;
            default:
                throw new ArgumentException($"분석 유형을 확인하세요. {record.v보행자시설분석종류}");
        }
    }

    public static void Run(비신호교차로데이터처리 record)
    {
        switch (record.v교차로유형)
        {
            case "무통제 비신호교차로":
                record.보정교통량산출();
                record.접근로교통량산출();
                record.교차로총교통량산출();
                record.교차로결과산출();
                break;
            case "양방향정지 비신호교차로":
                record.보정교통량산출();
                record.상충교통량산출();
                record.임계간격및추종시간산출();
                record.잠재용량산출();
                record.수요에따른용량비산출();
                record.저항계수산출();
                record.실제용량산출();
                record.차로군구분();
                record.차로군교통량산출();
                record.차로군용량산출();
                record.차로군포화도산출();
                record.차로군운영지체산출();
                record.차로군서비스수준산출();
                record.접근로서비스수준산출();
                record.교차로서비스수준산출();
                break;
            default:
                throw new ArgumentException($"분석 유형을 확인하세요. {record.v교차로유형}");
        }
    }

    public static void Run(신호교차로데이터처리 record)
    {
        ResetSignalResults(record);
        record.차로이용현황산출();
        record.신호운영과좌회전차로구분();
        record.보정교통량산출();
        record.대향직진교통량산출();
        record.유효녹색시간산출();
        record.버스유효녹색시간산출();
        record.좌회전직진환산계수산출();
        record.좌회전곡선반경직진환산계수산출();
        record.유턴비율좌회전직진환산계수산출();
        record.좌회전종합직진환산계수산출();
        record.진출입차량에의한방해시간산출();
        record.버스정차로인한방해시간산출();
        record.주차활동으로인한방해시간산출();
        record.노변마찰총합산출();
        record.우회전횡단차단산출();
        record.우회전직진환산계수산출();
        record.공용좌회전차로VLF산출();
        record.공용우회전차로VRF산출();
        record.공용좌회전차로VSTL산출();
        record.공용좌회전차로VSTR산출();
        record.차로군분류();
        record.회전교통량비산출();
        record.중앙버스전용차로좌회전보정계수산출();
        record.차로폭보정계수산출();
        record.경사보정계수산출();
        record.중차량보정계수산출();
        record.중앙버스상류부정류장보정계수산출();
        record.날씨보정계수산출();
        record.버스포화교통율산출();
        record.버스교통량비산출();
        record.버스녹색시간비산출();
        record.버스용량산출();
        record.버스포화도산출();
        record.버스초기차량대수산출();
        record.버스추가지체유형산출();
        record.연동계수산출();
        record.버스연동계수산출();
        record.버스균일지체산출();
        record.버스증분지체산출();
        record.차로군분석();
        record.차량당평균제어지체산출();
        record.차로군서비스수준산출();
        record.접근로지체및서비스수준산출();
        record.교차로지체및서비스수준산출();
    }

    public static void Run(연결로일반도로접속부데이터처리 record)
    {
        record.기종점교통량산출();
        record.기종점평균제어지체산출();
        record.기종점별서비스수준산출();
        record.연결로전체서비스수준산출();
    }

    public static void Run(이차로도로데이터처리 record)
    {
        switch (record.v이차로도로형태)
        {
            case "2차로도로 분석":
                record.진행방향교통량산출();
                record.총지체율중차량보정계수산출();
                record.통행속도중차량보정계수산출();
                record.승용차환산교통량산출();
                record.용량확인();
                record.총지체율산출();
                record.통행속도산출();
                record.구간유형2분석값산출();
                record.전체구간총지체율및평균통행속도산출및서비스수준산정();
                break;
            case "2+1차로도로 분석":
                record.첨두시간환산교통량산출2();
                record.진행방향중차량보정계수산출2();
                record.진행방향승용차환산계수및첨두시간환산교통량산출();
                record.대향방향중차량보정계수산출2();
                record.대향방향승용차환산계수및첨두시간환산교통량산출();
                record.앞지르기금지구간산출();
                record.총지체율상류부진행방향보정계수및지체율산출();
                record.총지체율상류부대향방향보정계수및지체율산출();
                record.총지체율하류부진행방향보정계수및지체율산출();
                record.총지체율하류부대향방향보정계수및지체율산출();
                record.이플러스일차로진행방향총지체율산출();
                record.이플러스일차로대향방향총지체율산출();
                record.이플러스일차로전체구간총지체율및서비스수준산출();
                record.통행속도상류부진행방향보정계수및통행속도산출();
                record.통행속도상류부대향방향보정계수및통행속도산출();
                record.통행속도하류부진행방향보정계수및통행속도산출();
                record.통행속도하류부대향방향보정계수및통행속도산출();
                record.이플러스일차로진행방향통행속도산출();
                record.이플러스일차로대향방향통행속도산출();
                record.이플러스일차로전체구간통행속도및서비스수준산출();
                break;
            default:
                throw new ArgumentException($"분석 유형을 확인하세요. {record.v이차로도로형태}");
        }
    }

    public static void Run(자전거도로데이터처리 record)
    {
        switch (record.v자전거도로분석형태)
        {
            case "노상자전거도로 - 일방통행":
                record.일방통행분석결과산출();
                break;
            case "노상자전거도로 - 양방통행":
                record.양방통행분석결과산출();
                break;
            case "노상자전거도로 - 신호교차로":
                record.신호교차로분석결과산출();
                break;
            case "자전거보행자겸용도로":
                record.보행자겸용도로분석결과산출();
                break;
            case "도시가로상자전거도로":
                record.도시가로상분석결과산출();
                break;
            case "노상자전거도로 - 기본구간":
                record.기본구간분석결과산출();
                break;
            default:
                throw new ArgumentException($"분석 유형을 확인하세요. {record.v자전거도로분석형태}");
        }
    }

    public static void Run(회전교차로데이터처리 record)
    {
        record.교통량보정및진입교통량산출();
        record.상충교통량산정();
        record.횡단보행자영향계수산출();
        record.진입용량산출();
        record.교통량대용량비산정();
        record.평균지체산출();
        record.서비스수준판정();
    }

    private static void ResetSignalResults(신호교차로데이터처리 record)
    {
        for (int i = 0; i < 8; i++)
        {
            record.접근로결과[i].v중앙버스전용직진차로수 = default(decimal);
            record.접근로결과[i].v중앙버스전용좌회전차로수 = default(decimal);
            record.접근로결과[i].v직진전용차로수 = default(decimal);
            record.접근로결과[i].v좌회전전용차로수 = default(decimal);
            record.접근로결과[i].v우회전전용차로수 = default(decimal);
            record.접근로결과[i].v좌회전전체차로수 = default(decimal);
            record.접근로결과[i].v직진전체차로수 = default(decimal);
            record.접근로결과[i].v우회전전체차로수 = default(decimal);
            record.접근로결과[i].v좌회전형태case = string.Empty;
            record.접근로결과[i].v중앙버스좌회전형태case = string.Empty;
            record.접근로결과[i].v접근로분석차로수 = default(decimal);
            record.접근로결과[i].v접근로별해당우회전접근로지정 = 0;
            record.접근로결과[i].v중앙버스전용차로이용률계수_LT = default(decimal);
            record.접근로결과[i].v중앙버스전용차로이용률계수_TH = default(decimal);
            record.접근로결과[i].v차로이용률계수_LT = default(decimal);
            record.접근로결과[i].v차로이용률계수_TH = default(decimal);
            record.접근로결과[i].v차로이용률계수_RT = default(decimal);
            record.접근로결과[i].vRTOR = default(decimal);
            record.접근로결과[i].v중앙버스전용좌회전보정교통량 = default(decimal);
            record.접근로결과[i].v중앙버스전용직진보정교통량 = default(decimal);
            record.접근로결과[i].v좌회전보정교통량 = default(decimal);
            record.접근로결과[i].v직진보정교통량 = default(decimal);
            record.접근로결과[i].v우회전보정교통량 = default(decimal);
            record.접근로결과[i].v대향직진교통량 = default(decimal);
            record.접근로결과[i].v비보호좌회전가능차량대수 = default(decimal);
            record.접근로결과[i].v좌회전녹색시간 = default(decimal);
            record.접근로결과[i].v직진녹색시간 = default(decimal);
            record.접근로결과[i].v우회전녹색시간 = default(decimal);
            record.접근로결과[i].v버스좌회전녹색시간 = default(decimal);
            record.접근로결과[i].v버스직진녹색시간 = default(decimal);
            record.접근로결과[i].v중앙버스좌회전직진환산계수_E_B_l = default(decimal);
            record.접근로결과[i].v좌회전직진환산계수_E_l = default(decimal);
            record.접근로결과[i].v좌회전곡선반경영향_E_p = default(decimal);
            record.접근로결과[i].vU턴영향_E_u = default(decimal);
            record.접근로결과[i].v좌회전종합직진환산계수 = default(decimal);
            record.접근로결과[i].v진출입로의영향_L_dw = default(decimal);
            record.접근로결과[i].v버스포화차두시간증분_T_b = default(decimal);
            record.접근로결과[i].v버스정류장위치계수_L_b = default(decimal);
            record.접근로결과[i].v버스정류장정차영향_L_bb = default(decimal);
            record.접근로결과[i].v주차활동의영향_L_p = default(decimal);
            record.접근로결과[i].v노변마찰의영향_L_H = default(decimal);
            record.접근로결과[i].v횡단보도신호시간비율f_c = default(decimal);
            record.접근로결과[i].v우회전횡단차단_fCGp = default(decimal);
            record.접근로결과[i].v우회전직진환산계수_E_R = default(decimal);
            record.접근로결과[i].vV_LF = default(decimal);
            record.접근로결과[i].vV_RF = default(decimal);
            record.접근로결과[i].vV_STL = default(decimal);
            record.접근로결과[i].vV_STR = default(decimal);
            record.접근로결과[i].v좌회전차로군분류 = string.Empty;
            record.접근로결과[i].v우회전차로군분류 = string.Empty;
            record.접근로결과[i].v차로군교통량_공용LT차로군 = default(decimal);
            record.접근로결과[i].v차로군교통량_공용RT차로군 = default(decimal);
            record.접근로결과[i].v차로군교통량_실질LT차로군 = default(decimal);
            record.접근로결과[i].v차로군교통량_실질RT차로군 = default(decimal);
            record.접근로결과[i].v차로군교통량_실질TH차로군 = default(decimal);
            record.접근로결과[i].v통합차로군 = default(decimal);
            record.접근로결과[i].v회전교통량비_P_L = default(decimal);
            record.접근로결과[i].v회전교통량비_P_LT = default(decimal);
            record.접근로결과[i].v회전교통량비_P_R = default(decimal);
            record.접근로결과[i].v회전교통량비_P_RT = default(decimal);
            record.접근로결과[i].v좌회전회전보정계수_f_LT = default(decimal);
            record.접근로결과[i].v우회전회전보정계수_f_RT = default(decimal);
            record.접근로결과[i].v3지_직진보정계수_f_TH = default(decimal);
            record.접근로결과[i].v통합차로군회전보정계수 = default(decimal);
            record.접근로결과[i].v중앙버스좌회전보정계수 = default(decimal);
            record.접근로결과[i].v차로폭보정계수_f_w = default(decimal);
            record.접근로결과[i].v경사보정계수_f_g = default(decimal);
            record.접근로결과[i].v중차량보정계수_f_HV = default(decimal);
            record.접근로결과[i].v상류부정류장영향보정계수_f_ub = default(decimal);
            record.접근로결과[i].v접근로구분1 = string.Empty;
            record.접근로결과[i].v접근로구분2 = string.Empty;
            record.접근로결과[i].v접근로구분3 = string.Empty;
            record.접근로결과[i].v포화교통량1 = default(decimal);
            record.접근로결과[i].v포화교통량2 = default(decimal);
            record.접근로결과[i].v포화교통량3 = default(decimal);
            record.접근로결과[i].v버스접근로구분1 = string.Empty;
            record.접근로결과[i].v버스접근로구분2 = string.Empty;
            record.접근로결과[i].v버스포화교통량1 = default(decimal);
            record.접근로결과[i].v버스포화교통량2 = default(decimal);
            record.접근로결과[i].v차로군교통량비_yi_1 = default(decimal);
            record.접근로결과[i].v차로군교통량비_yi_2 = default(decimal);
            record.접근로결과[i].v차로군교통량비_yi_3 = default(decimal);
            record.접근로결과[i].v버스차로군교통량비_yi_1 = default(decimal);
            record.접근로결과[i].v버스차로군교통량비_yi_2 = default(decimal);
            record.접근로결과[i].v차로군녹색시간비1 = default(decimal);
            record.접근로결과[i].v차로군녹색시간비2 = default(decimal);
            record.접근로결과[i].v차로군녹색시간비3 = default(decimal);
            record.접근로결과[i].v차로군버스녹색시간비1 = default(decimal);
            record.접근로결과[i].v차로군버스녹색시간비2 = default(decimal);
            record.접근로결과[i].v차로군용량1 = default(decimal);
            record.접근로결과[i].v차로군용량2 = default(decimal);
            record.접근로결과[i].v차로군용량3 = default(decimal);
            record.접근로결과[i].v차로군버스용량1 = default(decimal);
            record.접근로결과[i].v차로군버스용량2 = default(decimal);
            record.접근로결과[i].v차로군포화도1 = default(decimal);
            record.접근로결과[i].v차로군포화도2 = default(decimal);
            record.접근로결과[i].v차로군포화도3 = default(decimal);
            record.접근로결과[i].v차로군버스포화도1 = default(decimal);
            record.접근로결과[i].v차로군버스포화도2 = default(decimal);
            record.접근로결과[i].v차로군초기대기차량대수1 = default(decimal);
            record.접근로결과[i].v차로군초기대기차량대수2 = default(decimal);
            record.접근로결과[i].v차로군초기대기차량대수3 = default(decimal);
            record.접근로결과[i].v차로군버스초기대기차량대수1 = default(decimal);
            record.접근로결과[i].v차로군버스초기대기차량대수2 = default(decimal);
            record.접근로결과[i].v차로군추가지체유형1 = string.Empty;
            record.접근로결과[i].v차로군추가지체유형2 = string.Empty;
            record.접근로결과[i].v차로군추가지체유형3 = string.Empty;
            record.접근로결과[i].v차로군버스추가지체유형1 = string.Empty;
            record.접근로결과[i].v차로군버스추가지체유형2 = string.Empty;
            record.접근로결과[i].v차로군교통량1 = default(decimal);
            record.접근로결과[i].v차로군교통량2 = default(decimal);
            record.접근로결과[i].v차로군교통량3 = default(decimal);
            record.접근로결과[i].v차로군추가지체1 = default(decimal);
            record.접근로결과[i].v차로군추가지체2 = default(decimal);
            record.접근로결과[i].v차로군추가지체3 = default(decimal);
            record.접근로결과[i].v차로군버스추가지체1 = default(decimal);
            record.접근로결과[i].v차로군버스추가지체2 = default(decimal);
            record.접근로결과[i].v동시신호여부 = false;
            record.접근로결과[i].vTVO = default(decimal);
            record.접근로결과[i].v차로군연동계수1 = default(decimal);
            record.접근로결과[i].v차로군연동계수2 = default(decimal);
            record.접근로결과[i].v차로군연동계수3 = default(decimal);
            record.접근로결과[i].v차로군버스연동계수1 = default(decimal);
            record.접근로결과[i].v차로군버스연동계수2 = default(decimal);
            record.접근로결과[i].v차로군균일지체1 = default(decimal);
            record.접근로결과[i].v차로군균일지체2 = default(decimal);
            record.접근로결과[i].v차로군균일지체3 = default(decimal);
            record.접근로결과[i].v차로군버스균일지체1 = default(decimal);
            record.접근로결과[i].v차로군버스균일지체2 = default(decimal);
            record.접근로결과[i].v차로점용유형1 = string.Empty;
            record.접근로결과[i].v차로점용유형2 = string.Empty;
            record.접근로결과[i].v차로점용유형3 = string.Empty;
            record.접근로결과[i].v차로군용량감소율1 = 1m;
            record.접근로결과[i].v차로군용량감소율2 = 1m;
            record.접근로결과[i].v차로군용량감소율3 = 1m;
            record.접근로결과[i].v차로군증분지체1 = default(decimal);
            record.접근로결과[i].v차로군증분지체2 = default(decimal);
            record.접근로결과[i].v차로군증분지체3 = default(decimal);
            record.접근로결과[i].v차로군버스증분지체1 = default(decimal);
            record.접근로결과[i].v차로군버스증분지체2 = default(decimal);
            record.접근로결과[i].v차로군차량당평균제어지체1 = default(decimal);
            record.접근로결과[i].v차로군차량당평균제어지체2 = default(decimal);
            record.접근로결과[i].v차로군차량당평균제어지체3 = default(decimal);
            record.접근로결과[i].v차로군버스당평균제어지체1 = default(decimal);
            record.접근로결과[i].v차로군버스당평균제어지체2 = default(decimal);
            record.접근로결과[i].v차로군서비스수준1 = string.Empty;
            record.접근로결과[i].v차로군서비스수준2 = string.Empty;
            record.접근로결과[i].v차로군서비스수준3 = string.Empty;
            record.접근로결과[i].v차로군버스서비스수준1 = string.Empty;
            record.접근로결과[i].v차로군버스서비스수준2 = string.Empty;
        }
        record.v교차로교통량 = default(decimal);
        record.v교차로평균제어지체 = default(decimal);
        record.v교차로서비스수준 = string.Empty;
    }

}
