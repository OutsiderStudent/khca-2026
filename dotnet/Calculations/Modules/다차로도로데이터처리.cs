using System;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;

namespace KHCM2019.다차로도로;

[Serializable]
public class 다차로도로데이터처리
{
	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v도로명;

	public decimal v분석시간대;

	public object v조사일자;

	public object v분석일자;

	public string v분석자명;

	public string v조사자명;

	public string v비고;

	public string v분석종류;

	public decimal v소구간수;

	public string[] v설계속도 = new string[30];

	public decimal[] v차로폭 = new decimal[30];

	public decimal[] v측방여유폭 = new decimal[30];

	public decimal[] vPHF = new decimal[30];

	public decimal[] v중차량구성비 = new decimal[30];

	public decimal[] v구간길이 = new decimal[30];

	public decimal[] v차로수 = new decimal[30];

	public decimal[] v구간교통량 = new decimal[30];

	public decimal[] v유출입지점수 = new decimal[30];

	public decimal[] v평면굴곡도 = new decimal[30];

	public decimal[] v종단경사도 = new decimal[30];

	public decimal[] v신호주기 = new decimal[30];

	public decimal[] v녹색시간비율 = new decimal[30];

	public decimal[] v현장_구간별승용차평균통행속도 = new decimal[30];

	public decimal[] v현장_구간별중차량평균통행속도 = new decimal[30];

	public decimal[] v구간교통량_vphpl = new decimal[30];

	public decimal[] v최대통행속도 = new decimal[30];

	public decimal[] v차로폭및측방여유폭보정계수 = new decimal[30];

	public decimal[] v평면선형보정계수 = new decimal[30];

	public decimal[] v종단선형보정계수_승용차 = new decimal[30];

	public decimal[] v종단선형보정계수_중차량 = new decimal[30];

	public decimal[] v유출입지점수보정계수 = new decimal[30];

	public decimal[] v신호등밀도 = new decimal[30];

	public decimal[] v신호등의속도보정계수_승용차 = new decimal[30];

	public decimal[] v신호등의속도보정계수_중차량 = new decimal[30];

	public decimal[] v교통량의속도보정계수_승용차 = new decimal[30];

	public decimal[] v교통량의속도보정계수_중차량 = new decimal[30];

	public decimal[] v구간별승용차평균통행속도 = new decimal[30];

	public decimal[] v구간별중차량평균통행속도 = new decimal[30];

	public decimal[] v구간별통행시간 = new decimal[30];

	public decimal[] v구간별평균통행속도 = new decimal[30];

	public string[] v구간별서비스수준 = new string[30];

	public decimal v총구간길이;

	public decimal v총구간통행시간;

	public decimal v전체구간평균통행속도;

	public string v전체구간서비스수준;

	public void 구간교통량및최대통행속도산출()
	{
		if (!(v소구간수 > 0m))
		{
			return;
		}
		for (int i = 0; (decimal)i < v소구간수; i++)
		{
			v구간교통량_vphpl[i] = v구간교통량[i] / v차로수[i];
			v구간교통량_vphpl[i] = Math.Round(v구간교통량_vphpl[i], 0);
			if (v설계속도[i] == "80 kph")
			{
				v최대통행속도[i] = 87m;
			}
			else
			{
				v최대통행속도[i] = 70m;
			}
		}
	}

	public void 속도보정계수산출()
	{
		if (v소구간수 > 0m)
		{
			for (int i = 0; (decimal)i < v소구간수; i++)
			{
				v차로폭및측방여유폭보정계수[i] = 차로폭및측방여유폭속도보정계수(v차로폭[i], v측방여유폭[i]);
				v평면선형보정계수[i] = 평면선형보정계수(v최대통행속도[i], v평면굴곡도[i]);
				v종단선형보정계수_승용차[i] = 종단선형보정계수_승용차(v최대통행속도[i], v종단경사도[i]);
				v종단선형보정계수_중차량[i] = 종단선형보정계수_중차량(v종단경사도[i]);
				v유출입지점수보정계수[i] = 유출입지점보정계수(v유출입지점수[i]);
				v신호등밀도[i] = 1m / v구간길이[i];
				v신호등밀도[i] = Math.Round(v신호등밀도[i], 2);
				v신호등의속도보정계수_승용차[i] = 신호등속도보정계수_승용차(v신호등밀도[i], v녹색시간비율[i]);
				v신호등의속도보정계수_중차량[i] = 신호등속도보정계수_중차량(v신호등밀도[i], v녹색시간비율[i]);
			}
		}
	}

	public void 교통량속도보정계수산출()
	{
		if (!(v소구간수 > 0m))
		{
			return;
		}
		for (int i = 0; (decimal)i < v소구간수; i++)
		{
			if (v구간교통량_vphpl[i] <= 500m)
			{
				v신호등의속도보정계수_승용차[i] = default(decimal);
				v신호등의속도보정계수_중차량[i] = default(decimal);
				continue;
			}
			if (v구간교통량_vphpl[i] > 1800m)
			{
				v신호등의속도보정계수_승용차[i] = 교통량보정계수_승용차(v신호등밀도[i], 1800m);
				v신호등의속도보정계수_중차량[i] = 교통량보정계수_중차량(v신호등밀도[i], 1800m);
				continue;
			}
			decimal num = Math.Truncate(v구간교통량_vphpl[i] / 100m) * 100m;
			decimal num2 = Math.Ceiling(v구간교통량_vphpl[i] / 100m) * 100m;
			decimal num3 = 교통량보정계수_승용차(v신호등밀도[i], Math.Truncate(v구간교통량_vphpl[i] / 100m) * 100m);
			decimal num4 = 교통량보정계수_승용차(v신호등밀도[i], Math.Ceiling(v구간교통량_vphpl[i] / 100m) * 100m);
			decimal num5 = v구간교통량_vphpl[i];
			v교통량의속도보정계수_승용차[i] = ((num == num2) ? num3 : (num3 + (num5 - num) / (num2 - num) * (num4 - num3)));
			v교통량의속도보정계수_승용차[i] = Math.Round(v교통량의속도보정계수_승용차[i], 2);
			num = Math.Truncate(v구간교통량_vphpl[i] / 100m) * 100m;
			num2 = Math.Ceiling(v구간교통량_vphpl[i] / 100m) * 100m;
			num3 = 교통량보정계수_중차량(v신호등밀도[i], Math.Truncate(v구간교통량_vphpl[i] / 100m) * 100m);
			num4 = 교통량보정계수_중차량(v신호등밀도[i], Math.Ceiling(v구간교통량_vphpl[i] / 100m) * 100m);
			num5 = v구간교통량_vphpl[i];
			v교통량의속도보정계수_중차량[i] = ((num == num2) ? num3 : (num3 + (num5 - num) / (num2 - num) * (num4 - num3)));
			v교통량의속도보정계수_중차량[i] = Math.Round(v교통량의속도보정계수_중차량[i], 2);
		}
	}

	public void 구간별평균통행속도산출()
	{
		if (!(v소구간수 > 0m))
		{
			return;
		}
		for (int i = 0; (decimal)i < v소구간수; i++)
		{
			if (v분석종류 == "다차로도로 속도추정법")
			{
				if (v구간교통량_vphpl[i] >= 500m)
				{
					v구간별승용차평균통행속도[i] = v최대통행속도[i] - v차로폭및측방여유폭보정계수[i] - v평면선형보정계수[i] - v종단선형보정계수_승용차[i] - v유출입지점수보정계수[i] - v신호등의속도보정계수_승용차[i] - v교통량의속도보정계수_승용차[i];
					v구간별중차량평균통행속도[i] = v최대통행속도[i] - v차로폭및측방여유폭보정계수[i] - v평면선형보정계수[i] - v종단선형보정계수_중차량[i] - v유출입지점수보정계수[i] - v신호등의속도보정계수_중차량[i] - v교통량의속도보정계수_중차량[i];
				}
				else
				{
					v구간별승용차평균통행속도[i] = v최대통행속도[i] - v차로폭및측방여유폭보정계수[i] - v평면선형보정계수[i] - v종단선형보정계수_승용차[i] - v유출입지점수보정계수[i] - v신호등의속도보정계수_승용차[i];
					v구간별중차량평균통행속도[i] = v최대통행속도[i] - v차로폭및측방여유폭보정계수[i] - v평면선형보정계수[i] - v종단선형보정계수_중차량[i] - v유출입지점수보정계수[i] - v신호등의속도보정계수_중차량[i];
				}
				v구간별평균통행속도[i] = (1m - v중차량구성비[i] / 100m) * v구간별승용차평균통행속도[i] + v중차량구성비[i] / 100m * v구간별중차량평균통행속도[i];
				v구간별평균통행속도[i] = Math.Round(v구간별평균통행속도[i], 2);
			}
			else
			{
				v구간별승용차평균통행속도[i] = v현장_구간별승용차평균통행속도[i];
				v구간별중차량평균통행속도[i] = v현장_구간별중차량평균통행속도[i];
				v구간별평균통행속도[i] = (1m - v중차량구성비[i] / 100m) * v구간별승용차평균통행속도[i] + v중차량구성비[i] / 100m * v구간별중차량평균통행속도[i];
				v구간별평균통행속도[i] = Math.Round(v구간별평균통행속도[i], 2);
			}
		}
	}

	public void 구간별서비스수준산출()
	{
		if (!(v소구간수 > 0m))
		{
			return;
		}
		for (int i = 0; (decimal)i < v소구간수; i++)
		{
			if ((v최대통행속도[i] == 87m && v구간별평균통행속도[i] < 58m) || (v최대통행속도[i] == 70m && v구간별평균통행속도[i] < 46m))
			{
				v구간별서비스수준[i] = "F";
			}
			else
			{
				v구간별서비스수준[i] = 구간별서비스수준(v최대통행속도[i], v구간별평균통행속도[i]);
			}
		}
	}

	public void 전체구간통행속도및서비스수준산출()
	{
		v총구간길이 = default(decimal);
		v총구간통행시간 = default(decimal);
		bool flag = true;
		if (v소구간수 > 0m)
		{
			for (int i = 0; (decimal)i < v소구간수; i++)
			{
				v구간별통행시간[i] = v구간길이[i] / v구간별평균통행속도[i];
				v총구간통행시간 += v구간별통행시간[i];
				v총구간통행시간 = Math.Round(v총구간통행시간, 2);
				v총구간길이 += v구간길이[i];
				if (i != 0 && v소구간수 != 1m && flag && v설계속도[i - 1] != v설계속도[i])
				{
					flag = false;
				}
			}
		}
		v전체구간평균통행속도 = v총구간길이 / v총구간통행시간;
		v전체구간평균통행속도 = Math.Round(v전체구간평균통행속도, 2);
		if (flag)
		{
			if (v전체구간평균통행속도 < 46m && v최대통행속도[0] == 70m)
			{
				v전체구간서비스수준 = "F";
			}
			else if (v전체구간평균통행속도 < 58m && v최대통행속도[0] == 87m)
			{
				v전체구간서비스수준 = "F";
			}
			else
			{
				v전체구간서비스수준 = 구간별서비스수준(v최대통행속도[0], v전체구간평균통행속도);
			}
		}
		else
		{
			v전체구간서비스수준 = "산출불가(설계속도미일치)";
		}
	}

	public decimal 차로폭및측방여유폭속도보정계수(decimal 차로폭, decimal 측방여유폭)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 속도보정계수 from 다차로도로_차로폭및측방여유폭속도보정계수_표6_2 where 차로폭 = '" + 차로폭 + "' and 측방여유폭 = '" + 측방여유폭 + "'";
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["속도보정계수"].ToString());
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

	public decimal 평면선형보정계수(decimal 최대통행속도, decimal 평면굴곡도)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 속도보정계수 from 다차로도로_평면선형속도보정계수_표6_3 where 최대통행속도 = " + 최대통행속도 + " and 평면선형굴곡도_초과 < " + 평면굴곡도 + " and 평면선형굴곡도_이하 >= " + 평면굴곡도;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["속도보정계수"].ToString());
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

	public decimal 종단선형보정계수_승용차(decimal 최대통행속도, decimal 종단경사도)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 속도보정계수 from 다차로도로_종단선형속도보정계수_표6_4 where 차종구분 = '승용차' and 최대통행속도 = " + 최대통행속도 + " and 종단선형경사도_초과 < " + 종단경사도 + " and 종단선형경사도_이하 >= " + 종단경사도;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["속도보정계수"].ToString());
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

	public decimal 종단선형보정계수_중차량(decimal 종단경사도)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 속도보정계수 from 다차로도로_종단선형속도보정계수_표6_4 where 차종구분 = '중차량' and 종단선형경사도_초과 < " + 종단경사도 + " and 종단선형경사도_이하 >= " + 종단경사도;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["속도보정계수"].ToString());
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

	public decimal 유출입지점보정계수(decimal 유출입지점수)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((!(유출입지점수 == 0m)) ? ("select 통행속도감소보정계수 from 다차로도로_유출입지점수속도보정계수_표6_5 where 유출입지점수_초과 < " + 유출입지점수 + " and 유출입지점수_이하 >= " + 유출입지점수) : ("select 통행속도감소보정계수 from 다차로도로_유출입지점수속도보정계수_표6_5 where 유출입지점수_초과 <= " + 유출입지점수 + " and 유출입지점수_이하 >= " + 유출입지점수));
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["통행속도감소보정계수"].ToString());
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

	public decimal 신호등속도보정계수_승용차(decimal 신호등밀도, decimal 평균녹색시간)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 속도보정계수 from 다차로도로_신호등의속도보정계수_표6_6 where 차종구분 = '승용차' and 신호등밀도_초과 < " + 신호등밀도 + " and 신호등밀도_이하 >= " + 신호등밀도 + " and 주방향직진신호의평균녹색시간대주기_이상 <= " + 평균녹색시간 + " and 주방향직진신호의평균녹색시간대주기_미만 > " + 평균녹색시간;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["속도보정계수"].ToString());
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

	public decimal 신호등속도보정계수_중차량(decimal 신호등밀도, decimal 평균녹색시간)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 속도보정계수 from 다차로도로_신호등의속도보정계수_표6_6 where 차종구분 = '중차량' and 신호등밀도_초과 < " + 신호등밀도 + " and 신호등밀도_이하 >= " + 신호등밀도 + " and 주방향직진신호의평균녹색시간대주기_이상 <= " + 평균녹색시간 + " and 주방향직진신호의평균녹색시간대주기_미만 > " + 평균녹색시간;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["속도보정계수"].ToString());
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

	public decimal 교통량보정계수_승용차(decimal 신호등밀도, decimal 교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 다차로도로_교통량에따른속도보정계수_표6_7 where 차종구분 = '승용차' and 신호등밀도_초과 < " + 신호등밀도 + " and 신호등밀도_이하 >= " + 신호등밀도 + " and 교통량 = " + 교통량;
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

	public decimal 교통량보정계수_중차량(decimal 신호등밀도, decimal 교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 다차로도로_교통량에따른속도보정계수_표6_7 where 차종구분 = '중차량' and 신호등밀도_초과 < " + 신호등밀도 + " and 신호등밀도_이하 >= " + 신호등밀도 + " and 교통량 = " + 교통량;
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

	public string 구간별서비스수준(decimal 최대통행속도, decimal 자유속도)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 다차로도로_유형2서비스수준_표6_9 where 최대통행속도 = " + 최대통행속도 + " and 자유속도_이상 <= " + 자유속도 + " and 자유속도_미만 > " + 자유속도;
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
