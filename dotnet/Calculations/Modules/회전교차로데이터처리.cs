using System;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;

namespace KHCM2019.회전교차로;

[Serializable]
public class 회전교차로데이터처리
{
	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v분석파일종류;

	public object v교차로기하구조;

	public decimal v분석시간대;

	public object v조사일자;

	public object v분석일자;

	public string v교차로명;

	public string v분석자명;

	public string v조사자명;

	public string v비고;

	public string v가로명;

	public decimal v중차량구성비;

	public decimal vPHF;

	public decimal v분석시간;

	public decimal v회전차로수;

	public bool vdSB_접근로활성;

	public bool vdSWB_접근로활성;

	public bool vdWB_접근로활성;

	public bool vdNWB_접근로활성;

	public bool vdNB_접근로활성;

	public bool vdNEB_접근로활성;

	public bool vdEB_접근로활성;

	public bool vdSEB_접근로활성;

	public int vSB_진입차로수;

	public int vSB_횡단보행량;

	public int vSB_교통량;

	public int vSB_SB;

	public int vSB_SWB;

	public int vSB_WB;

	public int vSB_NWB;

	public int vSB_NB;

	public int vSB_NEB;

	public int vSB_EB;

	public int vSB_SEB;

	public bool vSB_우회전전용차로;

	public int vSWB_진입차로수;

	public int vSWB_횡단보행량;

	public int vSWB_교통량;

	public int vSWB_SB;

	public int vSWB_SWB;

	public int vSWB_WB;

	public int vSWB_NWB;

	public int vSWB_NB;

	public int vSWB_NEB;

	public int vSWB_EB;

	public int vSWB_SEB;

	public bool vSWB_우회전전용차로;

	public int vWB_진입차로수;

	public int vWB_횡단보행량;

	public int vWB_교통량;

	public int vWB_SB;

	public int vWB_SWB;

	public int vWB_WB;

	public int vWB_NWB;

	public int vWB_NB;

	public int vWB_NEB;

	public int vWB_EB;

	public int vWB_SEB;

	public bool vWB_우회전전용차로;

	public int vNWB_진입차로수;

	public int vNWB_횡단보행량;

	public int vNWB_교통량;

	public int vNWB_SB;

	public int vNWB_SWB;

	public int vNWB_WB;

	public int vNWB_NWB;

	public int vNWB_NB;

	public int vNWB_NEB;

	public int vNWB_EB;

	public int vNWB_SEB;

	public bool vNWB_우회전전용차로;

	public int vNB_진입차로수;

	public int vNB_횡단보행량;

	public int vNB_교통량;

	public int vNB_SB;

	public int vNB_SWB;

	public int vNB_WB;

	public int vNB_NWB;

	public int vNB_NB;

	public int vNB_NEB;

	public int vNB_EB;

	public int vNB_SEB;

	public bool vNB_우회전전용차로;

	public int vNEB_진입차로수;

	public int vNEB_횡단보행량;

	public int vNEB_교통량;

	public int vNEB_SB;

	public int vNEB_SWB;

	public int vNEB_WB;

	public int vNEB_NWB;

	public int vNEB_NB;

	public int vNEB_NEB;

	public int vNEB_EB;

	public int vNEB_SEB;

	public bool vNEB_우회전전용차로;

	public int vEB_진입차로수;

	public int vEB_횡단보행량;

	public int vEB_교통량;

	public int vEB_SB;

	public int vEB_SWB;

	public int vEB_WB;

	public int vEB_NWB;

	public int vEB_NB;

	public int vEB_NEB;

	public int vEB_EB;

	public int vEB_SEB;

	public bool vEB_우회전전용차로;

	public int vSEB_진입차로수;

	public int vSEB_횡단보행량;

	public int vSEB_교통량;

	public int vSEB_SB;

	public int vSEB_SWB;

	public int vSEB_WB;

	public int vSEB_NWB;

	public int vSEB_NB;

	public int vSEB_NEB;

	public int vSEB_EB;

	public int vSEB_SEB;

	public bool vSEB_우회전전용차로;

	public decimal v중차량환산계수;

	public int vSB_SB_pcph;

	public int vSB_SWB_pcph;

	public int vSB_WB_pcph;

	public int vSB_NWB_pcph;

	public int vSB_NB_pcph;

	public int vSB_NEB_pcph;

	public int vSB_EB_pcph;

	public int vSB_SEB_pcph;

	public int vSWB_SB_pcph;

	public int vSWB_SWB_pcph;

	public int vSWB_WB_pcph;

	public int vSWB_NWB_pcph;

	public int vSWB_NB_pcph;

	public int vSWB_NEB_pcph;

	public int vSWB_EB_pcph;

	public int vSWB_SEB_pcph;

	public int vWB_SB_pcph;

	public int vWB_SWB_pcph;

	public int vWB_WB_pcph;

	public int vWB_NWB_pcph;

	public int vWB_NB_pcph;

	public int vWB_NEB_pcph;

	public int vWB_EB_pcph;

	public int vWB_SEB_pcph;

	public int vNWB_SB_pcph;

	public int vNWB_SWB_pcph;

	public int vNWB_WB_pcph;

	public int vNWB_NWB_pcph;

	public int vNWB_NB_pcph;

	public int vNWB_NEB_pcph;

	public int vNWB_EB_pcph;

	public int vNWB_SEB_pcph;

	public int vNB_SB_pcph;

	public int vNB_SWB_pcph;

	public int vNB_WB_pcph;

	public int vNB_NWB_pcph;

	public int vNB_NB_pcph;

	public int vNB_NEB_pcph;

	public int vNB_EB_pcph;

	public int vNB_SEB_pcph;

	public int vNEB_SB_pcph;

	public int vNEB_SWB_pcph;

	public int vNEB_WB_pcph;

	public int vNEB_NWB_pcph;

	public int vNEB_NB_pcph;

	public int vNEB_NEB_pcph;

	public int vNEB_EB_pcph;

	public int vNEB_SEB_pcph;

	public int vEB_SB_pcph;

	public int vEB_SWB_pcph;

	public int vEB_WB_pcph;

	public int vEB_NWB_pcph;

	public int vEB_NB_pcph;

	public int vEB_NEB_pcph;

	public int vEB_EB_pcph;

	public int vEB_SEB_pcph;

	public int vSEB_SB_pcph;

	public int vSEB_SWB_pcph;

	public int vSEB_WB_pcph;

	public int vSEB_NWB_pcph;

	public int vSEB_NB_pcph;

	public int vSEB_NEB_pcph;

	public int vSEB_EB_pcph;

	public int vSEB_SEB_pcph;

	public int vSB_진입교통량Pcph;

	public int vSWB_진입교통량Pcph;

	public int vWB_진입교통량Pcph;

	public int vNWB_진입교통량Pcph;

	public int vNB_진입교통량Pcph;

	public int vNEB_진입교통량Pcph;

	public int vEB_진입교통량Pcph;

	public int vSEB_진입교통량Pcph;

	public int vSB_우회전제외교통량;

	public int vSWB_우회전제외교통량;

	public int vWB_우회전제외교통량;

	public int vNWB_우회전제외교통량;

	public int vNB_우회전제외교통량;

	public int vNEB_우회전제외교통량;

	public int vEB_우회전제외교통량;

	public int vSEB_우회전제외교통량;

	public int vSB_산출진입교통량Pcph;

	public int vSWB_산출진입교통량Pcph;

	public int vWB_산출진입교통량Pcph;

	public int vNWB_산출진입교통량Pcph;

	public int vNB_산출진입교통량Pcph;

	public int vNEB_산출진입교통량Pcph;

	public int vEB_산출진입교통량Pcph;

	public int vSEB_산출진입교통량Pcph;

	public int vSB_상충교통량Pcph;

	public int vSWB_상충교통량Pcph;

	public int vWB_상충교통량Pcph;

	public int vNWB_상충교통량Pcph;

	public int vNB_상충교통량Pcph;

	public int vNEB_상충교통량Pcph;

	public int vEB_상충교통량Pcph;

	public int vSEB_상충교통량Pcph;

	public float vSB_임계간격;

	public float vSWB_임계간격;

	public float vWB_임계간격;

	public float vNWB_임계간격;

	public float vNB_임계간격;

	public float vNEB_임계간격;

	public float vEB_임계간격;

	public float vSEB_임계간격;

	public float vSB_추종시간;

	public float vSWB_추종시간;

	public float vWB_추종시간;

	public float vNWB_추종시간;

	public float vNB_추종시간;

	public float vNEB_추종시간;

	public float vEB_추종시간;

	public float vSEB_추종시간;

	public float vSB_최소차두간격;

	public float vSWB_최소차두간격;

	public float vWB_최소차두간격;

	public float vNWB_최소차두간격;

	public float vNB_최소차두간격;

	public float vNEB_최소차두간격;

	public float vEB_최소차두간격;

	public float vSEB_최소차두간격;

	public float vSB_진입차로영향계수;

	public float vSWB_진입차로영향계수;

	public float vWB_진입차로영향계수;

	public float vNWB_진입차로영향계수;

	public float vNB_진입차로영향계수;

	public float vNEB_진입차로영향계수;

	public float vEB_진입차로영향계수;

	public float vSEB_진입차로영향계수;

	public float vSB_횡단보행자영향계수;

	public float vSWB_횡단보행자영향계수;

	public float vWB_횡단보행자영향계수;

	public float vNWB_횡단보행자영향계수;

	public float vNB_횡단보행자영향계수;

	public float vNEB_횡단보행자영향계수;

	public float vEB_횡단보행자영향계수;

	public float vSEB_횡단보행자영향계수;

	public int vSB_산출진입교통량Vph;

	public int vSWB_산출진입교통량Vph;

	public int vWB_산출진입교통량Vph;

	public int vNWB_산출진입교통량Vph;

	public int vNB_산출진입교통량Vph;

	public int vNEB_산출진입교통량Vph;

	public int vEB_산출진입교통량Vph;

	public int vSEB_산출진입교통량Vph;

	public int vSB_진입용량Pcph;

	public int vSWB_진입용량Pcph;

	public int vWB_진입용량Pcph;

	public int vNWB_진입용량Pcph;

	public int vNB_진입용량Pcph;

	public int vNEB_진입용량Pcph;

	public int vEB_진입용량Pcph;

	public int vSEB_진입용량Pcph;

	public int vSB_진입용량Vph;

	public int vSWB_진입용량Vph;

	public int vWB_진입용량Vph;

	public int vNWB_진입용량Vph;

	public int vNB_진입용량Vph;

	public int vNEB_진입용량Vph;

	public int vEB_진입용량Vph;

	public int vSEB_진입용량Vph;

	public double vSB_교통량대용량비;

	public double vSWB_교통량대용량비;

	public double vWB_교통량대용량비;

	public double vNWB_교통량대용량비;

	public double vNB_교통량대용량비;

	public double vNEB_교통량대용량비;

	public double vEB_교통량대용량비;

	public double vSEB_교통량대용량비;

	public double vSB_접근로평균지체;

	public double vSWB_접근로평균지체;

	public double vWB_접근로평균지체;

	public double vNWB_접근로평균지체;

	public double vNB_접근로평균지체;

	public double vNEB_접근로평균지체;

	public double vEB_접근로평균지체;

	public double vSEB_접근로평균지체;

	public string vSB_접근로서비스수준;

	public string vSWB_접근로서비스수준;

	public string vWB_접근로서비스수준;

	public string vNWB_접근로서비스수준;

	public string vNB_접근로서비스수준;

	public string vNEB_접근로서비스수준;

	public string vEB_접근로서비스수준;

	public string vSEB_접근로서비스수준;

	public int v교차로전체교통량;

	public double v교차로지체;

	public string v서비스수준;

	public void 교통량보정및진입교통량산출()
	{
		decimal num = 승용차환산계수산출(v회전차로수, v중차량구성비);
		v중차량환산계수 = 1m / (1m + v중차량구성비 / 100m * (num - 1m));
		vSB_SB_pcph = (int)Math.Round((decimal)vSB_SB / vPHF / v중차량환산계수);
		vSB_SWB_pcph = (int)Math.Round((decimal)vSB_SWB / vPHF / v중차량환산계수);
		vSB_WB_pcph = (int)Math.Round((decimal)vSB_WB / vPHF / v중차량환산계수);
		vSB_NWB_pcph = (int)Math.Round((decimal)vSB_NWB / vPHF / v중차량환산계수);
		vSB_NB_pcph = (int)Math.Round((decimal)vSB_NB / vPHF / v중차량환산계수);
		vSB_NEB_pcph = (int)Math.Round((decimal)vSB_NEB / vPHF / v중차량환산계수);
		vSB_EB_pcph = (int)Math.Round((decimal)vSB_EB / vPHF / v중차량환산계수);
		vSB_SEB_pcph = (int)Math.Round((decimal)vSB_SEB / vPHF / v중차량환산계수);
		vSB_진입교통량Pcph = vSB_SB_pcph + vSB_SWB_pcph + vSB_WB_pcph + vSB_NWB_pcph + vSB_NB_pcph + vSB_NEB_pcph + vSB_EB_pcph + vSB_SEB_pcph;
		if (vSB_우회전전용차로 && vdSEB_접근로활성)
		{
			vSB_산출진입교통량Pcph = vSB_진입교통량Pcph - vSB_SEB_pcph;
			vSB_우회전제외교통량 = vSB_SEB_pcph;
		}
		else if (vSB_우회전전용차로 && vdEB_접근로활성)
		{
			vSB_산출진입교통량Pcph = vSB_진입교통량Pcph - vSB_EB_pcph;
			vSB_우회전제외교통량 = vSB_EB_pcph;
		}
		else if (vSB_우회전전용차로 && vdNEB_접근로활성)
		{
			vSB_산출진입교통량Pcph = vSB_진입교통량Pcph - vSB_NEB_pcph;
			vSB_우회전제외교통량 = vSB_NEB_pcph;
		}
		else if (vSB_우회전전용차로 && vdNB_접근로활성)
		{
			vSB_산출진입교통량Pcph = vSB_진입교통량Pcph - vSB_NB_pcph;
			vSB_우회전제외교통량 = vSB_NB_pcph;
		}
		else if (vSB_우회전전용차로 && vdNWB_접근로활성)
		{
			vSB_산출진입교통량Pcph = vSB_진입교통량Pcph - vSB_NWB_pcph;
			vSB_우회전제외교통량 = vSB_NWB_pcph;
		}
		else if (vSB_우회전전용차로 && vdWB_접근로활성)
		{
			vSB_산출진입교통량Pcph = vSB_진입교통량Pcph - vSB_WB_pcph;
			vSB_우회전제외교통량 = vSB_WB_pcph;
		}
		else
		{
			vSB_산출진입교통량Pcph = vSB_진입교통량Pcph;
			vSB_우회전제외교통량 = 0;
		}
		vSWB_SB_pcph = (int)Math.Round((decimal)vSWB_SB / vPHF / v중차량환산계수);
		vSWB_SWB_pcph = (int)Math.Round((decimal)vSWB_SWB / vPHF / v중차량환산계수);
		vSWB_WB_pcph = (int)Math.Round((decimal)vSWB_WB / vPHF / v중차량환산계수);
		vSWB_NWB_pcph = (int)Math.Round((decimal)vSWB_NWB / vPHF / v중차량환산계수);
		vSWB_NB_pcph = (int)Math.Round((decimal)vSWB_NB / vPHF / v중차량환산계수);
		vSWB_NEB_pcph = (int)Math.Round((decimal)vSWB_NEB / vPHF / v중차량환산계수);
		vSWB_EB_pcph = (int)Math.Round((decimal)vSWB_EB / vPHF / v중차량환산계수);
		vSWB_SEB_pcph = (int)Math.Round((decimal)vSWB_SEB / vPHF / v중차량환산계수);
		vSWB_진입교통량Pcph = vSWB_SB_pcph + vSWB_SWB_pcph + vSWB_WB_pcph + vSWB_NWB_pcph + vSWB_NB_pcph + vSWB_NEB_pcph + vSWB_EB_pcph + vSWB_SEB_pcph;
		if (vSWB_우회전전용차로 && vdSB_접근로활성)
		{
			vSWB_산출진입교통량Pcph = vSWB_진입교통량Pcph - vSWB_SB_pcph;
			vSWB_우회전제외교통량 = vSWB_SB_pcph;
		}
		else if (vSWB_우회전전용차로 && vdSEB_접근로활성)
		{
			vSWB_산출진입교통량Pcph = vSWB_진입교통량Pcph - vSWB_SEB_pcph;
			vSWB_우회전제외교통량 = vSWB_SEB_pcph;
		}
		else if (vSWB_우회전전용차로 && vdEB_접근로활성)
		{
			vSWB_산출진입교통량Pcph = vSWB_진입교통량Pcph - vSWB_EB_pcph;
			vSWB_우회전제외교통량 = vSWB_EB_pcph;
		}
		else if (vSWB_우회전전용차로 && vdNEB_접근로활성)
		{
			vSWB_산출진입교통량Pcph = vSWB_진입교통량Pcph - vSWB_NEB_pcph;
			vSWB_우회전제외교통량 = vSWB_NEB_pcph;
		}
		else if (vSWB_우회전전용차로 && vdNB_접근로활성)
		{
			vSWB_산출진입교통량Pcph = vSWB_진입교통량Pcph - vSWB_NB_pcph;
			vSWB_우회전제외교통량 = vSWB_NB_pcph;
		}
		else if (vSWB_우회전전용차로 && vdNWB_접근로활성)
		{
			vSWB_산출진입교통량Pcph = vSWB_진입교통량Pcph - vSWB_NWB_pcph;
			vSWB_우회전제외교통량 = vSWB_NWB_pcph;
		}
		else
		{
			vSWB_산출진입교통량Pcph = vSWB_진입교통량Pcph;
			vSWB_우회전제외교통량 = 0;
		}
		vWB_SB_pcph = (int)Math.Round((decimal)vWB_SB / vPHF / v중차량환산계수);
		vWB_SWB_pcph = (int)Math.Round((decimal)vWB_SWB / vPHF / v중차량환산계수);
		vWB_WB_pcph = (int)Math.Round((decimal)vWB_WB / vPHF / v중차량환산계수);
		vWB_NWB_pcph = (int)Math.Round((decimal)vWB_NWB / vPHF / v중차량환산계수);
		vWB_NB_pcph = (int)Math.Round((decimal)vWB_NB / vPHF / v중차량환산계수);
		vWB_NEB_pcph = (int)Math.Round((decimal)vWB_NEB / vPHF / v중차량환산계수);
		vWB_EB_pcph = (int)Math.Round((decimal)vWB_EB / vPHF / v중차량환산계수);
		vWB_SEB_pcph = (int)Math.Round((decimal)vWB_SEB / vPHF / v중차량환산계수);
		vWB_진입교통량Pcph = vWB_SB_pcph + vWB_SWB_pcph + vWB_WB_pcph + vWB_NWB_pcph + vWB_NB_pcph + vWB_NEB_pcph + vWB_EB_pcph + vWB_SEB_pcph;
		if (vWB_우회전전용차로 && vdSWB_접근로활성)
		{
			vWB_산출진입교통량Pcph = vWB_진입교통량Pcph - vWB_SWB_pcph;
			vWB_우회전제외교통량 = vWB_SWB_pcph;
		}
		else if (vWB_우회전전용차로 && vdSB_접근로활성)
		{
			vWB_산출진입교통량Pcph = vWB_진입교통량Pcph - vWB_SB_pcph;
			vWB_우회전제외교통량 = vWB_SB_pcph;
		}
		else if (vWB_우회전전용차로 && vdSEB_접근로활성)
		{
			vWB_산출진입교통량Pcph = vWB_진입교통량Pcph - vWB_SEB_pcph;
			vWB_우회전제외교통량 = vWB_SEB_pcph;
		}
		else if (vWB_우회전전용차로 && vdEB_접근로활성)
		{
			vWB_산출진입교통량Pcph = vWB_진입교통량Pcph - vWB_EB_pcph;
			vWB_우회전제외교통량 = vWB_EB_pcph;
		}
		else if (vWB_우회전전용차로 && vdNEB_접근로활성)
		{
			vWB_산출진입교통량Pcph = vWB_진입교통량Pcph - vWB_NEB_pcph;
			vWB_우회전제외교통량 = vWB_NEB_pcph;
		}
		else if (vWB_우회전전용차로 && vdNB_접근로활성)
		{
			vWB_산출진입교통량Pcph = vWB_진입교통량Pcph - vWB_NB_pcph;
			vWB_우회전제외교통량 = vWB_NB_pcph;
		}
		else
		{
			vWB_산출진입교통량Pcph = vWB_진입교통량Pcph;
			vWB_우회전제외교통량 = 0;
		}
		vNWB_SB_pcph = (int)Math.Round((decimal)vNWB_SB / vPHF / v중차량환산계수);
		vNWB_SWB_pcph = (int)Math.Round((decimal)vNWB_SWB / vPHF / v중차량환산계수);
		vNWB_WB_pcph = (int)Math.Round((decimal)vNWB_WB / vPHF / v중차량환산계수);
		vNWB_NWB_pcph = (int)Math.Round((decimal)vNWB_NWB / vPHF / v중차량환산계수);
		vNWB_NB_pcph = (int)Math.Round((decimal)vNWB_NB / vPHF / v중차량환산계수);
		vNWB_NEB_pcph = (int)Math.Round((decimal)vNWB_NEB / vPHF / v중차량환산계수);
		vNWB_EB_pcph = (int)Math.Round((decimal)vNWB_EB / vPHF / v중차량환산계수);
		vNWB_SEB_pcph = (int)Math.Round((decimal)vNWB_SEB / vPHF / v중차량환산계수);
		vNWB_진입교통량Pcph = vNWB_SB_pcph + vNWB_SWB_pcph + vNWB_WB_pcph + vNWB_NWB_pcph + vNWB_NB_pcph + vNWB_NEB_pcph + vNWB_EB_pcph + vNWB_SEB_pcph;
		if (vNWB_우회전전용차로 && vdWB_접근로활성)
		{
			vNWB_산출진입교통량Pcph = vNWB_진입교통량Pcph - vNWB_WB_pcph;
			vNWB_우회전제외교통량 = vNWB_WB_pcph;
		}
		else if (vNWB_우회전전용차로 && vdSWB_접근로활성)
		{
			vNWB_산출진입교통량Pcph = vNWB_진입교통량Pcph - vNWB_SWB_pcph;
			vNWB_우회전제외교통량 = vNWB_SWB_pcph;
		}
		else if (vNWB_우회전전용차로 && vdSB_접근로활성)
		{
			vNWB_산출진입교통량Pcph = vNWB_진입교통량Pcph - vNWB_SB_pcph;
			vNWB_우회전제외교통량 = vNWB_SB_pcph;
		}
		else if (vNWB_우회전전용차로 && vdSEB_접근로활성)
		{
			vNWB_산출진입교통량Pcph = vNWB_진입교통량Pcph - vNWB_SEB_pcph;
			vNWB_우회전제외교통량 = vNWB_SEB_pcph;
		}
		else if (vNWB_우회전전용차로 && vdEB_접근로활성)
		{
			vNWB_산출진입교통량Pcph = vNWB_진입교통량Pcph - vNWB_EB_pcph;
			vNWB_우회전제외교통량 = vNWB_EB_pcph;
		}
		else if (vNWB_우회전전용차로 && vdNEB_접근로활성)
		{
			vNWB_산출진입교통량Pcph = vNWB_진입교통량Pcph - vNWB_NEB_pcph;
			vNWB_우회전제외교통량 = vNWB_NEB_pcph;
		}
		else
		{
			vNWB_산출진입교통량Pcph = vNWB_진입교통량Pcph;
			vNWB_우회전제외교통량 = 0;
		}
		vNB_SB_pcph = (int)Math.Round((decimal)vNB_SB / vPHF / v중차량환산계수);
		vNB_SWB_pcph = (int)Math.Round((decimal)vNB_SWB / vPHF / v중차량환산계수);
		vNB_WB_pcph = (int)Math.Round((decimal)vNB_WB / vPHF / v중차량환산계수);
		vNB_NWB_pcph = (int)Math.Round((decimal)vNB_NWB / vPHF / v중차량환산계수);
		vNB_NB_pcph = (int)Math.Round((decimal)vNB_NB / vPHF / v중차량환산계수);
		vNB_NEB_pcph = (int)Math.Round((decimal)vNB_NEB / vPHF / v중차량환산계수);
		vNB_EB_pcph = (int)Math.Round((decimal)vNB_EB / vPHF / v중차량환산계수);
		vNB_SEB_pcph = (int)Math.Round((decimal)vNB_SEB / vPHF / v중차량환산계수);
		vNB_진입교통량Pcph = vNB_SB_pcph + vNB_SWB_pcph + vNB_WB_pcph + vNB_NWB_pcph + vNB_NB_pcph + vNB_NEB_pcph + vNB_EB_pcph + vNB_SEB_pcph;
		if (vNB_우회전전용차로 && vdNWB_접근로활성)
		{
			vNB_산출진입교통량Pcph = vNB_진입교통량Pcph - vNB_NWB_pcph;
			vNB_우회전제외교통량 = vNB_NWB_pcph;
		}
		else if (vNB_우회전전용차로 && vdWB_접근로활성)
		{
			vNB_산출진입교통량Pcph = vNB_진입교통량Pcph - vNB_WB_pcph;
			vNB_우회전제외교통량 = vNB_WB_pcph;
		}
		else if (vNB_우회전전용차로 && vdSWB_접근로활성)
		{
			vNB_산출진입교통량Pcph = vNB_진입교통량Pcph - vNB_SWB_pcph;
			vNB_우회전제외교통량 = vNB_SWB_pcph;
		}
		else if (vNB_우회전전용차로 && vdSB_접근로활성)
		{
			vNB_산출진입교통량Pcph = vNB_진입교통량Pcph - vNB_SB_pcph;
			vNB_우회전제외교통량 = vNB_SB_pcph;
		}
		else if (vNB_우회전전용차로 && vdSEB_접근로활성)
		{
			vNB_산출진입교통량Pcph = vNB_진입교통량Pcph - vNB_SEB_pcph;
			vNB_우회전제외교통량 = vNB_SEB_pcph;
		}
		else if (vNB_우회전전용차로 && vdEB_접근로활성)
		{
			vNB_산출진입교통량Pcph = vNB_진입교통량Pcph - vNB_EB_pcph;
			vNB_우회전제외교통량 = vNB_EB_pcph;
		}
		else
		{
			vNB_산출진입교통량Pcph = vNB_진입교통량Pcph;
			vNB_우회전제외교통량 = 0;
		}
		vNEB_SB_pcph = (int)Math.Round((decimal)vNEB_SB / vPHF / v중차량환산계수);
		vNEB_SWB_pcph = (int)Math.Round((decimal)vNEB_SWB / vPHF / v중차량환산계수);
		vNEB_WB_pcph = (int)Math.Round((decimal)vNEB_WB / vPHF / v중차량환산계수);
		vNEB_NWB_pcph = (int)Math.Round((decimal)vNEB_NWB / vPHF / v중차량환산계수);
		vNEB_NB_pcph = (int)Math.Round((decimal)vNEB_NB / vPHF / v중차량환산계수);
		vNEB_NEB_pcph = (int)Math.Round((decimal)vNEB_NEB / vPHF / v중차량환산계수);
		vNEB_EB_pcph = (int)Math.Round((decimal)vNEB_EB / vPHF / v중차량환산계수);
		vNEB_SEB_pcph = (int)Math.Round((decimal)vNEB_SEB / vPHF / v중차량환산계수);
		vNEB_진입교통량Pcph = vNEB_SB_pcph + vNEB_SWB_pcph + vNEB_WB_pcph + vNEB_NWB_pcph + vNEB_NB_pcph + vNEB_NEB_pcph + vNEB_EB_pcph + vNEB_SEB_pcph;
		if (vNEB_우회전전용차로 && vdNB_접근로활성)
		{
			vNEB_산출진입교통량Pcph = vNEB_진입교통량Pcph - vNEB_NB_pcph;
			vNEB_우회전제외교통량 = vNEB_NB_pcph;
		}
		else if (vNEB_우회전전용차로 && vdNWB_접근로활성)
		{
			vNEB_산출진입교통량Pcph = vNEB_진입교통량Pcph - vNEB_NWB_pcph;
			vNEB_우회전제외교통량 = vNEB_NWB_pcph;
		}
		else if (vNEB_우회전전용차로 && vdWB_접근로활성)
		{
			vNEB_산출진입교통량Pcph = vNEB_진입교통량Pcph - vNEB_WB_pcph;
			vNEB_우회전제외교통량 = vNEB_WB_pcph;
		}
		else if (vNEB_우회전전용차로 && vdSWB_접근로활성)
		{
			vNEB_산출진입교통량Pcph = vNEB_진입교통량Pcph - vNEB_SWB_pcph;
			vNEB_우회전제외교통량 = vNEB_SWB_pcph;
		}
		else if (vNEB_우회전전용차로 && vdSB_접근로활성)
		{
			vNEB_산출진입교통량Pcph = vNEB_진입교통량Pcph - vNEB_SB_pcph;
			vNEB_우회전제외교통량 = vNEB_SB_pcph;
		}
		else if (vNEB_우회전전용차로 && vdSEB_접근로활성)
		{
			vNEB_산출진입교통량Pcph = vNEB_진입교통량Pcph - vNEB_SEB_pcph;
			vNEB_우회전제외교통량 = vNEB_SEB_pcph;
		}
		else
		{
			vNEB_산출진입교통량Pcph = vNEB_진입교통량Pcph;
			vNEB_우회전제외교통량 = 0;
		}
		vEB_SB_pcph = (int)Math.Round((decimal)vEB_SB / vPHF / v중차량환산계수);
		vEB_SWB_pcph = (int)Math.Round((decimal)vEB_SWB / vPHF / v중차량환산계수);
		vEB_WB_pcph = (int)Math.Round((decimal)vEB_WB / vPHF / v중차량환산계수);
		vEB_NWB_pcph = (int)Math.Round((decimal)vEB_NWB / vPHF / v중차량환산계수);
		vEB_NB_pcph = (int)Math.Round((decimal)vEB_NB / vPHF / v중차량환산계수);
		vEB_NEB_pcph = (int)Math.Round((decimal)vEB_NEB / vPHF / v중차량환산계수);
		vEB_EB_pcph = (int)Math.Round((decimal)vEB_EB / vPHF / v중차량환산계수);
		vEB_SEB_pcph = (int)Math.Round((decimal)vEB_SEB / vPHF / v중차량환산계수);
		vEB_진입교통량Pcph = vEB_SB_pcph + vEB_SWB_pcph + vEB_WB_pcph + vEB_NWB_pcph + vEB_NB_pcph + vEB_NEB_pcph + vEB_EB_pcph + vEB_SEB_pcph;
		if (vEB_우회전전용차로 && vdNEB_접근로활성)
		{
			vEB_산출진입교통량Pcph = vEB_진입교통량Pcph - vEB_NEB_pcph;
			vEB_우회전제외교통량 = vEB_NEB_pcph;
		}
		else if (vEB_우회전전용차로 && vdNB_접근로활성)
		{
			vEB_산출진입교통량Pcph = vEB_진입교통량Pcph - vEB_NB_pcph;
			vEB_우회전제외교통량 = vEB_NB_pcph;
		}
		else if (vEB_우회전전용차로 && vdNWB_접근로활성)
		{
			vEB_산출진입교통량Pcph = vEB_진입교통량Pcph - vEB_NWB_pcph;
			vEB_우회전제외교통량 = vEB_NWB_pcph;
		}
		else if (vEB_우회전전용차로 && vdWB_접근로활성)
		{
			vEB_산출진입교통량Pcph = vEB_진입교통량Pcph - vEB_WB_pcph;
			vEB_우회전제외교통량 = vEB_WB_pcph;
		}
		else if (vEB_우회전전용차로 && vdSWB_접근로활성)
		{
			vEB_산출진입교통량Pcph = vEB_진입교통량Pcph - vEB_SWB_pcph;
			vEB_우회전제외교통량 = vEB_SWB_pcph;
		}
		else if (vEB_우회전전용차로 && vdSB_접근로활성)
		{
			vEB_산출진입교통량Pcph = vEB_진입교통량Pcph - vEB_SB_pcph;
			vEB_우회전제외교통량 = vEB_SB_pcph;
		}
		else
		{
			vEB_산출진입교통량Pcph = vEB_진입교통량Pcph;
			vEB_우회전제외교통량 = 0;
		}
		vSEB_SB_pcph = (int)Math.Round((decimal)vSEB_SB / vPHF / v중차량환산계수);
		vSEB_SWB_pcph = (int)Math.Round((decimal)vSEB_SWB / vPHF / v중차량환산계수);
		vSEB_WB_pcph = (int)Math.Round((decimal)vSEB_WB / vPHF / v중차량환산계수);
		vSEB_NWB_pcph = (int)Math.Round((decimal)vSEB_NWB / vPHF / v중차량환산계수);
		vSEB_NB_pcph = (int)Math.Round((decimal)vSEB_NB / vPHF / v중차량환산계수);
		vSEB_NEB_pcph = (int)Math.Round((decimal)vSEB_NEB / vPHF / v중차량환산계수);
		vSEB_EB_pcph = (int)Math.Round((decimal)vSEB_EB / vPHF / v중차량환산계수);
		vSEB_SEB_pcph = (int)Math.Round((decimal)vSEB_SEB / vPHF / v중차량환산계수);
		vSEB_진입교통량Pcph = vSEB_SB_pcph + vSEB_SWB_pcph + vSEB_WB_pcph + vSEB_NWB_pcph + vSEB_NB_pcph + vSEB_NEB_pcph + vSEB_EB_pcph + vSEB_SEB_pcph;
		if (vSEB_우회전전용차로 && vdEB_접근로활성)
		{
			vSEB_산출진입교통량Pcph = vSEB_진입교통량Pcph - vSEB_EB_pcph;
			vSEB_우회전제외교통량 = vSEB_EB_pcph;
		}
		else if (vSEB_우회전전용차로 && vdNEB_접근로활성)
		{
			vSEB_산출진입교통량Pcph = vSEB_진입교통량Pcph - vSEB_NEB_pcph;
			vSEB_우회전제외교통량 = vSEB_NEB_pcph;
		}
		else if (vSEB_우회전전용차로 && vdNB_접근로활성)
		{
			vSEB_산출진입교통량Pcph = vSEB_진입교통량Pcph - vSEB_NB_pcph;
			vSEB_우회전제외교통량 = vSEB_NB_pcph;
		}
		else if (vSEB_우회전전용차로 && vdNWB_접근로활성)
		{
			vSEB_산출진입교통량Pcph = vSEB_진입교통량Pcph - vSEB_NWB_pcph;
			vSEB_우회전제외교통량 = vSEB_NWB_pcph;
		}
		else if (vSEB_우회전전용차로 && vdWB_접근로활성)
		{
			vSEB_산출진입교통량Pcph = vSEB_진입교통량Pcph - vSEB_WB_pcph;
			vSEB_우회전제외교통량 = vSEB_WB_pcph;
		}
		else if (vSEB_우회전전용차로 && vdSWB_접근로활성)
		{
			vSEB_산출진입교통량Pcph = vSEB_진입교통량Pcph - vSEB_SWB_pcph;
			vSEB_우회전제외교통량 = vSEB_SWB_pcph;
		}
		else
		{
			vSEB_산출진입교통량Pcph = vSEB_진입교통량Pcph;
			vSEB_우회전제외교통량 = 0;
		}
	}

	public void 상충교통량산정()
	{
		vSB_상충교통량Pcph = 0;
		vSWB_상충교통량Pcph = 0;
		vWB_상충교통량Pcph = 0;
		vNWB_상충교통량Pcph = 0;
		vNB_상충교통량Pcph = 0;
		vNEB_상충교통량Pcph = 0;
		vEB_상충교통량Pcph = 0;
		vSEB_상충교통량Pcph = 0;
		if (vdSB_접근로활성)
		{
			vSB_상충교통량Pcph = vSEB_SEB_pcph + (vEB_EB_pcph + vEB_SEB_pcph) + (vNEB_NEB_pcph + vNEB_EB_pcph + vNEB_SEB_pcph) + (vNB_NB_pcph + vNB_NEB_pcph + vNB_EB_pcph + vNB_SEB_pcph) + (vNWB_NWB_pcph + vNWB_NB_pcph + vNWB_NEB_pcph + vNWB_EB_pcph + vNWB_SEB_pcph) + (vWB_WB_pcph + vWB_NWB_pcph + vWB_NB_pcph + vWB_NEB_pcph + vWB_EB_pcph + vWB_SEB_pcph) + (vSWB_SWB_pcph + vSWB_WB_pcph + vSWB_NWB_pcph + vSWB_NB_pcph + vSWB_NEB_pcph + vSWB_EB_pcph + vSWB_SEB_pcph);
		}
		if (vdSWB_접근로활성)
		{
			vSWB_상충교통량Pcph = vSB_SB_pcph + (vSEB_SEB_pcph + vSEB_SB_pcph) + (vEB_EB_pcph + vEB_SEB_pcph + vEB_SB_pcph) + (vNEB_NEB_pcph + vNEB_EB_pcph + vNEB_SEB_pcph + vNEB_SB_pcph) + (vNB_NB_pcph + vNB_NEB_pcph + vNB_EB_pcph + vNB_SEB_pcph + vNB_SB_pcph) + (vNWB_NWB_pcph + vNWB_NB_pcph + vNWB_NEB_pcph + vNWB_EB_pcph + vNWB_SEB_pcph + vNWB_SB_pcph) + (vWB_WB_pcph + vWB_NWB_pcph + vWB_NB_pcph + vWB_NEB_pcph + vWB_EB_pcph + vWB_SEB_pcph + vWB_SB_pcph);
		}
		if (vdWB_접근로활성)
		{
			vWB_상충교통량Pcph = vSWB_SWB_pcph + (vSB_SB_pcph + vSB_SWB_pcph) + (vSEB_SEB_pcph + vSEB_SB_pcph + vSEB_SWB_pcph) + (vEB_EB_pcph + vEB_SEB_pcph + vEB_SB_pcph + vEB_SWB_pcph) + (vNEB_NEB_pcph + vNEB_EB_pcph + vNEB_SEB_pcph + vNEB_SB_pcph + vNEB_SWB_pcph) + (vNB_NB_pcph + vNB_NEB_pcph + vNB_EB_pcph + vNB_SEB_pcph + vNB_SB_pcph + vNB_SWB_pcph) + (vNWB_NWB_pcph + vNWB_NB_pcph + vNWB_NEB_pcph + vNWB_EB_pcph + vNWB_SEB_pcph + vNWB_SB_pcph + vNWB_SWB_pcph);
		}
		if (vdNWB_접근로활성)
		{
			vNWB_상충교통량Pcph = vWB_WB_pcph + (vSWB_SWB_pcph + vSWB_WB_pcph) + (vSB_SB_pcph + vSB_SWB_pcph + vSB_WB_pcph) + (vSEB_SEB_pcph + vSEB_SB_pcph + vSEB_SWB_pcph + vSEB_WB_pcph) + (vEB_EB_pcph + vEB_SEB_pcph + vEB_SB_pcph + vEB_SWB_pcph + vEB_WB_pcph) + (vNEB_NEB_pcph + vNEB_EB_pcph + vNEB_SEB_pcph + vNEB_SB_pcph + vNEB_SWB_pcph + vNEB_WB_pcph) + (vNB_NB_pcph + vNB_NEB_pcph + vNB_EB_pcph + vNB_SEB_pcph + vNB_SB_pcph + vNB_SWB_pcph + vNB_WB_pcph);
		}
		if (vdNB_접근로활성)
		{
			vNB_상충교통량Pcph = vNWB_NWB_pcph + (vWB_WB_pcph + vWB_NWB_pcph) + (vSWB_SWB_pcph + vSWB_WB_pcph + vSWB_NWB_pcph) + (vSB_SB_pcph + vSB_SWB_pcph + vSB_WB_pcph + vSB_NWB_pcph) + (vSEB_SEB_pcph + vSEB_SB_pcph + vSEB_SWB_pcph + vSEB_WB_pcph + vSEB_NWB_pcph) + (vEB_EB_pcph + vEB_SEB_pcph + vEB_SB_pcph + vEB_SWB_pcph + vEB_WB_pcph + vEB_NWB_pcph) + (vNEB_NEB_pcph + vNEB_EB_pcph + vNEB_SEB_pcph + vNEB_SB_pcph + vNEB_SWB_pcph + vNEB_WB_pcph + vNEB_NWB_pcph);
		}
		if (vdNEB_접근로활성)
		{
			vNEB_상충교통량Pcph = vNB_NB_pcph + (vNWB_NWB_pcph + vNWB_NB_pcph) + (vWB_WB_pcph + vWB_NWB_pcph + vWB_NB_pcph) + (vSWB_SWB_pcph + vSWB_WB_pcph + vSWB_NWB_pcph + vSWB_NB_pcph) + (vSB_SB_pcph + vSB_SWB_pcph + vSB_WB_pcph + vSB_NWB_pcph + vSB_NB_pcph) + (vSEB_SEB_pcph + vSEB_SB_pcph + vSEB_SWB_pcph + vSEB_WB_pcph + vSEB_NWB_pcph + vSEB_NB_pcph) + (vEB_EB_pcph + vEB_SEB_pcph + vEB_SB_pcph + vEB_SWB_pcph + vEB_WB_pcph + vEB_NWB_pcph + vEB_NB_pcph);
		}
		if (vdEB_접근로활성)
		{
			vEB_상충교통량Pcph = vNEB_NEB_pcph + (vNB_NB_pcph + vNB_NEB_pcph) + (vNWB_NWB_pcph + vNWB_NB_pcph + vNWB_NEB_pcph) + (vWB_WB_pcph + vWB_NWB_pcph + vWB_NB_pcph + vWB_NEB_pcph) + (vSWB_SWB_pcph + vSWB_WB_pcph + vSWB_NWB_pcph + vSWB_NB_pcph + vSWB_NEB_pcph) + (vSB_SB_pcph + vSB_SWB_pcph + vSB_WB_pcph + vSB_NWB_pcph + vSB_NB_pcph + vSB_NEB_pcph) + (vSEB_SEB_pcph + vSEB_SB_pcph + vSEB_SWB_pcph + vSEB_WB_pcph + vSEB_NWB_pcph + vSEB_NB_pcph + vSEB_NEB_pcph);
		}
		if (vdSEB_접근로활성)
		{
			vSEB_상충교통량Pcph = vEB_EB_pcph + (vNEB_NEB_pcph + vNEB_EB_pcph) + (vNB_NB_pcph + vNB_NEB_pcph + vNB_EB_pcph) + (vNWB_NWB_pcph + vNWB_NB_pcph + vNWB_NEB_pcph + vNWB_EB_pcph) + (vWB_WB_pcph + vWB_NWB_pcph + vWB_NB_pcph + vWB_NEB_pcph + vWB_EB_pcph) + (vSWB_SWB_pcph + vSWB_WB_pcph + vSWB_NWB_pcph + vSWB_NB_pcph + vSWB_NEB_pcph + vSWB_EB_pcph) + (vSB_SB_pcph + vSB_SWB_pcph + vSB_WB_pcph + vSB_NWB_pcph + vSB_NB_pcph + vSB_NEB_pcph + vSB_EB_pcph);
		}
	}

	public void 횡단보행자영향계수산출()
	{
		vSB_임계간격 = 0f;
		vSWB_임계간격 = 0f;
		vWB_임계간격 = 0f;
		vNWB_임계간격 = 0f;
		vNB_임계간격 = 0f;
		vNEB_임계간격 = 0f;
		vEB_임계간격 = 0f;
		vSEB_임계간격 = 0f;
		if (vdSB_접근로활성)
		{
			vSB_임계간격 = 임계간격산출(v회전차로수, vSB_진입차로수);
		}
		if (vdSWB_접근로활성)
		{
			vSWB_임계간격 = 임계간격산출(v회전차로수, vSWB_진입차로수);
		}
		if (vdWB_접근로활성)
		{
			vWB_임계간격 = 임계간격산출(v회전차로수, vWB_진입차로수);
		}
		if (vdNWB_접근로활성)
		{
			vNWB_임계간격 = 임계간격산출(v회전차로수, vNWB_진입차로수);
		}
		if (vdNB_접근로활성)
		{
			vNB_임계간격 = 임계간격산출(v회전차로수, vNB_진입차로수);
		}
		if (vdNEB_접근로활성)
		{
			vNEB_임계간격 = 임계간격산출(v회전차로수, vNEB_진입차로수);
		}
		if (vdEB_접근로활성)
		{
			vEB_임계간격 = 임계간격산출(v회전차로수, vEB_진입차로수);
		}
		if (vdSEB_접근로활성)
		{
			vSEB_임계간격 = 임계간격산출(v회전차로수, vSEB_진입차로수);
		}
		vSB_추종시간 = 0f;
		vSWB_추종시간 = 0f;
		vWB_추종시간 = 0f;
		vNWB_추종시간 = 0f;
		vNB_추종시간 = 0f;
		vNEB_추종시간 = 0f;
		vEB_추종시간 = 0f;
		vSEB_추종시간 = 0f;
		if (vdSB_접근로활성)
		{
			vSB_추종시간 = 추종시간산출(v회전차로수, vSB_진입차로수);
		}
		if (vdSWB_접근로활성)
		{
			vSWB_추종시간 = 추종시간산출(v회전차로수, vSWB_진입차로수);
		}
		if (vdWB_접근로활성)
		{
			vWB_추종시간 = 추종시간산출(v회전차로수, vWB_진입차로수);
		}
		if (vdNWB_접근로활성)
		{
			vNWB_추종시간 = 추종시간산출(v회전차로수, vNWB_진입차로수);
		}
		if (vdNB_접근로활성)
		{
			vNB_추종시간 = 추종시간산출(v회전차로수, vNB_진입차로수);
		}
		if (vdNEB_접근로활성)
		{
			vNEB_추종시간 = 추종시간산출(v회전차로수, vNEB_진입차로수);
		}
		if (vdEB_접근로활성)
		{
			vEB_추종시간 = 추종시간산출(v회전차로수, vEB_진입차로수);
		}
		if (vdSEB_접근로활성)
		{
			vSEB_추종시간 = 추종시간산출(v회전차로수, vSEB_진입차로수);
		}
		vSB_최소차두간격 = 0f;
		vSWB_최소차두간격 = 0f;
		vWB_최소차두간격 = 0f;
		vNWB_최소차두간격 = 0f;
		vNB_최소차두간격 = 0f;
		vNEB_최소차두간격 = 0f;
		vEB_최소차두간격 = 0f;
		vSEB_최소차두간격 = 0f;
		if (vdSB_접근로활성)
		{
			vSB_최소차두간격 = 최소차두간격산출(v회전차로수, vSB_진입차로수);
		}
		if (vdSWB_접근로활성)
		{
			vSWB_최소차두간격 = 최소차두간격산출(v회전차로수, vSWB_진입차로수);
		}
		if (vdWB_접근로활성)
		{
			vWB_최소차두간격 = 최소차두간격산출(v회전차로수, vWB_진입차로수);
		}
		if (vdNWB_접근로활성)
		{
			vNWB_최소차두간격 = 최소차두간격산출(v회전차로수, vNWB_진입차로수);
		}
		if (vdNB_접근로활성)
		{
			vNB_최소차두간격 = 최소차두간격산출(v회전차로수, vNB_진입차로수);
		}
		if (vdNEB_접근로활성)
		{
			vNEB_최소차두간격 = 최소차두간격산출(v회전차로수, vNEB_진입차로수);
		}
		if (vdEB_접근로활성)
		{
			vEB_최소차두간격 = 최소차두간격산출(v회전차로수, vEB_진입차로수);
		}
		if (vdSEB_접근로활성)
		{
			vSEB_최소차두간격 = 최소차두간격산출(v회전차로수, vSEB_진입차로수);
		}
		vSB_진입차로영향계수 = 0f;
		vSWB_진입차로영향계수 = 0f;
		vWB_진입차로영향계수 = 0f;
		vNWB_진입차로영향계수 = 0f;
		vNB_진입차로영향계수 = 0f;
		vNEB_진입차로영향계수 = 0f;
		vEB_진입차로영향계수 = 0f;
		vSEB_진입차로영향계수 = 0f;
		if (vdSB_접근로활성)
		{
			vSB_진입차로영향계수 = 진입차로영향계수산출(v회전차로수, vSB_진입차로수);
		}
		if (vdSWB_접근로활성)
		{
			vSWB_진입차로영향계수 = 진입차로영향계수산출(v회전차로수, vSWB_진입차로수);
		}
		if (vdWB_접근로활성)
		{
			vWB_진입차로영향계수 = 진입차로영향계수산출(v회전차로수, vWB_진입차로수);
		}
		if (vdNWB_접근로활성)
		{
			vNWB_진입차로영향계수 = 진입차로영향계수산출(v회전차로수, vNWB_진입차로수);
		}
		if (vdNB_접근로활성)
		{
			vNB_진입차로영향계수 = 진입차로영향계수산출(v회전차로수, vNB_진입차로수);
		}
		if (vdNEB_접근로활성)
		{
			vNEB_진입차로영향계수 = 진입차로영향계수산출(v회전차로수, vNEB_진입차로수);
		}
		if (vdEB_접근로활성)
		{
			vEB_진입차로영향계수 = 진입차로영향계수산출(v회전차로수, vEB_진입차로수);
		}
		if (vdSEB_접근로활성)
		{
			vSEB_진입차로영향계수 = 진입차로영향계수산출(v회전차로수, vSEB_진입차로수);
		}
		vSB_횡단보행자영향계수 = 0f;
		vSWB_횡단보행자영향계수 = 0f;
		vWB_횡단보행자영향계수 = 0f;
		vNWB_횡단보행자영향계수 = 0f;
		vNB_횡단보행자영향계수 = 0f;
		vNEB_횡단보행자영향계수 = 0f;
		vEB_횡단보행자영향계수 = 0f;
		vSEB_횡단보행자영향계수 = 0f;
		if (vdSB_접근로활성)
		{
			vSB_횡단보행자영향계수 = 횡단보행자영향계수산출(v회전차로수, vSB_횡단보행량, vSB_상충교통량Pcph);
		}
		if (vdSWB_접근로활성)
		{
			vSWB_횡단보행자영향계수 = 횡단보행자영향계수산출(v회전차로수, vSWB_횡단보행량, vSWB_상충교통량Pcph);
		}
		if (vdWB_접근로활성)
		{
			vWB_횡단보행자영향계수 = 횡단보행자영향계수산출(v회전차로수, vWB_횡단보행량, vWB_상충교통량Pcph);
		}
		if (vdNWB_접근로활성)
		{
			vNWB_횡단보행자영향계수 = 횡단보행자영향계수산출(v회전차로수, vNWB_횡단보행량, vNWB_상충교통량Pcph);
		}
		if (vdNB_접근로활성)
		{
			vNB_횡단보행자영향계수 = 횡단보행자영향계수산출(v회전차로수, vNB_횡단보행량, vNB_상충교통량Pcph);
		}
		if (vdNEB_접근로활성)
		{
			vNEB_횡단보행자영향계수 = 횡단보행자영향계수산출(v회전차로수, vNEB_횡단보행량, vNEB_상충교통량Pcph);
		}
		if (vdEB_접근로활성)
		{
			vEB_횡단보행자영향계수 = 횡단보행자영향계수산출(v회전차로수, vEB_횡단보행량, vEB_상충교통량Pcph);
		}
		if (vdSEB_접근로활성)
		{
			vSEB_횡단보행자영향계수 = 횡단보행자영향계수산출(v회전차로수, vSEB_횡단보행량, vSEB_상충교통량Pcph);
		}
	}

	public void 진입용량산출()
	{
		vSB_진입용량Pcph = (int)Math.Round(3600.0 * (1.0 - (double)((float)vSB_상충교통량Pcph * vSB_최소차두간격) / 3600.0) * (double)(vSB_진입차로영향계수 / vSB_추종시간) * Math.Exp(-1.0 * (double)vSB_상충교통량Pcph / 3600.0 * ((double)vSB_임계간격 - 0.5 * (double)vSB_추종시간 - (double)vSB_최소차두간격)) * (double)vSB_횡단보행자영향계수);
		vSWB_진입용량Pcph = (int)Math.Round(3600.0 * (1.0 - (double)((float)vSWB_상충교통량Pcph * vSWB_최소차두간격) / 3600.0) * (double)(vSWB_진입차로영향계수 / vSWB_추종시간) * Math.Exp(-1.0 * (double)vSWB_상충교통량Pcph / 3600.0 * ((double)vSWB_임계간격 - 0.5 * (double)vSWB_추종시간 - (double)vSWB_최소차두간격)) * (double)vSWB_횡단보행자영향계수);
		vWB_진입용량Pcph = (int)Math.Round(3600.0 * (1.0 - (double)((float)vWB_상충교통량Pcph * vWB_최소차두간격) / 3600.0) * (double)(vWB_진입차로영향계수 / vWB_추종시간) * Math.Exp(-1.0 * (double)vWB_상충교통량Pcph / 3600.0 * ((double)vWB_임계간격 - 0.5 * (double)vWB_추종시간 - (double)vWB_최소차두간격)) * (double)vWB_횡단보행자영향계수);
		vNWB_진입용량Pcph = (int)Math.Round(3600.0 * (1.0 - (double)((float)vNWB_상충교통량Pcph * vNWB_최소차두간격) / 3600.0) * (double)(vNWB_진입차로영향계수 / vNWB_추종시간) * Math.Exp(-1.0 * (double)vNWB_상충교통량Pcph / 3600.0 * ((double)vNWB_임계간격 - 0.5 * (double)vNWB_추종시간 - (double)vNWB_최소차두간격)) * (double)vNWB_횡단보행자영향계수);
		vNB_진입용량Pcph = (int)Math.Round(3600.0 * (1.0 - (double)((float)vNB_상충교통량Pcph * vNB_최소차두간격) / 3600.0) * (double)(vNB_진입차로영향계수 / vNB_추종시간) * Math.Exp(-1.0 * (double)vNB_상충교통량Pcph / 3600.0 * ((double)vNB_임계간격 - 0.5 * (double)vNB_추종시간 - (double)vNB_최소차두간격)) * (double)vNB_횡단보행자영향계수);
		vNEB_진입용량Pcph = (int)Math.Round(3600.0 * (1.0 - (double)((float)vNEB_상충교통량Pcph * vNEB_최소차두간격) / 3600.0) * (double)(vNEB_진입차로영향계수 / vNEB_추종시간) * Math.Exp(-1.0 * (double)vNEB_상충교통량Pcph / 3600.0 * ((double)vNEB_임계간격 - 0.5 * (double)vNEB_추종시간 - (double)vNEB_최소차두간격)) * (double)vNEB_횡단보행자영향계수);
		vEB_진입용량Pcph = (int)Math.Round(3600.0 * (1.0 - (double)((float)vEB_상충교통량Pcph * vEB_최소차두간격) / 3600.0) * (double)(vEB_진입차로영향계수 / vEB_추종시간) * Math.Exp(-1.0 * (double)vEB_상충교통량Pcph / 3600.0 * ((double)vEB_임계간격 - 0.5 * (double)vEB_추종시간 - (double)vEB_최소차두간격)) * (double)vEB_횡단보행자영향계수);
		vSEB_진입용량Pcph = (int)Math.Round(3600.0 * (1.0 - (double)((float)vSEB_상충교통량Pcph * vSEB_최소차두간격) / 3600.0) * (double)(vSEB_진입차로영향계수 / vSEB_추종시간) * Math.Exp(-1.0 * (double)vSEB_상충교통량Pcph / 3600.0 * ((double)vSEB_임계간격 - 0.5 * (double)vSEB_추종시간 - (double)vSEB_최소차두간격)) * (double)vSEB_횡단보행자영향계수);
	}

	public void 교통량대용량비산정()
	{
		vSB_산출진입교통량Vph = 0;
		vSWB_산출진입교통량Vph = 0;
		vWB_산출진입교통량Vph = 0;
		vNWB_산출진입교통량Vph = 0;
		vNB_산출진입교통량Vph = 0;
		vNEB_산출진입교통량Vph = 0;
		vEB_산출진입교통량Vph = 0;
		vSEB_산출진입교통량Vph = 0;
		if (vdSB_접근로활성)
		{
			vSB_산출진입교통량Vph = (int)Math.Round((decimal)vSB_산출진입교통량Pcph * v중차량환산계수);
		}
		if (vdSWB_접근로활성)
		{
			vSWB_산출진입교통량Vph = (int)Math.Round((decimal)vSWB_산출진입교통량Pcph * v중차량환산계수);
		}
		if (vdWB_접근로활성)
		{
			vWB_산출진입교통량Vph = (int)Math.Round((decimal)vWB_산출진입교통량Pcph * v중차량환산계수);
		}
		if (vdNWB_접근로활성)
		{
			vNWB_산출진입교통량Vph = (int)Math.Round((decimal)vNWB_산출진입교통량Pcph * v중차량환산계수);
		}
		if (vdNB_접근로활성)
		{
			vNB_산출진입교통량Vph = (int)Math.Round((decimal)vNB_산출진입교통량Pcph * v중차량환산계수);
		}
		if (vdNEB_접근로활성)
		{
			vNEB_산출진입교통량Vph = (int)Math.Round((decimal)vNEB_산출진입교통량Pcph * v중차량환산계수);
		}
		if (vdEB_접근로활성)
		{
			vEB_산출진입교통량Vph = (int)Math.Round((decimal)vEB_산출진입교통량Pcph * v중차량환산계수);
		}
		if (vdSEB_접근로활성)
		{
			vSEB_산출진입교통량Vph = (int)Math.Round((decimal)vSEB_산출진입교통량Pcph * v중차량환산계수);
		}
		v교차로전체교통량 = vSB_산출진입교통량Vph + vSWB_산출진입교통량Vph + vWB_산출진입교통량Vph + vNWB_산출진입교통량Vph + vNB_산출진입교통량Vph + vNEB_산출진입교통량Vph + vEB_산출진입교통량Vph + vSEB_산출진입교통량Vph;
		vSB_진입용량Vph = 0;
		vSWB_진입용량Vph = 0;
		vWB_진입용량Vph = 0;
		vNWB_진입용량Vph = 0;
		vNB_진입용량Vph = 0;
		vNEB_진입용량Vph = 0;
		vEB_진입용량Vph = 0;
		vSEB_진입용량Vph = 0;
		if (vdSB_접근로활성)
		{
			vSB_진입용량Vph = (int)Math.Round((decimal)vSB_진입용량Pcph * v중차량환산계수);
		}
		if (vdSWB_접근로활성)
		{
			vSWB_진입용량Vph = (int)Math.Round((decimal)vSWB_진입용량Pcph * v중차량환산계수);
		}
		if (vdWB_접근로활성)
		{
			vWB_진입용량Vph = (int)Math.Round((decimal)vWB_진입용량Pcph * v중차량환산계수);
		}
		if (vdNWB_접근로활성)
		{
			vNWB_진입용량Vph = (int)Math.Round((decimal)vNWB_진입용량Pcph * v중차량환산계수);
		}
		if (vdNB_접근로활성)
		{
			vNB_진입용량Vph = (int)Math.Round((decimal)vNB_진입용량Pcph * v중차량환산계수);
		}
		if (vdNEB_접근로활성)
		{
			vNEB_진입용량Vph = (int)Math.Round((decimal)vNEB_진입용량Pcph * v중차량환산계수);
		}
		if (vdEB_접근로활성)
		{
			vEB_진입용량Vph = (int)Math.Round((decimal)vEB_진입용량Pcph * v중차량환산계수);
		}
		if (vdSEB_접근로활성)
		{
			vSEB_진입용량Vph = (int)Math.Round((decimal)vSEB_진입용량Pcph * v중차량환산계수);
		}
		vSB_교통량대용량비 = 0.0;
		vSWB_교통량대용량비 = 0.0;
		vWB_교통량대용량비 = 0.0;
		vNWB_교통량대용량비 = 0.0;
		vNB_교통량대용량비 = 0.0;
		vNEB_교통량대용량비 = 0.0;
		vEB_교통량대용량비 = 0.0;
		vSEB_교통량대용량비 = 0.0;
		if (vdSB_접근로활성)
		{
			vSB_교통량대용량비 = (double)vSB_산출진입교통량Vph / (double)vSB_진입용량Vph;
		}
		if (vdSWB_접근로활성)
		{
			vSWB_교통량대용량비 = (double)vSWB_산출진입교통량Vph / (double)vSWB_진입용량Vph;
		}
		if (vdWB_접근로활성)
		{
			vWB_교통량대용량비 = (double)vWB_산출진입교통량Vph / (double)vWB_진입용량Vph;
		}
		if (vdNWB_접근로활성)
		{
			vNWB_교통량대용량비 = (double)vNWB_산출진입교통량Vph / (double)vNWB_진입용량Vph;
		}
		if (vdNB_접근로활성)
		{
			vNB_교통량대용량비 = (double)vNB_산출진입교통량Vph / (double)vNB_진입용량Vph;
		}
		if (vdNEB_접근로활성)
		{
			vNEB_교통량대용량비 = (double)vNEB_산출진입교통량Vph / (double)vNEB_진입용량Vph;
		}
		if (vdEB_접근로활성)
		{
			vEB_교통량대용량비 = (double)vEB_산출진입교통량Vph / (double)vEB_진입용량Vph;
		}
		if (vdSEB_접근로활성)
		{
			vSEB_교통량대용량비 = (double)vSEB_산출진입교통량Vph / (double)vSEB_진입용량Vph;
		}
		vSB_교통량대용량비 = Math.Round(vSB_교통량대용량비, 2);
		vSWB_교통량대용량비 = Math.Round(vSWB_교통량대용량비, 2);
		vWB_교통량대용량비 = Math.Round(vWB_교통량대용량비, 2);
		vNWB_교통량대용량비 = Math.Round(vNWB_교통량대용량비, 2);
		vNB_교통량대용량비 = Math.Round(vNB_교통량대용량비, 2);
		vNEB_교통량대용량비 = Math.Round(vNEB_교통량대용량비, 2);
		vEB_교통량대용량비 = Math.Round(vEB_교통량대용량비, 2);
		vSEB_교통량대용량비 = Math.Round(vSEB_교통량대용량비, 2);
	}

	public void 평균지체산출()
	{
		vSB_접근로평균지체 = 0.0;
		vSWB_접근로평균지체 = 0.0;
		vWB_접근로평균지체 = 0.0;
		vNWB_접근로평균지체 = 0.0;
		vNB_접근로평균지체 = 0.0;
		vNEB_접근로평균지체 = 0.0;
		vEB_접근로평균지체 = 0.0;
		vSEB_접근로평균지체 = 0.0;
		if (vdSB_접근로활성)
		{
			double num = ((!(vSB_교통량대용량비 > 1.0)) ? vSB_교통량대용량비 : 1.0);
			vSB_접근로평균지체 = 3600.0 / (double)vSB_진입용량Vph + 900.0 * (double)v분석시간 * ((double)vSB_산출진입교통량Vph / (double)vSB_진입용량Vph - 1.0 + Math.Pow(Math.Pow((double)vSB_산출진입교통량Vph / (double)vSB_진입용량Vph - 1.0, 2.0) + 3600.0 / (double)vSB_진입용량Vph * ((double)vSB_산출진입교통량Vph / (double)vSB_진입용량Vph) / (450.0 * (double)v분석시간), 0.5)) + 5.0 * num;
			vSB_접근로평균지체 = Math.Round(vSB_접근로평균지체, 1);
		}
		if (vdSWB_접근로활성)
		{
			double num = ((!(vSWB_교통량대용량비 > 1.0)) ? vSWB_교통량대용량비 : 1.0);
			vSWB_접근로평균지체 = 3600.0 / (double)vSWB_진입용량Vph + 900.0 * (double)v분석시간 * ((double)vSWB_산출진입교통량Vph / (double)vSWB_진입용량Vph - 1.0 + Math.Pow(Math.Pow((double)vSWB_산출진입교통량Vph / (double)vSWB_진입용량Vph - 1.0, 2.0) + 3600.0 / (double)vSWB_진입용량Vph * ((double)vSWB_산출진입교통량Vph / (double)vSWB_진입용량Vph) / (450.0 * (double)v분석시간), 0.5)) + 5.0 * num;
			vSWB_접근로평균지체 = Math.Round(vSWB_접근로평균지체, 1);
		}
		if (vdWB_접근로활성)
		{
			double num = ((!(vWB_교통량대용량비 > 1.0)) ? vWB_교통량대용량비 : 1.0);
			vWB_접근로평균지체 = 3600.0 / (double)vWB_진입용량Vph + 900.0 * (double)v분석시간 * ((double)vWB_산출진입교통량Vph / (double)vWB_진입용량Vph - 1.0 + Math.Pow(Math.Pow((double)vWB_산출진입교통량Vph / (double)vWB_진입용량Vph - 1.0, 2.0) + 3600.0 / (double)vWB_진입용량Vph * ((double)vWB_산출진입교통량Vph / (double)vWB_진입용량Vph) / (450.0 * (double)v분석시간), 0.5)) + 5.0 * num;
			vWB_접근로평균지체 = Math.Round(vWB_접근로평균지체, 1);
		}
		if (vdNWB_접근로활성)
		{
			double num = ((!(vNWB_교통량대용량비 > 1.0)) ? vNWB_교통량대용량비 : 1.0);
			vNWB_접근로평균지체 = 3600.0 / (double)vNWB_진입용량Vph + 900.0 * (double)v분석시간 * ((double)vNWB_산출진입교통량Vph / (double)vNWB_진입용량Vph - 1.0 + Math.Pow(Math.Pow((double)vNWB_산출진입교통량Vph / (double)vNWB_진입용량Vph - 1.0, 2.0) + 3600.0 / (double)vNWB_진입용량Vph * ((double)vNWB_산출진입교통량Vph / (double)vNWB_진입용량Vph) / (450.0 * (double)v분석시간), 0.5)) + 5.0 * num;
			vNWB_접근로평균지체 = Math.Round(vNWB_접근로평균지체, 1);
		}
		if (vdNB_접근로활성)
		{
			double num = ((!(vNB_교통량대용량비 > 1.0)) ? vNB_교통량대용량비 : 1.0);
			vNB_접근로평균지체 = 3600.0 / (double)vNB_진입용량Vph + 900.0 * (double)v분석시간 * ((double)vNB_산출진입교통량Vph / (double)vNB_진입용량Vph - 1.0 + Math.Pow(Math.Pow((double)vNB_산출진입교통량Vph / (double)vNB_진입용량Vph - 1.0, 2.0) + 3600.0 / (double)vNB_진입용량Vph * ((double)vNB_산출진입교통량Vph / (double)vNB_진입용량Vph) / (450.0 * (double)v분석시간), 0.5)) + 5.0 * num;
			vNB_접근로평균지체 = Math.Round(vNB_접근로평균지체, 1);
		}
		if (vdNEB_접근로활성)
		{
			double num = ((!(vNEB_교통량대용량비 > 1.0)) ? vNEB_교통량대용량비 : 1.0);
			vNEB_접근로평균지체 = 3600.0 / (double)vNEB_진입용량Vph + 900.0 * (double)v분석시간 * ((double)vNEB_산출진입교통량Vph / (double)vNEB_진입용량Vph - 1.0 + Math.Pow(Math.Pow((double)vNEB_산출진입교통량Vph / (double)vNEB_진입용량Vph - 1.0, 2.0) + 3600.0 / (double)vNEB_진입용량Vph * ((double)vNEB_산출진입교통량Vph / (double)vNEB_진입용량Vph) / (450.0 * (double)v분석시간), 0.5)) + 5.0 * num;
			vNEB_접근로평균지체 = Math.Round(vNEB_접근로평균지체, 1);
		}
		if (vdEB_접근로활성)
		{
			double num = ((!(vEB_교통량대용량비 > 1.0)) ? vEB_교통량대용량비 : 1.0);
			vEB_접근로평균지체 = 3600.0 / (double)vEB_진입용량Vph + 900.0 * (double)v분석시간 * ((double)vEB_산출진입교통량Vph / (double)vEB_진입용량Vph - 1.0 + Math.Pow(Math.Pow((double)vEB_산출진입교통량Vph / (double)vEB_진입용량Vph - 1.0, 2.0) + 3600.0 / (double)vEB_진입용량Vph * ((double)vEB_산출진입교통량Vph / (double)vEB_진입용량Vph) / (450.0 * (double)v분석시간), 0.5)) + 5.0 * num;
			vEB_접근로평균지체 = Math.Round(vEB_접근로평균지체, 1);
		}
		if (vdSEB_접근로활성)
		{
			double num = ((!(vSEB_교통량대용량비 > 1.0)) ? vSEB_교통량대용량비 : 1.0);
			vSEB_접근로평균지체 = 3600.0 / (double)vSEB_진입용량Vph + 900.0 * (double)v분석시간 * ((double)vSEB_산출진입교통량Vph / (double)vSEB_진입용량Vph - 1.0 + Math.Pow(Math.Pow((double)vSEB_산출진입교통량Vph / (double)vSEB_진입용량Vph - 1.0, 2.0) + 3600.0 / (double)vSEB_진입용량Vph * ((double)vSEB_산출진입교통량Vph / (double)vSEB_진입용량Vph) / (450.0 * (double)v분석시간), 0.5)) + 5.0 * num;
			vSEB_접근로평균지체 = Math.Round(vSEB_접근로평균지체, 1);
		}
		v교차로지체 = ((double)vSB_산출진입교통량Vph * vSB_접근로평균지체 + (double)vSWB_산출진입교통량Vph * vSWB_접근로평균지체 + (double)vWB_산출진입교통량Vph * vWB_접근로평균지체 + (double)vNWB_산출진입교통량Vph * vNWB_접근로평균지체 + (double)vNB_산출진입교통량Vph * vNB_접근로평균지체 + (double)vNEB_산출진입교통량Vph * vNEB_접근로평균지체 + (double)vEB_산출진입교통량Vph * vEB_접근로평균지체 + (double)vSEB_산출진입교통량Vph * vSEB_접근로평균지체) / (double)(vSB_산출진입교통량Vph + vSWB_산출진입교통량Vph + vWB_산출진입교통량Vph + vNWB_산출진입교통량Vph + vNB_산출진입교통량Vph + vNEB_산출진입교통량Vph + vEB_산출진입교통량Vph + vSEB_산출진입교통량Vph);
		v교차로지체 = Math.Round(v교차로지체, 1);
	}

	public void 서비스수준판정()
	{
		vSB_접근로서비스수준 = "";
		vSWB_접근로서비스수준 = "";
		vWB_접근로서비스수준 = "";
		vNWB_접근로서비스수준 = "";
		vNB_접근로서비스수준 = "";
		vNEB_접근로서비스수준 = "";
		vEB_접근로서비스수준 = "";
		vSEB_접근로서비스수준 = "";
		if (vdSB_접근로활성)
		{
			vSB_접근로서비스수준 = 서비스수준산출(vSB_교통량대용량비, vSB_접근로평균지체);
		}
		if (vdSWB_접근로활성)
		{
			vSWB_접근로서비스수준 = 서비스수준산출(vSWB_교통량대용량비, vSWB_접근로평균지체);
		}
		if (vdWB_접근로활성)
		{
			vWB_접근로서비스수준 = 서비스수준산출(vWB_교통량대용량비, vWB_접근로평균지체);
		}
		if (vdNWB_접근로활성)
		{
			vNWB_접근로서비스수준 = 서비스수준산출(vNWB_교통량대용량비, vNWB_접근로평균지체);
		}
		if (vdNB_접근로활성)
		{
			vNB_접근로서비스수준 = 서비스수준산출(vNB_교통량대용량비, vNB_접근로평균지체);
		}
		if (vdNEB_접근로활성)
		{
			vNEB_접근로서비스수준 = 서비스수준산출(vNEB_교통량대용량비, vNEB_접근로평균지체);
		}
		if (vdEB_접근로활성)
		{
			vEB_접근로서비스수준 = 서비스수준산출(vEB_교통량대용량비, vEB_접근로평균지체);
		}
		if (vdSEB_접근로활성)
		{
			vSEB_접근로서비스수준 = 서비스수준산출(vSEB_교통량대용량비, vSEB_접근로평균지체);
		}
		v서비스수준 = 전체서비스수준산출(v교차로지체);
	}

	public decimal 승용차환산계수산출(decimal 회전차로수, decimal 중차량비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 승용차환산계수 from 회전교차로_중차량의승용차환산계수_표11_4 where 차로형구분 = " + 회전차로수 + " and 중차량비율_이상 <= " + 중차량비율 + " and 중차량비율_미만 > " + v중차량구성비;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["승용차환산계수"].ToString());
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

	public float 임계간격산출(decimal 회전차로수, int 진입차로수)
	{
		float result = 0f;
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 임계간격 from 회전교차로_진입용량산출계수_표11_8 where 회전차로수 = " + 회전차로수 + " and 진입차로수 = " + 진입차로수;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = float.Parse(val3["임계간격"].ToString());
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

	public float 추종시간산출(decimal 회전차로수, int 진입차로수)
	{
		float result = 0f;
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 추종시간 from 회전교차로_진입용량산출계수_표11_8 where 회전차로수 = " + 회전차로수 + " and 진입차로수 = " + 진입차로수;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = float.Parse(val3["추종시간"].ToString());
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

	public float 최소차두간격산출(decimal 회전차로수, int 진입차로수)
	{
		float result = 0f;
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 회전차로최소차두간격 from 회전교차로_진입용량산출계수_표11_8 where 회전차로수 = " + 회전차로수 + " and 진입차로수 = " + 진입차로수;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = float.Parse(val3["회전차로최소차두간격"].ToString());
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

	public float 진입차로영향계수산출(decimal 회전차로수, int 진입차로수)
	{
		float result = 0f;
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 진입차로수영향계수 from 회전교차로_진입용량산출계수_표11_8 where 회전차로수 = " + 회전차로수 + " and 진입차로수 = " + 진입차로수;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = float.Parse(val3["진입차로수영향계수"].ToString());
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

	public float 횡단보행자영향계수산출(decimal 회전차로수, int 횡단보행량, int 상충교통량)
	{
		float result = 0f;
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 횡단보행자영향계수 from 회전교차로_횡단보행자영향계수_표11_3 where 차로형구분 = " + 회전차로수 + " and 횡단보행량_이상 <= " + 횡단보행량 + " and 횡단보행량_이하 >=" + 횡단보행량 + " and 상충교통량_이상 <= " + 상충교통량 + " and 상충교통량_이하 >= " + 상충교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = float.Parse(val3["횡단보행자영향계수"].ToString());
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

	public string 서비스수준산출(double 교통량대용량비, double 평균지체)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 서비스수준_LOS from 회전교차로_서비스수준_표11_1 where 교통량대용량비_이상 <= " + 교통량대용량비 + " and 교통량대용량비_이하 >= " + 교통량대용량비 + " and 평균지체_이상 <=" + 평균지체 + " and 평균지체_미만 > " + 평균지체;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = val3["서비스수준_LOS"].ToString();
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

	public string 전체서비스수준산출(double 평균지체)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 서비스수준_LOS from 회전교차로_서비스수준_표11_1_전체 where  평균지체_이상 <=" + 평균지체 + " and 평균지체_미만 > " + 평균지체;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = val3["서비스수준_LOS"].ToString();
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
