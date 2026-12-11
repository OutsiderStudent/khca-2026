# 2차로도로

## Claude 검토 체크포인트

- 도구와 창 제목을 확인합니다.
- 도구 모음과 넘침 메뉴의 명령을 확인합니다.
- 입력 항목의 라벨과 단위를 확인합니다.
- 결과 요약과 상세 표를 확인합니다.
- 좁은 화면의 높이와 스크롤 배치를 확인합니다.

## 통합 작업 창 · Windows CI

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [01](25-TwoLaneWindow-1280-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1280×800 |
| [02](26-TwoLaneWindow-1280-dropdown.png) | 입력 목록을 펼쳐 항목과 테마가 읽기 쉬운지 확인합니다. · 1280×800 |
| [03](27-TwoLaneWindow-1280-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1280×800 |
| [04](59-TwoLaneWindow-1024-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1024×720 |
| [05](60-TwoLaneWindow-1024-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1024×720 |
| [06](sidebar-TwoLaneWindow.png) | 분석 후 오른쪽 결과 패널을 따로 캡처해 제목과 수치, 내보내기 명령을 확인합니다. · 340×620 |

## 분석 방식별 화면 · Windows CI

Windows Server 2025, 96 DPI. 내장 편람 예제 및 합성 입력입니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48829263591)

### 새 분석 · 모드 공통

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 · 상단 |
| [02](modes/common-02-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 446px |
| [03](modes/common-03-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 524px |
| [01](modes/common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 · 상단 |
| [02](modes/common-02-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 334px |
| [03](modes/common-03-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 623px |

### 예제 1 · 평지 서비스 교통량

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/flat-service-flow-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/flat-service-flow-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/flat-service-flow-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/flat-service-flow-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/flat-service-flow-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/flat-service-flow-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [07](modes/flat-service-flow-07-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/flat-service-flow-08-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [09](modes/flat-service-flow-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [10](modes/flat-service-flow-10-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 446px |
| [11](modes/flat-service-flow-11-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 524px |
| [12](modes/flat-service-flow-12-result-special-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/flat-service-flow-13-result-special-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 100px |
| [14](modes/flat-service-flow-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 서비스 교통량 |
| [15](modes/flat-service-flow-15-error-field-wide.png) | 1280×800 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [16](modes/flat-service-flow-16-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [17](modes/flat-service-flow-17-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [18](modes/flat-service-flow-18-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/flat-service-flow-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/flat-service-flow-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/flat-service-flow-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/flat-service-flow-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [05](modes/flat-service-flow-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/flat-service-flow-06-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](modes/flat-service-flow-07-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/flat-service-flow-08-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [09](modes/flat-service-flow-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [10](modes/flat-service-flow-10-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [11](modes/flat-service-flow-11-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 623px |
| [12](modes/flat-service-flow-12-result-special-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/flat-service-flow-13-result-special-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 212px |
| [14](modes/flat-service-flow-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 서비스 교통량 |
| [15](modes/flat-service-flow-15-error-field-narrow.png) | 1024×720 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [16](modes/flat-service-flow-16-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [17](modes/flat-service-flow-17-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [18](modes/flat-service-flow-18-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 2 · 평지 서비스수준

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/flat-service-level-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/flat-service-level-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/flat-service-level-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/flat-service-level-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/flat-service-level-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/flat-service-level-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [07](modes/flat-service-level-07-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/flat-service-level-08-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [09](modes/flat-service-level-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [10](modes/flat-service-level-10-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [11](modes/flat-service-level-11-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 556px |
| [12](modes/flat-service-level-12-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/flat-service-level-13-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 220px |
| [14](modes/flat-service-level-14-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 254px |
| [15](modes/flat-service-level-15-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 서비스 교통량 |
| [16](modes/flat-service-level-15-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 첨두 환산 교통류율 · 같은 화면 |
| [17](modes/flat-service-level-17-error-field-wide.png) | 1280×800 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [18](modes/flat-service-level-18-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [19](modes/flat-service-level-19-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [20](modes/flat-service-level-20-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/flat-service-level-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/flat-service-level-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/flat-service-level-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/flat-service-level-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/flat-service-level-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/flat-service-level-06-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](modes/flat-service-level-07-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/flat-service-level-08-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [09](modes/flat-service-level-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [10](modes/flat-service-level-10-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [11](modes/flat-service-level-11-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 623px |
| [12](modes/flat-service-level-12-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/flat-service-level-13-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 143px |
| [14](modes/flat-service-level-14-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 286px |
| [15](modes/flat-service-level-15-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 334px |
| [16](modes/flat-service-level-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 서비스 교통량 |
| [17](modes/flat-service-level-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 첨두 환산 교통류율 · 같은 화면 |
| [18](modes/flat-service-level-18-error-field-narrow.png) | 1024×720 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [19](modes/flat-service-level-19-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [20](modes/flat-service-level-20-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [21](modes/flat-service-level-21-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 3 · 경사지 서비스 교통량

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/grade-service-flow-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/grade-service-flow-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/grade-service-flow-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/grade-service-flow-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/grade-service-flow-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/grade-service-flow-06-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](modes/grade-service-flow-07-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/grade-service-flow-08-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [09](modes/grade-service-flow-09-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 692px |
| [10](modes/grade-service-flow-10-result-special-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [11](modes/grade-service-flow-11-result-special-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 132px |
| [12](modes/grade-service-flow-12-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 서비스 교통량 |
| [13](modes/grade-service-flow-13-error-field-wide.png) | 1280×800 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [14](modes/grade-service-flow-14-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [15](modes/grade-service-flow-15-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [16](modes/grade-service-flow-16-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/grade-service-flow-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/grade-service-flow-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/grade-service-flow-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/grade-service-flow-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/grade-service-flow-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/grade-service-flow-06-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](modes/grade-service-flow-07-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/grade-service-flow-08-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [09](modes/grade-service-flow-09-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [10](modes/grade-service-flow-10-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 759px |
| [11](modes/grade-service-flow-11-result-special-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [12](modes/grade-service-flow-12-result-special-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 212px |
| [13](modes/grade-service-flow-13-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 서비스 교통량 |
| [14](modes/grade-service-flow-14-error-field-narrow.png) | 1024×720 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [15](modes/grade-service-flow-15-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [16](modes/grade-service-flow-16-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [17](modes/grade-service-flow-17-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 4 · 경사지 서비스수준

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/grade-service-level-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/grade-service-level-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/grade-service-level-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/grade-service-level-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/grade-service-level-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/grade-service-level-06-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](modes/grade-service-level-07-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/grade-service-level-08-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [09](modes/grade-service-level-09-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 692px |
| [10](modes/grade-service-level-10-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [11](modes/grade-service-level-11-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 220px |
| [12](modes/grade-service-level-12-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 229px |
| [13](modes/grade-service-level-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 서비스 교통량 |
| [14](modes/grade-service-level-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 첨두 환산 교통류율 · 같은 화면 |
| [15](modes/grade-service-level-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 추정 평균 오르막속도 · 같은 화면 |
| [16](modes/grade-service-level-16-error-field-wide.png) | 1280×800 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [17](modes/grade-service-level-17-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [18](modes/grade-service-level-18-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [19](modes/grade-service-level-19-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/grade-service-level-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/grade-service-level-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/grade-service-level-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/grade-service-level-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/grade-service-level-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/grade-service-level-06-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](modes/grade-service-level-07-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/grade-service-level-08-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [09](modes/grade-service-level-09-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [10](modes/grade-service-level-10-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 759px |
| [11](modes/grade-service-level-11-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [12](modes/grade-service-level-12-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 143px |
| [13](modes/grade-service-level-13-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 286px |
| [14](modes/grade-service-level-14-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 309px |
| [15](modes/grade-service-level-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 서비스 교통량 |
| [16](modes/grade-service-level-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 첨두 환산 교통류율 · 같은 화면 |
| [17](modes/grade-service-level-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 추정 평균 오르막속도 · 같은 화면 |
| [18](modes/grade-service-level-18-error-field-narrow.png) | 1024×720 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [19](modes/grade-service-level-19-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [20](modes/grade-service-level-20-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [21](modes/grade-service-level-21-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 5 · 오르막차로 설치

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/climbing-lane-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/climbing-lane-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/climbing-lane-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/climbing-lane-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/climbing-lane-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/climbing-lane-06-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](modes/climbing-lane-07-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/climbing-lane-08-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [09](modes/climbing-lane-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [10](modes/climbing-lane-10-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [11](modes/climbing-lane-11-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 692px |
| [12](modes/climbing-lane-12-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/climbing-lane-13-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 220px |
| [14](modes/climbing-lane-14-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 279px |
| [15](modes/climbing-lane-15-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 서비스 교통량 |
| [16](modes/climbing-lane-15-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 첨두 환산 교통류율 · 같은 화면 |
| [17](modes/climbing-lane-15-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 추정 평균 오르막속도 · 같은 화면 |
| [18](modes/climbing-lane-15-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 표준트럭 속도 감소 · 같은 화면 |
| [19](modes/climbing-lane-15-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 설치 길이 · 같은 화면 |
| [20](modes/climbing-lane-20-error-field-wide.png) | 1280×800 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [21](modes/climbing-lane-21-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [22](modes/climbing-lane-22-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [23](modes/climbing-lane-23-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/climbing-lane-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/climbing-lane-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/climbing-lane-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/climbing-lane-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/climbing-lane-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/climbing-lane-06-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](modes/climbing-lane-07-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/climbing-lane-08-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [09](modes/climbing-lane-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [10](modes/climbing-lane-10-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [11](modes/climbing-lane-11-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [12](modes/climbing-lane-12-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 759px |
| [13](modes/climbing-lane-13-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [14](modes/climbing-lane-14-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 143px |
| [15](modes/climbing-lane-15-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 286px |
| [16](modes/climbing-lane-16-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 359px |
| [17](modes/climbing-lane-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 서비스 교통량 |
| [18](modes/climbing-lane-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 첨두 환산 교통류율 · 같은 화면 |
| [19](modes/climbing-lane-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 추정 평균 오르막속도 · 같은 화면 |
| [20](modes/climbing-lane-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 표준트럭 속도 감소 · 같은 화면 |
| [21](modes/climbing-lane-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 설치 길이 · 같은 화면 |
| [22](modes/climbing-lane-22-error-field-narrow.png) | 1024×720 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [23](modes/climbing-lane-23-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [24](modes/climbing-lane-24-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [25](modes/climbing-lane-25-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 6 · 계획 차로 수

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/lane-planning-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/lane-planning-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/lane-planning-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/lane-planning-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/lane-planning-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/lane-planning-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [07](modes/lane-planning-07-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/lane-planning-08-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [09](modes/lane-planning-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [10](modes/lane-planning-10-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [11](modes/lane-planning-11-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 711px |
| [12](modes/lane-planning-12-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/lane-planning-13-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 157px |
| [14](modes/lane-planning-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 서비스 교통량 |
| [15](modes/lane-planning-15-error-field-wide.png) | 1280×800 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [16](modes/lane-planning-16-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [17](modes/lane-planning-17-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [18](modes/lane-planning-18-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/lane-planning-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/lane-planning-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/lane-planning-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/lane-planning-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/lane-planning-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/lane-planning-06-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](modes/lane-planning-07-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/lane-planning-08-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [09](modes/lane-planning-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [10](modes/lane-planning-10-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [11](modes/lane-planning-11-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [12](modes/lane-planning-12-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 776px |
| [13](modes/lane-planning-13-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [14](modes/lane-planning-14-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 212px |
| [15](modes/lane-planning-15-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 237px |
| [16](modes/lane-planning-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 서비스 교통량 |
| [17](modes/lane-planning-17-error-field-narrow.png) | 1024×720 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [18](modes/lane-planning-18-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [19](modes/lane-planning-19-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [20](modes/lane-planning-20-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 7 · 도로 확장 시기

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/expansion-planning-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/expansion-planning-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/expansion-planning-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/expansion-planning-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/expansion-planning-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/expansion-planning-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [07](modes/expansion-planning-07-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/expansion-planning-08-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [09](modes/expansion-planning-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [10](modes/expansion-planning-10-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [11](modes/expansion-planning-11-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 711px |
| [12](modes/expansion-planning-12-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/expansion-planning-13-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 182px |
| [14](modes/expansion-planning-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 서비스 교통량 |
| [15](modes/expansion-planning-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 확장 시기 · 같은 화면 |
| [16](modes/expansion-planning-16-error-field-wide.png) | 1280×800 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [17](modes/expansion-planning-17-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [18](modes/expansion-planning-18-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [19](modes/expansion-planning-19-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/expansion-planning-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/expansion-planning-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/expansion-planning-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/expansion-planning-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/expansion-planning-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/expansion-planning-06-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](modes/expansion-planning-07-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](modes/expansion-planning-08-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [09](modes/expansion-planning-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [10](modes/expansion-planning-10-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [11](modes/expansion-planning-11-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [12](modes/expansion-planning-12-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 776px |
| [13](modes/expansion-planning-13-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [14](modes/expansion-planning-14-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 212px |
| [15](modes/expansion-planning-15-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 262px |
| [16](modes/expansion-planning-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 서비스 교통량 |
| [17](modes/expansion-planning-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 확장 시기 · 같은 화면 |
| [18](modes/expansion-planning-18-error-field-narrow.png) | 1024×720 | 오류 조건 · 중차량 비율 합계 100% 초과 |
| [19](modes/expansion-planning-19-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [20](modes/expansion-planning-20-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [21](modes/expansion-planning-21-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

[분석지 전체 쪽과 인쇄 미리보기 56장](reports/index.md)
