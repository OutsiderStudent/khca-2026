using System;

namespace KHCM2019.신호교차로;

[Serializable]
public struct 접근로데이터
{
	public decimal v접근로전체차로수;

	public bool[] v차로활성;

	public int[] v차로유형;

	public decimal[] v초기대기차량대수;

	public decimal v중앙버스전용좌회전교통량;

	public decimal v중앙버스전용직진교통량;

	public decimal v유턴교통량;

	public decimal v좌회전교통량;

	public decimal v직진교통량;

	public decimal v우회전교통량;

	public decimal v중앙버스상류부정류장이격거리;

	public bool v유턴전용차로여부;

	public bool v비보호좌회전여부;

	public bool v우회전도류화여부;

	// Auxiliary lane lengths are stored in metres for the intersection plan.
	public decimal v감속차로길이;

	public decimal v가속차로길이;

	public decimal v좌회전기본포화교통량;

	public decimal v직진기본포화교통량;

	public decimal v우회전기본포화교통량;

	public string[] v회전타입;

	public decimal[] v교통량;

	public bool v공사유무;

	public string v공사중유형;

	public string v상하류부구분;

	public decimal v공사중차로폭;

	public decimal v점용차로수;

	public decimal v공사구간이격거리;

	public decimal v차량정지시차두공간간격;

	public decimal v포화차두시간;

	public decimal v공사중전체차로수;

	public decimal v공사구간길이;

	public decimal v공사구간테이퍼길이;

	public decimal v평균이동속도;

	public decimal v공사교차로폭;

	public decimal v충격파속도;

	public decimal v평균가속도;

	public decimal v용량감소지수;

	public bool v공사중이동류_LT;

	public bool v공사중이동류_TH;

	public bool v공사중이동류_RT;

	public int v공사중접근로번호;

	public bool v버스베이유무;

	public decimal v버스정차대수;

	public decimal v버스정류장위치;

	public decimal v보행신호시간;

	public decimal v횡단보행자수;

	public decimal v진입교통량;

	public decimal v진출교통량;

	public decimal v중차량비율;

	public bool v노상주차유무;

	public decimal v주차활동대수;

	public decimal v순행속도;

	public decimal v상류링크길이;

	public decimal v옵셋;

	public decimal v좌회전곡선반경;

	public decimal v경사;

	public decimal v평균차로폭;

	public decimal v비보호전용좌회전녹색시간;

	public decimal v전용우회전녹색시간;

	public string v차로군분류;
}
