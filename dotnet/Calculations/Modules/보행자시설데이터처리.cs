using System;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;

namespace KHCM2019.보행자시설;

[Serializable]
public class 보행자시설데이터처리
{
	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v보행자시설분석종류;

	public string v도로명;

	public string v조사자명;

	public object v조사일자;

	public string v분석자명;

	public object v분석일자;

	public decimal v분석시간대;

	public string v비고;

	public decimal v보행자_첨두15분보행자교통량;

	public decimal v보행자_보행자도로폭;

	public decimal v보행자_방해보도폭;

	public string v보행자_보행지장요인;

	public decimal v대기공간_대기공간면적;

	public decimal v대기공간_최대관측보행자수;

	public decimal v계단_첨두15분보행자교통량;

	public decimal v계단_유효보도폭;

	public string v신호_분석유형;

	public decimal v신호_주기;

	public decimal v신호_보행자녹색시간;

	public decimal v신호_보행자손실시간;

	public decimal v신호_횡단보도길이;

	public decimal v신호_유효횡단보도폭;

	public decimal v신호_보행자속도;

	public decimal v신호_첨두15분횡단보행자수_진입;

	public decimal v신호_첨두15분횡단보행자수_진출;

	public decimal v보행자_보행자도로유효보도폭;

	public decimal v보행자_첨두보행교통류율;

	public decimal v대기공간_보행자점유공간;

	public decimal v계단_첨두보행교통류율;

	public string v계단_보행군여부;

	public decimal v신호_보행자유효녹색시간;

	public decimal v신호_주기당진입횡단보행자수;

	public decimal v신호_주기당진출횡단보행자수;

	public decimal v신호_한주기동안횡단한보행자수;

	public decimal v신호_보행자당횡단보도점유공간;

	public decimal v신호_평균보행자지체;

	public decimal v신호_총횡단시간;

	public decimal v신호_총여유공간;

	public decimal v신호_총횡단보도점유시간;

	public string v서비스수준;

	public void 보행자도로분석결과산출()
	{
		v보행자_보행자도로유효보도폭 = v보행자_보행자도로폭 - v보행자_방해보도폭;
		v보행자_첨두보행교통류율 = v보행자_첨두15분보행자교통량 / 15m / v보행자_보행자도로유효보도폭;
		v보행자_첨두보행교통류율 = Math.Round(v보행자_첨두보행교통류율, 2);
		v서비스수준 = 보행자도로서비스수준(v보행자_첨두보행교통류율);
	}

	public void 대기공간분석결과산출()
	{
		v대기공간_보행자점유공간 = v대기공간_대기공간면적 / v대기공간_최대관측보행자수;
		v서비스수준 = 대기공간서비스수준(v대기공간_보행자점유공간);
		v대기공간_보행자점유공간 = Math.Round(v대기공간_보행자점유공간, 2);
	}

	public void 계단분석결과산출()
	{
		v계단_첨두보행교통류율 = v계단_첨두15분보행자교통량 / 15m / v계단_유효보도폭;
		v계단_첨두보행교통류율 = Math.Round(v계단_첨두보행교통류율, 2);
		if (v계단_첨두보행교통류율 >= 30m)
		{
			v계단_보행군여부 = "O";
		}
		else
		{
			v계단_보행군여부 = "X";
		}
		v서비스수준 = 계단서비스수준(v계단_첨두보행교통류율, v계단_보행군여부);
	}

	public void 신호횡단보도분석결과산출()
	{
		v신호_평균보행자지체 = default(decimal);
		v신호_주기당진입횡단보행자수 = default(decimal);
		v신호_주기당진출횡단보행자수 = default(decimal);
		v신호_한주기동안횡단한보행자수 = default(decimal);
		v신호_총횡단시간 = default(decimal);
		v신호_총여유공간 = default(decimal);
		v신호_총횡단보도점유시간 = default(decimal);
		v신호_보행자당횡단보도점유공간 = default(decimal);
		v신호_보행자유효녹색시간 = v신호_보행자녹색시간 - v신호_보행자손실시간;
		if (v신호_분석유형 == "평균보행자지체")
		{
			v신호_평균보행자지체 = (decimal)Math.Pow((double)v신호_주기 - (double)v신호_보행자유효녹색시간, 2.0) / (2m * v신호_주기);
			v신호_평균보행자지체 = Math.Round(v신호_평균보행자지체, 2);
			v서비스수준 = 신호횡단보도서비스수준(v신호_평균보행자지체);
			return;
		}
		v신호_주기당진입횡단보행자수 = v신호_첨두15분횡단보행자수_진입 / 15m * (v신호_주기 / 60m);
		v신호_주기당진입횡단보행자수 = Math.Round(v신호_주기당진입횡단보행자수, 0);
		v신호_주기당진출횡단보행자수 = v신호_첨두15분횡단보행자수_진출 / 15m * (v신호_주기 / 60m);
		v신호_주기당진출횡단보행자수 = Math.Round(v신호_주기당진출횡단보행자수, 0);
		v신호_한주기동안횡단한보행자수 = v신호_주기당진출횡단보행자수 * (v신호_주기 - v신호_보행자유효녹색시간) / v신호_주기;
		v신호_한주기동안횡단한보행자수 = Math.Round(v신호_한주기동안횡단한보행자수, 0);
		v신호_총횡단시간 = 3.2m + v신호_횡단보도길이 / v신호_보행자속도 + 0.81m * v신호_한주기동안횡단한보행자수 / v신호_유효횡단보도폭;
		v신호_총횡단시간 = Math.Round(v신호_총횡단시간, 2);
		v신호_총여유공간 = v신호_횡단보도길이 * v신호_유효횡단보도폭 * (v신호_보행자유효녹색시간 - v신호_횡단보도길이 / (2m * v신호_보행자속도));
		v신호_총여유공간 = Math.Round(v신호_총여유공간, 2);
		v신호_총횡단보도점유시간 = (v신호_주기당진입횡단보행자수 + v신호_주기당진출횡단보행자수) * v신호_총횡단시간;
		v신호_총횡단보도점유시간 = Math.Round(v신호_총횡단보도점유시간, 2);
		v신호_보행자당횡단보도점유공간 = v신호_총여유공간 / v신호_총횡단보도점유시간;
		v신호_보행자당횡단보도점유공간 = Math.Round(v신호_보행자당횡단보도점유공간, 2);
		v서비스수준 = 신호횡단보도서비스수준_점유공간(v신호_보행자당횡단보도점유공간);
	}

	public string 보행자도로서비스수준(decimal 첨두보행교통류율)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((!(첨두보행교통류율 == 0m)) ? ("select 서비스수준 from 보행자시설_보행자서비스수준_표14_1 where 보행교통류율_초과 < " + 첨두보행교통류율 + " and 보행교통류율_이하 >= " + 첨두보행교통류율) : ("select 서비스수준 from 보행자시설_보행자서비스수준_표14_1 where 보행교통류율_초과 <= " + 첨두보행교통류율 + " and 보행교통류율_이하 >= " + 첨두보행교통류율));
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

	public string 대기공간서비스수준(decimal 보행자점유공간)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 보행자시설_대기공간에서의서비스수준_표14_5 where 점유공간_이상 <= " + 보행자점유공간 + " and 점유공간_미만 > " + 보행자점유공간;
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

	public string 계단서비스수준(decimal 첨두보행교통류율, string 보행군여부)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((보행군여부 == "O") ? ((!(첨두보행교통류율 == 0m)) ? ("select 서비스수준 from 보행자시설_보행군일때의서비스수준_표14_3 where 보행교통류율_초과 < " + 첨두보행교통류율 + " and 보행교통류율_이하 >= " + 첨두보행교통류율) : ("select 서비스수준 from 보행자시설_보행군일때의서비스수준_표14_3 where 보행교통류율_초과 <= " + 첨두보행교통류율 + " and 보행교통류율_이하 >= " + 첨두보행교통류율)) : ((!(첨두보행교통류율 == 0m)) ? ("select 서비스수준 from 보행자시설_비보행군일때의서비스수준_표14_2 where 보행교통류율_초과 < " + 첨두보행교통류율 + " and 보행교통류율_이하 >= " + 첨두보행교통류율) : ("select 서비스수준 from 보행자시설_비보행군일때의서비스수준_표14_2 where 보행교통류율_초과 <= " + 첨두보행교통류율 + " and 보행교통류율_이하 >= " + 첨두보행교통류율)));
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

	public string 신호횡단보도서비스수준(decimal 평균보행자지체)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 보행자시설_신호횡단보도서비스수준_표14_6 where 평균보행자지체_초과 < " + 평균보행자지체 + " and 평균보행자지체_이하 >= " + 평균보행자지체;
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

	public string 신호횡단보도서비스수준_점유공간(decimal 보행자당횡단보도점유공간)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 보행자시설_보행자서비스수준_표14_1 where 점유공간_이상 <= " + 보행자당횡단보도점유공간 + " and 점유공간_미만 > " + 보행자당횡단보도점유공간;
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
