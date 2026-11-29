using System;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;

namespace KHCM2019.이차로도로;

[Serializable]
public class 이차로도로데이터처리
{
	public const int 구간최대값 = 30;

	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v이차로도로형태;

	public string v도로명;

	public decimal v분석시간대;

	public object v조사일자;

	public object v분석일자;

	public string v분석자명;

	public string v조사자명;

	public string v비고;

	public decimal v설계속도;

	public string v분석유형;

	public decimal v차로폭;

	public decimal v측방여유폭;

	public decimal v총구간길이;

	public decimal v양방향첨두시간교통량;

	public decimal v진행방향교통량비율;

	public decimal v앞지르기금지구간;

	public decimal v중차량비율;

	public decimal vPHF;

	public string v지형;

	public decimal v경사길이;

	public decimal v종단경사;

	public decimal v신호교차로수;

	public string[] v진행방향좌회전전용차로유무 = new string[30];

	public decimal[] v진행방향좌회전교통량 = new decimal[30];

	public decimal[] v진행방향유효녹색시간비 = new decimal[30];

	public decimal[] v진행방향제어지체 = new decimal[30];

	public decimal v진행방향교통량;

	public decimal v총지체율중차량보정계수;

	public decimal v총지체율승용차환산계수;

	public decimal v총지체율진행방향첨두시간환산교통량;

	public decimal v총지체율대향방향첨두시간환산교통량;

	public decimal v통행속도중차량보정계수;

	public decimal v통행속도승용차환산계수;

	public decimal v통행속도진행방향첨두시간환산교통량;

	public decimal v통행속도대향방향첨두시간환산교통량;

	public decimal v일방향최대교통량;

	public decimal v양방향최대교통량;

	public decimal v알파;

	public decimal v베타;

	public decimal v방향별분포및앞지르기금지구간비율에따른보정계수_총지체율;

	public decimal v차로폭및측방여유폭보정계수_총지체율;

	public decimal v총지체율;

	public decimal v자유속도_FFS;

	public decimal v방향별분포및앞지르기금지구간비율에따른보정계수_통행속도;

	public decimal v차로폭및측방여유폭보정계수_통행속도;

	public decimal v통행속도;

	public decimal[] v진행방향교통량_교차로 = new decimal[30];

	public decimal[] v진행방향좌회전전용차로유무_LB = new decimal[30];

	public decimal[] v진행방향좌회전비율 = new decimal[30];

	public decimal[] v진행방향교통량분포비율 = new decimal[30];

	public decimal[] v신호교차로상류부영향권길이 = new decimal[30];

	public decimal[] v신호교차로영향권길이 = new decimal[30];

	public decimal[] v평균통행속도_교차로 = new decimal[30];

	public decimal[] v지체율_교차로 = new decimal[30];

	public decimal v신호교차로영향권길이합;

	public decimal v신호교차로통행속도합;

	public decimal v신호교차로지체율합;

	public decimal v구간유형1총지체율;

	public decimal v구간유형1통행속도;

	public decimal v총지체율_전체구간;

	public string v총지체율서비스수준;

	public decimal v평균통행속도_전체구간;

	public string v평균통행속도서비스수준;

	public decimal v2자유속도;

	public decimal v2양방향첨두시간교통량;

	public decimal v2진행방향교통량비율;

	public decimal v2중차량비율;

	public decimal v2PHF;

	public string v2지형;

	public decimal v2경사길이;

	public decimal v2종단경사;

	public decimal v221차로도로상류부길이_L_up_m;

	public decimal v221차로폭_상류부_L_up_m;

	public decimal v221측방여유폭_상류부_L_up_m;

	public decimal v221앞지르기차로구간길이_L_pl_m;

	public decimal v221차로폭_앞지르기차로_L_pl_m;

	public decimal v221측방여유폭_앞지르기차로_L_pl_m;

	public decimal v221차로도로하류부길이_L_dn_m;

	public decimal v221차로폭_하류부_L_dn_m;

	public decimal v221측방여유폭_하류부_L_dn_m;

	public decimal v2진행방향교통량;

	public decimal v2대향방향교통량;

	public decimal v2진행방향중차량보정계수;

	public decimal v2진행방향승용차환산계수;

	public decimal v2진행방향첨두시간환산교통량;

	public decimal v2대향방향중차량보정계수;

	public decimal v2대향방향승용차환산계수;

	public decimal v2대향방향첨두시간환산교통량;

	public decimal v2앞지르기금지구간;

	public decimal v2상류부진행방향알파;

	public decimal v2상류부진행방향베타;

	public decimal v2상류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD;

	public decimal v2상류부진행방향차로폭및측방여유폭보정계수_f_wD;

	public decimal v2상류부진행방향총지체율;

	public decimal v2상류부대향방향알파;

	public decimal v2상류부대향방향베타;

	public decimal v2상류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD;

	public decimal v2상류부대향방향차로폭및측방여유폭보정계수_f_wD;

	public decimal v2상류부대향방향총지체율;

	public decimal v2하류부진행방향알파;

	public decimal v2하류부진행방향베타;

	public decimal v2하류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD;

	public decimal v2하류부진행방향차로폭및측방여유폭보정계수_f_wD;

	public decimal v2하류부진행방향총지체율;

	public decimal v2하류부대향방향알파;

	public decimal v2하류부대향방향베타;

	public decimal v2하류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD;

	public decimal v2하류부대향방향차로폭및측방여유폭보정계수_f_wD;

	public decimal v2하류부대향방향총지체율;

	public decimal v2진행방향21차로도로상류부길이;

	public decimal v2진행방향앞지르기차로구간길이;

	public decimal v2진행방향21차로도로하류부길이;

	public decimal v2진행방향21차로앞지르기차로구간의총지체율보정계수_f_pl;

	public decimal v2진행방향상류부차로폭및측방여유폭보정계수_f_Wd_up;

	public decimal v2진행방향앞지르기차로폭및측방여유폭보정계수_f_Wd_pl;

	public decimal v2진행방향하류부차로폭및측방여유폭보정계수_f_Wd_dn;

	public decimal v2진행방향총지체율;

	public decimal v2대향방향21차로도로상류부길이;

	public decimal v2대향방향앞지르기차로구간길이;

	public decimal v2대향방향21차로도로하류부길이;

	public decimal v2대향방향21차로앞지르기차로구간의총지체율보정계수_f_pl;

	public decimal v2대향방향상류부차로폭및측방여유폭보정계수_f_Wd_up;

	public decimal v2대향방향앞지르기차로폭및측방여유폭보정계수_f_Wd_pl;

	public decimal v2대향방향하류부차로폭및측방여유폭보정계수_f_Wd_dn;

	public decimal v2대향방향총지체율;

	public decimal v221차로도로전체구간총지체율;

	public string v221차로도로총지체율서비스수준;

	public decimal v2상류부진행방향자유속도;

	public decimal v2상류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS;

	public decimal v2상류부진행방향차로폭및측방여유폭보정계수_통행속도_f_wATS;

	public decimal v2상류부진행방향통행속도;

	public decimal v2상류부대향방향자유속도;

	public decimal v2상류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS;

	public decimal v2상류부대향방향차로폭및측방여유폭보정계수_통행속도_f_wATS;

	public decimal v2상류부대향방향통행속도;

	public decimal v2하류부진행방향자유속도;

	public decimal v2하류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS;

	public decimal v2하류부진행방향차로폭및측방여유폭보정계수_통행속도_f_wATS;

	public decimal v2하류부진행방향통행속도;

	public decimal v2하류부대향방향자유속도;

	public decimal v2하류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS;

	public decimal v2하류부대향방향차로폭및측방여유폭보정계수_통행속도_f_wATS;

	public decimal v2하류부대향방향통행속도;

	public decimal v2진행방향21차로앞지르기차로구간의통행속도보정계수_f_Spl;

	public decimal v2진행방향상류부진행방향차로폭및측방여유폭보정계수_f_wATS_up;

	public decimal v2진행방향앞지르기차로폭및측방여유폭보정계수_f_wATS_pl;

	public decimal v2진행방향하류부진행방향차로폭및측방여유폭보정계수_f_wATS_dn;

	public decimal v2진행방향p;

	public decimal v2진행방향q;

	public decimal v2진행방향통행속도;

	public decimal v2대향방향21차로앞지르기차로구간의통행속도보정계수_f_Spl;

	public decimal v2대향방향상류부대향방향차로폭및측방여유폭보정계수_f_wATS_up;

	public decimal v2대향방향앞지르기차로폭및측방여유폭보정계수_f_wATS_pl;

	public decimal v2대향방향하류부대향방향차로폭및측방여유폭보정계수_f_wATS_dn;

	public decimal v2대향방향p;

	public decimal v2대향방향q;

	public decimal v2대향방향통행속도;

	public decimal v221차로도로전체구간통행속도;

	public string v221차로도로평균통행속도서비스수준;

	public void 진행방향교통량산출()
	{
		v진행방향교통량 = v양방향첨두시간교통량 * v진행방향교통량비율 / 100m;
		v진행방향교통량 = Math.Round(v진행방향교통량, 0);
	}

	public void 총지체율중차량보정계수산출()
	{
		if (v지형 == "평지")
		{
			if (v진행방향교통량 > 1000m)
			{
				v총지체율중차량보정계수 = 1m;
			}
			else if (v진행방향교통량 < 100m)
			{
				decimal num = 100m;
				decimal num2 = 100m;
				decimal num3 = 평지총지체율중차량보정계수(num);
				decimal num4 = 평지총지체율중차량보정계수(num2);
				decimal num5 = 100m;
				v총지체율중차량보정계수 = ((num == num2) ? num3 : (num3 + (num5 - num) / (num2 - num) * (num4 - num3)));
			}
			else
			{
				decimal num6 = Math.Truncate(v진행방향교통량 / 100m) * 100m;
				decimal num7 = Math.Ceiling(v진행방향교통량 / 100m) * 100m;
				decimal num8 = 평지총지체율중차량보정계수(num6);
				decimal num9 = 평지총지체율중차량보정계수(num7);
				decimal num10 = v진행방향교통량;
				v총지체율중차량보정계수 = ((num6 == num7) ? num8 : (num8 + (num10 - num6) / (num7 - num6) * (num9 - num8)));
			}
			return;
		}
		if (v지형 == "구릉지")
		{
			if (v진행방향교통량 > 1000m)
			{
				v총지체율중차량보정계수 = 1m;
			}
			else if (v진행방향교통량 < 100m)
			{
				decimal num11 = 100m;
				decimal num12 = 100m;
				decimal num13 = 구릉지총지체율중차량보정계수(num11);
				decimal num14 = 구릉지총지체율중차량보정계수(num12);
				decimal num15 = 100m;
				v총지체율중차량보정계수 = ((num11 == num12) ? num13 : (num13 + (num15 - num11) / (num12 - num11) * (num14 - num13)));
			}
			else
			{
				decimal num16 = Math.Truncate(v진행방향교통량 / 100m) * 100m;
				decimal num17 = Math.Ceiling(v진행방향교통량 / 100m) * 100m;
				decimal num18 = 구릉지총지체율중차량보정계수(num16);
				decimal num19 = 구릉지총지체율중차량보정계수(num17);
				decimal num20 = v진행방향교통량;
				v총지체율중차량보정계수 = ((num16 == num17) ? num18 : (num18 + (num20 - num16) / (num17 - num16) * (num19 - num18)));
			}
			return;
		}
		decimal num21 = Math.Truncate(v종단경사) / 100m;
		decimal num22 = Math.Ceiling(v종단경사) / 100m;
		decimal num23 = v종단경사 / 100m;
		decimal num24 = v경사길이 - 특정경사총지체율중차량보정계수_LOW경사길이(v경사길이);
		decimal num25 = v경사길이 + 특정경사총지체율중차량보정계수_HIGH경사길이(v경사길이);
		decimal num26 = v경사길이;
		decimal num27;
		decimal num28;
		decimal num29;
		if (v진행방향교통량 > 1000m)
		{
			num27 = 1000m;
			num28 = 1000m;
			num29 = 1000m;
		}
		else if (v진행방향교통량 < 100m)
		{
			num27 = 100m;
			num28 = 100m;
			num29 = 100m;
		}
		else
		{
			num27 = Math.Truncate(v진행방향교통량 / 100m) * 100m;
			num28 = Math.Ceiling(v진행방향교통량 / 100m) * 100m;
			num29 = v진행방향교통량;
		}
		decimal num30 = 특정경사총지체율중차량보정계수(num21, num24, num27);
		decimal num31 = 특정경사총지체율중차량보정계수(num21, num24, num28);
		decimal num32 = 특정경사총지체율중차량보정계수(num21, num25, num27);
		decimal num33 = 특정경사총지체율중차량보정계수(num21, num25, num28);
		decimal num34 = ((num25 == num24) ? num30 : (num30 + (num26 - num24) / (num25 - num24) * (num32 - num30)));
		decimal num35 = ((num25 == num24) ? num31 : (num31 + (num26 - num24) / (num25 - num24) * (num33 - num31)));
		decimal num36 = ((num28 == num27) ? num34 : (num34 + (num29 - num27) / (num28 - num27) * (num35 - num34)));
		decimal num37 = 특정경사총지체율중차량보정계수(num22, num24, num27);
		decimal num38 = 특정경사총지체율중차량보정계수(num22, num24, num28);
		decimal num39 = 특정경사총지체율중차량보정계수(num22, num25, num27);
		decimal num40 = 특정경사총지체율중차량보정계수(num22, num25, num28);
		decimal num41 = ((num25 == num24) ? num37 : (num37 + (num26 - num24) / (num25 - num24) * (num39 - num37)));
		decimal num42 = ((num25 == num24) ? num38 : (num38 + (num26 - num24) / (num25 - num24) * (num40 - num38)));
		decimal num43 = ((num28 == num27) ? num41 : (num41 + (num29 - num27) / (num28 - num27) * (num42 - num41)));
		v총지체율중차량보정계수 = ((num21 == num22) ? num36 : (num36 + (num23 - num21) / (num22 - num21) * (num43 - num36)));
	}

	public void 통행속도중차량보정계수산출()
	{
		if (v지형 == "평지")
		{
			if (v진행방향교통량 > 1000m)
			{
				v통행속도중차량보정계수 = 1m;
			}
			else if (v진행방향교통량 < 100m)
			{
				decimal num = 100m;
				decimal num2 = 100m;
				decimal num3 = 평지통행속도중차량보정계수(num);
				decimal num4 = 평지통행속도중차량보정계수(num2);
				decimal num5 = 100m;
				v통행속도중차량보정계수 = ((num == num2) ? num3 : (num3 + (num5 - num) / (num2 - num) * (num4 - num3)));
			}
			else
			{
				decimal num6 = Math.Truncate(v진행방향교통량 / 100m) * 100m;
				decimal num7 = Math.Ceiling(v진행방향교통량 / 100m) * 100m;
				decimal num8 = 평지통행속도중차량보정계수(num6);
				decimal num9 = 평지통행속도중차량보정계수(num7);
				decimal num10 = v진행방향교통량;
				v통행속도중차량보정계수 = ((num6 == num7) ? num8 : (num8 + (num10 - num6) / (num7 - num6) * (num9 - num8)));
			}
			return;
		}
		if (v지형 == "구릉지")
		{
			if (v진행방향교통량 > 1000m)
			{
				v통행속도중차량보정계수 = 1m;
			}
			else if (v진행방향교통량 < 100m)
			{
				decimal num11 = 100m;
				decimal num12 = 100m;
				decimal num13 = 구릉지통행속도중차량보정계수(num11);
				decimal num14 = 구릉지통행속도중차량보정계수(num12);
				decimal num15 = 100m;
				v통행속도중차량보정계수 = ((num11 == num12) ? num13 : (num13 + (num15 - num11) / (num12 - num11) * (num14 - num13)));
			}
			else
			{
				decimal num16 = Math.Truncate(v진행방향교통량 / 100m) * 100m;
				decimal num17 = Math.Ceiling(v진행방향교통량 / 100m) * 100m;
				decimal num18 = 구릉지통행속도중차량보정계수(num16);
				decimal num19 = 구릉지통행속도중차량보정계수(num17);
				decimal num20 = v진행방향교통량;
				v통행속도중차량보정계수 = ((num16 == num17) ? num18 : (num18 + (num20 - num16) / (num17 - num16) * (num19 - num18)));
			}
			return;
		}
		decimal num21 = Math.Truncate(v종단경사) / 100m;
		decimal num22 = Math.Ceiling(v종단경사) / 100m;
		decimal num23 = v종단경사 / 100m;
		decimal num24 = v경사길이 - 특정경사통행속도중차량보정계수_LOW경사길이(v경사길이);
		decimal num25 = v경사길이 + 특정경사통행속도중차량보정계수_HIGH경사길이(v경사길이);
		decimal num26 = v경사길이;
		decimal num27;
		decimal num28;
		decimal num29;
		if (v진행방향교통량 > 1000m)
		{
			num27 = 1000m;
			num28 = 1000m;
			num29 = 1000m;
		}
		else if (v진행방향교통량 < 100m)
		{
			num27 = 100m;
			num28 = 100m;
			num29 = 100m;
		}
		else
		{
			num27 = Math.Truncate(v진행방향교통량 / 100m) * 100m;
			num28 = Math.Ceiling(v진행방향교통량 / 100m) * 100m;
			num29 = v진행방향교통량;
		}
		decimal num30 = 특정경사통행속도중차량보정계수(num21, num24, num27);
		decimal num31 = 특정경사통행속도중차량보정계수(num21, num24, num28);
		decimal num32 = 특정경사통행속도중차량보정계수(num21, num25, num27);
		decimal num33 = 특정경사통행속도중차량보정계수(num21, num25, num28);
		decimal num34 = ((num25 == num24) ? num30 : (num30 + (num26 - num24) / (num25 - num24) * (num32 - num30)));
		decimal num35 = ((num25 == num24) ? num31 : (num31 + (num26 - num24) / (num25 - num24) * (num33 - num31)));
		decimal num36 = ((num28 == num27) ? num34 : (num34 + (num29 - num27) / (num28 - num27) * (num35 - num34)));
		decimal num37 = 특정경사통행속도중차량보정계수(num22, num24, num27);
		decimal num38 = 특정경사통행속도중차량보정계수(num22, num24, num28);
		decimal num39 = 특정경사통행속도중차량보정계수(num22, num25, num27);
		decimal num40 = 특정경사통행속도중차량보정계수(num22, num25, num28);
		decimal num41 = ((num25 == num24) ? num37 : (num37 + (num26 - num24) / (num25 - num24) * (num39 - num37)));
		decimal num42 = ((num25 == num24) ? num38 : (num38 + (num26 - num24) / (num25 - num24) * (num40 - num38)));
		decimal num43 = ((num28 == num27) ? num41 : (num41 + (num29 - num27) / (num28 - num27) * (num42 - num41)));
		v통행속도중차량보정계수 = ((num21 == num22) ? num36 : (num36 + (num23 - num21) / (num22 - num21) * (num43 - num36)));
	}

	public void 승용차환산교통량산출()
	{
		v총지체율승용차환산계수 = 1m / (1m + v중차량비율 / 100m * (v총지체율중차량보정계수 - 1m));
		v총지체율진행방향첨두시간환산교통량 = v진행방향교통량 / (vPHF * v총지체율승용차환산계수);
		v총지체율진행방향첨두시간환산교통량 = Math.Round(v총지체율진행방향첨두시간환산교통량, 0);
		v총지체율대향방향첨두시간환산교통량 = v총지체율진행방향첨두시간환산교통량 * 100m / v진행방향교통량비율 - v총지체율진행방향첨두시간환산교통량;
		v총지체율대향방향첨두시간환산교통량 = Math.Round(v총지체율대향방향첨두시간환산교통량, 0);
		v통행속도승용차환산계수 = 1m / (1m + v중차량비율 / 100m * (v통행속도중차량보정계수 - 1m));
		v통행속도진행방향첨두시간환산교통량 = v진행방향교통량 / (vPHF * v통행속도승용차환산계수);
		v통행속도진행방향첨두시간환산교통량 = Math.Round(v통행속도진행방향첨두시간환산교통량, 0);
		v통행속도대향방향첨두시간환산교통량 = v통행속도진행방향첨두시간환산교통량 * 100m / v진행방향교통량비율 - v통행속도진행방향첨두시간환산교통량;
		v통행속도대향방향첨두시간환산교통량 = Math.Round(v통행속도대향방향첨두시간환산교통량, 0);
		v총지체율승용차환산계수 = Math.Round(v총지체율승용차환산계수, 2);
		v통행속도승용차환산계수 = Math.Round(v통행속도승용차환산계수, 2);
	}

	public void 용량확인()
	{
		v일방향최대교통량 = Math.Max(Math.Max(v총지체율진행방향첨두시간환산교통량, v총지체율대향방향첨두시간환산교통량), Math.Max(v통행속도진행방향첨두시간환산교통량, v통행속도대향방향첨두시간환산교통량));
		v양방향최대교통량 = Math.Max(v총지체율진행방향첨두시간환산교통량 + v총지체율대향방향첨두시간환산교통량, v통행속도진행방향첨두시간환산교통량 + v통행속도대향방향첨두시간환산교통량);
	}

	public void 총지체율산출()
	{
		v알파 = 매개변수a(v총지체율대향방향첨두시간환산교통량);
		v베타 = 매개변수b(v총지체율대향방향첨두시간환산교통량);
		decimal num;
		decimal num2;
		decimal num3;
		if (v총지체율진행방향첨두시간환산교통량 < 200m)
		{
			num = 200m;
			num2 = 200m;
			num3 = 200m;
		}
		else if (v총지체율진행방향첨두시간환산교통량 > 1600m)
		{
			num = 1600m;
			num2 = 1600m;
			num3 = 1600m;
		}
		else
		{
			num = v총지체율진행방향첨두시간환산교통량 - 총지체율앞지르기구간보정계수_LOW일방향교통량(v총지체율진행방향첨두시간환산교통량);
			num2 = v총지체율진행방향첨두시간환산교통량 + 총지체율앞지르기구간보정계수_HIGH일방향교통량(v총지체율진행방향첨두시간환산교통량);
			num3 = v총지체율진행방향첨두시간환산교통량;
		}
		decimal num4;
		decimal num5;
		decimal num6;
		if (v총지체율대향방향첨두시간환산교통량 < 200m)
		{
			num4 = 200m;
			num5 = 200m;
			num6 = 200m;
		}
		else if (v총지체율대향방향첨두시간환산교통량 > 1600m)
		{
			num4 = 1600m;
			num5 = 1600m;
			num6 = 1600m;
		}
		else
		{
			num4 = v총지체율대향방향첨두시간환산교통량 - 총지체율앞지르기구간보정계수_LOW대향교통량(v총지체율대향방향첨두시간환산교통량);
			num5 = v총지체율대향방향첨두시간환산교통량 + 총지체율앞지르기구간보정계수_HIGH대향교통량(v총지체율대향방향첨두시간환산교통량);
			num6 = v총지체율대향방향첨두시간환산교통량;
		}
		decimal num7;
		decimal num8;
		decimal num9;
		if (v앞지르기금지구간 < 2m)
		{
			num7 = 0.2m;
			num8 = 0.2m;
			num9 = 0.2m;
		}
		else
		{
			num7 = v앞지르기금지구간 / 100m - 총지체율앞지르기구간보정계수_LOW앞지르기금지구간비율(v앞지르기금지구간 / 100m);
			num8 = v앞지르기금지구간 / 100m + 총지체율앞지르기구간보정계수_HIGH앞지르기금지구간비율(v앞지르기금지구간 / 100m);
			num9 = v앞지르기금지구간 / 100m;
		}
		decimal num10 = 총지체율앞지르기구간보정계수(num, num4, num7);
		decimal num11 = 총지체율앞지르기구간보정계수(num, num4, num8);
		decimal num12 = 총지체율앞지르기구간보정계수(num, num5, num7);
		decimal num13 = 총지체율앞지르기구간보정계수(num, num5, num8);
		decimal num14 = ((num5 == num4) ? num10 : (num10 + (num6 - num4) / (num5 - num4) * (num12 - num10)));
		decimal num15 = ((num5 == num4) ? num11 : (num11 + (num6 - num4) / (num5 - num4) * (num13 - num11)));
		decimal num16 = ((num8 == num7) ? num14 : (num14 + (num9 - num7) / (num8 - num7) * (num15 - num14)));
		decimal num17 = 총지체율앞지르기구간보정계수(num2, num4, num7);
		decimal num18 = 총지체율앞지르기구간보정계수(num2, num4, num8);
		decimal num19 = 총지체율앞지르기구간보정계수(num2, num5, num7);
		decimal num20 = 총지체율앞지르기구간보정계수(num2, num5, num8);
		decimal num21 = ((num5 == num4) ? num17 : (num17 + (num6 - num4) / (num5 - num4) * (num19 - num17)));
		decimal num22 = ((num5 == num4) ? num18 : (num18 + (num6 - num4) / (num5 - num4) * (num20 - num18)));
		decimal num23 = ((num8 == num7) ? num21 : (num21 + (num9 - num7) / (num8 - num7) * (num22 - num21)));
		v방향별분포및앞지르기금지구간비율에따른보정계수_총지체율 = ((num2 == num) ? num16 : (num16 + (num3 - num) / (num2 - num) * (num23 - num16)));
		v방향별분포및앞지르기금지구간비율에따른보정계수_총지체율 = Math.Round(v방향별분포및앞지르기금지구간비율에따른보정계수_총지체율, 3);
		v차로폭및측방여유폭보정계수_총지체율 = 총지체율차로폭및측방여유폭보정계수(v차로폭, v측방여유폭);
		v총지체율 = 100m * (1m - (decimal)Math.Exp((double)v알파 * Math.Pow((double)v총지체율진행방향첨두시간환산교통량, (double)v베타))) + v방향별분포및앞지르기금지구간비율에따른보정계수_총지체율 + v차로폭및측방여유폭보정계수_총지체율;
		v총지체율 = Math.Round(v총지체율, 2);
	}

	public void 통행속도산출()
	{
		v자유속도_FFS = v설계속도;
		decimal num;
		decimal num2;
		decimal num3;
		if (v통행속도진행방향첨두시간환산교통량 < 100m)
		{
			num = 100m;
			num2 = 100m;
			num3 = 100m;
		}
		else if (v통행속도진행방향첨두시간환산교통량 > 1600m)
		{
			num = 1600m;
			num2 = 1600m;
			num3 = 1600m;
		}
		else
		{
			num = v통행속도진행방향첨두시간환산교통량 - 통행속도앞지르기구간보정계수_LOW일방향교통량(v통행속도진행방향첨두시간환산교통량);
			num2 = v통행속도진행방향첨두시간환산교통량 + 통행속도앞지르기구간보정계수_HIGH일방향교통량(v통행속도진행방향첨두시간환산교통량);
			num3 = v통행속도진행방향첨두시간환산교통량;
		}
		decimal num4;
		decimal num5;
		decimal num6;
		if (v통행속도대향방향첨두시간환산교통량 < 200m)
		{
			num4 = 200m;
			num5 = 200m;
			num6 = 200m;
		}
		else if (v통행속도대향방향첨두시간환산교통량 > 1600m)
		{
			num4 = 1600m;
			num5 = 1600m;
			num6 = 1600m;
		}
		else
		{
			num4 = v통행속도대향방향첨두시간환산교통량 - 통행속도앞지르기구간보정계수_LOW대향교통량(v통행속도대향방향첨두시간환산교통량);
			num5 = v통행속도대향방향첨두시간환산교통량 + 통행속도앞지르기구간보정계수_HIGH대향교통량(v통행속도대향방향첨두시간환산교통량);
			num6 = v통행속도대향방향첨두시간환산교통량;
		}
		decimal num7;
		decimal num8;
		decimal num9;
		if (v앞지르기금지구간 < 2m)
		{
			num7 = 0.2m;
			num8 = 0.2m;
			num9 = 0.2m;
		}
		else
		{
			num7 = v앞지르기금지구간 / 100m - 통행속도앞지르기구간보정계수_LOW앞지르기금지구간비율(v앞지르기금지구간 / 100m);
			num8 = v앞지르기금지구간 / 100m + 통행속도앞지르기구간보정계수_HIGH앞지르기금지구간비율(v앞지르기금지구간 / 100m);
			num9 = v앞지르기금지구간 / 100m;
		}
		decimal num10 = 통행속도앞지르기구간보정계수(num, num4, num7);
		decimal num11 = 통행속도앞지르기구간보정계수(num, num4, num8);
		decimal num12 = 통행속도앞지르기구간보정계수(num, num5, num7);
		decimal num13 = 통행속도앞지르기구간보정계수(num, num5, num8);
		decimal num14 = ((num5 == num4) ? num10 : (num10 + (num6 - num4) / (num5 - num4) * (num12 - num10)));
		decimal num15 = ((num5 == num4) ? num11 : (num11 + (num6 - num4) / (num5 - num4) * (num13 - num11)));
		decimal num16 = ((num8 == num7) ? num14 : (num14 + (num9 - num7) / (num8 - num7) * (num15 - num14)));
		decimal num17 = 통행속도앞지르기구간보정계수(num2, num4, num7);
		decimal num18 = 통행속도앞지르기구간보정계수(num2, num4, num8);
		decimal num19 = 통행속도앞지르기구간보정계수(num2, num5, num7);
		decimal num20 = 통행속도앞지르기구간보정계수(num2, num5, num8);
		decimal num21 = ((num5 == num4) ? num17 : (num17 + (num6 - num4) / (num5 - num4) * (num19 - num17)));
		decimal num22 = ((num5 == num4) ? num18 : (num18 + (num6 - num4) / (num5 - num4) * (num20 - num18)));
		decimal num23 = ((num8 == num7) ? num21 : (num21 + (num9 - num7) / (num8 - num7) * (num22 - num21)));
		v방향별분포및앞지르기금지구간비율에따른보정계수_통행속도 = ((num == num2) ? num16 : (num16 + (num3 - num) / (num2 - num) * (num23 - num16)));
		v방향별분포및앞지르기금지구간비율에따른보정계수_통행속도 = Math.Round(v방향별분포및앞지르기금지구간비율에따른보정계수_통행속도, 2);
		v차로폭및측방여유폭보정계수_통행속도 = 통행속도차로폭및측방여유폭보정계수(v차로폭, v측방여유폭);
		v통행속도 = v자유속도_FFS - 0.0132m * v통행속도진행방향첨두시간환산교통량 - 0.0037m * v통행속도대향방향첨두시간환산교통량 - v방향별분포및앞지르기금지구간비율에따른보정계수_통행속도 - v차로폭및측방여유폭보정계수_통행속도;
		v통행속도 = Math.Round(v통행속도, 2);
	}

	public void 구간유형2분석값산출()
	{
		if (!(v분석유형 == "유형2") || !(v신호교차로수 > 0m))
		{
			return;
		}
		for (int i = 0; (decimal)i < v신호교차로수; i++)
		{
			v진행방향교통량_교차로[i] = v진행방향교통량;
			if (v진행방향좌회전전용차로유무[i] == "있음")
			{
				v진행방향좌회전전용차로유무_LB[i] = 1m;
			}
			else
			{
				v진행방향좌회전전용차로유무_LB[i] = default(decimal);
			}
			v진행방향좌회전비율[i] = v진행방향좌회전교통량[i] / v진행방향교통량_교차로[i];
			v진행방향좌회전비율[i] = Math.Round(v진행방향좌회전비율[i], 2);
			v진행방향교통량분포비율[i] = v진행방향교통량_교차로[i] / v양방향첨두시간교통량;
			v신호교차로상류부영향권길이[i] = 242m + 74m * (v진행방향교통량_교차로[i] / 100m) - 102m * v진행방향좌회전전용차로유무_LB[i] - 70m * (v진행방향교통량_교차로[i] / 100m * v진행방향유효녹색시간비[i]) + 152m * (v진행방향교통량_교차로[i] / 100m * v진행방향좌회전비율[i] * v진행방향교통량분포비율[i]);
			v신호교차로상류부영향권길이[i] = Math.Round(v신호교차로상류부영향권길이[i], 2);
			v신호교차로영향권길이[i] = (v신호교차로상류부영향권길이[i] + 100m) / 1000m;
			v신호교차로영향권길이[i] = Math.Round(v신호교차로영향권길이[i], 2);
			v평균통행속도_교차로[i] = 3.6m * v신호교차로영향권길이[i] * 1000m / (v진행방향제어지체[i] + 3.6m * (v신호교차로영향권길이[i] * 1000m / v통행속도));
			v평균통행속도_교차로[i] = Math.Round(v평균통행속도_교차로[i], 2);
			v지체율_교차로[i] = v진행방향제어지체[i] / (3.6m * (v신호교차로영향권길이[i] * 1000m / v통행속도)) * 100m;
			v지체율_교차로[i] = Math.Round(v지체율_교차로[i], 2);
		}
	}

	public void 전체구간총지체율및평균통행속도산출및서비스수준산정()
	{
		if (v분석유형 == "유형1")
		{
			v구간유형1총지체율 = v총지체율;
			v구간유형1통행속도 = v통행속도;
			v총지체율_전체구간 = v구간유형1총지체율;
			v총지체율서비스수준 = 총지체율서비스수준(v설계속도, v총지체율_전체구간);
			v평균통행속도_전체구간 = v구간유형1통행속도;
			v평균통행속도서비스수준 = 통행속도서비스수준(v설계속도, v평균통행속도_전체구간);
		}
		else
		{
			if (!(v분석유형 == "유형2"))
			{
				return;
			}
			if (v신호교차로수 > 0m)
			{
				v신호교차로영향권길이합 = default(decimal);
				v신호교차로통행속도합 = default(decimal);
				v신호교차로지체율합 = default(decimal);
				v구간유형1총지체율 = default(decimal);
				v구간유형1통행속도 = default(decimal);
				for (int i = 0; (decimal)i < v신호교차로수; i++)
				{
					v신호교차로영향권길이합 += v신호교차로영향권길이[i];
					v신호교차로통행속도합 += v신호교차로영향권길이[i] / v평균통행속도_교차로[i];
					v신호교차로지체율합 += v지체율_교차로[i] * (v신호교차로영향권길이[i] / v총구간길이);
				}
			}
			v구간유형1총지체율 = v총지체율 * (v총구간길이 - v신호교차로영향권길이합) / v총구간길이;
			v구간유형1총지체율 = Math.Round(v구간유형1총지체율, 2);
			v구간유형1통행속도 = (v총구간길이 - v신호교차로영향권길이합) / v통행속도;
			v구간유형1통행속도 = Math.Round(v구간유형1통행속도, 2);
			v총지체율_전체구간 = v구간유형1총지체율 + v신호교차로지체율합;
			v총지체율_전체구간 = Math.Round(v총지체율_전체구간, 2);
			v총지체율서비스수준 = 총지체율서비스수준(v설계속도, v총지체율_전체구간);
			v평균통행속도_전체구간 = v총구간길이 / (v구간유형1통행속도 + v신호교차로통행속도합);
			v평균통행속도_전체구간 = Math.Round(v평균통행속도_전체구간, 2);
			v평균통행속도서비스수준 = 통행속도서비스수준(v설계속도, v평균통행속도_전체구간);
		}
	}

	public void 첨두시간환산교통량산출2()
	{
		v2진행방향교통량 = v2양방향첨두시간교통량 * (v2진행방향교통량비율 / 100m);
		v2진행방향교통량 = Math.Round(v2진행방향교통량, 0);
		v2대향방향교통량 = v2양방향첨두시간교통량 - v2진행방향교통량;
		v2대향방향교통량 = Math.Round(v2대향방향교통량, 0);
	}

	public void 진행방향중차량보정계수산출2()
	{
		if (v2지형 == "평지")
		{
			if (v2진행방향교통량 > 1000m)
			{
				v2진행방향중차량보정계수 = 1m;
			}
			else if (v2진행방향교통량 < 100m)
			{
				decimal num = 100m;
				decimal num2 = 100m;
				decimal num3 = 평지통행속도중차량보정계수(num);
				decimal num4 = 평지통행속도중차량보정계수(num2);
				decimal num5 = 100m;
				v2진행방향중차량보정계수 = ((num == num2) ? num3 : (num3 + (num5 - num) / (num2 - num) * (num4 - num3)));
			}
			else
			{
				decimal num6 = Math.Truncate(v2진행방향교통량 / 100m) * 100m;
				decimal num7 = Math.Ceiling(v2진행방향교통량 / 100m) * 100m;
				decimal num8 = 평지통행속도중차량보정계수(num6);
				decimal num9 = 평지통행속도중차량보정계수(num7);
				decimal num10 = v2진행방향교통량;
				v2진행방향중차량보정계수 = ((num6 == num7) ? num8 : (num8 + (num10 - num6) / (num7 - num6) * (num9 - num8)));
			}
		}
		else if (v2지형 == "구릉지")
		{
			if (v2진행방향교통량 > 1000m)
			{
				v2진행방향중차량보정계수 = 1m;
			}
			else if (v2진행방향교통량 < 100m)
			{
				decimal num11 = 100m;
				decimal num12 = 100m;
				decimal num13 = 구릉지통행속도중차량보정계수(num11);
				decimal num14 = 구릉지통행속도중차량보정계수(num12);
				decimal num15 = 100m;
				v2진행방향중차량보정계수 = ((num11 == num12) ? num13 : (num13 + (num15 - num11) / (num12 - num11) * (num14 - num13)));
			}
			else
			{
				decimal num16 = Math.Truncate(v2진행방향교통량 / 100m) * 100m;
				decimal num17 = Math.Ceiling(v2진행방향교통량 / 100m) * 100m;
				decimal num18 = 구릉지통행속도중차량보정계수(num16);
				decimal num19 = 구릉지통행속도중차량보정계수(num17);
				decimal num20 = v2진행방향교통량;
				v2진행방향중차량보정계수 = ((num16 == num17) ? num18 : (num18 + (num20 - num16) / (num17 - num16) * (num19 - num18)));
			}
		}
		else
		{
			decimal num21 = Math.Truncate(v2종단경사) / 100m;
			decimal num22 = Math.Ceiling(v2종단경사) / 100m;
			decimal num23 = v2종단경사 / 100m;
			decimal num24 = v2경사길이 - 특정경사통행속도중차량보정계수_LOW경사길이(v2경사길이);
			decimal num25 = v2경사길이 + 특정경사통행속도중차량보정계수_HIGH경사길이(v2경사길이);
			decimal num26 = v2경사길이;
			decimal num27;
			decimal num28;
			decimal num29;
			if (v2진행방향교통량 > 1000m)
			{
				num27 = 1000m;
				num28 = 1000m;
				num29 = 1000m;
			}
			else if (v2진행방향교통량 < 100m)
			{
				num27 = 100m;
				num28 = 100m;
				num29 = 100m;
			}
			else
			{
				num27 = Math.Truncate(v2진행방향교통량 / 100m) * 100m;
				num28 = Math.Ceiling(v2진행방향교통량 / 100m) * 100m;
				num29 = v2진행방향교통량;
			}
			decimal num30 = 특정경사통행속도중차량보정계수(num21, num24, num27);
			decimal num31 = 특정경사통행속도중차량보정계수(num21, num24, num28);
			decimal num32 = 특정경사통행속도중차량보정계수(num21, num25, num27);
			decimal num33 = 특정경사통행속도중차량보정계수(num21, num25, num28);
			decimal num34 = ((num25 == num24) ? num30 : (num30 + (num26 - num24) / (num25 - num24) * (num32 - num30)));
			decimal num35 = ((num25 == num24) ? num31 : (num31 + (num26 - num24) / (num25 - num24) * (num33 - num31)));
			decimal num36 = ((num28 == num27) ? num34 : (num34 + (num29 - num27) / (num28 - num27) * (num35 - num34)));
			decimal num37 = 특정경사통행속도중차량보정계수(num22, num24, num27);
			decimal num38 = 특정경사통행속도중차량보정계수(num22, num24, num28);
			decimal num39 = 특정경사통행속도중차량보정계수(num22, num25, num27);
			decimal num40 = 특정경사통행속도중차량보정계수(num22, num25, num28);
			decimal num41 = ((num25 == num24) ? num37 : (num37 + (num26 - num24) / (num25 - num24) * (num39 - num37)));
			decimal num42 = ((num25 == num24) ? num38 : (num38 + (num26 - num24) / (num25 - num24) * (num40 - num38)));
			decimal num43 = ((num28 == num27) ? num41 : (num41 + (num29 - num27) / (num28 - num27) * (num42 - num41)));
			v2진행방향중차량보정계수 = ((num21 == num22) ? num36 : (num36 + (num23 - num21) / (num22 - num21) * (num43 - num36)));
		}
		v2진행방향중차량보정계수 = Math.Round(v2진행방향중차량보정계수, 2);
	}

	public void 진행방향승용차환산계수및첨두시간환산교통량산출()
	{
		v2진행방향승용차환산계수 = 1m / (1m + v2중차량비율 / 100m * (v2진행방향중차량보정계수 - 1m));
		v2진행방향승용차환산계수 = Math.Round(v2진행방향승용차환산계수, 2);
		v2진행방향첨두시간환산교통량 = v2진행방향교통량 / (v2PHF * v2진행방향승용차환산계수);
		v2진행방향첨두시간환산교통량 = Math.Round(v2진행방향첨두시간환산교통량, 0);
	}

	public void 대향방향중차량보정계수산출2()
	{
		if (v2지형 == "평지")
		{
			if (v2대향방향교통량 > 1000m)
			{
				v2대향방향중차량보정계수 = 1m;
			}
			else if (v2대향방향교통량 < 100m)
			{
				decimal num = 100m;
				decimal num2 = 100m;
				decimal num3 = 평지통행속도중차량보정계수(num);
				decimal num4 = 평지통행속도중차량보정계수(num2);
				decimal num5 = 100m;
				v2대향방향중차량보정계수 = ((num == num2) ? num3 : (num3 + (num5 - num) / (num2 - num) * (num4 - num3)));
			}
			else
			{
				decimal num6 = Math.Truncate(v2대향방향교통량 / 100m) * 100m;
				decimal num7 = Math.Ceiling(v2대향방향교통량 / 100m) * 100m;
				decimal num8 = 평지통행속도중차량보정계수(num6);
				decimal num9 = 평지통행속도중차량보정계수(num7);
				decimal num10 = v2대향방향교통량;
				v2대향방향중차량보정계수 = ((num6 == num7) ? num8 : (num8 + (num10 - num6) / (num7 - num6) * (num9 - num8)));
			}
		}
		else if (v2지형 == "구릉지")
		{
			if (v2대향방향교통량 > 1000m)
			{
				v2대향방향중차량보정계수 = 1m;
			}
			else if (v2대향방향교통량 < 100m)
			{
				decimal num11 = 100m;
				decimal num12 = 100m;
				decimal num13 = 구릉지통행속도중차량보정계수(num11);
				decimal num14 = 구릉지통행속도중차량보정계수(num12);
				decimal num15 = 100m;
				v2대향방향중차량보정계수 = ((num11 == num12) ? num13 : (num13 + (num15 - num11) / (num12 - num11) * (num14 - num13)));
			}
			else
			{
				decimal num16 = Math.Truncate(v2대향방향교통량 / 100m) * 100m;
				decimal num17 = Math.Ceiling(v2대향방향교통량 / 100m) * 100m;
				decimal num18 = 구릉지통행속도중차량보정계수(num16);
				decimal num19 = 구릉지통행속도중차량보정계수(num17);
				decimal num20 = v2대향방향교통량;
				v2대향방향중차량보정계수 = ((num16 == num17) ? num18 : (num18 + (num20 - num16) / (num17 - num16) * (num19 - num18)));
			}
		}
		else
		{
			decimal num21 = Math.Truncate(v2종단경사) / 100m;
			decimal num22 = Math.Ceiling(v2종단경사) / 100m;
			decimal num23 = v2종단경사 / 100m;
			decimal num24 = v2경사길이 - 특정경사통행속도중차량보정계수_LOW경사길이(v2경사길이);
			decimal num25 = v2경사길이 + 특정경사통행속도중차량보정계수_HIGH경사길이(v2경사길이);
			decimal num26 = v2경사길이;
			decimal num27;
			decimal num28;
			decimal num29;
			if (v2대향방향교통량 > 1000m)
			{
				num27 = 1000m;
				num28 = 1000m;
				num29 = 1000m;
			}
			else if (v2대향방향교통량 < 100m)
			{
				num27 = 100m;
				num28 = 100m;
				num29 = 100m;
			}
			else
			{
				num27 = Math.Truncate(v2대향방향교통량 / 100m) * 100m;
				num28 = Math.Ceiling(v2대향방향교통량 / 100m) * 100m;
				num29 = v2대향방향교통량;
			}
			decimal num30 = 특정경사통행속도중차량보정계수(num21, num24, num27);
			decimal num31 = 특정경사통행속도중차량보정계수(num21, num24, num28);
			decimal num32 = 특정경사통행속도중차량보정계수(num21, num25, num27);
			decimal num33 = 특정경사통행속도중차량보정계수(num21, num25, num28);
			decimal num34 = ((num25 == num24) ? num30 : (num30 + (num26 - num24) / (num25 - num24) * (num32 - num30)));
			decimal num35 = ((num25 == num24) ? num31 : (num31 + (num26 - num24) / (num25 - num24) * (num33 - num31)));
			decimal num36 = ((num28 == num27) ? num34 : (num34 + (num29 - num27) / (num28 - num27) * (num35 - num34)));
			decimal num37 = 특정경사통행속도중차량보정계수(num22, num24, num27);
			decimal num38 = 특정경사통행속도중차량보정계수(num22, num24, num28);
			decimal num39 = 특정경사통행속도중차량보정계수(num22, num25, num27);
			decimal num40 = 특정경사통행속도중차량보정계수(num22, num25, num28);
			decimal num41 = ((num25 == num24) ? num37 : (num37 + (num26 - num24) / (num25 - num24) * (num39 - num37)));
			decimal num42 = ((num25 == num24) ? num38 : (num38 + (num26 - num24) / (num25 - num24) * (num40 - num38)));
			decimal num43 = ((num28 == num27) ? num41 : (num41 + (num29 - num27) / (num28 - num27) * (num42 - num41)));
			v2대향방향중차량보정계수 = ((num21 == num22) ? num36 : (num36 + (num23 - num21) / (num22 - num21) * (num43 - num36)));
		}
		v2대향방향중차량보정계수 = Math.Round(v2대향방향중차량보정계수, 2);
	}

	public void 대향방향승용차환산계수및첨두시간환산교통량산출()
	{
		v2대향방향승용차환산계수 = 1m / (1m + v2중차량비율 / 100m * (v2대향방향중차량보정계수 - 1m));
		v2대향방향승용차환산계수 = Math.Round(v2대향방향승용차환산계수, 2);
		v2대향방향첨두시간환산교통량 = v2대향방향교통량 / (v2PHF * v2대향방향승용차환산계수);
		v2대향방향첨두시간환산교통량 = Math.Round(v2대향방향첨두시간환산교통량, 0);
	}

	public void 앞지르기금지구간산출()
	{
		v2앞지르기금지구간 = (v221차로도로상류부길이_L_up_m + v221차로도로하류부길이_L_dn_m) / (v221앞지르기차로구간길이_L_pl_m + v221차로도로상류부길이_L_up_m + v221차로도로하류부길이_L_dn_m) * 100m;
		v2앞지르기금지구간 = Math.Round(v2앞지르기금지구간, 2);
	}

	public void 총지체율상류부진행방향보정계수및지체율산출()
	{
		v2상류부진행방향알파 = 매개변수a(v2대향방향첨두시간환산교통량);
		v2상류부진행방향베타 = 매개변수b(v2대향방향첨두시간환산교통량);
		decimal num;
		decimal num2;
		decimal num3;
		if (v2진행방향첨두시간환산교통량 < 200m)
		{
			num = 200m;
			num2 = 200m;
			num3 = 200m;
		}
		else if (v2진행방향첨두시간환산교통량 > 1600m)
		{
			num = 1600m;
			num2 = 1600m;
			num3 = 1600m;
		}
		else
		{
			num = v2진행방향첨두시간환산교통량 - 총지체율앞지르기구간보정계수_LOW일방향교통량(v2진행방향첨두시간환산교통량);
			num2 = v2진행방향첨두시간환산교통량 + 총지체율앞지르기구간보정계수_HIGH일방향교통량(v2진행방향첨두시간환산교통량);
			num3 = v2진행방향첨두시간환산교통량;
		}
		decimal num4;
		decimal num5;
		decimal num6;
		if (v2대향방향첨두시간환산교통량 < 200m)
		{
			num4 = 200m;
			num5 = 200m;
			num6 = 200m;
		}
		else if (v2대향방향첨두시간환산교통량 > 1600m)
		{
			num4 = 1600m;
			num5 = 1600m;
			num6 = 1600m;
		}
		else
		{
			num4 = v2대향방향첨두시간환산교통량 - 총지체율앞지르기구간보정계수_LOW대향교통량(v2대향방향첨두시간환산교통량);
			num5 = v2대향방향첨두시간환산교통량 + 총지체율앞지르기구간보정계수_HIGH대향교통량(v2대향방향첨두시간환산교통량);
			num6 = v2대향방향첨두시간환산교통량;
		}
		decimal num7;
		decimal num8;
		decimal num9;
		if (v2앞지르기금지구간 < 2m)
		{
			num7 = 0.2m;
			num8 = 0.2m;
			num9 = 0.2m;
		}
		else
		{
			num7 = v2앞지르기금지구간 / 100m - 총지체율앞지르기구간보정계수_LOW앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num8 = v2앞지르기금지구간 / 100m + 총지체율앞지르기구간보정계수_HIGH앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num9 = v2앞지르기금지구간 / 100m;
		}
		decimal num10 = 총지체율앞지르기구간보정계수(num, num4, num7);
		decimal num11 = 총지체율앞지르기구간보정계수(num, num4, num8);
		decimal num12 = 총지체율앞지르기구간보정계수(num, num5, num7);
		decimal num13 = 총지체율앞지르기구간보정계수(num, num5, num8);
		decimal num14 = ((num5 == num4) ? num10 : (num10 + (num6 - num4) / (num5 - num4) * (num12 - num10)));
		decimal num15 = ((num5 == num4) ? num11 : (num11 + (num6 - num4) / (num5 - num4) * (num13 - num11)));
		decimal num16 = ((num8 == num7) ? num14 : (num14 + (num9 - num7) / (num8 - num7) * (num15 - num14)));
		decimal num17 = 총지체율앞지르기구간보정계수(num2, num4, num7);
		decimal num18 = 총지체율앞지르기구간보정계수(num2, num4, num8);
		decimal num19 = 총지체율앞지르기구간보정계수(num2, num5, num7);
		decimal num20 = 총지체율앞지르기구간보정계수(num2, num5, num8);
		decimal num21 = ((num5 == num4) ? num17 : (num17 + (num6 - num4) / (num5 - num4) * (num19 - num17)));
		decimal num22 = ((num5 == num4) ? num18 : (num18 + (num6 - num4) / (num5 - num4) * (num20 - num18)));
		decimal num23 = ((num8 == num7) ? num21 : (num21 + (num9 - num7) / (num8 - num7) * (num22 - num21)));
		v2상류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD = ((num2 == num) ? num16 : (num16 + (num3 - num) / (num2 - num) * (num23 - num16)));
		v2상류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD = Math.Round(v2상류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD, 3);
		v2상류부진행방향차로폭및측방여유폭보정계수_f_wD = 총지체율차로폭및측방여유폭보정계수(v221차로폭_상류부_L_up_m, v221측방여유폭_상류부_L_up_m);
		v2상류부진행방향총지체율 = 100m * (1m - (decimal)Math.Exp((double)v2상류부진행방향알파 * Math.Pow((double)v2진행방향첨두시간환산교통량, (double)v2상류부진행방향베타))) + v2상류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD + v2상류부진행방향차로폭및측방여유폭보정계수_f_wD;
		v2상류부진행방향총지체율 = Math.Round(v2상류부진행방향총지체율, 2);
	}

	public void 총지체율상류부대향방향보정계수및지체율산출()
	{
		v2상류부대향방향알파 = 매개변수a(v2진행방향첨두시간환산교통량);
		v2상류부대향방향베타 = 매개변수b(v2진행방향첨두시간환산교통량);
		decimal num;
		decimal num2;
		decimal num3;
		if (v2대향방향첨두시간환산교통량 < 200m)
		{
			num = 200m;
			num2 = 200m;
			num3 = 200m;
		}
		else if (v2대향방향첨두시간환산교통량 > 1600m)
		{
			num = 1600m;
			num2 = 1600m;
			num3 = 1600m;
		}
		else
		{
			num = v2대향방향첨두시간환산교통량 - 총지체율앞지르기구간보정계수_LOW일방향교통량(v2대향방향첨두시간환산교통량);
			num2 = v2대향방향첨두시간환산교통량 + 총지체율앞지르기구간보정계수_HIGH일방향교통량(v2대향방향첨두시간환산교통량);
			num3 = v2대향방향첨두시간환산교통량;
		}
		decimal num4;
		decimal num5;
		decimal num6;
		if (v2진행방향첨두시간환산교통량 < 200m)
		{
			num4 = 200m;
			num5 = 200m;
			num6 = 200m;
		}
		else if (v2진행방향첨두시간환산교통량 > 1600m)
		{
			num4 = 1600m;
			num5 = 1600m;
			num6 = 1600m;
		}
		else
		{
			num4 = v2진행방향첨두시간환산교통량 - 총지체율앞지르기구간보정계수_LOW대향교통량(v2진행방향첨두시간환산교통량);
			num5 = v2진행방향첨두시간환산교통량 + 총지체율앞지르기구간보정계수_HIGH대향교통량(v2진행방향첨두시간환산교통량);
			num6 = v2진행방향첨두시간환산교통량;
		}
		decimal num7;
		decimal num8;
		decimal num9;
		if (v2앞지르기금지구간 < 2m)
		{
			num7 = 0.2m;
			num8 = 0.2m;
			num9 = 0.2m;
		}
		else
		{
			num7 = v2앞지르기금지구간 / 100m - 총지체율앞지르기구간보정계수_LOW앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num8 = v2앞지르기금지구간 / 100m + 총지체율앞지르기구간보정계수_HIGH앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num9 = v2앞지르기금지구간 / 100m;
		}
		decimal num10 = 총지체율앞지르기구간보정계수(num, num4, num7);
		decimal num11 = 총지체율앞지르기구간보정계수(num, num4, num8);
		decimal num12 = 총지체율앞지르기구간보정계수(num, num5, num7);
		decimal num13 = 총지체율앞지르기구간보정계수(num, num5, num8);
		decimal num14 = ((num5 == num4) ? num10 : (num10 + (num6 - num4) / (num5 - num4) * (num12 - num10)));
		decimal num15 = ((num5 == num4) ? num11 : (num11 + (num6 - num4) / (num5 - num4) * (num13 - num11)));
		decimal num16 = ((num8 == num7) ? num14 : (num14 + (num9 - num7) / (num8 - num7) * (num15 - num14)));
		decimal num17 = 총지체율앞지르기구간보정계수(num2, num4, num7);
		decimal num18 = 총지체율앞지르기구간보정계수(num2, num4, num8);
		decimal num19 = 총지체율앞지르기구간보정계수(num2, num5, num7);
		decimal num20 = 총지체율앞지르기구간보정계수(num2, num5, num8);
		decimal num21 = ((num5 == num4) ? num17 : (num17 + (num6 - num4) / (num5 - num4) * (num19 - num17)));
		decimal num22 = ((num5 == num4) ? num18 : (num18 + (num6 - num4) / (num5 - num4) * (num20 - num18)));
		decimal num23 = ((num8 == num7) ? num21 : (num21 + (num9 - num7) / (num8 - num7) * (num22 - num21)));
		v2상류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD = ((num2 == num) ? num16 : (num16 + (num3 - num) / (num2 - num) * (num23 - num16)));
		v2상류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD = Math.Round(v2상류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD, 3);
		v2상류부대향방향차로폭및측방여유폭보정계수_f_wD = 총지체율차로폭및측방여유폭보정계수(v221차로폭_상류부_L_up_m, v221측방여유폭_상류부_L_up_m);
		v2상류부대향방향총지체율 = 100m * (1m - (decimal)Math.Exp((double)v2상류부대향방향알파 * Math.Pow((double)v2대향방향첨두시간환산교통량, (double)v2상류부대향방향베타))) + v2상류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD + v2상류부대향방향차로폭및측방여유폭보정계수_f_wD;
		v2상류부대향방향총지체율 = Math.Round(v2상류부대향방향총지체율, 2);
	}

	public void 총지체율하류부진행방향보정계수및지체율산출()
	{
		v2하류부진행방향알파 = 매개변수a(v2대향방향첨두시간환산교통량);
		v2하류부진행방향베타 = 매개변수b(v2대향방향첨두시간환산교통량);
		decimal num;
		decimal num2;
		decimal num3;
		if (v2진행방향첨두시간환산교통량 < 200m)
		{
			num = 200m;
			num2 = 200m;
			num3 = 200m;
		}
		else if (v2진행방향첨두시간환산교통량 > 1600m)
		{
			num = 1600m;
			num2 = 1600m;
			num3 = 1600m;
		}
		else
		{
			num = v2진행방향첨두시간환산교통량 - 총지체율앞지르기구간보정계수_LOW일방향교통량(v2진행방향첨두시간환산교통량);
			num2 = v2진행방향첨두시간환산교통량 + 총지체율앞지르기구간보정계수_HIGH일방향교통량(v2진행방향첨두시간환산교통량);
			num3 = v2진행방향첨두시간환산교통량;
		}
		decimal num4;
		decimal num5;
		decimal num6;
		if (v2대향방향첨두시간환산교통량 < 200m)
		{
			num4 = 200m;
			num5 = 200m;
			num6 = 200m;
		}
		else if (v2대향방향첨두시간환산교통량 > 1600m)
		{
			num4 = 1600m;
			num5 = 1600m;
			num6 = 1600m;
		}
		else
		{
			num4 = v2대향방향첨두시간환산교통량 - 총지체율앞지르기구간보정계수_LOW대향교통량(v2대향방향첨두시간환산교통량);
			num5 = v2대향방향첨두시간환산교통량 + 총지체율앞지르기구간보정계수_HIGH대향교통량(v2대향방향첨두시간환산교통량);
			num6 = v2대향방향첨두시간환산교통량;
		}
		decimal num7;
		decimal num8;
		decimal num9;
		if (v2앞지르기금지구간 < 2m)
		{
			num7 = 0.2m;
			num8 = 0.2m;
			num9 = 0.2m;
		}
		else
		{
			num7 = v2앞지르기금지구간 / 100m - 총지체율앞지르기구간보정계수_LOW앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num8 = v2앞지르기금지구간 / 100m + 총지체율앞지르기구간보정계수_HIGH앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num9 = v2앞지르기금지구간 / 100m;
		}
		decimal num10 = 총지체율앞지르기구간보정계수(num, num4, num7);
		decimal num11 = 총지체율앞지르기구간보정계수(num, num4, num8);
		decimal num12 = 총지체율앞지르기구간보정계수(num, num5, num7);
		decimal num13 = 총지체율앞지르기구간보정계수(num, num5, num8);
		decimal num14 = ((num5 == num4) ? num10 : (num10 + (num6 - num4) / (num5 - num4) * (num12 - num10)));
		decimal num15 = ((num5 == num4) ? num11 : (num11 + (num6 - num4) / (num5 - num4) * (num13 - num11)));
		decimal num16 = ((num8 == num7) ? num14 : (num14 + (num9 - num7) / (num8 - num7) * (num15 - num14)));
		decimal num17 = 총지체율앞지르기구간보정계수(num2, num4, num7);
		decimal num18 = 총지체율앞지르기구간보정계수(num2, num4, num8);
		decimal num19 = 총지체율앞지르기구간보정계수(num2, num5, num7);
		decimal num20 = 총지체율앞지르기구간보정계수(num2, num5, num8);
		decimal num21 = ((num5 == num4) ? num17 : (num17 + (num6 - num4) / (num5 - num4) * (num19 - num17)));
		decimal num22 = ((num5 == num4) ? num18 : (num18 + (num6 - num4) / (num5 - num4) * (num20 - num18)));
		decimal num23 = ((num8 == num7) ? num21 : (num21 + (num9 - num7) / (num8 - num7) * (num22 - num21)));
		v2하류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD = ((num2 == num) ? num16 : (num16 + (num3 - num) / (num2 - num) * (num23 - num16)));
		v2하류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD = Math.Round(v2하류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD, 3);
		v2하류부진행방향차로폭및측방여유폭보정계수_f_wD = 총지체율차로폭및측방여유폭보정계수(v221차로폭_하류부_L_dn_m, v221측방여유폭_하류부_L_dn_m);
		v2하류부진행방향총지체율 = 100m * (1m - (decimal)Math.Exp((double)v2하류부진행방향알파 * Math.Pow((double)v2진행방향첨두시간환산교통량, (double)v2하류부진행방향베타))) + v2하류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD + v2하류부진행방향차로폭및측방여유폭보정계수_f_wD;
		v2하류부진행방향총지체율 = Math.Round(v2하류부진행방향총지체율, 2);
	}

	public void 총지체율하류부대향방향보정계수및지체율산출()
	{
		v2하류부대향방향알파 = 매개변수a(v2진행방향첨두시간환산교통량);
		v2하류부대향방향베타 = 매개변수b(v2진행방향첨두시간환산교통량);
		decimal num;
		decimal num2;
		decimal num3;
		if (v2대향방향첨두시간환산교통량 < 200m)
		{
			num = 200m;
			num2 = 200m;
			num3 = 200m;
		}
		else if (v2대향방향첨두시간환산교통량 > 1600m)
		{
			num = 1600m;
			num2 = 1600m;
			num3 = 1600m;
		}
		else
		{
			num = v2대향방향첨두시간환산교통량 - 총지체율앞지르기구간보정계수_LOW일방향교통량(v2대향방향첨두시간환산교통량);
			num2 = v2대향방향첨두시간환산교통량 + 총지체율앞지르기구간보정계수_HIGH일방향교통량(v2대향방향첨두시간환산교통량);
			num3 = v2대향방향첨두시간환산교통량;
		}
		decimal num4;
		decimal num5;
		decimal num6;
		if (v2진행방향첨두시간환산교통량 < 200m)
		{
			num4 = 200m;
			num5 = 200m;
			num6 = 200m;
		}
		else if (v2진행방향첨두시간환산교통량 > 1600m)
		{
			num4 = 1600m;
			num5 = 1600m;
			num6 = 1600m;
		}
		else
		{
			num4 = v2진행방향첨두시간환산교통량 - 총지체율앞지르기구간보정계수_LOW대향교통량(v2진행방향첨두시간환산교통량);
			num5 = v2진행방향첨두시간환산교통량 + 총지체율앞지르기구간보정계수_HIGH대향교통량(v2진행방향첨두시간환산교통량);
			num6 = v2진행방향첨두시간환산교통량;
		}
		decimal num7;
		decimal num8;
		decimal num9;
		if (v2앞지르기금지구간 < 2m)
		{
			num7 = 0.2m;
			num8 = 0.2m;
			num9 = 0.2m;
		}
		else
		{
			num7 = v2앞지르기금지구간 / 100m - 총지체율앞지르기구간보정계수_LOW앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num8 = v2앞지르기금지구간 / 100m + 총지체율앞지르기구간보정계수_HIGH앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num9 = v2앞지르기금지구간 / 100m;
		}
		decimal num10 = 총지체율앞지르기구간보정계수(num, num4, num7);
		decimal num11 = 총지체율앞지르기구간보정계수(num, num4, num8);
		decimal num12 = 총지체율앞지르기구간보정계수(num, num5, num7);
		decimal num13 = 총지체율앞지르기구간보정계수(num, num5, num8);
		decimal num14 = ((num5 == num4) ? num10 : (num10 + (num6 - num4) / (num5 - num4) * (num12 - num10)));
		decimal num15 = ((num5 == num4) ? num11 : (num11 + (num6 - num4) / (num5 - num4) * (num13 - num11)));
		decimal num16 = ((num8 == num7) ? num14 : (num14 + (num9 - num7) / (num8 - num7) * (num15 - num14)));
		decimal num17 = 총지체율앞지르기구간보정계수(num2, num4, num7);
		decimal num18 = 총지체율앞지르기구간보정계수(num2, num4, num8);
		decimal num19 = 총지체율앞지르기구간보정계수(num2, num5, num7);
		decimal num20 = 총지체율앞지르기구간보정계수(num2, num5, num8);
		decimal num21 = ((num5 == num4) ? num17 : (num17 + (num6 - num4) / (num5 - num4) * (num19 - num17)));
		decimal num22 = ((num5 == num4) ? num18 : (num18 + (num6 - num4) / (num5 - num4) * (num20 - num18)));
		decimal num23 = ((num8 == num7) ? num21 : (num21 + (num9 - num7) / (num8 - num7) * (num22 - num21)));
		v2하류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD = ((num2 == num) ? num16 : (num16 + (num3 - num) / (num2 - num) * (num23 - num16)));
		v2하류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD = Math.Round(v2하류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD, 3);
		v2하류부대향방향차로폭및측방여유폭보정계수_f_wD = 총지체율차로폭및측방여유폭보정계수(v221차로폭_하류부_L_dn_m, v221측방여유폭_하류부_L_dn_m);
		v2하류부대향방향총지체율 = 100m * (1m - (decimal)Math.Exp((double)v2하류부대향방향알파 * Math.Pow((double)v2대향방향첨두시간환산교통량, (double)v2하류부대향방향베타))) + v2하류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_f_npD + v2하류부대향방향차로폭및측방여유폭보정계수_f_wD;
		v2하류부대향방향총지체율 = Math.Round(v2하류부대향방향총지체율, 2);
	}

	public void 이플러스일차로진행방향총지체율산출()
	{
		v2진행방향21차로도로상류부길이 = v221차로도로상류부길이_L_up_m;
		v2진행방향앞지르기차로구간길이 = v221앞지르기차로구간길이_L_pl_m;
		v2진행방향21차로도로하류부길이 = v221차로도로하류부길이_L_dn_m;
		decimal num;
		decimal num2;
		decimal num3;
		if (v2진행방향첨두시간환산교통량 < 100m)
		{
			num = 100m;
			num2 = 100m;
			num3 = 100m;
		}
		else if (v2진행방향첨두시간환산교통량 > 1700m)
		{
			num = 1700m;
			num2 = 1700m;
			num3 = 1700m;
		}
		else
		{
			num = Math.Truncate(v2진행방향첨두시간환산교통량 / 100m) * 100m;
			num2 = Math.Ceiling(v2진행방향첨두시간환산교통량 / 100m) * 100m;
			num3 = v2진행방향첨두시간환산교통량;
		}
		decimal num4 = 이플러스일차로도로구간총지체율보정계수(num);
		decimal num5 = 이플러스일차로도로구간총지체율보정계수(num2);
		decimal num6 = ((num2 == num) ? num4 : (num4 + (num3 - num) / (num2 - num) * (num5 - num4)));
		v2진행방향21차로앞지르기차로구간의총지체율보정계수_f_pl = num6;
		v2진행방향21차로앞지르기차로구간의총지체율보정계수_f_pl = Math.Round(v2진행방향21차로앞지르기차로구간의총지체율보정계수_f_pl, 3);
		v2진행방향상류부차로폭및측방여유폭보정계수_f_Wd_up = v2상류부진행방향차로폭및측방여유폭보정계수_f_wD;
		v2진행방향앞지르기차로폭및측방여유폭보정계수_f_Wd_pl = 총지체율차로폭및측방여유폭보정계수(v221차로폭_앞지르기차로_L_pl_m, v221측방여유폭_앞지르기차로_L_pl_m);
		v2진행방향하류부차로폭및측방여유폭보정계수_f_Wd_dn = v2하류부진행방향차로폭및측방여유폭보정계수_f_wD;
		v2진행방향총지체율 = (v2상류부진행방향총지체율 * (v221차로도로상류부길이_L_up_m + v2진행방향21차로앞지르기차로구간의총지체율보정계수_f_pl * ((1m + v2진행방향앞지르기차로폭및측방여유폭보정계수_f_Wd_pl / 100m) / (1m + v2진행방향상류부차로폭및측방여유폭보정계수_f_Wd_up / 100m)) * v221앞지르기차로구간길이_L_pl_m) + v2하류부진행방향총지체율 * ((1m + v2진행방향앞지르기차로폭및측방여유폭보정계수_f_Wd_pl / 100m) / (1m + v2진행방향하류부차로폭및측방여유폭보정계수_f_Wd_dn / 100m)) * v221차로도로하류부길이_L_dn_m) / (v221차로도로상류부길이_L_up_m + v221앞지르기차로구간길이_L_pl_m + v221차로도로하류부길이_L_dn_m);
		v2진행방향총지체율 = Math.Round(v2진행방향총지체율, 2);
	}

	public void 이플러스일차로대향방향총지체율산출()
	{
		v2대향방향21차로도로상류부길이 = v221차로도로상류부길이_L_up_m;
		v2대향방향앞지르기차로구간길이 = v221앞지르기차로구간길이_L_pl_m;
		v2대향방향21차로도로하류부길이 = v221차로도로하류부길이_L_dn_m;
		decimal num;
		decimal num2;
		decimal num3;
		if (v2대향방향첨두시간환산교통량 < 100m)
		{
			num = 100m;
			num2 = 100m;
			num3 = 100m;
		}
		else if (v2대향방향첨두시간환산교통량 > 1700m)
		{
			num = 1700m;
			num2 = 1700m;
			num3 = 1700m;
		}
		else
		{
			num = Math.Truncate(v2대향방향첨두시간환산교통량 / 100m) * 100m;
			num2 = Math.Ceiling(v2대향방향첨두시간환산교통량 / 100m) * 100m;
			num3 = v2대향방향첨두시간환산교통량;
		}
		decimal num4 = 이플러스일차로도로구간총지체율보정계수(num);
		decimal num5 = 이플러스일차로도로구간총지체율보정계수(num2);
		decimal num6 = ((num2 == num) ? num4 : (num4 + (num3 - num) / (num2 - num) * (num5 - num4)));
		v2대향방향21차로앞지르기차로구간의총지체율보정계수_f_pl = num6;
		v2대향방향21차로앞지르기차로구간의총지체율보정계수_f_pl = Math.Round(v2대향방향21차로앞지르기차로구간의총지체율보정계수_f_pl, 3);
		v2대향방향상류부차로폭및측방여유폭보정계수_f_Wd_up = v2상류부대향방향차로폭및측방여유폭보정계수_f_wD;
		v2대향방향앞지르기차로폭및측방여유폭보정계수_f_Wd_pl = 총지체율차로폭및측방여유폭보정계수(v221차로폭_앞지르기차로_L_pl_m, v221측방여유폭_앞지르기차로_L_pl_m);
		v2대향방향하류부차로폭및측방여유폭보정계수_f_Wd_dn = v2하류부대향방향차로폭및측방여유폭보정계수_f_wD;
		v2대향방향총지체율 = (v2상류부대향방향총지체율 * (v221차로도로상류부길이_L_up_m + v2대향방향21차로앞지르기차로구간의총지체율보정계수_f_pl * ((1m + v2대향방향앞지르기차로폭및측방여유폭보정계수_f_Wd_pl / 100m) / (1m + v2대향방향상류부차로폭및측방여유폭보정계수_f_Wd_up / 100m)) * v221앞지르기차로구간길이_L_pl_m) + v2하류부대향방향총지체율 * ((1m + v2대향방향앞지르기차로폭및측방여유폭보정계수_f_Wd_pl / 100m) / (1m + v2대향방향하류부차로폭및측방여유폭보정계수_f_Wd_dn / 100m)) * v221차로도로하류부길이_L_dn_m) / (v221차로도로상류부길이_L_up_m + v221앞지르기차로구간길이_L_pl_m + v221차로도로하류부길이_L_dn_m);
		v2대향방향총지체율 = Math.Round(v2대향방향총지체율, 2);
	}

	public void 이플러스일차로전체구간총지체율및서비스수준산출()
	{
		v221차로도로전체구간총지체율 = (v2진행방향총지체율 * (v221차로도로상류부길이_L_up_m + v221앞지르기차로구간길이_L_pl_m + v221차로도로하류부길이_L_dn_m) + v2대향방향총지체율 * (v221차로도로상류부길이_L_up_m + v221앞지르기차로구간길이_L_pl_m + v221차로도로하류부길이_L_dn_m)) / ((v221차로도로상류부길이_L_up_m + v221앞지르기차로구간길이_L_pl_m + v221차로도로하류부길이_L_dn_m) * 2m);
		v221차로도로전체구간총지체율 = Math.Round(v221차로도로전체구간총지체율, 2);
		v221차로도로총지체율서비스수준 = 총지체율서비스수준(v2자유속도, v221차로도로전체구간총지체율);
	}

	public void 통행속도상류부진행방향보정계수및통행속도산출()
	{
		v2상류부진행방향자유속도 = v2자유속도;
		decimal num;
		decimal num2;
		decimal num3;
		if (v2진행방향첨두시간환산교통량 < 200m)
		{
			num = 200m;
			num2 = 200m;
			num3 = 200m;
		}
		else if (v2진행방향첨두시간환산교통량 > 1600m)
		{
			num = 1600m;
			num2 = 1600m;
			num3 = 1600m;
		}
		else
		{
			num = v2진행방향첨두시간환산교통량 - 통행속도앞지르기구간보정계수_LOW일방향교통량(v2진행방향첨두시간환산교통량);
			num2 = v2진행방향첨두시간환산교통량 + 통행속도앞지르기구간보정계수_HIGH일방향교통량(v2진행방향첨두시간환산교통량);
			num3 = v2진행방향첨두시간환산교통량;
		}
		decimal num4;
		decimal num5;
		decimal num6;
		if (v2대향방향첨두시간환산교통량 < 200m)
		{
			num4 = 200m;
			num5 = 200m;
			num6 = 200m;
		}
		else if (v2대향방향첨두시간환산교통량 > 1600m)
		{
			num4 = 1600m;
			num5 = 1600m;
			num6 = 1600m;
		}
		else
		{
			num4 = v2대향방향첨두시간환산교통량 - 통행속도앞지르기구간보정계수_LOW대향교통량(v2대향방향첨두시간환산교통량);
			num5 = v2대향방향첨두시간환산교통량 + 통행속도앞지르기구간보정계수_HIGH대향교통량(v2대향방향첨두시간환산교통량);
			num6 = v2대향방향첨두시간환산교통량;
		}
		decimal num7;
		decimal num8;
		decimal num9;
		if (v2앞지르기금지구간 < 2m)
		{
			num7 = 0.2m;
			num8 = 0.2m;
			num9 = 0.2m;
		}
		else
		{
			num7 = v2앞지르기금지구간 / 100m - 통행속도앞지르기구간보정계수_LOW앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num8 = v2앞지르기금지구간 / 100m + 통행속도앞지르기구간보정계수_HIGH앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num9 = v2앞지르기금지구간 / 100m;
		}
		decimal num10 = 통행속도앞지르기구간보정계수(num, num4, num7);
		decimal num11 = 통행속도앞지르기구간보정계수(num, num4, num8);
		decimal num12 = 통행속도앞지르기구간보정계수(num, num5, num7);
		decimal num13 = 통행속도앞지르기구간보정계수(num, num5, num8);
		decimal num14 = ((num5 == num4) ? num10 : (num10 + (num6 - num4) / (num5 - num4) * (num12 - num10)));
		decimal num15 = ((num5 == num4) ? num11 : (num11 + (num6 - num4) / (num5 - num4) * (num13 - num11)));
		decimal num16 = ((num8 == num7) ? num14 : (num14 + (num9 - num7) / (num8 - num7) * (num15 - num14)));
		decimal num17 = 통행속도앞지르기구간보정계수(num2, num4, num7);
		decimal num18 = 통행속도앞지르기구간보정계수(num2, num4, num8);
		decimal num19 = 통행속도앞지르기구간보정계수(num2, num5, num7);
		decimal num20 = 통행속도앞지르기구간보정계수(num2, num5, num8);
		decimal num21 = ((num5 == num4) ? num17 : (num17 + (num6 - num4) / (num5 - num4) * (num19 - num17)));
		decimal num22 = ((num5 == num4) ? num18 : (num18 + (num6 - num4) / (num5 - num4) * (num20 - num18)));
		decimal num23 = ((num8 == num7) ? num21 : (num21 + (num9 - num7) / (num8 - num7) * (num22 - num21)));
		v2상류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS = ((num2 == num) ? num16 : (num16 + (num3 - num) / (num2 - num) * (num23 - num16)));
		v2상류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS = Math.Round(v2상류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS, 3);
		v2상류부진행방향차로폭및측방여유폭보정계수_통행속도_f_wATS = 통행속도차로폭및측방여유폭보정계수(v221차로폭_상류부_L_up_m, v221측방여유폭_상류부_L_up_m);
		v2상류부진행방향통행속도 = v2상류부진행방향자유속도 - 0.0132m * v2진행방향첨두시간환산교통량 - 0.0037m * v2대향방향첨두시간환산교통량 - v2상류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS - v2상류부진행방향차로폭및측방여유폭보정계수_통행속도_f_wATS;
		v2상류부진행방향통행속도 = Math.Round(v2상류부진행방향통행속도, 2);
	}

	public void 통행속도상류부대향방향보정계수및통행속도산출()
	{
		v2상류부대향방향자유속도 = v2자유속도;
		decimal num;
		decimal num2;
		decimal num3;
		if (v2대향방향첨두시간환산교통량 < 200m)
		{
			num = 200m;
			num2 = 200m;
			num3 = 200m;
		}
		else if (v2대향방향첨두시간환산교통량 > 1600m)
		{
			num = 1600m;
			num2 = 1600m;
			num3 = 1600m;
		}
		else
		{
			num = v2대향방향첨두시간환산교통량 - 통행속도앞지르기구간보정계수_LOW일방향교통량(v2대향방향첨두시간환산교통량);
			num2 = v2대향방향첨두시간환산교통량 + 통행속도앞지르기구간보정계수_HIGH일방향교통량(v2대향방향첨두시간환산교통량);
			num3 = v2대향방향첨두시간환산교통량;
		}
		decimal num4;
		decimal num5;
		decimal num6;
		if (v2진행방향첨두시간환산교통량 < 200m)
		{
			num4 = 200m;
			num5 = 200m;
			num6 = 200m;
		}
		else if (v2진행방향첨두시간환산교통량 > 1600m)
		{
			num4 = 1600m;
			num5 = 1600m;
			num6 = 1600m;
		}
		else
		{
			num4 = v2진행방향첨두시간환산교통량 - 통행속도앞지르기구간보정계수_LOW대향교통량(v2진행방향첨두시간환산교통량);
			num5 = v2진행방향첨두시간환산교통량 + 통행속도앞지르기구간보정계수_HIGH대향교통량(v2진행방향첨두시간환산교통량);
			num6 = v2진행방향첨두시간환산교통량;
		}
		decimal num7;
		decimal num8;
		decimal num9;
		if (v2앞지르기금지구간 < 2m)
		{
			num7 = 0.2m;
			num8 = 0.2m;
			num9 = 0.2m;
		}
		else
		{
			num7 = v2앞지르기금지구간 / 100m - 통행속도앞지르기구간보정계수_LOW앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num8 = v2앞지르기금지구간 / 100m + 통행속도앞지르기구간보정계수_HIGH앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num9 = v2앞지르기금지구간 / 100m;
		}
		decimal num10 = 통행속도앞지르기구간보정계수(num, num4, num7);
		decimal num11 = 통행속도앞지르기구간보정계수(num, num4, num8);
		decimal num12 = 통행속도앞지르기구간보정계수(num, num5, num7);
		decimal num13 = 통행속도앞지르기구간보정계수(num, num5, num8);
		decimal num14 = ((num5 == num4) ? num10 : (num10 + (num6 - num4) / (num5 - num4) * (num12 - num10)));
		decimal num15 = ((num5 == num4) ? num11 : (num11 + (num6 - num4) / (num5 - num4) * (num13 - num11)));
		decimal num16 = ((num8 == num7) ? num14 : (num14 + (num9 - num7) / (num8 - num7) * (num15 - num14)));
		decimal num17 = 통행속도앞지르기구간보정계수(num2, num4, num7);
		decimal num18 = 통행속도앞지르기구간보정계수(num2, num4, num8);
		decimal num19 = 통행속도앞지르기구간보정계수(num2, num5, num7);
		decimal num20 = 통행속도앞지르기구간보정계수(num2, num5, num8);
		decimal num21 = ((num5 == num4) ? num17 : (num17 + (num6 - num4) / (num5 - num4) * (num19 - num17)));
		decimal num22 = ((num5 == num4) ? num18 : (num18 + (num6 - num4) / (num5 - num4) * (num20 - num18)));
		decimal num23 = ((num8 == num7) ? num21 : (num21 + (num9 - num7) / (num8 - num7) * (num22 - num21)));
		v2상류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS = ((num2 == num) ? num16 : (num16 + (num3 - num) / (num2 - num) * (num23 - num16)));
		v2상류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS = Math.Round(v2상류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS, 3);
		v2상류부대향방향차로폭및측방여유폭보정계수_통행속도_f_wATS = 통행속도차로폭및측방여유폭보정계수(v221차로폭_상류부_L_up_m, v221측방여유폭_상류부_L_up_m);
		v2상류부대향방향통행속도 = v2상류부대향방향자유속도 - 0.0132m * v2대향방향첨두시간환산교통량 - 0.0037m * v2진행방향첨두시간환산교통량 - v2상류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS - v2상류부대향방향차로폭및측방여유폭보정계수_통행속도_f_wATS;
		v2상류부대향방향통행속도 = Math.Round(v2상류부대향방향통행속도, 2);
	}

	public void 통행속도하류부진행방향보정계수및통행속도산출()
	{
		v2하류부진행방향자유속도 = v2자유속도;
		decimal num;
		decimal num2;
		decimal num3;
		if (v2진행방향첨두시간환산교통량 < 200m)
		{
			num = 200m;
			num2 = 200m;
			num3 = 200m;
		}
		else if (v2진행방향첨두시간환산교통량 > 1600m)
		{
			num = 1600m;
			num2 = 1600m;
			num3 = 1600m;
		}
		else
		{
			num = v2진행방향첨두시간환산교통량 - 통행속도앞지르기구간보정계수_LOW일방향교통량(v2진행방향첨두시간환산교통량);
			num2 = v2진행방향첨두시간환산교통량 + 통행속도앞지르기구간보정계수_HIGH일방향교통량(v2진행방향첨두시간환산교통량);
			num3 = v2진행방향첨두시간환산교통량;
		}
		decimal num4;
		decimal num5;
		decimal num6;
		if (v2대향방향첨두시간환산교통량 < 200m)
		{
			num4 = 200m;
			num5 = 200m;
			num6 = 200m;
		}
		else if (v2대향방향첨두시간환산교통량 > 1600m)
		{
			num4 = 1600m;
			num5 = 1600m;
			num6 = 1600m;
		}
		else
		{
			num4 = v2대향방향첨두시간환산교통량 - 통행속도앞지르기구간보정계수_LOW대향교통량(v2대향방향첨두시간환산교통량);
			num5 = v2대향방향첨두시간환산교통량 + 통행속도앞지르기구간보정계수_HIGH대향교통량(v2대향방향첨두시간환산교통량);
			num6 = v2대향방향첨두시간환산교통량;
		}
		decimal num7;
		decimal num8;
		decimal num9;
		if (v2앞지르기금지구간 < 2m)
		{
			num7 = 0.2m;
			num8 = 0.2m;
			num9 = 0.2m;
		}
		else
		{
			num7 = v2앞지르기금지구간 / 100m - 통행속도앞지르기구간보정계수_LOW앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num8 = v2앞지르기금지구간 / 100m + 통행속도앞지르기구간보정계수_HIGH앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num9 = v2앞지르기금지구간 / 100m;
		}
		decimal num10 = 통행속도앞지르기구간보정계수(num, num4, num7);
		decimal num11 = 통행속도앞지르기구간보정계수(num, num4, num8);
		decimal num12 = 통행속도앞지르기구간보정계수(num, num5, num7);
		decimal num13 = 통행속도앞지르기구간보정계수(num, num5, num8);
		decimal num14 = ((num5 == num4) ? num10 : (num10 + (num6 - num4) / (num5 - num4) * (num12 - num10)));
		decimal num15 = ((num5 == num4) ? num11 : (num11 + (num6 - num4) / (num5 - num4) * (num13 - num11)));
		decimal num16 = ((num8 == num7) ? num14 : (num14 + (num9 - num7) / (num8 - num7) * (num15 - num14)));
		decimal num17 = 통행속도앞지르기구간보정계수(num2, num4, num7);
		decimal num18 = 통행속도앞지르기구간보정계수(num2, num4, num8);
		decimal num19 = 통행속도앞지르기구간보정계수(num2, num5, num7);
		decimal num20 = 통행속도앞지르기구간보정계수(num2, num5, num8);
		decimal num21 = ((num5 == num4) ? num17 : (num17 + (num6 - num4) / (num5 - num4) * (num19 - num17)));
		decimal num22 = ((num5 == num4) ? num18 : (num18 + (num6 - num4) / (num5 - num4) * (num20 - num18)));
		decimal num23 = ((num8 == num7) ? num21 : (num21 + (num9 - num7) / (num8 - num7) * (num22 - num21)));
		v2하류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS = ((num2 == num) ? num16 : (num16 + (num3 - num) / (num2 - num) * (num23 - num16)));
		v2하류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS = Math.Round(v2하류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS, 3);
		v2하류부진행방향차로폭및측방여유폭보정계수_통행속도_f_wATS = 통행속도차로폭및측방여유폭보정계수(v221차로폭_하류부_L_dn_m, v221측방여유폭_하류부_L_dn_m);
		v2하류부진행방향통행속도 = v2하류부진행방향자유속도 - 0.0132m * v2진행방향첨두시간환산교통량 - 0.0037m * v2대향방향첨두시간환산교통량 - v2하류부진행방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS - v2하류부진행방향차로폭및측방여유폭보정계수_통행속도_f_wATS;
		v2하류부진행방향통행속도 = Math.Round(v2하류부진행방향통행속도, 2);
	}

	public void 통행속도하류부대향방향보정계수및통행속도산출()
	{
		v2하류부대향방향자유속도 = v2자유속도;
		decimal num;
		decimal num2;
		decimal num3;
		if (v2대향방향첨두시간환산교통량 < 200m)
		{
			num = 200m;
			num2 = 200m;
			num3 = 200m;
		}
		else if (v2대향방향첨두시간환산교통량 > 1600m)
		{
			num = 1600m;
			num2 = 1600m;
			num3 = 1600m;
		}
		else
		{
			num = v2대향방향첨두시간환산교통량 - 통행속도앞지르기구간보정계수_LOW일방향교통량(v2대향방향첨두시간환산교통량);
			num2 = v2대향방향첨두시간환산교통량 + 통행속도앞지르기구간보정계수_HIGH일방향교통량(v2대향방향첨두시간환산교통량);
			num3 = v2대향방향첨두시간환산교통량;
		}
		decimal num4;
		decimal num5;
		decimal num6;
		if (v2진행방향첨두시간환산교통량 < 200m)
		{
			num4 = 200m;
			num5 = 200m;
			num6 = 200m;
		}
		else if (v2진행방향첨두시간환산교통량 > 1600m)
		{
			num4 = 1600m;
			num5 = 1600m;
			num6 = 1600m;
		}
		else
		{
			num4 = v2진행방향첨두시간환산교통량 - 통행속도앞지르기구간보정계수_LOW대향교통량(v2진행방향첨두시간환산교통량);
			num5 = v2진행방향첨두시간환산교통량 + 통행속도앞지르기구간보정계수_HIGH대향교통량(v2진행방향첨두시간환산교통량);
			num6 = v2진행방향첨두시간환산교통량;
		}
		decimal num7;
		decimal num8;
		decimal num9;
		if (v2앞지르기금지구간 < 2m)
		{
			num7 = 0.2m;
			num8 = 0.2m;
			num9 = 0.2m;
		}
		else
		{
			num7 = v2앞지르기금지구간 / 100m - 통행속도앞지르기구간보정계수_LOW앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num8 = v2앞지르기금지구간 / 100m + 통행속도앞지르기구간보정계수_HIGH앞지르기금지구간비율(v2앞지르기금지구간 / 100m);
			num9 = v2앞지르기금지구간 / 100m;
		}
		decimal num10 = 통행속도앞지르기구간보정계수(num, num4, num7);
		decimal num11 = 통행속도앞지르기구간보정계수(num, num4, num8);
		decimal num12 = 통행속도앞지르기구간보정계수(num, num5, num7);
		decimal num13 = 통행속도앞지르기구간보정계수(num, num5, num8);
		decimal num14 = ((num5 == num4) ? num10 : (num10 + (num6 - num4) / (num5 - num4) * (num12 - num10)));
		decimal num15 = ((num5 == num4) ? num11 : (num11 + (num6 - num4) / (num5 - num4) * (num13 - num11)));
		decimal num16 = ((num8 == num7) ? num14 : (num14 + (num9 - num7) / (num8 - num7) * (num15 - num14)));
		decimal num17 = 통행속도앞지르기구간보정계수(num2, num4, num7);
		decimal num18 = 통행속도앞지르기구간보정계수(num2, num4, num8);
		decimal num19 = 통행속도앞지르기구간보정계수(num2, num5, num7);
		decimal num20 = 통행속도앞지르기구간보정계수(num2, num5, num8);
		decimal num21 = ((num5 == num4) ? num17 : (num17 + (num6 - num4) / (num5 - num4) * (num19 - num17)));
		decimal num22 = ((num5 == num4) ? num18 : (num18 + (num6 - num4) / (num5 - num4) * (num20 - num18)));
		decimal num23 = ((num8 == num7) ? num21 : (num21 + (num9 - num7) / (num8 - num7) * (num22 - num21)));
		v2하류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS = ((num2 == num) ? num16 : (num16 + (num3 - num) / (num2 - num) * (num23 - num16)));
		v2하류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS = Math.Round(v2하류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS, 3);
		v2하류부대향방향차로폭및측방여유폭보정계수_통행속도_f_wATS = 통행속도차로폭및측방여유폭보정계수(v221차로폭_하류부_L_dn_m, v221측방여유폭_하류부_L_dn_m);
		v2하류부대향방향통행속도 = v2하류부대향방향자유속도 - 0.0132m * v2대향방향첨두시간환산교통량 - 0.0037m * v2진행방향첨두시간환산교통량 - v2하류부대향방향방향별분포및앞지르기금지구간비율에따른보정계수_통행속도_f_npATS - v2하류부대향방향차로폭및측방여유폭보정계수_통행속도_f_wATS;
		v2하류부대향방향통행속도 = Math.Round(v2하류부대향방향통행속도, 2);
	}

	public void 이플러스일차로진행방향통행속도산출()
	{
		decimal num;
		decimal num2;
		decimal num3;
		if (v2진행방향첨두시간환산교통량 < 100m)
		{
			num = 100m;
			num2 = 100m;
			num3 = 100m;
		}
		else if (v2진행방향첨두시간환산교통량 > 1700m)
		{
			num = 1700m;
			num2 = 1700m;
			num3 = 1700m;
		}
		else
		{
			num = Math.Truncate(v2진행방향첨두시간환산교통량 / 100m) * 100m;
			num2 = Math.Ceiling(v2진행방향첨두시간환산교통량 / 100m) * 100m;
			num3 = v2진행방향첨두시간환산교통량;
		}
		decimal num4 = 이플러스일차로도로구간통행속도보정계수(num);
		decimal num5 = 이플러스일차로도로구간통행속도보정계수(num2);
		decimal num6 = ((num2 == num) ? num4 : (num4 + (num3 - num) / (num2 - num) * (num5 - num4)));
		v2진행방향21차로앞지르기차로구간의통행속도보정계수_f_Spl = num6;
		v2진행방향21차로앞지르기차로구간의통행속도보정계수_f_Spl = Math.Round(v2진행방향21차로앞지르기차로구간의통행속도보정계수_f_Spl, 3);
		v2진행방향상류부진행방향차로폭및측방여유폭보정계수_f_wATS_up = v2상류부진행방향차로폭및측방여유폭보정계수_통행속도_f_wATS;
		v2진행방향앞지르기차로폭및측방여유폭보정계수_f_wATS_pl = 통행속도차로폭및측방여유폭보정계수(v221차로폭_앞지르기차로_L_pl_m, v221측방여유폭_앞지르기차로_L_pl_m);
		v2진행방향하류부진행방향차로폭및측방여유폭보정계수_f_wATS_dn = v2하류부진행방향차로폭및측방여유폭보정계수_통행속도_f_wATS;
		v2진행방향p = (v2상류부진행방향통행속도 - v2진행방향상류부진행방향차로폭및측방여유폭보정계수_f_wATS_up) / (v2상류부진행방향통행속도 - v2진행방향앞지르기차로폭및측방여유폭보정계수_f_wATS_pl);
		v2진행방향p = Math.Round(v2진행방향p, 2);
		v2진행방향q = (v2상류부진행방향통행속도 * v2진행방향21차로앞지르기차로구간의통행속도보정계수_f_Spl * v2진행방향p - v2진행방향앞지르기차로폭및측방여유폭보정계수_f_wATS_pl) / (v2상류부진행방향통행속도 * v2진행방향21차로앞지르기차로구간의통행속도보정계수_f_Spl * v2진행방향p - v2진행방향상류부진행방향차로폭및측방여유폭보정계수_f_wATS_up);
		v2진행방향q = Math.Round(v2진행방향q, 2);
		v2진행방향통행속도 = (v221차로도로상류부길이_L_up_m + v221앞지르기차로구간길이_L_pl_m + v221차로도로하류부길이_L_dn_m) / (v221차로도로상류부길이_L_up_m / v2상류부진행방향통행속도 + v221앞지르기차로구간길이_L_pl_m / (v2상류부진행방향통행속도 * v2진행방향21차로앞지르기차로구간의통행속도보정계수_f_Spl * v2진행방향p) + v221차로도로하류부길이_L_dn_m / (v2하류부진행방향통행속도 * v2진행방향q));
		v2진행방향통행속도 = Math.Round(v2진행방향통행속도, 2);
	}

	public void 이플러스일차로대향방향통행속도산출()
	{
		decimal num;
		decimal num2;
		decimal num3;
		if (v2대향방향첨두시간환산교통량 < 100m)
		{
			num = 100m;
			num2 = 100m;
			num3 = 100m;
		}
		else if (v2대향방향첨두시간환산교통량 > 1700m)
		{
			num = 1700m;
			num2 = 1700m;
			num3 = 1700m;
		}
		else
		{
			num = Math.Truncate(v2대향방향첨두시간환산교통량 / 100m) * 100m;
			num2 = Math.Ceiling(v2대향방향첨두시간환산교통량 / 100m) * 100m;
			num3 = v2대향방향첨두시간환산교통량;
		}
		decimal num4 = 이플러스일차로도로구간통행속도보정계수(num);
		decimal num5 = 이플러스일차로도로구간통행속도보정계수(num2);
		decimal num6 = ((num2 == num) ? num4 : (num4 + (num3 - num) / (num2 - num) * (num5 - num4)));
		v2대향방향21차로앞지르기차로구간의통행속도보정계수_f_Spl = num6;
		v2대향방향21차로앞지르기차로구간의통행속도보정계수_f_Spl = Math.Round(v2대향방향21차로앞지르기차로구간의통행속도보정계수_f_Spl, 3);
		v2대향방향상류부대향방향차로폭및측방여유폭보정계수_f_wATS_up = v2상류부대향방향차로폭및측방여유폭보정계수_통행속도_f_wATS;
		v2대향방향앞지르기차로폭및측방여유폭보정계수_f_wATS_pl = 통행속도차로폭및측방여유폭보정계수(v221차로폭_앞지르기차로_L_pl_m, v221측방여유폭_앞지르기차로_L_pl_m);
		v2대향방향하류부대향방향차로폭및측방여유폭보정계수_f_wATS_dn = v2하류부대향방향차로폭및측방여유폭보정계수_통행속도_f_wATS;
		v2대향방향p = (v2상류부대향방향통행속도 - v2대향방향상류부대향방향차로폭및측방여유폭보정계수_f_wATS_up) / (v2상류부대향방향통행속도 - v2대향방향앞지르기차로폭및측방여유폭보정계수_f_wATS_pl);
		v2대향방향p = Math.Round(v2대향방향p, 2);
		v2대향방향q = (v2상류부대향방향통행속도 * v2대향방향21차로앞지르기차로구간의통행속도보정계수_f_Spl * v2대향방향p - v2대향방향앞지르기차로폭및측방여유폭보정계수_f_wATS_pl) / (v2상류부대향방향통행속도 * v2대향방향21차로앞지르기차로구간의통행속도보정계수_f_Spl * v2대향방향p - v2대향방향상류부대향방향차로폭및측방여유폭보정계수_f_wATS_up);
		v2대향방향q = Math.Round(v2대향방향q, 2);
		v2대향방향통행속도 = (v221차로도로상류부길이_L_up_m + v221앞지르기차로구간길이_L_pl_m + v221차로도로하류부길이_L_dn_m) / (v221차로도로상류부길이_L_up_m / v2상류부대향방향통행속도 + v221앞지르기차로구간길이_L_pl_m / (v2상류부대향방향통행속도 * v2대향방향21차로앞지르기차로구간의통행속도보정계수_f_Spl * v2대향방향p) + v221차로도로하류부길이_L_dn_m / (v2하류부대향방향통행속도 * v2대향방향q));
		v2대향방향통행속도 = Math.Round(v2대향방향통행속도, 2);
	}

	public void 이플러스일차로전체구간통행속도및서비스수준산출()
	{
		v221차로도로전체구간통행속도 = (v221차로도로상류부길이_L_up_m + v221앞지르기차로구간길이_L_pl_m + v221차로도로하류부길이_L_dn_m) * 2m / ((v221차로도로상류부길이_L_up_m + v221앞지르기차로구간길이_L_pl_m + v221차로도로하류부길이_L_dn_m) / v2진행방향통행속도 + (v221차로도로상류부길이_L_up_m + v221앞지르기차로구간길이_L_pl_m + v221차로도로하류부길이_L_dn_m) / v2대향방향통행속도);
		v221차로도로전체구간통행속도 = Math.Round(v221차로도로전체구간통행속도, 2);
		v221차로도로평균통행속도서비스수준 = 통행속도서비스수준(v2자유속도, v221차로도로전체구간통행속도);
	}

	public decimal 평지총지체율중차량보정계수(decimal 진행방향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_진행방향교통량수준에따른평지구간중차량의승용차환산계수총지체율_표7_6 where 진행방향교통량 = " + 진행방향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 구릉지총지체율중차량보정계수(decimal 진행방향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_진행방향교통량수준에따른구릉지구간중차량의승용차환산계수총지체율_표7_7 where 진행방향교통량 = " + 진행방향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 특정경사총지체율중차량보정계수(decimal 종단경사, decimal 경사길이, decimal 진행방향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_특정경사구간의중차량의승용차환산계수총지체율_표7_9 where 진행방향교통량 = " + 진행방향교통량 + " and 특정경사구배 = " + 종단경사 + " and 특정경사구간길이 = " + 경사길이;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 특정경사총지체율중차량보정계수_LOW경사길이(decimal 경사길이)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 경사길이 + " - 특정경사구간길이) as 최소경사길이 from 이차로도로_특정경사구간의중차량의승용차환산계수총지체율_표7_9 where 특정경사구간길이 <= " + 경사길이;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소경사길이"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 특정경사총지체율중차량보정계수_HIGH경사길이(decimal 경사길이)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(특정경사구간길이 -" + 경사길이 + ") as 최소경사길이 from 이차로도로_특정경사구간의중차량의승용차환산계수총지체율_표7_9 where 특정경사구간길이 >= " + 경사길이;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소경사길이"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 평지통행속도중차량보정계수(decimal 진행방향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_진행방향교통량수준에따른평지구간중차량의승용차환산계수통행속도_표7_4 where 진행방향교통량 = " + 진행방향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 구릉지통행속도중차량보정계수(decimal 진행방향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_진행방향교통량수준에따른구릉지구간중차량의승용차환산계수통행속도_표7_5 where 진행방향교통량 = " + 진행방향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 특정경사통행속도중차량보정계수(decimal 종단경사, decimal 경사길이, decimal 진행방향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_특정경사구간중차량의승용차환산계수통행속도_표7_8 where 진행방향교통량 = " + 진행방향교통량 + " and 특정경사구배 = " + 종단경사 + " and 특정경사구간길이 = " + 경사길이;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 특정경사통행속도중차량보정계수_LOW경사길이(decimal 경사길이)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 경사길이 + " - 특정경사구간길이) as 최소경사길이 from 이차로도로_특정경사구간중차량의승용차환산계수통행속도_표7_8 where 특정경사구간길이 <= " + 경사길이;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소경사길이"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 특정경사통행속도중차량보정계수_HIGH경사길이(decimal 경사길이)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(특정경사구간길이 -" + 경사길이 + ") as 최대경사길이 from 이차로도로_특정경사구간중차량의승용차환산계수통행속도_표7_8 where 특정경사구간길이 >= " + 경사길이;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대경사길이"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 매개변수a(decimal 대향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select a from 이차로도로_총지체율산정모델의매개변수값_표7_1_1 where 대향교통량_초과 < " + 대향교통량 + " and 대향교통량_이하 >= " + 대향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["a"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 매개변수b(decimal 대향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select b from 이차로도로_총지체율산정모델의매개변수값_표7_1_2 where 대향교통량_초과 < " + 대향교통량 + " and 대향교통량_이하 >= " + 대향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["b"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 총지체율앞지르기구간보정계수(decimal 일방향교통량, decimal 대향교통량, decimal 앞지르기금지구간비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수총지체율_표7_13 where 앞지르기금지구간비율 = " + 앞지르기금지구간비율 + " and 일방향교통량 = " + 일방향교통량 + " and 대향교통량 = " + 대향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 총지체율앞지르기구간보정계수_LOW일방향교통량(decimal 일방향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 일방향교통량 + " - 일방향교통량) as 최소일방향교통량 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수총지체율_표7_13 where 일방향교통량 <= " + 일방향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소일방향교통량"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 총지체율앞지르기구간보정계수_HIGH일방향교통량(decimal 일방향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(일방향교통량 -" + 일방향교통량 + ") as 최대일방향교통량 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수총지체율_표7_13 where 일방향교통량 >= " + 일방향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대일방향교통량"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 총지체율앞지르기구간보정계수_LOW대향교통량(decimal 대향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 대향교통량 + " - 대향교통량) as 최소대향교통량 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수총지체율_표7_13 where 대향교통량 <= " + 대향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소대향교통량"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 총지체율앞지르기구간보정계수_HIGH대향교통량(decimal 대향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(대향교통량 -" + 대향교통량 + ") as 최대대향교통량 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수총지체율_표7_13 where 대향교통량 >= " + 대향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대대향교통량"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 총지체율앞지르기구간보정계수_LOW앞지르기금지구간비율(decimal 앞지르기금지구간비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 앞지르기금지구간비율 + " - 앞지르기금지구간비율) as 최소앞지르기금지구간비율 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수총지체율_표7_13 where 앞지르기금지구간비율 <= " + 앞지르기금지구간비율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소앞지르기금지구간비율"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 총지체율앞지르기구간보정계수_HIGH앞지르기금지구간비율(decimal 앞지르기금지구간비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(앞지르기금지구간비율 -" + 앞지르기금지구간비율 + ") as 최대앞지르기금지구간비율 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수총지체율_표7_13 where 앞지르기금지구간비율 >= " + 앞지르기금지구간비율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대앞지르기금지구간비율"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 총지체율차로폭및측방여유폭보정계수(decimal 차로폭, decimal 측방여유폭)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_차로폭및측방여유폭보정계수총지체율_표7_10 where 차로폭 = " + 차로폭 + " and 측방여유폭 = " + 측방여유폭;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 통행속도앞지르기구간보정계수(decimal 일방향교통량, decimal 대향교통량, decimal 앞지르기금지구간비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수통행속도_표7_12 where 앞지르기금지구간비율 = " + 앞지르기금지구간비율 + " and 일방향교통량 = " + 일방향교통량 + " and 대향교통량 = " + 대향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 통행속도앞지르기구간보정계수_LOW일방향교통량(decimal 일방향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 일방향교통량 + " - 일방향교통량) as 최소일방향교통량 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수통행속도_표7_12 where 일방향교통량 <= " + 일방향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소일방향교통량"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 통행속도앞지르기구간보정계수_HIGH일방향교통량(decimal 일방향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(일방향교통량 -" + 일방향교통량 + ") as 최대일방향교통량 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수통행속도_표7_12 where 일방향교통량 >= " + 일방향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대일방향교통량"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 통행속도앞지르기구간보정계수_LOW대향교통량(decimal 대향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 대향교통량 + " - 대향교통량) as 최소대향교통량 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수통행속도_표7_12 where 대향교통량 <= " + 대향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소대향교통량"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 통행속도앞지르기구간보정계수_HIGH대향교통량(decimal 대향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(대향교통량 -" + 대향교통량 + ") as 최대대향교통량 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수통행속도_표7_12 where 대향교통량 >= " + 대향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대대향교통량"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 통행속도앞지르기구간보정계수_LOW앞지르기금지구간비율(decimal 앞지르기금지구간비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 앞지르기금지구간비율 + " - 앞지르기금지구간비율) as 최소앞지르기금지구간비율 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수통행속도_표7_12 where 앞지르기금지구간비율 <= " + 앞지르기금지구간비율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소앞지르기금지구간비율"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 통행속도앞지르기구간보정계수_HIGH앞지르기금지구간비율(decimal 앞지르기금지구간비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(앞지르기금지구간비율 -" + 앞지르기금지구간비율 + ") as 최대앞지르기금지구간비율 from 이차로도로_방향별분포및앞지르기금지구간비율에따른보정계수통행속도_표7_12 where 앞지르기금지구간비율 >= " + 앞지르기금지구간비율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대앞지르기금지구간비율"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 통행속도차로폭및측방여유폭보정계수(decimal 차로폭, decimal 측방여유폭)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 통행속도감소치 from 이차로도로_차로폭및측방여유폭보정계수통행속도_표7_11 where 차로폭 = " + 차로폭 + " and 측방여유폭 = " + 측방여유폭;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["통행속도감소치"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public string 총지체율서비스수준(decimal 최대통행속도, decimal 총지체율)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 이차로도로_서비스수준_표7_2 where 최대통행속도 = " + 최대통행속도 + " and 총지체율_초과 < " + 총지체율 + " and 총지체율_이하 > " + 총지체율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = val3["서비스수준"].ToString();
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public string 통행속도서비스수준(decimal 최대통행속도, decimal 통행속도)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 이차로도로_서비스수준_표7_2 where 최대통행속도 = " + 최대통행속도 + " and 속도_이상 < " + 통행속도 + " and 속도_미만 > " + 통행속도;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = val3["서비스수준"].ToString();
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 이플러스일차로도로구간총지체율보정계수(decimal 교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_2플러스1차로도로구간의총지체율보정계수_표7_14 where 교통량 = " + 교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}

	public decimal 이플러스일차로도로구간통행속도보정계수(decimal 교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 이차로도로_2플러스1차로도로구간의통행속도보정계수_표7_15 where 교통량 = " + 교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["보정계수"].ToString());
				}
				val3.Close();
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}
}
