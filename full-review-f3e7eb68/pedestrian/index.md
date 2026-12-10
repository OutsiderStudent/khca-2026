# 보행자시설

## Claude 검토 체크포인트

- 다른 이름으로 저장
- 보행량을 직접 입력하는 토글
- 시설 종류와 판정 모드
- 보행류율·점유 공간과 LOS
- 입력 오류 때 포커스

## 캡처

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [화면 01](dropdown-37-1280x800.png) | 메뉴 또는 입력 목록을 펼쳤습니다. 너비와 항목을 확인합니다. |
| [화면 02](input-36-1280x800.png) | 보행자시설 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 03](input-67-1024x720.png) | 보행자시설 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 04](result-38-1280x800.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |
| [화면 05](result-68-1024x720.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |

## 모드별 Windows CI 캡처

| 순번 | 예제·화면과 확인할 것 |
| --- | --- |
| [01](common-01-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 기본 조건 · 상단 |
| [02](common-02-blank-scroll-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 기본 조건 · 세로 스크롤 56px |
| [03](common-03-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 보행지장시설 · 상단 |
| [04](walkway-operation-01-input-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [05](walkway-operation-02-details-closed-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [06](walkway-operation-03-details-open-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [07](walkway-operation-04-input-scroll-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 56px |
| [08](walkway-operation-05-input-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 보행지장시설 · 상단 |
| [09](walkway-operation-06-result-1280x800.png) | 예제 1 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [10](walkway-operation-07-explain-step01-1280x800.png) | 예제 1 · 계산 설명 · 단계 1 유효폭 |
| [11](walkway-operation-08-explain-step02-1280x800.png) | 예제 1 · 계산 설명 · 단계 2 보행교통류율 |
| [12](walkway-operation-09-explain-step03-1280x800.png) | 예제 1 · 계산 설명 · 단계 3 서비스수준 |
| [13](walkway-operation-10-error-field-1280x800.png) | 예제 1 · 오류 조건 · 보행량 −1 |
| [14](walkway-operation-11-error-dialog-1280x800.png) | 예제 1 · 입력 오류 안내 · 보행량 −1 |
| [15](walkway-operation-12-error-inline-1280x800.png) | 예제 1 · 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [16](walkway-operation-13-save-dialog-1280x800.png) | 예제 1 · 입력 수정 후 닫기 · 저장 확인 |
| [17](stairs-operation-01-input-1280x800.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [18](stairs-operation-02-input-scroll-1280x800.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 51px |
| [19](stairs-operation-03-result-1280x800.png) | 예제 2 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [20](stairs-operation-04-explain-step01-1280x800.png) | 예제 2 · 계산 설명 · 단계 1 유효폭 |
| [21](stairs-operation-05-explain-step02-1280x800.png) | 예제 2 · 계산 설명 · 단계 2 보행교통류율 |
| [22](stairs-operation-06-explain-step03-1280x800.png) | 예제 2 · 계산 설명 · 단계 3 서비스수준 |
| [23](stairs-operation-07-error-field-1280x800.png) | 예제 2 · 오류 조건 · 보행량 −1 |
| [24](stairs-operation-08-error-dialog-1280x800.png) | 예제 2 · 입력 오류 안내 · 보행량 −1 |
| [25](stairs-operation-09-error-inline-1280x800.png) | 예제 2 · 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [26](stairs-operation-10-save-dialog-1280x800.png) | 예제 2 · 입력 수정 후 닫기 · 저장 확인 |
| [27](waiting-operation-01-input-1280x800.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [28](waiting-operation-02-input-scroll-1280x800.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 9px |
| [29](waiting-operation-03-result-1280x800.png) | 예제 3 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [30](waiting-operation-04-explain-step01-1280x800.png) | 예제 3 · 계산 설명 · 단계 1 점유공간 |
| [31](waiting-operation-05-explain-step02-1280x800.png) | 예제 3 · 계산 설명 · 단계 2 서비스수준 |
| [32](waiting-operation-06-error-field-1280x800.png) | 예제 3 · 오류 조건 · 보행량 −1 |
| [33](waiting-operation-07-error-dialog-1280x800.png) | 예제 3 · 입력 오류 안내 · 보행량 −1 |
| [34](waiting-operation-08-error-inline-1280x800.png) | 예제 3 · 오류 확인 후 입력 위치 · 최대 대기자 수 (인)에 0 이상의 숫자를 입력하세요. |
| [35](waiting-operation-09-save-dialog-1280x800.png) | 예제 3 · 입력 수정 후 닫기 · 저장 확인 |
| [36](walkway-design-01-input-1280x800.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [37](walkway-design-02-input-scroll-1280x800.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 51px |
| [38](walkway-design-03-input-1280x800.png) | 예제 4 · 편람 예제 입력 › 입력 › 보행지장시설 · 상단 |
| [39](walkway-design-04-result-1280x800.png) | 예제 4 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [40](walkway-design-05-explain-step01-1280x800.png) | 예제 4 · 계산 설명 · 단계 1 필요 유효폭 |
| [41](walkway-design-06-explain-step02-1280x800.png) | 예제 4 · 계산 설명 · 단계 2 최소 실제폭 |
| [42](walkway-design-07-explain-step03-1280x800.png) | 예제 4 · 계산 설명 · 단계 3 목표 서비스수준 |
| [43](walkway-design-08-error-field-1280x800.png) | 예제 4 · 오류 조건 · 보행량 −1 |
| [44](walkway-design-09-error-dialog-1280x800.png) | 예제 4 · 입력 오류 안내 · 보행량 −1 |
| [45](walkway-design-10-error-inline-1280x800.png) | 예제 4 · 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [46](walkway-design-11-save-dialog-1280x800.png) | 예제 4 · 입력 수정 후 닫기 · 저장 확인 |
| [47](stairs-design-01-input-1280x800.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [48](stairs-design-02-details-closed-1280x800.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [49](stairs-design-03-details-open-1280x800.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [50](stairs-design-04-input-scroll-1280x800.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 51px |
| [51](stairs-design-05-result-1280x800.png) | 예제 5 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [52](stairs-design-06-explain-step01-1280x800.png) | 예제 5 · 계산 설명 · 단계 1 필요 유효폭 |
| [53](stairs-design-07-explain-step02-1280x800.png) | 예제 5 · 계산 설명 · 단계 2 최소 실제폭 |
| [54](stairs-design-08-explain-step03-1280x800.png) | 예제 5 · 계산 설명 · 단계 3 목표 서비스수준 |
| [55](stairs-design-09-error-field-1280x800.png) | 예제 5 · 오류 조건 · 보행량 −1 |
| [56](stairs-design-10-error-dialog-1280x800.png) | 예제 5 · 입력 오류 안내 · 보행량 −1 |
| [57](stairs-design-11-error-inline-1280x800.png) | 예제 5 · 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [58](stairs-design-12-save-dialog-1280x800.png) | 예제 5 · 입력 수정 후 닫기 · 저장 확인 |
| [59](waiting-design-01-input-1280x800.png) | 예제 6 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [60](waiting-design-02-result-1280x800.png) | 예제 6 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [61](waiting-design-03-explain-step01-1280x800.png) | 예제 6 · 계산 설명 · 단계 1 필요 면적 |
| [62](waiting-design-04-explain-step02-1280x800.png) | 예제 6 · 계산 설명 · 단계 2 목표 서비스수준 |
| [63](waiting-design-05-error-field-1280x800.png) | 예제 6 · 오류 조건 · 보행량 −1 |
| [64](waiting-design-06-error-dialog-1280x800.png) | 예제 6 · 입력 오류 안내 · 보행량 −1 |
| [65](waiting-design-07-error-inline-1280x800.png) | 예제 6 · 오류 확인 후 입력 위치 · 목표 대기자 수 (인)에 0 이상의 숫자를 입력하세요. |
| [66](waiting-design-08-save-dialog-1280x800.png) | 예제 6 · 입력 수정 후 닫기 · 저장 확인 |
| [67](common-01-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 기본 조건 · 상단 |
| [68](common-02-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 보행지장시설 · 상단 |
| [69](walkway-operation-01-input-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [70](walkway-operation-02-details-closed-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [71](walkway-operation-03-details-open-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [72](walkway-operation-04-input-scroll-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 136px |
| [73](walkway-operation-05-input-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 보행지장시설 · 상단 |
| [74](walkway-operation-06-result-1024x720.png) | 예제 1 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [75](walkway-operation-07-explain-step01-1024x720.png) | 예제 1 · 계산 설명 · 단계 1 유효폭 |
| [76](walkway-operation-08-explain-step02-1024x720.png) | 예제 1 · 계산 설명 · 단계 2 보행교통류율 |
| [77](walkway-operation-09-explain-step03-1024x720.png) | 예제 1 · 계산 설명 · 단계 3 서비스수준 |
| [78](walkway-operation-10-error-field-1024x720.png) | 예제 1 · 오류 조건 · 보행량 −1 |
| [79](walkway-operation-11-error-dialog-1024x720.png) | 예제 1 · 입력 오류 안내 · 보행량 −1 |
| [80](walkway-operation-12-error-inline-1024x720.png) | 예제 1 · 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [81](walkway-operation-13-save-dialog-1024x720.png) | 예제 1 · 입력 수정 후 닫기 · 저장 확인 |
| [82](stairs-operation-01-input-1024x720.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [83](stairs-operation-02-result-1024x720.png) | 예제 2 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [84](stairs-operation-03-explain-step01-1024x720.png) | 예제 2 · 계산 설명 · 단계 1 유효폭 |
| [85](stairs-operation-04-explain-step02-1024x720.png) | 예제 2 · 계산 설명 · 단계 2 보행교통류율 |
| [86](stairs-operation-05-explain-step03-1024x720.png) | 예제 2 · 계산 설명 · 단계 3 서비스수준 |
| [87](stairs-operation-06-error-field-1024x720.png) | 예제 2 · 오류 조건 · 보행량 −1 |
| [88](stairs-operation-07-error-dialog-1024x720.png) | 예제 2 · 입력 오류 안내 · 보행량 −1 |
| [89](stairs-operation-08-error-inline-1024x720.png) | 예제 2 · 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [90](stairs-operation-09-save-dialog-1024x720.png) | 예제 2 · 입력 수정 후 닫기 · 저장 확인 |
| [91](waiting-operation-01-input-1024x720.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [92](waiting-operation-02-result-1024x720.png) | 예제 3 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [93](waiting-operation-03-explain-step01-1024x720.png) | 예제 3 · 계산 설명 · 단계 1 점유공간 |
| [94](waiting-operation-04-explain-step02-1024x720.png) | 예제 3 · 계산 설명 · 단계 2 서비스수준 |
| [95](waiting-operation-05-error-field-1024x720.png) | 예제 3 · 오류 조건 · 보행량 −1 |
| [96](waiting-operation-06-error-dialog-1024x720.png) | 예제 3 · 입력 오류 안내 · 보행량 −1 |
| [97](waiting-operation-07-error-inline-1024x720.png) | 예제 3 · 오류 확인 후 입력 위치 · 최대 대기자 수 (인)에 0 이상의 숫자를 입력하세요. |
| [98](waiting-operation-08-save-dialog-1024x720.png) | 예제 3 · 입력 수정 후 닫기 · 저장 확인 |
| [99](walkway-design-01-input-1024x720.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [100](walkway-design-02-input-1024x720.png) | 예제 4 · 편람 예제 입력 › 입력 › 보행지장시설 · 상단 |
| [101](walkway-design-03-result-1024x720.png) | 예제 4 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [102](walkway-design-04-explain-step01-1024x720.png) | 예제 4 · 계산 설명 · 단계 1 필요 유효폭 |
| [103](walkway-design-05-explain-step02-1024x720.png) | 예제 4 · 계산 설명 · 단계 2 최소 실제폭 |
| [104](walkway-design-06-explain-step03-1024x720.png) | 예제 4 · 계산 설명 · 단계 3 목표 서비스수준 |
| [105](walkway-design-07-error-field-1024x720.png) | 예제 4 · 오류 조건 · 보행량 −1 |
| [106](walkway-design-08-error-dialog-1024x720.png) | 예제 4 · 입력 오류 안내 · 보행량 −1 |
| [107](walkway-design-09-error-inline-1024x720.png) | 예제 4 · 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [108](walkway-design-10-save-dialog-1024x720.png) | 예제 4 · 입력 수정 후 닫기 · 저장 확인 |
| [109](stairs-design-01-input-1024x720.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [110](stairs-design-02-details-closed-1024x720.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [111](stairs-design-03-details-open-1024x720.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [112](stairs-design-04-input-scroll-1024x720.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 131px |
| [113](stairs-design-05-result-1024x720.png) | 예제 5 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [114](stairs-design-06-explain-step01-1024x720.png) | 예제 5 · 계산 설명 · 단계 1 필요 유효폭 |
| [115](stairs-design-07-explain-step02-1024x720.png) | 예제 5 · 계산 설명 · 단계 2 최소 실제폭 |
| [116](stairs-design-08-explain-step03-1024x720.png) | 예제 5 · 계산 설명 · 단계 3 목표 서비스수준 |
| [117](stairs-design-09-error-field-1024x720.png) | 예제 5 · 오류 조건 · 보행량 −1 |
| [118](stairs-design-10-error-dialog-1024x720.png) | 예제 5 · 입력 오류 안내 · 보행량 −1 |
| [119](stairs-design-11-error-inline-1024x720.png) | 예제 5 · 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [120](stairs-design-12-save-dialog-1024x720.png) | 예제 5 · 입력 수정 후 닫기 · 저장 확인 |
| [121](waiting-design-01-input-1024x720.png) | 예제 6 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [122](waiting-design-02-result-1024x720.png) | 예제 6 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [123](waiting-design-03-explain-step01-1024x720.png) | 예제 6 · 계산 설명 · 단계 1 필요 면적 |
| [124](waiting-design-04-explain-step02-1024x720.png) | 예제 6 · 계산 설명 · 단계 2 목표 서비스수준 |
| [125](waiting-design-05-error-field-1024x720.png) | 예제 6 · 오류 조건 · 보행량 −1 |
| [126](waiting-design-06-error-dialog-1024x720.png) | 예제 6 · 입력 오류 안내 · 보행량 −1 |
| [127](waiting-design-07-error-inline-1024x720.png) | 예제 6 · 오류 확인 후 입력 위치 · 목표 대기자 수 (인)에 0 이상의 숫자를 입력하세요. |
| [128](waiting-design-08-save-dialog-1024x720.png) | 예제 6 · 입력 수정 후 닫기 · 저장 확인 |

## 계산서 페이지 · Linux 렌더

| 순번 | 예제와 결과 쪽 |
| --- | --- |
| [01](walkway-operation-report-excel-page01-1280x800.png) | 예제 1 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](walkway-operation-report-excel-page02-1280x800.png) | 예제 1 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [03](walkway-operation-report-pdf-page01-1280x800.png) | 예제 1 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [04](stairs-operation-report-excel-page01-1280x800.png) | 예제 2 · report-excel 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [05](stairs-operation-report-pdf-page01-1280x800.png) | 예제 2 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](waiting-operation-report-excel-page01-1280x800.png) | 예제 3 · report-excel 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [07](waiting-operation-report-pdf-page01-1280x800.png) | 예제 3 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [08](walkway-design-report-excel-page01-1280x800.png) | 예제 4 · report-excel 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [09](walkway-design-report-pdf-page01-1280x800.png) | 예제 4 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [10](stairs-design-report-excel-page01-1280x800.png) | 예제 5 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [11](stairs-design-report-excel-page02-1280x800.png) | 예제 5 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [12](stairs-design-report-pdf-page01-1280x800.png) | 예제 5 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [13](waiting-design-report-excel-page01-1280x800.png) | 예제 6 · report-excel 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [14](waiting-design-report-pdf-page01-1280x800.png) | 예제 6 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [01](walkway-operation-report-excel-page01-1280x800.png) | 예제 1 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](walkway-operation-report-excel-page02-1280x800.png) | 예제 1 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [03](walkway-operation-report-pdf-page01-1280x800.png) | 예제 1 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [04](stairs-operation-report-excel-page01-1280x800.png) | 예제 2 · report-excel 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [05](stairs-operation-report-pdf-page01-1280x800.png) | 예제 2 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](waiting-operation-report-excel-page01-1280x800.png) | 예제 3 · report-excel 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [07](waiting-operation-report-pdf-page01-1280x800.png) | 예제 3 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [08](walkway-design-report-excel-page01-1280x800.png) | 예제 4 · report-excel 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [09](walkway-design-report-pdf-page01-1280x800.png) | 예제 4 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [10](stairs-design-report-excel-page01-1280x800.png) | 예제 5 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [11](stairs-design-report-excel-page02-1280x800.png) | 예제 5 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [12](stairs-design-report-pdf-page01-1280x800.png) | 예제 5 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [13](waiting-design-report-excel-page01-1280x800.png) | 예제 6 · report-excel 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [14](waiting-design-report-pdf-page01-1280x800.png) | 예제 6 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
