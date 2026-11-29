using System;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;

namespace KHCM2019.비신호교차로;

[Serializable]
public class 비신호교차로데이터처리
{
	private static string strDBCon => AnalysisStandards.ConnectionString;

	public object v교차로기하구조;

	public decimal v분석시간대;

	public object v조사일자;

	public object v분석일자;

	public string v교차로명;

	public string v분석자명;

	public string v조사자명;

	public string v비고;

	public string v교차로유형;

	public decimal v승용차환산계수;

	public decimal vPHF;

	public decimal v분석시간;

	public bool vdSB_접근로활성;

	public bool vdWB_접근로활성;

	public bool vdNB_접근로활성;

	public bool vdEB_접근로활성;

	public decimal vSB_LT_소형교통량;

	public decimal vSB_TH_소형교통량;

	public decimal vSB_RT_소형교통량;

	public decimal vSB_LT_대형교통량;

	public decimal vSB_TH_대형교통량;

	public decimal vSB_RT_대형교통량;

	public decimal vWB_LT_소형교통량;

	public decimal vWB_TH_소형교통량;

	public decimal vWB_RT_소형교통량;

	public decimal vWB_LT_대형교통량;

	public decimal vWB_TH_대형교통량;

	public decimal vWB_RT_대형교통량;

	public decimal vNB_LT_소형교통량;

	public decimal vNB_TH_소형교통량;

	public decimal vNB_RT_소형교통량;

	public decimal vNB_LT_대형교통량;

	public decimal vNB_TH_대형교통량;

	public decimal vNB_RT_대형교통량;

	public decimal vEB_LT_소형교통량;

	public decimal vEB_TH_소형교통량;

	public decimal vEB_RT_소형교통량;

	public decimal vEB_LT_대형교통량;

	public decimal vEB_TH_대형교통량;

	public decimal vEB_RT_대형교통량;

	public string v차로형태;

	public string v주도로선택;

	public int[] SB = new int[7];

	public int[] WB = new int[7];

	public int[] NB = new int[7];

	public int[] EB = new int[7];

	public decimal vSB_접근로전체차로수;

	public decimal vSB_LT_이동류전체차로수;

	public decimal vSB_TH_이동류전체차로수;

	public decimal vSB_RT_이동류전체차로수;

	public decimal vSB_LT_이동류전용차로수;

	public decimal vSB_TH_이동류전용차로수;

	public decimal vSB_RT_이동류전용차로수;

	public decimal vWB_접근로전체차로수;

	public decimal vWB_LT_이동류전체차로수;

	public decimal vWB_TH_이동류전체차로수;

	public decimal vWB_RT_이동류전체차로수;

	public decimal vWB_LT_이동류전용차로수;

	public decimal vWB_TH_이동류전용차로수;

	public decimal vWB_RT_이동류전용차로수;

	public decimal vNB_접근로전체차로수;

	public decimal vNB_LT_이동류전체차로수;

	public decimal vNB_TH_이동류전체차로수;

	public decimal vNB_RT_이동류전체차로수;

	public decimal vNB_LT_이동류전용차로수;

	public decimal vNB_TH_이동류전용차로수;

	public decimal vNB_RT_이동류전용차로수;

	public decimal vEB_접근로전체차로수;

	public decimal vEB_LT_이동류전체차로수;

	public decimal vEB_TH_이동류전체차로수;

	public decimal vEB_RT_이동류전체차로수;

	public decimal vEB_LT_이동류전용차로수;

	public decimal vEB_TH_이동류전용차로수;

	public decimal vEB_RT_이동류전용차로수;

	public double vSB_LT_중차량환산계수;

	public double vSB_TH_중차량환산계수;

	public double vSB_RT_중차량환산계수;

	public double vWB_LT_중차량환산계수;

	public double vWB_TH_중차량환산계수;

	public double vWB_RT_중차량환산계수;

	public double vNB_LT_중차량환산계수;

	public double vNB_TH_중차량환산계수;

	public double vNB_RT_중차량환산계수;

	public double vEB_LT_중차량환산계수;

	public double vEB_TH_중차량환산계수;

	public double vEB_RT_중차량환산계수;

	public double vSB_LT_실제용량;

	public double vSB_TH_실제용량;

	public double vSB_RT_실제용량;

	public double vWB_LT_실제용량;

	public double vWB_TH_실제용량;

	public double vWB_RT_실제용량;

	public double vNB_LT_실제용량;

	public double vNB_TH_실제용량;

	public double vNB_RT_실제용량;

	public double vEB_LT_실제용량;

	public double vEB_TH_실제용량;

	public double vEB_RT_실제용량;

	public double vSB_LT_보정교통량_pcph;

	public double vSB_TH_보정교통량_pcph;

	public double vSB_RT_보정교통량_pcph;

	public double vWB_LT_보정교통량_pcph;

	public double vWB_TH_보정교통량_pcph;

	public double vWB_RT_보정교통량_pcph;

	public double vNB_LT_보정교통량_pcph;

	public double vNB_TH_보정교통량_pcph;

	public double vNB_RT_보정교통량_pcph;

	public double vEB_LT_보정교통량_pcph;

	public double vEB_TH_보정교통량_pcph;

	public double vEB_RT_보정교통량_pcph;

	public double v교차로전체교통량pcph;

	public string v서비스수준 = "";

	public double vSB_LT_상충교통량pcph;

	public double vSB_TH_상충교통량pcph;

	public double vSB_RT_상충교통량pcph;

	public double vWB_LT_상충교통량pcph;

	public double vWB_TH_상충교통량pcph;

	public double vWB_RT_상충교통량pcph;

	public double vNB_LT_상충교통량pcph;

	public double vNB_TH_상충교통량pcph;

	public double vNB_RT_상충교통량pcph;

	public double vEB_LT_상충교통량pcph;

	public double vEB_TH_상충교통량pcph;

	public double vEB_RT_상충교통량pcph;

	public double vSB_LT_임계간격;

	public double vSB_TH_임계간격;

	public double vSB_RT_임계간격;

	public double vWB_LT_임계간격;

	public double vWB_TH_임계간격;

	public double vWB_RT_임계간격;

	public double vNB_LT_임계간격;

	public double vNB_TH_임계간격;

	public double vNB_RT_임계간격;

	public double vEB_LT_임계간격;

	public double vEB_TH_임계간격;

	public double vEB_RT_임계간격;

	public double vSB_LT_추종시간;

	public double vSB_TH_추종시간;

	public double vSB_RT_추종시간;

	public double vWB_LT_추종시간;

	public double vWB_TH_추종시간;

	public double vWB_RT_추종시간;

	public double vNB_LT_추종시간;

	public double vNB_TH_추종시간;

	public double vNB_RT_추종시간;

	public double vEB_LT_추종시간;

	public double vEB_TH_추종시간;

	public double vEB_RT_추종시간;

	public double vSB_LT_잠재용량pcph;

	public double vSB_TH_잠재용량pcph;

	public double vSB_RT_잠재용량pcph;

	public double vWB_LT_잠재용량pcph;

	public double vWB_TH_잠재용량pcph;

	public double vWB_RT_잠재용량pcph;

	public double vNB_LT_잠재용량pcph;

	public double vNB_TH_잠재용량pcph;

	public double vNB_RT_잠재용량pcph;

	public double vEB_LT_잠재용량pcph;

	public double vEB_TH_잠재용량pcph;

	public double vEB_RT_잠재용량pcph;

	public double vSB_LT_수요에따른용량비;

	public double vSB_TH_수요에따른용량비;

	public double vSB_RT_수요에따른용량비;

	public double vWB_LT_수요에따른용량비;

	public double vWB_TH_수요에따른용량비;

	public double vWB_RT_수요에따른용량비;

	public double vNB_LT_수요에따른용량비;

	public double vNB_TH_수요에따른용량비;

	public double vNB_RT_수요에따른용량비;

	public double vEB_LT_수요에따른용량비;

	public double vEB_TH_수요에따른용량비;

	public double vEB_RT_수요에따른용량비;

	public double vSB_LT_저항계수;

	public double vSB_TH_저항계수;

	public double vSB_RT_저항계수;

	public double vWB_LT_저항계수;

	public double vWB_TH_저항계수;

	public double vWB_RT_저항계수;

	public double vNB_LT_저항계수;

	public double vNB_TH_저항계수;

	public double vNB_RT_저항계수;

	public double vEB_LT_저항계수;

	public double vEB_TH_저항계수;

	public double vEB_RT_저항계수;

	public string vSB_차로배분 = "";

	public string vWB_차로배분 = "";

	public string vNB_차로배분 = "";

	public string vEB_차로배분 = "";

	public double vSB_LT_차로군교통량pcph;

	public double vSB_TH_차로군교통량pcph;

	public double vSB_RT_차로군교통량pcph;

	public double vWB_LT_차로군교통량pcph;

	public double vWB_TH_차로군교통량pcph;

	public double vWB_RT_차로군교통량pcph;

	public double vNB_LT_차로군교통량pcph;

	public double vNB_TH_차로군교통량pcph;

	public double vNB_RT_차로군교통량pcph;

	public double vEB_LT_차로군교통량pcph;

	public double vEB_TH_차로군교통량pcph;

	public double vEB_RT_차로군교통량pcph;

	public double vSB_LT_차로군용량pcph;

	public double vSB_TH_차로군용량pcph;

	public double vSB_RT_차로군용량pcph;

	public double vWB_LT_차로군용량pcph;

	public double vWB_TH_차로군용량pcph;

	public double vWB_RT_차로군용량pcph;

	public double vNB_LT_차로군용량pcph;

	public double vNB_TH_차로군용량pcph;

	public double vNB_RT_차로군용량pcph;

	public double vEB_LT_차로군용량pcph;

	public double vEB_TH_차로군용량pcph;

	public double vEB_RT_차로군용량pcph;

	public double vSB_LT_차로군포화도;

	public double vSB_TH_차로군포화도;

	public double vSB_RT_차로군포화도;

	public double vWB_LT_차로군포화도;

	public double vWB_TH_차로군포화도;

	public double vWB_RT_차로군포화도;

	public double vNB_LT_차로군포화도;

	public double vNB_TH_차로군포화도;

	public double vNB_RT_차로군포화도;

	public double vEB_LT_차로군포화도;

	public double vEB_TH_차로군포화도;

	public double vEB_RT_차로군포화도;

	public double vSB_LT_차로군운영지체;

	public double vSB_TH_차로군운영지체;

	public double vSB_RT_차로군운영지체;

	public double vWB_LT_차로군운영지체;

	public double vWB_TH_차로군운영지체;

	public double vWB_RT_차로군운영지체;

	public double vNB_LT_차로군운영지체;

	public double vNB_TH_차로군운영지체;

	public double vNB_RT_차로군운영지체;

	public double vEB_LT_차로군운영지체;

	public double vEB_TH_차로군운영지체;

	public double vEB_RT_차로군운영지체;

	public string vSB_LT_차로군서비스수준 = "";

	public string vSB_TH_차로군서비스수준 = "";

	public string vSB_RT_차로군서비스수준 = "";

	public string vWB_LT_차로군서비스수준 = "";

	public string vWB_TH_차로군서비스수준 = "";

	public string vWB_RT_차로군서비스수준 = "";

	public string vNB_LT_차로군서비스수준 = "";

	public string vNB_TH_차로군서비스수준 = "";

	public string vNB_RT_차로군서비스수준 = "";

	public string vEB_LT_차로군서비스수준 = "";

	public string vEB_TH_차로군서비스수준 = "";

	public string vEB_RT_차로군서비스수준 = "";

	public double vSB_접근로교통량pcph;

	public double vWB_접근로교통량pcph;

	public double vNB_접근로교통량pcph;

	public double vEB_접근로교통량pcph;

	public double vSB_접근로운영지체;

	public double vWB_접근로운영지체;

	public double vNB_접근로운영지체;

	public double vEB_접근로운영지체;

	public string vSB_접근로서비스수준 = "";

	public string vWB_접근로서비스수준 = "";

	public string vNB_접근로서비스수준 = "";

	public string vEB_접근로서비스수준 = "";

	public double v교차로지체;

	public double v주도로교통량pcph;

	public double v주도로교통량비;

	public double v기울기;

	public double v상충횟수;

	public void 보정교통량산출()
	{
		if (vdSB_접근로활성 && vdWB_접근로활성 && vdNB_접근로활성 && vdEB_접근로활성)
		{
			if (vSB_LT_소형교통량 == 0m && vSB_LT_대형교통량 == 0m)
			{
				vSB_LT_중차량환산계수 = 1.0;
			}
			else
			{
				vSB_LT_중차량환산계수 = (double)(1m / (1m + vSB_LT_대형교통량 / (vSB_LT_소형교통량 + vSB_LT_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vSB_TH_소형교통량 == 0m && vSB_TH_대형교통량 == 0m)
			{
				vSB_TH_중차량환산계수 = 1.0;
			}
			else
			{
				vSB_TH_중차량환산계수 = (double)(1m / (1m + vSB_TH_대형교통량 / (vSB_TH_소형교통량 + vSB_TH_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vSB_RT_소형교통량 == 0m && vSB_RT_대형교통량 == 0m)
			{
				vSB_RT_중차량환산계수 = 1.0;
			}
			else
			{
				vSB_RT_중차량환산계수 = (double)(1m / (1m + vSB_RT_대형교통량 / (vSB_RT_소형교통량 + vSB_RT_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vWB_LT_소형교통량 == 0m && vWB_LT_대형교통량 == 0m)
			{
				vWB_LT_중차량환산계수 = 1.0;
			}
			else
			{
				vWB_LT_중차량환산계수 = (double)(1m / (1m + vWB_LT_대형교통량 / (vWB_LT_소형교통량 + vWB_LT_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vWB_TH_소형교통량 == 0m && vWB_TH_대형교통량 == 0m)
			{
				vWB_TH_중차량환산계수 = 1.0;
			}
			else
			{
				vWB_TH_중차량환산계수 = (double)(1m / (1m + vWB_TH_대형교통량 / (vWB_TH_소형교통량 + vWB_TH_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vWB_RT_소형교통량 == 0m && vWB_RT_대형교통량 == 0m)
			{
				vWB_RT_중차량환산계수 = 1.0;
			}
			else
			{
				vWB_RT_중차량환산계수 = (double)(1m / (1m + vWB_RT_대형교통량 / (vWB_RT_소형교통량 + vWB_RT_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vNB_LT_소형교통량 == 0m && vNB_LT_대형교통량 == 0m)
			{
				vNB_LT_중차량환산계수 = 1.0;
			}
			else
			{
				vNB_LT_중차량환산계수 = (double)(1m / (1m + vNB_LT_대형교통량 / (vNB_LT_소형교통량 + vNB_LT_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vNB_TH_소형교통량 == 0m && vNB_TH_대형교통량 == 0m)
			{
				vNB_TH_중차량환산계수 = 1.0;
			}
			else
			{
				vNB_TH_중차량환산계수 = (double)(1m / (1m + vNB_TH_대형교통량 / (vNB_TH_소형교통량 + vNB_TH_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vNB_RT_소형교통량 == 0m && vNB_RT_대형교통량 == 0m)
			{
				vNB_RT_중차량환산계수 = 1.0;
			}
			else
			{
				vNB_RT_중차량환산계수 = (double)(1m / (1m + vNB_RT_대형교통량 / (vNB_RT_소형교통량 + vNB_RT_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vEB_LT_소형교통량 == 0m && vEB_LT_대형교통량 == 0m)
			{
				vEB_LT_중차량환산계수 = 1.0;
			}
			else
			{
				vEB_LT_중차량환산계수 = (double)(1m / (1m + vEB_LT_대형교통량 / (vEB_LT_소형교통량 + vEB_LT_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vEB_TH_소형교통량 == 0m && vEB_TH_대형교통량 == 0m)
			{
				vEB_TH_중차량환산계수 = 1.0;
			}
			else
			{
				vEB_TH_중차량환산계수 = (double)(1m / (1m + vEB_TH_대형교통량 / (vEB_TH_소형교통량 + vEB_TH_대형교통량) * (v승용차환산계수 - 1m)));
			}
			if (vEB_RT_소형교통량 == 0m && vEB_RT_대형교통량 == 0m)
			{
				vEB_RT_중차량환산계수 = 1.0;
			}
			else
			{
				vEB_RT_중차량환산계수 = (double)(1m / (1m + vEB_RT_대형교통량 / (vEB_RT_소형교통량 + vEB_RT_대형교통량) * (v승용차환산계수 - 1m)));
			}
		}
		else if (!vdSB_접근로활성 && vdWB_접근로활성 && vdNB_접근로활성 && vdEB_접근로활성)
		{
			vSB_LT_중차량환산계수 = 1.0;
			vSB_TH_중차량환산계수 = 1.0;
			vSB_RT_중차량환산계수 = 1.0;
			vWB_LT_중차량환산계수 = ((vWB_LT_대형교통량 == 0m && vWB_LT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vWB_LT_대형교통량 / (vWB_LT_소형교통량 + vWB_LT_대형교통량) * (v승용차환산계수 - 1m)))));
			vWB_TH_중차량환산계수 = ((vWB_TH_대형교통량 == 0m && vWB_TH_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vWB_TH_대형교통량 / (vWB_TH_소형교통량 + vWB_TH_대형교통량) * (v승용차환산계수 - 1m)))));
			vWB_RT_중차량환산계수 = 1.0;
			vNB_LT_중차량환산계수 = ((vNB_LT_대형교통량 == 0m && vNB_LT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vNB_LT_대형교통량 / (vNB_LT_소형교통량 + vNB_LT_대형교통량) * (v승용차환산계수 - 1m)))));
			vNB_TH_중차량환산계수 = 1.0;
			vNB_RT_중차량환산계수 = ((vNB_RT_대형교통량 == 0m && vNB_RT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vNB_RT_대형교통량 / (vNB_RT_소형교통량 + vNB_RT_대형교통량) * (v승용차환산계수 - 1m)))));
			vEB_LT_중차량환산계수 = 1.0;
			vEB_TH_중차량환산계수 = ((vEB_TH_대형교통량 == 0m && vEB_TH_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vEB_TH_대형교통량 / (vEB_TH_소형교통량 + vEB_TH_대형교통량) * (v승용차환산계수 - 1m)))));
			vEB_RT_중차량환산계수 = ((vEB_RT_대형교통량 == 0m && vEB_RT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vEB_RT_대형교통량 / (vEB_RT_소형교통량 + vEB_RT_대형교통량) * (v승용차환산계수 - 1m)))));
		}
		else if (vdSB_접근로활성 && !vdWB_접근로활성 && vdNB_접근로활성 && vdEB_접근로활성)
		{
			vSB_LT_중차량환산계수 = 1.0;
			vSB_TH_중차량환산계수 = ((vSB_TH_대형교통량 == 0m && vSB_TH_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vSB_TH_대형교통량 / (vSB_TH_소형교통량 + vSB_TH_대형교통량) * (v승용차환산계수 - 1m)))));
			vSB_RT_중차량환산계수 = ((vSB_RT_대형교통량 == 0m && vSB_RT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vSB_RT_대형교통량 / (vSB_RT_소형교통량 + vSB_RT_대형교통량) * (v승용차환산계수 - 1m)))));
			vWB_LT_중차량환산계수 = 1.0;
			vWB_TH_중차량환산계수 = 1.0;
			vWB_RT_중차량환산계수 = 1.0;
			vNB_LT_중차량환산계수 = ((vNB_LT_대형교통량 == 0m && vNB_LT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vNB_LT_대형교통량 / (vNB_LT_소형교통량 + vNB_LT_대형교통량) * (v승용차환산계수 - 1m)))));
			vNB_TH_중차량환산계수 = ((vNB_TH_대형교통량 == 0m && vNB_TH_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vNB_TH_대형교통량 / (vNB_TH_소형교통량 + vNB_TH_대형교통량) * (v승용차환산계수 - 1m)))));
			vNB_RT_중차량환산계수 = 1.0;
			vEB_LT_중차량환산계수 = ((vEB_LT_대형교통량 == 0m && vEB_LT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vEB_LT_대형교통량 / (vEB_LT_소형교통량 + vEB_LT_대형교통량) * (v승용차환산계수 - 1m)))));
			vEB_TH_중차량환산계수 = 1.0;
			vEB_RT_중차량환산계수 = ((vEB_RT_대형교통량 == 0m && vEB_RT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vEB_RT_대형교통량 / (vEB_RT_소형교통량 + vEB_RT_대형교통량) * (v승용차환산계수 - 1m)))));
		}
		else if (vdSB_접근로활성 && vdWB_접근로활성 && !vdNB_접근로활성 && vdEB_접근로활성)
		{
			vSB_LT_중차량환산계수 = ((vSB_LT_대형교통량 == 0m && vSB_LT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vSB_LT_대형교통량 / (vSB_LT_소형교통량 + vSB_LT_대형교통량) * (v승용차환산계수 - 1m)))));
			vSB_TH_중차량환산계수 = 1.0;
			vSB_RT_중차량환산계수 = ((vSB_RT_대형교통량 == 0m && vSB_RT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vSB_RT_대형교통량 / (vSB_RT_소형교통량 + vSB_RT_대형교통량) * (v승용차환산계수 - 1m)))));
			vWB_LT_중차량환산계수 = 1.0;
			vWB_TH_중차량환산계수 = ((vWB_TH_대형교통량 == 0m && vWB_TH_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vWB_TH_대형교통량 / (vWB_TH_소형교통량 + vWB_TH_대형교통량) * (v승용차환산계수 - 1m)))));
			vWB_RT_중차량환산계수 = ((vWB_RT_대형교통량 == 0m && vWB_RT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vWB_RT_대형교통량 / (vWB_RT_소형교통량 + vWB_RT_대형교통량) * (v승용차환산계수 - 1m)))));
			vNB_LT_중차량환산계수 = 1.0;
			vNB_TH_중차량환산계수 = 1.0;
			vNB_RT_중차량환산계수 = 1.0;
			vEB_LT_중차량환산계수 = ((vEB_LT_대형교통량 == 0m && vEB_LT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vEB_LT_대형교통량 / (vEB_LT_소형교통량 + vEB_LT_대형교통량) * (v승용차환산계수 - 1m)))));
			vEB_TH_중차량환산계수 = ((vEB_TH_대형교통량 == 0m && vEB_TH_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vEB_TH_대형교통량 / (vEB_TH_소형교통량 + vEB_TH_대형교통량) * (v승용차환산계수 - 1m)))));
			vEB_RT_중차량환산계수 = 1.0;
		}
		else if (vdSB_접근로활성 && vdWB_접근로활성 && vdNB_접근로활성 && !vdEB_접근로활성)
		{
			vSB_LT_중차량환산계수 = ((vSB_LT_대형교통량 == 0m && vSB_LT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vSB_LT_대형교통량 / (vSB_LT_소형교통량 + vSB_LT_대형교통량) * (v승용차환산계수 - 1m)))));
			vSB_TH_중차량환산계수 = ((vSB_TH_대형교통량 == 0m && vSB_TH_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vSB_TH_대형교통량 / (vSB_TH_소형교통량 + vSB_TH_대형교통량) * (v승용차환산계수 - 1m)))));
			vSB_RT_중차량환산계수 = 1.0;
			vWB_LT_중차량환산계수 = ((vWB_LT_대형교통량 == 0m && vWB_LT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vWB_LT_대형교통량 / (vWB_LT_소형교통량 + vWB_LT_대형교통량) * (v승용차환산계수 - 1m)))));
			vWB_TH_중차량환산계수 = 1.0;
			vWB_RT_중차량환산계수 = ((vWB_RT_대형교통량 == 0m && vWB_RT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vWB_RT_대형교통량 / (vWB_RT_소형교통량 + vWB_RT_대형교통량) * (v승용차환산계수 - 1m)))));
			vNB_LT_중차량환산계수 = 1.0;
			vNB_TH_중차량환산계수 = ((vNB_TH_대형교통량 == 0m && vNB_TH_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vNB_TH_대형교통량 / (vNB_TH_소형교통량 + vNB_TH_대형교통량) * (v승용차환산계수 - 1m)))));
			vNB_RT_중차량환산계수 = ((vNB_RT_대형교통량 == 0m && vNB_RT_소형교통량 == 0m) ? 1.0 : ((double)(1m / (1m + vNB_RT_대형교통량 / (vNB_RT_소형교통량 + vNB_RT_대형교통량) * (v승용차환산계수 - 1m)))));
			vEB_LT_중차량환산계수 = 1.0;
			vEB_TH_중차량환산계수 = 1.0;
			vEB_RT_중차량환산계수 = 1.0;
		}
		vSB_LT_보정교통량_pcph = (int)Math.Round(((double)vSB_LT_대형교통량 + (double)vSB_LT_소형교통량) / (double)vPHF / vSB_LT_중차량환산계수);
		vSB_TH_보정교통량_pcph = (int)Math.Round(((double)vSB_TH_대형교통량 + (double)vSB_TH_소형교통량) / (double)vPHF / vSB_TH_중차량환산계수);
		vSB_RT_보정교통량_pcph = (int)Math.Round(((double)vSB_RT_대형교통량 + (double)vSB_RT_소형교통량) / (double)vPHF / vSB_RT_중차량환산계수);
		vWB_LT_보정교통량_pcph = (int)Math.Round(((double)vWB_LT_대형교통량 + (double)vWB_LT_소형교통량) / (double)vPHF / vWB_LT_중차량환산계수);
		vWB_TH_보정교통량_pcph = (int)Math.Round(((double)vWB_TH_대형교통량 + (double)vWB_TH_소형교통량) / (double)vPHF / vWB_TH_중차량환산계수);
		vWB_RT_보정교통량_pcph = (int)Math.Round(((double)vWB_RT_대형교통량 + (double)vWB_RT_소형교통량) / (double)vPHF / vWB_RT_중차량환산계수);
		vNB_LT_보정교통량_pcph = (int)Math.Round(((double)vNB_LT_대형교통량 + (double)vNB_LT_소형교통량) / (double)vPHF / vNB_LT_중차량환산계수);
		vNB_TH_보정교통량_pcph = (int)Math.Round(((double)vNB_TH_대형교통량 + (double)vNB_TH_소형교통량) / (double)vPHF / vNB_TH_중차량환산계수);
		vNB_RT_보정교통량_pcph = (int)Math.Round(((double)vNB_RT_대형교통량 + (double)vNB_RT_소형교통량) / (double)vPHF / vNB_RT_중차량환산계수);
		vEB_LT_보정교통량_pcph = (int)Math.Round(((double)vEB_LT_대형교통량 + (double)vEB_LT_소형교통량) / (double)vPHF / vEB_LT_중차량환산계수);
		vEB_TH_보정교통량_pcph = (int)Math.Round(((double)vEB_TH_대형교통량 + (double)vEB_TH_소형교통량) / (double)vPHF / vEB_TH_중차량환산계수);
		vEB_RT_보정교통량_pcph = (int)Math.Round(((double)vEB_RT_대형교통량 + (double)vEB_RT_소형교통량) / (double)vPHF / vEB_RT_중차량환산계수);
	}

	public void 상충교통량산출()
	{
		if (v주도로선택 == "SB~NB")
		{
			if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
			{
				vSB_LT_상충교통량pcph = vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph;
				vSB_TH_상충교통량pcph = 0.0;
				vSB_RT_상충교통량pcph = 0.0;
				if (vNB_RT_이동류전용차로수 != 0m)
				{
					vWB_LT_상충교통량pcph = vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph;
					vWB_TH_상충교통량pcph = vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph;
					vWB_RT_상충교통량pcph = ((vNB_TH_이동류전체차로수 == 0m) ? 0.0 : (vNB_TH_보정교통량_pcph / (double)vNB_TH_이동류전체차로수));
				}
				else
				{
					vWB_LT_상충교통량pcph = vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph + vNB_RT_보정교통량_pcph / 2.0;
					vWB_TH_상충교통량pcph = vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph + vNB_RT_보정교통량_pcph / 2.0;
					vWB_RT_상충교통량pcph = ((vNB_TH_이동류전체차로수 == 0m) ? (vNB_RT_보정교통량_pcph / 2.0) : (vNB_RT_보정교통량_pcph / 2.0 + vNB_TH_보정교통량_pcph / (double)vNB_TH_이동류전체차로수));
				}
				vNB_LT_상충교통량pcph = vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph;
				vNB_TH_상충교통량pcph = 0.0;
				vNB_RT_상충교통량pcph = 0.0;
				if (vSB_RT_이동류전용차로수 != 0m)
				{
					vEB_LT_상충교통량pcph = vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph;
					vEB_TH_상충교통량pcph = vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph + vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph;
					vEB_RT_상충교통량pcph = ((vSB_TH_이동류전체차로수 == 0m) ? 0.0 : (vSB_TH_보정교통량_pcph / (double)vSB_TH_이동류전체차로수));
				}
				else
				{
					vEB_LT_상충교통량pcph = vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph + vSB_RT_보정교통량_pcph / 2.0;
					vEB_TH_상충교통량pcph = vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph + vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph / 2.0;
					vEB_RT_상충교통량pcph = ((vSB_TH_이동류전체차로수 == 0m) ? 0.0 : (vSB_RT_보정교통량_pcph / 2.0 + vSB_TH_보정교통량_pcph / (double)vSB_TH_이동류전체차로수));
					vEB_RT_상충교통량pcph = ((vSB_TH_이동류전체차로수 == 0m) ? (vSB_RT_보정교통량_pcph / 2.0) : (vSB_RT_보정교통량_pcph / 2.0 + vSB_TH_보정교통량_pcph / (double)vSB_TH_이동류전체차로수));
				}
			}
			else if (vdWB_접근로활성)
			{
				vNB_TH_상충교통량pcph = 0.0;
				vNB_RT_상충교통량pcph = 0.0;
				vSB_LT_상충교통량pcph = vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph;
				vSB_TH_상충교통량pcph = 0.0;
				if (vNB_RT_이동류전용차로수 != 0m)
				{
					vWB_LT_상충교통량pcph = vNB_TH_보정교통량_pcph + vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph;
					vWB_RT_상충교통량pcph = ((vNB_TH_이동류전체차로수 == 0m) ? 0.0 : (vNB_TH_보정교통량_pcph / (double)vNB_TH_이동류전체차로수));
				}
				else
				{
					vWB_LT_상충교통량pcph = vNB_TH_보정교통량_pcph + vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph / 2.0;
					vWB_RT_상충교통량pcph = ((vNB_TH_이동류전체차로수 == 0m) ? 0.0 : (vNB_RT_보정교통량_pcph / 2.0 + vNB_TH_보정교통량_pcph / (double)vNB_TH_이동류전체차로수));
					vWB_RT_상충교통량pcph = ((vNB_TH_이동류전체차로수 == 0m) ? (vNB_RT_보정교통량_pcph / 2.0) : (vNB_RT_보정교통량_pcph / 2.0 + vNB_TH_보정교통량_pcph / (double)vNB_TH_이동류전체차로수));
				}
			}
			else
			{
				vNB_LT_상충교통량pcph = vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph;
				vNB_TH_상충교통량pcph = 0.0;
				vNB_RT_상충교통량pcph = 0.0;
				vSB_TH_상충교통량pcph = 0.0;
				vSB_RT_상충교통량pcph = 0.0;
				if (vSB_RT_이동류전용차로수 != 0m)
				{
					vEB_LT_상충교통량pcph = vSB_TH_보정교통량_pcph + vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph;
					vEB_RT_상충교통량pcph = ((vSB_TH_이동류전체차로수 == 0m) ? 0.0 : (vSB_TH_보정교통량_pcph / (double)vSB_TH_이동류전체차로수));
				}
				else
				{
					vEB_LT_상충교통량pcph = vSB_TH_보정교통량_pcph + vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph / 2.0;
					vEB_RT_상충교통량pcph = ((vSB_TH_이동류전체차로수 == 0m) ? (vSB_RT_보정교통량_pcph / 2.0) : (vSB_RT_보정교통량_pcph / 2.0 + vSB_TH_보정교통량_pcph / (double)vSB_TH_이동류전체차로수));
				}
			}
		}
		else if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
		{
			vWB_LT_상충교통량pcph = vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph;
			vWB_TH_상충교통량pcph = 0.0;
			vWB_RT_상충교통량pcph = 0.0;
			if (vEB_RT_이동류전용차로수 != 0m)
			{
				vNB_LT_상충교통량pcph = vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph;
				vNB_TH_상충교통량pcph = vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph;
				vNB_RT_상충교통량pcph = ((vEB_TH_이동류전체차로수 == 0m) ? 0.0 : (vEB_TH_보정교통량_pcph / (double)vEB_TH_이동류전체차로수));
			}
			else
			{
				vNB_LT_상충교통량pcph = vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph + vEB_RT_보정교통량_pcph / 2.0;
				vNB_TH_상충교통량pcph = vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph + vEB_RT_보정교통량_pcph / 2.0;
				vNB_RT_상충교통량pcph = ((vEB_TH_이동류전체차로수 == 0m) ? (vEB_RT_보정교통량_pcph / 2.0) : (vEB_RT_보정교통량_pcph / 2.0 + vEB_TH_보정교통량_pcph / (double)vEB_TH_이동류전체차로수));
			}
			vEB_LT_상충교통량pcph = vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph;
			vEB_TH_상충교통량pcph = 0.0;
			vEB_RT_상충교통량pcph = 0.0;
			if (vWB_RT_이동류전용차로수 != 0m)
			{
				vSB_LT_상충교통량pcph = vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph;
				vSB_TH_상충교통량pcph = vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph + vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph;
				vSB_RT_상충교통량pcph = ((vWB_TH_이동류전체차로수 == 0m) ? 0.0 : (vWB_TH_보정교통량_pcph / (double)vWB_TH_이동류전체차로수));
			}
			else
			{
				vSB_LT_상충교통량pcph = vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph + vWB_RT_보정교통량_pcph / 2.0;
				vSB_TH_상충교통량pcph = vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph + vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph / 2.0;
				vSB_RT_상충교통량pcph = ((vWB_TH_이동류전체차로수 == 0m) ? (vWB_RT_보정교통량_pcph / 2.0) : (vWB_RT_보정교통량_pcph / 2.0 + vWB_TH_보정교통량_pcph / (double)vWB_TH_이동류전체차로수));
			}
		}
		else if (vdNB_접근로활성)
		{
			vEB_TH_상충교통량pcph = 0.0;
			vEB_RT_상충교통량pcph = 0.0;
			vWB_LT_상충교통량pcph = vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph;
			vWB_TH_상충교통량pcph = 0.0;
			if (vEB_RT_이동류전용차로수 != 0m)
			{
				vNB_LT_상충교통량pcph = vEB_TH_보정교통량_pcph + vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph;
				vNB_RT_상충교통량pcph = ((vEB_TH_이동류전체차로수 == 0m) ? 0.0 : (vEB_TH_보정교통량_pcph / (double)vEB_TH_이동류전체차로수));
			}
			else
			{
				vNB_LT_상충교통량pcph = vEB_TH_보정교통량_pcph + vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph / 2.0;
				vNB_RT_상충교통량pcph = ((vEB_TH_이동류전체차로수 == 0m) ? (vEB_RT_보정교통량_pcph / 2.0) : (vEB_RT_보정교통량_pcph / 2.0 + vEB_TH_보정교통량_pcph / (double)vEB_TH_이동류전체차로수));
			}
		}
		else
		{
			vEB_LT_상충교통량pcph = vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph;
			vEB_TH_상충교통량pcph = 0.0;
			vEB_RT_상충교통량pcph = 0.0;
			vWB_TH_상충교통량pcph = 0.0;
			vWB_RT_상충교통량pcph = 0.0;
			if (vWB_RT_이동류전용차로수 != 0m)
			{
				vSB_LT_상충교통량pcph = vEB_TH_보정교통량_pcph + vEB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph;
				vSB_RT_상충교통량pcph = ((vWB_TH_이동류전체차로수 == 0m) ? 0.0 : (vWB_TH_보정교통량_pcph / (double)vWB_TH_이동류전체차로수));
			}
			else
			{
				vSB_LT_상충교통량pcph = vEB_TH_보정교통량_pcph + vEB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph / 2.0;
				vSB_RT_상충교통량pcph = ((vWB_TH_이동류전체차로수 == 0m) ? (vWB_RT_보정교통량_pcph / 2.0) : (vWB_RT_보정교통량_pcph / 2.0 + vWB_TH_보정교통량_pcph / (double)vWB_TH_이동류전체차로수));
			}
		}
		vSB_LT_상충교통량pcph = Math.Round(vSB_LT_상충교통량pcph, 0);
		vSB_TH_상충교통량pcph = Math.Round(vSB_TH_상충교통량pcph, 0);
		vSB_RT_상충교통량pcph = Math.Round(vSB_RT_상충교통량pcph, 0);
		vNB_LT_상충교통량pcph = Math.Round(vNB_LT_상충교통량pcph, 0);
		vNB_TH_상충교통량pcph = Math.Round(vNB_TH_상충교통량pcph, 0);
		vNB_RT_상충교통량pcph = Math.Round(vNB_RT_상충교통량pcph, 0);
		vWB_LT_상충교통량pcph = Math.Round(vWB_LT_상충교통량pcph, 0);
		vWB_TH_상충교통량pcph = Math.Round(vWB_TH_상충교통량pcph, 0);
		vWB_RT_상충교통량pcph = Math.Round(vWB_RT_상충교통량pcph, 0);
		vEB_LT_상충교통량pcph = Math.Round(vEB_LT_상충교통량pcph, 0);
		vEB_TH_상충교통량pcph = Math.Round(vEB_TH_상충교통량pcph, 0);
		vEB_RT_상충교통량pcph = Math.Round(vEB_RT_상충교통량pcph, 0);
	}

	public void 임계간격및추종시간산출()
	{
		if (v주도로선택 == "SB~NB")
		{
			if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
			{
				vSB_LT_임계간격 = 임계간격산출("주도로", "좌", v차로형태);
				vSB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
				vSB_RT_임계간격 = 임계간격산출("주도로", "우", v차로형태);
				vWB_LT_임계간격 = 임계간격산출("부도로", "좌", v차로형태);
				vWB_TH_임계간격 = 임계간격산출("부도로", "직", v차로형태);
				vWB_RT_임계간격 = 임계간격산출("부도로", "우", v차로형태);
				vNB_LT_임계간격 = 임계간격산출("주도로", "좌", v차로형태);
				vNB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
				vNB_RT_임계간격 = 임계간격산출("주도로", "우", v차로형태);
				vEB_LT_임계간격 = 임계간격산출("부도로", "좌", v차로형태);
				vEB_TH_임계간격 = 임계간격산출("부도로", "직", v차로형태);
				vEB_RT_임계간격 = 임계간격산출("부도로", "우", v차로형태);
				vSB_LT_추종시간 = 추종시간산출("주도로", "좌", v차로형태);
				vSB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
				vSB_RT_추종시간 = 추종시간산출("주도로", "우", v차로형태);
				vWB_LT_추종시간 = 추종시간산출("부도로", "좌", v차로형태);
				vWB_TH_추종시간 = 추종시간산출("부도로", "직", v차로형태);
				vWB_RT_추종시간 = 추종시간산출("부도로", "우", v차로형태);
				vNB_LT_추종시간 = 추종시간산출("주도로", "좌", v차로형태);
				vNB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
				vNB_RT_추종시간 = 추종시간산출("주도로", "우", v차로형태);
				vEB_LT_추종시간 = 추종시간산출("부도로", "좌", v차로형태);
				vEB_TH_추종시간 = 추종시간산출("부도로", "직", v차로형태);
				vEB_RT_추종시간 = 추종시간산출("부도로", "우", v차로형태);
			}
			else if (vdWB_접근로활성)
			{
				vSB_LT_임계간격 = 임계간격산출("주도로", "좌", v차로형태);
				vSB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
				vSB_RT_임계간격 = 0.0;
				vWB_LT_임계간격 = 임계간격산출("부도로", "좌", v차로형태);
				vWB_TH_임계간격 = 0.0;
				vWB_RT_임계간격 = 임계간격산출("부도로", "우", v차로형태);
				vNB_LT_임계간격 = 0.0;
				vNB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
				vNB_RT_임계간격 = 임계간격산출("주도로", "우", v차로형태);
				vEB_LT_임계간격 = 0.0;
				vEB_TH_임계간격 = 0.0;
				vEB_RT_임계간격 = 0.0;
				vSB_LT_추종시간 = 추종시간산출("주도로", "좌", v차로형태);
				vSB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
				vSB_RT_추종시간 = 0.0;
				vWB_LT_추종시간 = 추종시간산출("부도로", "좌", v차로형태);
				vWB_TH_추종시간 = 0.0;
				vWB_RT_추종시간 = 추종시간산출("부도로", "우", v차로형태);
				vNB_LT_추종시간 = 0.0;
				vNB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
				vNB_RT_추종시간 = 추종시간산출("주도로", "우", v차로형태);
				vEB_LT_추종시간 = 0.0;
				vEB_TH_추종시간 = 0.0;
				vEB_RT_추종시간 = 0.0;
			}
			else
			{
				vSB_LT_임계간격 = 0.0;
				vSB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
				vSB_RT_임계간격 = 임계간격산출("주도로", "우", v차로형태);
				vWB_LT_임계간격 = 0.0;
				vWB_TH_임계간격 = 0.0;
				vWB_RT_임계간격 = 0.0;
				vNB_LT_임계간격 = 임계간격산출("주도로", "좌", v차로형태);
				vNB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
				vNB_RT_임계간격 = 0.0;
				vEB_LT_임계간격 = 임계간격산출("부도로", "좌", v차로형태);
				vEB_TH_임계간격 = 0.0;
				vEB_RT_임계간격 = 임계간격산출("부도로", "우", v차로형태);
				vSB_LT_추종시간 = 0.0;
				vSB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
				vSB_RT_추종시간 = 추종시간산출("주도로", "우", v차로형태);
				vWB_LT_추종시간 = 0.0;
				vWB_TH_추종시간 = 0.0;
				vWB_RT_추종시간 = 0.0;
				vNB_LT_추종시간 = 추종시간산출("주도로", "좌", v차로형태);
				vNB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
				vNB_RT_추종시간 = 0.0;
				vEB_LT_추종시간 = 추종시간산출("부도로", "좌", v차로형태);
				vEB_TH_추종시간 = 0.0;
				vEB_RT_추종시간 = 추종시간산출("부도로", "우", v차로형태);
			}
		}
		else if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
		{
			vSB_LT_임계간격 = 임계간격산출("부도로", "좌", v차로형태);
			vSB_TH_임계간격 = 임계간격산출("부도로", "직", v차로형태);
			vSB_RT_임계간격 = 임계간격산출("부도로", "우", v차로형태);
			vWB_LT_임계간격 = 임계간격산출("주도로", "좌", v차로형태);
			vWB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
			vWB_RT_임계간격 = 임계간격산출("주도로", "우", v차로형태);
			vNB_LT_임계간격 = 임계간격산출("부도로", "좌", v차로형태);
			vNB_TH_임계간격 = 임계간격산출("부도로", "직", v차로형태);
			vNB_RT_임계간격 = 임계간격산출("부도로", "우", v차로형태);
			vEB_LT_임계간격 = 임계간격산출("주도로", "좌", v차로형태);
			vEB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
			vEB_RT_임계간격 = 임계간격산출("주도로", "우", v차로형태);
			vSB_LT_추종시간 = 추종시간산출("부도로", "좌", v차로형태);
			vSB_TH_추종시간 = 추종시간산출("부도로", "직", v차로형태);
			vSB_RT_추종시간 = 추종시간산출("부도로", "우", v차로형태);
			vWB_LT_추종시간 = 추종시간산출("주도로", "좌", v차로형태);
			vWB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
			vWB_RT_추종시간 = 추종시간산출("주도로", "우", v차로형태);
			vNB_LT_추종시간 = 추종시간산출("부도로", "좌", v차로형태);
			vNB_TH_추종시간 = 추종시간산출("부도로", "직", v차로형태);
			vNB_RT_추종시간 = 추종시간산출("부도로", "우", v차로형태);
			vEB_LT_추종시간 = 추종시간산출("주도로", "좌", v차로형태);
			vEB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
			vEB_RT_추종시간 = 추종시간산출("주도로", "우", v차로형태);
		}
		else if (vdNB_접근로활성)
		{
			vSB_LT_임계간격 = 0.0;
			vSB_TH_임계간격 = 0.0;
			vSB_RT_임계간격 = 0.0;
			vWB_LT_임계간격 = 임계간격산출("주도로", "좌", v차로형태);
			vWB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
			vWB_RT_임계간격 = 0.0;
			vNB_LT_임계간격 = 임계간격산출("부도로", "좌", v차로형태);
			vNB_TH_임계간격 = 0.0;
			vNB_RT_임계간격 = 임계간격산출("부도로", "우", v차로형태);
			vEB_LT_임계간격 = 0.0;
			vEB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
			vEB_RT_임계간격 = 임계간격산출("주도로", "우", v차로형태);
			vSB_LT_추종시간 = 0.0;
			vSB_TH_추종시간 = 0.0;
			vSB_RT_추종시간 = 0.0;
			vWB_LT_추종시간 = 추종시간산출("주도로", "좌", v차로형태);
			vWB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
			vWB_RT_추종시간 = 0.0;
			vNB_LT_추종시간 = 추종시간산출("부도로", "좌", v차로형태);
			vNB_TH_추종시간 = 0.0;
			vNB_RT_추종시간 = 추종시간산출("부도로", "우", v차로형태);
			vEB_LT_추종시간 = 0.0;
			vEB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
			vEB_RT_추종시간 = 추종시간산출("주도로", "우", v차로형태);
		}
		else
		{
			vSB_LT_임계간격 = 임계간격산출("부도로", "좌", v차로형태);
			vSB_TH_임계간격 = 0.0;
			vSB_RT_임계간격 = 임계간격산출("부도로", "우", v차로형태);
			vWB_LT_임계간격 = 0.0;
			vWB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
			vWB_RT_임계간격 = 임계간격산출("주도로", "우", v차로형태);
			vNB_LT_임계간격 = 0.0;
			vNB_TH_임계간격 = 0.0;
			vNB_RT_임계간격 = 0.0;
			vEB_LT_임계간격 = 임계간격산출("주도로", "좌", v차로형태);
			vEB_TH_임계간격 = 임계간격산출("주도로", "직", v차로형태);
			vEB_RT_임계간격 = 0.0;
			vSB_LT_추종시간 = 추종시간산출("부도로", "좌", v차로형태);
			vSB_TH_추종시간 = 0.0;
			vSB_RT_추종시간 = 추종시간산출("부도로", "우", v차로형태);
			vWB_LT_추종시간 = 0.0;
			vWB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
			vWB_RT_추종시간 = 추종시간산출("주도로", "우", v차로형태);
			vNB_LT_추종시간 = 0.0;
			vNB_TH_추종시간 = 0.0;
			vNB_RT_추종시간 = 0.0;
			vEB_LT_추종시간 = 추종시간산출("주도로", "좌", v차로형태);
			vEB_TH_추종시간 = 추종시간산출("주도로", "직", v차로형태);
			vEB_RT_추종시간 = 0.0;
		}
	}

	public void 잠재용량산출()
	{
		if (vSB_LT_상충교통량pcph <= 0.0 || vSB_LT_임계간격 <= 0.0 || vSB_LT_추종시간 <= 0.0)
		{
			vSB_LT_잠재용량pcph = 0.0;
		}
		else
		{
			vSB_LT_잠재용량pcph = 잠재용량(vSB_LT_상충교통량pcph, vSB_LT_임계간격, vSB_LT_추종시간);
		}
		if (vSB_TH_상충교통량pcph <= 0.0 || vSB_TH_임계간격 <= 0.0 || vSB_TH_추종시간 <= 0.0)
		{
			vSB_TH_잠재용량pcph = 0.0;
		}
		else
		{
			vSB_TH_잠재용량pcph = 잠재용량(vSB_TH_상충교통량pcph, vSB_TH_임계간격, vSB_TH_추종시간);
		}
		if (vSB_RT_상충교통량pcph <= 0.0 || vSB_RT_임계간격 <= 0.0 || vSB_RT_추종시간 <= 0.0)
		{
			vSB_RT_잠재용량pcph = 0.0;
		}
		else
		{
			vSB_RT_잠재용량pcph = 잠재용량(vSB_RT_상충교통량pcph, vSB_RT_임계간격, vSB_RT_추종시간);
		}
		if (vWB_LT_상충교통량pcph <= 0.0 || vWB_LT_임계간격 <= 0.0 || vWB_LT_추종시간 <= 0.0)
		{
			vWB_LT_잠재용량pcph = 0.0;
		}
		else
		{
			vWB_LT_잠재용량pcph = 잠재용량(vWB_LT_상충교통량pcph, vWB_LT_임계간격, vWB_LT_추종시간);
		}
		if (vWB_TH_상충교통량pcph <= 0.0 || vWB_TH_임계간격 <= 0.0 || vWB_TH_추종시간 <= 0.0)
		{
			vWB_TH_잠재용량pcph = 0.0;
		}
		else
		{
			vWB_TH_잠재용량pcph = 잠재용량(vWB_TH_상충교통량pcph, vWB_TH_임계간격, vWB_TH_추종시간);
		}
		if (vWB_RT_상충교통량pcph <= 0.0 || vWB_RT_임계간격 <= 0.0 || vWB_RT_추종시간 <= 0.0)
		{
			vWB_RT_잠재용량pcph = 0.0;
		}
		else
		{
			vWB_RT_잠재용량pcph = 잠재용량(vWB_RT_상충교통량pcph, vWB_RT_임계간격, vWB_RT_추종시간);
		}
		if (vNB_LT_상충교통량pcph <= 0.0 || vNB_LT_임계간격 <= 0.0 || vNB_LT_추종시간 <= 0.0)
		{
			vNB_LT_잠재용량pcph = 0.0;
		}
		else
		{
			vNB_LT_잠재용량pcph = 잠재용량(vNB_LT_상충교통량pcph, vNB_LT_임계간격, vNB_LT_추종시간);
		}
		if (vNB_TH_상충교통량pcph <= 0.0 || vNB_TH_임계간격 <= 0.0 || vNB_TH_추종시간 <= 0.0)
		{
			vNB_TH_잠재용량pcph = 0.0;
		}
		else
		{
			vNB_TH_잠재용량pcph = 잠재용량(vNB_TH_상충교통량pcph, vNB_TH_임계간격, vNB_TH_추종시간);
		}
		if (vNB_RT_상충교통량pcph <= 0.0 || vNB_RT_임계간격 <= 0.0 || vNB_RT_추종시간 <= 0.0)
		{
			vNB_RT_잠재용량pcph = 0.0;
		}
		else
		{
			vNB_RT_잠재용량pcph = 잠재용량(vNB_RT_상충교통량pcph, vNB_RT_임계간격, vNB_RT_추종시간);
		}
		if (vEB_LT_상충교통량pcph <= 0.0 || vEB_LT_임계간격 <= 0.0 || vEB_LT_추종시간 <= 0.0)
		{
			vEB_LT_잠재용량pcph = 0.0;
		}
		else
		{
			vEB_LT_잠재용량pcph = 잠재용량(vEB_LT_상충교통량pcph, vEB_LT_임계간격, vEB_LT_추종시간);
		}
		if (vEB_TH_상충교통량pcph <= 0.0 || vEB_TH_임계간격 <= 0.0 || vEB_TH_추종시간 <= 0.0)
		{
			vEB_TH_잠재용량pcph = 0.0;
		}
		else
		{
			vEB_TH_잠재용량pcph = 잠재용량(vEB_TH_상충교통량pcph, vEB_TH_임계간격, vEB_TH_추종시간);
		}
		if (vEB_RT_상충교통량pcph <= 0.0 || vEB_RT_임계간격 <= 0.0 || vEB_RT_추종시간 <= 0.0)
		{
			vEB_RT_잠재용량pcph = 0.0;
		}
		else
		{
			vEB_RT_잠재용량pcph = 잠재용량(vEB_RT_상충교통량pcph, vEB_RT_임계간격, vEB_RT_추종시간);
		}
	}

	public void 수요에따른용량비산출()
	{
		if (vSB_LT_잠재용량pcph != 0.0)
		{
			vSB_LT_수요에따른용량비 = vSB_LT_보정교통량_pcph / vSB_LT_잠재용량pcph;
		}
		else
		{
			vSB_LT_수요에따른용량비 = 0.0;
		}
		if (vSB_TH_잠재용량pcph != 0.0)
		{
			vSB_TH_수요에따른용량비 = vSB_TH_보정교통량_pcph / vSB_TH_잠재용량pcph;
		}
		else
		{
			vSB_TH_수요에따른용량비 = 0.0;
		}
		if (vSB_RT_잠재용량pcph != 0.0)
		{
			vSB_RT_수요에따른용량비 = vSB_RT_보정교통량_pcph / vSB_RT_잠재용량pcph;
		}
		else
		{
			vSB_RT_수요에따른용량비 = 0.0;
		}
		if (vWB_LT_잠재용량pcph != 0.0)
		{
			vWB_LT_수요에따른용량비 = vWB_LT_보정교통량_pcph / vWB_LT_잠재용량pcph;
		}
		else
		{
			vWB_LT_수요에따른용량비 = 0.0;
		}
		if (vWB_TH_잠재용량pcph != 0.0)
		{
			vWB_TH_수요에따른용량비 = vWB_TH_보정교통량_pcph / vWB_TH_잠재용량pcph;
		}
		else
		{
			vWB_TH_수요에따른용량비 = 0.0;
		}
		if (vWB_RT_잠재용량pcph != 0.0)
		{
			vWB_RT_수요에따른용량비 = vWB_RT_보정교통량_pcph / vWB_RT_잠재용량pcph;
		}
		else
		{
			vWB_RT_수요에따른용량비 = 0.0;
		}
		if (vNB_LT_잠재용량pcph != 0.0)
		{
			vNB_LT_수요에따른용량비 = vNB_LT_보정교통량_pcph / vNB_LT_잠재용량pcph;
		}
		else
		{
			vNB_LT_수요에따른용량비 = 0.0;
		}
		if (vNB_TH_잠재용량pcph != 0.0)
		{
			vNB_TH_수요에따른용량비 = vNB_TH_보정교통량_pcph / vNB_TH_잠재용량pcph;
		}
		else
		{
			vNB_TH_수요에따른용량비 = 0.0;
		}
		if (vNB_RT_잠재용량pcph != 0.0)
		{
			vNB_RT_수요에따른용량비 = vNB_RT_보정교통량_pcph / vNB_RT_잠재용량pcph;
		}
		else
		{
			vNB_RT_수요에따른용량비 = 0.0;
		}
		if (vEB_LT_잠재용량pcph != 0.0)
		{
			vEB_LT_수요에따른용량비 = vEB_LT_보정교통량_pcph / vEB_LT_잠재용량pcph;
		}
		else
		{
			vEB_LT_수요에따른용량비 = 0.0;
		}
		if (vEB_TH_잠재용량pcph != 0.0)
		{
			vEB_TH_수요에따른용량비 = vEB_TH_보정교통량_pcph / vEB_TH_잠재용량pcph;
		}
		else
		{
			vEB_TH_수요에따른용량비 = 0.0;
		}
		if (vEB_RT_잠재용량pcph != 0.0)
		{
			vEB_RT_수요에따른용량비 = vEB_RT_보정교통량_pcph / vEB_RT_잠재용량pcph;
		}
		else
		{
			vEB_RT_수요에따른용량비 = 0.0;
		}
	}

	public void 저항계수산출()
	{
		if (vSB_LT_수요에따른용량비 != 0.0)
		{
			vSB_LT_저항계수 = -1.0 * Math.Pow(0.04 * vSB_LT_수요에따른용량비, 2.0) - 0.64 * vSB_LT_수요에따른용량비 + 1.0;
		}
		else
		{
			vSB_LT_저항계수 = 0.0;
		}
		vSB_LT_저항계수 = Math.Round(vSB_LT_저항계수, 2);
		if (vSB_TH_수요에따른용량비 != 0.0)
		{
			vSB_TH_저항계수 = -1.0 * Math.Pow(0.04 * vSB_TH_수요에따른용량비, 2.0) - 0.64 * vSB_TH_수요에따른용량비 + 1.0;
		}
		else
		{
			vSB_TH_저항계수 = 0.0;
		}
		vSB_TH_저항계수 = Math.Round(vSB_TH_저항계수, 2);
		if (vSB_RT_수요에따른용량비 != 0.0)
		{
			vSB_RT_저항계수 = -1.0 * Math.Pow(0.04 * vSB_RT_수요에따른용량비, 2.0) - 0.64 * vSB_RT_수요에따른용량비 + 1.0;
		}
		else
		{
			vSB_RT_저항계수 = 0.0;
		}
		vSB_RT_저항계수 = Math.Round(vSB_RT_저항계수, 2);
		if (vWB_LT_수요에따른용량비 != 0.0)
		{
			vWB_LT_저항계수 = -1.0 * Math.Pow(0.04 * vWB_LT_수요에따른용량비, 2.0) - 0.64 * vWB_LT_수요에따른용량비 + 1.0;
		}
		else
		{
			vWB_LT_저항계수 = 0.0;
		}
		vWB_LT_저항계수 = Math.Round(vWB_LT_저항계수, 2);
		if (vWB_TH_수요에따른용량비 != 0.0)
		{
			vWB_TH_저항계수 = -1.0 * Math.Pow(0.04 * vWB_TH_수요에따른용량비, 2.0) - 0.64 * vWB_TH_수요에따른용량비 + 1.0;
		}
		else
		{
			vWB_TH_저항계수 = 0.0;
		}
		vWB_TH_저항계수 = Math.Round(vWB_TH_저항계수, 2);
		if (vWB_RT_수요에따른용량비 != 0.0)
		{
			vWB_RT_저항계수 = -1.0 * Math.Pow(0.04 * vWB_RT_수요에따른용량비, 2.0) - 0.64 * vWB_RT_수요에따른용량비 + 1.0;
		}
		else
		{
			vWB_RT_저항계수 = 0.0;
		}
		vWB_RT_저항계수 = Math.Round(vWB_RT_저항계수, 2);
		if (vNB_LT_수요에따른용량비 != 0.0)
		{
			vNB_LT_저항계수 = -1.0 * Math.Pow(0.04 * vNB_LT_수요에따른용량비, 2.0) - 0.64 * vNB_LT_수요에따른용량비 + 1.0;
		}
		else
		{
			vNB_LT_저항계수 = 0.0;
		}
		vNB_LT_저항계수 = Math.Round(vNB_LT_저항계수, 2);
		if (vNB_TH_수요에따른용량비 != 0.0)
		{
			vNB_TH_저항계수 = -1.0 * Math.Pow(0.04 * vNB_TH_수요에따른용량비, 2.0) - 0.64 * vNB_TH_수요에따른용량비 + 1.0;
		}
		else
		{
			vNB_TH_저항계수 = 0.0;
		}
		vNB_TH_저항계수 = Math.Round(vNB_TH_저항계수, 2);
		if (vNB_RT_수요에따른용량비 != 0.0)
		{
			vNB_RT_저항계수 = -1.0 * Math.Pow(0.04 * vNB_RT_수요에따른용량비, 2.0) - 0.64 * vNB_RT_수요에따른용량비 + 1.0;
		}
		else
		{
			vNB_RT_저항계수 = 0.0;
		}
		vNB_RT_저항계수 = Math.Round(vNB_RT_저항계수, 2);
		if (vEB_LT_수요에따른용량비 != 0.0)
		{
			vEB_LT_저항계수 = -1.0 * Math.Pow(0.04 * vEB_LT_수요에따른용량비, 2.0) - 0.64 * vEB_LT_수요에따른용량비 + 1.0;
		}
		else
		{
			vEB_LT_저항계수 = 0.0;
		}
		vEB_LT_저항계수 = Math.Round(vEB_LT_저항계수, 2);
		if (vEB_TH_수요에따른용량비 != 0.0)
		{
			vEB_TH_저항계수 = -1.0 * Math.Pow(0.04 * vEB_TH_수요에따른용량비, 2.0) - 0.64 * vEB_TH_수요에따른용량비 + 1.0;
		}
		else
		{
			vEB_TH_저항계수 = 0.0;
		}
		vEB_TH_저항계수 = Math.Round(vEB_TH_저항계수, 2);
		if (vEB_RT_수요에따른용량비 != 0.0)
		{
			vEB_RT_저항계수 = -1.0 * Math.Pow(0.04 * vEB_RT_수요에따른용량비, 2.0) - 0.64 * vEB_RT_수요에따른용량비 + 1.0;
		}
		else
		{
			vEB_RT_저항계수 = 0.0;
		}
		vEB_RT_저항계수 = Math.Round(vEB_RT_저항계수, 2);
	}

	public void 실제용량산출()
	{
		if (v주도로선택 == "SB~NB")
		{
			if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
			{
				vSB_LT_실제용량 = vSB_LT_잠재용량pcph;
				vSB_TH_실제용량 = 0.0;
				vSB_RT_실제용량 = 0.0;
				vWB_LT_실제용량 = vWB_LT_잠재용량pcph * vSB_LT_저항계수 * vNB_LT_저항계수 * vEB_TH_저항계수 * vEB_RT_저항계수;
				vWB_TH_실제용량 = vWB_TH_잠재용량pcph * vSB_LT_저항계수 * vNB_LT_저항계수;
				vWB_RT_실제용량 = vWB_RT_잠재용량pcph;
				vNB_LT_실제용량 = vNB_LT_잠재용량pcph;
				vNB_TH_실제용량 = 0.0;
				vNB_RT_실제용량 = 0.0;
				vEB_LT_실제용량 = vEB_LT_잠재용량pcph * vSB_LT_저항계수 * vNB_LT_저항계수 * vWB_TH_저항계수 * vWB_RT_저항계수;
				vEB_TH_실제용량 = vEB_TH_잠재용량pcph * vSB_LT_저항계수 * vNB_LT_저항계수;
				vEB_RT_실제용량 = vEB_RT_잠재용량pcph;
			}
			else if (vdWB_접근로활성)
			{
				vSB_LT_실제용량 = vSB_LT_잠재용량pcph;
				vSB_TH_실제용량 = 0.0;
				vSB_RT_실제용량 = 0.0;
				vWB_LT_실제용량 = vWB_LT_잠재용량pcph * vSB_LT_저항계수;
				vWB_TH_실제용량 = 0.0;
				vWB_RT_실제용량 = vWB_RT_잠재용량pcph;
				vNB_LT_실제용량 = 0.0;
				vNB_TH_실제용량 = 0.0;
				vNB_RT_실제용량 = 0.0;
				vEB_LT_실제용량 = 0.0;
				vEB_TH_실제용량 = 0.0;
				vEB_RT_실제용량 = 0.0;
			}
			else
			{
				vSB_LT_실제용량 = 0.0;
				vSB_TH_실제용량 = 0.0;
				vSB_RT_실제용량 = 0.0;
				vWB_LT_실제용량 = 0.0;
				vWB_TH_실제용량 = 0.0;
				vWB_RT_실제용량 = 0.0;
				vNB_LT_실제용량 = vNB_LT_잠재용량pcph;
				vNB_TH_실제용량 = 0.0;
				vNB_RT_실제용량 = 0.0;
				vEB_LT_실제용량 = vEB_LT_잠재용량pcph * vNB_LT_저항계수;
				vEB_TH_실제용량 = 0.0;
				vEB_RT_실제용량 = vEB_RT_잠재용량pcph;
			}
		}
		else if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
		{
			vSB_LT_실제용량 = vSB_LT_잠재용량pcph * vEB_LT_저항계수 * vWB_LT_저항계수 * vNB_TH_저항계수 * vNB_RT_저항계수;
			vSB_TH_실제용량 = vSB_TH_잠재용량pcph * vEB_LT_저항계수 * vWB_LT_저항계수;
			vSB_RT_실제용량 = vSB_RT_잠재용량pcph;
			vWB_LT_실제용량 = vWB_LT_잠재용량pcph;
			vWB_TH_실제용량 = 0.0;
			vWB_RT_실제용량 = 0.0;
			vNB_LT_실제용량 = vNB_LT_잠재용량pcph * vEB_LT_저항계수 * vWB_LT_저항계수 * vSB_TH_저항계수 * vSB_RT_저항계수;
			vNB_TH_실제용량 = vNB_TH_잠재용량pcph * vEB_LT_저항계수 * vWB_LT_저항계수;
			vNB_RT_실제용량 = vNB_RT_잠재용량pcph;
			vEB_LT_실제용량 = vEB_LT_잠재용량pcph;
			vEB_TH_실제용량 = 0.0;
			vEB_RT_실제용량 = 0.0;
		}
		else if (vdNB_접근로활성)
		{
			vSB_LT_실제용량 = 0.0;
			vSB_TH_실제용량 = 0.0;
			vSB_RT_실제용량 = 0.0;
			vWB_LT_실제용량 = vWB_LT_잠재용량pcph;
			vWB_TH_실제용량 = 0.0;
			vWB_RT_실제용량 = 0.0;
			vNB_LT_실제용량 = vNB_LT_잠재용량pcph * vWB_LT_저항계수;
			vNB_TH_실제용량 = 0.0;
			vNB_RT_실제용량 = vNB_RT_잠재용량pcph;
			vEB_LT_실제용량 = 0.0;
			vEB_TH_실제용량 = 0.0;
			vEB_RT_실제용량 = 0.0;
		}
		else
		{
			vSB_LT_실제용량 = vSB_LT_잠재용량pcph * vEB_LT_저항계수;
			vSB_TH_실제용량 = 0.0;
			vSB_RT_실제용량 = vSB_RT_잠재용량pcph;
			vWB_LT_실제용량 = 0.0;
			vWB_TH_실제용량 = 0.0;
			vWB_RT_실제용량 = 0.0;
			vNB_LT_실제용량 = 0.0;
			vNB_TH_실제용량 = 0.0;
			vNB_RT_실제용량 = 0.0;
			vEB_LT_실제용량 = vEB_LT_잠재용량pcph;
			vEB_TH_실제용량 = 0.0;
			vEB_RT_실제용량 = 0.0;
		}
		vSB_LT_실제용량 = Math.Round(vSB_LT_실제용량, 0);
		vSB_TH_실제용량 = Math.Round(vSB_TH_실제용량, 0);
		vSB_RT_실제용량 = Math.Round(vSB_RT_실제용량, 0);
		vWB_LT_실제용량 = Math.Round(vWB_LT_실제용량, 0);
		vWB_TH_실제용량 = Math.Round(vWB_TH_실제용량, 0);
		vWB_RT_실제용량 = Math.Round(vWB_RT_실제용량, 0);
		vNB_LT_실제용량 = Math.Round(vNB_LT_실제용량, 0);
		vNB_TH_실제용량 = Math.Round(vNB_TH_실제용량, 0);
		vNB_RT_실제용량 = Math.Round(vNB_RT_실제용량, 0);
		vEB_LT_실제용량 = Math.Round(vEB_LT_실제용량, 0);
		vEB_TH_실제용량 = Math.Round(vEB_TH_실제용량, 0);
		vEB_RT_실제용량 = Math.Round(vEB_RT_실제용량, 0);
	}

	public void 차로군구분()
	{
		if (v주도로선택 == "SB~NB")
		{
			if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
			{
				vSB_차로배분 = "좌";
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_차로배분 = "좌/직/우";
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_차로배분 = "좌/직우";
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_차로배분 = "좌직/우";
				}
				else
				{
					vWB_차로배분 = "좌직우";
				}
				vNB_차로배분 = "좌";
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_차로배분 = "좌/직/우";
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_차로배분 = "좌/직우";
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_차로배분 = "좌직/우";
				}
				else
				{
					vEB_차로배분 = "좌직우";
				}
			}
			else if (vdWB_접근로활성)
			{
				vSB_차로배분 = "좌";
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_차로배분 = "좌/우";
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_차로배분 = "좌/우";
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_차로배분 = "좌/우";
				}
				else
				{
					vWB_차로배분 = "좌우";
				}
				vNB_차로배분 = "";
				vEB_차로배분 = "닫힘";
			}
			else
			{
				vSB_차로배분 = "";
				vWB_차로배분 = "닫힘";
				vNB_차로배분 = "좌";
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_차로배분 = "좌/우";
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_차로배분 = "좌/우";
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_차로배분 = "좌/우";
				}
				else
				{
					vEB_차로배분 = "좌우";
				}
			}
		}
		else if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_차로배분 = "좌/직/우";
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_차로배분 = "좌/직우";
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_차로배분 = "좌직/우";
			}
			else
			{
				vSB_차로배분 = "좌직우";
			}
			vWB_차로배분 = "좌";
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_차로배분 = "좌/직/우";
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_차로배분 = "좌/직우";
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_차로배분 = "좌직/우";
			}
			else
			{
				vNB_차로배분 = "좌직우";
			}
			vEB_차로배분 = "좌";
		}
		else if (vdNB_접근로활성)
		{
			vSB_차로배분 = "닫힘";
			vWB_차로배분 = "좌";
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_차로배분 = "좌/우";
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_차로배분 = "좌/우";
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_차로배분 = "좌/우";
			}
			else
			{
				vNB_차로배분 = "좌우";
			}
			vEB_차로배분 = "";
		}
		else
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_차로배분 = "좌/우";
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_차로배분 = "좌/우";
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_차로배분 = "좌/우";
			}
			else
			{
				vSB_차로배분 = "좌우";
			}
			vWB_차로배분 = "";
			vNB_차로배분 = "닫힘";
			vEB_차로배분 = "좌";
		}
	}

	public void 차로군교통량산출()
	{
		if (v주도로선택 == "SB~NB")
		{
			if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
			{
				vSB_LT_차로군교통량pcph = vSB_LT_보정교통량_pcph;
				vSB_TH_차로군교통량pcph = 0.0;
				vSB_RT_차로군교통량pcph = 0.0;
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군교통량pcph = vWB_LT_보정교통량_pcph;
					vWB_TH_차로군교통량pcph = vWB_TH_보정교통량_pcph;
					vWB_RT_차로군교통량pcph = vWB_RT_보정교통량_pcph;
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_LT_차로군교통량pcph = vWB_LT_보정교통량_pcph;
					vWB_TH_차로군교통량pcph = vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph;
					vWB_RT_차로군교통량pcph = 0.0;
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군교통량pcph = 0.0;
					vWB_TH_차로군교통량pcph = vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph;
					vWB_RT_차로군교통량pcph = vWB_RT_보정교통량_pcph;
				}
				else
				{
					vWB_LT_차로군교통량pcph = 0.0;
					vWB_TH_차로군교통량pcph = vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph;
					vWB_RT_차로군교통량pcph = 0.0;
				}
				vNB_LT_차로군교통량pcph = vNB_LT_보정교통량_pcph;
				vNB_TH_차로군교통량pcph = 0.0;
				vNB_RT_차로군교통량pcph = 0.0;
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군교통량pcph = vEB_LT_보정교통량_pcph;
					vEB_TH_차로군교통량pcph = vEB_TH_보정교통량_pcph;
					vEB_RT_차로군교통량pcph = vEB_RT_보정교통량_pcph;
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_LT_차로군교통량pcph = vEB_LT_보정교통량_pcph;
					vEB_TH_차로군교통량pcph = vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph;
					vEB_RT_차로군교통량pcph = 0.0;
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군교통량pcph = 0.0;
					vEB_TH_차로군교통량pcph = vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph;
					vEB_RT_차로군교통량pcph = vEB_RT_보정교통량_pcph;
				}
				else
				{
					vEB_LT_차로군교통량pcph = 0.0;
					vEB_TH_차로군교통량pcph = vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph;
					vEB_RT_차로군교통량pcph = 0.0;
				}
			}
			else if (vdWB_접근로활성)
			{
				vSB_LT_차로군교통량pcph = vSB_LT_보정교통량_pcph;
				vSB_TH_차로군교통량pcph = 0.0;
				vSB_RT_차로군교통량pcph = 0.0;
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군교통량pcph = vWB_LT_보정교통량_pcph;
					vWB_TH_차로군교통량pcph = 0.0;
					vWB_RT_차로군교통량pcph = vWB_RT_보정교통량_pcph;
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_LT_차로군교통량pcph = vWB_LT_보정교통량_pcph;
					vWB_TH_차로군교통량pcph = 0.0;
					vWB_RT_차로군교통량pcph = vWB_RT_보정교통량_pcph;
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군교통량pcph = vWB_LT_보정교통량_pcph;
					vWB_TH_차로군교통량pcph = 0.0;
					vWB_RT_차로군교통량pcph = vWB_RT_보정교통량_pcph;
				}
				else
				{
					vWB_LT_차로군교통량pcph = 0.0;
					vWB_TH_차로군교통량pcph = vWB_LT_보정교통량_pcph + vWB_RT_보정교통량_pcph;
					vWB_RT_차로군교통량pcph = 0.0;
				}
				vNB_LT_차로군교통량pcph = 0.0;
				vNB_TH_차로군교통량pcph = 0.0;
				vNB_RT_차로군교통량pcph = 0.0;
				vEB_LT_차로군교통량pcph = 0.0;
				vEB_TH_차로군교통량pcph = 0.0;
				vEB_RT_차로군교통량pcph = 0.0;
			}
			else
			{
				vSB_LT_차로군교통량pcph = 0.0;
				vSB_TH_차로군교통량pcph = 0.0;
				vSB_RT_차로군교통량pcph = 0.0;
				vWB_LT_차로군교통량pcph = 0.0;
				vWB_TH_차로군교통량pcph = 0.0;
				vWB_RT_차로군교통량pcph = 0.0;
				vNB_LT_차로군교통량pcph = vNB_LT_보정교통량_pcph;
				vNB_TH_차로군교통량pcph = 0.0;
				vNB_RT_차로군교통량pcph = 0.0;
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군교통량pcph = vEB_LT_보정교통량_pcph;
					vEB_TH_차로군교통량pcph = 0.0;
					vEB_RT_차로군교통량pcph = vEB_RT_보정교통량_pcph;
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_LT_차로군교통량pcph = vEB_LT_보정교통량_pcph;
					vEB_TH_차로군교통량pcph = 0.0;
					vEB_RT_차로군교통량pcph = vEB_RT_보정교통량_pcph;
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군교통량pcph = vEB_LT_보정교통량_pcph;
					vEB_TH_차로군교통량pcph = 0.0;
					vEB_RT_차로군교통량pcph = vEB_RT_보정교통량_pcph;
				}
				else
				{
					vEB_LT_차로군교통량pcph = 0.0;
					vEB_TH_차로군교통량pcph = vEB_LT_보정교통량_pcph + vEB_RT_보정교통량_pcph;
					vEB_RT_차로군교통량pcph = 0.0;
				}
			}
		}
		else if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군교통량pcph = vSB_LT_보정교통량_pcph;
				vSB_TH_차로군교통량pcph = vSB_TH_보정교통량_pcph;
				vSB_RT_차로군교통량pcph = vSB_RT_보정교통량_pcph;
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_LT_차로군교통량pcph = vSB_LT_보정교통량_pcph;
				vSB_TH_차로군교통량pcph = vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph;
				vSB_RT_차로군교통량pcph = 0.0;
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군교통량pcph = 0.0;
				vSB_TH_차로군교통량pcph = vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph;
				vSB_RT_차로군교통량pcph = vSB_RT_보정교통량_pcph;
			}
			else
			{
				vSB_LT_차로군교통량pcph = 0.0;
				vSB_TH_차로군교통량pcph = vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph;
				vSB_RT_차로군교통량pcph = 0.0;
			}
			vWB_LT_차로군교통량pcph = vWB_LT_보정교통량_pcph;
			vWB_TH_차로군교통량pcph = 0.0;
			vWB_RT_차로군교통량pcph = 0.0;
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군교통량pcph = vNB_LT_보정교통량_pcph;
				vNB_TH_차로군교통량pcph = vNB_TH_보정교통량_pcph;
				vNB_RT_차로군교통량pcph = vNB_RT_보정교통량_pcph;
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_LT_차로군교통량pcph = vNB_LT_보정교통량_pcph;
				vNB_TH_차로군교통량pcph = vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph;
				vNB_RT_차로군교통량pcph = 0.0;
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군교통량pcph = 0.0;
				vNB_TH_차로군교통량pcph = vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph;
				vNB_RT_차로군교통량pcph = vNB_RT_보정교통량_pcph;
			}
			else
			{
				vNB_LT_차로군교통량pcph = 0.0;
				vNB_TH_차로군교통량pcph = vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph;
				vNB_RT_차로군교통량pcph = 0.0;
			}
			vEB_LT_차로군교통량pcph = vEB_LT_보정교통량_pcph;
			vEB_TH_차로군교통량pcph = 0.0;
			vEB_RT_차로군교통량pcph = 0.0;
		}
		else if (vdNB_접근로활성)
		{
			vSB_LT_차로군교통량pcph = 0.0;
			vSB_TH_차로군교통량pcph = 0.0;
			vSB_RT_차로군교통량pcph = 0.0;
			vWB_LT_차로군교통량pcph = vWB_LT_보정교통량_pcph;
			vWB_TH_차로군교통량pcph = 0.0;
			vWB_RT_차로군교통량pcph = 0.0;
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군교통량pcph = vNB_LT_보정교통량_pcph;
				vNB_TH_차로군교통량pcph = 0.0;
				vNB_RT_차로군교통량pcph = vNB_RT_보정교통량_pcph;
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_LT_차로군교통량pcph = vNB_LT_보정교통량_pcph;
				vNB_TH_차로군교통량pcph = 0.0;
				vNB_RT_차로군교통량pcph = vNB_RT_보정교통량_pcph;
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군교통량pcph = vNB_LT_보정교통량_pcph;
				vNB_TH_차로군교통량pcph = 0.0;
				vNB_RT_차로군교통량pcph = vNB_RT_보정교통량_pcph;
			}
			else
			{
				vNB_LT_차로군교통량pcph = 0.0;
				vNB_TH_차로군교통량pcph = vNB_LT_보정교통량_pcph + vNB_RT_보정교통량_pcph;
				vNB_RT_차로군교통량pcph = 0.0;
			}
			vEB_LT_차로군교통량pcph = 0.0;
			vEB_TH_차로군교통량pcph = 0.0;
			vEB_RT_차로군교통량pcph = 0.0;
		}
		else
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군교통량pcph = vSB_LT_보정교통량_pcph;
				vSB_TH_차로군교통량pcph = 0.0;
				vSB_RT_차로군교통량pcph = vSB_RT_보정교통량_pcph;
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_LT_차로군교통량pcph = vSB_LT_보정교통량_pcph;
				vSB_TH_차로군교통량pcph = 0.0;
				vSB_RT_차로군교통량pcph = vSB_RT_보정교통량_pcph;
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군교통량pcph = vSB_LT_보정교통량_pcph;
				vSB_TH_차로군교통량pcph = 0.0;
				vSB_RT_차로군교통량pcph = vSB_RT_보정교통량_pcph;
			}
			else
			{
				vSB_LT_차로군교통량pcph = 0.0;
				vSB_TH_차로군교통량pcph = vSB_LT_보정교통량_pcph + vSB_RT_보정교통량_pcph;
				vSB_RT_차로군교통량pcph = 0.0;
			}
			vWB_LT_차로군교통량pcph = 0.0;
			vWB_TH_차로군교통량pcph = 0.0;
			vWB_RT_차로군교통량pcph = 0.0;
			vNB_LT_차로군교통량pcph = 0.0;
			vNB_TH_차로군교통량pcph = 0.0;
			vNB_RT_차로군교통량pcph = 0.0;
			vEB_LT_차로군교통량pcph = vEB_LT_보정교통량_pcph;
			vEB_TH_차로군교통량pcph = 0.0;
			vEB_RT_차로군교통량pcph = 0.0;
		}
	}

	public void 차로군용량산출()
	{
		if (v주도로선택 == "SB~NB")
		{
			if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
			{
				vSB_LT_차로군용량pcph = ((vSB_LT_실제용량 == 0.0) ? 0.0 : vSB_LT_실제용량);
				vSB_TH_차로군용량pcph = 0.0;
				vSB_RT_차로군용량pcph = 0.0;
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군용량pcph = ((vWB_LT_실제용량 == 0.0) ? 0.0 : vWB_LT_실제용량);
					vWB_TH_차로군용량pcph = ((vWB_TH_실제용량 == 0.0) ? 0.0 : vWB_TH_실제용량);
					vWB_RT_차로군용량pcph = ((vWB_RT_실제용량 == 0.0) ? 0.0 : vWB_RT_실제용량);
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_LT_차로군용량pcph = ((vWB_LT_실제용량 == 0.0) ? 0.0 : vWB_LT_실제용량);
					vWB_TH_차로군용량pcph = ((vWB_TH_실제용량 == 0.0) ? 0.0 : ((vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph) / (vWB_TH_보정교통량_pcph / vWB_TH_실제용량 + vWB_RT_보정교통량_pcph / vWB_RT_실제용량)));
					vWB_RT_차로군용량pcph = 0.0;
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군용량pcph = 0.0;
					vWB_TH_차로군용량pcph = ((vWB_TH_실제용량 == 0.0) ? 0.0 : ((vWB_TH_보정교통량_pcph + vWB_LT_보정교통량_pcph) / (vWB_TH_보정교통량_pcph / vWB_TH_실제용량 + vWB_LT_보정교통량_pcph / vWB_LT_실제용량)));
					vWB_RT_차로군용량pcph = ((vWB_RT_실제용량 == 0.0) ? 0.0 : vWB_RT_실제용량);
				}
				else
				{
					vWB_LT_차로군용량pcph = 0.0;
					vWB_TH_차로군용량pcph = ((vWB_TH_실제용량 == 0.0) ? 0.0 : ((vWB_TH_보정교통량_pcph + vWB_LT_보정교통량_pcph + vWB_RT_보정교통량_pcph) / (vWB_TH_보정교통량_pcph / vWB_TH_실제용량 + vWB_LT_보정교통량_pcph / vWB_LT_실제용량 + vWB_RT_보정교통량_pcph / vWB_RT_실제용량)));
					vWB_RT_차로군용량pcph = 0.0;
				}
				vNB_LT_차로군용량pcph = ((vNB_LT_실제용량 == 0.0) ? 0.0 : vNB_LT_실제용량);
				vNB_TH_차로군용량pcph = 0.0;
				vNB_RT_차로군용량pcph = 0.0;
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군용량pcph = ((vEB_LT_실제용량 == 0.0) ? 0.0 : vEB_LT_실제용량);
					vEB_TH_차로군용량pcph = ((vEB_TH_실제용량 == 0.0) ? 0.0 : vEB_TH_실제용량);
					vEB_RT_차로군용량pcph = ((vEB_RT_실제용량 == 0.0) ? 0.0 : vEB_RT_실제용량);
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_LT_차로군용량pcph = ((vEB_LT_실제용량 == 0.0) ? 0.0 : vEB_LT_실제용량);
					vEB_TH_차로군용량pcph = ((vEB_TH_실제용량 == 0.0) ? 0.0 : ((vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph) / (vEB_TH_보정교통량_pcph / vEB_TH_실제용량 + vEB_RT_보정교통량_pcph / vEB_RT_실제용량)));
					vEB_RT_차로군용량pcph = 0.0;
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군용량pcph = 0.0;
					vEB_TH_차로군용량pcph = ((vEB_TH_실제용량 == 0.0) ? 0.0 : ((vEB_TH_보정교통량_pcph + vEB_LT_보정교통량_pcph) / (vEB_TH_보정교통량_pcph / vEB_TH_실제용량 + vEB_LT_보정교통량_pcph / vEB_LT_실제용량)));
					vEB_RT_차로군용량pcph = ((vEB_RT_실제용량 == 0.0) ? 0.0 : vEB_RT_실제용량);
				}
				else
				{
					vEB_LT_차로군용량pcph = 0.0;
					vEB_TH_차로군용량pcph = ((vEB_TH_실제용량 == 0.0) ? 0.0 : ((vEB_TH_보정교통량_pcph + vEB_LT_보정교통량_pcph + vEB_RT_보정교통량_pcph) / (vEB_TH_보정교통량_pcph / vEB_TH_실제용량 + vEB_LT_보정교통량_pcph / vEB_LT_실제용량 + vEB_RT_보정교통량_pcph / vEB_RT_실제용량)));
					vEB_RT_차로군용량pcph = 0.0;
				}
			}
			else if (vdWB_접근로활성)
			{
				vSB_LT_차로군용량pcph = ((vSB_LT_실제용량 == 0.0) ? 0.0 : vSB_LT_실제용량);
				vSB_TH_차로군용량pcph = 0.0;
				vSB_RT_차로군용량pcph = 0.0;
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군용량pcph = ((vWB_LT_실제용량 == 0.0) ? 0.0 : vWB_LT_실제용량);
					vWB_TH_차로군용량pcph = 0.0;
					vWB_RT_차로군용량pcph = ((vWB_RT_실제용량 == 0.0) ? 0.0 : vWB_RT_실제용량);
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_LT_차로군용량pcph = ((vWB_LT_실제용량 == 0.0) ? 0.0 : vWB_LT_실제용량);
					vWB_TH_차로군용량pcph = 0.0;
					vWB_RT_차로군용량pcph = ((vWB_RT_실제용량 == 0.0) ? 0.0 : vWB_RT_실제용량);
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군용량pcph = ((vWB_LT_실제용량 == 0.0) ? 0.0 : vWB_LT_실제용량);
					vWB_TH_차로군용량pcph = 0.0;
					vWB_RT_차로군용량pcph = ((vWB_RT_실제용량 == 0.0) ? 0.0 : vWB_RT_실제용량);
				}
				else
				{
					vWB_LT_차로군용량pcph = 0.0;
					vWB_TH_차로군용량pcph = ((vWB_LT_실제용량 == 0.0 || vWB_RT_실제용량 == 0.0) ? 0.0 : ((vWB_LT_보정교통량_pcph + vWB_RT_보정교통량_pcph) / (vWB_LT_보정교통량_pcph / vWB_LT_실제용량 + vWB_RT_보정교통량_pcph / vWB_RT_실제용량)));
					vWB_RT_차로군용량pcph = 0.0;
				}
				vNB_LT_차로군용량pcph = 0.0;
				vNB_TH_차로군용량pcph = 0.0;
				vNB_RT_차로군용량pcph = 0.0;
				vEB_LT_차로군용량pcph = 0.0;
				vEB_TH_차로군용량pcph = 0.0;
				vEB_RT_차로군용량pcph = 0.0;
			}
			else
			{
				vSB_LT_차로군용량pcph = 0.0;
				vSB_TH_차로군용량pcph = 0.0;
				vSB_RT_차로군용량pcph = 0.0;
				vWB_LT_차로군용량pcph = 0.0;
				vWB_TH_차로군용량pcph = 0.0;
				vWB_RT_차로군용량pcph = 0.0;
				vNB_LT_차로군용량pcph = ((vNB_LT_실제용량 == 0.0) ? 0.0 : vNB_LT_실제용량);
				vNB_TH_차로군용량pcph = 0.0;
				vNB_RT_차로군용량pcph = 0.0;
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군용량pcph = ((vEB_LT_실제용량 == 0.0) ? 0.0 : vEB_LT_실제용량);
					vEB_TH_차로군용량pcph = 0.0;
					vEB_RT_차로군용량pcph = ((vEB_RT_실제용량 == 0.0) ? 0.0 : vEB_RT_실제용량);
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_LT_차로군용량pcph = ((vEB_LT_실제용량 == 0.0) ? 0.0 : vEB_LT_실제용량);
					vEB_TH_차로군용량pcph = 0.0;
					vEB_RT_차로군용량pcph = ((vEB_RT_실제용량 == 0.0) ? 0.0 : vEB_RT_실제용량);
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군용량pcph = ((vEB_LT_실제용량 == 0.0) ? 0.0 : vEB_LT_실제용량);
					vEB_TH_차로군용량pcph = 0.0;
					vEB_RT_차로군용량pcph = ((vEB_RT_실제용량 == 0.0) ? 0.0 : vEB_RT_실제용량);
				}
				else
				{
					vEB_LT_차로군용량pcph = 0.0;
					vEB_TH_차로군용량pcph = ((vEB_LT_실제용량 == 0.0 || vEB_RT_실제용량 == 0.0) ? 0.0 : ((vEB_LT_보정교통량_pcph + vEB_RT_보정교통량_pcph) / (vEB_LT_보정교통량_pcph / vEB_LT_실제용량 + vEB_RT_보정교통량_pcph / vEB_RT_실제용량)));
					vEB_RT_차로군용량pcph = 0.0;
				}
			}
		}
		else if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군용량pcph = ((vSB_LT_실제용량 == 0.0) ? 0.0 : vSB_LT_실제용량);
				vSB_TH_차로군용량pcph = ((vSB_TH_실제용량 == 0.0) ? 0.0 : vSB_TH_실제용량);
				vSB_RT_차로군용량pcph = ((vSB_RT_실제용량 == 0.0) ? 0.0 : vSB_RT_실제용량);
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_LT_차로군용량pcph = ((vSB_LT_실제용량 == 0.0) ? 0.0 : vSB_LT_실제용량);
				vSB_TH_차로군용량pcph = ((vSB_TH_실제용량 == 0.0) ? 0.0 : ((vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph) / (vSB_TH_보정교통량_pcph / vSB_TH_실제용량 + vSB_RT_보정교통량_pcph / vSB_RT_실제용량)));
				vSB_RT_차로군용량pcph = 0.0;
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군용량pcph = 0.0;
				vSB_TH_차로군용량pcph = ((vSB_TH_실제용량 == 0.0) ? 0.0 : ((vSB_TH_보정교통량_pcph + vSB_LT_보정교통량_pcph) / (vSB_TH_보정교통량_pcph / vSB_TH_실제용량 + vSB_LT_보정교통량_pcph / vSB_LT_실제용량)));
				vSB_RT_차로군용량pcph = ((vSB_RT_실제용량 == 0.0) ? 0.0 : vSB_RT_실제용량);
			}
			else
			{
				vSB_LT_차로군용량pcph = 0.0;
				vSB_TH_차로군용량pcph = ((vSB_TH_실제용량 == 0.0) ? 0.0 : ((vSB_TH_보정교통량_pcph + vSB_LT_보정교통량_pcph + vSB_RT_보정교통량_pcph) / (vSB_TH_보정교통량_pcph / vSB_TH_실제용량 + vSB_LT_보정교통량_pcph / vSB_LT_실제용량 + vSB_RT_보정교통량_pcph / vSB_RT_실제용량)));
				vSB_RT_차로군용량pcph = 0.0;
			}
			vWB_LT_차로군용량pcph = ((vWB_LT_실제용량 == 0.0) ? 0.0 : vWB_LT_실제용량);
			vWB_TH_차로군용량pcph = 0.0;
			vWB_RT_차로군용량pcph = 0.0;
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군용량pcph = ((vNB_LT_실제용량 == 0.0) ? 0.0 : vNB_LT_실제용량);
				vNB_TH_차로군용량pcph = ((vNB_TH_실제용량 == 0.0) ? 0.0 : vNB_TH_실제용량);
				vNB_RT_차로군용량pcph = ((vNB_RT_실제용량 == 0.0) ? 0.0 : vNB_RT_실제용량);
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_LT_차로군용량pcph = ((vNB_LT_실제용량 == 0.0) ? 0.0 : vNB_LT_실제용량);
				vNB_TH_차로군용량pcph = ((vNB_TH_실제용량 == 0.0) ? 0.0 : ((vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph) / (vNB_TH_보정교통량_pcph / vNB_TH_실제용량 + vNB_RT_보정교통량_pcph / vNB_RT_실제용량)));
				vNB_RT_차로군용량pcph = 0.0;
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군용량pcph = 0.0;
				vNB_TH_차로군용량pcph = ((vNB_TH_실제용량 == 0.0) ? 0.0 : ((vNB_TH_보정교통량_pcph + vNB_LT_보정교통량_pcph) / (vNB_TH_보정교통량_pcph / vNB_TH_실제용량 + vNB_LT_보정교통량_pcph / vNB_LT_실제용량)));
				vNB_RT_차로군용량pcph = ((vNB_RT_실제용량 == 0.0) ? 0.0 : vNB_RT_실제용량);
			}
			else
			{
				vNB_LT_차로군용량pcph = 0.0;
				vNB_TH_차로군용량pcph = ((vNB_TH_실제용량 == 0.0) ? 0.0 : ((vNB_TH_보정교통량_pcph + vNB_LT_보정교통량_pcph + vNB_RT_보정교통량_pcph) / (vNB_TH_보정교통량_pcph / vNB_TH_실제용량 + vNB_LT_보정교통량_pcph / vNB_LT_실제용량 + vNB_RT_보정교통량_pcph / vNB_RT_실제용량)));
				vNB_RT_차로군용량pcph = 0.0;
			}
			vEB_LT_차로군용량pcph = ((vEB_LT_실제용량 == 0.0) ? 0.0 : vEB_LT_실제용량);
			vEB_TH_차로군용량pcph = 0.0;
			vEB_RT_차로군용량pcph = 0.0;
		}
		else if (vdNB_접근로활성)
		{
			vSB_LT_차로군용량pcph = 0.0;
			vSB_TH_차로군용량pcph = 0.0;
			vSB_RT_차로군용량pcph = 0.0;
			vWB_LT_차로군용량pcph = ((vWB_LT_실제용량 == 0.0) ? 0.0 : vWB_LT_실제용량);
			vWB_TH_차로군용량pcph = 0.0;
			vWB_RT_차로군용량pcph = 0.0;
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군용량pcph = ((vNB_LT_실제용량 == 0.0) ? 0.0 : vNB_LT_실제용량);
				vNB_TH_차로군용량pcph = 0.0;
				vNB_RT_차로군용량pcph = ((vNB_RT_실제용량 == 0.0) ? 0.0 : vNB_RT_실제용량);
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_LT_차로군용량pcph = ((vNB_LT_실제용량 == 0.0) ? 0.0 : vNB_LT_실제용량);
				vNB_TH_차로군용량pcph = 0.0;
				vNB_RT_차로군용량pcph = ((vNB_RT_실제용량 == 0.0) ? 0.0 : vNB_RT_실제용량);
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군용량pcph = ((vNB_LT_실제용량 == 0.0) ? 0.0 : vNB_LT_실제용량);
				vNB_TH_차로군용량pcph = 0.0;
				vNB_RT_차로군용량pcph = ((vNB_RT_실제용량 == 0.0) ? 0.0 : vNB_RT_실제용량);
			}
			else
			{
				vNB_LT_차로군용량pcph = 0.0;
				vNB_TH_차로군용량pcph = ((vNB_LT_실제용량 == 0.0 || vNB_RT_실제용량 == 0.0) ? 0.0 : ((vNB_LT_보정교통량_pcph + vNB_RT_보정교통량_pcph) / (vNB_LT_보정교통량_pcph / vNB_LT_실제용량 + vNB_RT_보정교통량_pcph / vNB_RT_실제용량)));
				vNB_RT_차로군용량pcph = 0.0;
			}
			vEB_LT_차로군용량pcph = 0.0;
			vEB_TH_차로군용량pcph = 0.0;
			vEB_RT_차로군용량pcph = 0.0;
		}
		else
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군용량pcph = ((vSB_LT_실제용량 == 0.0) ? 0.0 : vSB_LT_실제용량);
				vSB_TH_차로군용량pcph = 0.0;
				vSB_RT_차로군용량pcph = ((vSB_RT_실제용량 == 0.0) ? 0.0 : vSB_RT_실제용량);
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_LT_차로군용량pcph = ((vSB_LT_실제용량 == 0.0) ? 0.0 : vSB_LT_실제용량);
				vSB_TH_차로군용량pcph = 0.0;
				vSB_RT_차로군용량pcph = ((vSB_RT_실제용량 == 0.0) ? 0.0 : vSB_RT_실제용량);
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군용량pcph = ((vSB_LT_실제용량 == 0.0) ? 0.0 : vSB_LT_실제용량);
				vSB_TH_차로군용량pcph = 0.0;
				vSB_RT_차로군용량pcph = ((vSB_RT_실제용량 == 0.0) ? 0.0 : vSB_RT_실제용량);
			}
			else
			{
				vSB_LT_차로군용량pcph = 0.0;
				vSB_TH_차로군용량pcph = ((vSB_LT_실제용량 == 0.0 || vSB_RT_실제용량 == 0.0) ? 0.0 : ((vSB_LT_보정교통량_pcph + vSB_RT_보정교통량_pcph) / (vSB_LT_보정교통량_pcph / vSB_LT_실제용량 + vSB_RT_보정교통량_pcph / vSB_RT_실제용량)));
				vSB_RT_차로군용량pcph = 0.0;
			}
			vWB_LT_차로군용량pcph = 0.0;
			vWB_TH_차로군용량pcph = 0.0;
			vWB_RT_차로군용량pcph = 0.0;
			vNB_LT_차로군용량pcph = 0.0;
			vNB_TH_차로군용량pcph = 0.0;
			vNB_RT_차로군용량pcph = 0.0;
			vEB_LT_차로군용량pcph = ((vEB_LT_실제용량 == 0.0) ? 0.0 : vEB_LT_실제용량);
			vEB_TH_차로군용량pcph = 0.0;
			vEB_RT_차로군용량pcph = 0.0;
		}
		vSB_LT_차로군용량pcph = Math.Round(vSB_LT_차로군용량pcph, 0);
		vSB_TH_차로군용량pcph = Math.Round(vSB_TH_차로군용량pcph, 0);
		vSB_RT_차로군용량pcph = Math.Round(vSB_RT_차로군용량pcph, 0);
		vWB_LT_차로군용량pcph = Math.Round(vWB_LT_차로군용량pcph, 0);
		vWB_TH_차로군용량pcph = Math.Round(vWB_TH_차로군용량pcph, 0);
		vWB_RT_차로군용량pcph = Math.Round(vWB_RT_차로군용량pcph, 0);
		vNB_LT_차로군용량pcph = Math.Round(vNB_LT_차로군용량pcph, 0);
		vNB_TH_차로군용량pcph = Math.Round(vNB_TH_차로군용량pcph, 0);
		vNB_RT_차로군용량pcph = Math.Round(vNB_RT_차로군용량pcph, 0);
		vEB_LT_차로군용량pcph = Math.Round(vEB_LT_차로군용량pcph, 0);
		vEB_TH_차로군용량pcph = Math.Round(vEB_TH_차로군용량pcph, 0);
		vEB_RT_차로군용량pcph = Math.Round(vEB_RT_차로군용량pcph, 0);
	}

	public void 차로군포화도산출()
	{
		if (v주도로선택 == "SB~NB")
		{
			if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
			{
				vSB_LT_차로군포화도 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : (vSB_LT_차로군교통량pcph / vSB_LT_차로군용량pcph));
				vSB_TH_차로군포화도 = 0.0;
				vSB_RT_차로군포화도 = 0.0;
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군포화도 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : (vWB_LT_차로군교통량pcph / vWB_LT_차로군용량pcph));
					vWB_TH_차로군포화도 = ((vWB_TH_차로군용량pcph == 0.0) ? 0.0 : (vWB_TH_차로군교통량pcph / vWB_TH_차로군용량pcph));
					vWB_RT_차로군포화도 = ((vWB_RT_차로군용량pcph == 0.0) ? 0.0 : (vWB_RT_차로군교통량pcph / vWB_RT_차로군용량pcph));
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_LT_차로군포화도 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : (vWB_LT_차로군교통량pcph / vWB_LT_차로군용량pcph));
					vWB_TH_차로군포화도 = ((vWB_TH_차로군용량pcph == 0.0) ? 0.0 : (vWB_TH_차로군교통량pcph / vWB_TH_차로군용량pcph));
					vWB_RT_차로군포화도 = 0.0;
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군포화도 = 0.0;
					vWB_TH_차로군포화도 = ((vWB_TH_차로군용량pcph == 0.0) ? 0.0 : (vWB_TH_차로군교통량pcph / vWB_TH_차로군용량pcph));
					vWB_RT_차로군포화도 = ((vWB_RT_차로군용량pcph == 0.0) ? 0.0 : (vWB_RT_차로군교통량pcph / vWB_RT_차로군용량pcph));
				}
				else
				{
					vWB_LT_차로군포화도 = 0.0;
					vWB_TH_차로군포화도 = ((vWB_TH_차로군용량pcph == 0.0) ? 0.0 : (vWB_TH_차로군교통량pcph / vWB_TH_차로군용량pcph));
					vWB_RT_차로군포화도 = 0.0;
				}
				vNB_LT_차로군포화도 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : (vNB_LT_차로군교통량pcph / vNB_LT_차로군용량pcph));
				vNB_TH_차로군포화도 = 0.0;
				vNB_RT_차로군포화도 = 0.0;
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군포화도 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : (vEB_LT_차로군교통량pcph / vEB_LT_차로군용량pcph));
					vEB_TH_차로군포화도 = ((vEB_TH_차로군용량pcph == 0.0) ? 0.0 : (vEB_TH_차로군교통량pcph / vEB_TH_차로군용량pcph));
					vEB_RT_차로군포화도 = ((vEB_RT_차로군용량pcph == 0.0) ? 0.0 : (vEB_RT_차로군교통량pcph / vEB_RT_차로군용량pcph));
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_LT_차로군포화도 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : (vEB_LT_차로군교통량pcph / vEB_LT_차로군용량pcph));
					vEB_TH_차로군포화도 = ((vEB_TH_차로군용량pcph == 0.0) ? 0.0 : (vEB_TH_차로군교통량pcph / vEB_TH_차로군용량pcph));
					vEB_RT_차로군포화도 = 0.0;
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군포화도 = 0.0;
					vEB_TH_차로군포화도 = ((vEB_TH_차로군용량pcph == 0.0) ? 0.0 : (vEB_TH_차로군교통량pcph / vEB_TH_차로군용량pcph));
					vEB_RT_차로군포화도 = ((vEB_RT_차로군용량pcph == 0.0) ? 0.0 : (vEB_RT_차로군교통량pcph / vEB_RT_차로군용량pcph));
				}
				else
				{
					vEB_LT_차로군포화도 = 0.0;
					vEB_TH_차로군포화도 = ((vEB_TH_차로군용량pcph == 0.0) ? 0.0 : (vEB_TH_차로군교통량pcph / vEB_TH_차로군용량pcph));
					vEB_RT_차로군포화도 = 0.0;
				}
			}
			else if (vdWB_접근로활성)
			{
				vSB_LT_차로군포화도 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : (vSB_LT_차로군교통량pcph / vSB_LT_차로군용량pcph));
				vSB_TH_차로군포화도 = 0.0;
				vSB_RT_차로군포화도 = 0.0;
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군포화도 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : (vWB_LT_차로군교통량pcph / vWB_LT_차로군용량pcph));
					vWB_TH_차로군포화도 = 0.0;
					vWB_RT_차로군포화도 = ((vWB_RT_차로군용량pcph == 0.0) ? 0.0 : (vWB_RT_차로군교통량pcph / vWB_RT_차로군용량pcph));
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_LT_차로군포화도 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : (vWB_LT_차로군교통량pcph / vWB_LT_차로군용량pcph));
					vWB_TH_차로군포화도 = 0.0;
					vWB_RT_차로군포화도 = ((vWB_RT_차로군용량pcph == 0.0) ? 0.0 : (vWB_RT_차로군교통량pcph / vWB_RT_차로군용량pcph));
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군포화도 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : (vWB_LT_차로군교통량pcph / vWB_LT_차로군용량pcph));
					vWB_TH_차로군포화도 = 0.0;
					vWB_RT_차로군포화도 = ((vWB_RT_차로군용량pcph == 0.0) ? 0.0 : (vWB_RT_차로군교통량pcph / vWB_RT_차로군용량pcph));
				}
				else
				{
					vWB_LT_차로군포화도 = 0.0;
					vWB_TH_차로군포화도 = ((vWB_TH_차로군용량pcph == 0.0) ? 0.0 : (vWB_TH_차로군교통량pcph / vWB_TH_차로군용량pcph));
					vWB_RT_차로군포화도 = 0.0;
				}
				vNB_LT_차로군포화도 = 0.0;
				vNB_TH_차로군포화도 = 0.0;
				vNB_RT_차로군포화도 = 0.0;
				vEB_LT_차로군포화도 = 0.0;
				vEB_TH_차로군포화도 = 0.0;
				vEB_RT_차로군포화도 = 0.0;
			}
			else
			{
				vSB_LT_차로군포화도 = 0.0;
				vSB_TH_차로군포화도 = 0.0;
				vSB_RT_차로군포화도 = 0.0;
				vWB_LT_차로군포화도 = 0.0;
				vWB_TH_차로군포화도 = 0.0;
				vWB_RT_차로군포화도 = 0.0;
				vNB_LT_차로군포화도 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : (vNB_LT_차로군교통량pcph / vNB_LT_차로군용량pcph));
				vNB_TH_차로군포화도 = 0.0;
				vNB_RT_차로군포화도 = 0.0;
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군포화도 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : (vEB_LT_차로군교통량pcph / vEB_LT_차로군용량pcph));
					vEB_TH_차로군포화도 = 0.0;
					vEB_RT_차로군포화도 = ((vEB_RT_차로군용량pcph == 0.0) ? 0.0 : (vEB_RT_차로군교통량pcph / vEB_RT_차로군용량pcph));
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_LT_차로군포화도 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : (vEB_LT_차로군교통량pcph / vEB_LT_차로군용량pcph));
					vEB_TH_차로군포화도 = 0.0;
					vEB_RT_차로군포화도 = ((vEB_RT_차로군용량pcph == 0.0) ? 0.0 : (vEB_RT_차로군교통량pcph / vEB_RT_차로군용량pcph));
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군포화도 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : (vEB_LT_차로군교통량pcph / vEB_LT_차로군용량pcph));
					vEB_TH_차로군포화도 = 0.0;
					vEB_RT_차로군포화도 = ((vEB_RT_차로군용량pcph == 0.0) ? 0.0 : (vEB_RT_차로군교통량pcph / vEB_RT_차로군용량pcph));
				}
				else
				{
					vEB_LT_차로군포화도 = 0.0;
					vEB_TH_차로군포화도 = ((vEB_TH_차로군용량pcph == 0.0) ? 0.0 : (vEB_TH_차로군교통량pcph / vEB_TH_차로군용량pcph));
					vEB_RT_차로군포화도 = 0.0;
				}
			}
		}
		else if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군포화도 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : (vSB_LT_차로군교통량pcph / vSB_LT_차로군용량pcph));
				vSB_TH_차로군포화도 = ((vSB_TH_차로군용량pcph == 0.0) ? 0.0 : (vSB_TH_차로군교통량pcph / vSB_TH_차로군용량pcph));
				vSB_RT_차로군포화도 = ((vSB_RT_차로군용량pcph == 0.0) ? 0.0 : (vSB_RT_차로군교통량pcph / vSB_RT_차로군용량pcph));
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_LT_차로군포화도 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : (vSB_LT_차로군교통량pcph / vSB_LT_차로군용량pcph));
				vSB_TH_차로군포화도 = ((vSB_TH_차로군용량pcph == 0.0) ? 0.0 : (vSB_TH_차로군교통량pcph / vSB_TH_차로군용량pcph));
				vSB_RT_차로군포화도 = 0.0;
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군포화도 = 0.0;
				vSB_TH_차로군포화도 = ((vSB_TH_차로군용량pcph == 0.0) ? 0.0 : (vSB_TH_차로군교통량pcph / vSB_TH_차로군용량pcph));
				vSB_RT_차로군포화도 = ((vSB_RT_차로군용량pcph == 0.0) ? 0.0 : (vSB_RT_차로군교통량pcph / vSB_RT_차로군용량pcph));
			}
			else
			{
				vSB_LT_차로군포화도 = 0.0;
				vSB_TH_차로군포화도 = ((vSB_TH_차로군용량pcph == 0.0) ? 0.0 : (vSB_TH_차로군교통량pcph / vSB_TH_차로군용량pcph));
				vSB_RT_차로군포화도 = 0.0;
			}
			vWB_LT_차로군포화도 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : (vWB_LT_차로군교통량pcph / vWB_LT_차로군용량pcph));
			vWB_TH_차로군포화도 = 0.0;
			vWB_RT_차로군포화도 = 0.0;
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군포화도 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : (vNB_LT_차로군교통량pcph / vNB_LT_차로군용량pcph));
				vNB_TH_차로군포화도 = ((vNB_TH_차로군용량pcph == 0.0) ? 0.0 : (vNB_TH_차로군교통량pcph / vNB_TH_차로군용량pcph));
				vNB_RT_차로군포화도 = ((vNB_RT_차로군용량pcph == 0.0) ? 0.0 : (vNB_RT_차로군교통량pcph / vNB_RT_차로군용량pcph));
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_LT_차로군포화도 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : (vNB_LT_차로군교통량pcph / vNB_LT_차로군용량pcph));
				vNB_TH_차로군포화도 = ((vNB_TH_차로군용량pcph == 0.0) ? 0.0 : (vNB_TH_차로군교통량pcph / vNB_TH_차로군용량pcph));
				vNB_RT_차로군포화도 = 0.0;
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군포화도 = 0.0;
				vNB_TH_차로군포화도 = ((vNB_TH_차로군용량pcph == 0.0) ? 0.0 : (vNB_TH_차로군교통량pcph / vNB_TH_차로군용량pcph));
				vNB_RT_차로군포화도 = ((vNB_RT_차로군용량pcph == 0.0) ? 0.0 : (vNB_RT_차로군교통량pcph / vNB_RT_차로군용량pcph));
			}
			else
			{
				vNB_LT_차로군포화도 = 0.0;
				vNB_TH_차로군포화도 = ((vNB_TH_차로군용량pcph == 0.0) ? 0.0 : (vNB_TH_차로군교통량pcph / vNB_TH_차로군용량pcph));
				vNB_RT_차로군포화도 = 0.0;
			}
			vEB_LT_차로군포화도 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : (vEB_LT_차로군교통량pcph / vEB_LT_차로군용량pcph));
			vEB_TH_차로군포화도 = 0.0;
			vEB_RT_차로군포화도 = 0.0;
		}
		else if (vdNB_접근로활성)
		{
			vSB_LT_차로군포화도 = 0.0;
			vSB_TH_차로군포화도 = 0.0;
			vSB_RT_차로군포화도 = 0.0;
			vWB_LT_차로군포화도 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : (vWB_LT_차로군교통량pcph / vWB_LT_차로군용량pcph));
			vWB_TH_차로군포화도 = 0.0;
			vWB_RT_차로군포화도 = 0.0;
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군포화도 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : (vNB_LT_차로군교통량pcph / vNB_LT_차로군용량pcph));
				vNB_TH_차로군포화도 = 0.0;
				vNB_RT_차로군포화도 = ((vNB_RT_차로군용량pcph == 0.0) ? 0.0 : (vNB_RT_차로군교통량pcph / vNB_RT_차로군용량pcph));
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_LT_차로군포화도 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : (vNB_LT_차로군교통량pcph / vNB_LT_차로군용량pcph));
				vNB_TH_차로군포화도 = 0.0;
				vNB_RT_차로군포화도 = ((vNB_RT_차로군용량pcph == 0.0) ? 0.0 : (vNB_RT_차로군교통량pcph / vNB_RT_차로군용량pcph));
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군포화도 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : (vNB_LT_차로군교통량pcph / vNB_LT_차로군용량pcph));
				vNB_TH_차로군포화도 = 0.0;
				vNB_RT_차로군포화도 = ((vNB_RT_차로군용량pcph == 0.0) ? 0.0 : (vNB_RT_차로군교통량pcph / vNB_RT_차로군용량pcph));
			}
			else
			{
				vNB_LT_차로군포화도 = 0.0;
				vNB_TH_차로군포화도 = ((vNB_TH_차로군용량pcph == 0.0) ? 0.0 : (vNB_TH_차로군교통량pcph / vNB_TH_차로군용량pcph));
				vNB_RT_차로군포화도 = 0.0;
			}
			vEB_LT_차로군포화도 = 0.0;
			vEB_TH_차로군포화도 = 0.0;
			vEB_RT_차로군포화도 = 0.0;
		}
		else
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군포화도 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : (vSB_LT_차로군교통량pcph / vSB_LT_차로군용량pcph));
				vSB_TH_차로군포화도 = 0.0;
				vSB_RT_차로군포화도 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : (vSB_RT_차로군교통량pcph / vSB_RT_차로군용량pcph));
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_LT_차로군포화도 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : (vSB_LT_차로군교통량pcph / vSB_LT_차로군용량pcph));
				vSB_TH_차로군포화도 = 0.0;
				vSB_RT_차로군포화도 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : (vSB_RT_차로군교통량pcph / vSB_RT_차로군용량pcph));
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군포화도 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : (vSB_LT_차로군교통량pcph / vSB_LT_차로군용량pcph));
				vSB_TH_차로군포화도 = 0.0;
				vSB_RT_차로군포화도 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : (vSB_RT_차로군교통량pcph / vSB_RT_차로군용량pcph));
			}
			else
			{
				vSB_LT_차로군포화도 = 0.0;
				vSB_TH_차로군포화도 = ((vSB_TH_차로군용량pcph == 0.0) ? 0.0 : (vSB_TH_차로군교통량pcph / vSB_TH_차로군용량pcph));
				vSB_RT_차로군포화도 = 0.0;
			}
			vWB_LT_차로군포화도 = 0.0;
			vWB_TH_차로군포화도 = 0.0;
			vWB_RT_차로군포화도 = 0.0;
			vNB_LT_차로군포화도 = 0.0;
			vNB_TH_차로군포화도 = 0.0;
			vNB_RT_차로군포화도 = 0.0;
			vEB_LT_차로군포화도 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : (vEB_LT_차로군교통량pcph / vEB_LT_차로군용량pcph));
			vEB_TH_차로군포화도 = 0.0;
			vEB_RT_차로군포화도 = 0.0;
		}
		vSB_LT_차로군포화도 = Math.Round(vSB_LT_차로군포화도, 2);
		vSB_TH_차로군포화도 = Math.Round(vSB_TH_차로군포화도, 2);
		vSB_RT_차로군포화도 = Math.Round(vSB_RT_차로군포화도, 2);
		vWB_LT_차로군포화도 = Math.Round(vWB_LT_차로군포화도, 2);
		vWB_TH_차로군포화도 = Math.Round(vWB_TH_차로군포화도, 2);
		vWB_RT_차로군포화도 = Math.Round(vWB_RT_차로군포화도, 2);
		vNB_LT_차로군포화도 = Math.Round(vNB_LT_차로군포화도, 2);
		vNB_TH_차로군포화도 = Math.Round(vNB_TH_차로군포화도, 2);
		vNB_RT_차로군포화도 = Math.Round(vNB_RT_차로군포화도, 2);
		vEB_LT_차로군포화도 = Math.Round(vEB_LT_차로군포화도, 2);
		vEB_TH_차로군포화도 = Math.Round(vEB_TH_차로군포화도, 2);
		vEB_RT_차로군포화도 = Math.Round(vEB_RT_차로군포화도, 2);
	}

	public void 차로군운영지체산출()
	{
		if (v주도로선택 == "SB~NB")
		{
			if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
			{
				vSB_LT_차로군운영지체 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_LT_차로군용량pcph, vSB_LT_차로군포화도));
				vSB_TH_차로군운영지체 = 0.0;
				vSB_RT_차로군운영지체 = 0.0;
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군운영지체 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_LT_차로군용량pcph, vWB_LT_차로군포화도));
					vWB_TH_차로군운영지체 = ((vWB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_TH_차로군용량pcph, vWB_TH_차로군포화도));
					vWB_RT_차로군운영지체 = ((vWB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_RT_차로군용량pcph, vWB_RT_차로군포화도));
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_LT_차로군운영지체 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_LT_차로군용량pcph, vWB_LT_차로군포화도));
					vWB_TH_차로군운영지체 = ((vWB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_TH_차로군용량pcph, vWB_TH_차로군포화도));
					vWB_RT_차로군운영지체 = 0.0;
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군운영지체 = 0.0;
					vWB_TH_차로군운영지체 = ((vWB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_TH_차로군용량pcph, vWB_TH_차로군포화도));
					vWB_RT_차로군운영지체 = ((vWB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_RT_차로군용량pcph, vWB_RT_차로군포화도));
				}
				else
				{
					vWB_LT_차로군운영지체 = 0.0;
					vWB_TH_차로군운영지체 = ((vWB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_TH_차로군용량pcph, vWB_TH_차로군포화도));
					vWB_RT_차로군운영지체 = 0.0;
				}
				vNB_LT_차로군운영지체 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_LT_차로군용량pcph, vNB_LT_차로군포화도));
				vNB_TH_차로군운영지체 = 0.0;
				vNB_RT_차로군운영지체 = 0.0;
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군운영지체 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_LT_차로군용량pcph, vEB_LT_차로군포화도));
					vEB_TH_차로군운영지체 = ((vEB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_TH_차로군용량pcph, vEB_TH_차로군포화도));
					vEB_RT_차로군운영지체 = ((vEB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_RT_차로군용량pcph, vEB_RT_차로군포화도));
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_LT_차로군운영지체 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_LT_차로군용량pcph, vEB_LT_차로군포화도));
					vEB_TH_차로군운영지체 = ((vEB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_TH_차로군용량pcph, vEB_TH_차로군포화도));
					vEB_RT_차로군운영지체 = 0.0;
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군운영지체 = 0.0;
					vEB_TH_차로군운영지체 = ((vEB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_TH_차로군용량pcph, vEB_TH_차로군포화도));
					vEB_RT_차로군운영지체 = ((vEB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_RT_차로군용량pcph, vEB_RT_차로군포화도));
				}
				else
				{
					vEB_LT_차로군운영지체 = 0.0;
					vEB_TH_차로군운영지체 = ((vEB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_TH_차로군용량pcph, vEB_TH_차로군포화도));
					vEB_RT_차로군운영지체 = 0.0;
				}
			}
			else if (vdWB_접근로활성)
			{
				vSB_LT_차로군운영지체 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_LT_차로군용량pcph, vSB_LT_차로군포화도));
				vSB_TH_차로군운영지체 = 0.0;
				vSB_RT_차로군운영지체 = 0.0;
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군운영지체 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_LT_차로군용량pcph, vWB_LT_차로군포화도));
					vWB_TH_차로군운영지체 = 0.0;
					vWB_RT_차로군운영지체 = ((vWB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_RT_차로군용량pcph, vWB_RT_차로군포화도));
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_LT_차로군운영지체 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_LT_차로군용량pcph, vWB_LT_차로군포화도));
					vWB_TH_차로군운영지체 = 0.0;
					vWB_RT_차로군운영지체 = ((vWB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_RT_차로군용량pcph, vWB_RT_차로군포화도));
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군운영지체 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_LT_차로군용량pcph, vWB_LT_차로군포화도));
					vWB_TH_차로군운영지체 = 0.0;
					vWB_RT_차로군운영지체 = ((vWB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_RT_차로군용량pcph, vWB_RT_차로군포화도));
				}
				else
				{
					vWB_LT_차로군운영지체 = 0.0;
					vWB_TH_차로군운영지체 = ((vWB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_TH_차로군용량pcph, vWB_TH_차로군포화도));
					vWB_RT_차로군운영지체 = 0.0;
				}
				vNB_LT_차로군운영지체 = 0.0;
				vNB_TH_차로군운영지체 = 0.0;
				vNB_RT_차로군운영지체 = 0.0;
				vEB_LT_차로군운영지체 = 0.0;
				vEB_TH_차로군운영지체 = 0.0;
				vEB_RT_차로군운영지체 = 0.0;
			}
			else
			{
				vSB_LT_차로군운영지체 = 0.0;
				vSB_TH_차로군운영지체 = 0.0;
				vSB_RT_차로군운영지체 = 0.0;
				vWB_LT_차로군운영지체 = 0.0;
				vWB_TH_차로군운영지체 = 0.0;
				vWB_RT_차로군운영지체 = 0.0;
				vNB_LT_차로군운영지체 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_LT_차로군용량pcph, vNB_LT_차로군포화도));
				vNB_TH_차로군운영지체 = 0.0;
				vNB_RT_차로군운영지체 = 0.0;
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군운영지체 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_LT_차로군용량pcph, vEB_LT_차로군포화도));
					vEB_TH_차로군운영지체 = 0.0;
					vEB_RT_차로군운영지체 = ((vEB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_RT_차로군용량pcph, vEB_RT_차로군포화도));
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_LT_차로군운영지체 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_LT_차로군용량pcph, vEB_LT_차로군포화도));
					vEB_TH_차로군운영지체 = 0.0;
					vEB_RT_차로군운영지체 = ((vEB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_RT_차로군용량pcph, vEB_RT_차로군포화도));
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군운영지체 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_LT_차로군용량pcph, vEB_LT_차로군포화도));
					vEB_TH_차로군운영지체 = 0.0;
					vEB_RT_차로군운영지체 = ((vEB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_RT_차로군용량pcph, vEB_RT_차로군포화도));
				}
				else
				{
					vEB_LT_차로군운영지체 = 0.0;
					vEB_TH_차로군운영지체 = ((vEB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_TH_차로군용량pcph, vEB_TH_차로군포화도));
					vEB_RT_차로군운영지체 = 0.0;
				}
			}
		}
		else if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군운영지체 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_LT_차로군용량pcph, vSB_LT_차로군포화도));
				vSB_TH_차로군운영지체 = ((vSB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_TH_차로군용량pcph, vSB_TH_차로군포화도));
				vSB_RT_차로군운영지체 = ((vSB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_RT_차로군용량pcph, vSB_RT_차로군포화도));
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_LT_차로군운영지체 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_LT_차로군용량pcph, vSB_LT_차로군포화도));
				vSB_TH_차로군운영지체 = ((vSB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_TH_차로군용량pcph, vSB_TH_차로군포화도));
				vSB_RT_차로군운영지체 = 0.0;
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군운영지체 = 0.0;
				vSB_TH_차로군운영지체 = ((vSB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_TH_차로군용량pcph, vSB_TH_차로군포화도));
				vSB_RT_차로군운영지체 = ((vSB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_RT_차로군용량pcph, vSB_RT_차로군포화도));
			}
			else
			{
				vSB_LT_차로군운영지체 = 0.0;
				vSB_TH_차로군운영지체 = ((vSB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_TH_차로군용량pcph, vSB_TH_차로군포화도));
				vSB_RT_차로군운영지체 = 0.0;
			}
			vWB_LT_차로군운영지체 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_LT_차로군용량pcph, vWB_LT_차로군포화도));
			vWB_TH_차로군운영지체 = 0.0;
			vWB_RT_차로군운영지체 = 0.0;
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군운영지체 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_LT_차로군용량pcph, vNB_LT_차로군포화도));
				vNB_TH_차로군운영지체 = ((vNB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_TH_차로군용량pcph, vNB_TH_차로군포화도));
				vNB_RT_차로군운영지체 = ((vNB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_RT_차로군용량pcph, vNB_RT_차로군포화도));
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_LT_차로군운영지체 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_LT_차로군용량pcph, vNB_LT_차로군포화도));
				vNB_TH_차로군운영지체 = ((vNB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_TH_차로군용량pcph, vNB_TH_차로군포화도));
				vNB_RT_차로군운영지체 = 0.0;
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군운영지체 = 0.0;
				vNB_TH_차로군운영지체 = ((vNB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_TH_차로군용량pcph, vNB_TH_차로군포화도));
				vNB_RT_차로군운영지체 = ((vNB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_RT_차로군용량pcph, vNB_RT_차로군포화도));
			}
			else
			{
				vNB_LT_차로군운영지체 = 0.0;
				vNB_TH_차로군운영지체 = ((vNB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_TH_차로군용량pcph, vNB_TH_차로군포화도));
				vNB_RT_차로군운영지체 = 0.0;
			}
			vEB_LT_차로군운영지체 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_LT_차로군용량pcph, vEB_LT_차로군포화도));
			vEB_TH_차로군운영지체 = 0.0;
			vEB_RT_차로군운영지체 = 0.0;
		}
		else if (vdNB_접근로활성)
		{
			vSB_LT_차로군운영지체 = 0.0;
			vSB_TH_차로군운영지체 = 0.0;
			vSB_RT_차로군운영지체 = 0.0;
			vWB_LT_차로군운영지체 = ((vWB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vWB_LT_차로군용량pcph, vWB_LT_차로군포화도));
			vWB_TH_차로군운영지체 = 0.0;
			vWB_RT_차로군운영지체 = 0.0;
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군운영지체 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_LT_차로군용량pcph, vNB_LT_차로군포화도));
				vNB_TH_차로군운영지체 = 0.0;
				vNB_RT_차로군운영지체 = ((vNB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_RT_차로군용량pcph, vNB_RT_차로군포화도));
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_LT_차로군운영지체 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_LT_차로군용량pcph, vNB_LT_차로군포화도));
				vNB_TH_차로군운영지체 = 0.0;
				vNB_RT_차로군운영지체 = ((vNB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_RT_차로군용량pcph, vNB_RT_차로군포화도));
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군운영지체 = ((vNB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_LT_차로군용량pcph, vNB_LT_차로군포화도));
				vNB_TH_차로군운영지체 = 0.0;
				vNB_RT_차로군운영지체 = ((vNB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_RT_차로군용량pcph, vNB_RT_차로군포화도));
			}
			else
			{
				vNB_LT_차로군운영지체 = 0.0;
				vNB_TH_차로군운영지체 = ((vNB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vNB_TH_차로군용량pcph, vNB_TH_차로군포화도));
				vNB_RT_차로군운영지체 = 0.0;
			}
			vEB_LT_차로군운영지체 = 0.0;
			vEB_TH_차로군운영지체 = 0.0;
			vEB_RT_차로군운영지체 = 0.0;
		}
		else
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군운영지체 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_LT_차로군용량pcph, vSB_LT_차로군포화도));
				vSB_TH_차로군운영지체 = 0.0;
				vSB_RT_차로군운영지체 = ((vSB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_RT_차로군용량pcph, vSB_RT_차로군포화도));
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_LT_차로군운영지체 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_LT_차로군용량pcph, vSB_LT_차로군포화도));
				vSB_TH_차로군운영지체 = 0.0;
				vSB_RT_차로군운영지체 = ((vSB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_RT_차로군용량pcph, vSB_RT_차로군포화도));
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군운영지체 = ((vSB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_LT_차로군용량pcph, vSB_LT_차로군포화도));
				vSB_TH_차로군운영지체 = 0.0;
				vSB_RT_차로군운영지체 = ((vSB_RT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_RT_차로군용량pcph, vSB_RT_차로군포화도));
			}
			else
			{
				vSB_LT_차로군운영지체 = 0.0;
				vSB_TH_차로군운영지체 = ((vSB_TH_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vSB_TH_차로군용량pcph, vSB_TH_차로군포화도));
				vSB_RT_차로군운영지체 = 0.0;
			}
			vWB_LT_차로군운영지체 = 0.0;
			vWB_TH_차로군운영지체 = 0.0;
			vWB_RT_차로군운영지체 = 0.0;
			vNB_LT_차로군운영지체 = 0.0;
			vNB_TH_차로군운영지체 = 0.0;
			vNB_RT_차로군운영지체 = 0.0;
			vEB_LT_차로군운영지체 = ((vEB_LT_차로군용량pcph == 0.0) ? 0.0 : 운영지체계산(vEB_LT_차로군용량pcph, vEB_LT_차로군포화도));
			vEB_TH_차로군운영지체 = 0.0;
			vEB_RT_차로군운영지체 = 0.0;
		}
		vSB_LT_차로군운영지체 = Math.Round(vSB_LT_차로군운영지체, 2);
		vSB_TH_차로군운영지체 = Math.Round(vSB_TH_차로군운영지체, 2);
		vSB_RT_차로군운영지체 = Math.Round(vSB_RT_차로군운영지체, 2);
		vWB_LT_차로군운영지체 = Math.Round(vWB_LT_차로군운영지체, 2);
		vWB_TH_차로군운영지체 = Math.Round(vWB_TH_차로군운영지체, 2);
		vWB_RT_차로군운영지체 = Math.Round(vWB_RT_차로군운영지체, 2);
		vNB_LT_차로군운영지체 = Math.Round(vNB_LT_차로군운영지체, 2);
		vNB_TH_차로군운영지체 = Math.Round(vNB_TH_차로군운영지체, 2);
		vNB_RT_차로군운영지체 = Math.Round(vNB_RT_차로군운영지체, 2);
		vEB_LT_차로군운영지체 = Math.Round(vEB_LT_차로군운영지체, 2);
		vEB_TH_차로군운영지체 = Math.Round(vEB_TH_차로군운영지체, 2);
		vEB_RT_차로군운영지체 = Math.Round(vEB_RT_차로군운영지체, 2);
	}

	public void 차로군서비스수준산출()
	{
		if (v주도로선택 == "SB~NB")
		{
			if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
			{
				vSB_LT_차로군서비스수준 = 차로군서비스수준비교(vSB_LT_차로군운영지체);
				vSB_TH_차로군서비스수준 = "";
				vSB_RT_차로군서비스수준 = "";
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군서비스수준 = 차로군서비스수준비교(vWB_LT_차로군운영지체);
					vWB_TH_차로군서비스수준 = 차로군서비스수준비교(vWB_TH_차로군운영지체);
					vWB_RT_차로군서비스수준 = 차로군서비스수준비교(vWB_RT_차로군운영지체);
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_LT_차로군서비스수준 = 차로군서비스수준비교(vWB_LT_차로군운영지체);
					vWB_TH_차로군서비스수준 = 차로군서비스수준비교(vWB_TH_차로군운영지체);
					vWB_RT_차로군서비스수준 = "";
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군서비스수준 = "";
					vWB_TH_차로군서비스수준 = 차로군서비스수준비교(vWB_TH_차로군운영지체);
					vWB_RT_차로군서비스수준 = 차로군서비스수준비교(vWB_RT_차로군운영지체);
				}
				else
				{
					vWB_LT_차로군서비스수준 = "";
					vWB_TH_차로군서비스수준 = 차로군서비스수준비교(vWB_TH_차로군운영지체);
					vWB_RT_차로군서비스수준 = "";
				}
				vNB_LT_차로군서비스수준 = 차로군서비스수준비교(vNB_LT_차로군운영지체);
				vNB_TH_차로군서비스수준 = "";
				vNB_RT_차로군서비스수준 = "";
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군서비스수준 = 차로군서비스수준비교(vEB_LT_차로군운영지체);
					vEB_TH_차로군서비스수준 = 차로군서비스수준비교(vEB_TH_차로군운영지체);
					vEB_RT_차로군서비스수준 = 차로군서비스수준비교(vEB_RT_차로군운영지체);
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_LT_차로군서비스수준 = 차로군서비스수준비교(vEB_LT_차로군운영지체);
					vEB_TH_차로군서비스수준 = 차로군서비스수준비교(vEB_TH_차로군운영지체);
					vEB_RT_차로군서비스수준 = "";
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군서비스수준 = "";
					vEB_TH_차로군서비스수준 = 차로군서비스수준비교(vEB_TH_차로군운영지체);
					vEB_RT_차로군서비스수준 = 차로군서비스수준비교(vEB_RT_차로군운영지체);
				}
				else
				{
					vEB_LT_차로군서비스수준 = "";
					vEB_TH_차로군서비스수준 = 차로군서비스수준비교(vEB_TH_차로군운영지체);
					vEB_RT_차로군서비스수준 = "";
				}
			}
			else if (vdWB_접근로활성)
			{
				vSB_LT_차로군서비스수준 = 차로군서비스수준비교(vSB_LT_차로군운영지체);
				vSB_TH_차로군서비스수준 = "";
				vSB_RT_차로군서비스수준 = "";
				if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군서비스수준 = 차로군서비스수준비교(vWB_LT_차로군운영지체);
					vWB_TH_차로군서비스수준 = "";
					vWB_RT_차로군서비스수준 = 차로군서비스수준비교(vWB_RT_차로군운영지체);
				}
				else if (vWB_LT_이동류전용차로수 >= 1m && vWB_RT_이동류전용차로수 == 0m)
				{
					vWB_LT_차로군서비스수준 = 차로군서비스수준비교(vWB_LT_차로군운영지체);
					vWB_TH_차로군서비스수준 = "";
					vWB_RT_차로군서비스수준 = 차로군서비스수준비교(vWB_RT_차로군운영지체);
				}
				else if (vWB_LT_이동류전용차로수 == 0m && vWB_RT_이동류전용차로수 >= 1m)
				{
					vWB_LT_차로군서비스수준 = 차로군서비스수준비교(vWB_LT_차로군운영지체);
					vWB_TH_차로군서비스수준 = "";
					vWB_RT_차로군서비스수준 = 차로군서비스수준비교(vWB_RT_차로군운영지체);
				}
				else
				{
					vWB_LT_차로군서비스수준 = "";
					vWB_TH_차로군서비스수준 = 차로군서비스수준비교(vWB_TH_차로군운영지체);
					vWB_RT_차로군서비스수준 = "";
				}
				vNB_LT_차로군서비스수준 = "";
				vNB_TH_차로군서비스수준 = "";
				vNB_RT_차로군서비스수준 = "";
				vEB_LT_차로군서비스수준 = "";
				vEB_TH_차로군서비스수준 = "";
				vEB_RT_차로군서비스수준 = "";
			}
			else
			{
				vSB_LT_차로군서비스수준 = "";
				vSB_TH_차로군서비스수준 = "";
				vSB_RT_차로군서비스수준 = "";
				vWB_LT_차로군서비스수준 = "";
				vWB_TH_차로군서비스수준 = "";
				vWB_RT_차로군서비스수준 = "";
				vNB_LT_차로군서비스수준 = 차로군서비스수준비교(vNB_LT_차로군운영지체);
				vNB_TH_차로군서비스수준 = "";
				vNB_RT_차로군서비스수준 = "";
				if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군서비스수준 = 차로군서비스수준비교(vEB_LT_차로군운영지체);
					vEB_TH_차로군서비스수준 = "";
					vEB_RT_차로군서비스수준 = 차로군서비스수준비교(vEB_RT_차로군운영지체);
				}
				else if (vEB_LT_이동류전용차로수 >= 1m && vEB_RT_이동류전용차로수 == 0m)
				{
					vEB_LT_차로군서비스수준 = 차로군서비스수준비교(vEB_LT_차로군운영지체);
					vEB_TH_차로군서비스수준 = "";
					vEB_RT_차로군서비스수준 = 차로군서비스수준비교(vEB_RT_차로군운영지체);
				}
				else if (vEB_LT_이동류전용차로수 == 0m && vEB_RT_이동류전용차로수 >= 1m)
				{
					vEB_LT_차로군서비스수준 = 차로군서비스수준비교(vEB_LT_차로군운영지체);
					vEB_TH_차로군서비스수준 = "";
					vEB_RT_차로군서비스수준 = 차로군서비스수준비교(vEB_RT_차로군운영지체);
				}
				else
				{
					vEB_LT_차로군서비스수준 = "";
					vEB_TH_차로군서비스수준 = 차로군서비스수준비교(vEB_TH_차로군운영지체);
					vEB_RT_차로군서비스수준 = "";
				}
			}
		}
		else if (vdSB_접근로활성 & vdWB_접근로활성 & vdNB_접근로활성 & vdEB_접근로활성)
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군서비스수준 = 차로군서비스수준비교(vSB_LT_차로군운영지체);
				vSB_TH_차로군서비스수준 = 차로군서비스수준비교(vSB_TH_차로군운영지체);
				vSB_RT_차로군서비스수준 = 차로군서비스수준비교(vSB_RT_차로군운영지체);
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_LT_차로군서비스수준 = 차로군서비스수준비교(vSB_LT_차로군운영지체);
				vSB_TH_차로군서비스수준 = 차로군서비스수준비교(vSB_TH_차로군운영지체);
				vSB_RT_차로군서비스수준 = "";
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군서비스수준 = "";
				vSB_TH_차로군서비스수준 = 차로군서비스수준비교(vSB_TH_차로군운영지체);
				vSB_RT_차로군서비스수준 = 차로군서비스수준비교(vSB_RT_차로군운영지체);
			}
			else
			{
				vSB_LT_차로군서비스수준 = "";
				vSB_TH_차로군서비스수준 = 차로군서비스수준비교(vSB_TH_차로군운영지체);
				vSB_RT_차로군서비스수준 = "";
			}
			vWB_LT_차로군서비스수준 = 차로군서비스수준비교(vWB_LT_차로군운영지체);
			vWB_TH_차로군서비스수준 = "";
			vWB_RT_차로군서비스수준 = "";
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군서비스수준 = 차로군서비스수준비교(vNB_LT_차로군운영지체);
				vNB_TH_차로군서비스수준 = 차로군서비스수준비교(vNB_TH_차로군운영지체);
				vNB_RT_차로군서비스수준 = 차로군서비스수준비교(vNB_RT_차로군운영지체);
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_LT_차로군서비스수준 = 차로군서비스수준비교(vNB_LT_차로군운영지체);
				vNB_TH_차로군서비스수준 = 차로군서비스수준비교(vNB_TH_차로군운영지체);
				vNB_RT_차로군서비스수준 = "";
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군서비스수준 = "";
				vNB_TH_차로군서비스수준 = 차로군서비스수준비교(vNB_TH_차로군운영지체);
				vNB_RT_차로군서비스수준 = 차로군서비스수준비교(vNB_RT_차로군운영지체);
			}
			else
			{
				vNB_LT_차로군서비스수준 = "";
				vNB_TH_차로군서비스수준 = 차로군서비스수준비교(vNB_TH_차로군운영지체);
				vNB_RT_차로군서비스수준 = "";
			}
			vEB_LT_차로군서비스수준 = 차로군서비스수준비교(vEB_LT_차로군운영지체);
			vEB_TH_차로군서비스수준 = "";
			vEB_RT_차로군서비스수준 = "";
		}
		else if (vdNB_접근로활성)
		{
			vSB_LT_차로군서비스수준 = "";
			vSB_TH_차로군서비스수준 = "";
			vSB_RT_차로군서비스수준 = "";
			vWB_LT_차로군서비스수준 = 차로군서비스수준비교(vWB_LT_차로군운영지체);
			vWB_TH_차로군서비스수준 = "";
			vWB_RT_차로군서비스수준 = "";
			if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군서비스수준 = 차로군서비스수준비교(vNB_LT_차로군운영지체);
				vNB_TH_차로군서비스수준 = "";
				vNB_RT_차로군서비스수준 = 차로군서비스수준비교(vNB_RT_차로군운영지체);
			}
			else if (vNB_LT_이동류전용차로수 >= 1m && vNB_RT_이동류전용차로수 == 0m)
			{
				vNB_LT_차로군서비스수준 = 차로군서비스수준비교(vNB_LT_차로군운영지체);
				vNB_TH_차로군서비스수준 = "";
				vNB_RT_차로군서비스수준 = 차로군서비스수준비교(vNB_RT_차로군운영지체);
			}
			else if (vNB_LT_이동류전용차로수 == 0m && vNB_RT_이동류전용차로수 >= 1m)
			{
				vNB_LT_차로군서비스수준 = 차로군서비스수준비교(vNB_LT_차로군운영지체);
				vNB_TH_차로군서비스수준 = "";
				vNB_RT_차로군서비스수준 = 차로군서비스수준비교(vNB_RT_차로군운영지체);
			}
			else
			{
				vNB_LT_차로군서비스수준 = "";
				vNB_TH_차로군서비스수준 = 차로군서비스수준비교(vNB_TH_차로군운영지체);
				vNB_RT_차로군서비스수준 = "";
			}
			vEB_LT_차로군서비스수준 = "";
			vEB_TH_차로군서비스수준 = "";
			vEB_RT_차로군서비스수준 = "";
		}
		else
		{
			if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군서비스수준 = 차로군서비스수준비교(vSB_LT_차로군운영지체);
				vSB_TH_차로군서비스수준 = "";
				vSB_RT_차로군서비스수준 = 차로군서비스수준비교(vSB_RT_차로군운영지체);
			}
			else if (vSB_LT_이동류전용차로수 >= 1m && vSB_RT_이동류전용차로수 == 0m)
			{
				vSB_LT_차로군서비스수준 = 차로군서비스수준비교(vSB_LT_차로군운영지체);
				vSB_TH_차로군서비스수준 = "";
				vSB_RT_차로군서비스수준 = 차로군서비스수준비교(vSB_RT_차로군운영지체);
			}
			else if (vSB_LT_이동류전용차로수 == 0m && vSB_RT_이동류전용차로수 >= 1m)
			{
				vSB_LT_차로군서비스수준 = 차로군서비스수준비교(vSB_LT_차로군운영지체);
				vSB_TH_차로군서비스수준 = "";
				vSB_RT_차로군서비스수준 = 차로군서비스수준비교(vSB_RT_차로군운영지체);
			}
			else
			{
				vSB_LT_차로군서비스수준 = "";
				vSB_TH_차로군서비스수준 = 차로군서비스수준비교(vSB_TH_차로군운영지체);
				vSB_RT_차로군서비스수준 = "";
			}
			vWB_LT_차로군서비스수준 = "";
			vWB_TH_차로군서비스수준 = "";
			vWB_RT_차로군서비스수준 = "";
			vNB_LT_차로군서비스수준 = "";
			vNB_TH_차로군서비스수준 = "";
			vNB_RT_차로군서비스수준 = "";
			vEB_LT_차로군서비스수준 = 차로군서비스수준비교(vEB_LT_차로군운영지체);
			vEB_TH_차로군서비스수준 = "";
			vEB_RT_차로군서비스수준 = "";
		}
	}

	public void 접근로서비스수준산출()
	{
		vSB_접근로교통량pcph = vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph;
		vWB_접근로교통량pcph = vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph;
		vNB_접근로교통량pcph = vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph;
		vEB_접근로교통량pcph = vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph;
		if (!vdSB_접근로활성)
		{
			vSB_접근로운영지체 = 0.0;
			vSB_접근로서비스수준 = "";
		}
		else if (vdSB_접근로활성 && vSB_LT_차로군교통량pcph + vSB_TH_차로군교통량pcph + vSB_RT_차로군교통량pcph == 0.0)
		{
			vSB_접근로운영지체 = 0.0;
			vSB_접근로서비스수준 = "A";
		}
		else
		{
			vSB_접근로운영지체 = (vSB_LT_차로군교통량pcph * vSB_LT_차로군운영지체 + vSB_TH_차로군교통량pcph * vSB_TH_차로군운영지체 + vSB_RT_차로군교통량pcph * vSB_RT_차로군운영지체) / (vSB_LT_차로군교통량pcph + vSB_TH_차로군교통량pcph + vSB_RT_차로군교통량pcph);
			vSB_접근로운영지체 = Math.Round(vSB_접근로운영지체, 2);
			vSB_접근로서비스수준 = 차로군서비스수준비교(vSB_접근로운영지체);
		}
		if (!vdWB_접근로활성)
		{
			vWB_접근로운영지체 = 0.0;
			vWB_접근로서비스수준 = "";
		}
		else if (vdWB_접근로활성 && vWB_LT_차로군교통량pcph + vWB_TH_차로군교통량pcph + vWB_RT_차로군교통량pcph == 0.0)
		{
			vWB_접근로운영지체 = 0.0;
			vWB_접근로서비스수준 = "A";
		}
		else
		{
			vWB_접근로운영지체 = (vWB_LT_차로군교통량pcph * vWB_LT_차로군운영지체 + vWB_TH_차로군교통량pcph * vWB_TH_차로군운영지체 + vWB_RT_차로군교통량pcph * vWB_RT_차로군운영지체) / (vWB_LT_차로군교통량pcph + vWB_TH_차로군교통량pcph + vWB_RT_차로군교통량pcph);
			vWB_접근로운영지체 = Math.Round(vWB_접근로운영지체, 2);
			vWB_접근로서비스수준 = 차로군서비스수준비교(vWB_접근로운영지체);
		}
		if (!vdNB_접근로활성)
		{
			vNB_접근로운영지체 = 0.0;
			vNB_접근로서비스수준 = "";
		}
		else if (vdNB_접근로활성 && vNB_LT_차로군교통량pcph + vNB_TH_차로군교통량pcph + vNB_RT_차로군교통량pcph == 0.0)
		{
			vNB_접근로운영지체 = 0.0;
			vNB_접근로서비스수준 = "A";
		}
		else
		{
			vNB_접근로운영지체 = (vNB_LT_차로군교통량pcph * vNB_LT_차로군운영지체 + vNB_TH_차로군교통량pcph * vNB_TH_차로군운영지체 + vNB_RT_차로군교통량pcph * vNB_RT_차로군운영지체) / (vNB_LT_차로군교통량pcph + vNB_TH_차로군교통량pcph + vNB_RT_차로군교통량pcph);
			vNB_접근로운영지체 = Math.Round(vNB_접근로운영지체, 2);
			vNB_접근로서비스수준 = 차로군서비스수준비교(vNB_접근로운영지체);
		}
		if (!vdEB_접근로활성)
		{
			vEB_접근로운영지체 = 0.0;
			vEB_접근로서비스수준 = "";
		}
		else if (vdEB_접근로활성 && vEB_LT_차로군교통량pcph + vEB_TH_차로군교통량pcph + vEB_RT_차로군교통량pcph == 0.0)
		{
			vEB_접근로운영지체 = 0.0;
			vEB_접근로서비스수준 = "A";
		}
		else
		{
			vEB_접근로운영지체 = (vEB_LT_차로군교통량pcph * vEB_LT_차로군운영지체 + vEB_TH_차로군교통량pcph * vEB_TH_차로군운영지체 + vEB_RT_차로군교통량pcph * vEB_RT_차로군운영지체) / (vEB_LT_차로군교통량pcph + vEB_TH_차로군교통량pcph + vEB_RT_차로군교통량pcph);
			vEB_접근로운영지체 = Math.Round(vEB_접근로운영지체, 2);
			vEB_접근로서비스수준 = 차로군서비스수준비교(vEB_접근로운영지체);
		}
	}

	public void 교차로서비스수준산출()
	{
		double num = vSB_LT_차로군교통량pcph + vSB_TH_차로군교통량pcph + vSB_RT_차로군교통량pcph;
		double num2 = vWB_LT_차로군교통량pcph + vWB_TH_차로군교통량pcph + vWB_RT_차로군교통량pcph;
		double num3 = vNB_LT_차로군교통량pcph + vNB_TH_차로군교통량pcph + vNB_RT_차로군교통량pcph;
		double num4 = vEB_LT_차로군교통량pcph + vEB_TH_차로군교통량pcph + vEB_RT_차로군교통량pcph;
		double[,] array = new double[4, 2]
		{
			{ vSB_접근로운영지체, num },
			{ vWB_접근로운영지체, num2 },
			{ vNB_접근로운영지체, num3 },
			{ vEB_접근로운영지체, num4 }
		};
		double num5 = 0.0;
		double num6 = 0.0;
		for (int i = 0; i < array.GetLength(0); i++)
		{
			if (array[i, 0] != 0.0)
			{
				num5 += array[i, 0] * array[i, 1];
				num6 += array[i, 1];
			}
		}
		v교차로지체 = num5 / num6;
		v교차로전체교통량pcph = vSB_접근로교통량pcph + vWB_접근로교통량pcph + vNB_접근로교통량pcph + vEB_접근로교통량pcph;
		v교차로지체 = Math.Round(v교차로지체, 2);
		v서비스수준 = 차로군서비스수준비교(v교차로지체);
	}

	public void 접근로교통량산출()
	{
		vSB_접근로교통량pcph = vSB_LT_보정교통량_pcph + vSB_TH_보정교통량_pcph + vSB_RT_보정교통량_pcph;
		vWB_접근로교통량pcph = vWB_LT_보정교통량_pcph + vWB_TH_보정교통량_pcph + vWB_RT_보정교통량_pcph;
		vNB_접근로교통량pcph = vNB_LT_보정교통량_pcph + vNB_TH_보정교통량_pcph + vNB_RT_보정교통량_pcph;
		vEB_접근로교통량pcph = vEB_LT_보정교통량_pcph + vEB_TH_보정교통량_pcph + vEB_RT_보정교통량_pcph;
	}

	public void 교차로총교통량산출()
	{
		v교차로전체교통량pcph = vSB_접근로교통량pcph + vWB_접근로교통량pcph + vNB_접근로교통량pcph + vEB_접근로교통량pcph;
	}

	public void 교차로결과산출()
	{
		if (vSB_접근로교통량pcph + vNB_접근로교통량pcph > vEB_접근로교통량pcph + vWB_접근로교통량pcph)
		{
			v주도로교통량pcph = vSB_접근로교통량pcph + vNB_접근로교통량pcph;
			v주도로교통량비 = ((v교차로전체교통량pcph == 0.0) ? 0.0 : (v주도로교통량pcph / v교차로전체교통량pcph * 100.0));
			v기울기 = 기울기산출(v주도로교통량비);
			v상충횟수 = v기울기 * v교차로전체교통량pcph;
			v서비스수준 = 무통제교차로서비스수준(v교차로전체교통량pcph, v주도로교통량비);
			v주도로교통량비 = Math.Round(v주도로교통량비, 1);
		}
		else
		{
			v주도로교통량pcph = vWB_접근로교통량pcph + vEB_접근로교통량pcph;
			v주도로교통량비 = ((v교차로전체교통량pcph == 0.0) ? 0.0 : (v주도로교통량pcph / v교차로전체교통량pcph * 100.0));
			v기울기 = 기울기산출(v주도로교통량비);
			v상충횟수 = v기울기 * v교차로전체교통량pcph;
			v서비스수준 = 무통제교차로서비스수준(v교차로전체교통량pcph, v주도로교통량비);
			v주도로교통량비 = Math.Round(v주도로교통량비, 1);
		}
	}

	private int 잠재용량(double 상충교통류, double 임계간격, double 추종시간)
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		num2 = (0.0 - 상충교통류 * 임계간격) / 3600.0;
		num3 = (0.0 - 상충교통류 * 추종시간) / 3600.0;
		num4 = Math.Exp(num2);
		num5 = Math.Exp(num3);
		num = 상충교통류 * num4 / (1.0 - num5);
		return Convert.ToInt32(num);
	}

	public double 운영지체계산(double 차로군용량pcph, double 차로군포화도)
	{
		double num = 0.0;
		return 3600.0 / 차로군용량pcph + 900.0 * (double)v분석시간 * (차로군포화도 - 1.0 + Math.Sqrt(Math.Pow(차로군포화도 - 1.0, 2.0) + 3600.0 / 차로군용량pcph * 차로군포화도 / (450.0 * (double)v분석시간))) + 5.0;
	}

	public double 임계간격산출(string 방향, string 차로군, string 교차로형태)
	{
		double result = 0.0;
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 임계간격 from 비신호교차로_양방향정지교차로의임계간격과추종시간_표10_1 where 방향 = '" + 방향 + "' and 차로군 = '" + 차로군 + "' and 교차로형태 = '" + 교차로형태 + "'";
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = double.Parse(val3["임계간격"].ToString());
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

	public double 추종시간산출(string 방향, string 차로군, string 교차로형태)
	{
		double result = 0.0;
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 추종시간 from 비신호교차로_양방향정지교차로의임계간격과추종시간_표10_1 where 방향 = '" + 방향 + "' and 차로군 = '" + 차로군 + "' and 교차로형태 = '" + 교차로형태 + "'";
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = double.Parse(val3["추종시간"].ToString());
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

	public string 차로군서비스수준비교(double 운영지체)
	{
		string result = "";
		try
		{
			if (운영지체 < 0.0)
			{
				return result = "A";
			}
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((운영지체 != 0.0) ? ("select 서비스수준 from 비신호교차로_양방향정지교차로의서비스수준_표10_2 where 평균운영지체_초과 < " + 운영지체 + " and 평균운영지체_이하 >= " + 운영지체) : ("select 서비스수준 from 비신호교차로_양방향정지교차로의서비스수준_표10_2 where 평균운영지체_초과 <= " + 운영지체 + " and 평균운영지체_이하 >= " + 운영지체));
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

	public double 기울기산출(double 교통량비)
	{
		double result = 0.0;
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 기울기 from 비신호교차로_무통제교차로교통량_상충횟수관계식계수_표10_3 where 주도로교통량비_이상 <= " + 교통량비 + " and 주도로교통량비_미만 > " + 교통량비;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = double.Parse(val3["기울기"].ToString());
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

	public string 무통제교차로서비스수준(double 교차로전체교통량, double 주도로교통량비)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((교차로전체교통량 != 0.0) ? ("select 서비스수준 from 비신호교차로_무통제교차로의서비수수준_표10_4_1 where 주도로교통량비율_이상 <= " + 주도로교통량비 + " and 주도로교통량비율_미만 > " + 주도로교통량비 + " and 교차로총교통량_초과 < " + 교차로전체교통량 + " and 교차로총교통량_이하 >= " + 교차로전체교통량) : ("select 서비스수준 from 비신호교차로_무통제교차로의서비수수준_표10_4_1 where 주도로교통량비율_이상 <= " + 주도로교통량비 + " and 주도로교통량비율_미만 > " + 주도로교통량비 + " and 교차로총교통량_초과 <= " + 교차로전체교통량 + " and 교차로총교통량_이하 >= " + 교차로전체교통량));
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
}
