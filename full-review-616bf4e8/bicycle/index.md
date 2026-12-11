# 자전거도로

## Claude 검토 체크포인트

- 도구와 창 제목을 확인합니다.
- 도구 모음과 넘침 메뉴의 명령을 확인합니다.
- 입력 항목의 라벨과 단위를 확인합니다.
- 결과 요약과 상세 표를 확인합니다.
- 좁은 화면의 높이와 스크롤 배치를 확인합니다.

## 통합 작업 창 · Windows CI

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [01](39-BicycleWindow-1280-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1280×800 |
| [02](40-BicycleWindow-1280-dropdown.png) | 입력 목록을 펼쳐 항목과 테마가 읽기 쉬운지 확인합니다. · 1280×800 |
| [03](41-BicycleWindow-1280-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1280×800 |
| [04](69-BicycleWindow-1024-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1024×720 |
| [05](70-BicycleWindow-1024-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1024×720 |
| [06](sidebar-BicycleWindow.png) | 분석 후 오른쪽 결과 패널을 따로 캡처해 제목과 수치, 내보내기 명령을 확인합니다. · 340×620 |

## 분석 방식별 화면 · Windows CI

Windows Server 2025, 96 DPI. 내장 편람 예제 및 합성 입력입니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48819503374)

### 새 분석 · 모드 공통

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 기본 조건 · 상단 |
| [02](modes/common-02-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 방향별 교통량 · 상단 |
| [01](modes/common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 기본 조건 · 상단 |
| [02](modes/common-02-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 방향별 교통량 · 상단 |

### 예제 1

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/basic-1-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/basic-1-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/basic-1-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/basic-1-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [05](modes/basic-1-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [06](modes/basic-1-06-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [07](modes/basic-1-07-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/basic-1-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 실질 유효폭 |
| [09](modes/basic-1-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 통행속도비 · 같은 화면 |
| [10](modes/basic-1-10-error-field-wide.png) | 1280×800 | 오류 조건 · 도로 폭 −1 |
| [11](modes/basic-1-11-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 도로 폭 −1 |
| [12](modes/basic-1-12-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [13](modes/basic-1-13-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/basic-1-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/basic-1-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/basic-1-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/basic-1-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [05](modes/basic-1-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [06](modes/basic-1-06-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [07](modes/basic-1-07-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/basic-1-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 실질 유효폭 |
| [09](modes/basic-1-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 통행속도비 · 같은 화면 |
| [10](modes/basic-1-10-error-field-narrow.png) | 1024×720 | 오류 조건 · 도로 폭 −1 |
| [11](modes/basic-1-11-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 도로 폭 −1 |
| [12](modes/basic-1-12-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [13](modes/basic-1-13-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 2

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/basic-2-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/basic-2-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/basic-2-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/basic-2-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [05](modes/basic-2-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [06](modes/basic-2-06-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [07](modes/basic-2-07-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/basic-2-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 실질 유효폭 |
| [09](modes/basic-2-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 통행속도비 · 같은 화면 |
| [10](modes/basic-2-10-error-field-wide.png) | 1280×800 | 오류 조건 · 도로 폭 −1 |
| [11](modes/basic-2-11-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 도로 폭 −1 |
| [12](modes/basic-2-12-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [13](modes/basic-2-13-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/basic-2-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/basic-2-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/basic-2-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/basic-2-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [05](modes/basic-2-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [06](modes/basic-2-06-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [07](modes/basic-2-07-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/basic-2-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 실질 유효폭 |
| [09](modes/basic-2-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 통행속도비 · 같은 화면 |
| [10](modes/basic-2-10-error-field-narrow.png) | 1024×720 | 오류 조건 · 도로 폭 −1 |
| [11](modes/basic-2-11-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 도로 폭 −1 |
| [12](modes/basic-2-12-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [13](modes/basic-2-13-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 3

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/basic-3-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/basic-3-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/basic-3-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/basic-3-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [05](modes/basic-3-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [06](modes/basic-3-06-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [07](modes/basic-3-07-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/basic-3-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 실질 유효폭 |
| [09](modes/basic-3-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 통행속도비 · 같은 화면 |
| [10](modes/basic-3-10-error-field-wide.png) | 1280×800 | 오류 조건 · 도로 폭 −1 |
| [11](modes/basic-3-11-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 도로 폭 −1 |
| [12](modes/basic-3-12-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [13](modes/basic-3-13-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/basic-3-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/basic-3-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/basic-3-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/basic-3-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [05](modes/basic-3-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [06](modes/basic-3-06-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [07](modes/basic-3-07-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/basic-3-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 실질 유효폭 |
| [09](modes/basic-3-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 통행속도비 · 같은 화면 |
| [10](modes/basic-3-10-error-field-narrow.png) | 1024×720 | 오류 조건 · 도로 폭 −1 |
| [11](modes/basic-3-11-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 도로 폭 −1 |
| [12](modes/basic-3-12-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [13](modes/basic-3-13-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 4

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/signal-4-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/signal-4-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/signal-4-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/signal-4-04-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 45px |
| [05](modes/signal-4-05-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 교차로 신호조건 · 상단 |
| [06](modes/signal-4-06-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [07](modes/signal-4-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 교차로 1 용량 |
| [08](modes/signal-4-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 교차로 1 제어지체 · 같은 화면 |
| [09](modes/signal-4-09-error-field-wide.png) | 1280×800 | 오류 조건 · 도로 폭 −1 |
| [10](modes/signal-4-10-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 도로 폭 −1 |
| [11](modes/signal-4-11-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [12](modes/signal-4-12-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/signal-4-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/signal-4-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/signal-4-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/signal-4-04-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 125px |
| [05](modes/signal-4-05-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 교차로 신호조건 · 상단 |
| [06](modes/signal-4-06-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [07](modes/signal-4-07-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 교차로 1 용량 |
| [08](modes/signal-4-07-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 교차로 1 제어지체 · 같은 화면 |
| [09](modes/signal-4-09-error-field-narrow.png) | 1024×720 | 오류 조건 · 도로 폭 −1 |
| [10](modes/signal-4-10-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 도로 폭 −1 |
| [11](modes/signal-4-11-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [12](modes/signal-4-12-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 5

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/signal-5-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/signal-5-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/signal-5-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/signal-5-04-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 45px |
| [05](modes/signal-5-05-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 교차로 신호조건 · 상단 |
| [06](modes/signal-5-06-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [07](modes/signal-5-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 교차로 1 유효녹색 |
| [08](modes/signal-5-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 교차로 1 용량 · 같은 화면 |
| [09](modes/signal-5-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 교차로 1 제어지체 · 같은 화면 |
| [10](modes/signal-5-10-error-field-wide.png) | 1280×800 | 오류 조건 · 도로 폭 −1 |
| [11](modes/signal-5-11-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 도로 폭 −1 |
| [12](modes/signal-5-12-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [13](modes/signal-5-13-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/signal-5-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/signal-5-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/signal-5-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/signal-5-04-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 125px |
| [05](modes/signal-5-05-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 교차로 신호조건 · 상단 |
| [06](modes/signal-5-06-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [07](modes/signal-5-07-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 교차로 1 유효녹색 |
| [08](modes/signal-5-07-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 교차로 1 용량 · 같은 화면 |
| [09](modes/signal-5-07-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 교차로 1 제어지체 · 같은 화면 |
| [10](modes/signal-5-10-error-field-narrow.png) | 1024×720 | 오류 조건 · 도로 폭 −1 |
| [11](modes/signal-5-11-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 도로 폭 −1 |
| [12](modes/signal-5-12-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [13](modes/signal-5-13-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 6

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/urban-6-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/urban-6-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/urban-6-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/urban-6-04-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 45px |
| [05](modes/urban-6-05-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 상단 |
| [06](modes/urban-6-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 세로 스크롤 153px |
| [07](modes/urban-6-07-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/urban-6-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 교차로 1 용량 |
| [09](modes/urban-6-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 교차로 1 제어지체 · 같은 화면 |
| [10](modes/urban-6-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 교차로 2 용량 · 같은 화면 |
| [11](modes/urban-6-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 교차로 2 제어지체 · 같은 화면 |
| [12](modes/urban-6-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 교차로 3 용량 · 같은 화면 |
| [13](modes/urban-6-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 6 교차로 3 제어지체 · 같은 화면 |
| [14](modes/urban-6-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 7 평균 통행속도 · 같은 화면 |
| [15](modes/urban-6-15-error-field-wide.png) | 1280×800 | 오류 조건 · 도로 폭 −1 |
| [16](modes/urban-6-16-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 도로 폭 −1 |
| [17](modes/urban-6-17-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [18](modes/urban-6-18-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/urban-6-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/urban-6-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/urban-6-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/urban-6-04-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 125px |
| [05](modes/urban-6-05-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 상단 |
| [06](modes/urban-6-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 세로 스크롤 217px |
| [07](modes/urban-6-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 세로 스크롤 233px |
| [08](modes/urban-6-08-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/urban-6-09-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 10행부터 |
| [10](modes/urban-6-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 교차로 1 용량 |
| [11](modes/urban-6-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 교차로 1 제어지체 · 같은 화면 |
| [12](modes/urban-6-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 교차로 2 용량 · 같은 화면 |
| [13](modes/urban-6-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 교차로 2 제어지체 · 같은 화면 |
| [14](modes/urban-6-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 교차로 3 용량 · 같은 화면 |
| [15](modes/urban-6-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 6 교차로 3 제어지체 · 같은 화면 |
| [16](modes/urban-6-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 7 평균 통행속도 · 같은 화면 |
| [17](modes/urban-6-17-error-field-narrow.png) | 1024×720 | 오류 조건 · 도로 폭 −1 |
| [18](modes/urban-6-18-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 도로 폭 −1 |
| [19](modes/urban-6-19-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [20](modes/urban-6-20-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

[분석지 전체 쪽과 인쇄 미리보기 66장](reports/index.md)
