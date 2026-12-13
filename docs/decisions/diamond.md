# 연결로-일반도로 결합부 사용자 결정

### 다이아몬드 분석지의 교통량·실질전용 머리글

질문: KHCS 1.1과 동일한 짧은 제목을 사용할지, 실제로 표시하는 값과 비교 기준을 분명히 적을지 결정합니다.

- **기본안: ‘보정교통량’과 ‘비교 기준’을 유지합니다.** 기종점 이동량은 교통량 보정 뒤 계산한 값입니다. 실질전용 표는 두 부등식에 들어가는 수치와 최종 판정을 표시합니다. 양쪽 예제의 판정, 수치 및 입력은 같습니다.
- 선택지 2: 분석지 제목을 KHCS 1.1과 일치시킵니다. ‘교통량’ 표제와 실질전용 안내 문구를 바꿉니다. 분석 과정과 판정에는 영향이 없습니다.

다른 안을 선택하면 `Desktop2026/Tools/Diamond/DiamondFieldSheet.cs`의 기종점 표 머리글과 실질전용 구역 소제목을 수정합니다. [현재 분석지 표기](https://github.com/OutsiderStudent/khca-2026/commit/9ea4d03c)

추가 확인: 두 결합부 예제에서 Windows 자체 PDF는 KHCS PDF와 같은 6쪽이고, Linux LibreOffice의 Excel 인쇄는 5쪽입니다. 기본안은 대조가 끝난 Excel 인쇄 설정과 자체 PDF의 6쪽 구성을 유지하는 것입니다. 같은 쪽 나눔을 우선하려면 Microsoft Excel에서 먼저 실제 쪽 수를 확인하고, 필요하면 `Desktop2026/Shared/Sheets/XlsxSheetWriter.cs`와 `Tools/Diamond/DiamondFieldSheet.cs`의 쪽 나눔을 함께 검토합니다. [두 환경의 출력 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48739965448)
