using System;

namespace KHCM2019.도시및교외간선도로;

[Serializable]
public class 구간데이터
{
	public int v구간코드;

	public decimal v구간길이;

	public decimal v구간편도차로수;

	public decimal v구간자유속도;

	public decimal v구간신호횡단보도수;

	public 간선도로신호횡단보도연동여부 v구간신호횡단보도연동여부;

	public decimal v길이당버스정류장수;

	public decimal v길이당진출입로수;

	public string v노변마찰정도;

	public decimal v길이당순행시간;

	public decimal v구간순행시간;

	public decimal v길이당버스순행시간;

	public decimal v구간버스순행시간;

	public decimal v구간총시간;

	public decimal v구간버스총시간;

	public decimal v구간일반통행속도;

	public decimal v구간버스통행속도;

	public decimal v구간평균통행속도;

	public string v구간서비스수준;
}
