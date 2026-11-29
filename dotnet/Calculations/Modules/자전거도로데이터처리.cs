using System;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;

namespace KHCM2019.자전거도로;

[Serializable]
public class 자전거도로데이터처리
{
	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v도로명;

	public string v조사자명;

	public object v조사일자;

	public string v분석자명;

	public object v분석일자;

	public decimal v분석시간대;

	public string v비고;

	public string v자전거도로분석형태;

	public decimal vPHF;

	public string v일방통행_자전거도로폭;

	public decimal v일방통행_일방향첨두자전거교통량;

	public decimal v일방통행_자전거평균속도;

	public decimal v일방통행_자전거속도표준편차;

	public string v양방통행_자전거도로폭;

	public decimal v양방통행_양방향첨두자전거교통량;

	public decimal v양방통행_자전거평균속도;

	public decimal v양방통행_자전거속도표준편차;

	public decimal v양방통행_자전거교통류방향별분포비_상향;

	public decimal v양방통행_자전거교통류방향별분포비_하향;

	public string v보행자_자전거_분석유형;

	public string v보행자_자전거도로폭;

	public decimal v보행자_자전거첨두교통량;

	public decimal v보행자_자전거_교통류방향별분포비_상향;

	public decimal v보행자_자전거_교통류방향별분포비_하향;

	public decimal v보행자_자전거_평균속도;

	public decimal v보행자_자전거_속도표준편차;

	public decimal v보행자_보행자첨두보행량;

	public decimal v보행자_보행자_교통류방향별분포비_상향;

	public decimal v보행자_보행자_교통류방향별분포비_하향;

	public decimal v보행자_평균보행속도;

	public string v기본구간_자전거도로폭;

	public decimal v기본구간_첨두자전거교통량;

	public decimal v기본구간_자전거평균속도;

	public decimal v기본구간_자전거속도표준편차;

	public string v신호교차로_자전거도로폭;

	public decimal v신호교차로_첨두자전거교통량;

	public decimal v신호교차로_신호교차로유효녹색시간;

	public decimal v신호교차로_신호교차로주기;

	public decimal v도시가로상_신호교차로수;

	public string[] v도시가로상_신호교차로_자전거도로폭 = new string[30];

	public decimal[] v도시가로상_신호교차로_첨두자전거교통량 = new decimal[30];

	public decimal[] v도시가로상_신호교차로_유효녹색시간 = new decimal[30];

	public decimal[] v도시가로상_신호교차로_주기 = new decimal[30];

	public decimal[] v도시가로상_링크길이 = new decimal[31];

	public decimal[] v도시가로상_자전거순행속도 = new decimal[31];

	public decimal v일방통행_일방향첨두15분자전거교통류율;

	public decimal v일방통행_자전거상충횟수;

	public decimal v양방통행_양방향첨두15분자전거교통류율;

	public decimal v양방통행_하향자전거상충횟수;

	public decimal v양방통행_상향자전거상충횟수;

	public string v양방통행_상향서비스수준;

	public string v양방통행_하향서비스수준;

	public decimal v보행자_양방향첨두15분자전거교통류율;

	public decimal v보행자_양방향첨두15분보행자교통류율;

	public decimal v보행자_하향상충횟수;

	public decimal v보행자_상향상충횟수;

	public string v보행자_상향서비스수준;

	public string v보행자_하향서비스수준;

	public decimal v기본구간_첨두15분자전거교통류율;

	public decimal v기본구간_자전거상충횟수;

	public decimal v신호교차로_첨두15분자전거교통류율;

	public decimal v신호교차로_자전거유효녹색시간비;

	public decimal v신호교차로_자전거도로폭보정계수;

	public decimal v신호교차로_자전거도로용량;

	public decimal v신호교차로_교차로정지지체;

	public decimal[] v도시가로상_첨두15분자전거교통류율 = new decimal[30];

	public decimal[] v도시가로상_자전거유효녹색시간비 = new decimal[30];

	public decimal[] v도시가로상_자전거도로폭보정계수 = new decimal[30];

	public decimal[] v도시가로상_자전거도로용량 = new decimal[30];

	public decimal[] v도시가로상_교차로정지지체 = new decimal[30];

	public decimal[] v도시가로상_링크_순행시간 = new decimal[31];

	public decimal v도시가로상_평균통행속도;

	public decimal v도시가로상_링크길이합계 = default(decimal);

	public decimal v도시가로상_순행시간합계 = default(decimal);

	public decimal v도시가로상_정지지체합계 = default(decimal);

	public decimal v도시가로상_지체시간합계 = default(decimal);

	public string v서비스수준;

	public void 일방통행분석결과산출()
	{
		v일방통행_일방향첨두15분자전거교통류율 = v일방통행_일방향첨두자전거교통량 / vPHF;
		v일방통행_일방향첨두15분자전거교통류율 = Math.Round(v일방통행_일방향첨두15분자전거교통류율, 0);
		v일방통행_자전거상충횟수 = 2m * v일방통행_일방향첨두15분자전거교통류율 * v일방통행_자전거속도표준편차 / (v일방통행_자전거평균속도 * (decimal)Math.Sqrt(3.14));
		v일방통행_자전거상충횟수 = Math.Round(v일방통행_자전거상충횟수, 0);
		v서비스수준 = 일방통행서비스수준(v일방통행_자전거상충횟수, v일방통행_자전거도로폭);
	}

	public void 양방통행분석결과산출()
	{
		v양방통행_양방향첨두15분자전거교통류율 = v양방통행_양방향첨두자전거교통량 / vPHF;
		v양방통행_양방향첨두15분자전거교통류율 = Math.Round(v양방통행_양방향첨두15분자전거교통류율, 0);
		v양방통행_상향자전거상충횟수 = v양방통행_양방향첨두15분자전거교통류율 * (1m + (2m * v양방통행_자전거속도표준편차 / (v양방통행_자전거평균속도 * (decimal)Math.Sqrt(3.14)) - 1m) * (v양방통행_자전거교통류방향별분포비_상향 / 100m));
		v양방통행_하향자전거상충횟수 = v양방통행_양방향첨두15분자전거교통류율 * (1m + (2m * v양방통행_자전거속도표준편차 / (v양방통행_자전거평균속도 * (decimal)Math.Sqrt(3.14)) - 1m) * ((100m - v양방통행_자전거교통류방향별분포비_상향) / 100m));
		v양방통행_상향자전거상충횟수 = Math.Round(v양방통행_상향자전거상충횟수, 0);
		v양방통행_하향자전거상충횟수 = Math.Round(v양방통행_하향자전거상충횟수, 0);
		v양방통행_상향서비스수준 = 양방통행서비스수준(v양방통행_상향자전거상충횟수, v양방통행_자전거도로폭);
		v양방통행_하향서비스수준 = 양방통행서비스수준(v양방통행_하향자전거상충횟수, v양방통행_자전거도로폭);
	}

	public void 보행자겸용도로분석결과산출()
	{
		v보행자_양방향첨두15분자전거교통류율 = v보행자_자전거첨두교통량 / vPHF;
		v보행자_양방향첨두15분보행자교통류율 = v보행자_보행자첨두보행량 / vPHF;
		v보행자_양방향첨두15분자전거교통류율 = Math.Round(v보행자_양방향첨두15분자전거교통류율, 0);
		v보행자_양방향첨두15분보행자교통류율 = Math.Round(v보행자_양방향첨두15분보행자교통류율, 0);
		if (v보행자_자전거_분석유형 == "자전거 상충횟수")
		{
			v보행자_상향상충횟수 = v보행자_양방향첨두15분자전거교통류율 * ((2m * v보행자_자전거_속도표준편차 / (v보행자_자전거_평균속도 * (decimal)Math.Sqrt(3.14)) - 1m) * v보행자_자전거_교통류방향별분포비_상향 / 100m + 1m) + v보행자_양방향첨두15분보행자교통류율 * (0.5m * v보행자_보행자_교통류방향별분포비_상향 / 100m * v보행자_자전거_평균속도 / v보행자_평균보행속도 - 1.5m * v보행자_보행자_교통류방향별분포비_상향 / 100m + 0.5m * (1m + v보행자_자전거_평균속도 / v보행자_평균보행속도));
			v보행자_하향상충횟수 = v보행자_양방향첨두15분자전거교통류율 * ((2m * v보행자_자전거_속도표준편차 / (v보행자_자전거_평균속도 * (decimal)Math.Sqrt(3.14)) - 1m) * (100m - v보행자_자전거_교통류방향별분포비_상향) / 100m + 1m) + v보행자_양방향첨두15분보행자교통류율 * (0.5m * (100m - v보행자_보행자_교통류방향별분포비_상향) / 100m * v보행자_자전거_평균속도 / v보행자_평균보행속도 - 1.5m * (100m - v보행자_보행자_교통류방향별분포비_상향) / 100m + 0.5m * (1m + v보행자_자전거_평균속도 / v보행자_평균보행속도));
		}
		else
		{
			v보행자_상향상충횟수 = v보행자_양방향첨두15분자전거교통류율 * (v보행자_자전거_교통류방향별분포비_상향 / 100m * (1m - v보행자_평균보행속도 / v보행자_자전거_평균속도) + 0.5m * (1m - v보행자_자전거_교통류방향별분포비_상향 / 100m) * (1m + v보행자_평균보행속도 / v보행자_자전거_평균속도));
			v보행자_하향상충횟수 = v보행자_양방향첨두15분자전거교통류율 * ((100m - v보행자_자전거_교통류방향별분포비_상향) / 100m * (1m - v보행자_평균보행속도 / v보행자_자전거_평균속도) + 0.5m * (1m - (100m - v보행자_자전거_교통류방향별분포비_상향) / 100m) * (1m + v보행자_평균보행속도 / v보행자_자전거_평균속도));
		}
		v보행자_상향상충횟수 = Math.Round(v보행자_상향상충횟수, 0);
		v보행자_하향상충횟수 = Math.Round(v보행자_하향상충횟수, 0);
		v보행자_상향서비스수준 = 보행자겸용자전거도로서비스수준(v보행자_상향상충횟수, v보행자_자전거도로폭);
		v보행자_하향서비스수준 = 보행자겸용자전거도로서비스수준(v보행자_하향상충횟수, v보행자_자전거도로폭);
	}

	public void 기본구간분석결과산출()
	{
		v기본구간_첨두15분자전거교통류율 = v기본구간_첨두자전거교통량 / vPHF;
		v기본구간_첨두15분자전거교통류율 = Math.Round(v기본구간_첨두15분자전거교통류율, 0);
		v기본구간_자전거상충횟수 = 2m * v기본구간_첨두15분자전거교통류율 * v기본구간_자전거속도표준편차 / (v기본구간_자전거평균속도 * (decimal)Math.Sqrt(3.14));
		v기본구간_자전거상충횟수 = Math.Round(v기본구간_자전거상충횟수, 0);
		v서비스수준 = 기본구간자전거도로서비스수준(v기본구간_자전거상충횟수, v기본구간_자전거도로폭);
	}

	public void 신호교차로분석결과산출()
	{
		v신호교차로_첨두15분자전거교통류율 = v신호교차로_첨두자전거교통량 / vPHF;
		v신호교차로_첨두15분자전거교통류율 = Math.Round(v신호교차로_첨두15분자전거교통류율, 0);
		v신호교차로_자전거유효녹색시간비 = ((v신호교차로_신호교차로주기 == 0m) ? 0m : (v신호교차로_신호교차로유효녹색시간 / v신호교차로_신호교차로주기));
		v신호교차로_자전거유효녹색시간비 = Math.Round(v신호교차로_자전거유효녹색시간비, 2);
		v신호교차로_자전거도로폭보정계수 = (decimal)포화교통류률보정계수(v신호교차로_자전거도로폭);
		v신호교차로_자전거도로용량 = 3000m * v신호교차로_자전거도로폭보정계수 * v신호교차로_자전거유효녹색시간비;
		v신호교차로_자전거도로용량 = Math.Round(v신호교차로_자전거도로용량, 0);
		v신호교차로_교차로정지지체 = (decimal)(0.5 * (double)v신호교차로_신호교차로주기 * Math.Pow(1.0 - (double)v신호교차로_자전거유효녹색시간비, 2.0) / (1.0 - (double)v신호교차로_자전거유효녹색시간비 * Math.Min((double)v신호교차로_첨두15분자전거교통류율 / (double)v신호교차로_자전거도로용량, 1.0)));
		v신호교차로_교차로정지지체 = Math.Round(v신호교차로_교차로정지지체, 2);
		v서비스수준 = 신호교차로자전거도로서비스수준(v신호교차로_교차로정지지체);
	}

	public void 도시가로상분석결과산출()
	{
		for (int i = 0; (decimal)i < v도시가로상_신호교차로수; i++)
		{
			v도시가로상_자전거도로폭보정계수[i] = (decimal)포화교통류률보정계수(v도시가로상_신호교차로_자전거도로폭[i]);
			v도시가로상_자전거유효녹색시간비[i] = ((v도시가로상_신호교차로_주기[i] == 0m) ? 0m : (v도시가로상_신호교차로_유효녹색시간[i] / v도시가로상_신호교차로_주기[i]));
			v도시가로상_자전거유효녹색시간비[i] = Math.Round(v도시가로상_자전거유효녹색시간비[i], 2);
			v도시가로상_자전거도로용량[i] = 3000m * v도시가로상_자전거도로폭보정계수[i] * v도시가로상_자전거유효녹색시간비[i];
			v도시가로상_자전거도로용량[i] = Math.Round(v도시가로상_자전거도로용량[i], 0);
			v도시가로상_첨두15분자전거교통류율[i] = v도시가로상_신호교차로_첨두자전거교통량[i] / vPHF;
			v도시가로상_교차로정지지체[i] = (decimal)(0.5 * (double)v도시가로상_신호교차로_주기[i] * Math.Pow(1.0 - (double)v도시가로상_자전거유효녹색시간비[i], 2.0) / (1.0 - (double)v도시가로상_자전거유효녹색시간비[i] * Math.Min((double)v도시가로상_첨두15분자전거교통류율[i] / (double)v도시가로상_자전거도로용량[i], 1.0)));
			v도시가로상_교차로정지지체[i] = Math.Round(v도시가로상_교차로정지지체[i], 2);
			v도시가로상_정지지체합계 += v도시가로상_교차로정지지체[i];
			v도시가로상_지체시간합계 += Math.Round(v도시가로상_교차로정지지체[i] / 3600m, 4);
		}
		for (int j = 0; (decimal)j < v도시가로상_신호교차로수 + 1m; j++)
		{
			v도시가로상_링크_순행시간[j] = v도시가로상_링크길이[j] / v도시가로상_자전거순행속도[j];
			v도시가로상_링크_순행시간[j] = Math.Round(v도시가로상_링크_순행시간[j], 4);
			v도시가로상_링크길이합계 += v도시가로상_링크길이[j];
			v도시가로상_순행시간합계 += v도시가로상_링크_순행시간[j];
		}
		v도시가로상_평균통행속도 = v도시가로상_링크길이합계 / (v도시가로상_순행시간합계 + v도시가로상_지체시간합계);
		v도시가로상_평균통행속도 = Math.Round(v도시가로상_평균통행속도, 2);
		v서비스수준 = 도시가로상자전거도로서비스수준(v도시가로상_평균통행속도);
	}

	public string 일방통행서비스수준(decimal 상충횟수, string 자전거도로폭)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((!(상충횟수 == 0m)) ? ("select 서비스수준 from 자전거도로_자전거전용도로의서비스수준_일방통행_표15_2 where 상충횟수_초과 < " + 상충횟수 + " and 상충횟수_이하 >= " + 상충횟수 + " and 도로폭 = '" + 자전거도로폭 + "'") : ("select 서비스수준 from 자전거도로_자전거전용도로의서비스수준_일방통행_표15_2 where 상충횟수_초과 <= " + 상충횟수 + " and 상충횟수_이하 >= " + 상충횟수 + " and 도로폭 = '" + 자전거도로폭 + "'"));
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

	public string 양방통행서비스수준(decimal 상충횟수, string 자전거도로폭)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((!(상충횟수 == 0m)) ? ("select 서비스수준 from 자전거도로_자전거전용도로의서비스수준_양방통행_표15_3 where 상충횟수_초과 < " + 상충횟수 + " and 상충횟수_이하 >= " + 상충횟수 + " and 도로폭 = '" + 자전거도로폭 + "'") : ("select 서비스수준 from 자전거도로_자전거전용도로의서비스수준_양방통행_표15_3 where 상충횟수_초과 <= " + 상충횟수 + " and 상충횟수_이하 >= " + 상충횟수 + " and 도로폭 = '" + 자전거도로폭 + "'"));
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

	public string 보행자겸용자전거도로서비스수준(decimal 상충횟수, string 자전거도로폭)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((!(상충횟수 == 0m)) ? ("select 서비스수준 from 자전거도로_자전거보행자겸용도로의서비스수준_표15_4 where 상충횟수_초과 < " + 상충횟수 + " and 상충횟수_이하 >= " + 상충횟수 + " and 도로폭 = '" + 자전거도로폭 + "'") : ("select 서비스수준 from 자전거도로_자전거보행자겸용도로의서비스수준_표15_4 where 상충횟수_초과 <= " + 상충횟수 + " and 상충횟수_이하 >= " + 상충횟수 + " and 도로폭 = '" + 자전거도로폭 + "'"));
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

	public string 기본구간자전거도로서비스수준(decimal 상충횟수, string 자전거도로폭)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((!(상충횟수 == 0m)) ? ("select 서비스수준 from 자전거도로_노상자전거도로기본구간의서비스수준_표15_5 where 상충횟수_초과 < " + 상충횟수 + " and 상충횟수_이하 >= " + 상충횟수 + " and 도로폭 = '" + 자전거도로폭 + "'") : ("select 서비스수준 from 자전거도로_노상자전거도로기본구간의서비스수준_표15_5 where 상충횟수_초과 <= " + 상충횟수 + " and 상충횟수_이하 >= " + 상충횟수 + " and 도로폭 = '" + 자전거도로폭 + "'"));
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

	public string 도시가로상자전거도로서비스수준(decimal 평균통행속도)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((!(평균통행속도 == 0m)) ? ("select 서비스수준 from 자전거도로_도시가로상의자전거도로의자전거이용자의서비스수준_표15_7 where 평균속도_초과 < " + 평균통행속도 + " and 평균속도_이하 >= " + 평균통행속도) : ("select 서비스수준 from 자전거도로_도시가로상의자전거도로의자전거이용자의서비스수준_표15_7 where 평균속도_초과 <= " + 평균통행속도 + " and 평균속도_이하 >= " + 평균통행속도));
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

	public string 신호교차로자전거도로서비스수준(decimal 평균지체)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 자전거도로_신호교차로의자전거이용자의서비스수준_표15_6 where 제어지체_이상 <= " + 평균지체 + " and 제어지체_미만 > " + 평균지체;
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

	public double 포화교통류률보정계수(string 도로폭)
	{
		double result = 0.0;
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 보정계수 from 자전거도로_폭에따른포화교통류율보정계수_표15_1 where 도로폭 = '" + 도로폭 + "'";
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = double.Parse(val3["보정계수"].ToString());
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
