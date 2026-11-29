using System;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;
using Microsoft.VisualBasic;

namespace KHCM2019.대중교통;

[Serializable]
public class 대중교통데이터처리
{
	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v도로명;

	public string v조사자명;

	public object v조사일자;

	public string v분석자명;

	public object v분석일자;

	public decimal v분석시간대;

	public string v비고;

	public string v대중교통형태;

	public string v버스유형;

	public decimal v정류장수;

	public decimal[] v하차승객_인 = new decimal[30];

	public decimal[] v승차승객_인 = new decimal[30];

	public decimal[] v요금형태비율_버스카드 = new decimal[30];

	public decimal[] v요금형태비율_현금_거스름있음 = new decimal[30];

	public decimal[] v요금형태비율_현금_거스름없음 = new decimal[30];

	public string[] v통행로특성 = new string[30];

	public decimal[] v유효녹색시간비율 = new decimal[30];

	public string[] v버스베이유무 = new string[30];

	public decimal[] v버스대기비율 = new decimal[30];

	public decimal[] v정류장길이 = new decimal[30];

	public decimal[] v모든버스의평균승차인원 = new decimal[30];

	public string v운행_지역구분;

	public decimal v운행_구간운행노선수;

	public decimal v운행_노선평균운행시격;

	public string v운행_첫차시간;

	public string v운행_막차시간;

	public decimal[] v탑승인원 = new decimal[30];

	public decimal[] v정차시간 = new decimal[30];

	public decimal[] v좌석형버스_좌석당승객수 = new decimal[30];

	public string[] v좌석형버스_서비스수준 = new string[30];

	public decimal[] v입석형버스_차내승객1인당점유면적 = new decimal[30];

	public string[] v입석형버스_서비스수준 = new string[30];

	public decimal[] v환산버스카드승차승객_인 = new decimal[30];

	public decimal[] v환산현금거스름돈있음승차승객_인 = new decimal[30];

	public decimal[] v환산현금거스름돈없음승차승객_인 = new decimal[30];

	public string[] v입석승객여부 = new string[30];

	public decimal[] v승차시간 = new decimal[30];

	public decimal[] v하차시간 = new decimal[30];

	public decimal[] v출입문개폐시간 = new decimal[30];

	public decimal[] v소거시간 = new decimal[30];

	public decimal[] v정차면용량보정계수 = new decimal[30];

	public decimal[] v버스정차면용량 = new decimal[30];

	public decimal[] v이용효율계수 = new decimal[30];

	public decimal[] v버스정류장용량 = new decimal[30];

	public decimal v운행_버스평균운행시격;

	public decimal v운행_버스일운행시간;

	public string v운행_운행시격서비스수준;

	public string v운행_운행시간서비스수준;

	public decimal[] v버스승객용량 = new decimal[30];

	private decimal temp_교통카드승차시간;

	private decimal temp_거스름있음승차시간;

	private decimal temp_거스름없음승차시간;

	public void 탑승인원산정()
	{
		for (int i = 0; (decimal)i < v정류장수; i++)
		{
			v환산버스카드승차승객_인[i] = v승차승객_인[i] * v요금형태비율_버스카드[i] / 100m;
			v환산현금거스름돈있음승차승객_인[i] = v승차승객_인[i] * v요금형태비율_현금_거스름있음[i] / 100m;
			v환산현금거스름돈없음승차승객_인[i] = v승차승객_인[i] * v요금형태비율_현금_거스름없음[i] / 100m;
			if (i == 0)
			{
				v탑승인원[i] = v승차승객_인[i] - v하차승객_인[i];
			}
			else
			{
				v탑승인원[i] = v탑승인원[i - 1] + v승차승객_인[i] - v하차승객_인[i];
			}
		}
	}

	public void 입석여부판정()
	{
		switch (v버스유형)
		{
		case "좌석형 버스":
		{
			for (int j = 0; (decimal)j < v정류장수; j++)
			{
				if (v탑승인원[j] > 45m)
				{
					v입석승객여부[j] = "있음";
				}
				else
				{
					v입석승객여부[j] = "없음";
				}
			}
			break;
		}
		case "입석형(도시형) 버스":
		{
			for (int k = 0; (decimal)k < v정류장수; k++)
			{
				if (v탑승인원[k] > 31m)
				{
					v입석승객여부[k] = "있음";
				}
				else
				{
					v입석승객여부[k] = "없음";
				}
			}
			break;
		}
		case "입석형(순환) 버스":
		{
			for (int i = 0; (decimal)i < v정류장수; i++)
			{
				if (v탑승인원[i] > 24m)
				{
					v입석승객여부[i] = "있음";
				}
				else
				{
					v입석승객여부[i] = "없음";
				}
			}
			break;
		}
		}
	}

	public void 승차하차정차시간산정()
	{
		for (int i = 0; (decimal)i < v정류장수; i++)
		{
			temp_교통카드승차시간 = 승차시간(v입석승객여부[i], "버스카드");
			temp_거스름있음승차시간 = 승차시간(v입석승객여부[i], "거스름있음");
			temp_거스름없음승차시간 = 승차시간(v입석승객여부[i], "거스름없음");
			v승차시간[i] = v환산버스카드승차승객_인[i] * 승차시간(v입석승객여부[i], "버스카드") + v환산현금거스름돈있음승차승객_인[i] * 승차시간(v입석승객여부[i], "거스름있음") + v환산현금거스름돈없음승차승객_인[i] * 승차시간(v입석승객여부[i], "거스름없음");
			v하차시간[i] = v하차승객_인[i] * 1.5m;
			v출입문개폐시간[i] = ((Strings.Left(v버스유형, 2) == "좌석") ? 3.2m : 3m);
			v정차시간[i] = Math.Max(v승차시간[i], v하차시간[i]) + v출입문개폐시간[i];
		}
	}

	public void 서비스수준산정()
	{
		switch (v버스유형)
		{
		case "좌석형 버스":
		{
			for (int j = 0; (decimal)j < v정류장수; j++)
			{
				v좌석형버스_좌석당승객수[j] = v탑승인원[j] / 45m;
				v좌석형버스_좌석당승객수[j] = Math.Round(v좌석형버스_좌석당승객수[j], 2);
				v좌석형버스_서비스수준[j] = 서비스수준_좌석(v좌석형버스_좌석당승객수[j]);
			}
			break;
		}
		case "입석형(도시형) 버스":
		{
			for (int k = 0; (decimal)k < v정류장수; k++)
			{
				v입석형버스_차내승객1인당점유면적[k] = ((v탑승인원[k] == 0m) ? 0m : (26.37m / v탑승인원[k]));
				v입석형버스_차내승객1인당점유면적[k] = Math.Round(v입석형버스_차내승객1인당점유면적[k], 2);
				v입석형버스_서비스수준[k] = ((v입석형버스_차내승객1인당점유면적[k] == 0m) ? "A" : 서비스수준_입석(v입석형버스_차내승객1인당점유면적[k], "도시형"));
			}
			break;
		}
		case "입석형(순환) 버스":
		{
			for (int i = 0; (decimal)i < v정류장수; i++)
			{
				v입석형버스_차내승객1인당점유면적[i] = ((v탑승인원[i] == 0m) ? 0m : (16.05m / v탑승인원[i]));
				v입석형버스_차내승객1인당점유면적[i] = Math.Round(v입석형버스_차내승객1인당점유면적[i], 2);
				v입석형버스_서비스수준[i] = ((v입석형버스_차내승객1인당점유면적[i] == 0m) ? "A" : 서비스수준_입석(v입석형버스_차내승객1인당점유면적[i], "순환"));
			}
			break;
		}
		}
	}

	public void 소거시간산정()
	{
		for (int i = 0; (decimal)i < v정류장수; i++)
		{
			v소거시간[i] = 소거시간_가속시간(Strings.Left(v버스유형, 2), v버스베이유무[i]) + 소거시간_감속시간(Strings.Left(v버스유형, 2), v버스베이유무[i]);
		}
	}

	public void 정차면용량보정계수및버스정차면용량산정()
	{
		for (int i = 0; (decimal)i < v정류장수; i++)
		{
			v정차면용량보정계수[i] = 정차면용량보정계수(v버스대기비율[i]);
			if (v통행로특성[i] == "단속류")
			{
				v버스정차면용량[i] = v유효녹색시간비율[i] / 100m * 3600m * v정차면용량보정계수[i] / (v소거시간[i] + v정차시간[i] * v유효녹색시간비율[i] / 100m);
			}
			else
			{
				v버스정차면용량[i] = 3600m * v정차면용량보정계수[i] / (v소거시간[i] + v정차시간[i]);
			}
			v버스정차면용량[i] = Math.Round(v버스정차면용량[i], 2);
		}
	}

	public void 버스정차대수에따른이용효율산정및버스정류장용량산출()
	{
		for (int i = 0; (decimal)i < v정류장수; i++)
		{
			v이용효율계수[i] = 이용효율계수(v정류장길이[i]);
			v버스정류장용량[i] = v이용효율계수[i] * v버스정차면용량[i];
			v버스정류장용량[i] = Math.Round(v버스정류장용량[i], 2);
		}
	}

	public void 버스승객용량산정()
	{
		for (int i = 0; (decimal)i < v정류장수; i++)
		{
			v버스승객용량[i] = v모든버스의평균승차인원[i] * v버스정류장용량[i];
		}
	}

	public void 운행시격산정()
	{
		v운행_버스평균운행시격 = v운행_노선평균운행시격 / v운행_구간운행노선수;
		v운행_버스평균운행시격 = Math.Round(v운행_버스평균운행시격, 2);
		v운행_운행시격서비스수준 = 서비스수준_운행시격(v운행_버스평균운행시격, v운행_지역구분);
	}

	public void 운행시간산정()
	{
		v운행_버스일운행시간 = decimal.Parse(Strings.Left(v운행_막차시간, 2)) + decimal.Parse(Strings.Right(v운행_막차시간, 2)) / 60m - (decimal.Parse(Strings.Left(v운행_첫차시간, 2)) + decimal.Parse(Strings.Right(v운행_첫차시간, 2)) / 60m);
		v운행_버스일운행시간 = Math.Round(v운행_버스일운행시간, 2);
		v운행_운행시간서비스수준 = 서비스수준_운행시간(v운행_버스일운행시간);
	}

	public decimal 승차시간(string 입석여부, string 지불방법)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 승차시간 from 대중교통_승객승차시간기준_표13_7_2 where 입석승객여부 = '" + 입석여부 + "' and 지불방법 = '" + 지불방법 + "'";
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["승차시간"].ToString());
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

	public string 서비스수준_좌석(decimal 좌석당승객수)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((!(좌석당승객수 == 0m)) ? ("select 서비스수준 from 대중교통_좌석형버스차내서비스수준_표13_3 where 인당좌석_초과 < " + 좌석당승객수 + " and 인당좌석_이하 >= " + 좌석당승객수) : ("select 서비스수준 from 대중교통_좌석형버스차내서비스수준_표13_3 where 인당좌석_초과 <= " + 좌석당승객수 + " and 인당좌석_이하 >= " + 좌석당승객수));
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

	public string 서비스수준_입석(decimal 인당점유면적, string 버스종류)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = ((!(인당점유면적 == 0m)) ? ("select 서비스수준 from 대중교통_입석형버스의서비스수준_표13_4 where 면적기준_초과 < " + 인당점유면적 + " and 면적기준_이하 >= " + 인당점유면적 + " and 버스종류 = '" + 버스종류 + "'") : ("select 서비스수준 from 대중교통_입석형버스의서비스수준_표13_4 where 면적기준_초과 <= " + 인당점유면적 + " and 면적기준_이하 >= " + 인당점유면적 + " and 버스종류 = '" + 버스종류 + "'"));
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

	public string 서비스수준_운행시격(decimal 운행간격, string 도시구분)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 대중교통_운행간격에따른지역별서비스수준_표13_5 where 운행간격_초과 < " + 운행간격 + " and 운행간격_이하 >= " + 운행간격 + " and 도시구분 = '" + 도시구분 + "'";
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

	public string 서비스수준_운행시간(decimal 운행시간)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 대중교통_버스운행시간에따른서비스수준_표13_6 where 운행시간_초과 < " + 운행시간 + " and 운행시간_이하 >= " + 운행시간;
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

	public decimal 소거시간_감속시간(string 버스구분, string 버스베이유무)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 감속시간 from 대중교통_버스종류별감속시간_표13_8 where 버스구분 = '" + 버스구분 + "' and 버스베이유무 = '" + 버스베이유무 + "'";
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["감속시간"].ToString());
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

	public decimal 소거시간_가속시간(string 버스구분, string 버스베이유무)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 가속시간 from 대중교통_버스종류별감속시간_표13_8 where 버스구분 = '" + 버스구분 + "' and 버스베이유무 = '" + 버스베이유무 + "'";
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["가속시간"].ToString());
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

	public decimal 정차면용량보정계수(decimal 버스대기비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 용량산출보정계수 from 대중교통_정류장버스대기비율에따른정차면용량산출보정계수_표13_9 where 버스대기비율_초과 < " + 버스대기비율 + " and 버스대기비율_이하 >= " + 버스대기비율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["용량산출보정계수"].ToString());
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

	public decimal 이용효율계수(decimal 정류장길이)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 이용효율계수 from 대중교통_경험적인버스정차대수에따른이용효율_표13_10 where 정류장길이_이상 <= " + 정류장길이 + " and 정류장길이_미만 > " + 정류장길이;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["이용효율계수"].ToString());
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
