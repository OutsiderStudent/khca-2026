using System;

namespace KHCM2019.신호교차로;

[Serializable]
public struct 접근로결과데이터
{
	public decimal v중앙버스전용직진차로수;

	public decimal v중앙버스전용좌회전차로수;

	public decimal v직진전용차로수;

	public decimal v좌회전전용차로수;

	public decimal v우회전전용차로수;

	public decimal v좌회전전체차로수;

	public decimal v직진전체차로수;

	public decimal v우회전전체차로수;

	public string v좌회전형태case;

	public string v중앙버스좌회전형태case;

	public decimal v접근로분석차로수;

	public int v접근로별해당우회전접근로지정;

	public decimal v중앙버스전용차로이용률계수_LT;

	public decimal v중앙버스전용차로이용률계수_TH;

	public decimal v차로이용률계수_LT;

	public decimal v차로이용률계수_TH;

	public decimal v차로이용률계수_RT;

	public decimal vRTOR;

	public decimal v중앙버스전용좌회전보정교통량;

	public decimal v중앙버스전용직진보정교통량;

	public decimal v좌회전보정교통량;

	public decimal v직진보정교통량;

	public decimal v우회전보정교통량;

	public decimal v대향직진교통량;

	public decimal v비보호좌회전가능차량대수;

	public decimal v좌회전녹색시간;

	public decimal v직진녹색시간;

	public decimal v우회전녹색시간;

	public decimal v버스좌회전녹색시간;

	public decimal v버스직진녹색시간;

	public decimal v중앙버스좌회전직진환산계수_E_B_l;

	public decimal v좌회전직진환산계수_E_l;

	public decimal v좌회전곡선반경영향_E_p;

	public decimal vU턴영향_E_u;

	public decimal v좌회전종합직진환산계수;

	public decimal v진출입로의영향_L_dw;

	public decimal v버스포화차두시간증분_T_b;

	public decimal v버스정류장위치계수_L_b;

	public decimal v버스정류장정차영향_L_bb;

	public decimal v주차활동의영향_L_p;

	public decimal v노변마찰의영향_L_H;

	public decimal v횡단보도신호시간비율f_c;

	public decimal v우회전횡단차단_fCGp;

	public decimal v우회전직진환산계수_E_R;

	public decimal vV_LF;

	public decimal vV_RF;

	public decimal vV_STL;

	public decimal vV_STR;

	public string v좌회전차로군분류;

	public string v우회전차로군분류;

	public decimal v차로군교통량_공용LT차로군;

	public decimal v차로군교통량_공용RT차로군;

	public decimal v차로군교통량_실질LT차로군;

	public decimal v차로군교통량_실질RT차로군;

	public decimal v차로군교통량_실질TH차로군;

	public decimal v통합차로군;

	public decimal v회전교통량비_P_L;

	public decimal v회전교통량비_P_LT;

	public decimal v회전교통량비_P_R;

	public decimal v회전교통량비_P_RT;

	public decimal v좌회전회전보정계수_f_LT;

	public decimal v우회전회전보정계수_f_RT;

	public decimal v3지_직진보정계수_f_TH;

	public decimal v통합차로군회전보정계수;

	public decimal v중앙버스좌회전보정계수;

	public decimal v차로폭보정계수_f_w;

	public decimal v경사보정계수_f_g;

	public decimal v중차량보정계수_f_HV;

	public decimal v상류부정류장영향보정계수_f_ub;

	public string v접근로구분1;

	public string v접근로구분2;

	public string v접근로구분3;

	public decimal v포화교통량1;

	public decimal v포화교통량2;

	public decimal v포화교통량3;

	public string v버스접근로구분1;

	public string v버스접근로구분2;

	public decimal v버스포화교통량1;

	public decimal v버스포화교통량2;

	public decimal v차로군교통량비_yi_1;

	public decimal v차로군교통량비_yi_2;

	public decimal v차로군교통량비_yi_3;

	public decimal v버스차로군교통량비_yi_1;

	public decimal v버스차로군교통량비_yi_2;

	public decimal v차로군녹색시간비1;

	public decimal v차로군녹색시간비2;

	public decimal v차로군녹색시간비3;

	public decimal v차로군버스녹색시간비1;

	public decimal v차로군버스녹색시간비2;

	public decimal v차로군용량1;

	public decimal v차로군용량2;

	public decimal v차로군용량3;

	public decimal v차로군버스용량1;

	public decimal v차로군버스용량2;

	public decimal v차로군포화도1;

	public decimal v차로군포화도2;

	public decimal v차로군포화도3;

	public decimal v차로군버스포화도1;

	public decimal v차로군버스포화도2;

	public decimal v차로군초기대기차량대수1;

	public decimal v차로군초기대기차량대수2;

	public decimal v차로군초기대기차량대수3;

	public decimal v차로군버스초기대기차량대수1;

	public decimal v차로군버스초기대기차량대수2;

	public string v차로군추가지체유형1;

	public string v차로군추가지체유형2;

	public string v차로군추가지체유형3;

	public string v차로군버스추가지체유형1;

	public string v차로군버스추가지체유형2;

	public decimal v차로군교통량1;

	public decimal v차로군교통량2;

	public decimal v차로군교통량3;

	public decimal v차로군추가지체1;

	public decimal v차로군추가지체2;

	public decimal v차로군추가지체3;

	public decimal v차로군버스추가지체1;

	public decimal v차로군버스추가지체2;

	public bool v동시신호여부;

	public decimal vTVO;

	public decimal v차로군용량감소율1;

	public decimal v차로군용량감소율2;

	public decimal v차로군용량감소율3;

	public string v차로점용유형1;

	public string v차로점용유형2;

	public string v차로점용유형3;

	public decimal v차로군연동계수1;

	public decimal v차로군연동계수2;

	public decimal v차로군연동계수3;

	public decimal v차로군버스연동계수1;

	public decimal v차로군버스연동계수2;

	public decimal v차로군균일지체1;

	public decimal v차로군균일지체2;

	public decimal v차로군균일지체3;

	public decimal v차로군버스균일지체1;

	public decimal v차로군버스균일지체2;

	public decimal v차로군증분지체1;

	public decimal v차로군증분지체2;

	public decimal v차로군증분지체3;

	public decimal v차로군버스증분지체1;

	public decimal v차로군버스증분지체2;

	public decimal v차로군차량당평균제어지체1;

	public decimal v차로군차량당평균제어지체2;

	public decimal v차로군차량당평균제어지체3;

	public decimal v차로군버스당평균제어지체1;

	public decimal v차로군버스당평균제어지체2;

	public string v차로군서비스수준1;

	public string v차로군서비스수준2;

	public string v차로군서비스수준3;

	public string v차로군버스서비스수준1;

	public string v차로군버스서비스수준2;

	public decimal v접근로교통량;

	public decimal v접근로평균제어지체;

	public string v접근로서비스수준;

	public decimal v접근로버스교통량;

	public decimal v접근로버스평균제어지체;

	public string v접근로버스서비스수준;
}
