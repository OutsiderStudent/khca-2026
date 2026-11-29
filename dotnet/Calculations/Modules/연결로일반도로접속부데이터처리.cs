using System;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;

namespace KHCM2019.연결로_일반도로접속부;

[Serializable]
public class 연결로일반도로접속부데이터처리
{
	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v분석파일종류;

	public object v기하구조;

	public string v교차로명;

	public string v조사자명;

	public object v조사일자;

	public string v분석자명;

	public object v분석일자;

	public decimal v분석시간대;

	public string v비고;

	public decimal v진행연장시간;

	public decimal v출발손실시간;

	public decimal v차량간평균거리;

	public decimal v교차로사이내부링크길이;

	public decimal v상류교차로차로군포화교통류율;

	public decimal v하류교차로차로군포화교통류율;

	public decimal v상류교차로차로군자유통행속도;

	public decimal v하류교차로차로군자유통행속도;

	public decimal v교차로1_EB_LT_교통량;

	public decimal v교차로1_EB_EXT_TH_교통량;

	public decimal v교차로1_EB_EXT_RT_교통량;

	public decimal v교차로1_WB_INT_LT_교통량;

	public decimal v교차로1_WB_INT_TH_교통량;

	public decimal v교차로1_WB_RT_교통량;

	public decimal v교차로1_NB_LT_교통량;

	public decimal v교차로1_NB_TH_교통량;

	public decimal v교차로1_NB_RT_교통량;

	public decimal v교차로1_NB_UT_교통량;

	public decimal v교차로1_SB_LT_교통량;

	public decimal v교차로1_SB_TH_교통량;

	public decimal v교차로1_SB_RT_교통량;

	public decimal v교차로1_SB_UT_교통량;

	public decimal v교차로2_EB_INT_LT_교통량;

	public decimal v교차로2_EB_INT_TH_교통량;

	public decimal v교차로2_EB_RT_교통량;

	public decimal v교차로2_WB_LT_교통량;

	public decimal v교차로2_WB_EXT_TH_교통량;

	public decimal v교차로2_WB_EXT_RT_교통량;

	public decimal v교차로2_NB_LT_교통량;

	public decimal v교차로2_NB_TH_교통량;

	public decimal v교차로2_NB_RT_교통량;

	public decimal v교차로2_NB_UT_교통량;

	public decimal v교차로2_SB_LT_교통량;

	public decimal v교차로2_SB_TH_교통량;

	public decimal v교차로2_SB_RT_교통량;

	public decimal v교차로2_SB_UT_교통량;

	public decimal v교차로1_EB_LT_평균제어지체;

	public decimal v교차로1_EB_EXT_TH_평균제어지체;

	public decimal v교차로1_EB_EXT_RT_평균제어지체;

	public decimal v교차로1_WB_INT_LT_평균제어지체;

	public decimal v교차로1_WB_INT_TH_평균제어지체;

	public decimal v교차로1_WB_RT_평균제어지체;

	public decimal v교차로1_NB_LT_평균제어지체;

	public decimal v교차로1_NB_TH_평균제어지체;

	public decimal v교차로1_NB_RT_평균제어지체;

	public decimal v교차로1_NB_UT_평균제어지체;

	public decimal v교차로1_SB_LT_평균제어지체;

	public decimal v교차로1_SB_TH_평균제어지체;

	public decimal v교차로1_SB_RT_평균제어지체;

	public decimal v교차로1_SB_UT_평균제어지체;

	public decimal v교차로2_EB_INT_LT_평균제어지체;

	public decimal v교차로2_EB_INT_TH_평균제어지체;

	public decimal v교차로2_EB_RT_평균제어지체;

	public decimal v교차로2_WB_LT_평균제어지체;

	public decimal v교차로2_WB_EXT_TH_평균제어지체;

	public decimal v교차로2_WB_EXT_RT_평균제어지체;

	public decimal v교차로2_NB_LT_평균제어지체;

	public decimal v교차로2_NB_TH_평균제어지체;

	public decimal v교차로2_NB_RT_평균제어지체;

	public decimal v교차로2_NB_UT_평균제어지체;

	public decimal v교차로2_SB_LT_평균제어지체;

	public decimal v교차로2_SB_TH_평균제어지체;

	public decimal v교차로2_SB_RT_평균제어지체;

	public decimal v교차로2_SB_UT_평균제어지체;

	public decimal vEB_EXT_TH_초기대기차량대수;

	public decimal vSB_LT_초기대기차량대수;

	public decimal vWB_EXT_TH_초기대기차량대수;

	public decimal vNB_LT_초기대기차량대수;

	public decimal vEB_EXT_TH_해당현시녹색시간;

	public decimal vSB_LT_해당현시녹색시간;

	public decimal vWB_EXT_TH_해당현시녹색시간;

	public decimal vNB_LT_해당현시녹색시간;

	public decimal vEB_INT_TH_중첩내부녹색시간;

	public decimal vWB_INT_TH_중첩내부녹색시간;

	public decimal vEB_INT_TH_포화차두시간;

	public decimal vWB_INT_TH_포화차두시간;

	public decimal vEB_EXT_TH_대기행렬길이_QL;

	public decimal vSB_LT_대기행렬길이_QL;

	public decimal vWB_EXT_TH_대기행렬길이_QL;

	public decimal vNB_LT_대기행렬길이_QL;

	public decimal vEB_EXT_TH_도착소요시간_t0;

	public decimal vSB_LT_도착소요시간_t0;

	public decimal vWB_EXT_TH_도착소요시간_t0;

	public decimal vNB_LT_도착소요시간_t0;

	public decimal vEB_EXT_TH_도달속도_UB;

	public decimal vSB_LT_도달속도_UB;

	public decimal vWB_EXT_TH_도달속도_UB;

	public decimal vNB_LT_도달속도_UB;

	public decimal vEB_EXT_TH_도착소요시간_t1;

	public decimal vSB_LT_도착소요시간_t1;

	public decimal vWB_EXT_TH_도착소요시간_t1;

	public decimal vNB_LT_도착소요시간_t1;

	public decimal vEB_EXT_TH_도달속도_UF;

	public decimal vSB_LT_도달속도_UF;

	public decimal vWB_EXT_TH_도달속도_UF;

	public decimal vNB_LT_도달속도_UF;

	public decimal vEB_EXT_TH_추가녹색손실시간반영여부;

	public decimal vSB_LT_추가녹색손실시간반영여부;

	public decimal vWB_EXT_TH_추가녹색손실시간반영여부;

	public decimal vNB_LT_추가녹색손실시간반영여부;

	public decimal vEB_EXT_TH_상류부추가녹색손실시간_LQ;

	public decimal vSB_LT_상류부추가녹색손실시간_LQ;

	public decimal vWB_EXT_TH_상류부추가녹색손실시간_LQ;

	public decimal vNB_LT_상류부추가녹색손실시간_LQ;

	public decimal vEB_EXT_TH_상류부보정된유효녹색시간;

	public decimal vSB_LT_상류부보정된유효녹색시간;

	public decimal vWB_EXT_TH_상류부보정된유효녹색시간;

	public decimal vNB_LT_상류부보정된유효녹색시간;

	public decimal vEB_INT_TH_하류부추가녹색손실시간_LDS;

	public decimal vWB_INT_TH_하류부추가녹색손실시간_LDS;

	public decimal vEB_INT_TH_하류부보정된유효녹색시간;

	public decimal vWB_INT_TH_하류부보정된유효녹색시간;

	public decimal vA_교통량;

	public decimal vB_교통량;

	public decimal vC_교통량;

	public decimal vD_교통량;

	public decimal vE_교통량;

	public decimal vF_교통량;

	public decimal vG_교통량;

	public decimal vH_교통량;

	public decimal vI_교통량;

	public decimal vJ_교통량;

	public decimal vK_교통량;

	public decimal vL_교통량;

	public decimal vM_교통량;

	public decimal vN_교통량;

	public decimal v전체기종점교통량;

	public decimal vA_평균제어지체;

	public decimal vB_평균제어지체;

	public decimal vC_평균제어지체;

	public decimal vD_평균제어지체;

	public decimal vE_평균제어지체;

	public decimal vF_평균제어지체;

	public decimal vG_평균제어지체;

	public decimal vH_평균제어지체;

	public decimal vI_평균제어지체;

	public decimal vJ_평균제어지체;

	public decimal vK_평균제어지체;

	public decimal vL_평균제어지체;

	public decimal vM_평균제어지체;

	public decimal vN_평균제어지체;

	public string vA_서비스수준;

	public string vB_서비스수준;

	public string vC_서비스수준;

	public string vD_서비스수준;

	public string vE_서비스수준;

	public string vF_서비스수준;

	public string vG_서비스수준;

	public string vH_서비스수준;

	public string vI_서비스수준;

	public string vJ_서비스수준;

	public string vK_서비스수준;

	public string vL_서비스수준;

	public string vM_서비스수준;

	public string vN_서비스수준;

	public decimal v연결로일반도로결합부지체;

	public string v연결로일반도로결합부서비스수준;

	public void 기종점교통량산출()
	{
		vA_교통량 = v교차로2_NB_LT_교통량 - v교차로2_NB_UT_교통량;
		vB_교통량 = v교차로2_NB_RT_교통량;
		vC_교통량 = v교차로1_SB_RT_교통량;
		vD_교통량 = v교차로1_SB_LT_교통량 - v교차로1_SB_UT_교통량;
		vE_교통량 = v교차로2_EB_INT_LT_교통량 - v교차로1_SB_UT_교통량;
		vF_교통량 = v교차로1_EB_EXT_RT_교통량;
		vG_교통량 = v교차로2_WB_EXT_RT_교통량;
		vH_교통량 = v교차로1_WB_INT_LT_교통량 - v교차로2_NB_UT_교통량;
		vI_교통량 = v교차로2_EB_INT_TH_교통량 - v교차로1_SB_LT_교통량 + v교차로2_NB_UT_교통량;
		vJ_교통량 = v교차로1_WB_INT_TH_교통량 - v교차로2_NB_LT_교통량 + v교차로2_NB_UT_교통량;
		vK_교통량 = v교차로2_NB_TH_교통량;
		vL_교통량 = v교차로1_SB_TH_교통량;
		vM_교통량 = v교차로2_NB_UT_교통량;
		vN_교통량 = v교차로1_SB_UT_교통량;
		v전체기종점교통량 = vA_교통량 + vB_교통량 + vC_교통량 + vD_교통량 + vE_교통량 + vF_교통량 + vG_교통량 + vH_교통량 + vI_교통량 + vJ_교통량 + vK_교통량 + vL_교통량 + vM_교통량 + vN_교통량;
	}

	public void 기종점평균제어지체산출()
	{
		vA_평균제어지체 = v교차로1_WB_INT_TH_평균제어지체 + v교차로2_NB_LT_평균제어지체;
		vB_평균제어지체 = v교차로2_NB_RT_평균제어지체;
		vC_평균제어지체 = v교차로1_SB_RT_평균제어지체;
		vD_평균제어지체 = v교차로1_SB_LT_평균제어지체 + v교차로2_EB_INT_TH_평균제어지체;
		vE_평균제어지체 = v교차로1_EB_EXT_TH_평균제어지체 + v교차로2_EB_INT_LT_평균제어지체;
		vF_평균제어지체 = v교차로1_EB_EXT_RT_평균제어지체;
		vG_평균제어지체 = v교차로2_WB_EXT_RT_평균제어지체;
		vH_평균제어지체 = v교차로1_WB_INT_LT_평균제어지체 + v교차로2_WB_EXT_TH_평균제어지체;
		vI_평균제어지체 = v교차로1_EB_EXT_TH_평균제어지체 + v교차로2_EB_INT_TH_평균제어지체;
		vJ_평균제어지체 = v교차로1_WB_INT_TH_평균제어지체 + v교차로2_WB_EXT_TH_평균제어지체;
		vK_평균제어지체 = v교차로2_NB_TH_평균제어지체;
		vL_평균제어지체 = v교차로1_SB_TH_평균제어지체;
		vM_평균제어지체 = v교차로2_NB_UT_평균제어지체;
		vN_평균제어지체 = v교차로1_SB_UT_평균제어지체;
	}

	public void 기종점별서비스수준산출()
	{
		vA_서비스수준 = 서비스수준(vA_평균제어지체);
		vB_서비스수준 = 서비스수준(vB_평균제어지체);
		vC_서비스수준 = 서비스수준(vC_평균제어지체);
		vD_서비스수준 = 서비스수준(vD_평균제어지체);
		vE_서비스수준 = 서비스수준(vE_평균제어지체);
		vF_서비스수준 = 서비스수준(vF_평균제어지체);
		vG_서비스수준 = 서비스수준(vG_평균제어지체);
		vH_서비스수준 = 서비스수준(vH_평균제어지체);
		vI_서비스수준 = 서비스수준(vI_평균제어지체);
		vJ_서비스수준 = 서비스수준(vJ_평균제어지체);
		vK_서비스수준 = 서비스수준(vK_평균제어지체);
		vL_서비스수준 = 서비스수준(vL_평균제어지체);
		vM_서비스수준 = 서비스수준(vM_평균제어지체);
		vN_서비스수준 = 서비스수준(vN_평균제어지체);
	}

	public void 연결로전체서비스수준산출()
	{
		v연결로일반도로결합부지체 = ((vA_교통량 + vB_교통량 + vC_교통량 + vD_교통량 + vE_교통량 + vF_교통량 + vG_교통량 + vH_교통량 + vI_교통량 + vJ_교통량 + vK_교통량 + vL_교통량 + vM_교통량 + vN_교통량 == 0m) ? 0m : ((vA_교통량 * vA_평균제어지체 + vB_교통량 * vB_평균제어지체 + vC_교통량 * vC_평균제어지체 + vD_교통량 * vD_평균제어지체 + vE_교통량 * vE_평균제어지체 + vF_교통량 * vF_평균제어지체 + vG_교통량 * vG_평균제어지체 + vH_교통량 * vH_평균제어지체 + vI_교통량 * vI_평균제어지체 + vJ_교통량 * vJ_평균제어지체 + vK_교통량 * vK_평균제어지체 + vL_교통량 * vL_평균제어지체 + vM_교통량 * vM_평균제어지체 + vN_교통량 * vN_평균제어지체) / (vA_교통량 + vB_교통량 + vC_교통량 + vD_교통량 + vE_교통량 + vF_교통량 + vG_교통량 + vH_교통량 + vI_교통량 + vJ_교통량 + vK_교통량 + vL_교통량 + vM_교통량 + vN_교통량)));
		v연결로일반도로결합부지체 = Math.Round(v연결로일반도로결합부지체, 2);
		v연결로일반도로결합부서비스수준 = 서비스수준(v연결로일반도로결합부지체);
	}

	public string 서비스수준(decimal 평균제어지체)
	{
		string result = "";
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "select 서비스수준 from 연결로일반도로결합부_다이아몬드형인터체인지의서비스수준기준_표9_1 where 차량당제어지체_초과 < " + 평균제어지체 + " and 차량당제어지체_이하 >= " + 평균제어지체;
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
