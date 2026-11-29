using System;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;

namespace KHCM2019.고속도로기본구간;

[Serializable]
public class 고속도로기본구간데이터처리
{
	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v분석파일종류;

	public decimal v분석시간대;

	public object v조사일자;

	public object v분석일자;

	public string v도로명;

	public string v분석자명;

	public string v조사자명;

	public string v비고;

	public bool v공사유무;

	public bool v주간야간;

	public string v강우강설;

	public string v지형선택;

	public decimal v경사길이;

	public decimal v종단경사;

	public bool v교통량설정방법설정;

	public decimal v교통량vph;

	public decimal v승용차교통량vph;

	public decimal v소형교통량vph;

	public decimal v중형교통량vph;

	public decimal v대형교통량vph;

	public decimal v승용차교통량비율;

	public decimal v소형비율;

	public decimal v중형비율;

	public decimal v대형비율;

	public decimal vPHF;

	public string v설계속도;

	public decimal v중앙분리대측방여유폭;

	public decimal v평균차로폭;

	public decimal v길어깨측방여유폭;

	public bool v중앙분리대사용여부;

	public bool v길어깨사용여부;

	public string v일방향본선차로수;

	public string v도로점용공사차로수;

	public decimal v소형중차량승용차환산계수;

	public decimal v중형중차량승용차환산계수;

	public decimal v대형중차량승용차환산계수;

	public decimal v중대형중차량승용차환산계수;

	public decimal v중차량승용차환산계수;

	public decimal v중차량보정계수;

	public decimal v차로폭및측방여유폭보정계수;

	public decimal v기상악화시보정계수;

	public decimal v야간상황시보정계수;

	public decimal v첨두시간환산교통량;

	public decimal v기본용량;

	public decimal v용량;

	public decimal v교통량대용량비;

	public decimal v밀도;

	public string v서비스수준;

	public void 보정계수산출()
	{
		int num = 0;
		int 일방향차로수 = 0;
		if (v일방향본선차로수 == "2차로")
		{
			일방향차로수 = 2;
		}
		else if (v일방향본선차로수 == "3차로")
		{
			일방향차로수 = 3;
		}
		else if (v일방향본선차로수 == "4차로")
		{
			일방향차로수 = 4;
		}
		if (v길어깨사용여부)
		{
			if (v중앙분리대사용여부)
			{
				num = 2;
				decimal num2 = 차로폭및측방여유폭보정계수산출(v평균차로폭, v길어깨측방여유폭, num, 일방향차로수);
				decimal num3 = 차로폭및측방여유폭보정계수산출(v평균차로폭, v중앙분리대측방여유폭, num, 일방향차로수);
				v차로폭및측방여유폭보정계수 = Math.Round((num2 + num3) / 2m, 2);
			}
			else
			{
				num = 1;
				v차로폭및측방여유폭보정계수 = 차로폭및측방여유폭보정계수산출(v평균차로폭, v길어깨측방여유폭, num, 일방향차로수);
			}
		}
		else
		{
			if (!v중앙분리대사용여부)
			{
				throw new Exception("양측 모두 장애물이 존재하지 않습니다. \r\n \r\n장애물 존재여부를 다시 확인하십시오.");
			}
			num = 1;
			v차로폭및측방여유폭보정계수 = 차로폭및측방여유폭보정계수산출(v평균차로폭, v중앙분리대측방여유폭, num, 일방향차로수);
		}
	}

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

	public void 날씨보정계수산출()
	{
		v기상악화시보정계수 = 날씨보정계수산출(v설계속도, v강우강설);
	}

	public void 주야보정계수산출()
	{
		v야간상황시보정계수 = 주야보정계수산출(v설계속도, v주간야간);
	}

	public void 첨두시간환산교통량산출()
	{
		v첨두시간환산교통량 = Math.Round(v교통량vph / vPHF);
	}

	public void 기본용량산출()
	{
		if (v설계속도 == "80 kph" && !v공사유무)
		{
			v기본용량 = 2000m;
		}
		else if (v설계속도 == "100 kph" && !v공사유무)
		{
			v기본용량 = 2200m;
		}
		else if (v설계속도 == "120 kph" && !v공사유무)
		{
			v기본용량 = 2300m;
		}
		else if (v설계속도 == "80 kph" && v공사유무)
		{
			v기본용량 = 1650m;
		}
		else if (v설계속도 == "100 kph" && v공사유무)
		{
			v기본용량 = 1700m;
		}
		else if (v설계속도 == "120 kph" && v공사유무)
		{
			v기본용량 = 1750m;
		}
	}

	public void 용량산출()
	{
		decimal num = default(decimal);
		if (v일방향본선차로수 == "2차로" && v도로점용공사차로수 == "공사점용없음")
		{
			num = 2m;
		}
		else if (v일방향본선차로수 == "2차로" && v도로점용공사차로수 == "1차로")
		{
			num = 1m;
		}
		else if (v일방향본선차로수 == "3차로" && v도로점용공사차로수 == "공사점용없음")
		{
			num = 3m;
		}
		else if (v일방향본선차로수 == "3차로" && v도로점용공사차로수 == "1차로")
		{
			num = 2m;
		}
		else if (v일방향본선차로수 == "3차로" && v도로점용공사차로수 == "2차로")
		{
			num = 1m;
		}
		else if (v일방향본선차로수 == "4차로" && v도로점용공사차로수 == "공사점용없음")
		{
			num = 4m;
		}
		else if (v일방향본선차로수 == "4차로" && v도로점용공사차로수 == "1차로")
		{
			num = 3m;
		}
		else if (v일방향본선차로수 == "4차로" && v도로점용공사차로수 == "2차로")
		{
			num = 2m;
		}
		else if (v일방향본선차로수 == "4차로" && v도로점용공사차로수 == "3차로")
		{
			num = 1m;
		}
		v용량 = Math.Round(v기본용량 * num * v차로폭및측방여유폭보정계수 * v중차량보정계수 * v기상악화시보정계수 * v야간상황시보정계수, 0);
	}

	public void 교통량대용량비산출()
	{
		v교통량대용량비 = Math.Round(v첨두시간환산교통량 / v용량, 2);
	}

	public void 밀도산출()
	{
		if (v교통량대용량비 == 0m)
		{
			v밀도 = default(decimal);
			return;
		}
		decimal[] array = new decimal[4];
		array = 밀도산출(v설계속도, v교통량대용량비);
		v밀도 = Math.Round(array[1] - (array[1] - array[0]) * (array[3] - v교통량대용량비) / (array[3] - array[2]), 2);
	}

	public void 최종서비스수준산출()
	{
		v서비스수준 = 최종서비스수준산출(v밀도);
	}

	public decimal 차로폭및측방여유폭보정계수산출(decimal 차로폭, decimal 측방여유폭, int 장애물, int 일방향차로수)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 보정계수 from 고속도로기본구간_차로폭및측방여유폭보정계수_표2_2 where 장애물 = " + 장애물 + " and 차로수_초과 < " + 일방향차로수 + " and 차로수_이하 >=" + 일방향차로수 + " and 차로폭_이상 <=" + 차로폭 + " and 차로폭_미만 > " + 차로폭 + " and 측방여유폭_이상 <= " + 측방여유폭 + " and 측방여유폭_미만 > " + 측방여유폭;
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

	public decimal 날씨보정계수산출(string 설계속도, string 날씨)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 보정계수 from 고속도로기본구간_기상악화의용량산정보정계수_표2_11_1 where 설계속도 = '" + 설계속도 + "' and 기상악화상황 = '" + 날씨 + "'";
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

	public decimal 주야보정계수산출(string 설계속도, bool 주야)
	{
		decimal result = default(decimal);
		string text = ((!주야) ? "주간" : "야간");
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text2 = "select 보정계수 from 고속도로기본구간_야간상황의용량산정보정계수_표2_11_2 where 설계속도 = '" + 설계속도 + "' and 주야구분 = '" + text + "'";
				using SqliteCommand val2 = new SqliteCommand(text2, val);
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

	public decimal[] 밀도산출(string 설계속도, decimal 교통량대용량비)
	{
		decimal[] array = new decimal[4];
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 밀도_초과, 밀도_이하, 교통량대용량비_초과, 교통량대용량비_이하 from 고속도로기본구간_서비스수준_표2_1 where 설계속도 = '" + 설계속도 + "' and 교통량대용량비_초과 < " + 교통량대용량비 + " and 교통량대용량비_이하 >= " + 교통량대용량비;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					array[0] = decimal.Parse(val3["밀도_초과"].ToString());
					array[1] = decimal.Parse(val3["밀도_이하"].ToString());
					array[2] = decimal.Parse(val3["교통량대용량비_초과"].ToString());
					array[3] = decimal.Parse(val3["교통량대용량비_이하"].ToString());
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
		return array;
	}

	public string 최종서비스수준산출(decimal 밀도)
	{
		string result = "";
		try
		{
			if (밀도 == 0m)
			{
				result = "A";
			}
			else
			{
				SqliteConnection val = new SqliteConnection(strDBCon);
				try
				{
					val.Open();
					string text = "select 서비스수준 from 고속도로기본구간_서비스수준_표2_1 where 밀도_초과 < " + 밀도 + " and 밀도_이하 >= " + 밀도;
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
		}
		catch (Exception ex)
		{
			AnalysisStandards.ReportError(ex);
		}
		return result;
	}
}
