using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Common;
using Microsoft.Data.Sqlite;
using Khcm.Calculations;

namespace KHCM2019.신호교차로;

[Serializable]
public class 신호교차로데이터처리
{
	private static string strDBCon => AnalysisStandards.ConnectionString;

	public string v분석파일종류;

	public object v교차로기하구조;

	public string v교차로명;

	public string v분석자명;

	public object v분석일자;

	public string v조사자명;

	public object v조사일자;

	public decimal v분석시간대;

	public string v비고;

	public string v가로명;

	public string v지점특성;

	public decimal v분석시간;

	public decimal v기본포화교통량;

	public decimal v우회전포화교통량;

	public decimal vPHF;

	public decimal v승용차환산계수;

	public decimal v출발지연시간;

	public decimal v진행연장시간;

	public decimal v중앙버스포화교통량;

	public string v강우강설;

	public bool[] v접근로활성 = new bool[8];

	public decimal v현시수;

	public bool[] v현시수활성 = new bool[7];

	public int[,] v일반현시1 = new int[8, 8];

	public int[,] v일반현시2 = new int[8, 8];

	public int[,] v일반현시3 = new int[8, 8];

	public int[,] v일반현시4 = new int[8, 8];

	public int[,] v일반현시5 = new int[8, 8];

	public int[,] v일반현시6 = new int[8, 8];

	public int[,] v일반현시7 = new int[8, 8];

	public bool[,] v버스현시1 = new bool[8, 4];

	public bool[,] v버스현시2 = new bool[8, 4];

	public bool[,] v버스현시3 = new bool[8, 4];

	public bool[,] v버스현시4 = new bool[8, 4];

	public bool[,] v버스현시5 = new bool[8, 4];

	public bool[,] v버스현시6 = new bool[8, 4];

	public bool[,] v버스현시7 = new bool[8, 4];

	public decimal[] v녹색시간 = new decimal[7];

	public decimal[] v황색시간 = new decimal[7];

	public decimal[] vAllRed = new decimal[7];

	public decimal[] v최소녹색시간 = new decimal[7];

	public decimal v주기;

	public 접근로데이터[] 접근로 = new 접근로데이터[8];

	public 접근로결과데이터[] 접근로결과 = new 접근로결과데이터[8];

	public decimal v날씨보정계수;

	public decimal v교차로교통량;

	public decimal v교차로평균제어지체;

	public string v교차로서비스수준;

	private void 현시리스트_set(List<int[,]> 일반현시L)
	{
		for (int i = 0; (decimal)i < v현시수; i++)
		{
			switch (i)
			{
			case 0:
				일반현시L.Add(v일반현시1);
				break;
			case 1:
				일반현시L.Add(v일반현시2);
				break;
			case 2:
				일반현시L.Add(v일반현시3);
				break;
			case 3:
				일반현시L.Add(v일반현시4);
				break;
			case 4:
				일반현시L.Add(v일반현시5);
				break;
			case 5:
				일반현시L.Add(v일반현시6);
				break;
			case 6:
				일반현시L.Add(v일반현시7);
				break;
			}
		}
	}

	public void 차로이용현황산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				접근로결과[i].v중앙버스전용직진차로수 = default(decimal);
				접근로결과[i].v중앙버스전용좌회전차로수 = default(decimal);
				접근로결과[i].v직진전용차로수 = default(decimal);
				접근로결과[i].v좌회전전용차로수 = default(decimal);
				접근로결과[i].v우회전전용차로수 = default(decimal);
				접근로결과[i].v좌회전전체차로수 = default(decimal);
				접근로결과[i].v직진전체차로수 = default(decimal);
				접근로결과[i].v우회전전체차로수 = default(decimal);
				접근로결과[i].v중앙버스전용좌회전보정교통량 = default(decimal);
				접근로결과[i].v중앙버스전용직진보정교통량 = default(decimal);
				접근로결과[i].v좌회전보정교통량 = default(decimal);
				접근로결과[i].v직진보정교통량 = default(decimal);
				접근로결과[i].v우회전보정교통량 = default(decimal);
				if (!v접근로활성[i])
				{
					continue;
				}
				for (int j = 0; (decimal)j < 접근로[i].v접근로전체차로수; j++)
				{
					if (접근로[i].v차로유형[j] == 3 || 접근로[i].v차로유형[j] == 5 || 접근로[i].v차로유형[j] == 8 || 접근로[i].v차로유형[j] == 9 || 접근로[i].v차로유형[j] == 11)
					{
						접근로결과[i].v좌회전전체차로수 += 1m;
					}
					if (접근로[i].v차로유형[j] == 4 || 접근로[i].v차로유형[j] == 6 || 접근로[i].v차로유형[j] == 8 || 접근로[i].v차로유형[j] == 9 || 접근로[i].v차로유형[j] == 10)
					{
						접근로결과[i].v직진전체차로수 += 1m;
					}
					if (접근로[i].v차로유형[j] == 7 || 접근로[i].v차로유형[j] == 9 || 접근로[i].v차로유형[j] == 10 || 접근로[i].v차로유형[j] == 11)
					{
						접근로결과[i].v우회전전체차로수 += 1m;
					}
					if (접근로[i].v차로유형[j] == 1)
					{
						접근로결과[i].v중앙버스전용좌회전차로수 += 1m;
					}
					else if (접근로[i].v차로유형[j] == 2)
					{
						접근로결과[i].v중앙버스전용직진차로수 += 1m;
					}
					else if (접근로[i].v차로유형[j] == 3 || 접근로[i].v차로유형[j] == 5)
					{
						접근로결과[i].v좌회전전용차로수 += 1m;
					}
					else if (접근로[i].v차로유형[j] == 6 || 접근로[i].v차로유형[j] == 4)
					{
						접근로결과[i].v직진전용차로수 += 1m;
					}
					else if (접근로[i].v차로유형[j] == 7)
					{
						접근로결과[i].v우회전전용차로수 += 1m;
					}
				}
				if (접근로결과[i].v중앙버스전용좌회전차로수 > 0m || 접근로결과[i].v중앙버스전용직진차로수 > 0m)
				{
					접근로[i].v접근로전체차로수 = 접근로[i].v접근로전체차로수 - 접근로결과[i].v중앙버스전용좌회전차로수 - 접근로결과[i].v중앙버스전용직진차로수;
				}
				bool flag = ((접근로결과[i].v좌회전전체차로수 > 0m) ? true : false);
				bool flag2 = ((접근로결과[i].v직진전체차로수 > 0m) ? true : false);
				decimal num = default(decimal);
				if (flag2)
				{
					num = 접근로결과[i].v직진전체차로수;
					if (!(접근로결과[i].v좌회전전체차로수 == 접근로결과[i].v좌회전전용차로수))
					{
						num += 접근로결과[i].v좌회전전용차로수;
					}
				}
				else if (flag)
				{
					num = 접근로결과[i].v좌회전전체차로수;
					num += 접근로결과[i].v우회전전용차로수;
				}
				else
				{
					num += 접근로결과[i].v우회전전체차로수;
				}
				if (num > 접근로[i].v접근로전체차로수)
				{
					num = 접근로[i].v접근로전체차로수;
				}
				접근로결과[i].v접근로분석차로수 = num;
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 차로이용현황산출)");
		}
	}

	public void 신호운영과좌회전차로구분()
	{
		for (int i = 0; i < 8; i++)
		{
			if (!v접근로활성[i])
			{
				continue;
			}
			if (접근로결과[i].v좌회전전체차로수 > 0m)
			{
				if (접근로[i].v비보호좌회전여부)
				{
					if ((접근로결과[i].v좌회전전체차로수 == 접근로결과[i].v좌회전전용차로수) ? true : false)
					{
						접근로결과[i].v좌회전형태case = "Case3";
					}
					else
					{
						접근로결과[i].v좌회전형태case = "Case6";
					}
				}
				else if (접근로결과[i].v좌회전전체차로수 == 접근로결과[i].v좌회전전용차로수)
				{
					if (접근로결과[i].v좌회전전체차로수 == 1m)
					{
						접근로결과[i].v좌회전형태case = "Case1";
					}
					else if (접근로결과[i].v좌회전전체차로수 > 1m)
					{
						접근로결과[i].v좌회전형태case = "Case2";
					}
					else
					{
						접근로결과[i].v좌회전형태case = "Case0";
					}
				}
				else if (접근로결과[i].v좌회전전체차로수 != 접근로결과[i].v좌회전전용차로수)
				{
					if (접근로결과[i].v좌회전전체차로수 == 1m)
					{
						접근로결과[i].v좌회전형태case = "Case4";
					}
					else if (접근로결과[i].v좌회전전체차로수 > 1m)
					{
						접근로결과[i].v좌회전형태case = "Case5";
					}
					else
					{
						접근로결과[i].v좌회전형태case = "Case0";
					}
				}
			}
			else
			{
				접근로결과[i].v좌회전형태case = "Case0";
			}
			if (접근로결과[i].v중앙버스전용좌회전차로수 > 0m)
			{
				if (!접근로[i].v비보호좌회전여부 && 접근로결과[i].v좌회전전용차로수 == 1m && 접근로결과[i].v좌회전전용차로수 == 접근로결과[i].v좌회전전용차로수)
				{
					if (접근로결과[i].v중앙버스전용좌회전차로수 == 1m && 접근로결과[i].v중앙버스전용직진차로수 == 1m)
					{
						접근로결과[i].v중앙버스좌회전형태case = "중앙버스Case1";
					}
				}
				else if (접근로결과[i].v좌회전전체차로수 == 0m && 접근로결과[i].v중앙버스전용좌회전차로수 == 1m && 접근로결과[i].v중앙버스전용직진차로수 == 1m)
				{
					접근로결과[i].v중앙버스좌회전형태case = "중앙버스Case3";
				}
			}
			else if (!접근로[i].v비보호좌회전여부 && 접근로결과[i].v좌회전전용차로수 == 접근로결과[i].v좌회전전용차로수)
			{
				if (!접근로[i].v비보호좌회전여부 && 접근로결과[i].v좌회전전용차로수 == 1m && 접근로결과[i].v좌회전전용차로수 == 접근로결과[i].v좌회전전용차로수 && 접근로결과[i].v중앙버스전용좌회전차로수 == 0m && 접근로결과[i].v중앙버스전용직진차로수 == 1m)
				{
					접근로결과[i].v중앙버스좌회전형태case = "중앙버스Case2";
				}
			}
			else if (접근로결과[i].v좌회전전체차로수 == 0m && 접근로결과[i].v직진전체차로수 > 0m && 접근로결과[i].v중앙버스전용좌회전차로수 == 0m && 접근로결과[i].v중앙버스전용직진차로수 == 1m)
			{
				접근로결과[i].v중앙버스좌회전형태case = "중앙버스Case4 ";
			}
		}
	}

	public void 보정교통량산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				bool flag = ((접근로결과[i].v좌회전전체차로수 > 0m) ? true : false);
				bool flag2 = ((접근로결과[i].v직진전체차로수 > 0m) ? true : false);
				bool flag3 = ((접근로결과[i].v우회전전체차로수 > 0m) ? true : false);
				if (flag)
				{
					if (접근로결과[i].v좌회전전용차로수 >= 2m)
					{
						접근로결과[i].v차로이용률계수_LT = 차로이용률계수(접근로결과[i].v좌회전전용차로수, 접근로[i].v좌회전교통량);
					}
					else
					{
						접근로결과[i].v차로이용률계수_LT = 1m;
					}
				}
				else
				{
					접근로결과[i].v차로이용률계수_LT = default(decimal);
				}
				if (flag2)
				{
					if (접근로결과[i].v직진전용차로수 > 0m)
					{
						접근로결과[i].v차로이용률계수_TH = 차로이용률계수(접근로결과[i].v직진전용차로수, 접근로[i].v직진교통량);
					}
					else
					{
						접근로결과[i].v차로이용률계수_TH = 1m;
					}
				}
				else
				{
					접근로결과[i].v차로이용률계수_TH = default(decimal);
				}
				if (flag3)
				{
					if (접근로결과[i].v우회전전용차로수 >= 2m)
					{
						접근로결과[i].v차로이용률계수_RT = 차로이용률계수(접근로결과[i].v우회전전용차로수, 접근로[i].v우회전교통량);
					}
					else
					{
						접근로결과[i].v차로이용률계수_RT = 1m;
					}
					if (활성접근로카운트() == 3)
					{
						접근로결과[i].vRTOR = 0.5m;
					}
					else
					{
						switch (우회전차로구분(i))
						{
						case "비도류화공용우회전":
							접근로결과[i].vRTOR = 0.5m;
							break;
						case "도류화공용우회전":
							접근로결과[i].vRTOR = 0.4m;
							break;
						case "비도류화전용우회전":
						case "도류화전용우회전":
							접근로결과[i].vRTOR = 1m;
							break;
						}
					}
				}
				else
				{
					접근로결과[i].v차로이용률계수_RT = default(decimal);
				}
				접근로결과[i].v중앙버스전용차로이용률계수_LT = 1m;
				접근로결과[i].v중앙버스전용차로이용률계수_TH = 1m;
				접근로결과[i].v중앙버스전용좌회전보정교통량 = 접근로[i].v중앙버스전용좌회전교통량 / vPHF * 접근로결과[i].v중앙버스전용차로이용률계수_LT;
				접근로결과[i].v중앙버스전용좌회전보정교통량 = Math.Round(접근로결과[i].v중앙버스전용좌회전보정교통량, 1);
				접근로결과[i].v중앙버스전용직진보정교통량 = 접근로[i].v중앙버스전용직진교통량 / vPHF * 접근로결과[i].v중앙버스전용차로이용률계수_TH;
				접근로결과[i].v중앙버스전용직진보정교통량 = Math.Round(접근로결과[i].v중앙버스전용직진보정교통량, 1);
				접근로결과[i].v좌회전보정교통량 = 접근로[i].v좌회전교통량 / vPHF * 접근로결과[i].v차로이용률계수_LT;
				접근로결과[i].v좌회전보정교통량 = Math.Round(접근로결과[i].v좌회전보정교통량, 1);
				접근로결과[i].v직진보정교통량 = 접근로[i].v직진교통량 / vPHF * 접근로결과[i].v차로이용률계수_TH;
				접근로결과[i].v직진보정교통량 = Math.Round(접근로결과[i].v직진보정교통량, 1);
				접근로결과[i].v우회전보정교통량 = 접근로[i].v우회전교통량 / vPHF * 접근로결과[i].vRTOR;
				접근로결과[i].v우회전보정교통량 = Math.Round(접근로결과[i].v우회전보정교통량, 1);
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 보정교통량산출)");
		}
	}

	public void 대향직진교통량산출()
	{
		try
		{
			List<int[,]> list = new List<int[,]>();
			현시리스트_set(list);
			for (int i = 0; i < 8; i++)
			{
				접근로결과[i].v대향직진교통량 = default(decimal);
				if (v접근로활성[i] && 접근로[i].v비보호좌회전여부)
				{
					for (int j = 0; j < list.Count; j++)
					{
						int[,] array = list[j];
						for (int k = 0; k < 8; k++)
						{
							if (array[k, 0] + array[k, 1] + array[k, 2] + array[k, 3] + array[k, 4] + array[k, 5] + array[k, 6] + array[k, 7] == 0 || i == k || (array[i, 0] != 2 && array[i, 1] != 2 && array[i, 2] != 2 && array[i, 3] != 2 && array[i, 4] != 2 && array[i, 5] != 2 && array[i, 6] != 2 && array[i, 7] != 2))
							{
								continue;
							}
							for (int l = 0; l < 접근로[k].v회전타입.Length; l++)
							{
								if (접근로[k].v회전타입[l].Equals("직진"))
								{
									접근로결과[i].v대향직진교통량 += 접근로결과[k].v직진보정교통량;
									break;
								}
							}
						}
					}
					if (접근로결과[i].v대향직진교통량 < 100m)
					{
						접근로결과[i].v비보호좌회전가능차량대수 = 비보호좌회전가능차량대수(100m);
						continue;
					}
					if (접근로결과[i].v대향직진교통량 > 1800m)
					{
						접근로결과[i].v비보호좌회전가능차량대수 = 비보호좌회전가능차량대수(1800m);
						continue;
					}
					decimal num = Math.Round(접근로결과[i].v대향직진교통량 - 비보호좌회전가능차량대수_LOW대향교통량(접근로결과[i].v대향직진교통량), 0);
					decimal num2 = Math.Round(접근로결과[i].v대향직진교통량 + 비보호좌회전가능차량대수_HIGH대향교통량(접근로결과[i].v대향직진교통량), 0);
					decimal num3 = Math.Round(접근로결과[i].v대향직진교통량, 0);
					decimal num4 = 비보호좌회전가능차량대수(num);
					decimal num5 = 비보호좌회전가능차량대수(num2);
					접근로결과[i].v비보호좌회전가능차량대수 = ((num2 == num) ? num4 : (num4 + (num3 - num) / (num2 - num) * (num5 - num4)));
					접근로결과[i].v비보호좌회전가능차량대수 = Math.Round(접근로결과[i].v비보호좌회전가능차량대수, 2);
				}
				else
				{
					접근로결과[i].v비보호좌회전가능차량대수 = default(decimal);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 대향직진교통량산출)");
		}
	}

	public void 유효녹색시간산출()
	{
		try
		{
			decimal[] array = new decimal[7];
			decimal[] array2 = new decimal[7];
			decimal[] array3 = new decimal[7];
			int[] array4 = new int[7];
			int[] array5 = new int[7];
			int[] array6 = new int[7];
			List<int[,]> list = new List<int[,]>();
			현시리스트_set(list);
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				접근로결과[i].v좌회전녹색시간 = default(decimal);
				접근로결과[i].v직진녹색시간 = default(decimal);
				접근로결과[i].v우회전녹색시간 = default(decimal);
				int num = ((i != 7) ? (i + 1) : 0);
				int num2 = 0;
				while (i != num)
				{
					if (v접근로활성[num])
					{
						for (int j = 0; j < list.Count; j++)
						{
							int[,] array7 = list[j];
							if (array7[i, num] != 0)
							{
								if (접근로[i].v회전타입[num2] == "좌회전")
								{
									array[j] += v녹색시간[j];
									array4[j]++;
								}
								if (접근로[i].v회전타입[num2] == "직진")
								{
									array2[j] += v녹색시간[j];
									array5[j]++;
								}
								if (접근로[i].v회전타입[num2] == "우회전")
								{
									array3[j] += v녹색시간[j];
									array6[j]++;
								}
							}
						}
						num2++;
					}
					num = ((num != 7) ? (num + 1) : 0);
				}
				접근로결과[i].v동시신호여부 = false;
				for (int k = 0; k < 7; k++)
				{
					if (array4[k] > 0 && array5[k] > 0)
					{
						접근로결과[i].v동시신호여부 = true;
					}
					접근로결과[i].v좌회전녹색시간 += array[k] / (decimal)((array4[k] == 0) ? 1 : array4[k]);
					array[k] = default(decimal);
					array4[k] = 0;
					접근로결과[i].v직진녹색시간 += array2[k] / (decimal)((array5[k] == 0) ? 1 : array5[k]);
					array2[k] = default(decimal);
					array5[k] = 0;
					접근로결과[i].v우회전녹색시간 += array3[k] / (decimal)((array6[k] == 0) ? 1 : array6[k]);
					array3[k] = default(decimal);
					array6[k] = 0;
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 유효녹색시간산출)");
		}
	}

	public void 버스유효녹색시간산출()
	{
		try
		{
			decimal[] array = new decimal[7];
			decimal[] array2 = new decimal[7];
			int[] array3 = new int[7];
			int[] array4 = new int[7];
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				접근로결과[i].v버스좌회전녹색시간 = default(decimal);
				접근로결과[i].v버스직진녹색시간 = default(decimal);
				int num = 0;
				int num2 = ((i != 7) ? (i + 1) : 0);
				for (int j = 0; j < 4; j++)
				{
					if (v버스현시1[i, j])
					{
						if (접근로[i].v회전타입[num] == "좌회전")
						{
							array[0] += v녹색시간[0];
							array3[0]++;
						}
						if (접근로[i].v회전타입[num] == "직진")
						{
							array2[0] += v녹색시간[0];
							array4[0]++;
						}
					}
					if (v버스현시2[i, j])
					{
						if (접근로[i].v회전타입[num] == "좌회전")
						{
							array[1] += v녹색시간[1];
							array3[1]++;
						}
						if (접근로[i].v회전타입[num] == "직진")
						{
							array2[1] += v녹색시간[1];
							array4[1]++;
						}
					}
					if (v버스현시3[i, j])
					{
						if (접근로[i].v회전타입[num] == "좌회전")
						{
							array[2] += v녹색시간[2];
							array3[2]++;
						}
						if (접근로[i].v회전타입[num] == "직진")
						{
							array2[2] += v녹색시간[2];
							array4[2]++;
						}
					}
					if (v버스현시4[i, j])
					{
						if (접근로[i].v회전타입[num] == "좌회전")
						{
							array[3] += v녹색시간[3];
							array3[3]++;
						}
						if (접근로[i].v회전타입[num] == "직진")
						{
							array2[3] += v녹색시간[3];
							array4[3]++;
						}
					}
					if (v버스현시5[i, j])
					{
						if (접근로[i].v회전타입[num] == "좌회전")
						{
							array[4] += v녹색시간[4];
							array3[4]++;
						}
						if (접근로[i].v회전타입[num] == "직진")
						{
							array2[4] += v녹색시간[4];
							array4[4]++;
						}
					}
					if (v버스현시6[i, j])
					{
						if (접근로[i].v회전타입[num] == "좌회전")
						{
							array[5] += v녹색시간[5];
							array3[5]++;
						}
						if (접근로[i].v회전타입[num] == "직진")
						{
							array2[5] += v녹색시간[5];
							array4[5]++;
						}
					}
					if (v버스현시7[i, j])
					{
						if (접근로[i].v회전타입[num] == "좌회전")
						{
							array[6] += v녹색시간[6];
							array3[6]++;
						}
						if (접근로[i].v회전타입[num] == "직진")
						{
							array2[6] += v녹색시간[6];
							array4[6]++;
						}
					}
					if (v접근로활성[num2])
					{
						num++;
					}
					num2 = ((num2 != 7) ? (num2 + 1) : 0);
				}
				for (int k = 0; k < 7; k++)
				{
					접근로결과[i].v버스좌회전녹색시간 += array[k] / (decimal)((array3[k] == 0) ? 1 : array3[k]);
					array[k] = default(decimal);
					array3[k] = 0;
					접근로결과[i].v버스직진녹색시간 += array2[k] / (decimal)((array4[k] == 0) ? 1 : array4[k]);
					array2[k] = default(decimal);
					array4[k] = 0;
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스유효녹색시간산출)");
		}
	}

	public void 좌회전직진환산계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					if (접근로결과[i].v좌회전형태case.Equals("Case1"))
					{
						접근로결과[i].v좌회전직진환산계수_E_l = 1m;
					}
					else if (접근로결과[i].v좌회전형태case.Equals("Case2"))
					{
						접근로결과[i].v좌회전직진환산계수_E_l = 1.05m;
					}
					else if (접근로결과[i].v좌회전형태case.Equals("Case3"))
					{
						접근로결과[i].v좌회전직진환산계수_E_l = 좌회전직진환산계수(i, 접근로결과[i].v좌회전형태case);
					}
					else if (접근로결과[i].v좌회전형태case.Equals("Case4"))
					{
						접근로결과[i].v좌회전직진환산계수_E_l = 1m;
					}
					else if (접근로결과[i].v좌회전형태case.Equals("Case5"))
					{
						접근로결과[i].v좌회전직진환산계수_E_l = 1.02m;
					}
					else if (접근로결과[i].v좌회전형태case.Equals("Case6"))
					{
						접근로결과[i].v좌회전직진환산계수_E_l = 좌회전직진환산계수(i, 접근로결과[i].v좌회전형태case);
					}
					else
					{
						접근로결과[i].v좌회전직진환산계수_E_l = 1m;
					}
				}
				else
				{
					접근로결과[i].v좌회전직진환산계수_E_l = 1m;
				}
				접근로결과[i].v좌회전직진환산계수_E_l = Math.Round(접근로결과[i].v좌회전직진환산계수_E_l, 2);
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 좌회전직진환산계수산출)");
		}
	}

	public void 좌회전곡선반경직진환산계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					접근로결과[i].v좌회전곡선반경영향_E_p = 좌회전곡선반경직진환산계수(접근로[i].v좌회전곡선반경);
					접근로결과[i].v중앙버스좌회전직진환산계수_E_B_l = 1m * 접근로결과[i].v좌회전곡선반경영향_E_p;
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 좌회전곡선반경직진환산계수산출)");
		}
	}

	public void 유턴비율좌회전직진환산계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i] && 접근로[i].v유턴교통량 != 0m)
				{
					decimal num = Math.Round(접근로[i].v유턴교통량 / (접근로[i].v유턴교통량 + 접근로[i].v좌회전교통량) * 100m, 2);
					decimal num2 = 접근로결과[i].v좌회전전체차로수;
					if (num2 > 2m)
					{
						num2 = 2m;
					}
					if (접근로[i].v유턴전용차로여부)
					{
						접근로결과[i].vU턴영향_E_u = 1m;
						continue;
					}
					if (num2 == 1m)
					{
						if (num >= 60m)
						{
							접근로결과[i].vU턴영향_E_u = 유턴비율좌회전직진환산계수1차로(60m);
						}
						else
						{
							decimal num3 = num - 유턴비율좌회전직진환산계수1차로_LOW유턴비율(num);
							decimal num4 = num + 유턴비율좌회전직진환산계수1차로_HIGH유턴비율(num);
							decimal num5 = num;
							decimal num6 = 유턴비율좌회전직진환산계수1차로(num3);
							decimal num7 = 유턴비율좌회전직진환산계수1차로(num4);
							접근로결과[i].vU턴영향_E_u = ((num4 == num3) ? num6 : (num6 + (num5 - num3) / (num4 - num3) * (num7 - num6)));
						}
					}
					else if (num2 == 2m)
					{
						if (num >= 30m)
						{
							접근로결과[i].vU턴영향_E_u = 유턴비율좌회전직진환산계수2차로(30m);
						}
						else
						{
							decimal num3 = num - 유턴비율좌회전직진환산계수2차로_LOW유턴비율(num);
							decimal num4 = num + 유턴비율좌회전직진환산계수2차로_HIGH유턴비율(num);
							decimal num5 = num;
							decimal num6 = 유턴비율좌회전직진환산계수2차로(num3);
							decimal num7 = 유턴비율좌회전직진환산계수2차로(num4);
							접근로결과[i].vU턴영향_E_u = ((num4 == num3) ? num6 : (num6 + (num5 - num3) / (num4 - num3) * (num7 - num6)));
						}
					}
					else if (num2 >= 3m)
					{
						throw new Exception("좌회전차로수가 분석대상을 벗어납니다. 2차로까지만 분석 가능합니다. (함수명:유턴비율좌회전직진환산계수산출");
					}
					접근로결과[i].vU턴영향_E_u = Math.Round(접근로결과[i].vU턴영향_E_u, 2);
				}
				else
				{
					접근로결과[i].vU턴영향_E_u = 1m;
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 유턴비율좌회전직진환산계수산출)");
		}
	}

	public void 좌회전종합직진환산계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i] && 접근로결과[i].v좌회전전체차로수 >= 1m)
				{
					접근로결과[i].v좌회전종합직진환산계수 = 접근로결과[i].v좌회전직진환산계수_E_l * 접근로결과[i].v좌회전곡선반경영향_E_p * 접근로결과[i].vU턴영향_E_u;
					접근로결과[i].v좌회전종합직진환산계수 = Math.Round(접근로결과[i].v좌회전종합직진환산계수, 2);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 좌회전종합직진환산계수산출)");
		}
	}

	public void 진출입차량에의한방해시간산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					접근로결과[i].v진출입로의영향_L_dw = 0.9m * 접근로[i].v진입교통량 + 1.4m * 접근로[i].v진출교통량;
					접근로결과[i].v진출입로의영향_L_dw = Math.Round(접근로결과[i].v진출입로의영향_L_dw, 0);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 진출입차량에의한방해시간산출)");
		}
	}

	public void 버스정차로인한방해시간산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					if (접근로[i].v버스베이유무)
					{
						접근로결과[i].v버스포화차두시간증분_T_b = 1.4m;
					}
					else
					{
						접근로결과[i].v버스포화차두시간증분_T_b = 버스정차에따른포화차두시간손실(v지점특성);
					}
					if (접근로[i].v버스정류장위치 >= 75m)
					{
						접근로결과[i].v버스정류장위치계수_L_b = default(decimal);
					}
					else
					{
						접근로결과[i].v버스정류장위치계수_L_b = Math.Round((75m - 접근로[i].v버스정류장위치) / 75m, 1);
					}
					접근로결과[i].v버스정류장정차영향_L_bb = 접근로[i].v버스정차대수 * 접근로결과[i].v버스포화차두시간증분_T_b * 접근로결과[i].v버스정류장위치계수_L_b;
				}
				접근로결과[i].v버스정류장정차영향_L_bb = Math.Round(접근로결과[i].v버스정류장정차영향_L_bb, 0);
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스정차로인한방해시간산출)");
		}
	}

	public void 주차활동으로인한방해시간산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					if (접근로[i].v노상주차유무)
					{
						접근로결과[i].v주차활동의영향_L_p = 360m + 18m * 접근로[i].v주차활동대수;
					}
					else
					{
						접근로결과[i].v주차활동의영향_L_p = default(decimal);
					}
				}
				접근로결과[i].v주차활동의영향_L_p = Math.Round(접근로결과[i].v주차활동의영향_L_p, 2);
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 주차활동으로인한방해시간산출)");
		}
	}

	public void 노변마찰총합산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					접근로결과[i].v노변마찰의영향_L_H = (접근로결과[i].v진출입로의영향_L_dw + 접근로결과[i].v버스정류장정차영향_L_bb + 접근로결과[i].v주차활동의영향_L_p) * (접근로결과[i].v우회전녹색시간 / v주기);
					접근로결과[i].v노변마찰의영향_L_H = Math.Round(접근로결과[i].v노변마찰의영향_L_H, 0);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 노변마찰총합산출)");
		}
	}

	public void 우회전횡단차단산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				접근로결과[i].v횡단보도신호시간비율f_c = 우회전금지횡단보도이용시간비율(접근로[i].v횡단보행자수);
				string text = 우회전차로구분(i);
				string text2 = text;
				if (text2 == "도류화공용우회전" || text2 == "도류화전용우회전")
				{
					접근로결과[i].v우회전횡단차단_fCGp = default(decimal);
					continue;
				}
				decimal num = default(decimal);
				num = Math.Round(접근로결과[i].v횡단보도신호시간비율f_c * 접근로[i].v보행신호시간, 2);
				if (num == 0m)
				{
					접근로결과[i].v우회전횡단차단_fCGp = default(decimal);
				}
				else
				{
					접근로결과[i].v우회전횡단차단_fCGp = num;
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 우회전횡단차단산출)");
		}
	}

	public void 우회전직진환산계수산출()
	{
		for (int i = 0; i < 8; i++)
		{
			if (!v접근로활성[i] || !(접근로결과[i].v우회전전체차로수 > 0m) || !(접근로결과[i].v직진전체차로수 > 0m))
			{
				continue;
			}
			if (!접근로[i].v우회전도류화여부)
			{
				if (접근로결과[i].v우회전전용차로수 == 0m)
				{
					if (접근로[i].v우회전기본포화교통량 == 0m)
					{
						throw new Exception("0으로 나눔 오류: 우회전기본포화교통량이 0입니다.(함수명:우회전직진환산계수)");
					}
					if (v주기 == 0m)
					{
						throw new Exception("0으로 나눔 오류: 주기가 0입니다.(함수명:우회전직진환산계수)");
					}
					if (접근로결과[i].v우회전보정교통량 == 0m)
					{
						throw new Exception("0으로 나눔 오류: 우회전보정교통량이 0입니다.(함수명:우회전직진환산계수)");
					}
					if (접근로결과[i].v직진전체차로수 == 0m)
					{
						throw new Exception("0으로 나눔 오류: 직진가능차로수가 0입니다.(함수명:우회전직진환산계수)");
					}
					decimal num = default(decimal);
					num = v기본포화교통량 / v우회전포화교통량 + 1m / 접근로결과[i].v우회전보정교통량 * (접근로결과[i].v우회전횡단차단_fCGp * v기본포화교통량 / v주기 + v기본포화교통량 * 접근로결과[i].v노변마찰의영향_L_H / 3600m - 3600m * 접근로결과[i].v직진보정교통량 / (v주기 * 접근로결과[i].v직진전체차로수 * 접근로결과[i].v우회전보정교통량));
					if (num < 1.16m)
					{
						접근로결과[i].v우회전직진환산계수_E_R = 1.16m;
					}
					else
					{
						접근로결과[i].v우회전직진환산계수_E_R = num;
					}
				}
				else
				{
					접근로결과[i].v우회전직진환산계수_E_R = 1m;
				}
			}
			else if (접근로결과[i].v우회전전용차로수 == 0m)
			{
				if (접근로결과[i].v우회전보정교통량 == 0m)
				{
					throw new Exception("0으로 나눔 오류: 우회전보정교통량이 0입니다.(함수명:우회전직진환산계수)");
				}
				decimal num2 = default(decimal);
				num2 = 1.16m + 접근로결과[i].v노변마찰의영향_L_H / (1.63m * 접근로결과[i].v우회전보정교통량);
				if (num2 < 1.16m)
				{
					접근로결과[i].v우회전직진환산계수_E_R = 1.16m;
				}
				else
				{
					접근로결과[i].v우회전직진환산계수_E_R = num2;
				}
			}
			else
			{
				접근로결과[i].v우회전직진환산계수_E_R = 1m;
			}
			접근로결과[i].v우회전직진환산계수_E_R = Math.Round(접근로결과[i].v우회전직진환산계수_E_R, 2);
		}
	}

	public void 공용좌회전차로VLF산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					bool flag = ((접근로결과[i].v좌회전전체차로수 > 0m) ? true : false);
					bool flag2 = ((접근로결과[i].v직진전체차로수 > 0m) ? true : false);
					if (flag && flag2 && 접근로결과[i].v좌회전전체차로수 > 0m)
					{
						접근로결과[i].vV_LF = V_LF(접근로결과[i].v좌회전형태case, v주기, 접근로결과[i].v접근로분석차로수, 접근로결과[i].v직진보정교통량, 접근로결과[i].v좌회전보정교통량);
					}
					접근로결과[i].vV_LF = Math.Round(접근로결과[i].vV_LF, 0);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 공용좌회전차로VLF산출)");
		}
	}

	public void 공용우회전차로VRF산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					bool flag = ((접근로결과[i].v직진전체차로수 > 0m) ? true : false);
					bool flag2 = ((접근로결과[i].v우회전전체차로수 > 0m) ? true : false);
					bool flag3 = !(접근로결과[i].v우회전전체차로수 == 접근로결과[i].v우회전전용차로수);
					if (flag2 && flag && flag3)
					{
						접근로결과[i].vV_RF = V_RF(접근로결과[i].v좌회전형태case, v주기, 접근로결과[i].v접근로분석차로수, 접근로결과[i].v직진보정교통량, 접근로결과[i].v우회전보정교통량);
					}
					접근로결과[i].vV_RF = Math.Round(접근로결과[i].vV_RF, 0);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 공용우회전차로VRF산출)");
		}
	}

	public void 공용좌회전차로VSTL산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				bool flag = ((접근로결과[i].v좌회전전체차로수 > 0m) ? true : false);
				bool flag2 = ((접근로결과[i].v우회전전체차로수 > 0m) ? true : false);
				bool flag3 = ((접근로결과[i].v직진전체차로수 > 0m) ? true : false);
				if (flag && flag3)
				{
					if (flag2 && 접근로결과[i].v좌회전전체차로수 < 1m)
					{
						접근로결과[i].vV_STL = V_STL(접근로결과[i].v접근로분석차로수, 접근로결과[i].v좌회전종합직진환산계수, 접근로결과[i].v좌회전보정교통량, 접근로결과[i].v직진보정교통량, 접근로결과[i].v노변마찰의영향_L_H);
					}
					if (접근로결과[i].v좌회전전체차로수 > 0m)
					{
						접근로결과[i].vV_STL = V_STL(접근로결과[i].v좌회전형태case, 접근로결과[i].v접근로분석차로수, 접근로결과[i].v좌회전종합직진환산계수, 접근로결과[i].v우회전직진환산계수_E_R, 접근로결과[i].v좌회전보정교통량, 접근로결과[i].v직진보정교통량, 접근로결과[i].v우회전보정교통량);
					}
					접근로결과[i].vV_STL = Math.Round(접근로결과[i].vV_STL, 0);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 공용좌회전차로VSTL산출)");
		}
	}

	public void 공용좌회전차로VSTR산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					bool flag = ((접근로결과[i].v직진전체차로수 > 0m) ? true : false);
					bool flag2 = ((접근로결과[i].v우회전전체차로수 > 0m) ? true : false);
					bool flag3 = !(접근로결과[i].v우회전전체차로수 == 접근로결과[i].v우회전전용차로수);
					if (flag2 && flag && flag3)
					{
						접근로결과[i].vV_STR = V_STR(접근로결과[i].v좌회전형태case, 접근로결과[i].v접근로분석차로수, 접근로결과[i].v좌회전종합직진환산계수, 접근로결과[i].v우회전직진환산계수_E_R, 접근로결과[i].v좌회전보정교통량, 접근로결과[i].v직진보정교통량, 접근로결과[i].v우회전보정교통량);
					}
					접근로결과[i].vV_STR = Math.Round(접근로결과[i].vV_STR, 0);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 공용좌회전차로VSTR산출)");
		}
	}

	public void 차로군분류()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					if (string.IsNullOrEmpty(접근로[i].v차로군분류))
					{
						bool 좌회전가능여부 = ((접근로결과[i].v좌회전전체차로수 > 0m) ? true : false);
						bool 직진가능여부 = ((접근로결과[i].v직진전체차로수 > 0m) ? true : false);
						bool 우회전가능여부 = ((접근로결과[i].v우회전전체차로수 > 0m) ? true : false);
						접근로[i].v차로군분류 = 차로군분류(접근로[i].v접근로전체차로수, 좌회전가능여부, 직진가능여부, 우회전가능여부, 접근로결과[i].v직진전용차로수, 접근로결과[i].vV_LF, 접근로결과[i].vV_RF, 접근로결과[i].vV_STL, 접근로결과[i].vV_STR, 접근로결과[i].v우회전보정교통량, 접근로결과[i].v좌회전보정교통량, 접근로결과[i].v직진보정교통량, 접근로결과[i].v좌회전전체차로수);
						접근로결과[i].v좌회전차로군분류 = 좌회전차로군분류(접근로[i].v차로군분류);
						접근로결과[i].v우회전차로군분류 = 우회전차로군분류(접근로[i].v차로군분류);
					}
					else
					{
						접근로[i].v차로군분류 = 접근로[i].v차로군분류.Replace('/', '_');
						접근로결과[i].v좌회전차로군분류 = 좌회전차로군분류(접근로[i].v차로군분류);
						접근로결과[i].v우회전차로군분류 = 우회전차로군분류(접근로[i].v차로군분류);
					}
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 차로군분류)");
		}
	}

	public void 회전교통량비산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				string v좌회전차로군분류 = 접근로결과[i].v좌회전차로군분류;
				string v우회전차로군분류 = 접근로결과[i].v우회전차로군분류;
				if (v좌회전차로군분류.Equals("공용"))
				{
					접근로결과[i].v차로군교통량_공용LT차로군 = 접근로결과[i].v직진보정교통량 - 접근로결과[i].vV_RF + 접근로결과[i].v좌회전보정교통량;
				}
				if (v우회전차로군분류.Equals("공용"))
				{
					접근로결과[i].v차로군교통량_공용RT차로군 = 접근로결과[i].v직진보정교통량 - 접근로결과[i].vV_LF + 접근로결과[i].v우회전보정교통량;
				}
				if (v좌회전차로군분류.Equals("실질"))
				{
					접근로결과[i].v차로군교통량_실질LT차로군 = 접근로결과[i].v좌회전보정교통량 + 접근로결과[i].vV_LF;
				}
				if (v우회전차로군분류.Equals("실질"))
				{
					접근로결과[i].v차로군교통량_실질RT차로군 = 접근로결과[i].v우회전보정교통량 + 접근로결과[i].vV_RF;
				}
				if (접근로[i].v차로군분류.Equals("좌_직") || 접근로[i].v차로군분류.Equals("좌_직_우") || 접근로[i].v차로군분류.Equals("직") || 접근로[i].v차로군분류.Equals("직_우"))
				{
					접근로결과[i].v차로군교통량_실질TH차로군 = 접근로결과[i].v직진보정교통량 - 접근로결과[i].vV_LF - 접근로결과[i].vV_RF;
				}
				if (접근로[i].v차로군분류.Equals("좌직우"))
				{
					접근로결과[i].v통합차로군 = 접근로결과[i].v직진보정교통량 + 접근로결과[i].v좌회전보정교통량 + 접근로결과[i].v우회전보정교통량;
				}
				else if (접근로[i].v차로군분류.Equals("좌우"))
				{
					접근로결과[i].v통합차로군 = 접근로결과[i].v좌회전보정교통량 + 접근로결과[i].v우회전보정교통량;
				}
				if (v좌회전차로군분류.Equals("공용"))
				{
					if (접근로결과[i].v차로군교통량_공용LT차로군 == 0m)
					{
						throw new Exception("0으로 나눔 오류 : 공용LT차로군교통량이 0입니다.(함수명 : 회전교통량비산출)");
					}
					접근로결과[i].v회전교통량비_P_LT = 접근로결과[i].v좌회전보정교통량 / 접근로결과[i].v차로군교통량_공용LT차로군;
				}
				else if (v좌회전차로군분류.Equals("실질"))
				{
					if (접근로결과[i].v차로군교통량_실질LT차로군 == 0m)
					{
						throw new Exception("0으로 나눔 오류 : 실질LT차로군교통량이 0입니다.(함수명 : 회전교통량비산출)");
					}
					접근로결과[i].v회전교통량비_P_L = 접근로결과[i].v좌회전보정교통량 / 접근로결과[i].v차로군교통량_실질LT차로군;
				}
				else if (v좌회전차로군분류.Equals("통합"))
				{
					if (접근로결과[i].v통합차로군 == 0m)
					{
						throw new Exception("0으로 나눔 오류 : 통합차로군교통량이 0입니다.(함수명 : 회전교통량비산출)");
					}
					접근로결과[i].v회전교통량비_P_LT = 접근로결과[i].v좌회전보정교통량 / 접근로결과[i].v통합차로군;
				}
				if (v우회전차로군분류.Equals("공용"))
				{
					if (접근로결과[i].v차로군교통량_공용RT차로군 == 0m)
					{
						throw new Exception("0으로 나눔 오류 : 공용RT차로군교통량이 0입니다.(함수명 : 회전교통량비산출)");
					}
					접근로결과[i].v회전교통량비_P_RT = 접근로결과[i].v우회전보정교통량 / 접근로결과[i].v차로군교통량_공용RT차로군;
				}
				else if (v우회전차로군분류.Equals("실질"))
				{
					if (접근로결과[i].v차로군교통량_실질RT차로군 == 0m)
					{
						throw new Exception("0으로 나눔 오류 : 실질RT차로군교통량이 0입니다.(함수명 : 회전교통량비산출)");
					}
					접근로결과[i].v회전교통량비_P_R = 접근로결과[i].v우회전보정교통량 / 접근로결과[i].v차로군교통량_실질RT차로군;
				}
				else if (v우회전차로군분류.Equals("통합"))
				{
					if (접근로결과[i].v통합차로군 == 0m)
					{
						throw new Exception("0으로 나눔 오류 : 통합차로군교통량이 0입니다.(함수명 : 회전교통량비산출)");
					}
					접근로결과[i].v회전교통량비_P_RT = 접근로결과[i].v우회전보정교통량 / 접근로결과[i].v통합차로군;
				}
				bool flag = ((접근로결과[i].v좌회전전체차로수 > 0m) ? true : false);
				bool flag2 = ((접근로결과[i].v직진전체차로수 > 0m) ? true : false);
				bool flag3 = ((접근로결과[i].v우회전전체차로수 > 0m) ? true : false);
				if (flag2)
				{
					if (!flag3)
					{
						if (접근로결과[i].v좌회전전용차로수 > 0m)
						{
							접근로결과[i].v3지_직진보정계수_f_TH = 직진보정계수(접근로결과[i].v노변마찰의영향_L_H, 접근로[i].v접근로전체차로수, 접근로결과[i].v좌회전전용차로수);
						}
						else if (v좌회전차로군분류.Equals("실질"))
						{
							접근로결과[i].v3지_직진보정계수_f_TH = 직진보정계수(접근로결과[i].v노변마찰의영향_L_H, 접근로[i].v접근로전체차로수, 접근로결과[i].v좌회전전체차로수);
						}
						else
						{
							접근로결과[i].v3지_직진보정계수_f_TH = 1m;
						}
					}
					else
					{
						접근로결과[i].v3지_직진보정계수_f_TH = 1m;
					}
				}
				if (활성접근로카운트() == 3)
				{
					if (flag)
					{
						if (!flag3)
						{
							decimal num = default(decimal);
							if (접근로결과[i].v좌회전전용차로수 > 0m)
							{
								if (접근로결과[i].v좌회전종합직진환산계수 == 0m)
								{
									throw new Exception("0으로 나눔 오류 : 종합좌회전직진환산계수가 0입니다.(함수명 : 회전교통량비산출)");
								}
								num = 1m / 접근로결과[i].v좌회전종합직진환산계수;
								접근로결과[i].v좌회전회전보정계수_f_LT = Math.Round(num, 2);
							}
							else if (v좌회전차로군분류.Equals("실질"))
							{
								num = 1m / (1m + 접근로결과[i].v회전교통량비_P_L * (접근로결과[i].v좌회전종합직진환산계수 - 1m));
								접근로결과[i].v좌회전회전보정계수_f_LT = Math.Round(num, 2);
							}
							else if (v좌회전차로군분류.Equals("공용"))
							{
								if (접근로결과[i].v좌회전보정교통량 == 0m)
								{
									throw new Exception("0으로 나눔 오류 : 좌회전보정교통량이 0입니다.(함수명 : 회전교통량비산출)");
								}
								num = 1m / (1m + 접근로결과[i].v회전교통량비_P_LT * (접근로결과[i].v좌회전종합직진환산계수 - 1m + 접근로결과[i].v노변마찰의영향_L_H / (1.63m * 접근로결과[i].v좌회전보정교통량)));
								접근로결과[i].v좌회전회전보정계수_f_LT = Math.Round(num, 2);
							}
						}
						switch (접근로결과[i].v좌회전형태case)
						{
						case "Case1":
						case "Case2":
						case "Case3":
						{
							if (접근로결과[i].v좌회전종합직진환산계수 == 0m)
							{
								throw new Exception("0으로 나눔 오류 : 종합좌회전직진환산계수가 0입니다.(함수명 : 회전교통량비산출)");
							}
							decimal num3 = default(decimal);
							num3 = 1m / 접근로결과[i].v좌회전종합직진환산계수;
							if (num3 > 1m)
							{
								접근로결과[i].v좌회전회전보정계수_f_LT = 1m;
							}
							else
							{
								접근로결과[i].v좌회전회전보정계수_f_LT = Math.Round(num3, 3);
							}
							break;
						}
						case "Case4":
						case "Case5":
						case "Case6":
						{
							decimal num2 = default(decimal);
							num2 = 1m / (1m + 접근로결과[i].v회전교통량비_P_L * (접근로결과[i].v좌회전종합직진환산계수 - 1m));
							if (num2 > 1m)
							{
								접근로결과[i].v좌회전회전보정계수_f_LT = 1m;
							}
							else
							{
								접근로결과[i].v좌회전회전보정계수_f_LT = Math.Round(num2, 3);
							}
							break;
						}
						}
					}
					if (flag3)
					{
						if (!flag2)
						{
							if (v우회전차로군분류.Equals("공용") || v우회전차로군분류.Equals("실질"))
							{
								decimal num4 = default(decimal);
								if (접근로결과[i].v우회전전용차로수 == 0m)
								{
									throw new Exception("0으로 나눔 오류: 우회전전용차로수가 0입니다.(함수명:회전교통량비산출)");
								}
								switch (우회전차로구분(i))
								{
								case "비도류화공용우회전":
								case "우회전차로없음":
								case "비도류화전용우회전":
									num4 = 0.86m * (1m - 접근로결과[i].v우회전횡단차단_fCGp / (v주기 * 접근로결과[i].v우회전전용차로수) - 접근로결과[i].v노변마찰의영향_L_H / (3600m * 접근로결과[i].v우회전전용차로수));
									break;
								case "도류화공용우회전":
								case "도류화전용우회전":
									num4 = 0.86m * (1m - 접근로결과[i].v노변마찰의영향_L_H / (3600m * 접근로결과[i].v우회전전용차로수));
									break;
								}
								if (num4 > 1m)
								{
									접근로결과[i].v우회전회전보정계수_f_RT = 1m;
								}
								else
								{
									접근로결과[i].v우회전회전보정계수_f_RT = Math.Round(num4, 3);
								}
							}
						}
						else if (v우회전차로군분류.Equals("공용") || v우회전차로군분류.Equals("실질"))
						{
							decimal num5 = default(decimal);
							decimal num6 = default(decimal);
							if (v우회전차로군분류.Equals("공용"))
							{
								num6 = 접근로결과[i].v회전교통량비_P_RT;
							}
							else if (v우회전차로군분류.Equals("실질"))
							{
								num6 = 접근로결과[i].v회전교통량비_P_R;
							}
							num5 = 1m / (1m + num6 * (접근로결과[i].v우회전직진환산계수_E_R - 1m));
							if (num5 > 1m)
							{
								접근로결과[i].v우회전회전보정계수_f_RT = 1m;
							}
							else
							{
								접근로결과[i].v우회전회전보정계수_f_RT = Math.Round(num5, 3);
							}
						}
					}
				}
				else
				{
					string v좌회전형태case = 접근로결과[i].v좌회전형태case;
					if (v좌회전형태case.Equals("Case1") || v좌회전형태case.Equals("Case2") || v좌회전형태case.Equals("Case3"))
					{
						if (접근로결과[i].v좌회전종합직진환산계수 == 0m)
						{
							throw new Exception("0으로 나눔 오류 : 종합좌회전직진환산계수가 0입니다.(함수명 : 회전교통량비산출)");
						}
						decimal num7 = default(decimal);
						num7 = 1m / 접근로결과[i].v좌회전종합직진환산계수;
						if (num7 > 1m)
						{
							접근로결과[i].v좌회전회전보정계수_f_LT = 1m;
						}
						else if (Math.Round(num7, 3) == 0m)
						{
							접근로결과[i].v좌회전회전보정계수_f_LT = Math.Round(num7, 8);
						}
						else
						{
							접근로결과[i].v좌회전회전보정계수_f_LT = Math.Round(num7, 3);
						}
					}
					else if ((v좌회전형태case.Equals("Case4") || v좌회전형태case.Equals("Case5") || v좌회전형태case.Equals("Case6")) && (v좌회전차로군분류.Equals("공용") || v좌회전차로군분류.Equals("실질")))
					{
						decimal num8 = default(decimal);
						if (v좌회전차로군분류.Equals("공용"))
						{
							num8 = 1m / (1m + 접근로결과[i].v회전교통량비_P_LT * (접근로결과[i].v좌회전종합직진환산계수 - 1m));
						}
						else if (v좌회전차로군분류.Equals("실질"))
						{
							num8 = 1m / (1m + 접근로결과[i].v회전교통량비_P_L * (접근로결과[i].v좌회전종합직진환산계수 - 1m));
						}
						if (num8 > 1m)
						{
							접근로결과[i].v좌회전회전보정계수_f_LT = 1m;
						}
						else
						{
							접근로결과[i].v좌회전회전보정계수_f_LT = Math.Round(num8, 3);
						}
					}
					if (flag3)
					{
						if (!flag2)
						{
							if (v우회전차로군분류.Equals("공용") || v우회전차로군분류.Equals("실질"))
							{
								decimal num9 = default(decimal);
								if (접근로결과[i].v우회전전용차로수 == 0m)
								{
									throw new Exception("0으로 나눔 오류: 우회전전용차로수가 0입니다.(함수명:회전교통량비산출)");
								}
								switch (우회전차로구분(i))
								{
								case "비도류화공용우회전":
								case "우회전차로없음":
								case "비도류화전용우회전":
									num9 = 0.86m * (1m - 접근로결과[i].v우회전횡단차단_fCGp / (v주기 * 접근로결과[i].v우회전전용차로수) - 접근로결과[i].v노변마찰의영향_L_H / (3600m * 접근로결과[i].v우회전전용차로수));
									break;
								case "도류화공용우회전":
								case "도류화전용우회전":
									num9 = 0.86m * (1m - 접근로결과[i].v노변마찰의영향_L_H / (3600m * 접근로결과[i].v우회전전용차로수));
									break;
								}
								if (num9 > 1m)
								{
									접근로결과[i].v우회전회전보정계수_f_RT = 1m;
								}
								else
								{
									접근로결과[i].v우회전회전보정계수_f_RT = Math.Round(num9, 3);
								}
							}
						}
						else
						{
							decimal num10 = default(decimal);
							if (v우회전차로군분류.Equals("공용") || v우회전차로군분류.Equals("실질"))
							{
								decimal num11 = default(decimal);
								if (v우회전차로군분류.Equals("공용"))
								{
									num11 = 접근로결과[i].v회전교통량비_P_RT;
								}
								else if (v우회전차로군분류.Equals("실질"))
								{
									num11 = 접근로결과[i].v회전교통량비_P_R;
								}
								num10 = 1m / (1m + num11 * (접근로결과[i].v우회전직진환산계수_E_R - 1m));
								if (num10 > 1m)
								{
									접근로결과[i].v우회전회전보정계수_f_RT = 1m;
								}
								else
								{
									접근로결과[i].v우회전회전보정계수_f_RT = Math.Round(num10, 3);
								}
							}
						}
					}
				}
				if (v좌회전차로군분류.Equals("통합"))
				{
					decimal num12 = default(decimal);
					num12 = 1m / (1m + 접근로결과[i].v회전교통량비_P_LT * (접근로결과[i].v좌회전종합직진환산계수 - 1m) + 접근로결과[i].v회전교통량비_P_RT * (접근로결과[i].v우회전직진환산계수_E_R - 1m));
					if (num12 > 1m)
					{
						접근로결과[i].v통합차로군회전보정계수 = 1m;
					}
					else
					{
						접근로결과[i].v통합차로군회전보정계수 = Math.Round(num12, 3);
					}
				}
				접근로결과[i].v회전교통량비_P_L = Math.Round(접근로결과[i].v회전교통량비_P_L, 2);
				접근로결과[i].v회전교통량비_P_R = Math.Round(접근로결과[i].v회전교통량비_P_R, 2);
				접근로결과[i].v회전교통량비_P_LT = Math.Round(접근로결과[i].v회전교통량비_P_LT, 2);
				접근로결과[i].v회전교통량비_P_RT = Math.Round(접근로결과[i].v회전교통량비_P_RT, 2);
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 회전교통량비산출)");
		}
	}

	public void 중앙버스전용차로좌회전보정계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i] && 접근로[i].v차로유형[0] == 1)
				{
					접근로결과[i].v중앙버스좌회전보정계수 = 1m / 접근로결과[i].v중앙버스좌회전직진환산계수_E_B_l;
					접근로결과[i].v중앙버스좌회전보정계수 = Math.Round(접근로결과[i].v중앙버스좌회전보정계수, 3);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 중앙버스전용차로좌회전보정계수산출)");
		}
	}

	public void 차로폭보정계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					접근로결과[i].v차로폭보정계수_f_w = 차로폭보정계수(접근로[i].v평균차로폭);
					접근로결과[i].v차로폭보정계수_f_w = Math.Round(접근로결과[i].v차로폭보정계수_f_w, 2);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 차로폭보정계수산출)");
		}
	}

	public void 경사보정계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					if (접근로[i].v경사 >= 6m)
					{
						접근로결과[i].v경사보정계수_f_g = 경사보정계수(6m);
					}
					else
					{
						decimal num = 접근로[i].v경사 - 경사보정계수_LOW경사(접근로[i].v경사);
						decimal num2 = 접근로[i].v경사 + 경사보정계수_HIGH경사(접근로[i].v경사);
						decimal v경사 = 접근로[i].v경사;
						decimal num3 = 경사보정계수(num);
						decimal num4 = 경사보정계수(num2);
						접근로결과[i].v경사보정계수_f_g = ((num2 == num) ? num3 : (num3 + (v경사 - num) / (num2 - num) * (num4 - num3)));
					}
					접근로결과[i].v경사보정계수_f_g = Math.Round(접근로결과[i].v경사보정계수_f_g, 2);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 경사보정계수산출)");
		}
	}

	public void 중차량보정계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					decimal num = 1m;
					num = 1m / (1m + 접근로[i].v중차량비율 / 100m * (v승용차환산계수 - 1m));
					if (num > 1m)
					{
						접근로결과[i].v중차량보정계수_f_HV = 1m;
					}
					else
					{
						접근로결과[i].v중차량보정계수_f_HV = num;
					}
					접근로결과[i].v중차량보정계수_f_HV = Math.Round(접근로결과[i].v중차량보정계수_f_HV, 2);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 중차량보정계수산출)");
		}
	}

	public void 중앙버스상류부정류장보정계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				접근로결과[i].v상류부정류장영향보정계수_f_ub = default(decimal);
				if (v접근로활성[i] && (접근로[i].v차로유형[0] == 1 || 접근로[i].v차로유형[0] == 2))
				{
					if (접근로[i].v중앙버스상류부정류장이격거리 >= 120m)
					{
						접근로결과[i].v상류부정류장영향보정계수_f_ub = 중앙버스상류부이격거리보정계수(120m);
					}
					else if (접근로[i].v중앙버스상류부정류장이격거리 <= 20m)
					{
						접근로결과[i].v상류부정류장영향보정계수_f_ub = 중앙버스상류부이격거리보정계수(20m);
					}
					else
					{
						decimal num = 접근로[i].v중앙버스상류부정류장이격거리 - 중앙버스상류부이격거리보정계수_LOW이격거리(접근로[i].v중앙버스상류부정류장이격거리);
						decimal num2 = 접근로[i].v중앙버스상류부정류장이격거리 + 중앙버스상류부이격거리보정계수_HIGH이격거리(접근로[i].v중앙버스상류부정류장이격거리);
						decimal v중앙버스상류부정류장이격거리 = 접근로[i].v중앙버스상류부정류장이격거리;
						decimal num3 = 중앙버스상류부이격거리보정계수(num);
						decimal num4 = 중앙버스상류부이격거리보정계수(num2);
						접근로결과[i].v상류부정류장영향보정계수_f_ub = ((num2 == num) ? num3 : (num3 + (v중앙버스상류부정류장이격거리 - num) / (num2 - num) * (num4 - num3)));
					}
					접근로결과[i].v상류부정류장영향보정계수_f_ub = Math.Round(접근로결과[i].v상류부정류장영향보정계수_f_ub, 2);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 중앙버스상류부정류장보정계수산출)");
		}
	}

	public void 날씨보정계수산출()
	{
		try
		{
			v날씨보정계수 = 날씨보정계수(v강우강설);
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 날씨보정계수산출)");
		}
	}

	public void 버스포화교통율산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				if (접근로[i].v차로유형[0] == 1)
				{
					접근로결과[i].v버스접근로구분1 = "중앙LT";
					접근로결과[i].v버스포화교통량1 = v중앙버스포화교통량 * 접근로결과[i].v중앙버스좌회전보정계수 * 접근로결과[i].v상류부정류장영향보정계수_f_ub * 접근로결과[i].v경사보정계수_f_g;
					if (접근로[i].v차로유형[1] == 2)
					{
						접근로결과[i].v버스접근로구분2 = "중앙직진";
						접근로결과[i].v버스포화교통량2 = v중앙버스포화교통량 * 접근로결과[i].v상류부정류장영향보정계수_f_ub * 접근로결과[i].v경사보정계수_f_g;
					}
					else
					{
						접근로결과[i].v버스접근로구분2 = "";
						접근로결과[i].v버스포화교통량2 = default(decimal);
					}
				}
				else if (접근로[i].v차로유형[0] == 2)
				{
					접근로결과[i].v버스접근로구분1 = "";
					접근로결과[i].v버스포화교통량1 = default(decimal);
					접근로결과[i].v버스접근로구분2 = "중앙직진";
					접근로결과[i].v버스포화교통량2 = v중앙버스포화교통량 * 접근로결과[i].v상류부정류장영향보정계수_f_ub * 접근로결과[i].v경사보정계수_f_g;
				}
				else
				{
					접근로결과[i].v버스접근로구분1 = "";
					접근로결과[i].v버스포화교통량1 = default(decimal);
					접근로결과[i].v버스접근로구분2 = "";
					접근로결과[i].v버스포화교통량2 = default(decimal);
				}
				접근로결과[i].v버스포화교통량1 = Math.Round(접근로결과[i].v버스포화교통량1, 0);
				접근로결과[i].v버스포화교통량2 = Math.Round(접근로결과[i].v버스포화교통량2, 0);
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스포화교통율산출)");
		}
	}

	public void 버스교통량비산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				if (접근로[i].v차로유형[0] == 1)
				{
					접근로결과[i].v버스차로군교통량비_yi_1 = 접근로결과[i].v중앙버스전용좌회전보정교통량 / 접근로결과[i].v버스포화교통량1;
					if (접근로[i].v차로유형[1] == 2)
					{
						접근로결과[i].v버스차로군교통량비_yi_2 = 접근로결과[i].v중앙버스전용직진보정교통량 / 접근로결과[i].v버스포화교통량2;
					}
					else
					{
						접근로결과[i].v버스차로군교통량비_yi_2 = default(decimal);
					}
				}
				else if (접근로[i].v차로유형[0] == 2)
				{
					접근로결과[i].v버스차로군교통량비_yi_2 = 접근로결과[i].v중앙버스전용직진보정교통량 / 접근로결과[i].v버스포화교통량2;
				}
				else
				{
					접근로결과[i].v버스차로군교통량비_yi_1 = default(decimal);
					접근로결과[i].v버스차로군교통량비_yi_2 = default(decimal);
				}
				접근로결과[i].v버스차로군교통량비_yi_1 = Math.Round(접근로결과[i].v버스차로군교통량비_yi_1, 3);
				접근로결과[i].v버스차로군교통량비_yi_2 = Math.Round(접근로결과[i].v버스차로군교통량비_yi_2, 3);
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스교통량비산출)");
		}
	}

	public void 버스녹색시간비산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				if (접근로[i].v차로유형[0] == 1)
				{
					접근로결과[i].v차로군버스녹색시간비1 = Math.Round((접근로결과[i].v버스좌회전녹색시간 - 0.3m) / v주기, 3);
					if (접근로[i].v차로유형[1] == 2)
					{
						접근로결과[i].v차로군버스녹색시간비2 = Math.Round((접근로결과[i].v버스직진녹색시간 - 0.3m) / v주기, 3);
					}
					else
					{
						접근로결과[i].v차로군버스녹색시간비2 = default(decimal);
					}
				}
				else if (접근로[i].v차로유형[0] == 2)
				{
					접근로결과[i].v차로군버스녹색시간비2 = Math.Round((접근로결과[i].v버스직진녹색시간 - 0.3m) / v주기, 3);
				}
				else
				{
					접근로결과[i].v차로군버스녹색시간비1 = default(decimal);
					접근로결과[i].v차로군버스녹색시간비2 = default(decimal);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스녹색시간비산출)");
		}
	}

	public void 버스용량산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				if (접근로[i].v차로유형[0] == 1)
				{
					접근로결과[i].v차로군버스용량1 = Math.Round(접근로결과[i].v버스포화교통량1 * 접근로결과[i].v차로군버스녹색시간비1, 0);
					if (접근로[i].v차로유형[1] == 2)
					{
						접근로결과[i].v차로군버스용량2 = Math.Round(접근로결과[i].v버스포화교통량2 * 접근로결과[i].v차로군버스녹색시간비2, 0);
					}
					else
					{
						접근로결과[i].v차로군버스용량2 = default(decimal);
					}
				}
				else if (접근로[i].v차로유형[0] == 2)
				{
					접근로결과[i].v차로군버스용량2 = Math.Round(접근로결과[i].v버스포화교통량2 * 접근로결과[i].v차로군버스녹색시간비2, 0);
				}
				else
				{
					접근로결과[i].v차로군버스용량1 = default(decimal);
					접근로결과[i].v차로군버스용량2 = default(decimal);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스용량산출)");
		}
	}

	public void 버스포화도산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				if (접근로[i].v차로유형[0] == 1)
				{
					접근로결과[i].v차로군버스포화도1 = 접근로결과[i].v중앙버스전용좌회전보정교통량 / 접근로결과[i].v차로군버스용량1;
					if (접근로[i].v차로유형[1] == 2)
					{
						접근로결과[i].v차로군버스포화도2 = 접근로결과[i].v중앙버스전용직진보정교통량 / 접근로결과[i].v차로군버스용량2;
					}
					else
					{
						접근로결과[i].v차로군버스포화도2 = default(decimal);
					}
				}
				else if (접근로[i].v차로유형[0] == 2)
				{
					접근로결과[i].v차로군버스포화도2 = 접근로결과[i].v중앙버스전용직진보정교통량 / 접근로결과[i].v차로군버스용량2;
				}
				else
				{
					접근로결과[i].v차로군버스포화도1 = default(decimal);
					접근로결과[i].v차로군버스포화도2 = default(decimal);
				}
				접근로결과[i].v차로군버스포화도1 = Math.Round(접근로결과[i].v차로군버스포화도1, 2);
				접근로결과[i].v차로군버스포화도2 = Math.Round(접근로결과[i].v차로군버스포화도2, 2);
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스포화도산출)");
		}
	}

	public void 버스초기차량대수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				if (접근로[i].v차로유형[0] == 1)
				{
					접근로결과[i].v차로군버스초기대기차량대수1 = 접근로[i].v초기대기차량대수[0];
					if (접근로[i].v차로유형[1] == 2)
					{
						접근로결과[i].v차로군버스초기대기차량대수2 = 접근로[i].v초기대기차량대수[1];
					}
					else
					{
						접근로결과[i].v차로군버스초기대기차량대수2 = default(decimal);
					}
				}
				else if (접근로[i].v차로유형[0] == 2)
				{
					접근로결과[i].v차로군버스초기대기차량대수2 = 접근로[i].v초기대기차량대수[0];
				}
				else
				{
					접근로결과[i].v차로군버스초기대기차량대수1 = default(decimal);
					접근로결과[i].v차로군버스초기대기차량대수2 = default(decimal);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스초기차량대수산출)");
		}
	}

	public void 버스추가지체유형산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				if (접근로[i].v차로유형[0] == 1)
				{
					if (접근로결과[i].v차로군버스초기대기차량대수1 == 0m)
					{
						접근로결과[i].v차로군버스추가지체유형1 = "없음";
						접근로결과[i].v차로군버스추가지체1 = default(decimal);
					}
					else if (접근로결과[i].v차로군버스초기대기차량대수1 > 0m && 접근로결과[i].v차로군버스초기대기차량대수1 < (1m - 접근로결과[i].v차로군버스포화도1) * 접근로결과[i].v차로군버스용량1 * v분석시간)
					{
						접근로결과[i].v차로군버스추가지체유형1 = "유형Ⅰ";
						접근로결과[i].v차로군버스추가지체1 = 1800m * (decimal)Math.Pow((double)접근로결과[i].v차로군버스초기대기차량대수1, 2.0) / (접근로결과[i].v차로군버스용량1 * v분석시간 * (접근로결과[i].v차로군버스용량1 - 접근로결과[i].v중앙버스전용좌회전보정교통량));
					}
					else if (접근로결과[i].v차로군버스초기대기차량대수1 > 0m && 접근로결과[i].v차로군버스초기대기차량대수1 > (1m - 접근로결과[i].v차로군버스포화도1) * 접근로결과[i].v차로군버스용량1 * v분석시간)
					{
						접근로결과[i].v차로군버스추가지체유형1 = "유형Ⅱ";
						접근로결과[i].v차로군버스추가지체1 = 3600m * 접근로결과[i].v차로군버스초기대기차량대수1 / 접근로결과[i].v차로군버스용량1 - 1800m * v분석시간 * (1m - 접근로결과[i].v차로군버스포화도1);
					}
					else if (접근로결과[i].v차로군버스초기대기차량대수1 > 0m && (1m - 접근로결과[i].v차로군버스포화도1) * 접근로결과[i].v차로군버스용량1 * v분석시간 < 0m)
					{
						접근로결과[i].v차로군버스추가지체유형1 = "유형Ⅲ";
						접근로결과[i].v차로군버스초기대기차량대수1 = 3600m * 접근로결과[i].v차로군버스초기대기차량대수1 / 접근로결과[i].v차로군버스용량1;
					}
					else
					{
						접근로결과[i].v차로군버스추가지체유형1 = "없음";
						접근로결과[i].v차로군버스추가지체1 = default(decimal);
					}
					if (접근로[i].v차로유형[1] == 2)
					{
						if (접근로결과[i].v차로군버스초기대기차량대수2 == 0m)
						{
							접근로결과[i].v차로군버스추가지체유형2 = "없음";
							접근로결과[i].v차로군버스추가지체2 = default(decimal);
						}
						else if (접근로결과[i].v차로군버스초기대기차량대수2 > 0m && 접근로결과[i].v차로군버스초기대기차량대수2 < (1m - 접근로결과[i].v차로군버스포화도2) * 접근로결과[i].v차로군버스용량2 * v분석시간)
						{
							접근로결과[i].v차로군버스추가지체유형2 = "유형Ⅰ";
							접근로결과[i].v차로군버스추가지체2 = 1800m * (decimal)Math.Pow((double)접근로결과[i].v차로군버스초기대기차량대수2, 2.0) / (접근로결과[i].v차로군버스용량2 * v분석시간 * (접근로결과[i].v차로군버스용량2 - 접근로결과[i].v중앙버스전용직진보정교통량));
						}
						else if (접근로결과[i].v차로군버스초기대기차량대수2 > 0m && 접근로결과[i].v차로군버스초기대기차량대수2 > (1m - 접근로결과[i].v차로군버스포화도2) * 접근로결과[i].v차로군버스용량2 * v분석시간)
						{
							접근로결과[i].v차로군버스추가지체유형2 = "유형Ⅱ";
							접근로결과[i].v차로군버스추가지체2 = 3600m * 접근로결과[i].v차로군버스초기대기차량대수2 / 접근로결과[i].v차로군버스용량2 - 1800m * v분석시간 * (1m - 접근로결과[i].v차로군버스포화도2);
						}
						else if (접근로결과[i].v차로군버스초기대기차량대수2 > 0m && (1m - 접근로결과[i].v차로군버스포화도2) * 접근로결과[i].v차로군버스용량2 * v분석시간 < 0m)
						{
							접근로결과[i].v차로군버스추가지체유형2 = "유형Ⅲ";
							접근로결과[i].v차로군버스초기대기차량대수2 = 3600m * 접근로결과[i].v차로군버스초기대기차량대수2 / 접근로결과[i].v차로군버스용량2;
						}
					}
				}
				else if (접근로[i].v차로유형[0] == 2)
				{
					if (접근로결과[i].v차로군버스초기대기차량대수2 == 0m)
					{
						접근로결과[i].v차로군버스추가지체유형2 = "없음";
						접근로결과[i].v차로군버스추가지체2 = default(decimal);
					}
					else if (접근로결과[i].v차로군버스초기대기차량대수2 > 0m && 접근로결과[i].v차로군버스초기대기차량대수2 < (1m - 접근로결과[i].v차로군버스포화도2) * 접근로결과[i].v차로군버스용량2 * v분석시간)
					{
						접근로결과[i].v차로군버스추가지체유형2 = "유형Ⅰ";
						접근로결과[i].v차로군버스추가지체2 = 1800m * (decimal)Math.Pow((double)접근로결과[i].v차로군버스초기대기차량대수2, 2.0) / (접근로결과[i].v차로군버스용량2 * v분석시간 * (접근로결과[i].v차로군버스용량2 - 접근로결과[i].v중앙버스전용직진보정교통량));
					}
					else if (접근로결과[i].v차로군버스초기대기차량대수2 > 0m && 접근로결과[i].v차로군버스초기대기차량대수2 > (1m - 접근로결과[i].v차로군버스포화도2) * 접근로결과[i].v차로군버스용량2 * v분석시간)
					{
						접근로결과[i].v차로군버스추가지체유형2 = "유형Ⅱ";
						접근로결과[i].v차로군버스추가지체2 = 3600m * 접근로결과[i].v차로군버스초기대기차량대수2 / 접근로결과[i].v차로군버스용량2 - 1800m * v분석시간 * (1m - 접근로결과[i].v차로군버스포화도2);
					}
					else if (접근로결과[i].v차로군버스초기대기차량대수2 > 0m && (1m - 접근로결과[i].v차로군버스포화도2) * 접근로결과[i].v차로군버스용량2 * v분석시간 < 0m)
					{
						접근로결과[i].v차로군버스추가지체유형2 = "유형Ⅲ";
						접근로결과[i].v차로군버스초기대기차량대수2 = 3600m * 접근로결과[i].v차로군버스초기대기차량대수2 / 접근로결과[i].v차로군버스용량2;
					}
				}
				else
				{
					접근로결과[i].v차로군버스추가지체유형1 = "";
					접근로결과[i].v차로군버스추가지체1 = default(decimal);
					접근로결과[i].v차로군버스추가지체유형2 = "";
					접근로결과[i].v차로군버스추가지체2 = default(decimal);
				}
				접근로결과[i].v차로군버스추가지체1 = Math.Round(접근로결과[i].v차로군버스추가지체1, 2);
				접근로결과[i].v차로군버스추가지체2 = Math.Round(접근로결과[i].v차로군버스추가지체2, 2);
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스추가지체유형산출)");
		}
	}

	public void 연동계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					if (접근로[i].v순행속도 == 0m)
					{
						throw new Exception("0으로 나눔 오류: 순행속도가 0입니다.(함수명:순행시간)");
					}
					decimal num = Math.Round(접근로[i].v상류링크길이 * 3.6m / 접근로[i].v순행속도);
					decimal num2 = 접근로[i].v옵셋 % v주기;
					decimal num3 = num % v주기;
					decimal num4 = (num3 - num2) / v주기;
					if (num4 < 0m)
					{
						num4 = 1m + num4;
					}
					접근로결과[i].vTVO = Math.Round(num4, 2);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 연동계수(PF)산출)");
		}
	}

	public void 버스연동계수산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				if (접근로[i].v차로유형[0] == 1)
				{
					접근로결과[i].v차로군버스연동계수1 = 1m;
					if (접근로[i].v차로유형[1] == 2)
					{
						접근로결과[i].v차로군버스연동계수2 = 연동계수산출(접근로결과[i].vTVO, 접근로결과[i].v차로군버스녹색시간비2);
					}
					else
					{
						접근로결과[i].v차로군버스연동계수2 = default(decimal);
					}
				}
				else if (접근로[i].v차로유형[0] == 2)
				{
					접근로결과[i].v차로군버스연동계수2 = 연동계수산출(접근로결과[i].vTVO, 접근로결과[i].v차로군버스녹색시간비2);
				}
				else
				{
					접근로결과[i].v차로군버스연동계수1 = default(decimal);
					접근로결과[i].v차로군버스연동계수2 = default(decimal);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스연동계수산출)");
		}
	}

	public void 버스균일지체산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (!v접근로활성[i])
				{
					continue;
				}
				decimal num = v주기 - 접근로결과[i].v차로군버스녹색시간비1 * v주기 + 0.3m;
				decimal num2 = v주기 - 접근로결과[i].v차로군버스녹색시간비2 * v주기 + 0.3m;
				if (접근로[i].v차로유형[0] == 1)
				{
					if (접근로결과[i].v차로군버스초기대기차량대수1 == 0m)
					{
						접근로결과[i].v차로군버스균일지체1 = 0.5m * v주기 * (decimal)Math.Pow(1.0 - (double)접근로결과[i].v차로군버스녹색시간비1, 2.0) / (1m - Math.Min(1m, 접근로결과[i].v차로군버스포화도1) * 접근로결과[i].v차로군버스녹색시간비1);
					}
					else if (접근로결과[i].v차로군버스추가지체유형1 == "유형Ⅰ")
					{
						접근로결과[i].v차로군버스균일지체1 = (decimal)Math.Pow((double)num, 2.0) / (2m * v주기 * (1m - 접근로결과[i].v버스차로군교통량비_yi_1)) + 접근로결과[i].v차로군버스초기대기차량대수1 * num / (2m * v분석시간 * 접근로결과[i].v버스포화교통량1 * (1m - 접근로결과[i].v버스차로군교통량비_yi_1));
					}
					else if (접근로결과[i].v차로군버스추가지체유형1 == "유형Ⅱ" || 접근로결과[i].v차로군버스추가지체유형1 == "유형Ⅲ")
					{
						접근로결과[i].v차로군버스균일지체1 = num / 2m;
					}
					else
					{
						접근로결과[i].v차로군버스균일지체1 = default(decimal);
					}
					if (접근로[i].v차로유형[1] == 2)
					{
						if (접근로결과[i].v차로군버스초기대기차량대수2 == 0m)
						{
							접근로결과[i].v차로군버스균일지체2 = 0.5m * v주기 * (decimal)Math.Pow(1.0 - (double)접근로결과[i].v차로군버스녹색시간비2, 2.0) / (1m - Math.Min(1m, 접근로결과[i].v차로군버스포화도2) * 접근로결과[i].v차로군버스녹색시간비2);
						}
						else if (접근로결과[i].v차로군버스추가지체유형2 == "유형Ⅰ")
						{
							접근로결과[i].v차로군버스균일지체2 = (decimal)Math.Pow((double)num2, 2.0) / (2m * v주기 * (1m - 접근로결과[i].v버스차로군교통량비_yi_2)) + 접근로결과[i].v차로군버스초기대기차량대수2 * num2 / (2m * v분석시간 * 접근로결과[i].v버스포화교통량2 * (1m - 접근로결과[i].v버스차로군교통량비_yi_2));
						}
						else if (접근로결과[i].v차로군버스추가지체유형2 == "유형Ⅱ" || 접근로결과[i].v차로군버스추가지체유형2 == "유형Ⅲ")
						{
							접근로결과[i].v차로군버스균일지체2 = num2 / 2m;
						}
						else
						{
							접근로결과[i].v차로군버스균일지체2 = default(decimal);
						}
					}
					else
					{
						접근로결과[i].v차로군버스균일지체2 = default(decimal);
					}
				}
				else if (접근로[i].v차로유형[0] == 2)
				{
					if (접근로결과[i].v차로군버스초기대기차량대수2 == 0m)
					{
						접근로결과[i].v차로군버스균일지체2 = 0.5m * v주기 * (decimal)Math.Pow(1.0 - (double)접근로결과[i].v차로군버스녹색시간비2, 2.0) / (1m - Math.Min(1m, 접근로결과[i].v차로군버스포화도2) * 접근로결과[i].v차로군버스녹색시간비2);
					}
					else if (접근로결과[i].v차로군버스추가지체유형2 == "유형Ⅰ")
					{
						접근로결과[i].v차로군버스균일지체2 = (decimal)Math.Pow((double)num2, 2.0) / (2m * v주기 * (1m - 접근로결과[i].v버스차로군교통량비_yi_2)) + 접근로결과[i].v차로군버스초기대기차량대수2 * num2 / (2m * v분석시간 * 접근로결과[i].v버스포화교통량2 * (1m - 접근로결과[i].v버스차로군교통량비_yi_2));
					}
					else if (접근로결과[i].v차로군버스추가지체유형2 == "유형Ⅱ" || 접근로결과[i].v차로군버스추가지체유형2 == "유형Ⅲ")
					{
						접근로결과[i].v차로군버스균일지체2 = num2 / 2m;
					}
					else
					{
						접근로결과[i].v차로군버스균일지체2 = default(decimal);
					}
				}
				else
				{
					접근로결과[i].v차로군버스균일지체1 = default(decimal);
					접근로결과[i].v차로군버스균일지체2 = default(decimal);
				}
				접근로결과[i].v차로군버스균일지체1 = Math.Round(접근로결과[i].v차로군버스균일지체1, 2);
				접근로결과[i].v차로군버스균일지체2 = Math.Round(접근로결과[i].v차로군버스균일지체2, 2);
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 버스균일지체산출)");
		}
	}

	public void 버스증분지체산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					접근로결과[i].v차로군버스증분지체1 = ((접근로결과[i].v차로군버스포화도1 == 0m) ? 0m : (900m * v분석시간 * (접근로결과[i].v차로군버스포화도1 - 1m + (decimal)Math.Sqrt(Math.Pow((double)접근로결과[i].v차로군버스포화도1 - 1.0, 2.0) + 4.0 * (double)접근로결과[i].v차로군버스포화도1 / ((double)접근로결과[i].v차로군버스용량1 * (double)v분석시간)))));
					접근로결과[i].v차로군버스증분지체2 = ((접근로결과[i].v차로군버스포화도2 == 0m) ? 0m : (900m * v분석시간 * (접근로결과[i].v차로군버스포화도2 - 1m + (decimal)Math.Sqrt(Math.Pow((double)접근로결과[i].v차로군버스포화도2 - 1.0, 2.0) + 4.0 * (double)접근로결과[i].v차로군버스포화도2 / ((double)접근로결과[i].v차로군버스용량2 * (double)v분석시간)))));
					접근로결과[i].v차로군버스증분지체1 = Math.Round(접근로결과[i].v차로군버스증분지체1, 2);
					접근로결과[i].v차로군버스증분지체2 = Math.Round(접근로결과[i].v차로군버스증분지체2, 2);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 증분지체산출)");
		}
	}

	public void 차량당평균제어지체산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					접근로결과[i].v차로군차량당평균제어지체1 = 접근로결과[i].v차로군균일지체1 * 접근로결과[i].v차로군연동계수1 + 접근로결과[i].v차로군증분지체1 + 접근로결과[i].v차로군추가지체1;
					접근로결과[i].v차로군차량당평균제어지체2 = 접근로결과[i].v차로군균일지체2 * 접근로결과[i].v차로군연동계수2 + 접근로결과[i].v차로군증분지체2 + 접근로결과[i].v차로군추가지체2;
					접근로결과[i].v차로군차량당평균제어지체3 = 접근로결과[i].v차로군균일지체3 * 접근로결과[i].v차로군연동계수3 + 접근로결과[i].v차로군증분지체3 + 접근로결과[i].v차로군추가지체3;
					접근로결과[i].v차로군버스당평균제어지체1 = 접근로결과[i].v차로군버스균일지체1 * 접근로결과[i].v차로군버스연동계수1 + 접근로결과[i].v차로군버스증분지체1 + 접근로결과[i].v차로군버스추가지체1;
					접근로결과[i].v차로군버스당평균제어지체2 = 접근로결과[i].v차로군버스균일지체2 * 접근로결과[i].v차로군버스연동계수2 + 접근로결과[i].v차로군버스증분지체2 + 접근로결과[i].v차로군버스추가지체2;
					접근로결과[i].v차로군차량당평균제어지체1 = Math.Round(접근로결과[i].v차로군차량당평균제어지체1, 1);
					접근로결과[i].v차로군차량당평균제어지체2 = Math.Round(접근로결과[i].v차로군차량당평균제어지체2, 1);
					접근로결과[i].v차로군차량당평균제어지체3 = Math.Round(접근로결과[i].v차로군차량당평균제어지체3, 1);
					접근로결과[i].v차로군버스당평균제어지체1 = Math.Round(접근로결과[i].v차로군버스당평균제어지체1, 1);
					접근로결과[i].v차로군버스당평균제어지체2 = Math.Round(접근로결과[i].v차로군버스당평균제어지체2, 1);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 차량당평균제어지체산출)");
		}
	}

	public void 차로군서비스수준산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					접근로결과[i].v차로군서비스수준1 = ((접근로결과[i].v차로군차량당평균제어지체1 == 0m) ? "" : 서비스수준(접근로결과[i].v차로군차량당평균제어지체1));
					접근로결과[i].v차로군서비스수준2 = ((접근로결과[i].v차로군차량당평균제어지체2 == 0m) ? "" : 서비스수준(접근로결과[i].v차로군차량당평균제어지체2));
					접근로결과[i].v차로군서비스수준3 = ((접근로결과[i].v차로군차량당평균제어지체3 == 0m) ? "" : 서비스수준(접근로결과[i].v차로군차량당평균제어지체3));
					접근로결과[i].v차로군버스서비스수준1 = ((접근로결과[i].v차로군버스당평균제어지체1 == 0m) ? "" : 서비스수준(접근로결과[i].v차로군버스당평균제어지체1));
					접근로결과[i].v차로군버스서비스수준2 = ((접근로결과[i].v차로군버스당평균제어지체2 == 0m) ? "" : 서비스수준(접근로결과[i].v차로군버스당평균제어지체2));
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 차로군서비스수준산출)");
		}
	}

	public void 접근로지체및서비스수준산출()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					접근로결과[i].v접근로교통량 = 접근로결과[i].v차로군교통량1 + 접근로결과[i].v차로군교통량2 + 접근로결과[i].v차로군교통량3;
					접근로결과[i].v접근로버스교통량 = 접근로결과[i].v중앙버스전용좌회전보정교통량 + 접근로결과[i].v중앙버스전용직진보정교통량;
					접근로결과[i].v접근로버스평균제어지체 = ((접근로결과[i].v접근로버스교통량 == 0m) ? 0m : ((접근로결과[i].v중앙버스전용좌회전보정교통량 + 접근로결과[i].v중앙버스전용직진보정교통량 == 0m) ? 0m : ((접근로결과[i].v중앙버스전용좌회전보정교통량 * 접근로결과[i].v차로군버스당평균제어지체1 + 접근로결과[i].v중앙버스전용직진보정교통량 * 접근로결과[i].v차로군버스당평균제어지체2) / (접근로결과[i].v중앙버스전용좌회전보정교통량 + 접근로결과[i].v중앙버스전용직진보정교통량))));
					접근로결과[i].v접근로버스서비스수준 = ((접근로결과[i].v중앙버스전용좌회전보정교통량 + 접근로결과[i].v중앙버스전용직진보정교통량 == 0m) ? "" : 서비스수준(접근로결과[i].v접근로버스평균제어지체));
					접근로결과[i].v접근로버스평균제어지체 = Math.Round(접근로결과[i].v접근로버스평균제어지체, 1);
					if (접근로결과[i].v접근로버스교통량 != 0m)
					{
						접근로결과[i].v접근로평균제어지체 = (접근로결과[i].v중앙버스전용좌회전보정교통량 * 접근로결과[i].v차로군버스당평균제어지체1 + 접근로결과[i].v중앙버스전용직진보정교통량 * 접근로결과[i].v차로군버스당평균제어지체2 + 접근로결과[i].v차로군교통량1 * 접근로결과[i].v차로군차량당평균제어지체1 + 접근로결과[i].v차로군교통량2 * 접근로결과[i].v차로군차량당평균제어지체2 + 접근로결과[i].v차로군교통량3 * 접근로결과[i].v차로군차량당평균제어지체3) / (접근로결과[i].v중앙버스전용좌회전보정교통량 + 접근로결과[i].v중앙버스전용직진보정교통량 + 접근로결과[i].v차로군교통량1 + 접근로결과[i].v차로군교통량2 + 접근로결과[i].v차로군교통량3);
					}
					else
					{
						접근로결과[i].v접근로평균제어지체 = ((접근로결과[i].v접근로교통량 == 0m) ? 0m : ((접근로결과[i].v차로군교통량1 * 접근로결과[i].v차로군차량당평균제어지체1 + 접근로결과[i].v차로군교통량2 * 접근로결과[i].v차로군차량당평균제어지체2 + 접근로결과[i].v차로군교통량3 * 접근로결과[i].v차로군차량당평균제어지체3) / (접근로결과[i].v차로군교통량1 + 접근로결과[i].v차로군교통량2 + 접근로결과[i].v차로군교통량3)));
					}
					접근로결과[i].v접근로평균제어지체 = Math.Round(접근로결과[i].v접근로평균제어지체, 1);
					접근로결과[i].v접근로서비스수준 = 서비스수준(접근로결과[i].v접근로평균제어지체);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 접근로지체및서비스수준산출)");
		}
	}

	public void 교차로지체및서비스수준산출()
	{
		try
		{
			decimal num = default(decimal);
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					v교차로교통량 += 접근로결과[i].v접근로교통량;
					num += 접근로결과[i].v접근로교통량 * 접근로결과[i].v접근로평균제어지체;
				}
			}
			v교차로평균제어지체 = ((v교차로교통량 == 0m) ? 0m : (num / v교차로교통량));
			v교차로평균제어지체 = Math.Round(v교차로평균제어지체, 2);
			v교차로서비스수준 = 서비스수준(v교차로평균제어지체);
		}
		catch (Exception ex)
		{
			throw new Exception(ex.Message + " (함수명 : 교차로지체및서비스수준산출)");
		}
	}

	private decimal 차로이용률계수(decimal 전용차로수, decimal 조사교통량)
	{
		decimal num = default(decimal);
		decimal num2 = default(decimal);
		if (전용차로수 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 전용차로수가 0입니다.(함수명:차로이용률계수)");
		}
		num2 = 조사교통량 / 전용차로수;
		if (num2 <= 800m)
		{
			switch ((int)전용차로수)
			{
			case 1:
				return 1m;
			case 2:
				num = 1.02m;
				break;
			case 3:
				num = 1.1m;
				break;
			default:
				num = 1.15m;
				break;
			}
		}
		else
		{
			switch ((int)전용차로수)
			{
			case 1:
			case 2:
				return 1m;
			case 3:
				num = 1.05m;
				break;
			default:
				num = 1.08m;
				break;
			}
		}
		return num;
	}

	private decimal 좌회전직진환산계수(int index, string 좌회전형태Case)
	{
		decimal result = 1m;
		if (접근로결과[index].v대향직진교통량 == 0m)
		{
			return result;
		}
		decimal num = default(decimal);
		decimal num2 = default(decimal);
		decimal num3 = default(decimal);
		if (접근로결과[index].v비보호좌회전가능차량대수 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 비보호좌회전가능대수가 0입니다.(함수명:좌회전직진환산계수");
		}
		if (접근로결과[index].v좌회전보정교통량 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 좌회전보정교통량이 0입니다.(함수명:좌회전직진환산계수");
		}
		if (v주기 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 주기가 0입니다.(함수명:좌회전직진환산계수");
		}
		if (접근로결과[index].v접근로분석차로수 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 접근로분석차로수가 0입니다.(함수명:좌회전직진환산계수");
		}
		num = 접근로결과[index].v좌회전녹색시간 / v주기;
		num2 = 2200m / (접근로결과[index].v대향직진교통량 * 접근로결과[index].v비보호좌회전가능차량대수);
		if (좌회전형태Case.Equals("Case3"))
		{
			num3 = 2200m / (접근로결과[index].v대향직진교통량 * 접근로결과[index].v비보호좌회전가능차량대수) + 2200m * (1m - 접근로결과[index].v좌회전녹색시간) * 접근로결과[index].v대향직진교통량 / ((2200m * 접근로결과[index].v접근로분석차로수 - 접근로결과[index].v대향직진교통량) * 접근로결과[index].v좌회전보정교통량);
		}
		else if (좌회전형태Case.Equals("Case6"))
		{
			num3 = 2200m / (접근로결과[index].v대향직진교통량 * 접근로결과[index].v비보호좌회전가능차량대수) + 1m / 접근로결과[index].v좌회전보정교통량 * (2200m * (1m - num) * 접근로결과[index].v대향직진교통량 / (2200m * 접근로결과[index].v접근로분석차로수 - 접근로결과[index].v대향직진교통량) - 3600m * 접근로결과[index].v직진보정교통량 / (v주기 * 접근로결과[index].v접근로분석차로수 * 접근로결과[index].v좌회전보정교통량));
		}
		return (!(num3 < num2)) ? num3 : num2;
	}

	private decimal U턴직진환산계수(bool U턴전용차로유무, decimal 좌회전차로수, decimal U턴조사교통량, decimal 좌회전조사교통량)
	{
		decimal num = default(decimal);
		if (좌회전차로수 > 2m)
		{
			좌회전차로수 = 2m;
		}
		num = U턴조사교통량 / (좌회전조사교통량 * U턴조사교통량) * 100m;
		if (U턴전용차로유무)
		{
			num = 1m;
		}
		else if (좌회전차로수 == 1m)
		{
			if (num == 0m)
			{
				num = 1m;
			}
			else if (num > 0m && num < 10m)
			{
				num = 보간법(0m, 10m, num, 1m, 1.21m);
			}
			else if (num == 10m)
			{
				num = 1.21m;
			}
			else if (num > 10m && num < 20m)
			{
				num = 보간법(10m, 20m, num, 1.21m, 1.39m);
			}
			else if (num == 20m)
			{
				num = 1.39m;
			}
			else if (num > 20m && num < 30m)
			{
				num = 보간법(20m, 30m, num, 1.39m, 1.64m);
			}
			else if (num == 30m)
			{
				num = 1.64m;
			}
			else if (num > 30m && num < 40m)
			{
				num = 보간법(30m, 40m, num, 1.64m, 1.97m);
			}
			else if (num == 40m)
			{
				num = 1.97m;
			}
			else if (num > 40m && num < 50m)
			{
				num = 보간법(40m, 50m, num, 1.97m, 2.55m);
			}
			else if (num == 50m)
			{
				num = 2.55m;
			}
			else if (num > 50m && num < 60m)
			{
				num = 보간법(50m, 60m, num, 2.55m, 3.25m);
			}
			else if (num == 60m)
			{
				num = 3.25m;
			}
		}
		else if (좌회전차로수 == 2m)
		{
			if (num == 0m)
			{
				num = 1m;
			}
			else if (num > 0m && num < 10m)
			{
				num = 보간법(0m, 10m, num, 1m, 1.17m);
			}
			else if (num == 10m)
			{
				num = 1.17m;
			}
			else if (num > 10m && num < 20m)
			{
				num = 보간법(10m, 20m, num, 1.17m, 1.3m);
			}
			else if (num == 20m)
			{
				num = 1.3m;
			}
			else if (num > 20m && num < 30m)
			{
				num = 보간법(20m, 30m, num, 1.3m, 1.48m);
			}
			else if (num >= 30m)
			{
				num = 1.48m;
			}
		}
		else if (좌회전차로수 >= 3m)
		{
			throw new Exception("좌회전차로수가 분석대상을 벗어납니다. 2차로까지만 분석 가능합니다. (함수명: U턴직진환산계수)");
		}
		return num;
	}

	private string 우회전차로구분(int index)
	{
		string text = "우회전차로없음";
		bool v우회전도류화여부 = 접근로[index].v우회전도류화여부;
		bool flag = !(접근로결과[index].v우회전전체차로수 == 접근로결과[index].v우회전전용차로수);
		if (!flag)
		{
			if (v우회전도류화여부)
			{
				return text = "도류화전용우회전";
			}
			if (!v우회전도류화여부)
			{
				return text = "비도류화전용우회전";
			}
			return text = "우회전차로없음";
		}
		if (flag)
		{
			if (v우회전도류화여부)
			{
				return text = "도류화공용우회전";
			}
			if (!v우회전도류화여부)
			{
				return text = "비도류화공용우회전";
			}
			return text = "우회전차로없음";
		}
		return "우회전차로없음";
	}

	private decimal V_LF(string 좌회전형태, decimal 주기, decimal 접근로차로수, decimal 직진보정교통량, decimal 좌회전보정교통량)
	{
		decimal num = default(decimal);
		if (주기 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 주기가 0입니다.(함수명:V_LF)");
		}
		if (좌회전보정교통량 <= 0m)
		{
			throw new Exception("0으로 나눔 오류: 좌회전보정교통량이 0입니다.(함수명:V_LF)");
		}
		if (접근로차로수 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 접근로차로수가 0입니다.(함수명:V_LF)");
		}
		switch (좌회전형태)
		{
		case "Case4":
		case "Case6":
			return Math.Min(Convert.ToInt32(Math.Ceiling(3600m * 직진보정교통량 / (주기 * 접근로차로수 * 좌회전보정교통량))), Convert.ToInt32(Math.Ceiling(직진보정교통량 / 접근로차로수)));
		case "Case5":
			return Math.Min(Convert.ToInt32(Math.Ceiling(7200m * 직진보정교통량 / (주기 * (접근로차로수 - 1m) * 좌회전보정교통량))), Convert.ToInt32(Math.Ceiling(직진보정교통량 / 접근로차로수)));
		default:
			return default(decimal);
		}
	}

	private decimal V_RF(string 좌회전형태, decimal 주기, decimal 접근로차로수, decimal 직진보정교통량, decimal 우회전보정교통량)
	{
		decimal num = default(decimal);
		if (주기 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 주기가 0입니다.(함수명:V_RF)");
		}
		if (우회전보정교통량 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 우회전보정교통량이 0입니다.(함수명:V_RF)");
		}
		if (좌회전형태 == "Case5")
		{
			if (접근로차로수 == 1m)
			{
				throw new Exception("0으로 나눔 오류: (접근로차로수 - 1)이 0입니다.(함수명:V_RF)");
			}
			return Math.Min(Math.Ceiling(3600m * 직진보정교통량 / (주기 * (접근로차로수 - 1m) * 우회전보정교통량)), Math.Ceiling(직진보정교통량 / 접근로차로수));
		}
		if (접근로차로수 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 접근로차로수가 0입니다.(함수명:V_RF)");
		}
		return Math.Min(Math.Ceiling(3600m * 직진보정교통량 / (주기 * 접근로차로수 * 우회전보정교통량)), Math.Ceiling(직진보정교통량 / 접근로차로수));
	}

	private decimal V_STL(decimal 접근로차로수, decimal 종합좌회전직진환산계수, decimal 좌회전보정교통량, decimal 직진보정교통량, decimal 노변마찰종합영향계수)
	{
		return Math.Ceiling(1m / 접근로차로수 * (직진보정교통량 - 종합좌회전직진환산계수 * 좌회전보정교통량 * (접근로차로수 - 1m) + 노변마찰종합영향계수 / 1.63m));
	}

	private decimal V_STL(string 좌회전형태, decimal 접근로차로수, decimal 종합좌회전직진환산계수, decimal 우회전직진환산계수, decimal 좌회전보정교통량, decimal 직진보정교통량, decimal 우회전보정교통량)
	{
		decimal result = default(decimal);
		if (접근로차로수 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 접근로 차로수가 0입니다.(함수명:V_STL)");
		}
		switch (좌회전형태)
		{
		case "Case4":
		case "Case6":
			return Math.Ceiling(1m / 접근로차로수 * (직진보정교통량 + 우회전직진환산계수 * 우회전보정교통량 - 종합좌회전직진환산계수 * 좌회전보정교통량 * (접근로차로수 - 1m)));
		case "Case5":
			return Math.Ceiling(1m / 접근로차로수 * (2m * (직진보정교통량 + 우회전직진환산계수 * 우회전보정교통량) - 종합좌회전직진환산계수 * 좌회전보정교통량 * (접근로차로수 - 2m)));
		default:
			return result;
		}
	}

	private decimal V_STR(string 좌회전형태, decimal 접근로차로수, decimal 종합좌회전직진환산계수, decimal 우회전직진환산계수, decimal 좌회전보정교통량, decimal 직진보정교통량, decimal 우회전보정교통량)
	{
		decimal num = default(decimal);
		if (접근로차로수 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 접근로 차로수가 0입니다.(함수명:V_STR)");
		}
		switch (좌회전형태)
		{
		case "Case1":
		case "Case2":
		case "Case3":
			return Math.Ceiling(1m / 접근로차로수 * (직진보정교통량 - 우회전직진환산계수 * 우회전보정교통량 * (접근로차로수 - 1m)));
		default:
			return Math.Ceiling(1m / 접근로차로수 * (직진보정교통량 + 종합좌회전직진환산계수 * 좌회전보정교통량 - 우회전직진환산계수 * 우회전보정교통량 * (접근로차로수 - 1m)));
		}
	}

	private string 차로군분류(decimal 접근로전체차로수, bool 좌회전가능여부, bool 직진가능여부, bool 우회전가능여부, decimal 직진전용차로수, decimal V_LF, decimal V_RF, decimal V_STL, decimal V_STR, decimal 우회전보정교통량, decimal 좌회전보정교통량, decimal 직진보정교통량, decimal 좌회전차로수)
	{
		string result = "없음";
		if (접근로전체차로수 == 0m)
		{
			return result = "없음";
		}
		if (접근로전체차로수 == 1m)
		{
			if (좌회전가능여부 && 직진가능여부 && 우회전가능여부)
			{
				return result = "좌직우";
			}
			if (좌회전가능여부 && !직진가능여부 && 우회전가능여부)
			{
				return result = "좌우";
			}
			if (좌회전가능여부 && 직진가능여부 && !우회전가능여부)
			{
				return result = "좌직";
			}
			if (좌회전가능여부 && !직진가능여부 && !우회전가능여부)
			{
				return result = "좌";
			}
			if (!좌회전가능여부 && 직진가능여부 && 우회전가능여부)
			{
				return result = "직우";
			}
			if (!좌회전가능여부 && !직진가능여부 && 우회전가능여부)
			{
				return result = "우";
			}
			if (!좌회전가능여부 && 직진가능여부 && !우회전가능여부)
			{
				return result = "직";
			}
			if (!좌회전가능여부 && !직진가능여부 && !우회전가능여부)
			{
				return result = "없음";
			}
		}
		if (직진가능여부 && !좌회전가능여부 && !우회전가능여부)
		{
			return result = "직";
		}
		if (!직진가능여부 && 좌회전가능여부 && 우회전가능여부)
		{
			if (접근로전체차로수 == 좌회전차로수)
			{
				return result = "좌우";
			}
			return result = "좌_우";
		}
		if (!직진가능여부 && 좌회전가능여부 && !우회전가능여부)
		{
			return result = "좌";
		}
		if (!직진가능여부 && !좌회전가능여부 && 우회전가능여부)
		{
			return result = "우";
		}
		if (!직진가능여부 && !좌회전가능여부 && !우회전가능여부)
		{
			return result = "없음";
		}
		if (직진가능여부 && !좌회전가능여부 && 우회전가능여부)
		{
			if (V_STR == 0m && V_RF == 0m)
			{
				return result = "직_우";
			}
			if (V_STR > V_RF)
			{
				return result = "직우";
			}
			if (V_STR + V_RF > 우회전보정교통량 + 직진보정교통량)
			{
				return result = "직우";
			}
			if (우회전보정교통량 / 직진보정교통량 <= 0.05m)
			{
				return result = "직우";
			}
			return result = "직_우";
		}
		if (직진가능여부 && 좌회전가능여부)
		{
			if (V_STL == 0m && V_LF == 0m)
			{
				if (!우회전가능여부)
				{
					return result = "좌_직";
				}
				if (V_STR == 0m && V_RF == 0m)
				{
					return result = "좌_직_우";
				}
				if (V_STR > V_RF)
				{
					return result = "좌_직우";
				}
				if (V_STR + V_RF > 우회전보정교통량 + 직진보정교통량)
				{
					return result = "좌_직우";
				}
				if (우회전보정교통량 / 직진보정교통량 <= 0.05m)
				{
					return result = "좌_직우";
				}
				return result = "좌_직_우";
			}
			if (V_STL < V_LF)
			{
				if (V_STL + V_LF > 좌회전보정교통량)
				{
					if (!우회전가능여부)
					{
						return result = "좌직";
					}
					if (V_STR == 0m && V_RF == 0m)
					{
						return result = "좌직_우";
					}
					if (V_STR > V_RF)
					{
						return result = "좌직우";
					}
					if (V_STR + V_RF > 우회전보정교통량 + 직진보정교통량)
					{
						return result = "좌직우";
					}
					if (우회전보정교통량 / 직진보정교통량 < 0.05m)
					{
						return result = "좌직우";
					}
					return result = "좌직_우";
				}
				if (!우회전가능여부)
				{
					return result = "좌_직";
				}
				if (V_STR == 0m && V_RF == 0m)
				{
					return result = "좌_직_우";
				}
				if (V_STR > V_RF)
				{
					return result = "좌_직우";
				}
				if (V_STR + V_RF > 우회전보정교통량 + 직진보정교통량)
				{
					return result = "좌_직우";
				}
				if (우회전보정교통량 / 직진보정교통량 <= 0.05m)
				{
					return result = "좌_직우";
				}
				return result = "좌_직_우";
			}
			if (!우회전가능여부)
			{
				return result = "좌직";
			}
			if (V_STR == 0m && V_RF == 0m)
			{
				return result = "좌직_우";
			}
			if (V_STR > V_RF)
			{
				return result = "좌직우";
			}
			if (V_STR + V_RF > 우회전보정교통량 + 직진보정교통량)
			{
				return result = "좌직우";
			}
			if (우회전보정교통량 / 직진보정교통량 <= 0.05m)
			{
				return result = "좌직우";
			}
			return result = "좌직_우";
		}
		return result;
	}

	private string 좌회전차로군분류(string 차로군분류)
	{
		string text = "없음";
		switch (차로군분류)
		{
		case "좌":
		case "좌_우":
		case "좌_직":
		case "좌_직_우":
		case "좌_직우":
			return "실질";
		case "좌직":
		case "좌직_우":
			return "공용";
		case "좌직우":
		case "좌우":
			return "통합";
		default:
			return "없음";
		}
	}

	private string 우회전차로군분류(string 차로군분류)
	{
		string text = "없음";
		switch (차로군분류)
		{
		case "우":
		case "좌_우":
		case "직_우":
		case "좌_직_우":
		case "좌직_우":
			return "실질";
		case "직우":
		case "좌_직우":
			return "공용";
		case "좌직우":
		case "좌우":
			return "통합";
		default:
			return "없음";
		}
	}

	private decimal 직진보정계수(decimal 노변마찰종합영향계수, decimal 접근로전체차로수, decimal 좌회전차로수)
	{
		decimal num = default(decimal);
		decimal num2 = 접근로전체차로수 - 좌회전차로수;
		num = 1m - 노변마찰종합영향계수 / (3600m * num2);
		if (num > 1m)
		{
			num = 1m;
		}
		return num;
	}

	private decimal 포화교통류율산출(decimal 기본포화교통량, decimal 이동류차로수, decimal 회전보정계수, decimal 차로폭보정계수, decimal 경사보정계수, decimal 중차량보정계수, decimal 날씨보정계수)
	{
		return Convert.ToInt32(Math.Ceiling((double)(Convert.ToInt32(기본포화교통량) * Convert.ToInt32(이동류차로수)) * Convert.ToDouble(회전보정계수) * Convert.ToDouble(차로폭보정계수) * Convert.ToDouble(경사보정계수) * Convert.ToDouble(중차량보정계수) * Convert.ToDouble(날씨보정계수)));
	}

	private decimal 차로군교통량비(decimal 차로군교통량, decimal 차로군포화교통량)
	{
		decimal num = default(decimal);
		if (차로군포화교통량 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 차로군포화교통량이 0입니다.(함수명:차로군교통량비)");
		}
		return Math.Round(차로군교통량 / 차로군포화교통량, 3);
	}

	private decimal 유효녹색시간(decimal 녹색시간, decimal 진행연장시간, decimal 출발지연시간)
	{
		return 녹색시간 + 진행연장시간 - 출발지연시간;
	}

	private decimal 차로군녹색시간비(decimal 유효녹색시간, decimal 주기)
	{
		decimal num = default(decimal);
		if (주기 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 주기가 0입니다.(함수명:차로군녹색시간비)");
		}
		return Math.Round(유효녹색시간 / 주기, 3);
	}

	private decimal 차로군용량(decimal 포화교통량, decimal 녹색시간비)
	{
		return Convert.ToInt32(Math.Ceiling(포화교통량 * 녹색시간비));
	}

	private decimal 차로군포화도(decimal 차로군교통량, decimal 차로군용량)
	{
		if (차로군용량 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 차로군용량이 0입니다.(함수명:차로군포화도)");
		}
		decimal num = default(decimal);
		num = 차로군교통량 / 차로군용량;
		string value = $"{num:f2}";
		return Convert.ToDecimal(value);
	}

	private string 추가지체유형판단(decimal 초기대기차량대수, decimal 차로군포화도, decimal 차로군용량, decimal 분석시간)
	{
		string result = "없음";
		if (초기대기차량대수 == 0m)
		{
			return result;
		}
		decimal num = (1m - 차로군포화도) * 차로군용량 * 분석시간;
		return (num > 초기대기차량대수) ? "유형Ⅰ" : ((!(num > 0m)) ? "유형Ⅲ" : "유형Ⅱ");
	}

	private decimal 균일지체(decimal 초기차량대수, string 추가지체유형, decimal 주기, decimal 차로군녹색시간비, decimal 차로군포화도, decimal 적색신호시간, decimal 교통량비, decimal 분석시간, decimal 포화교통량)
	{
		decimal d = default(decimal);
		if (초기차량대수 == 0m)
		{
			d = 0.5m * 주기 * (1m - 차로군녹색시간비) * (1m - 차로군녹색시간비) / (1m - ((차로군포화도 < 1m) ? 차로군포화도 : 1m) * 차로군녹색시간비);
		}
		else
		{
			switch (추가지체유형)
			{
			case "유형Ⅰ":
				d = (decimal)Math.Pow(Convert.ToInt32(적색신호시간), 2.0) / (2m * 주기 * (1m - 교통량비)) + 초기차량대수 * 적색신호시간 / (2m * 분석시간 * 포화교통량 * (1m - 교통량비));
				break;
			case "유형Ⅱ":
			case "유형Ⅲ":
				d = 적색신호시간 / 2m;
				break;
			}
		}
		return Math.Round(d, 1);
	}

	private decimal 증분지체(decimal 분석시간, decimal 차로군포화도, decimal 차로군용량)
	{
		decimal num = default(decimal);
		if (분석시간 == 0m)
		{
			throw new Exception("0으로 나눔 오류: 분석시간이 0입니다.(함수명:증분지체)");
		}
		double num2 = 0.0;
		num2 = Convert.ToDouble((차로군포화도 - 1m) * (차로군포화도 - 1m) + 4m * 차로군포화도 / (차로군용량 * 분석시간));
		num = 900m * 분석시간 * (차로군포화도 - 1m + (decimal)Math.Sqrt(num2));
		return Math.Round(num, 1);
	}

	private decimal 추가지체(decimal 초기차량대수, string 추가지체유형, decimal 차로군용량, decimal 분석시간, decimal 차로군교통량, decimal 차로군포화도)
	{
		decimal num = default(decimal);
		if (초기차량대수 == 0m)
		{
			return num;
		}
		switch (추가지체유형)
		{
		case "유형Ⅰ":
			num = 1800m * 초기차량대수 * 초기차량대수 / (차로군용량 * 분석시간 * (차로군용량 - 차로군교통량));
			break;
		case "유형Ⅱ":
			num = 3600m * 초기차량대수 / 차로군용량 - 1800m * 분석시간 * (1m - 차로군포화도);
			break;
		case "유형Ⅲ":
			num = 3600m * 초기차량대수 / 차로군용량;
			break;
		}
		return Math.Round(num, 1);
	}

	private decimal 실질LT차로군대기차량수(int 접근로번호)
	{
		decimal result = default(decimal);
		for (int i = 0; (decimal)i < 접근로[접근로번호].v접근로전체차로수 && 접근로[접근로번호].v차로유형[i] != 0; i++)
		{
			if (접근로[접근로번호].v차로유형[i] == 3 || 접근로[접근로번호].v차로유형[i] == 5 || 접근로[접근로번호].v차로유형[i] == 8)
			{
				result += 접근로[접근로번호].v초기대기차량대수[i];
			}
		}
		return result;
	}

	private decimal 실질RT차로군대기차량수(int 접근로번호)
	{
		decimal result = default(decimal);
		for (int i = 0; (decimal)i < 접근로[접근로번호].v접근로전체차로수 && 접근로[접근로번호].v차로유형[i] != 0; i++)
		{
			if (접근로[접근로번호].v차로유형[i] == 10 || 접근로[접근로번호].v차로유형[i] == 7)
			{
				result += 접근로[접근로번호].v초기대기차량대수[i];
			}
		}
		return result;
	}

	private decimal 실질TH차로군대기차량수(int 접근로번호)
	{
		decimal result = default(decimal);
		for (int i = 0; (decimal)i < 접근로[접근로번호].v접근로전체차로수 && 접근로[접근로번호].v차로유형[i] != 0; i++)
		{
			if (접근로[접근로번호].v차로유형[i] == 4 || 접근로[접근로번호].v차로유형[i] == 6)
			{
				result += 접근로[접근로번호].v초기대기차량대수[i];
			}
		}
		return result;
	}

	private decimal 공용LT차로군대기차량수(int 접근로번호)
	{
		decimal result = default(decimal);
		for (int i = 0; (decimal)i < 접근로[접근로번호].v접근로전체차로수 && 접근로[접근로번호].v차로유형[i] != 0; i++)
		{
			if (접근로[접근로번호].v차로유형[i] == 3 || 접근로[접근로번호].v차로유형[i] == 5 || 접근로[접근로번호].v차로유형[i] == 4 || 접근로[접근로번호].v차로유형[i] == 6 || 접근로[접근로번호].v차로유형[i] == 8)
			{
				result += 접근로[접근로번호].v초기대기차량대수[i];
			}
		}
		return result;
	}

	private decimal 공용RT차로군대기차량수(int 접근로번호)
	{
		decimal result = default(decimal);
		for (int i = 0; (decimal)i < 접근로[접근로번호].v접근로전체차로수 && 접근로[접근로번호].v차로유형[i] != 0; i++)
		{
			if (접근로[접근로번호].v차로유형[i] == 4 || 접근로[접근로번호].v차로유형[i] == 6 || 접근로[접근로번호].v차로유형[i] == 10 || 접근로[접근로번호].v차로유형[i] == 7)
			{
				result += 접근로[접근로번호].v초기대기차량대수[i];
			}
		}
		return result;
	}

	private decimal 통합차로군대기차량수(int 접근로번호)
	{
		decimal result = default(decimal);
		for (int i = 0; (decimal)i < 접근로[접근로번호].v접근로전체차로수 && 접근로[접근로번호].v차로유형[i] != 0; i++)
		{
			if (접근로[접근로번호].v차로유형[i] == 3 || 접근로[접근로번호].v차로유형[i] == 4 || 접근로[접근로번호].v차로유형[i] == 5 || 접근로[접근로번호].v차로유형[i] == 6 || 접근로[접근로번호].v차로유형[i] == 7 || 접근로[접근로번호].v차로유형[i] == 8 || 접근로[접근로번호].v차로유형[i] == 9 || 접근로[접근로번호].v차로유형[i] == 10 || 접근로[접근로번호].v차로유형[i] == 11)
			{
				result += 접근로[접근로번호].v초기대기차량대수[i];
			}
		}
		return result;
	}

	private void 공사중보정계수(int i, string 차로군, decimal 유효녹색시간, decimal 포화교통류율S_i, decimal 접근로전체차로수)
	{
		decimal v차량정지시차두공간간격 = 접근로[i].v차량정지시차두공간간격;
		decimal v포화차두시간 = 접근로[i].v포화차두시간;
		decimal v공사중전체차로수 = 접근로[i].v공사중전체차로수;
		decimal v점용차로수 = 접근로[i].v점용차로수;
		decimal v공사구간이격거리 = 접근로[i].v공사구간이격거리;
		decimal v공사구간길이 = 접근로[i].v공사구간길이;
		decimal v공사구간테이퍼길이 = 접근로[i].v공사구간테이퍼길이;
		decimal v충격파속도 = 접근로[i].v충격파속도;
		decimal v공사교차로폭 = 접근로[i].v공사교차로폭;
		decimal v평균이동속도 = 접근로[i].v평균이동속도;
		decimal v용량감소지수 = 접근로[i].v용량감소지수;
		decimal v공사중차로폭 = 접근로[i].v공사중차로폭;
		decimal num = default(decimal);
		if (접근로[i].v공사유무)
		{
			if (접근로[i].v상하류부구분.Equals("상류부"))
			{
				if (접근로[i].v공사중유형.Equals("차로점용") || 접근로[i].v공사중유형.Equals("차로점용(교대통행)"))
				{
					if (접근로[i].v포화차두시간 == 0m)
					{
						throw new Exception("0으로 나눔 오류: 포화차두시간이 0입니다.(함수명:공사중보정계수)");
					}
					if (접근로[i].v차량정지시차두공간간격 == 0m)
					{
						throw new Exception("0으로 나눔 오류: 차량정지시차두공간간격 0입니다.(함수명:공사중보정계수)");
					}
					if (접근로[i].v공사중전체차로수 == 0m)
					{
						throw new Exception("0으로 나눔 오류: 공사중전체차로수 0입니다.(함수명:공사중보정계수)");
					}
					num = 유효녹색시간 / 접근로[i].v포화차두시간 * 접근로[i].v차량정지시차두공간간격;
					decimal num2 = default(decimal);
					bool flag = false;
					flag = !(num <= v공사구간이격거리);
					switch (차로군)
					{
					case "좌":
						if (flag)
						{
							접근로결과[i].v차로점용유형1 = "유형Ⅱ";
							num2 = (v공사구간이격거리 * v공사중전체차로수 - v차량정지시차두공간간격 * v점용차로수 + v용량감소지수 * (num - v공사구간이격거리 + v공사구간길이 * ((1m - v용량감소지수) / v용량감소지수)) * (v공사중전체차로수 - v점용차로수)) / v차량정지시차두공간간격 * (3600m / (유효녹색시간 * v공사중전체차로수));
							num2 = Math.Round(num2, 0);
							접근로결과[i].v차로군용량감소율1 = Math.Round(num2 / 포화교통류율S_i, 1);
						}
						else
						{
							접근로결과[i].v차로점용유형1 = "유형Ⅰ";
							num2 = (유효녹색시간 * v차량정지시차두공간간격 / v포화차두시간 * v공사중전체차로수 - v차량정지시차두공간간격 * v점용차로수) / v차량정지시차두공간간격 * (3600m / (유효녹색시간 * v공사중전체차로수));
							num2 = Math.Round(num2, 0);
							접근로결과[i].v차로군용량감소율1 = Math.Round(num2 / 포화교통류율S_i, 1);
						}
						break;
					case "직":
					case "좌직":
					case "직우":
					case "좌직우":
					case "좌우":
						if (flag)
						{
							접근로결과[i].v차로점용유형2 = "유형Ⅱ";
							num2 = (v공사구간이격거리 * v공사중전체차로수 - v차량정지시차두공간간격 * v점용차로수 + v용량감소지수 * (num - v공사구간이격거리 + v공사구간길이 * ((1m - v용량감소지수) / v용량감소지수)) * (v공사중전체차로수 - v점용차로수)) / v차량정지시차두공간간격 * (3600m / (유효녹색시간 * v공사중전체차로수));
							num2 = Math.Round(num2, 0);
							접근로결과[i].v차로군용량감소율2 = Math.Round(num2 / 포화교통류율S_i, 1);
						}
						else
						{
							접근로결과[i].v차로점용유형2 = "유형Ⅰ";
							num2 = (유효녹색시간 * v차량정지시차두공간간격 / v포화차두시간 * v공사중전체차로수 - v차량정지시차두공간간격 * v점용차로수) / v차량정지시차두공간간격 * (3600m / (유효녹색시간 * v공사중전체차로수));
							num2 = Math.Round(num2, 0);
							접근로결과[i].v차로군용량감소율2 = Math.Round(num2 / 포화교통류율S_i, 1);
						}
						break;
					case "우":
						if (flag)
						{
							접근로결과[i].v차로점용유형3 = "유형Ⅱ";
							num2 = (v공사구간이격거리 * v공사중전체차로수 - v차량정지시차두공간간격 * v점용차로수 + v용량감소지수 * (num - v공사구간이격거리 + v공사구간길이 * ((1m - v용량감소지수) / v용량감소지수)) * (v공사중전체차로수 - v점용차로수)) / v차량정지시차두공간간격 * (3600m / (유효녹색시간 * v공사중전체차로수));
							num2 = Math.Round(num2, 0);
							접근로결과[i].v차로군용량감소율3 = Math.Round(num2 / 포화교통류율S_i, 1);
						}
						else
						{
							접근로결과[i].v차로점용유형3 = "유형Ⅰ";
							num2 = (유효녹색시간 * v차량정지시차두공간간격 / v포화차두시간 * v공사중전체차로수 - v차량정지시차두공간간격 * v점용차로수) / v차량정지시차두공간간격 * (3600m / (유효녹색시간 * v공사중전체차로수));
							num2 = Math.Round(num2, 0);
							접근로결과[i].v차로군용량감소율3 = Math.Round(num2 / 포화교통류율S_i, 1);
						}
						break;
					}
				}
				else if (접근로[i].v공사중유형.Equals("차로폭축소"))
				{
					switch (차로군)
					{
					case "좌":
						if (v공사중차로폭 >= 0m && v공사중차로폭 < 2.6m)
						{
							접근로결과[i].v차로군용량감소율1 = 0.88m;
						}
						else if (v공사중차로폭 >= 2.6m && v공사중차로폭 < 3m)
						{
							접근로결과[i].v차로군용량감소율1 = 0.94m;
						}
						else
						{
							접근로결과[i].v차로군용량감소율1 = 1m;
						}
						break;
					case "직":
					case "좌직":
					case "직우":
					case "좌직우":
					case "좌우":
						if (v공사중차로폭 >= 0m && v공사중차로폭 < 2.6m)
						{
							접근로결과[i].v차로군용량감소율2 = 0.88m;
						}
						else if (v공사중차로폭 >= 2.6m && v공사중차로폭 < 3m)
						{
							접근로결과[i].v차로군용량감소율2 = 0.94m;
						}
						else
						{
							접근로결과[i].v차로군용량감소율2 = 1m;
						}
						break;
					case "우":
						if (v공사중차로폭 >= 0m && v공사중차로폭 < 2.6m)
						{
							접근로결과[i].v차로군용량감소율3 = 0.88m;
						}
						else if (v공사중차로폭 >= 2.6m && v공사중차로폭 < 3m)
						{
							접근로결과[i].v차로군용량감소율3 = 0.94m;
						}
						else
						{
							접근로결과[i].v차로군용량감소율3 = 1m;
						}
						break;
					}
				}
				else if (접근로[i].v공사중유형.Equals("차로(측방)이동") || 접근로[i].v공사중유형.Equals("복공판"))
				{
					switch (차로군)
					{
					case "좌":
						접근로결과[i].v차로군용량감소율1 = 0.9m;
						break;
					case "직":
					case "좌직":
					case "직우":
					case "좌직우":
					case "좌우":
						접근로결과[i].v차로군용량감소율2 = 0.9m;
						break;
					case "우":
						접근로결과[i].v차로군용량감소율3 = 0.9m;
						break;
					}
				}
			}
			else if (접근로[i].v공사중유형.Equals("차로점용") || 접근로[i].v공사중유형.Equals("차로점용(교대통행)"))
			{
				if (접근로[i].v포화차두시간 == 0m)
				{
					throw new Exception("0으로 나눔 오류: 포화차두시간이 0입니다.(함수명:공사중보정계수)");
				}
				if (접근로[i].v차량정지시차두공간간격 == 0m)
				{
					throw new Exception("0으로 나눔 오류: 차량정지시차두공간간격 0입니다.(함수명:공사중보정계수)");
				}
				if (접근로[i].v공사중전체차로수 == 0m)
				{
					throw new Exception("0으로 나눔 오류: 공사중전체차로수 0입니다.(함수명:공사중보정계수)");
				}
				decimal num3 = default(decimal);
				decimal num4 = default(decimal);
				num3 = (v공사구간테이퍼길이 + v공사구간이격거리 + v공사교차로폭) / v평균이동속도;
				num4 = (v공사구간이격거리 + 0.5m * v공사교차로폭) / v충격파속도;
				if (num3 < 0m || num4 < 0m)
				{
					throw new Exception("계산된 순방향도달시간 or 충격파역진시간 값이 0 미만입니다. (함수명:공사중보정계수)");
				}
				decimal num5 = default(decimal);
				decimal num6 = num3 + num4 + 1m;
				bool flag2 = false;
				flag2 = !(num6 >= 유효녹색시간);
				switch (차로군)
				{
				case "좌":
					if (flag2)
					{
						접근로결과[i].v차로점용유형1 = "유형Ⅳ";
						num5 = (num6 / v포화차두시간 * v공사중전체차로수 + (유효녹색시간 - num6) / v포화차두시간 * v용량감소지수 * (v공사중전체차로수 - v점용차로수)) * (3600m / (유효녹색시간 * v공사중전체차로수));
						num5 = Math.Round(num5, 0);
						접근로결과[i].v차로군용량감소율1 = Math.Round(num5 / 포화교통류율S_i, 1);
					}
					else
					{
						접근로결과[i].v차로점용유형1 = "유형Ⅲ";
						num5 = 3600m / v포화차두시간;
						num5 = Math.Round(num5, 0);
						접근로결과[i].v차로군용량감소율1 = Math.Round(num5 / 포화교통류율S_i, 1);
					}
					break;
				case "직":
				case "좌직":
				case "직우":
				case "좌직우":
					if (flag2)
					{
						접근로결과[i].v차로점용유형2 = "유형Ⅳ";
						num5 = (num6 / v포화차두시간 * v공사중전체차로수 + (유효녹색시간 - num6) / v포화차두시간 * v용량감소지수 * (v공사중전체차로수 - v점용차로수)) * (3600m / (유효녹색시간 * v공사중전체차로수));
						num5 = Math.Round(num5, 0);
						접근로결과[i].v차로군용량감소율2 = Math.Round(num5 / 포화교통류율S_i, 1);
					}
					else
					{
						접근로결과[i].v차로점용유형2 = "유형Ⅲ";
						num5 = 3600m / v포화차두시간;
						num5 = Math.Round(num5, 0);
						접근로결과[i].v차로군용량감소율2 = Math.Round(num5 / 포화교통류율S_i, 1);
					}
					break;
				case "우":
					if (flag2)
					{
						접근로결과[i].v차로점용유형3 = "유형Ⅳ";
						num5 = (num6 / v포화차두시간 * v공사중전체차로수 + (유효녹색시간 - num6) / v포화차두시간 * v용량감소지수 * (v공사중전체차로수 - v점용차로수)) * (3600m / (유효녹색시간 * v공사중전체차로수));
						num5 = Math.Round(num5, 0);
						접근로결과[i].v차로군용량감소율3 = Math.Round(num5 / 포화교통류율S_i, 1);
					}
					else
					{
						접근로결과[i].v차로점용유형3 = "유형Ⅲ";
						num5 = 3600m / v포화차두시간;
						num5 = Math.Round(num5, 0);
						접근로결과[i].v차로군용량감소율3 = Math.Round(num5 / 포화교통류율S_i, 1);
					}
					break;
				}
			}
			else if (접근로[i].v공사중유형.Equals("차로폭축소"))
			{
				switch (차로군)
				{
				case "좌":
					if (v공사중차로폭 >= 0m && v공사중차로폭 < 2.6m)
					{
						접근로결과[i].v차로군용량감소율1 = 0.88m;
					}
					else if (v공사중차로폭 >= 2.6m && v공사중차로폭 < 3m)
					{
						접근로결과[i].v차로군용량감소율1 = 0.94m;
					}
					else
					{
						접근로결과[i].v차로군용량감소율1 = 1m;
					}
					break;
				case "직":
				case "좌직":
				case "직우":
				case "좌직우":
				case "좌우":
					if (v공사중차로폭 >= 0m && v공사중차로폭 < 2.6m)
					{
						접근로결과[i].v차로군용량감소율2 = 0.88m;
					}
					else if (v공사중차로폭 >= 2.6m && v공사중차로폭 < 3m)
					{
						접근로결과[i].v차로군용량감소율2 = 0.94m;
					}
					else
					{
						접근로결과[i].v차로군용량감소율2 = 1m;
					}
					break;
				case "우":
					if (v공사중차로폭 >= 0m && v공사중차로폭 < 2.6m)
					{
						접근로결과[i].v차로군용량감소율3 = 0.88m;
					}
					else if (v공사중차로폭 >= 2.6m && v공사중차로폭 < 3m)
					{
						접근로결과[i].v차로군용량감소율3 = 0.94m;
					}
					else
					{
						접근로결과[i].v차로군용량감소율3 = 1m;
					}
					break;
				}
			}
			else if (접근로[i].v공사중유형.Equals("차로(측방)이동") || 접근로[i].v공사중유형.Equals("복공판"))
			{
				switch (차로군)
				{
				case "좌":
					접근로결과[i].v차로군용량감소율1 = 0.9m;
					break;
				case "직":
				case "좌직":
				case "직우":
				case "좌직우":
				case "좌우":
					접근로결과[i].v차로군용량감소율2 = 0.9m;
					break;
				case "우":
					접근로결과[i].v차로군용량감소율3 = 0.9m;
					break;
				}
			}
		}
		else
		{
			접근로결과[i].v차로군용량감소율1 = 1m;
			접근로결과[i].v차로군용량감소율2 = 1m;
			접근로결과[i].v차로군용량감소율3 = 1m;
		}
	}

	public void 차로군분석()
	{
		try
		{
			for (int i = 0; i < 8; i++)
			{
				if (v접근로활성[i])
				{
					if (접근로[i].v공사유무 && 접근로[i].v공사중유형.Equals("차로점용(도로폐쇄)"))
					{
						공사중해당접근로결과데이터초기화(i);
						continue;
					}
					string[] array = 접근로[i].v차로군분류.Split(new char[1] { '_' });
					string[] array2 = array;
					foreach (string text in array2)
					{
						decimal num = default(decimal);
						decimal num2 = default(decimal);
						switch (text)
						{
						case "없음":
							num = default(decimal);
							접근로결과[i].v접근로구분1 = string.Empty;
							접근로결과[i].v접근로구분2 = string.Empty;
							접근로결과[i].v접근로구분3 = string.Empty;
							접근로결과[i].v포화교통량1 = default(decimal);
							접근로결과[i].v포화교통량2 = default(decimal);
							접근로결과[i].v포화교통량3 = default(decimal);
							접근로결과[i].v차로군교통량비_yi_1 = default(decimal);
							접근로결과[i].v차로군교통량비_yi_2 = default(decimal);
							접근로결과[i].v차로군교통량비_yi_3 = default(decimal);
							접근로결과[i].v차로군녹색시간비1 = default(decimal);
							접근로결과[i].v차로군녹색시간비2 = default(decimal);
							접근로결과[i].v차로군녹색시간비3 = default(decimal);
							접근로결과[i].v차로군용량1 = default(decimal);
							접근로결과[i].v차로군용량2 = default(decimal);
							접근로결과[i].v차로군용량3 = default(decimal);
							접근로결과[i].v차로군초기대기차량대수1 = default(decimal);
							접근로결과[i].v차로군초기대기차량대수2 = default(decimal);
							접근로결과[i].v차로군초기대기차량대수3 = default(decimal);
							접근로결과[i].v차로군추가지체유형1 = "없음";
							접근로결과[i].v차로군추가지체유형2 = "없음";
							접근로결과[i].v차로군추가지체유형3 = "없음";
							접근로결과[i].v차로군교통량1 = default(decimal);
							접근로결과[i].v차로군교통량2 = default(decimal);
							접근로결과[i].v차로군교통량3 = default(decimal);
							접근로결과[i].v차로군균일지체1 = default(decimal);
							접근로결과[i].v차로군균일지체2 = default(decimal);
							접근로결과[i].v차로군균일지체3 = default(decimal);
							접근로결과[i].v차로군증분지체1 = default(decimal);
							접근로결과[i].v차로군증분지체2 = default(decimal);
							접근로결과[i].v차로군증분지체3 = default(decimal);
							접근로결과[i].v차로군추가지체1 = default(decimal);
							접근로결과[i].v차로군추가지체2 = default(decimal);
							접근로결과[i].v차로군추가지체3 = default(decimal);
							접근로결과[i].v차로군연동계수1 = default(decimal);
							접근로결과[i].v차로군연동계수2 = default(decimal);
							접근로결과[i].v차로군연동계수3 = default(decimal);
							break;
						case "좌":
							num = 접근로결과[i].v차로군교통량_실질LT차로군;
							접근로결과[i].v차로군교통량1 = num;
							접근로결과[i].v접근로구분1 = "좌";
							접근로결과[i].v포화교통량1 = 포화교통류율산출(접근로[i].v좌회전기본포화교통량, 접근로결과[i].v좌회전전체차로수, 접근로결과[i].v좌회전회전보정계수_f_LT, 접근로결과[i].v차로폭보정계수_f_w, 접근로결과[i].v경사보정계수_f_g, 접근로결과[i].v중차량보정계수_f_HV, v날씨보정계수);
							if (접근로결과[i].v좌회전녹색시간 == 0m)
							{
								num2 = 유효녹색시간(접근로[i].v비보호전용좌회전녹색시간, v진행연장시간, v출발지연시간);
								접근로결과[i].v차로군녹색시간비1 = 차로군녹색시간비(num2, v주기);
							}
							else
							{
								num2 = 유효녹색시간(접근로결과[i].v좌회전녹색시간, v진행연장시간, v출발지연시간);
								접근로결과[i].v차로군녹색시간비1 = 차로군녹색시간비(num2, v주기);
							}
							if (활성접근로카운트() == 3)
							{
								if (접근로[i].v공사중이동류_LT)
								{
									공사중보정계수(i, text, num2, 접근로[i].v좌회전기본포화교통량, 접근로[i].v접근로전체차로수);
								}
								else
								{
									접근로결과[i].v차로군용량감소율1 = 1m;
								}
							}
							else if (접근로[i].v공사중이동류_LT)
							{
								공사중보정계수(i, text, num2, 접근로[i].v좌회전기본포화교통량, 접근로[i].v접근로전체차로수);
							}
							else
							{
								접근로결과[i].v차로군용량감소율1 = 1m;
							}
							접근로결과[i].v포화교통량1 = 접근로결과[i].v포화교통량1 * 접근로결과[i].v차로군용량감소율1;
							접근로결과[i].v차로군교통량비_yi_1 = 차로군교통량비(num, 접근로결과[i].v포화교통량1);
							접근로결과[i].v차로군용량1 = 차로군용량(접근로결과[i].v포화교통량1, 접근로결과[i].v차로군녹색시간비1);
							접근로결과[i].v차로군포화도1 = 차로군포화도(num, 접근로결과[i].v차로군용량1);
							접근로결과[i].v차로군초기대기차량대수1 = 실질LT차로군대기차량수(i);
							접근로결과[i].v차로군추가지체유형1 = 추가지체유형판단(접근로결과[i].v차로군초기대기차량대수1, 접근로결과[i].v차로군포화도1, 접근로결과[i].v차로군용량1, v분석시간);
							접근로결과[i].v차로군균일지체1 = 균일지체(접근로결과[i].v차로군초기대기차량대수1, 접근로결과[i].v차로군추가지체유형1, v주기, 접근로결과[i].v차로군녹색시간비1, 접근로결과[i].v차로군포화도1, v주기 - ((접근로결과[i].v좌회전녹색시간 == 0m) ? 접근로[i].v비보호전용좌회전녹색시간 : 접근로결과[i].v좌회전녹색시간), 접근로결과[i].v차로군교통량비_yi_1, v분석시간, 접근로결과[i].v포화교통량1);
							접근로결과[i].v차로군증분지체1 = 증분지체(v분석시간, 접근로결과[i].v차로군포화도1, 접근로결과[i].v차로군용량1);
							접근로결과[i].v차로군추가지체1 = 추가지체(접근로결과[i].v차로군초기대기차량대수1, 접근로결과[i].v차로군추가지체유형1, 접근로결과[i].v차로군용량1, v분석시간, num, 접근로결과[i].v차로군포화도1);
							if (접근로결과[i].v좌회전전용차로수 >= 1m && 접근로결과[i].v직진전체차로수 >= 1m)
							{
								접근로결과[i].v차로군연동계수1 = 1m;
							}
							else if (접근로[i].v옵셋 <= 0m)
							{
								접근로결과[i].v차로군연동계수1 = 1m;
							}
							else
							{
								접근로결과[i].v차로군연동계수1 = 연동계수산출(접근로결과[i].vTVO, 접근로결과[i].v차로군녹색시간비1);
							}
							break;
						case "직":
							num = 접근로결과[i].v차로군교통량_실질TH차로군;
							접근로결과[i].v차로군교통량2 = num;
							접근로결과[i].v접근로구분2 = "직";
							접근로결과[i].v포화교통량2 = 포화교통류율산출(접근로[i].v직진기본포화교통량, 접근로결과[i].v직진전용차로수, 접근로결과[i].v3지_직진보정계수_f_TH, 접근로결과[i].v차로폭보정계수_f_w, 접근로결과[i].v경사보정계수_f_g, 접근로결과[i].v중차량보정계수_f_HV, v날씨보정계수);
							num2 = 유효녹색시간(접근로결과[i].v직진녹색시간, v진행연장시간, v출발지연시간);
							if (활성접근로카운트() == 3)
							{
								if (접근로[i].v공사중이동류_TH)
								{
									공사중보정계수(i, text, num2, 접근로[i].v직진기본포화교통량, 접근로[i].v접근로전체차로수);
								}
								else
								{
									접근로결과[i].v차로군용량감소율2 = 1m;
								}
							}
							else if (접근로[i].v공사중이동류_TH)
							{
								공사중보정계수(i, text, num2, 접근로[i].v직진기본포화교통량, 접근로[i].v접근로전체차로수);
							}
							else
							{
								접근로결과[i].v차로군용량감소율2 = 1m;
							}
							접근로결과[i].v포화교통량2 = 접근로결과[i].v포화교통량2 * 접근로결과[i].v차로군용량감소율2;
							접근로결과[i].v차로군교통량비_yi_2 = 차로군교통량비(num, 접근로결과[i].v포화교통량2);
							접근로결과[i].v차로군녹색시간비2 = 차로군녹색시간비(num2, v주기);
							접근로결과[i].v차로군용량2 = 차로군용량(접근로결과[i].v포화교통량2, 접근로결과[i].v차로군녹색시간비2);
							접근로결과[i].v차로군포화도2 = 차로군포화도(num, 접근로결과[i].v차로군용량2);
							접근로결과[i].v차로군초기대기차량대수2 = 실질TH차로군대기차량수(i);
							접근로결과[i].v차로군추가지체유형2 = 추가지체유형판단(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군포화도2, 접근로결과[i].v차로군용량2, v분석시간);
							접근로결과[i].v차로군균일지체2 = 균일지체(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군추가지체유형2, v주기, 접근로결과[i].v차로군녹색시간비2, 접근로결과[i].v차로군포화도2, v주기 - 접근로결과[i].v직진녹색시간, 접근로결과[i].v차로군교통량비_yi_2, v분석시간, 접근로결과[i].v포화교통량2);
							접근로결과[i].v차로군증분지체2 = 증분지체(v분석시간, 접근로결과[i].v차로군포화도2, 접근로결과[i].v차로군용량2);
							접근로결과[i].v차로군추가지체2 = 추가지체(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군추가지체유형2, 접근로결과[i].v차로군용량2, v분석시간, num, 접근로결과[i].v차로군포화도2);
							if (접근로[i].v옵셋 <= 0m)
							{
								접근로결과[i].v차로군연동계수2 = 1m;
							}
							else
							{
								접근로결과[i].v차로군연동계수2 = 연동계수산출(접근로결과[i].vTVO, 접근로결과[i].v차로군녹색시간비2);
							}
							break;
						case "우":
							num = 접근로결과[i].v차로군교통량_실질RT차로군;
							접근로결과[i].v차로군교통량3 = num;
							접근로결과[i].v접근로구분3 = "우";
							접근로결과[i].v포화교통량3 = 포화교통류율산출(접근로[i].v우회전기본포화교통량, 접근로결과[i].v우회전전체차로수, 접근로결과[i].v우회전회전보정계수_f_RT, 접근로결과[i].v차로폭보정계수_f_w, 접근로결과[i].v경사보정계수_f_g, 접근로결과[i].v중차량보정계수_f_HV, v날씨보정계수);
							if (접근로[i].v차로군분류.Equals("우"))
							{
								접근로결과[i].v차로군녹색시간비3 = 1m;
							}
							else if (접근로[i].v전용우회전녹색시간 > 0m)
							{
								num2 = 유효녹색시간(접근로[i].v전용우회전녹색시간, v진행연장시간, v출발지연시간);
								접근로결과[i].v차로군녹색시간비3 = 차로군녹색시간비(num2, v주기);
							}
							else
							{
								num2 = 유효녹색시간(접근로결과[i].v우회전녹색시간, v진행연장시간, v출발지연시간);
								접근로결과[i].v차로군녹색시간비3 = 차로군녹색시간비(num2, v주기);
							}
							if (활성접근로카운트() == 3)
							{
								if (접근로[i].v공사중이동류_RT)
								{
									공사중보정계수(i, text, num2, 접근로[i].v우회전기본포화교통량, 접근로[i].v접근로전체차로수);
								}
								else
								{
									접근로결과[i].v차로군용량감소율3 = 1m;
								}
							}
							else if (접근로[i].v공사중이동류_RT)
							{
								공사중보정계수(i, text, num2, 접근로[i].v우회전기본포화교통량, 접근로[i].v접근로전체차로수);
							}
							else
							{
								접근로결과[i].v차로군용량감소율3 = 1m;
							}
							접근로결과[i].v포화교통량3 = 접근로결과[i].v포화교통량3 * 접근로결과[i].v차로군용량감소율3;
							접근로결과[i].v차로군교통량비_yi_3 = 차로군교통량비(num, 접근로결과[i].v포화교통량3);
							접근로결과[i].v차로군용량3 = 차로군용량(접근로결과[i].v포화교통량3, 접근로결과[i].v차로군녹색시간비3);
							접근로결과[i].v차로군포화도3 = 차로군포화도(num, 접근로결과[i].v차로군용량3);
							접근로결과[i].v차로군초기대기차량대수3 = 실질RT차로군대기차량수(i);
							접근로결과[i].v차로군추가지체유형3 = 추가지체유형판단(접근로결과[i].v차로군초기대기차량대수3, 접근로결과[i].v차로군포화도3, 접근로결과[i].v차로군용량3, v분석시간);
							접근로결과[i].v차로군균일지체3 = 균일지체(접근로결과[i].v차로군초기대기차량대수3, 접근로결과[i].v차로군추가지체유형3, v주기, 접근로결과[i].v차로군녹색시간비3, 접근로결과[i].v차로군포화도3, v주기 - 접근로결과[i].v우회전녹색시간, 접근로결과[i].v차로군교통량비_yi_3, v분석시간, 접근로결과[i].v포화교통량3);
							접근로결과[i].v차로군증분지체3 = 증분지체(v분석시간, 접근로결과[i].v차로군포화도3, 접근로결과[i].v차로군용량3);
							접근로결과[i].v차로군추가지체3 = 추가지체(접근로결과[i].v차로군초기대기차량대수3, 접근로결과[i].v차로군추가지체유형3, 접근로결과[i].v차로군용량3, v분석시간, num, 접근로결과[i].v차로군포화도3);
							if (접근로[i].v옵셋 <= 0m)
							{
								접근로결과[i].v차로군연동계수3 = 1m;
							}
							else
							{
								접근로결과[i].v차로군연동계수3 = 연동계수산출(접근로결과[i].vTVO, 접근로결과[i].v차로군녹색시간비3);
							}
							break;
						case "좌직":
							num = 접근로결과[i].v차로군교통량_공용LT차로군;
							접근로결과[i].v차로군교통량2 = num;
							접근로결과[i].v접근로구분2 = "좌직";
							접근로결과[i].v포화교통량2 = 포화교통류율산출(접근로[i].v직진기본포화교통량, 접근로결과[i].v직진전용차로수 + 접근로결과[i].v좌회전전체차로수, 접근로결과[i].v좌회전회전보정계수_f_LT, 접근로결과[i].v차로폭보정계수_f_w, 접근로결과[i].v경사보정계수_f_g, 접근로결과[i].v중차량보정계수_f_HV, v날씨보정계수);
							num2 = 유효녹색시간(접근로결과[i].v직진녹색시간, v진행연장시간, v출발지연시간);
							if (활성접근로카운트() == 3)
							{
								if (접근로[i].v공사중이동류_TH)
								{
									공사중보정계수(i, text, num2, 접근로[i].v직진기본포화교통량, 접근로[i].v접근로전체차로수);
								}
								else
								{
									접근로결과[i].v차로군용량감소율2 = 1m;
								}
							}
							else if (접근로[i].v공사중이동류_TH)
							{
								공사중보정계수(i, text, num2, 접근로[i].v직진기본포화교통량, 접근로[i].v접근로전체차로수);
							}
							else
							{
								접근로결과[i].v차로군용량감소율2 = 1m;
							}
							접근로결과[i].v포화교통량2 = 접근로결과[i].v포화교통량2 * 접근로결과[i].v차로군용량감소율2;
							접근로결과[i].v차로군교통량비_yi_2 = 차로군교통량비(num, 접근로결과[i].v포화교통량2);
							접근로결과[i].v차로군녹색시간비2 = 차로군녹색시간비(num2, v주기);
							접근로결과[i].v차로군용량2 = 차로군용량(접근로결과[i].v포화교통량2, 접근로결과[i].v차로군녹색시간비2);
							접근로결과[i].v차로군포화도2 = 차로군포화도(num, 접근로결과[i].v차로군용량2);
							접근로결과[i].v차로군초기대기차량대수2 = 공용LT차로군대기차량수(i);
							접근로결과[i].v차로군추가지체유형2 = 추가지체유형판단(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군포화도2, 접근로결과[i].v차로군용량2, v분석시간);
							접근로결과[i].v차로군균일지체2 = 균일지체(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군추가지체유형2, v주기, 접근로결과[i].v차로군녹색시간비2, 접근로결과[i].v차로군포화도2, v주기 - 접근로결과[i].v직진녹색시간, 접근로결과[i].v차로군교통량비_yi_2, v분석시간, 접근로결과[i].v포화교통량2);
							접근로결과[i].v차로군증분지체2 = 증분지체(v분석시간, 접근로결과[i].v차로군포화도2, 접근로결과[i].v차로군용량2);
							접근로결과[i].v차로군추가지체2 = 추가지체(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군추가지체유형2, 접근로결과[i].v차로군용량2, v분석시간, num, 접근로결과[i].v차로군포화도2);
							if (접근로[i].v옵셋 <= 0m)
							{
								접근로결과[i].v차로군연동계수2 = 1m;
							}
							else
							{
								접근로결과[i].v차로군연동계수2 = 연동계수산출(접근로결과[i].vTVO, 접근로결과[i].v차로군녹색시간비2);
							}
							break;
						case "직우":
							num = 접근로결과[i].v차로군교통량_공용RT차로군;
							접근로결과[i].v차로군교통량2 = num;
							접근로결과[i].v접근로구분2 = "직우";
							접근로결과[i].v포화교통량2 = 포화교통류율산출(접근로[i].v직진기본포화교통량, 접근로결과[i].v직진전용차로수 + 접근로결과[i].v우회전전체차로수, 접근로결과[i].v우회전회전보정계수_f_RT, 접근로결과[i].v차로폭보정계수_f_w, 접근로결과[i].v경사보정계수_f_g, 접근로결과[i].v중차량보정계수_f_HV, v날씨보정계수);
							num2 = 유효녹색시간(접근로결과[i].v직진녹색시간, v진행연장시간, v출발지연시간);
							if (활성접근로카운트() == 3)
							{
								if (접근로[i].v공사중이동류_TH)
								{
									공사중보정계수(i, text, num2, 접근로[i].v직진기본포화교통량, 접근로[i].v접근로전체차로수);
								}
								else
								{
									접근로결과[i].v차로군용량감소율2 = 1m;
								}
							}
							else if (접근로[i].v공사중이동류_TH)
							{
								공사중보정계수(i, text, num2, 접근로[i].v직진기본포화교통량, 접근로[i].v접근로전체차로수);
							}
							else
							{
								접근로결과[i].v차로군용량감소율2 = 1m;
							}
							접근로결과[i].v포화교통량2 = 접근로결과[i].v포화교통량2 * 접근로결과[i].v차로군용량감소율2;
							접근로결과[i].v차로군교통량비_yi_2 = 차로군교통량비(num, 접근로결과[i].v포화교통량2);
							접근로결과[i].v차로군녹색시간비2 = 차로군녹색시간비(num2, v주기);
							접근로결과[i].v차로군용량2 = 차로군용량(접근로결과[i].v포화교통량2, 접근로결과[i].v차로군녹색시간비2);
							접근로결과[i].v차로군포화도2 = 차로군포화도(num, 접근로결과[i].v차로군용량2);
							접근로결과[i].v차로군초기대기차량대수2 = 공용RT차로군대기차량수(i);
							접근로결과[i].v차로군추가지체유형2 = 추가지체유형판단(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군포화도2, 접근로결과[i].v차로군용량2, v분석시간);
							접근로결과[i].v차로군균일지체2 = 균일지체(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군추가지체유형2, v주기, 접근로결과[i].v차로군녹색시간비2, 접근로결과[i].v차로군포화도2, v주기 - 접근로결과[i].v직진녹색시간, 접근로결과[i].v차로군교통량비_yi_2, v분석시간, 접근로결과[i].v포화교통량2);
							접근로결과[i].v차로군증분지체2 = 증분지체(v분석시간, 접근로결과[i].v차로군포화도2, 접근로결과[i].v차로군용량2);
							접근로결과[i].v차로군추가지체2 = 추가지체(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군추가지체유형2, 접근로결과[i].v차로군용량2, v분석시간, num, 접근로결과[i].v차로군포화도2);
							if (접근로[i].v옵셋 <= 0m)
							{
								접근로결과[i].v차로군연동계수2 = 1m;
							}
							else
							{
								접근로결과[i].v차로군연동계수2 = 연동계수산출(접근로결과[i].vTVO, 접근로결과[i].v차로군녹색시간비2);
							}
							break;
						case "좌직우":
							num = 접근로결과[i].v통합차로군;
							접근로결과[i].v차로군교통량2 = num;
							접근로결과[i].v접근로구분2 = "좌직우";
							접근로결과[i].v포화교통량2 = 포화교통류율산출(접근로[i].v직진기본포화교통량, 접근로[i].v접근로전체차로수, 접근로결과[i].v통합차로군회전보정계수, 접근로결과[i].v차로폭보정계수_f_w, 접근로결과[i].v경사보정계수_f_g, 접근로결과[i].v중차량보정계수_f_HV, v날씨보정계수);
							num2 = 유효녹색시간(접근로결과[i].v직진녹색시간, v진행연장시간, v출발지연시간);
							if (활성접근로카운트() == 3)
							{
								if (접근로[i].v공사중이동류_TH)
								{
									공사중보정계수(i, text, num2, 접근로[i].v직진기본포화교통량, 접근로[i].v접근로전체차로수);
								}
								else
								{
									접근로결과[i].v차로군용량감소율2 = 1m;
								}
							}
							else if (접근로[i].v공사중이동류_TH)
							{
								공사중보정계수(i, text, num2, 접근로[i].v직진기본포화교통량, 접근로[i].v접근로전체차로수);
							}
							else
							{
								접근로결과[i].v차로군용량감소율2 = 1m;
							}
							접근로결과[i].v포화교통량2 = 접근로결과[i].v포화교통량2 * 접근로결과[i].v차로군용량감소율2;
							접근로결과[i].v차로군교통량비_yi_2 = 차로군교통량비(num, 접근로결과[i].v포화교통량2);
							접근로결과[i].v차로군녹색시간비2 = 차로군녹색시간비(num2, v주기);
							접근로결과[i].v차로군용량2 = 차로군용량(접근로결과[i].v포화교통량2, 접근로결과[i].v차로군녹색시간비2);
							접근로결과[i].v차로군포화도2 = 차로군포화도(num, 접근로결과[i].v차로군용량2);
							접근로결과[i].v차로군초기대기차량대수2 = 통합차로군대기차량수(i);
							접근로결과[i].v차로군추가지체유형2 = 추가지체유형판단(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군포화도2, 접근로결과[i].v차로군용량2, v분석시간);
							접근로결과[i].v차로군균일지체2 = 균일지체(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군추가지체유형2, v주기, 접근로결과[i].v차로군녹색시간비2, 접근로결과[i].v차로군포화도2, v주기 - 접근로결과[i].v직진녹색시간, 접근로결과[i].v차로군교통량비_yi_2, v분석시간, 접근로결과[i].v포화교통량2);
							접근로결과[i].v차로군증분지체2 = 증분지체(v분석시간, 접근로결과[i].v차로군포화도2, 접근로결과[i].v차로군용량2);
							접근로결과[i].v차로군추가지체2 = 추가지체(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군추가지체유형2, 접근로결과[i].v차로군용량2, v분석시간, num, 접근로결과[i].v차로군포화도2);
							if (접근로[i].v옵셋 <= 0m)
							{
								접근로결과[i].v차로군연동계수2 = 1m;
							}
							else
							{
								접근로결과[i].v차로군연동계수2 = 연동계수산출(접근로결과[i].vTVO, 접근로결과[i].v차로군녹색시간비2);
							}
							break;
						case "좌우":
							num = 접근로결과[i].v통합차로군;
							접근로결과[i].v차로군교통량2 = num;
							접근로결과[i].v접근로구분2 = "좌우";
							접근로결과[i].v포화교통량2 = 포화교통류율산출(접근로[i].v좌회전기본포화교통량, 접근로[i].v접근로전체차로수, 접근로결과[i].v통합차로군회전보정계수, 접근로결과[i].v차로폭보정계수_f_w, 접근로결과[i].v경사보정계수_f_g, 접근로결과[i].v중차량보정계수_f_HV, v날씨보정계수);
							num2 = 유효녹색시간(접근로결과[i].v직진녹색시간, v진행연장시간, v출발지연시간);
							if (활성접근로카운트() == 3)
							{
								공사중보정계수(i, text, num2, 접근로[i].v좌회전기본포화교통량, 접근로[i].v접근로전체차로수);
							}
							else if (접근로[i].v공사중이동류_LT && 접근로[i].v공사중이동류_RT)
							{
								공사중보정계수(i, text, num2, 접근로[i].v좌회전기본포화교통량, 접근로[i].v접근로전체차로수);
							}
							else
							{
								접근로결과[i].v차로군용량감소율2 = 1m;
							}
							접근로결과[i].v포화교통량2 = 접근로결과[i].v포화교통량2 * 접근로결과[i].v차로군용량감소율2;
							접근로결과[i].v차로군교통량비_yi_2 = 차로군교통량비(num, 접근로결과[i].v포화교통량2);
							접근로결과[i].v차로군녹색시간비2 = 차로군녹색시간비(유효녹색시간(접근로결과[i].v좌회전녹색시간, v진행연장시간, v출발지연시간), v주기);
							접근로결과[i].v차로군용량2 = 차로군용량(접근로결과[i].v포화교통량2, 접근로결과[i].v차로군녹색시간비2);
							접근로결과[i].v차로군포화도2 = 차로군포화도(num, 접근로결과[i].v차로군용량2);
							접근로결과[i].v차로군초기대기차량대수2 = 통합차로군대기차량수(i);
							접근로결과[i].v차로군추가지체유형2 = 추가지체유형판단(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군포화도2, 접근로결과[i].v차로군용량2, v분석시간);
							접근로결과[i].v차로군균일지체2 = 균일지체(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군추가지체유형2, v주기, 접근로결과[i].v차로군녹색시간비2, 접근로결과[i].v차로군포화도2, v주기 - 접근로결과[i].v좌회전녹색시간, 접근로결과[i].v차로군교통량비_yi_2, v분석시간, 접근로결과[i].v포화교통량2);
							접근로결과[i].v차로군증분지체2 = 증분지체(v분석시간, 접근로결과[i].v차로군포화도2, 접근로결과[i].v차로군용량2);
							접근로결과[i].v차로군추가지체2 = 추가지체(접근로결과[i].v차로군초기대기차량대수2, 접근로결과[i].v차로군추가지체유형2, 접근로결과[i].v차로군용량2, v분석시간, num, 접근로결과[i].v차로군포화도2);
							if (접근로[i].v옵셋 <= 0m)
							{
								접근로결과[i].v차로군연동계수2 = 1m;
							}
							else
							{
								접근로결과[i].v차로군연동계수2 = 연동계수산출(접근로결과[i].vTVO, 접근로결과[i].v차로군녹색시간비2);
							}
							break;
						}
					}
				}
				접근로결과[i].v차로군교통량1 = Math.Round(접근로결과[i].v차로군교통량1, 0);
				접근로결과[i].v차로군교통량2 = Math.Round(접근로결과[i].v차로군교통량2, 0);
				접근로결과[i].v차로군교통량3 = Math.Round(접근로결과[i].v차로군교통량3, 0);
			}
		}
		catch (Exception ex)
		{
			throw new Exception("차로군분석 함수에서 " + ex.Message + " 와 같은 에러가 발생하였습니다.");
		}
	}

	public int 활성접근로카운트()
	{
		int num = 0;
		bool[] array = v접근로활성;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i])
			{
				num++;
			}
		}
		return num;
	}

	public decimal 연동계수산출(decimal 옵셋편의율, decimal 녹색시간비율)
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

	private void 공사중해당접근로결과데이터초기화(int i)
	{
		접근로결과[i].v중앙버스전용직진차로수 = default(decimal);
		접근로결과[i].v중앙버스전용좌회전차로수 = default(decimal);
		접근로결과[i].v직진전용차로수 = default(decimal);
		접근로결과[i].v좌회전전용차로수 = default(decimal);
		접근로결과[i].v우회전전용차로수 = default(decimal);
		접근로결과[i].v좌회전전체차로수 = default(decimal);
		접근로결과[i].v직진전체차로수 = default(decimal);
		접근로결과[i].v우회전전체차로수 = default(decimal);
		접근로결과[i].v좌회전형태case = string.Empty;
		접근로결과[i].v중앙버스좌회전형태case = string.Empty;
		접근로결과[i].v접근로분석차로수 = default(decimal);
		접근로결과[i].v접근로별해당우회전접근로지정 = 0;
		접근로결과[i].v중앙버스전용차로이용률계수_LT = default(decimal);
		접근로결과[i].v중앙버스전용차로이용률계수_TH = default(decimal);
		접근로결과[i].v차로이용률계수_LT = default(decimal);
		접근로결과[i].v차로이용률계수_TH = default(decimal);
		접근로결과[i].v차로이용률계수_RT = default(decimal);
		접근로결과[i].vRTOR = default(decimal);
		접근로결과[i].v중앙버스전용좌회전보정교통량 = default(decimal);
		접근로결과[i].v중앙버스전용직진보정교통량 = default(decimal);
		접근로결과[i].v좌회전보정교통량 = default(decimal);
		접근로결과[i].v직진보정교통량 = default(decimal);
		접근로결과[i].v우회전보정교통량 = default(decimal);
		접근로결과[i].v대향직진교통량 = default(decimal);
		접근로결과[i].v비보호좌회전가능차량대수 = default(decimal);
		접근로결과[i].v좌회전녹색시간 = default(decimal);
		접근로결과[i].v직진녹색시간 = default(decimal);
		접근로결과[i].v우회전녹색시간 = default(decimal);
		접근로결과[i].v버스좌회전녹색시간 = default(decimal);
		접근로결과[i].v버스직진녹색시간 = default(decimal);
		접근로결과[i].v중앙버스좌회전직진환산계수_E_B_l = default(decimal);
		접근로결과[i].v좌회전직진환산계수_E_l = default(decimal);
		접근로결과[i].v좌회전곡선반경영향_E_p = default(decimal);
		접근로결과[i].vU턴영향_E_u = default(decimal);
		접근로결과[i].v좌회전종합직진환산계수 = default(decimal);
		접근로결과[i].v진출입로의영향_L_dw = default(decimal);
		접근로결과[i].v버스포화차두시간증분_T_b = default(decimal);
		접근로결과[i].v버스정류장위치계수_L_b = default(decimal);
		접근로결과[i].v버스정류장정차영향_L_bb = default(decimal);
		접근로결과[i].v주차활동의영향_L_p = default(decimal);
		접근로결과[i].v노변마찰의영향_L_H = default(decimal);
		접근로결과[i].v횡단보도신호시간비율f_c = default(decimal);
		접근로결과[i].v우회전횡단차단_fCGp = default(decimal);
		접근로결과[i].v우회전직진환산계수_E_R = default(decimal);
		접근로결과[i].vV_LF = default(decimal);
		접근로결과[i].vV_RF = default(decimal);
		접근로결과[i].vV_STL = default(decimal);
		접근로결과[i].vV_STR = default(decimal);
		접근로결과[i].v좌회전차로군분류 = string.Empty;
		접근로결과[i].v우회전차로군분류 = string.Empty;
		접근로결과[i].v차로군교통량_공용LT차로군 = default(decimal);
		접근로결과[i].v차로군교통량_공용RT차로군 = default(decimal);
		접근로결과[i].v차로군교통량_실질LT차로군 = default(decimal);
		접근로결과[i].v차로군교통량_실질RT차로군 = default(decimal);
		접근로결과[i].v차로군교통량_실질TH차로군 = default(decimal);
		접근로결과[i].v통합차로군 = default(decimal);
		접근로결과[i].v회전교통량비_P_L = default(decimal);
		접근로결과[i].v회전교통량비_P_LT = default(decimal);
		접근로결과[i].v회전교통량비_P_R = default(decimal);
		접근로결과[i].v회전교통량비_P_RT = default(decimal);
		접근로결과[i].v좌회전회전보정계수_f_LT = default(decimal);
		접근로결과[i].v우회전회전보정계수_f_RT = default(decimal);
		접근로결과[i].v3지_직진보정계수_f_TH = default(decimal);
		접근로결과[i].v통합차로군회전보정계수 = default(decimal);
		접근로결과[i].v중앙버스좌회전보정계수 = default(decimal);
		접근로결과[i].v차로폭보정계수_f_w = default(decimal);
		접근로결과[i].v경사보정계수_f_g = default(decimal);
		접근로결과[i].v중차량보정계수_f_HV = default(decimal);
		접근로결과[i].v상류부정류장영향보정계수_f_ub = default(decimal);
		접근로결과[i].v접근로구분1 = string.Empty;
		접근로결과[i].v접근로구분2 = string.Empty;
		접근로결과[i].v접근로구분3 = string.Empty;
		접근로결과[i].v포화교통량1 = default(decimal);
		접근로결과[i].v포화교통량2 = default(decimal);
		접근로결과[i].v포화교통량3 = default(decimal);
		접근로결과[i].v버스접근로구분1 = string.Empty;
		접근로결과[i].v버스접근로구분2 = string.Empty;
		접근로결과[i].v버스포화교통량1 = default(decimal);
		접근로결과[i].v버스포화교통량2 = default(decimal);
		접근로결과[i].v차로군교통량비_yi_1 = default(decimal);
		접근로결과[i].v차로군교통량비_yi_2 = default(decimal);
		접근로결과[i].v차로군교통량비_yi_3 = default(decimal);
		접근로결과[i].v버스차로군교통량비_yi_1 = default(decimal);
		접근로결과[i].v버스차로군교통량비_yi_2 = default(decimal);
		접근로결과[i].v차로군녹색시간비1 = default(decimal);
		접근로결과[i].v차로군녹색시간비2 = default(decimal);
		접근로결과[i].v차로군녹색시간비3 = default(decimal);
		접근로결과[i].v차로군버스녹색시간비1 = default(decimal);
		접근로결과[i].v차로군버스녹색시간비2 = default(decimal);
		접근로결과[i].v차로군용량1 = default(decimal);
		접근로결과[i].v차로군용량2 = default(decimal);
		접근로결과[i].v차로군용량3 = default(decimal);
		접근로결과[i].v차로군버스용량1 = default(decimal);
		접근로결과[i].v차로군버스용량2 = default(decimal);
		접근로결과[i].v차로군포화도1 = default(decimal);
		접근로결과[i].v차로군포화도2 = default(decimal);
		접근로결과[i].v차로군포화도3 = default(decimal);
		접근로결과[i].v차로군버스포화도1 = default(decimal);
		접근로결과[i].v차로군버스포화도2 = default(decimal);
		접근로결과[i].v차로군초기대기차량대수1 = default(decimal);
		접근로결과[i].v차로군초기대기차량대수2 = default(decimal);
		접근로결과[i].v차로군초기대기차량대수3 = default(decimal);
		접근로결과[i].v차로군버스초기대기차량대수1 = default(decimal);
		접근로결과[i].v차로군버스초기대기차량대수2 = default(decimal);
		접근로결과[i].v차로군추가지체유형1 = string.Empty;
		접근로결과[i].v차로군추가지체유형2 = string.Empty;
		접근로결과[i].v차로군추가지체유형3 = string.Empty;
		접근로결과[i].v차로군버스추가지체유형1 = string.Empty;
		접근로결과[i].v차로군버스추가지체유형2 = string.Empty;
		접근로결과[i].v차로군교통량1 = default(decimal);
		접근로결과[i].v차로군교통량2 = default(decimal);
		접근로결과[i].v차로군교통량3 = default(decimal);
		접근로결과[i].v차로군추가지체1 = default(decimal);
		접근로결과[i].v차로군추가지체2 = default(decimal);
		접근로결과[i].v차로군추가지체3 = default(decimal);
		접근로결과[i].v차로군버스추가지체1 = default(decimal);
		접근로결과[i].v차로군버스추가지체2 = default(decimal);
		접근로결과[i].v동시신호여부 = false;
		접근로결과[i].vTVO = default(decimal);
		접근로결과[i].v차로군연동계수1 = default(decimal);
		접근로결과[i].v차로군연동계수2 = default(decimal);
		접근로결과[i].v차로군연동계수3 = default(decimal);
		접근로결과[i].v차로군버스연동계수1 = default(decimal);
		접근로결과[i].v차로군버스연동계수2 = default(decimal);
		접근로결과[i].v차로군균일지체1 = default(decimal);
		접근로결과[i].v차로군균일지체2 = default(decimal);
		접근로결과[i].v차로군균일지체3 = default(decimal);
		접근로결과[i].v차로군버스균일지체1 = default(decimal);
		접근로결과[i].v차로군버스균일지체2 = default(decimal);
		접근로결과[i].v차로점용유형1 = string.Empty;
		접근로결과[i].v차로점용유형2 = string.Empty;
		접근로결과[i].v차로점용유형3 = string.Empty;
		접근로결과[i].v차로군용량감소율1 = 1m;
		접근로결과[i].v차로군용량감소율2 = 1m;
		접근로결과[i].v차로군용량감소율3 = 1m;
		접근로결과[i].v차로군증분지체1 = default(decimal);
		접근로결과[i].v차로군증분지체2 = default(decimal);
		접근로결과[i].v차로군증분지체3 = default(decimal);
		접근로결과[i].v차로군버스증분지체1 = default(decimal);
		접근로결과[i].v차로군버스증분지체2 = default(decimal);
		접근로결과[i].v차로군차량당평균제어지체1 = default(decimal);
		접근로결과[i].v차로군차량당평균제어지체2 = default(decimal);
		접근로결과[i].v차로군차량당평균제어지체3 = default(decimal);
		접근로결과[i].v차로군버스당평균제어지체1 = default(decimal);
		접근로결과[i].v차로군버스당평균제어지체2 = default(decimal);
		접근로결과[i].v차로군서비스수준1 = string.Empty;
		접근로결과[i].v차로군서비스수준2 = string.Empty;
		접근로결과[i].v차로군서비스수준3 = string.Empty;
		접근로결과[i].v차로군버스서비스수준1 = string.Empty;
		접근로결과[i].v차로군버스서비스수준2 = string.Empty;
	}

	public decimal 직좌차로이용계수(decimal 전용차로수, decimal 교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = ((!(교통량 <= 800m)) ? ("select 보정계수 from 신호교차로_직좌의차로이용계수_표8_5 where 전용차로수 = " + 전용차로수 + " and 차로별평균교통량_초과 < " + 교통량 + " and 차로별평균교통량_이하 >= " + 교통량) : ("select 보정계수 from 신호교차로_직좌의차로이용계수_표8_5 where 전용차로수 = " + 전용차로수 + " and 차로별평균교통량_초과 <= " + 교통량 + " and 차로별평균교통량_이하 >= " + 교통량));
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

	public decimal 비보호좌회전가능차량대수(decimal 대향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = "select 보정계수 from 신호교차로_대향직진교통량별한gap당비보호좌회전가능대수_표8_8 where 대향직진교통량 = " + 대향교통량;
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

	public decimal 비보호좌회전가능차량대수_LOW대향교통량(decimal 대향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 대향교통량 + " - 대향직진교통량) as 최소대향교통량 from 신호교차로_대향직진교통량별한gap당비보호좌회전가능대수_표8_8 where 대향직진교통량 <= " + 대향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소대향교통량"].ToString());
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

	public decimal 비보호좌회전가능차량대수_HIGH대향교통량(decimal 대향교통량)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(대향직진교통량 -" + 대향교통량 + ") as 최대대향교통량 from 신호교차로_대향직진교통량별한gap당비보호좌회전가능대수_표8_8 where 대향직진교통량 >= " + 대향교통량;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대대향교통량"].ToString());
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

	public decimal 좌회전곡선반경직진환산계수(decimal 곡선반경)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = ((!(곡선반경 == 0m)) ? ("select 직진환산계수 from 신호교차로_좌회전곡선반경별직진환산계수_표8_9 where 좌회전곡선반경_초과 < " + 곡선반경 + " and 좌회전곡선반경_이하 >= " + 곡선반경) : ("select 직진환산계수 from 신호교차로_좌회전곡선반경별직진환산계수_표8_9 where 좌회전곡선반경_초과 < " + 곡선반경 + " and 좌회전곡선반경_이하 >= " + 곡선반경));
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["직진환산계수"].ToString());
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

	public decimal 유턴비율좌회전직진환산계수1차로(decimal 유턴비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = "select 보정계수 from 신호교차로_유턴퍼센트별직진환산계수좌회전차로1개_표8_10 where 유턴비율 = " + 유턴비율;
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

	public decimal 유턴비율좌회전직진환산계수1차로_LOW유턴비율(decimal 유턴비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 유턴비율 + " - 유턴비율) as 최소유턴비율 from 신호교차로_유턴퍼센트별직진환산계수좌회전차로1개_표8_10 where 유턴비율 <= " + 유턴비율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소유턴비율"].ToString());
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

	public decimal 유턴비율좌회전직진환산계수1차로_HIGH유턴비율(decimal 유턴비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(유턴비율 -" + 유턴비율 + ") as 최대유턴비율 from 신호교차로_유턴퍼센트별직진환산계수좌회전차로1개_표8_10 where 유턴비율 >= " + 유턴비율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대유턴비율"].ToString());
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

	public decimal 유턴비율좌회전직진환산계수2차로(decimal 유턴비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = "select 보정계수 from 신호교차로_유턴퍼센트별직진환산계수좌회전차로2개_표8_11 where 유턴비율 = " + 유턴비율;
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

	public decimal 유턴비율좌회전직진환산계수2차로_LOW유턴비율(decimal 유턴비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 유턴비율 + " - 유턴비율) as 최소유턴비율 from 신호교차로_유턴퍼센트별직진환산계수좌회전차로2개_표8_11 where 유턴비율 <= " + 유턴비율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소유턴비율"].ToString());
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

	public decimal 유턴비율좌회전직진환산계수2차로_HIGH유턴비율(decimal 유턴비율)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(유턴비율 -" + 유턴비율 + ") as 최대유턴비율 from 신호교차로_유턴퍼센트별직진환산계수좌회전차로2개_표8_11 where 유턴비율 >= " + 유턴비율;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대유턴비율"].ToString());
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

	public decimal 버스정차에따른포화차두시간손실(string 지점특성)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = "select 보정계수 from 신호교차로_버스1대의정차에따른포화차두시간손실시간_표8_12 where 지점특성 = '" + 지점특성 + "'";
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

	public decimal 우회전금지횡단보도이용시간비율(decimal 횡단보행자수)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = ((!(횡단보행자수 == 0m)) ? ("select 보정계수 from 신호교차로_우회전이이용할수없는횡단보도신호시간비율_표8_13 where 횡단보행자수_양방향_초과 < " + 횡단보행자수 + " and 횡단보행자수_양방향_이하 >= " + 횡단보행자수) : ("select 보정계수 from 신호교차로_우회전이이용할수없는횡단보도신호시간비율_표8_13 where 횡단보행자수_양방향_초과 <= " + 횡단보행자수 + " and 횡단보행자수_양방향_이하 >= " + 횡단보행자수));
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

	public decimal 차로폭보정계수(decimal 차로폭)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = "select 보정계수 from 신호교차로_차로폭보정계수_표8_15 where 차로폭_이상 <= " + 차로폭 + " and 차로폭_이하 >= " + 차로폭;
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

	public decimal 경사보정계수(decimal 경사)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = "select 보정계수 from 신호교차로_경사보정계수_표8_16 where 경사 = " + 경사;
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

	public decimal 경사보정계수_LOW경사(decimal 경사)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 경사 + " - 경사) as 최소경사 from 신호교차로_경사보정계수_표8_16 where 경사 <= " + 경사;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소경사"].ToString());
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

	public decimal 경사보정계수_HIGH경사(decimal 경사)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(경사 -" + 경사 + ") as 최대경사 from 신호교차로_경사보정계수_표8_16 where 경사 >= " + 경사;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대경사"].ToString());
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

	public decimal 중앙버스상류부이격거리보정계수(decimal 이격거리)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = "select 보정계수 from 신호교차로_상류부정류장영향보정계수_표8_19 where 이격거리 = " + 이격거리;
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

	public decimal 중앙버스상류부이격거리보정계수_LOW이격거리(decimal 이격거리)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(" + 이격거리 + " - 이격거리) as 최소이격거리 from 신호교차로_상류부정류장영향보정계수_표8_19 where 이격거리 <= " + 이격거리;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최소이격거리"].ToString());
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

	public decimal 중앙버스상류부이격거리보정계수_HIGH이격거리(decimal 이격거리)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				val.Open();
				string text = "";
				text = "select MIN(이격거리 -" + 이격거리 + ") as 최대이격거리 from 신호교차로_상류부정류장영향보정계수_표8_19 where 이격거리 >= " + 이격거리;
				using SqliteCommand val2 = new SqliteCommand(text, val);
				using SqliteDataReader val3 = val2.ExecuteReader();

				while (val3.Read())
				{
					result = decimal.Parse(val3["최대이격거리"].ToString());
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

	public decimal 날씨보정계수(string 날씨)
	{
		decimal result = default(decimal);
		try
		{
			SqliteConnection val = new SqliteConnection(strDBCon);
			try
			{
				string text = "";
				val.Open();
				text = "select 보정계수 from 신호교차로_신호교차로의기상악화상황의용량산정보정계수_표8_28 where 구분 = '" + 날씨 + "'";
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

	public string 서비스수준(decimal 제어지체)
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
}
