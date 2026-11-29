using System;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;

namespace KHCM2019.고속도로엇갈림구간;

[Serializable]
public class 고속도로엇갈림구간데이터처리
{
	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v엇갈림구간형태;

	public decimal v분석시간대;

	public object v조사일자;

	public object v분석일자;

	public string v분석자명;

	public string v조사자명;

	public string v비고;

	public string v지형선택;

	public decimal v경사길이;

	public decimal v종단경사;

	public decimal v유입교통량vph;

	public decimal v유출교통량vph;

	public decimal v유입유출교통량vph;

	public decimal v중차량구성비;

	public decimal v소형비율;

	public decimal v중형비율;

	public decimal v대형비율;

	public decimal vPHF;

	public decimal v엇갈림구간길이;

	public decimal v본선교통량vph;

	public string v일방향본선차로수;

	public string v설계속도;

	public decimal v공간평균속도;

	public decimal v소형중차량승용차환산계수;

	public decimal v중형중차량승용차환산계수;

	public decimal v대형중차량승용차환산계수;

	public decimal v중대형중차량승용차환산계수;

	public decimal v중차량승용차환산계수;

	public decimal v중차량보정계수;

	public decimal v첨두시간환산교통량Pcph_유입;

	public decimal v첨두시간환산교통량Pcph_유출;

	public decimal v첨두시간환산교통량Pcph_유입유출;

	public decimal v총비엇갈림교통량Pcph;

	public decimal v총엇갈림교통량Pcph;

	public decimal v엇갈림구간총차로수;

	public decimal v엇갈림구간총교통량Pcph;

	public decimal v엇갈림교통량비;

	public decimal v차로당엇갈림교통량Pcph = default(decimal);

	public string v변수한계점검;

	public decimal v비엇갈림교통류엇갈림강도계수;

	public decimal v엇갈림교통류엇갈림강도계수;

	public decimal v비엇갈림교통류평균속도;

	public decimal v엇갈림교통류평균속도;

	public decimal v엇갈림구간평균속도;

	public decimal v엇갈림구간평균밀도;

	public string v서비스수준;

	public decimal v첨두시간환산교통량Pcph_본선;

	public void 중차량보정계수산출()
	{
		switch (v지형선택)
		{
		case "평지":
			v소형중차량승용차환산계수 = 중차량승용차환산계수산출(v지형선택, "소형");
			v중형중차량승용차환산계수 = 중차량승용차환산계수산출(v지형선택, "중형");
			v대형중차량승용차환산계수 = 중차량승용차환산계수산출(v지형선택, "대형");
			v중대형중차량승용차환산계수 = default(decimal);
			v중차량승용차환산계수 = default(decimal);
			v중차량보정계수 = Math.Round(1m / (1m + v소형비율 / 100m * (v소형중차량승용차환산계수 - 1m) + v중형비율 / 100m * (v중형중차량승용차환산계수 - 1m) + v대형비율 / 100m * (v대형중차량승용차환산계수 - 1m)), 2);
			break;
		case "구릉지":
			v소형중차량승용차환산계수 = 중차량승용차환산계수산출(v지형선택, "소형");
			v중형중차량승용차환산계수 = default(decimal);
			v대형중차량승용차환산계수 = default(decimal);
			v중대형중차량승용차환산계수 = 중차량승용차환산계수산출(v지형선택, "중형");
			v중차량승용차환산계수 = default(decimal);
			v중차량보정계수 = Math.Round(1m / (1m + v소형비율 / 100m * (v소형중차량승용차환산계수 - 1m) + v중형비율 / 100m * (v중대형중차량승용차환산계수 - 1m) + v대형비율 / 100m * (v중대형중차량승용차환산계수 - 1m)), 2);
			break;
		case "산지":
			v소형중차량승용차환산계수 = 중차량승용차환산계수산출(v지형선택, "소형");
			v중형중차량승용차환산계수 = default(decimal);
			v대형중차량승용차환산계수 = default(decimal);
			v중대형중차량승용차환산계수 = 중차량승용차환산계수산출(v지형선택, "중형");
			v중차량승용차환산계수 = default(decimal);
			v중차량보정계수 = Math.Round(1m / (1m + v소형비율 / 100m * (v소형중차량승용차환산계수 - 1m) + v중형비율 / 100m * (v중대형중차량승용차환산계수 - 1m) + v대형비율 / 100m * (v중대형중차량승용차환산계수 - 1m)), 2);
			break;
		case "특정경사":
		{
			decimal 중차량비율 = v소형비율 + v중형비율 + v대형비율;
			v소형중차량승용차환산계수 = default(decimal);
			v중형중차량승용차환산계수 = default(decimal);
			v대형중차량승용차환산계수 = default(decimal);
			v중대형중차량승용차환산계수 = default(decimal);
			v중차량승용차환산계수 = 중차량승용차환산계수산출_특정경사(중차량비율, v경사길이, v종단경사);
			v중차량보정계수 = Math.Round(1m / (1m + v소형비율 / 100m * (v중차량승용차환산계수 - 1m) + v중형비율 / 100m * (v중차량승용차환산계수 - 1m) + v대형비율 / 100m * (v중차량승용차환산계수 - 1m)), 2);
			break;
		}
		case "복합경사":
		{
			decimal 중차량비율 = v소형비율 + v중형비율 + v대형비율;
			v소형중차량승용차환산계수 = default(decimal);
			v중형중차량승용차환산계수 = default(decimal);
			v대형중차량승용차환산계수 = default(decimal);
			v중대형중차량승용차환산계수 = default(decimal);
			v중차량승용차환산계수 = 중차량승용차환산계수산출_특정경사(중차량비율, v경사길이, v종단경사);
			v중차량보정계수 = Math.Round(1m / (1m + v소형비율 / 100m * (v중차량승용차환산계수 - 1m) + v중형비율 / 100m * (v중차량승용차환산계수 - 1m) + v대형비율 / 100m * (v중차량승용차환산계수 - 1m)), 2);
			break;
		}
		}
	}

	public void 첨두시간환산교통량산출()
	{
		if (v엇갈림구간형태 == "본선-연결로")
		{
			v첨두시간환산교통량Pcph_본선 = Math.Round((v본선교통량vph - v유출교통량vph) / (vPHF * v중차량보정계수));
			v첨두시간환산교통량Pcph_유입 = Math.Round(v유입교통량vph / (vPHF * v중차량보정계수));
			v첨두시간환산교통량Pcph_유출 = Math.Round(v유출교통량vph / (vPHF * v중차량보정계수));
			v첨두시간환산교통량Pcph_유입유출 = Math.Round(v유입유출교통량vph / (vPHF * v중차량보정계수));
		}
		else if (v엇갈림구간형태 == "연결로-연결로")
		{
			v첨두시간환산교통량Pcph_유입 = Math.Round(v유입교통량vph / (vPHF * v중차량보정계수));
			v첨두시간환산교통량Pcph_유출 = Math.Round(v유출교통량vph / (vPHF * v중차량보정계수));
			v첨두시간환산교통량Pcph_유입유출 = Math.Round(v유입유출교통량vph / (vPHF * v중차량보정계수));
		}
	}

	public void 분석변수한계점검()
	{
		if (v엇갈림구간형태 == "본선-연결로")
		{
			if (v일방향본선차로수 == "2차로")
			{
				v엇갈림구간총차로수 = 3m;
			}
			else if (v일방향본선차로수 == "3차로")
			{
				v엇갈림구간총차로수 = 4m;
			}
			else if (v일방향본선차로수 == "4차로")
			{
				v엇갈림구간총차로수 = 5m;
			}
			v엇갈림구간총교통량Pcph = v첨두시간환산교통량Pcph_본선 + v첨두시간환산교통량Pcph_유입 + v첨두시간환산교통량Pcph_유출 + v첨두시간환산교통량Pcph_유입유출;
			v총엇갈림교통량Pcph = v첨두시간환산교통량Pcph_유입 + v첨두시간환산교통량Pcph_유출;
			v총비엇갈림교통량Pcph = v엇갈림구간총교통량Pcph - v총엇갈림교통량Pcph;
			v엇갈림교통량비 = Math.Round(v총엇갈림교통량Pcph / v엇갈림구간총교통량Pcph, 2);
			if (((v엇갈림구간총차로수 == 3m && v엇갈림교통량비 <= 0.5m) || (v엇갈림구간총차로수 == 4m && v엇갈림교통량비 <= 0.45m) || (v엇갈림구간총차로수 == 5m && v엇갈림교통량비 <= 0.4m)) && v엇갈림구간총교통량Pcph / v엇갈림구간총차로수 <= 2000m && v총엇갈림교통량Pcph <= 2800m)
			{
				v변수한계점검 = "통과";
			}
			else
			{
				v변수한계점검 = "불가";
			}
		}
		else if (v엇갈림구간형태 == "연결로-연결로")
		{
			v엇갈림구간총교통량Pcph = v첨두시간환산교통량Pcph_유입 + v첨두시간환산교통량Pcph_유출 + v첨두시간환산교통량Pcph_유입유출;
			v총엇갈림교통량Pcph = v첨두시간환산교통량Pcph_유입 + v첨두시간환산교통량Pcph_유출;
			v총비엇갈림교통량Pcph = v엇갈림구간총교통량Pcph - v총엇갈림교통량Pcph;
			if (v총엇갈림교통량Pcph <= 3000m)
			{
				v변수한계점검 = "통과";
			}
			else
			{
				v변수한계점검 = "불가";
			}
		}
	}

	public void 엇갈림구간속도산출()
	{
		v비엇갈림교통류엇갈림강도계수 = 0.00000054m * (decimal)Math.Pow((double)(1m + v엇갈림교통량비), 0.68) * (decimal)Math.Pow((double)v엇갈림구간총교통량Pcph / (double)v엇갈림구간총차로수, 2.0) / (decimal)Math.Pow((double)v엇갈림구간길이, 0.17);
		v엇갈림교통류엇갈림강도계수 = 0.059m * (decimal)Math.Pow((double)(1m + v엇갈림교통량비), 2.2) * (decimal)Math.Pow((double)v엇갈림구간총교통량Pcph / (double)v엇갈림구간총차로수, 0.97) / (decimal)Math.Pow((double)v엇갈림구간길이, 0.8);
		v비엇갈림교통류엇갈림강도계수 = Math.Round(v비엇갈림교통류엇갈림강도계수, 2);
		v엇갈림교통류엇갈림강도계수 = Math.Round(v엇갈림교통류엇갈림강도계수, 2);
		if (v설계속도 == "80 kph")
		{
			v비엇갈림교통류평균속도 = 30m + 60m / (1m + v비엇갈림교통류엇갈림강도계수);
		}
		else if (v설계속도 == "100 kph")
		{
			v비엇갈림교통류평균속도 = 30m + 80m / (1m + v비엇갈림교통류엇갈림강도계수);
		}
		else if (v설계속도 == "120 kph")
		{
			v비엇갈림교통류평균속도 = 30m + 100m / (1m + v비엇갈림교통류엇갈림강도계수);
		}
		v비엇갈림교통류평균속도 = Math.Round(v비엇갈림교통류평균속도, 2);
		if (v설계속도 == "80 kph")
		{
			v엇갈림교통류평균속도 = 30m + 60m / (1m + v엇갈림교통류엇갈림강도계수);
		}
		else if (v설계속도 == "100 kph")
		{
			v엇갈림교통류평균속도 = 30m + 80m / (1m + v엇갈림교통류엇갈림강도계수);
		}
		else if (v설계속도 == "120 kph")
		{
			v엇갈림교통류평균속도 = 30m + 100m / (1m + v엇갈림교통류엇갈림강도계수);
		}
		v엇갈림교통류평균속도 = Math.Round(v엇갈림교통류평균속도, 2);
	}

	public void 평균속도산출()
	{
		v엇갈림구간평균속도 = v엇갈림구간총교통량Pcph / (v총엇갈림교통량Pcph / v엇갈림교통류평균속도 + v총비엇갈림교통량Pcph / v비엇갈림교통류평균속도);
		v엇갈림구간평균속도 = Math.Round(v엇갈림구간평균속도, 2);
	}

	public void 밀도산출()
	{
		if (v엇갈림구간형태 == "본선-연결로")
		{
			v엇갈림구간평균밀도 = v엇갈림구간총교통량Pcph / v엇갈림구간총차로수 / v엇갈림구간평균속도;
		}
		else if (v엇갈림구간형태 == "연결로-연결로")
		{
			v엇갈림구간평균밀도 = v총엇갈림교통량Pcph / (v공간평균속도 * 2m);
		}
		v엇갈림구간평균밀도 = Math.Round(v엇갈림구간평균밀도, 2);
	}

	public void 서비스수준산출()
	{
		if (v엇갈림구간형태 == "본선-연결로")
		{
			if (v변수한계점검 == "불가")
			{
				v서비스수준 = "F(분석불가)";
			}
			else
			{
				v서비스수준 = 서비스수준(v엇갈림구간평균밀도);
			}
		}
		else if (v엇갈림구간형태 == "연결로-연결로")
		{
			if (v변수한계점검 == "불가")
			{
				v서비스수준 = "F(분석불가)";
			}
			else
			{
				v서비스수준 = 서비스수준(v엇갈림구간평균밀도);
			}
		}
	}

	public decimal 중차량승용차환산계수산출(string 지형, string 중차량종류)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 승용차환산계수 from 고속도로기본구간_중차량의승용차환산계수_표2_3 where 지형구분 = '" + 지형 + "' and 차종구분 = '" + 중차량종류 + "'";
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

	public decimal 중차량승용차환산계수산출_특정경사(decimal 중차량비율, decimal 경사길이, decimal 종단경사)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 승용차환산계수 from 고속도로기본구간_특정경사구간의승용차환산계수_표2_4 where 경사_이상 <= " + 종단경사 + " and 경사_미만 > " + 종단경사 + " and 경사길이_이상 <= " + 경사길이 + " and 경사길이_미만 > " + 경사길이 + " and 중차량구성비율_이상 <= " + 중차량비율 + " and 중차량구성비율_미만 > " + 중차량비율;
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

	public string 서비스수준(decimal 밀도)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = ((!(v엇갈림구간형태 != "본선-연결로")) ? ("select 서비스수준 from 고속도로엇갈림구간_서비스수준_표3_1 where 밀도_연결로엇갈림구간_초과 < " + 밀도 + " and 밀도_연결로엇갈림구간_이하 >= " + 밀도) : ("select 서비스수준 from 고속도로엇갈림구간_서비스수준_표3_1 where 밀도_측도엇갈림구간_초과 > " + 밀도 + " and 밀도_측도엇갈림구간_이하 <= " + 밀도));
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
