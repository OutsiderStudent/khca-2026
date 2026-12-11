# 보행자시설

## Claude 검토 체크포인트

- 도구와 창 제목을 확인합니다.
- 도구 모음과 넘침 메뉴의 명령을 확인합니다.
- 입력 항목의 라벨과 단위를 확인합니다.
- 결과 요약과 상세 표를 확인합니다.
- 좁은 화면의 높이와 스크롤 배치를 확인합니다.

## 통합 작업 창 · Windows CI

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [01](36-PedestrianWindow-1280-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1280×800 |
| [02](37-PedestrianWindow-1280-dropdown.png) | 입력 목록을 펼쳐 항목과 테마가 읽기 쉬운지 확인합니다. · 1280×800 |
| [03](38-PedestrianWindow-1280-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1280×800 |
| [04](67-PedestrianWindow-1024-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1024×720 |
| [05](68-PedestrianWindow-1024-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1024×720 |
| [06](sidebar-PedestrianWindow.png) | 분석 후 오른쪽 결과 패널을 따로 캡처해 제목과 수치, 내보내기 명령을 확인합니다. · 340×620 |

## 분석 방식별 화면 · Windows CI

Windows Server 2025, 96 DPI. 내장 편람 예제 및 합성 입력입니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48819503374)

### 새 분석 · 모드 공통

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 기본 조건 · 상단 |
| [02](modes/common-02-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 기본 조건 · 세로 스크롤 56px |
| [03](modes/common-03-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 보행지장시설 · 상단 |
| [01](modes/common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 기본 조건 · 상단 |
| [02](modes/common-02-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 보행지장시설 · 상단 |

### 예제 1

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/walkway-operation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/walkway-operation-02-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [03](modes/walkway-operation-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/walkway-operation-04-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 56px |
| [05](modes/walkway-operation-05-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 보행지장시설 · 상단 |
| [06](modes/walkway-operation-06-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [07](modes/walkway-operation-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 유효폭 |
| [08](modes/walkway-operation-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 보행교통류율 · 같은 화면 |
| [09](modes/walkway-operation-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [10](modes/walkway-operation-10-error-field-wide.png) | 1280×800 | 오류 조건 · 보행량 −1 |
| [11](modes/walkway-operation-11-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 보행량 −1 |
| [12](modes/walkway-operation-12-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [13](modes/walkway-operation-13-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/walkway-operation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/walkway-operation-02-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [03](modes/walkway-operation-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/walkway-operation-04-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 136px |
| [05](modes/walkway-operation-05-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 보행지장시설 · 상단 |
| [06](modes/walkway-operation-06-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [07](modes/walkway-operation-07-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 유효폭 |
| [08](modes/walkway-operation-07-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 보행교통류율 · 같은 화면 |
| [09](modes/walkway-operation-07-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [10](modes/walkway-operation-10-error-field-narrow.png) | 1024×720 | 오류 조건 · 보행량 −1 |
| [11](modes/walkway-operation-11-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 보행량 −1 |
| [12](modes/walkway-operation-12-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [13](modes/walkway-operation-13-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 2

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/stairs-operation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/stairs-operation-02-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 13px |
| [03](modes/stairs-operation-03-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [04](modes/stairs-operation-04-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 유효폭 |
| [05](modes/stairs-operation-04-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 보행교통류율 · 같은 화면 |
| [06](modes/stairs-operation-04-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [07](modes/stairs-operation-07-error-field-wide.png) | 1280×800 | 오류 조건 · 보행량 −1 |
| [08](modes/stairs-operation-08-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 보행량 −1 |
| [09](modes/stairs-operation-09-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [10](modes/stairs-operation-10-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/stairs-operation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/stairs-operation-02-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 93px |
| [03](modes/stairs-operation-03-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [04](modes/stairs-operation-04-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 유효폭 |
| [05](modes/stairs-operation-04-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 보행교통류율 · 같은 화면 |
| [06](modes/stairs-operation-04-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [07](modes/stairs-operation-07-error-field-narrow.png) | 1024×720 | 오류 조건 · 보행량 −1 |
| [08](modes/stairs-operation-08-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 보행량 −1 |
| [09](modes/stairs-operation-09-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [10](modes/stairs-operation-10-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 3

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/waiting-operation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/waiting-operation-02-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [03](modes/waiting-operation-03-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 점유공간 |
| [04](modes/waiting-operation-03-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 서비스수준 · 같은 화면 |
| [05](modes/waiting-operation-05-error-field-wide.png) | 1280×800 | 오류 조건 · 보행량 −1 |
| [06](modes/waiting-operation-06-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 보행량 −1 |
| [07](modes/waiting-operation-07-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 최대 대기자 수 (인)에 0 이상의 숫자를 입력하세요. |
| [08](modes/waiting-operation-08-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/waiting-operation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/waiting-operation-02-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 51px |
| [03](modes/waiting-operation-03-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [04](modes/waiting-operation-04-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 점유공간 |
| [05](modes/waiting-operation-04-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 서비스수준 · 같은 화면 |
| [06](modes/waiting-operation-06-error-field-narrow.png) | 1024×720 | 오류 조건 · 보행량 −1 |
| [07](modes/waiting-operation-07-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 보행량 −1 |
| [08](modes/waiting-operation-08-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 최대 대기자 수 (인)에 0 이상의 숫자를 입력하세요. |
| [09](modes/waiting-operation-09-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 4

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/walkway-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/walkway-design-02-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 51px |
| [03](modes/walkway-design-03-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 보행지장시설 · 상단 |
| [04](modes/walkway-design-04-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [05](modes/walkway-design-05-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 필요 유효폭 |
| [06](modes/walkway-design-05-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 최소 실제폭 · 같은 화면 |
| [07](modes/walkway-design-05-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 목표 서비스수준 · 같은 화면 |
| [08](modes/walkway-design-08-error-field-wide.png) | 1280×800 | 오류 조건 · 보행량 −1 |
| [09](modes/walkway-design-09-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 보행량 −1 |
| [10](modes/walkway-design-10-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [11](modes/walkway-design-11-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/walkway-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/walkway-design-02-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 보행지장시설 · 상단 |
| [03](modes/walkway-design-03-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [04](modes/walkway-design-04-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 필요 유효폭 |
| [05](modes/walkway-design-04-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 최소 실제폭 · 같은 화면 |
| [06](modes/walkway-design-04-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 목표 서비스수준 · 같은 화면 |
| [07](modes/walkway-design-07-error-field-narrow.png) | 1024×720 | 오류 조건 · 보행량 −1 |
| [08](modes/walkway-design-08-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 보행량 −1 |
| [09](modes/walkway-design-09-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [10](modes/walkway-design-10-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 5

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/stairs-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/stairs-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/stairs-design-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/stairs-design-04-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 13px |
| [05](modes/stairs-design-05-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [06](modes/stairs-design-06-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 필요 유효폭 |
| [07](modes/stairs-design-06-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 최소 실제폭 · 같은 화면 |
| [08](modes/stairs-design-06-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 목표 서비스수준 · 같은 화면 |
| [09](modes/stairs-design-09-error-field-wide.png) | 1280×800 | 오류 조건 · 보행량 −1 |
| [10](modes/stairs-design-10-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 보행량 −1 |
| [11](modes/stairs-design-11-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [12](modes/stairs-design-12-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/stairs-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/stairs-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/stairs-design-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [04](modes/stairs-design-04-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 93px |
| [05](modes/stairs-design-05-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [06](modes/stairs-design-06-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 필요 유효폭 |
| [07](modes/stairs-design-06-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 최소 실제폭 · 같은 화면 |
| [08](modes/stairs-design-06-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 목표 서비스수준 · 같은 화면 |
| [09](modes/stairs-design-09-error-field-narrow.png) | 1024×720 | 오류 조건 · 보행량 −1 |
| [10](modes/stairs-design-10-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 보행량 −1 |
| [11](modes/stairs-design-11-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. |
| [12](modes/stairs-design-12-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 6

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/waiting-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/waiting-design-02-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [03](modes/waiting-design-03-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 필요 면적 |
| [04](modes/waiting-design-03-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 목표 서비스수준 · 같은 화면 |
| [05](modes/waiting-design-05-error-field-wide.png) | 1280×800 | 오류 조건 · 보행량 −1 |
| [06](modes/waiting-design-06-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 보행량 −1 |
| [07](modes/waiting-design-07-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 목표 대기자 수 (인)에 0 이상의 숫자를 입력하세요. |
| [08](modes/waiting-design-08-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/waiting-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [02](modes/waiting-design-02-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [03](modes/waiting-design-03-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 필요 면적 |
| [04](modes/waiting-design-03-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 목표 서비스수준 · 같은 화면 |
| [05](modes/waiting-design-05-error-field-narrow.png) | 1024×720 | 오류 조건 · 보행량 −1 |
| [06](modes/waiting-design-06-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 보행량 −1 |
| [07](modes/waiting-design-07-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 목표 대기자 수 (인)에 0 이상의 숫자를 입력하세요. |
| [08](modes/waiting-design-08-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

[대기공간 점유공간 표시 전후](waiting-space-comparison.png)

[분석지 전체 쪽과 인쇄 미리보기 36장](reports/index.md)
