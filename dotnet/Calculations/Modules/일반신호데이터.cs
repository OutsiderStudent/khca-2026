using System;

namespace KHCM2019.도시및교외간선도로;

[Serializable]
public class 일반신호데이터
{
	public int v교차로코드;

	public string v교차로명;

	public string vActivite접근로명;

	public decimal voffset;

	public decimal v직진차로군녹색시간비;

	public decimal v접근로옵셋편의율;

	public decimal v직진차로군교통량;

	public decimal v직진차로군용량;

	public decimal v직진차로군포화도;

	public decimal v직진차로군균일지체;

	public decimal v직진차로군증분지체;

	public decimal v직진차로군추가지체;

	public 간선도로신호제어유형 v신호제어유형;

	public 간선도로구간도착형태 v도착형태;

	public decimal v직진차로군연동계수;

	public decimal v단일로횡단신호보정계수;

	public string v직진차로군서비스수준;

	public decimal v차량당평균제어지체;
}
