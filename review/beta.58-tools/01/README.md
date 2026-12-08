# 1 · 결함 수정

Windows Server 2025 · 96 DPI · 1600×900, 1024×700. 분석지는 Linux의 LibreOffice Calc와 Poppler에서 150 dpi로 렌더링했습니다.
앱 소스 커밋 `2a39b62d`. [PR #122](https://github.com/OutsiderStudent/khca-2026/pull/122) · [캡처 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48034542039).
이전 단계에서 같은 구역을 게시하지 않은 경우 beta.57 파일을 비교 기준으로 썼습니다.

## 결함별 확인 지점

| 지시 | 캡처에서 볼 부분 |
| --- | --- |
| 1 | 고속도로 설계 결과의 산정 차로 수 3.27과 분석지 동일 항목 |
| 2 | 보행·자전거·대중교통·종합분석의 넓은 창 결과 사이드바와 문서 탭 이름 |
| 3 | 종합분석 네 모드의 결과 상단과 표 스크롤 마지막 구간 |
| 4 | 시설 개요 입력 링크는 ②에서 하위 탭으로 대체 |
| 5·6 | 보행 PDF의 뺄셈과 간선·대중교통 Excel의 일반사항 |
| 7 | 고속도로 운영, 2차로 오르막차로, 엇갈림 설계의 입력칸 |
| 8 | 다이아몬드 예제 2의 기종점 이동류 탭과 분석지 |
| 9·10 | 고속도로 V/c, 자전거 속도비, 대중교통 좌석당 탑승인원 및 대표 보고서 |
| 11 | 결과 표와 계산 과정 창의 첫 행 |

| 도구 | 넓은 창 | 좁은 창 | 합계 |
| --- | ---: | ---: | ---: |
| 고속도로 기본구간 | 9 | 9 | 18 |
| 엇갈림구간 | 5 | 5 | 10 |
| 연결로 접속부 | 5 | 5 | 10 |
| 다이아몬드 | 6 | 6 | 12 |
| 고속도로 종합분석 | 12 | 12 | 24 |
| 다차로도로 | 5 | 5 | 10 |
| 2차로도로 | 5 | 5 | 10 |
| 도시부 간선도로 | 5 | 5 | 10 |
| 보행자시설 | 8 | 8 | 16 |
| 자전거도로 | 5 | 5 | 10 |
| 대중교통 | 5 | 5 | 10 |

| 도구 | 예제 | 화면 | 크기 | 이전 | 변경 후 |
| --- | --- | --- | --- | --- | --- |
| 고속도로 기본구간 | 예제 1 · 일반 평지 | 입력 첫 화면 | wide | [operation-flat-01-input-wide.png](../../beta.57-tools/highway/operation-flat-01-input-wide.png) | [operation-flat-01-input-wide.png](highway/operation-flat-01-input-wide.png) |
| 고속도로 기본구간 | 예제 1 · 일반 평지 | 분석 결과 | wide | [operation-flat-04-result-wide.png](../../beta.57-tools/highway/operation-flat-04-result-wide.png) | [operation-flat-04-result-wide.png](highway/operation-flat-04-result-wide.png) |
| 고속도로 기본구간 | 예제 1 · 일반 평지 | 계산 과정 | wide | [operation-flat-05-explain-step01-wide.png](../../beta.57-tools/highway/operation-flat-05-explain-step01-wide.png) | [operation-flat-05-explain-step01-wide.png](highway/operation-flat-05-explain-step01-wide.png) |
| 고속도로 기본구간 | 예제 1 · 일반 평지 | Excel 분석지 1쪽 | wide | [operation-flat-10-report-excel-page01-wide.png](../../beta.57-tools/highway/operation-flat-10-report-excel-page01-wide.png) | [operation-flat-10-report-excel-page01-wide.png](highway/operation-flat-10-report-excel-page01-wide.png) |
| 고속도로 기본구간 | 예제 1 · 일반 평지 | PDF 분석지 1쪽 | wide | [operation-flat-12-report-pdf-page01-wide.png](../../beta.57-tools/highway/operation-flat-12-report-pdf-page01-wide.png) | [operation-flat-12-report-pdf-page01-wide.png](highway/operation-flat-12-report-pdf-page01-wide.png) |
| 고속도로 기본구간 | 예제 4 · 설계 차로 수 | 분석 결과 | wide | [lane-design-04-result-wide.png](../../beta.57-tools/highway/lane-design-04-result-wide.png) | [lane-design-04-result-wide.png](highway/lane-design-04-result-wide.png) |
| 고속도로 기본구간 | 예제 4 · 설계 차로 수 | Excel 분석지 1쪽 | wide | [lane-design-10-report-excel-page01-wide.png](../../beta.57-tools/highway/lane-design-10-report-excel-page01-wide.png) | [lane-design-10-report-excel-page01-wide.png](highway/lane-design-10-report-excel-page01-wide.png) |
| 고속도로 기본구간 | 예제 4 · 설계 차로 수 | PDF 분석지 1쪽 | wide | [lane-design-12-report-pdf-page01-wide.png](../../beta.57-tools/highway/lane-design-12-report-pdf-page01-wide.png) | [lane-design-12-report-pdf-page01-wide.png](highway/lane-design-12-report-pdf-page01-wide.png) |
| 고속도로 기본구간 | 예제 2 · 일반 경사지 | 입력 첫 화면 | wide | [operation-grade-01-input-wide.png](../../beta.57-tools/highway/operation-grade-01-input-wide.png) | [operation-grade-01-input-wide.png](highway/operation-grade-01-input-wide.png) |
| 고속도로 기본구간 | 예제 1 · 일반 평지 | 입력 첫 화면 | narrow | [operation-flat-01-input-narrow.png](../../beta.57-tools/highway/operation-flat-01-input-narrow.png) | [operation-flat-01-input-narrow.png](highway/operation-flat-01-input-narrow.png) |
| 고속도로 기본구간 | 예제 1 · 일반 평지 | 분석 결과 | narrow | [operation-flat-05-result-narrow.png](../../beta.57-tools/highway/operation-flat-05-result-narrow.png) | [operation-flat-05-result-narrow.png](highway/operation-flat-05-result-narrow.png) |
| 고속도로 기본구간 | 예제 1 · 일반 평지 | 계산 과정 | narrow | [operation-flat-07-explain-step01-narrow.png](../../beta.57-tools/highway/operation-flat-07-explain-step01-narrow.png) | [operation-flat-07-explain-step01-narrow.png](highway/operation-flat-07-explain-step01-narrow.png) |
| 고속도로 기본구간 | 예제 1 · 일반 평지 | Excel 분석지 1쪽 | narrow | [operation-flat-12-report-excel-page01-narrow.png](../../beta.57-tools/highway/operation-flat-12-report-excel-page01-narrow.png) | [operation-flat-12-report-excel-page01-narrow.png](highway/operation-flat-12-report-excel-page01-narrow.png) |
| 고속도로 기본구간 | 예제 1 · 일반 평지 | PDF 분석지 1쪽 | narrow | [operation-flat-14-report-pdf-page01-narrow.png](../../beta.57-tools/highway/operation-flat-14-report-pdf-page01-narrow.png) | [operation-flat-14-report-pdf-page01-narrow.png](highway/operation-flat-14-report-pdf-page01-narrow.png) |
| 고속도로 기본구간 | 예제 4 · 설계 차로 수 | 분석 결과 | narrow | [lane-design-05-result-narrow.png](../../beta.57-tools/highway/lane-design-05-result-narrow.png) | [lane-design-05-result-narrow.png](highway/lane-design-05-result-narrow.png) |
| 고속도로 기본구간 | 예제 4 · 설계 차로 수 | Excel 분석지 1쪽 | narrow | [lane-design-12-report-excel-page01-narrow.png](../../beta.57-tools/highway/lane-design-12-report-excel-page01-narrow.png) | [lane-design-12-report-excel-page01-narrow.png](highway/lane-design-12-report-excel-page01-narrow.png) |
| 고속도로 기본구간 | 예제 4 · 설계 차로 수 | PDF 분석지 1쪽 | narrow | [lane-design-14-report-pdf-page01-narrow.png](../../beta.57-tools/highway/lane-design-14-report-pdf-page01-narrow.png) | [lane-design-14-report-pdf-page01-narrow.png](highway/lane-design-14-report-pdf-page01-narrow.png) |
| 고속도로 기본구간 | 예제 2 · 일반 경사지 | 입력 첫 화면 | narrow | [operation-grade-01-input-narrow.png](../../beta.57-tools/highway/operation-grade-01-input-narrow.png) | [operation-grade-01-input-narrow.png](highway/operation-grade-01-input-narrow.png) |
| 엇갈림구간 | 예제 1 · A1 길이 설계 | 입력 첫 화면 | wide | [a1-design-01-input-wide.png](../../beta.57-tools/weaving/a1-design-01-input-wide.png) | [a1-design-01-input-wide.png](weaving/a1-design-01-input-wide.png) |
| 엇갈림구간 | 예제 1 · A1 길이 설계 | 분석 결과 | wide | [a1-design-03-result-special-wide.png](../../beta.57-tools/weaving/a1-design-03-result-special-wide.png) | [a1-design-03-result-special-wide.png](weaving/a1-design-03-result-special-wide.png) |
| 엇갈림구간 | 예제 1 · A1 길이 설계 | 계산 과정 | wide | [a1-design-05-explain-step01-wide.png](../../beta.57-tools/weaving/a1-design-05-explain-step01-wide.png) | [a1-design-05-explain-step01-wide.png](weaving/a1-design-05-explain-step01-wide.png) |
| 엇갈림구간 | 예제 1 · A1 길이 설계 | Excel 분석지 1쪽 | wide | [a1-design-10-report-excel-page01-wide.png](../../beta.57-tools/weaving/a1-design-10-report-excel-page01-wide.png) | [a1-design-10-report-excel-page01-wide.png](weaving/a1-design-10-report-excel-page01-wide.png) |
| 엇갈림구간 | 예제 1 · A1 길이 설계 | PDF 분석지 1쪽 | wide | [a1-design-11-report-pdf-page01-wide.png](../../beta.57-tools/weaving/a1-design-11-report-pdf-page01-wide.png) | [a1-design-11-report-pdf-page01-wide.png](weaving/a1-design-11-report-pdf-page01-wide.png) |
| 엇갈림구간 | 예제 1 · A1 길이 설계 | 입력 첫 화면 | narrow | [a1-design-01-input-narrow.png](../../beta.57-tools/weaving/a1-design-01-input-narrow.png) | [a1-design-01-input-narrow.png](weaving/a1-design-01-input-narrow.png) |
| 엇갈림구간 | 예제 1 · A1 길이 설계 | 분석 결과 | narrow | [a1-design-03-result-special-narrow.png](../../beta.57-tools/weaving/a1-design-03-result-special-narrow.png) | [a1-design-03-result-special-narrow.png](weaving/a1-design-03-result-special-narrow.png) |
| 엇갈림구간 | 예제 1 · A1 길이 설계 | 계산 과정 | narrow | [a1-design-06-explain-step01-narrow.png](../../beta.57-tools/weaving/a1-design-06-explain-step01-narrow.png) | [a1-design-06-explain-step01-narrow.png](weaving/a1-design-06-explain-step01-narrow.png) |
| 엇갈림구간 | 예제 1 · A1 길이 설계 | Excel 분석지 1쪽 | narrow | [a1-design-11-report-excel-page01-narrow.png](../../beta.57-tools/weaving/a1-design-11-report-excel-page01-narrow.png) | [a1-design-11-report-excel-page01-narrow.png](weaving/a1-design-11-report-excel-page01-narrow.png) |
| 엇갈림구간 | 예제 1 · A1 길이 설계 | PDF 분석지 1쪽 | narrow | [a1-design-12-report-pdf-page01-narrow.png](../../beta.57-tools/weaving/a1-design-12-report-pdf-page01-narrow.png) | [a1-design-12-report-pdf-page01-narrow.png](weaving/a1-design-12-report-pdf-page01-narrow.png) |
| 연결로 접속부 | 예제 2 · 연속 구간 합류부 | 입력 첫 화면 | wide | [merge-01-input-wide.png](../../beta.57-tools/connector/merge-01-input-wide.png) | [merge-01-input-wide.png](connector/merge-01-input-wide.png) |
| 연결로 접속부 | 예제 2 · 연속 구간 합류부 | 분석 결과 | wide | [merge-03-result-wide.png](../../beta.57-tools/connector/merge-03-result-wide.png) | [merge-03-result-wide.png](connector/merge-03-result-wide.png) |
| 연결로 접속부 | 예제 2 · 연속 구간 합류부 | 계산 과정 | wide | [merge-04-explain-step01-wide.png](../../beta.57-tools/connector/merge-04-explain-step01-wide.png) | [merge-04-explain-step01-wide.png](connector/merge-04-explain-step01-wide.png) |
| 연결로 접속부 | 예제 2 · 연속 구간 합류부 | Excel 분석지 1쪽 | wide | [merge-10-report-excel-page01-wide.png](../../beta.57-tools/connector/merge-10-report-excel-page01-wide.png) | [merge-10-report-excel-page01-wide.png](connector/merge-10-report-excel-page01-wide.png) |
| 연결로 접속부 | 예제 2 · 연속 구간 합류부 | PDF 분석지 1쪽 | wide | [merge-12-report-pdf-page01-wide.png](../../beta.57-tools/connector/merge-12-report-pdf-page01-wide.png) | [merge-12-report-pdf-page01-wide.png](connector/merge-12-report-pdf-page01-wide.png) |
| 연결로 접속부 | 예제 2 · 연속 구간 합류부 | 입력 첫 화면 | narrow | [merge-01-input-narrow.png](../../beta.57-tools/connector/merge-01-input-narrow.png) | [merge-01-input-narrow.png](connector/merge-01-input-narrow.png) |
| 연결로 접속부 | 예제 2 · 연속 구간 합류부 | 분석 결과 | narrow | [merge-04-result-narrow.png](../../beta.57-tools/connector/merge-04-result-narrow.png) | [merge-04-result-narrow.png](connector/merge-04-result-narrow.png) |
| 연결로 접속부 | 예제 2 · 연속 구간 합류부 | 계산 과정 | narrow | [merge-06-explain-step01-narrow.png](../../beta.57-tools/connector/merge-06-explain-step01-narrow.png) | [merge-06-explain-step01-narrow.png](connector/merge-06-explain-step01-narrow.png) |
| 연결로 접속부 | 예제 2 · 연속 구간 합류부 | Excel 분석지 1쪽 | narrow | [merge-12-report-excel-page01-narrow.png](../../beta.57-tools/connector/merge-12-report-excel-page01-narrow.png) | [merge-12-report-excel-page01-narrow.png](connector/merge-12-report-excel-page01-narrow.png) |
| 연결로 접속부 | 예제 2 · 연속 구간 합류부 | PDF 분석지 1쪽 | narrow | [merge-14-report-pdf-page01-narrow.png](../../beta.57-tools/connector/merge-14-report-pdf-page01-narrow.png) | [merge-14-report-pdf-page01-narrow.png](connector/merge-14-report-pdf-page01-narrow.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | 입력 첫 화면 | wide | [example-2-01-input-wide.png](../../beta.57-tools/diamond/example-2-01-input-wide.png) | [example-2-01-input-wide.png](diamond/example-2-01-input-wide.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | 분석 결과 | wide | [example-2-08-result-wide.png](../../beta.57-tools/diamond/example-2-08-result-wide.png) | [example-2-08-result-wide.png](diamond/example-2-08-result-wide.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | 계산 과정 | wide | [example-2-11-explain-step01-wide.png](../../beta.57-tools/diamond/example-2-11-explain-step01-wide.png) | [example-2-11-explain-step01-wide.png](diamond/example-2-11-explain-step01-wide.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | Excel 분석지 1쪽 | wide | [example-2-15-report-excel-page01-wide.png](../../beta.57-tools/diamond/example-2-15-report-excel-page01-wide.png) | [example-2-15-report-excel-page01-wide.png](diamond/example-2-15-report-excel-page01-wide.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | PDF 분석지 1쪽 | wide | [example-2-17-report-pdf-page01-wide.png](../../beta.57-tools/diamond/example-2-17-report-pdf-page01-wide.png) | [example-2-17-report-pdf-page01-wide.png](diamond/example-2-17-report-pdf-page01-wide.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | 기종점 이동류 | wide | [example-2-08-result-wide.png](../../beta.57-tools/diamond/example-2-08-result-wide.png) | [example-2-09-result-wide.png](diamond/example-2-09-result-wide.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | 입력 첫 화면 | narrow | [example-2-01-input-narrow.png](../../beta.57-tools/diamond/example-2-01-input-narrow.png) | [example-2-01-input-narrow.png](diamond/example-2-01-input-narrow.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | 분석 결과 | narrow | [example-2-10-result-narrow.png](../../beta.57-tools/diamond/example-2-10-result-narrow.png) | [example-2-10-result-narrow.png](diamond/example-2-10-result-narrow.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | 계산 과정 | narrow | [example-2-16-explain-step01-narrow.png](../../beta.57-tools/diamond/example-2-16-explain-step01-narrow.png) | [example-2-16-explain-step01-narrow.png](diamond/example-2-16-explain-step01-narrow.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | Excel 분석지 1쪽 | narrow | [example-2-20-report-excel-page01-narrow.png](../../beta.57-tools/diamond/example-2-20-report-excel-page01-narrow.png) | [example-2-20-report-excel-page01-narrow.png](diamond/example-2-20-report-excel-page01-narrow.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | PDF 분석지 1쪽 | narrow | [example-2-22-report-pdf-page01-narrow.png](../../beta.57-tools/diamond/example-2-22-report-pdf-page01-narrow.png) | [example-2-22-report-pdf-page01-narrow.png](diamond/example-2-22-report-pdf-page01-narrow.png) |
| 다이아몬드 | 예제 2 · 사이육 다이아몬드형 | 기종점 이동류 | narrow | [example-2-10-result-narrow.png](../../beta.57-tools/diamond/example-2-10-result-narrow.png) | [example-2-13-result-narrow.png](diamond/example-2-13-result-narrow.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | 입력 첫 화면 | wide | [mainline-design-01-input-wide.png](../../beta.57-tools/corridor/mainline-design-01-input-wide.png) | [mainline-design-01-input-wide.png](corridor/mainline-design-01-input-wide.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | 분석 결과 | wide | [mainline-design-02-result-wide.png](../../beta.57-tools/corridor/mainline-design-02-result-wide.png) | [mainline-design-02-result-wide.png](corridor/mainline-design-02-result-wide.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | 계산 과정 | wide | [mainline-design-04-explain-step01-wide.png](../../beta.57-tools/corridor/mainline-design-04-explain-step01-wide.png) | [mainline-design-04-explain-step01-wide.png](corridor/mainline-design-04-explain-step01-wide.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | Excel 분석지 1쪽 | wide | [mainline-design-09-report-excel-page01-wide.png](../../beta.57-tools/corridor/mainline-design-09-report-excel-page01-wide.png) | [mainline-design-09-report-excel-page01-wide.png](corridor/mainline-design-09-report-excel-page01-wide.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | PDF 분석지 1쪽 | wide | [mainline-design-11-report-pdf-page01-wide.png](../../beta.57-tools/corridor/mainline-design-11-report-pdf-page01-wide.png) | [mainline-design-11-report-pdf-page01-wide.png](corridor/mainline-design-11-report-pdf-page01-wide.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | 결과 표 스크롤 | wide | [mainline-design-02-result-wide.png](../../beta.57-tools/corridor/mainline-design-02-result-wide.png) | [mainline-design-03-result-rows-wide.png](corridor/mainline-design-03-result-rows-wide.png) |
| 고속도로 종합분석 | 3.3절 · 측도–연결로 엇갈림 설계안 | 분석 결과 | wide | [side-road-design-02-result-wide.png](../../beta.57-tools/corridor/side-road-design-02-result-wide.png) | [side-road-design-02-result-wide.png](corridor/side-road-design-02-result-wide.png) |
| 고속도로 종합분석 | 3.3절 · 측도–연결로 엇갈림 설계안 | 결과 표 스크롤 | wide | [side-road-design-02-result-wide.png](../../beta.57-tools/corridor/side-road-design-02-result-wide.png) | [side-road-design-04-result-rows-wide.png](corridor/side-road-design-04-result-rows-wide.png) |
| 고속도로 종합분석 | 5.5절 · 첨두 15분 혼잡 | 분석 결과 | wide | [congestion-02-result-wide.png](../../beta.57-tools/corridor/congestion-02-result-wide.png) | [congestion-02-result-wide.png](corridor/congestion-02-result-wide.png) |
| 고속도로 종합분석 | 5.5절 · 첨두 15분 혼잡 | 결과 표 스크롤 | wide | [congestion-02-result-wide.png](../../beta.57-tools/corridor/congestion-02-result-wide.png) | [congestion-03-result-rows-wide.png](corridor/congestion-03-result-rows-wide.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 | 분석 결과 | wide | [operation-02-result-wide.png](../../beta.57-tools/corridor/operation-02-result-wide.png) | [operation-02-result-wide.png](corridor/operation-02-result-wide.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 | 결과 표 스크롤 | wide | [operation-02-result-wide.png](../../beta.57-tools/corridor/operation-02-result-wide.png) | [operation-03-result-rows-wide.png](corridor/operation-03-result-rows-wide.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | 입력 첫 화면 | narrow | [mainline-design-01-input-narrow.png](../../beta.57-tools/corridor/mainline-design-01-input-narrow.png) | [mainline-design-01-input-narrow.png](corridor/mainline-design-01-input-narrow.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | 분석 결과 | narrow | [mainline-design-03-result-narrow.png](../../beta.57-tools/corridor/mainline-design-03-result-narrow.png) | [mainline-design-03-result-narrow.png](corridor/mainline-design-03-result-narrow.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | 계산 과정 | narrow | [mainline-design-04-explain-step01-narrow.png](../../beta.57-tools/corridor/mainline-design-04-explain-step01-narrow.png) | [mainline-design-09-explain-step01-narrow.png](corridor/mainline-design-09-explain-step01-narrow.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | Excel 분석지 1쪽 | narrow | [mainline-design-09-report-excel-page01-narrow.png](../../beta.57-tools/corridor/mainline-design-09-report-excel-page01-narrow.png) | [mainline-design-14-report-excel-page01-narrow.png](corridor/mainline-design-14-report-excel-page01-narrow.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | PDF 분석지 1쪽 | narrow | [mainline-design-11-report-pdf-page01-narrow.png](../../beta.57-tools/corridor/mainline-design-11-report-pdf-page01-narrow.png) | [mainline-design-16-report-pdf-page01-narrow.png](corridor/mainline-design-16-report-pdf-page01-narrow.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 | 결과 표 스크롤 | narrow | [mainline-design-03-result-narrow.png](../../beta.57-tools/corridor/mainline-design-03-result-narrow.png) | [mainline-design-08-result-rows-narrow.png](corridor/mainline-design-08-result-rows-narrow.png) |
| 고속도로 종합분석 | 3.3절 · 측도–연결로 엇갈림 설계안 | 분석 결과 | narrow | [side-road-design-03-result-narrow.png](../../beta.57-tools/corridor/side-road-design-03-result-narrow.png) | [side-road-design-03-result-narrow.png](corridor/side-road-design-03-result-narrow.png) |
| 고속도로 종합분석 | 3.3절 · 측도–연결로 엇갈림 설계안 | 결과 표 스크롤 | narrow | [side-road-design-03-result-narrow.png](../../beta.57-tools/corridor/side-road-design-03-result-narrow.png) | [side-road-design-09-result-rows-narrow.png](corridor/side-road-design-09-result-rows-narrow.png) |
| 고속도로 종합분석 | 5.5절 · 첨두 15분 혼잡 | 분석 결과 | narrow | [congestion-04-result-narrow.png](../../beta.57-tools/corridor/congestion-04-result-narrow.png) | [congestion-04-result-narrow.png](corridor/congestion-04-result-narrow.png) |
| 고속도로 종합분석 | 5.5절 · 첨두 15분 혼잡 | 결과 표 스크롤 | narrow | [congestion-04-result-narrow.png](../../beta.57-tools/corridor/congestion-04-result-narrow.png) | [congestion-11-result-rows-narrow.png](corridor/congestion-11-result-rows-narrow.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 | 분석 결과 | narrow | [operation-02-result-narrow.png](../../beta.57-tools/corridor/operation-02-result-narrow.png) | [operation-02-result-narrow.png](corridor/operation-02-result-narrow.png) |
| 고속도로 종합분석 | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 | 결과 표 스크롤 | narrow | [operation-02-result-narrow.png](../../beta.57-tools/corridor/operation-02-result-narrow.png) | [operation-07-result-rows-narrow.png](corridor/operation-07-result-rows-narrow.png) |
| 다차로도로 | 예제 1 · 유형 I 운영 | 입력 첫 화면 | wide | [type-i-operation-01-input-wide.png](../../beta.57-tools/multilane/type-i-operation-01-input-wide.png) | [type-i-operation-01-input-wide.png](multilane/type-i-operation-01-input-wide.png) |
| 다차로도로 | 예제 1 · 유형 I 운영 | 분석 결과 | wide | [type-i-operation-02-result-wide.png](../../beta.57-tools/multilane/type-i-operation-02-result-wide.png) | [type-i-operation-02-result-wide.png](multilane/type-i-operation-02-result-wide.png) |
| 다차로도로 | 예제 1 · 유형 I 운영 | 계산 과정 | wide | [type-i-operation-03-explain-step01-wide.png](../../beta.57-tools/multilane/type-i-operation-03-explain-step01-wide.png) | [type-i-operation-03-explain-step01-wide.png](multilane/type-i-operation-03-explain-step01-wide.png) |
| 다차로도로 | 예제 1 · 유형 I 운영 | Excel 분석지 1쪽 | wide | [type-i-operation-07-report-excel-page01-wide.png](../../beta.57-tools/multilane/type-i-operation-07-report-excel-page01-wide.png) | [type-i-operation-07-report-excel-page01-wide.png](multilane/type-i-operation-07-report-excel-page01-wide.png) |
| 다차로도로 | 예제 1 · 유형 I 운영 | PDF 분석지 1쪽 | wide | [type-i-operation-09-report-pdf-page01-wide.png](../../beta.57-tools/multilane/type-i-operation-09-report-pdf-page01-wide.png) | [type-i-operation-09-report-pdf-page01-wide.png](multilane/type-i-operation-09-report-pdf-page01-wide.png) |
| 다차로도로 | 예제 1 · 유형 I 운영 | 입력 첫 화면 | narrow | [type-i-operation-01-input-narrow.png](../../beta.57-tools/multilane/type-i-operation-01-input-narrow.png) | [type-i-operation-01-input-narrow.png](multilane/type-i-operation-01-input-narrow.png) |
| 다차로도로 | 예제 1 · 유형 I 운영 | 분석 결과 | narrow | [type-i-operation-03-result-narrow.png](../../beta.57-tools/multilane/type-i-operation-03-result-narrow.png) | [type-i-operation-03-result-narrow.png](multilane/type-i-operation-03-result-narrow.png) |
| 다차로도로 | 예제 1 · 유형 I 운영 | 계산 과정 | narrow | [type-i-operation-04-explain-step01-narrow.png](../../beta.57-tools/multilane/type-i-operation-04-explain-step01-narrow.png) | [type-i-operation-04-explain-step01-narrow.png](multilane/type-i-operation-04-explain-step01-narrow.png) |
| 다차로도로 | 예제 1 · 유형 I 운영 | Excel 분석지 1쪽 | narrow | [type-i-operation-08-report-excel-page01-narrow.png](../../beta.57-tools/multilane/type-i-operation-08-report-excel-page01-narrow.png) | [type-i-operation-08-report-excel-page01-narrow.png](multilane/type-i-operation-08-report-excel-page01-narrow.png) |
| 다차로도로 | 예제 1 · 유형 I 운영 | PDF 분석지 1쪽 | narrow | [type-i-operation-10-report-pdf-page01-narrow.png](../../beta.57-tools/multilane/type-i-operation-10-report-pdf-page01-narrow.png) | [type-i-operation-10-report-pdf-page01-narrow.png](multilane/type-i-operation-10-report-pdf-page01-narrow.png) |
| 2차로도로 | 예제 5 · 오르막차로 설치 | 입력 첫 화면 | wide | [climbing-lane-01-input-wide.png](../../beta.57-tools/twolane/climbing-lane-01-input-wide.png) | [climbing-lane-01-input-wide.png](twolane/climbing-lane-01-input-wide.png) |
| 2차로도로 | 예제 5 · 오르막차로 설치 | 분석 결과 | wide | [climbing-lane-03-result-wide.png](../../beta.57-tools/twolane/climbing-lane-03-result-wide.png) | [climbing-lane-03-result-wide.png](twolane/climbing-lane-03-result-wide.png) |
| 2차로도로 | 예제 5 · 오르막차로 설치 | 계산 과정 | wide | [climbing-lane-05-explain-step01-wide.png](../../beta.57-tools/twolane/climbing-lane-05-explain-step01-wide.png) | [climbing-lane-05-explain-step01-wide.png](twolane/climbing-lane-05-explain-step01-wide.png) |
| 2차로도로 | 예제 5 · 오르막차로 설치 | Excel 분석지 1쪽 | wide | [climbing-lane-10-report-excel-page01-wide.png](../../beta.57-tools/twolane/climbing-lane-10-report-excel-page01-wide.png) | [climbing-lane-10-report-excel-page01-wide.png](twolane/climbing-lane-10-report-excel-page01-wide.png) |
| 2차로도로 | 예제 5 · 오르막차로 설치 | PDF 분석지 1쪽 | wide | [climbing-lane-12-report-pdf-page01-wide.png](../../beta.57-tools/twolane/climbing-lane-12-report-pdf-page01-wide.png) | [climbing-lane-12-report-pdf-page01-wide.png](twolane/climbing-lane-12-report-pdf-page01-wide.png) |
| 2차로도로 | 예제 5 · 오르막차로 설치 | 입력 첫 화면 | narrow | [climbing-lane-01-input-narrow.png](../../beta.57-tools/twolane/climbing-lane-01-input-narrow.png) | [climbing-lane-01-input-narrow.png](twolane/climbing-lane-01-input-narrow.png) |
| 2차로도로 | 예제 5 · 오르막차로 설치 | 분석 결과 | narrow | [climbing-lane-04-result-narrow.png](../../beta.57-tools/twolane/climbing-lane-04-result-narrow.png) | [climbing-lane-04-result-narrow.png](twolane/climbing-lane-04-result-narrow.png) |
| 2차로도로 | 예제 5 · 오르막차로 설치 | 계산 과정 | narrow | [climbing-lane-07-explain-step01-narrow.png](../../beta.57-tools/twolane/climbing-lane-07-explain-step01-narrow.png) | [climbing-lane-07-explain-step01-narrow.png](twolane/climbing-lane-07-explain-step01-narrow.png) |
| 2차로도로 | 예제 5 · 오르막차로 설치 | Excel 분석지 1쪽 | narrow | [climbing-lane-12-report-excel-page01-narrow.png](../../beta.57-tools/twolane/climbing-lane-12-report-excel-page01-narrow.png) | [climbing-lane-12-report-excel-page01-narrow.png](twolane/climbing-lane-12-report-excel-page01-narrow.png) |
| 2차로도로 | 예제 5 · 오르막차로 설치 | PDF 분석지 1쪽 | narrow | [climbing-lane-14-report-pdf-page01-narrow.png](../../beta.57-tools/twolane/climbing-lane-14-report-pdf-page01-narrow.png) | [climbing-lane-14-report-pdf-page01-narrow.png](twolane/climbing-lane-14-report-pdf-page01-narrow.png) |
| 도시부 간선도로 | 예제 1 · 구간통행시간 조사자료 | 입력 첫 화면 | wide | [travel-time-01-input-wide.png](../../beta.57-tools/arterial/travel-time-01-input-wide.png) | [travel-time-01-input-wide.png](arterial/travel-time-01-input-wide.png) |
| 도시부 간선도로 | 예제 1 · 구간통행시간 조사자료 | 분석 결과 | wide | [travel-time-03-result-wide.png](../../beta.57-tools/arterial/travel-time-03-result-wide.png) | [travel-time-03-result-wide.png](arterial/travel-time-03-result-wide.png) |
| 도시부 간선도로 | 예제 1 · 구간통행시간 조사자료 | 계산 과정 | wide | [travel-time-04-explain-step01-wide.png](../../beta.57-tools/arterial/travel-time-04-explain-step01-wide.png) | [travel-time-04-explain-step01-wide.png](arterial/travel-time-04-explain-step01-wide.png) |
| 도시부 간선도로 | 예제 1 · 구간통행시간 조사자료 | Excel 분석지 1쪽 | wide | [travel-time-10-report-excel-page01-wide.png](../../beta.57-tools/arterial/travel-time-10-report-excel-page01-wide.png) | [travel-time-10-report-excel-page01-wide.png](arterial/travel-time-10-report-excel-page01-wide.png) |
| 도시부 간선도로 | 예제 1 · 구간통행시간 조사자료 | PDF 분석지 1쪽 | wide | [travel-time-12-report-pdf-page01-wide.png](../../beta.57-tools/arterial/travel-time-12-report-pdf-page01-wide.png) | [travel-time-12-report-pdf-page01-wide.png](arterial/travel-time-12-report-pdf-page01-wide.png) |
| 도시부 간선도로 | 예제 1 · 구간통행시간 조사자료 | 입력 첫 화면 | narrow | [travel-time-01-input-narrow.png](../../beta.57-tools/arterial/travel-time-01-input-narrow.png) | [travel-time-01-input-narrow.png](arterial/travel-time-01-input-narrow.png) |
| 도시부 간선도로 | 예제 1 · 구간통행시간 조사자료 | 분석 결과 | narrow | [travel-time-03-result-narrow.png](../../beta.57-tools/arterial/travel-time-03-result-narrow.png) | [travel-time-03-result-narrow.png](arterial/travel-time-03-result-narrow.png) |
| 도시부 간선도로 | 예제 1 · 구간통행시간 조사자료 | 계산 과정 | narrow | [travel-time-04-explain-step01-narrow.png](../../beta.57-tools/arterial/travel-time-04-explain-step01-narrow.png) | [travel-time-04-explain-step01-narrow.png](arterial/travel-time-04-explain-step01-narrow.png) |
| 도시부 간선도로 | 예제 1 · 구간통행시간 조사자료 | Excel 분석지 1쪽 | narrow | [travel-time-10-report-excel-page01-narrow.png](../../beta.57-tools/arterial/travel-time-10-report-excel-page01-narrow.png) | [travel-time-10-report-excel-page01-narrow.png](arterial/travel-time-10-report-excel-page01-narrow.png) |
| 도시부 간선도로 | 예제 1 · 구간통행시간 조사자료 | PDF 분석지 1쪽 | narrow | [travel-time-12-report-pdf-page01-narrow.png](../../beta.57-tools/arterial/travel-time-12-report-pdf-page01-narrow.png) | [travel-time-12-report-pdf-page01-narrow.png](arterial/travel-time-12-report-pdf-page01-narrow.png) |
| 보행자시설 | 예제 5 | 입력 첫 화면 | wide | [stairs-design-01-input-wide.png](../../beta.57-tools/pedestrian/stairs-design-01-input-wide.png) | [stairs-design-01-input-wide.png](pedestrian/stairs-design-01-input-wide.png) |
| 보행자시설 | 예제 5 | 분석 결과 | wide | [stairs-design-02-result-wide.png](../../beta.57-tools/pedestrian/stairs-design-02-result-wide.png) | [stairs-design-02-result-wide.png](pedestrian/stairs-design-02-result-wide.png) |
| 보행자시설 | 예제 5 | 계산 과정 | wide | [stairs-design-03-explain-step01-wide.png](../../beta.57-tools/pedestrian/stairs-design-03-explain-step01-wide.png) | [stairs-design-03-explain-step01-wide.png](pedestrian/stairs-design-03-explain-step01-wide.png) |
| 보행자시설 | 예제 5 | Excel 분석지 1쪽 | wide | [stairs-design-09-report-excel-page01-wide.png](../../beta.57-tools/pedestrian/stairs-design-09-report-excel-page01-wide.png) | [stairs-design-09-report-excel-page01-wide.png](pedestrian/stairs-design-09-report-excel-page01-wide.png) |
| 보행자시설 | 예제 5 | PDF 분석지 1쪽 | wide | [stairs-design-11-report-pdf-page01-wide.png](../../beta.57-tools/pedestrian/stairs-design-11-report-pdf-page01-wide.png) | [stairs-design-11-report-pdf-page01-wide.png](pedestrian/stairs-design-11-report-pdf-page01-wide.png) |
| 보행자시설 | 예제 1 | 분석 결과 | wide | [walkway-operation-03-result-wide.png](../../beta.57-tools/pedestrian/walkway-operation-03-result-wide.png) | [walkway-operation-03-result-wide.png](pedestrian/walkway-operation-03-result-wide.png) |
| 보행자시설 | 예제 1 | Excel 분석지 1쪽 | wide | [walkway-operation-10-report-excel-page01-wide.png](../../beta.57-tools/pedestrian/walkway-operation-10-report-excel-page01-wide.png) | [walkway-operation-10-report-excel-page01-wide.png](pedestrian/walkway-operation-10-report-excel-page01-wide.png) |
| 보행자시설 | 예제 1 | PDF 분석지 1쪽 | wide | [walkway-operation-12-report-pdf-page01-wide.png](../../beta.57-tools/pedestrian/walkway-operation-12-report-pdf-page01-wide.png) | [walkway-operation-12-report-pdf-page01-wide.png](pedestrian/walkway-operation-12-report-pdf-page01-wide.png) |
| 보행자시설 | 예제 5 | 입력 첫 화면 | narrow | [stairs-design-01-input-narrow.png](../../beta.57-tools/pedestrian/stairs-design-01-input-narrow.png) | [stairs-design-01-input-narrow.png](pedestrian/stairs-design-01-input-narrow.png) |
| 보행자시설 | 예제 5 | 분석 결과 | narrow | [stairs-design-03-result-narrow.png](../../beta.57-tools/pedestrian/stairs-design-03-result-narrow.png) | [stairs-design-03-result-narrow.png](pedestrian/stairs-design-03-result-narrow.png) |
| 보행자시설 | 예제 5 | 계산 과정 | narrow | [stairs-design-04-explain-step01-narrow.png](../../beta.57-tools/pedestrian/stairs-design-04-explain-step01-narrow.png) | [stairs-design-04-explain-step01-narrow.png](pedestrian/stairs-design-04-explain-step01-narrow.png) |
| 보행자시설 | 예제 5 | Excel 분석지 1쪽 | narrow | [stairs-design-10-report-excel-page01-narrow.png](../../beta.57-tools/pedestrian/stairs-design-10-report-excel-page01-narrow.png) | [stairs-design-10-report-excel-page01-narrow.png](pedestrian/stairs-design-10-report-excel-page01-narrow.png) |
| 보행자시설 | 예제 5 | PDF 분석지 1쪽 | narrow | [stairs-design-12-report-pdf-page01-narrow.png](../../beta.57-tools/pedestrian/stairs-design-12-report-pdf-page01-narrow.png) | [stairs-design-12-report-pdf-page01-narrow.png](pedestrian/stairs-design-12-report-pdf-page01-narrow.png) |
| 보행자시설 | 예제 1 | 분석 결과 | narrow | [walkway-operation-05-result-narrow.png](../../beta.57-tools/pedestrian/walkway-operation-05-result-narrow.png) | [walkway-operation-05-result-narrow.png](pedestrian/walkway-operation-05-result-narrow.png) |
| 보행자시설 | 예제 1 | Excel 분석지 1쪽 | narrow | [walkway-operation-12-report-excel-page01-narrow.png](../../beta.57-tools/pedestrian/walkway-operation-12-report-excel-page01-narrow.png) | [walkway-operation-12-report-excel-page01-narrow.png](pedestrian/walkway-operation-12-report-excel-page01-narrow.png) |
| 보행자시설 | 예제 1 | PDF 분석지 1쪽 | narrow | [walkway-operation-14-report-pdf-page01-narrow.png](../../beta.57-tools/pedestrian/walkway-operation-14-report-pdf-page01-narrow.png) | [walkway-operation-14-report-pdf-page01-narrow.png](pedestrian/walkway-operation-14-report-pdf-page01-narrow.png) |
| 자전거도로 | 예제 1 | 입력 첫 화면 | wide | [basic-1-01-input-wide.png](../../beta.57-tools/bicycle/basic-1-01-input-wide.png) | [basic-1-01-input-wide.png](bicycle/basic-1-01-input-wide.png) |
| 자전거도로 | 예제 1 | 분석 결과 | wide | [basic-1-03-result-wide.png](../../beta.57-tools/bicycle/basic-1-03-result-wide.png) | [basic-1-03-result-wide.png](bicycle/basic-1-03-result-wide.png) |
| 자전거도로 | 예제 1 | 계산 과정 | wide | [basic-1-04-explain-step01-wide.png](../../beta.57-tools/bicycle/basic-1-04-explain-step01-wide.png) | [basic-1-04-explain-step01-wide.png](bicycle/basic-1-04-explain-step01-wide.png) |
| 자전거도로 | 예제 1 | Excel 분석지 1쪽 | wide | [basic-1-09-report-excel-page01-wide.png](../../beta.57-tools/bicycle/basic-1-09-report-excel-page01-wide.png) | [basic-1-09-report-excel-page01-wide.png](bicycle/basic-1-09-report-excel-page01-wide.png) |
| 자전거도로 | 예제 1 | PDF 분석지 1쪽 | wide | [basic-1-11-report-pdf-page01-wide.png](../../beta.57-tools/bicycle/basic-1-11-report-pdf-page01-wide.png) | [basic-1-11-report-pdf-page01-wide.png](bicycle/basic-1-11-report-pdf-page01-wide.png) |
| 자전거도로 | 예제 1 | 입력 첫 화면 | narrow | [basic-1-01-input-narrow.png](../../beta.57-tools/bicycle/basic-1-01-input-narrow.png) | [basic-1-01-input-narrow.png](bicycle/basic-1-01-input-narrow.png) |
| 자전거도로 | 예제 1 | 분석 결과 | narrow | [basic-1-08-result-narrow.png](../../beta.57-tools/bicycle/basic-1-08-result-narrow.png) | [basic-1-08-result-narrow.png](bicycle/basic-1-08-result-narrow.png) |
| 자전거도로 | 예제 1 | 계산 과정 | narrow | [basic-1-09-explain-step01-narrow.png](../../beta.57-tools/bicycle/basic-1-09-explain-step01-narrow.png) | [basic-1-09-explain-step01-narrow.png](bicycle/basic-1-09-explain-step01-narrow.png) |
| 자전거도로 | 예제 1 | Excel 분석지 1쪽 | narrow | [basic-1-14-report-excel-page01-narrow.png](../../beta.57-tools/bicycle/basic-1-14-report-excel-page01-narrow.png) | [basic-1-14-report-excel-page01-narrow.png](bicycle/basic-1-14-report-excel-page01-narrow.png) |
| 자전거도로 | 예제 1 | PDF 분석지 1쪽 | narrow | [basic-1-16-report-pdf-page01-narrow.png](../../beta.57-tools/bicycle/basic-1-16-report-pdf-page01-narrow.png) | [basic-1-16-report-pdf-page01-narrow.png](bicycle/basic-1-16-report-pdf-page01-narrow.png) |
| 대중교통 | 편람 예제 1~6 | 입력 첫 화면 | wide | [route-examples-1-6-01-input-wide.png](../../beta.57-tools/transit/route-examples-1-6-01-input-wide.png) | [route-examples-1-6-01-input-wide.png](transit/route-examples-1-6-01-input-wide.png) |
| 대중교통 | 편람 예제 1~6 | 분석 결과 | wide | [route-examples-1-6-04-result-wide.png](../../beta.57-tools/transit/route-examples-1-6-04-result-wide.png) | [route-examples-1-6-04-result-wide.png](transit/route-examples-1-6-04-result-wide.png) |
| 대중교통 | 편람 예제 1~6 | 계산 과정 | wide | [route-examples-1-6-07-explain-step01-wide.png](../../beta.57-tools/transit/route-examples-1-6-07-explain-step01-wide.png) | [route-examples-1-6-07-explain-step01-wide.png](transit/route-examples-1-6-07-explain-step01-wide.png) |
| 대중교통 | 편람 예제 1~6 | Excel 분석지 1쪽 | wide | [route-examples-1-6-17-report-excel-page01-wide.png](../../beta.57-tools/transit/route-examples-1-6-17-report-excel-page01-wide.png) | [route-examples-1-6-17-report-excel-page01-wide.png](transit/route-examples-1-6-17-report-excel-page01-wide.png) |
| 대중교통 | 편람 예제 1~6 | PDF 분석지 1쪽 | wide | [route-examples-1-6-21-report-pdf-page01-wide.png](../../beta.57-tools/transit/route-examples-1-6-21-report-pdf-page01-wide.png) | [route-examples-1-6-21-report-pdf-page01-wide.png](transit/route-examples-1-6-21-report-pdf-page01-wide.png) |
| 대중교통 | 편람 예제 1~6 | 입력 첫 화면 | narrow | [route-examples-1-6-01-input-narrow.png](../../beta.57-tools/transit/route-examples-1-6-01-input-narrow.png) | [route-examples-1-6-01-input-narrow.png](transit/route-examples-1-6-01-input-narrow.png) |
| 대중교통 | 편람 예제 1~6 | 분석 결과 | narrow | [route-examples-1-6-16-result-narrow.png](../../beta.57-tools/transit/route-examples-1-6-16-result-narrow.png) | [route-examples-1-6-16-result-narrow.png](transit/route-examples-1-6-16-result-narrow.png) |
| 대중교통 | 편람 예제 1~6 | 계산 과정 | narrow | [route-examples-1-6-21-explain-step01-narrow.png](../../beta.57-tools/transit/route-examples-1-6-21-explain-step01-narrow.png) | [route-examples-1-6-21-explain-step01-narrow.png](transit/route-examples-1-6-21-explain-step01-narrow.png) |
| 대중교통 | 편람 예제 1~6 | Excel 분석지 1쪽 | narrow | [route-examples-1-6-31-report-excel-page01-narrow.png](../../beta.57-tools/transit/route-examples-1-6-31-report-excel-page01-narrow.png) | [route-examples-1-6-31-report-excel-page01-narrow.png](transit/route-examples-1-6-31-report-excel-page01-narrow.png) |
| 대중교통 | 편람 예제 1~6 | PDF 분석지 1쪽 | narrow | [route-examples-1-6-35-report-pdf-page01-narrow.png](../../beta.57-tools/transit/route-examples-1-6-35-report-pdf-page01-narrow.png) | [route-examples-1-6-35-report-pdf-page01-narrow.png](transit/route-examples-1-6-35-report-pdf-page01-narrow.png) |

## 관찰

- 캡처 도구의 관찰 기록 없음.

## 미실행

- 비교표에 지정한 화면을 모두 게시했습니다.
