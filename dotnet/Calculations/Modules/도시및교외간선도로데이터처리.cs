using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;
using KHCM2019.신호교차로;

namespace KHCM2019.도시및교외간선도로;

[Serializable]
public class 도시및교외간선도로데이터처리
{
	public string v분석파일종류;

	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v도로명;

	public string v조사자명;

	public object v조사일자;

	public string v분석자명;

	public object v분석일자;

	public decimal v분석시간대;

	public string v비고;

	public string v간선도로유형;

	public decimal v소구간수;

	public decimal v구간총시간합계 = default(decimal);

	public decimal v구간길이합계 = default(decimal);

	public decimal v전체구간통행속도 = default(decimal);

	public string v전체구간서비스수준;

	public decimal v분석시간;

	public bool v중앙버스전용차로유무;

	public List<신호교차로데이터처리> m신호교차로데이터처리_lt;

	public List<List<string>> m접근로선택_lt;

	public List<일반신호데이터> m신호데이터_lt;

	public List<중앙버스신호데이터> m중앙버스신호데이터_lt;

	public List<구간데이터> m구간데이터_lt;

	public void 분석()
	{
		foreach (구간데이터 item in m구간데이터_lt)
		{
			노변마찰정도(item);
			순행시간산정(item);
			int num = 0;
			foreach (일반신호데이터 item2 in m신호데이터_lt)
			{
				중앙버스신호데이터 중앙버스 = null;
				if (item.v구간코드 == item2.v교차로코드)
				{
					if (v중앙버스전용차로유무)
					{
						중앙버스 = m중앙버스신호데이터_lt[num];
						중앙버스순행시간산정(item, 중앙버스);
					}
					연동계수산출(item2, 중앙버스);
					단일로횡단신호보정계수(item, item2);
					차량당평균제어지체산정(item2, 중앙버스);
					구간통행속도산정(item, item2, 중앙버스);
				}
				num++;
			}
		}
		전체구간통행속도산정();
	}

	public void 노변마찰정도(구간데이터 _구간)
	{
		string 도로유형 = v간선도로유형;
		decimal num = default(decimal);
		decimal num2 = default(decimal);
		string empty = string.Empty;
		string empty2 = string.Empty;
		for (int i = 0; (decimal)i < v소구간수; i++)
		{
			num = _구간.v길이당버스정류장수;
			num2 = _구간.v길이당진출입로수;
			empty = Tbl도시및교외간선도로_노변마찰정도(도로유형, num);
			empty2 = Tbl도시및교외간선도로_노변마찰정도2(도로유형, num2);
			if (empty.Equals(empty2))
			{
				_구간.v노변마찰정도 = empty;
			}
			else if (empty.Equals("소"))
			{
				_구간.v노변마찰정도 = empty;
			}
			else
			{
				_구간.v노변마찰정도 = empty2;
			}
		}
	}

	private string Tbl도시및교외간선도로_노변마찰정도(string 도로유형, decimal 길이당버스정류장수)
	{
		string result = string.Empty;
		switch (도로유형)
		{
		case "유형1":
			if (길이당버스정류장수 > 2m)
			{
				result = "대";
			}
			else if (길이당버스정류장수 <= 2m)
			{
				result = "소";
			}
			break;
		case "유형2":
			if (길이당버스정류장수 > 2m)
			{
				result = "대";
			}
			else if (길이당버스정류장수 <= 2m)
			{
				result = "소";
			}
			break;
		case "유형3":
			if (길이당버스정류장수 > 2m)
			{
				result = "대";
			}
			else if (길이당버스정류장수 <= 2m)
			{
				result = "소";
			}
			break;
		}
		return result;
	}

	private string Tbl도시및교외간선도로_노변마찰정도2(string 도로유형, decimal 길이당진출입로수)
	{
		string result = string.Empty;
		switch (도로유형)
		{
		case "유형1":
			if (길이당진출입로수 > 2m)
			{
				result = "대";
			}
			else if (길이당진출입로수 <= 2m)
			{
				result = "소";
			}
			break;
		case "유형2":
			if (길이당진출입로수 > 3m)
			{
				result = "대";
			}
			else if (길이당진출입로수 <= 3m)
			{
				result = "소";
			}
			break;
		case "유형3":
			if (길이당진출입로수 > 4m)
			{
				result = "대";
			}
			else if (길이당진출입로수 <= 4m)
			{
				result = "소";
			}
			break;
		}
		return result;
	}

	private void 순행시간산정(구간데이터 _구간)
	{
		_구간.v길이당순행시간 = 길이당순행시간테이블(v간선도로유형, _구간.v노변마찰정도, _구간.v구간길이);
		_구간.v구간순행시간 = Math.Round(_구간.v길이당순행시간 * _구간.v구간길이, 2);
	}

	private decimal 길이당순행시간테이블(string 간선도로유형, string 노변마찰정도, decimal 구간길이)
	{
		decimal num = default(decimal);
		return Km당구간순행시간(간선도로유형, 노변마찰정도, 구간길이);
	}

	private void 연동계수산출(일반신호데이터 _신호, 중앙버스신호데이터 _중앙버스)
	{
		if (_신호.voffset == 0m && _신호.v직진차로군연동계수 == 1m)
		{
			_신호.v직진차로군연동계수 = 1m;
		}
		else if (_신호.voffset == 0m && _신호.v직진차로군연동계수 == 0m)
		{
			_신호.v직진차로군연동계수 = 1m;
		}
		else if (_신호.voffset != 0m && _신호.v직진차로군연동계수 == 0m)
		{
			_신호.v직진차로군연동계수 = 연동계수산출(_신호.v접근로옵셋편의율, _신호.v직진차로군녹색시간비);
		}
		if (v중앙버스전용차로유무)
		{
			if (_중앙버스 == null)
			{
				throw new Exception("중앙버스전용 데이터 NULL 값입니다. 중앙버스전용데이터를 다시 확인 하시기 바랍니다.(함수명: 연동계수산출)");
			}
			if (_중앙버스.v중앙버스_offset == 0m && _중앙버스.v중앙버스_직진차로군연동계수 == 1m)
			{
				_중앙버스.v중앙버스_직진차로군연동계수 = 1m;
			}
			else if (_중앙버스.v중앙버스_offset == 0m && _중앙버스.v중앙버스_직진차로군연동계수 == 0m)
			{
				_중앙버스.v중앙버스_직진차로군연동계수 = 1m;
			}
			else if (_중앙버스.v중앙버스_offset != 0m && _중앙버스.v중앙버스_직진차로군연동계수 == 0m)
			{
				_중앙버스.v중앙버스_직진차로군연동계수 = 연동계수산출(_중앙버스.v중앙버스_옵셋편의율, _중앙버스.v중앙버스_직진차로군녹색시간비);
			}
		}
	}

	private decimal 연동계수산출(decimal 옵셋편의율, decimal 녹색시간비율)
	{
		decimal num = default(decimal);
		decimal[,] array = new decimal[11, 11]
		{
			{
				1.22m, 1.04m, 0.86m, 0.76m, 0.71m, 0.71m, 0.73m, 0.78m, 0.86m, 1.06m,
				1.26m
			},
			{
				0.68m, 0.62m, 0.56m, 0.54m, 0.55m, 0.58m, 0.64m, 0.72m, 0.81m, 0.92m,
				1.03m
			},
			{
				1.27m, 1.04m, 0.81m, 0.59m, 0.55m, 0.58m, 0.64m, 0.72m, 0.81m, 0.92m,
				1.03m
			},
			{
				0.97m, 1.04m, 1.11m, 0.98m, 0.77m, 0.58m, 0.64m, 0.72m, 0.81m, 0.92m,
				1.03m
			},
			{
				0.97m, 1.04m, 1.11m, 1.2m, 1.14m, 0.94m, 0.73m, 0.72m, 0.81m, 0.92m,
				1.03m
			},
			{
				0.97m, 1.04m, 1.11m, 1.2m, 1.31m, 1.3m, 1.09m, 0.83m, 0.81m, 0.92m,
				1.03m
			},
			{
				0.97m, 1.04m, 1.11m, 1.2m, 1.31m, 1.43m, 1.47m, 1.22m, 0.81m, 0.92m,
				1.03m
			},
			{
				0.97m, 1.04m, 1.11m, 1.2m, 1.31m, 1.43m, 1.56m, 1.63m, 1.27m, 0.92m,
				0.57m
			},
			{
				0.97m, 1.04m, 1.11m, 1.2m, 1.31m, 1.43m, 1.47m, 1.58m, 1.76m, 1m,
				0.24m
			},
			{
				0.97m, 1.04m, 1.11m, 1.15m, 1.08m, 1.06m, 1.09m, 1.17m, 1.32m, 1.59m,
				1.86m
			},
			{
				1.05m, 1.03m, 1.01m, 0.89m, 0.8m, 0.74m, 0.71m, 0.71m, 0.81m, 1.08m,
				1.35m
			}
		};
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		decimal x = default(decimal);
		decimal x2 = default(decimal);
		decimal x3 = default(decimal);
		decimal x4 = default(decimal);
		if (녹색시간비율 < 0.1m)
		{
			num2 = 0;
			num3 = 1;
			x = default(decimal);
			x2 = 0.1m;
		}
		else if (녹색시간비율 >= 0.1m && 녹색시간비율 < 0.2m)
		{
			num2 = 1;
			num3 = 2;
			x = 0.1m;
			x2 = 0.2m;
		}
		else if (녹색시간비율 >= 0.2m && 녹색시간비율 < 0.3m)
		{
			num2 = 2;
			num3 = 3;
			x = 0.2m;
			x2 = 0.3m;
		}
		else if (녹색시간비율 >= 0.3m && 녹색시간비율 < 0.4m)
		{
			num2 = 3;
			num3 = 4;
			x = 0.3m;
			x2 = 0.4m;
		}
		else if (녹색시간비율 >= 0.4m && 녹색시간비율 < 0.5m)
		{
			num2 = 4;
			num3 = 5;
			x = 0.4m;
			x2 = 0.5m;
		}
		else if (녹색시간비율 >= 0.5m && 녹색시간비율 < 0.6m)
		{
			num2 = 5;
			num3 = 6;
			x = 0.5m;
			x2 = 0.6m;
		}
		else if (녹색시간비율 >= 0.6m && 녹색시간비율 < 0.7m)
		{
			num2 = 6;
			num3 = 7;
			x = 0.6m;
			x2 = 0.7m;
		}
		else if (녹색시간비율 >= 0.7m && 녹색시간비율 < 0.8m)
		{
			num2 = 7;
			num3 = 8;
			x = 0.7m;
			x2 = 0.8m;
		}
		else if (녹색시간비율 >= 0.8m && 녹색시간비율 < 0.9m)
		{
			num2 = 8;
			num3 = 9;
			x = 0.8m;
			x2 = 0.9m;
		}
		else if (녹색시간비율 >= 0.9m)
		{
			num2 = 9;
			num3 = 10;
			x = 0.9m;
			x2 = 1m;
		}
		if (옵셋편의율 < 0.1m)
		{
			num4 = 0;
			num5 = 1;
			x3 = default(decimal);
			x4 = 0.1m;
		}
		else if (옵셋편의율 >= 0.1m && 옵셋편의율 < 0.2m)
		{
			num4 = 1;
			num5 = 2;
			x3 = 0.1m;
			x4 = 0.2m;
		}
		else if (옵셋편의율 >= 0.2m && 옵셋편의율 < 0.3m)
		{
			num4 = 2;
			num5 = 3;
			x3 = 0.2m;
			x4 = 0.3m;
		}
		else if (옵셋편의율 >= 0.3m && 옵셋편의율 < 0.4m)
		{
			num4 = 3;
			num5 = 4;
			x3 = 0.3m;
			x4 = 0.4m;
		}
		else if (옵셋편의율 >= 0.4m && 옵셋편의율 < 0.5m)
		{
			num4 = 4;
			num5 = 5;
			x3 = 0.4m;
			x4 = 0.5m;
		}
		else if (옵셋편의율 >= 0.5m && 옵셋편의율 < 0.6m)
		{
			num4 = 5;
			num5 = 6;
			x3 = 0.5m;
			x4 = 0.6m;
		}
		else if (옵셋편의율 >= 0.6m && 옵셋편의율 < 0.7m)
		{
			num4 = 6;
			num5 = 7;
			x3 = 0.6m;
			x4 = 0.7m;
		}
		else if (옵셋편의율 >= 0.7m && 옵셋편의율 < 0.8m)
		{
			num4 = 7;
			num5 = 8;
			x3 = 0.7m;
			x4 = 0.8m;
		}
		else if (옵셋편의율 >= 0.8m && 옵셋편의율 < 0.9m)
		{
			num4 = 8;
			num5 = 9;
			x3 = 0.8m;
			x4 = 0.9m;
		}
		else if (옵셋편의율 >= 0.9m)
		{
			num4 = 9;
			num5 = 10;
			x3 = 0.9m;
			x4 = 1m;
		}
		decimal y = array[num4, num2];
		decimal y2 = array[num4, num3];
		decimal y3 = array[num5, num2];
		decimal y4 = array[num5, num3];
		decimal y5 = 보간법(x, x2, 녹색시간비율, y, y2);
		decimal y6 = 보간법(x, x2, 녹색시간비율, y3, y4);
		return 보간법(x3, x4, 옵셋편의율, y5, y6);
	}

	private decimal 보간법(decimal X1, decimal X2, decimal X3, decimal Y1, decimal Y2)
	{
		return Math.Round(Y1 + (Y2 - Y1) * (X3 - X1) / (X2 - X1), 2);
	}

	private void 단일로횡단신호보정계수(구간데이터 _구간, 일반신호데이터 _신호)
	{
		decimal v단일로횡단신호보정계수 = default(decimal);
		switch (_구간.v구간신호횡단보도연동여부)
		{
		case 간선도로신호횡단보도연동여부.연동:
			if (_구간.v구간신호횡단보도수 == 0m)
			{
				v단일로횡단신호보정계수 = 1m;
			}
			else if (_구간.v구간신호횡단보도수 == 1m)
			{
				v단일로횡단신호보정계수 = 1.1m;
			}
			else if (_구간.v구간신호횡단보도수 >= 2m)
			{
				v단일로횡단신호보정계수 = 1.2m;
			}
			break;
		case 간선도로신호횡단보도연동여부.비연동:
			if (_구간.v구간신호횡단보도수 == 0m)
			{
				v단일로횡단신호보정계수 = 1m;
			}
			else if (_구간.v구간신호횡단보도수 == 1m)
			{
				v단일로횡단신호보정계수 = 1m;
			}
			else if (_구간.v구간신호횡단보도수 >= 2m)
			{
				v단일로횡단신호보정계수 = 1.1m;
			}
			break;
		}
		_신호.v단일로횡단신호보정계수 = v단일로횡단신호보정계수;
	}

	private void 차량당평균제어지체산정(일반신호데이터 _신호, 중앙버스신호데이터 _중앙버스)
	{
		if (_신호.v신호제어유형 == 간선도로신호제어유형.감응신호제어 || _신호.v신호제어유형 == 간선도로신호제어유형.반감응신호제어_주도로 || _신호.v신호제어유형 == 간선도로신호제어유형.반감응신호제어_부도로)
		{
			_신호.v직진차로군연동계수 = 감응신호연동계수테이블(_신호.v신호제어유형, _신호.v도착형태, _신호.v직진차로군포화도);
		}
		if (_신호.v직진차로군연동계수 == 0m)
		{
			_신호.v직진차로군연동계수 = 고정신호연동계수테이블(_신호.v신호제어유형, _신호.v접근로옵셋편의율, _신호.v직진차로군녹색시간비);
		}
		_신호.v차량당평균제어지체 = 차량당평균제어지체(_신호.v직진차로군균일지체, _신호.v직진차로군연동계수, _신호.v단일로횡단신호보정계수, _신호.v직진차로군증분지체, _신호.v직진차로군추가지체);
		_신호.v직진차로군서비스수준 = 교차로서비스수준(_신호.v차량당평균제어지체);
		if (v중앙버스전용차로유무)
		{
			if (_중앙버스 == null)
			{
				throw new Exception("중앙버스전용 데이터 NULL 값입니다. 중앙버스전용데이터를 다시 확인 하시기 바랍니다.(함수명: 차량당평균제어지체산정)");
			}
			_중앙버스.v중앙버스_차량당평균제어지체 = 차량당평균제어지체(_중앙버스.v중앙버스_직진차로군균일지체, _중앙버스.v중앙버스_직진차로군연동계수, _신호.v단일로횡단신호보정계수, _중앙버스.v중앙버스_직진차로군증분지체, _중앙버스.v중앙버스_직진차로군추가지체);
			_중앙버스.v중앙버스_직진차로군서비스수준 = 교차로서비스수준(_중앙버스.v중앙버스_차량당평균제어지체);
		}
	}

	private decimal 감응신호연동계수테이블(간선도로신호제어유형 _신호제어유형, 간선도로구간도착형태 _도착형태, decimal _포화도)
	{
		decimal num = default(decimal);
		if (_도착형태 == 간선도로구간도착형태.없음)
		{
			throw new Exception("[신호제어유형]이 감응식 또는 반감응식인 경우, [도착형태]를 반드시 선택하시기 바랍니다.(함수명:감응신호연동계수테이블)");
		}
		string 도착형태 = string.Empty;
		switch (_도착형태)
		{
		case 간선도로구간도착형태.도착형태1:
			도착형태 = "도착형태1";
			break;
		case 간선도로구간도착형태.도착형태2:
			도착형태 = "도착형태2";
			break;
		case 간선도로구간도착형태.도착형태3:
			도착형태 = "도착형태3";
			break;
		case 간선도로구간도착형태.도착형태4:
			도착형태 = "도착형태4";
			break;
		case 간선도로구간도착형태.도착형태5:
			도착형태 = "도착형태5";
			break;
		}
		switch (_신호제어유형)
		{
		case 간선도로신호제어유형.감응신호제어:
			num = 감응신호연동계수("감응신호제어", 도착형태, _포화도);
			break;
		case 간선도로신호제어유형.반감응신호제어_주도로:
			num = 감응신호연동계수("반감응신호제어(주도로)", 도착형태, _포화도);
			break;
		case 간선도로신호제어유형.반감응신호제어_부도로:
			num = 감응신호연동계수("반감응신호제어(부도로)", 도착형태, _포화도);
			break;
		}
		string value = $"{num:f2}";
		return num = Convert.ToDecimal(value);
	}

	private decimal 고정신호연동계수테이블(간선도로신호제어유형 _신호제어유형, decimal _접근로옵셋편의율, decimal _직진차로군녹색시간비)
	{
		decimal num = default(decimal);
		if (_신호제어유형 == 간선도로신호제어유형.고정신호제어)
		{
			num = 고정신호연동계수(_접근로옵셋편의율, _직진차로군녹색시간비);
		}
		string value = $"{num:f2}";
		return num = Convert.ToDecimal(value);
	}

	private decimal 차량당평균제어지체(decimal _균일지체, decimal _연동계수, decimal _단일로횡단신호보정계수, decimal _증분지체, decimal _추가지체)
	{
		decimal num = default(decimal);
		return Math.Round(_균일지체 * _연동계수 * _단일로횡단신호보정계수 + _증분지체 + _추가지체, 2);
	}

	private void 구간통행속도산정(구간데이터 _구간, 일반신호데이터 _신호, 중앙버스신호데이터 _중앙버스)
	{
		_구간.v구간총시간 = Math.Round(_구간.v구간순행시간 + _신호.v차량당평균제어지체, 2);
		if (_구간.v구간총시간 == 0m)
		{
			throw new Exception("0으로 나눔 오류 : 구간총시간이 0입니다.(함수명: 구간통행속도산정)");
		}
		_구간.v구간일반통행속도 = Math.Round(3600m * _구간.v구간길이 / _구간.v구간총시간, 2);
		v구간길이합계 += _구간.v구간길이;
		v구간총시간합계 += _구간.v구간총시간;
		if (v중앙버스전용차로유무)
		{
			if (_중앙버스 == null)
			{
				throw new Exception("중앙버스전용 데이터 NULL 값입니다. 중앙버스전용데이터를 다시 확인 하시기 바랍니다.(함수명: 구간통행속도산정)");
			}
			_구간.v구간버스총시간 = Math.Round(_구간.v구간버스순행시간 + _중앙버스.v중앙버스_차량당평균제어지체, 2);
			if (_구간.v구간버스총시간 == 0m)
			{
				throw new Exception("0으로 나눔 오류 : 구간버스총시간이 0입니다.(함수명: 구간통행속도산정");
			}
			_구간.v구간버스통행속도 = Math.Round(3600m * _구간.v구간길이 / _구간.v구간버스총시간, 2);
			_구간.v구간평균통행속도 = 3600m * (_신호.v직진차로군교통량 + _중앙버스.v중앙버스_직진차로군교통량) * _구간.v구간길이 / (_신호.v직진차로군교통량 * _구간.v구간총시간 + _중앙버스.v중앙버스_직진차로군교통량 * _구간.v구간버스총시간);
			_구간.v구간평균통행속도 = Math.Round(_구간.v구간평균통행속도, 2);
			_구간.v구간서비스수준 = 구간서비스수준_중앙차로있음(_구간.v구간평균통행속도);
		}
		else
		{
			_구간.v구간평균통행속도 = _구간.v구간일반통행속도;
			_구간.v구간서비스수준 = 구간서비스수준_중앙차로없음(v간선도로유형, _구간.v구간평균통행속도);
		}
	}

	private void 중앙버스순행시간산정(구간데이터 _구간, 중앙버스신호데이터 _중앙버스)
	{
		_구간.v길이당버스순행시간 = 길이당버스순행시간테이블(_중앙버스.v중앙버스_앞지르기유무, _구간.v길이당버스정류장수, _구간.v구간길이);
		_구간.v구간버스순행시간 = Math.Round(_구간.v길이당버스순행시간 * _구간.v구간길이, 2);
	}

	private decimal 길이당버스순행시간테이블(string 앞지르기_유무, decimal 정류장수, decimal 구간길이)
	{
		decimal num = default(decimal);
		return Km당버스순행시간(앞지르기_유무, 정류장수, 구간길이);
	}

	private void 전체구간통행속도산정()
	{
		if (v구간총시간합계 == 0m)
		{
			throw new Exception("0으로 나눔 오류 : 구간총시간합계가 0입니다. (함수명: 전체구간통행속도산정)");
		}
		if (v중앙버스전용차로유무)
		{
			decimal num = default(decimal);
			decimal num2 = default(decimal);
			for (int i = 0; (decimal)i < v소구간수; i++)
			{
				일반신호데이터 일반신호데이터2 = m신호데이터_lt[i];
				중앙버스신호데이터 중앙버스신호데이터2 = m중앙버스신호데이터_lt[i];
				구간데이터 구간데이터2 = m구간데이터_lt[i];
				num += (일반신호데이터2.v직진차로군교통량 + 중앙버스신호데이터2.v중앙버스_직진차로군교통량) * 구간데이터2.v구간길이;
				num2 += 일반신호데이터2.v직진차로군교통량 * 구간데이터2.v구간총시간 + 중앙버스신호데이터2.v중앙버스_직진차로군교통량 * 구간데이터2.v구간버스총시간;
			}
			v전체구간통행속도 = Math.Round(3600m * num / num2, 2);
			v전체구간서비스수준 = 구간서비스수준_중앙차로있음(v전체구간통행속도);
		}
		else
		{
			v전체구간통행속도 = Math.Round(3600m * v구간길이합계 / v구간총시간합계, 2);
			v전체구간서비스수준 = 구간서비스수준_중앙차로없음(v간선도로유형, v전체구간통행속도);
		}
	}

	public decimal Km당구간순행시간(string 도로유형, string 노변마찰, decimal 구간거리)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 순행시간 from 도시및교외간선도로_km당구간순행시간_표12_5 where 도로유형 = '" + 도로유형 + "' and 노변마찰 = '" + 노변마찰 + "' and 구간거리_초과 < " + 구간거리 + " and 구간거리_이하 >= " + 구간거리;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["순행시간"].ToString());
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

	public decimal Km당버스순행시간(string 앞지르기유무, decimal 정류장수, decimal 구간거리)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 순행시간 from 도시및교외간선도로_중앙버스전용차로_km당구간순행시간_표12_11 where 앞지르기차로유무 = '" + 앞지르기유무 + "' and 정류장수 = " + 정류장수 + " and 분석구간간격_초과 < " + 구간거리 + " and 분석구간간격_이하 >= " + 구간거리;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["순행시간"].ToString());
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

	public decimal 고정신호연동계수(decimal 옵셋편의율, decimal 녹색시간비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 고정신호연동계수 from 도시및교외간선도로_고정신호연동계수_보간법_표12_8 where 녹색시간비율 = " + 녹색시간비율 + " and 옵셋편의율 = " + 옵셋편의율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["고정신호연동계수"].ToString());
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

	public decimal 감응신호연동계수(string 신호제어유형, string 도착형태, decimal 포화도)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 연동계수 from 도시및교외간선도로_감응신호연동계수_표12_9 where 신호제어유형 = '" + 신호제어유형 + "' and 도착형태 = '" + 도착형태 + "' and 포화도_초과 < " + 포화도 + " and 포화도_이하 >= " + 포화도;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["연동계수"].ToString());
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

	public decimal 보행자횡단신호보정계수(decimal 횡단보도수, string 연동여부)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 보정계수 from 도시및교외간선도로_신호교차로간보행자횡단신호보정계수_표12_7 where 횡단보도수_이상 <= " + 횡단보도수 + " and 횡단보도수_미만 > " + 횡단보도수 + " and 연동여부 = '" + 연동여부 + "'";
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

	public string 교차로서비스수준(decimal 제어지체)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 신호교차로_서비스수준_표8_2 where 차량당제어지체_초과 < " + 제어지체 + " and 차량당제어지체_이하 >= " + 제어지체;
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

	public string 구간서비스수준_중앙차로없음(string 간선도로유형, decimal 평균통행속도)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 도시및교외간선도로_간선도로의평균통행속도별서비스수준_표12_1 where 간선도로유형 = '" + 간선도로유형 + "' and 평균통행속도_이상 <= " + 평균통행속도 + " and 평균통행속도_미만 > " + 평균통행속도;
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

	public string 구간서비스수준_중앙차로있음(decimal 평균통행속도)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select 서비스수준 from 도시및교외간선도로_중앙버스전용차로가설치된간선도로의서비스수준기준_표12_12 where 평균통행속도_이상 <= " + 평균통행속도 + " and 평균통행속도_미만 > " + 평균통행속도;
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
