# 신호교차로 사용자 결정

### 신호 입력과 분석지

| 날짜 | 결정 | 근거 |
| --- | --- | --- |
| 2026-12-07 | 신호 분석 결과의 현시도 교체를 취소하고 beta.50 결과 화면을 유지한다. | [#94](https://github.com/OutsiderStudent/khca-2026/pull/94) |
| 2026-12-07 | 새 분석·신규 현시 황색 기본값은 3초로 두고 기존 값은 보존한다. 황색 입력칸에는 숫자만 표시한다. | [#96](https://github.com/OutsiderStudent/khca-2026/pull/96) · [#99](https://github.com/OutsiderStudent/khca-2026/pull/99) · [beta.51](../release-notes/0.1.0-beta.51.md) · [beta.52](../release-notes/0.1.0-beta.52.md) |
| 2026-12-07 | 진출 갈래가 없는 이동류의 교통량 입력을 차단한다. 4지 이하에서 유턴 열은 유턴 차로가 있을 때 표시한다. 기존 파일에 유턴 교통량이 남은 경우 편집을 위해 열을 표시한다. | [#96](https://github.com/OutsiderStudent/khca-2026/pull/96) · [#101](https://github.com/OutsiderStudent/khca-2026/pull/101) · [beta.51](../release-notes/0.1.0-beta.51.md) · [beta.53](../release-notes/0.1.0-beta.53.md) |
| 2026-12-07 | 우회전 운영은 상시 우회전과 적신호시 우회전 금지 중에서 선택한다. 보행 차단 없음은 횡단보도 입력으로, 전용신호는 현시의 우회전 지정으로 자동 판정한다. | [#101](https://github.com/OutsiderStudent/khca-2026/pull/101) · [beta.53](../release-notes/0.1.0-beta.53.md) |
| 2026-12-07 | 신호 운영 카드를 현시 시간·이동 탭에 통합한다. 비보호 좌회전과 적신호시 우회전 금지는 탭의 토글, 우회전 보행녹색은 현시 카드에서 설정한다. | [#103](https://github.com/OutsiderStudent/khca-2026/pull/103) · [beta.54](../release-notes/0.1.0-beta.54.md) |
| 2026-12-07 | 현시 지정 보행녹색에 횡단보도 길이가 있으면 경찰청 업무편람의 최소 보행시간(7초 + 길이/보행속도, 올림)을 적용한다. 지정 현시의 녹색 합을 상한으로 둔다. | [#98](https://github.com/OutsiderStudent/khca-2026/pull/98) · [beta.52](../release-notes/0.1.0-beta.52.md) |
| 2026-12-07 | 신호 Excel 분석지는 KHCS 양식으로 맞춘다. 해당 없음·미입력·미산정과 지정된 교통량·중차량·차로별 이동류·증분지체의 0은 빈칸, 경사 보정 등의 0은 숫자로 표시한다. 초기대기행렬은 차로당 평균을 표시한다. | [#39](https://github.com/OutsiderStudent/khca-2026/pull/39) · [#98](https://github.com/OutsiderStudent/khca-2026/pull/98) · [beta.52](../release-notes/0.1.0-beta.52.md) |
| 2026-12-07 | 신호 현시 탭의 이동표는 카드로 감싸고 머리글을 구분한다. | 사용자 요청 · 신호교차로 현시 탭 이동표 정리 |

### 신호교차로 분석지의 조사일만 있는 경우

- **기본안은 프로젝트의 조사일을 표시하는 것입니다.** KHCA는 조사시간이 비어 있어도 기존 프로젝트의 날짜를 보존합니다. KHCS 대조 사례의 조사일시 셀은 공란입니다. 이 차이는 계산과 무관합니다.
- 대안은 조사시간까지 기록된 사례에만 일시를 표시하는 것입니다. 조사일만 있는 실제 작업의 요구를 확인한 후 `dotnet/Desktop2026/Tools/Signal/SignalAnalysisSheet.cs`의 `Survey`에서 표시를 바꾸고 파일 저장 방식은 유지합니다. [대조 기준 #132](https://github.com/OutsiderStudent/khca-2026/pull/132)

## SIG-UI-01 · 신호 최적화 비교와 검색 (2026-12-14)

현시 비교 창에서 현시별 비교 탭과 시간표를 제거하고 교차로·접근로 지체 비교를 한 화면에 둔다. 주기 범위 검색은 검색 결과의 현시 상세를 유지한다. 화면 예의 1,206초는 편람 상한이 아니라 두 현시 각각 600초에 황색·전적색 6초를 더한 내부 탐색 한계다. 첫 화면에는 입력한 현시에서 산정한 하한만 안내한다. `OptimizationCycleBounds`와 실제 검색 유효성 검사는 유지한다.
