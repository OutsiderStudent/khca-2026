# 도시부 간선도로

## Claude 검토 체크포인트

- 도구와 창 제목을 확인합니다.
- 도구 모음과 넘침 메뉴의 명령을 확인합니다.
- 입력 항목의 라벨과 단위를 확인합니다.
- 결과 요약과 상세 표를 확인합니다.
- 좁은 화면의 높이와 스크롤 배치를 확인합니다.

## 통합 작업 창 · Windows CI

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [01](28-ArterialWindow-1280-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1280×800 |
| [02](29-ArterialWindow-1280-dropdown.png) | 입력 목록을 펼쳐 항목과 테마가 읽기 쉬운지 확인합니다. · 1280×800 |
| [03](30-ArterialWindow-1280-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1280×800 |
| [04](61-ArterialWindow-1024-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1024×720 |
| [05](62-ArterialWindow-1024-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1024×720 |
| [06](sidebar-ArterialWindow.png) | 분석 후 오른쪽 결과 패널을 따로 캡처해 제목과 수치, 내보내기 명령을 확인합니다. · 340×620 |

## 분석 방식별 화면 · Windows CI

Windows Server 2025, 96 DPI. 내장 편람 예제 및 합성 입력입니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48829263591)

### 새 분석 · 모드 공통

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 소구간·신호 · 상단 |
| [02](modes/common-02-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 통행 조사자료 · 상단 |
| [01](modes/common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 소구간·신호 · 상단 |
| [02](modes/common-02-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 통행 조사자료 · 상단 |

### 예제 1 · 구간통행시간 조사자료

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/travel-time-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [02](modes/travel-time-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 · 같은 화면 |
| [03](modes/travel-time-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [04](modes/travel-time-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [05](modes/travel-time-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [06](modes/travel-time-06-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 통행 조사자료 · 상단 |
| [07](modes/travel-time-07-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/travel-time-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 평균 통행시간 |
| [09](modes/travel-time-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 평균 통행속도 · 같은 화면 |
| [10](modes/travel-time-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [11](modes/travel-time-11-error-field-wide.png) | 1280×800 | 오류 조건 · 첫 소구간 길이 누락 |
| [12](modes/travel-time-12-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 첫 소구간 길이 누락 |
| [13](modes/travel-time-13-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [14](modes/travel-time-14-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/travel-time-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [02](modes/travel-time-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 · 같은 화면 |
| [03](modes/travel-time-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [04](modes/travel-time-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [05](modes/travel-time-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [06](modes/travel-time-06-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 시점 표 3행부터 |
| [07](modes/travel-time-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 통행 조사자료 · 상단 |
| [08](modes/travel-time-08-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/travel-time-09-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 소구간 표 4행부터 |
| [10](modes/travel-time-10-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 서비스수준 표 4행부터 |
| [11](modes/travel-time-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 평균 통행시간 |
| [12](modes/travel-time-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 평균 통행속도 · 같은 화면 |
| [13](modes/travel-time-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [14](modes/travel-time-14-error-field-narrow.png) | 1024×720 | 오류 조건 · 첫 소구간 길이 누락 |
| [15](modes/travel-time-15-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 첫 소구간 길이 누락 |
| [16](modes/travel-time-16-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [17](modes/travel-time-17-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 2 · 교통신호 지체산정 결과

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/approach-delay-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [02](modes/approach-delay-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 · 같은 화면 |
| [03](modes/approach-delay-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [04](modes/approach-delay-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [05](modes/approach-delay-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [06](modes/approach-delay-06-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [07](modes/approach-delay-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 평균 통행시간 |
| [08](modes/approach-delay-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 평균 통행속도 · 같은 화면 |
| [09](modes/approach-delay-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [10](modes/approach-delay-10-error-field-wide.png) | 1280×800 | 오류 조건 · 첫 소구간 길이 누락 |
| [11](modes/approach-delay-11-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 첫 소구간 길이 누락 |
| [12](modes/approach-delay-12-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [13](modes/approach-delay-13-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/approach-delay-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [02](modes/approach-delay-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 · 같은 화면 |
| [03](modes/approach-delay-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [04](modes/approach-delay-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 · 같은 화면 |
| [05](modes/approach-delay-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [06](modes/approach-delay-06-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 시점 표 3행부터 |
| [07](modes/approach-delay-07-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/approach-delay-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 평균 통행시간 |
| [09](modes/approach-delay-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 평균 통행속도 · 같은 화면 |
| [10](modes/approach-delay-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [11](modes/approach-delay-11-error-field-narrow.png) | 1024×720 | 오류 조건 · 첫 소구간 길이 누락 |
| [12](modes/approach-delay-12-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 첫 소구간 길이 누락 |
| [13](modes/approach-delay-13-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [14](modes/approach-delay-14-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 3 · 신호교차로 입체화 후

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/grade-separation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [02](modes/grade-separation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 · 같은 화면 |
| [03](modes/grade-separation-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [04](modes/grade-separation-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [05](modes/grade-separation-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [06](modes/grade-separation-06-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [07](modes/grade-separation-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 평균 통행시간 |
| [08](modes/grade-separation-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 평균 통행속도 · 같은 화면 |
| [09](modes/grade-separation-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [10](modes/grade-separation-10-error-field-wide.png) | 1280×800 | 오류 조건 · 첫 소구간 길이 누락 |
| [11](modes/grade-separation-11-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 첫 소구간 길이 누락 |
| [12](modes/grade-separation-12-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [13](modes/grade-separation-13-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/grade-separation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [02](modes/grade-separation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 · 같은 화면 |
| [03](modes/grade-separation-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [04](modes/grade-separation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 · 같은 화면 |
| [05](modes/grade-separation-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [06](modes/grade-separation-06-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 시점 표 3행부터 |
| [07](modes/grade-separation-07-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/grade-separation-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 평균 통행시간 |
| [09](modes/grade-separation-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 평균 통행속도 · 같은 화면 |
| [10](modes/grade-separation-08-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [11](modes/grade-separation-11-error-field-narrow.png) | 1024×720 | 오류 조건 · 첫 소구간 길이 누락 |
| [12](modes/grade-separation-12-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 첫 소구간 길이 누락 |
| [13](modes/grade-separation-13-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [14](modes/grade-separation-14-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/variable-threshold-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [02](modes/variable-threshold-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 · 같은 화면 |
| [03](modes/variable-threshold-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [04](modes/variable-threshold-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [05](modes/variable-threshold-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [06](modes/variable-threshold-06-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 통행 조사자료 · 상단 |
| [07](modes/variable-threshold-07-result-special-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/variable-threshold-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 평균 통행시간 |
| [09](modes/variable-threshold-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 평균 통행속도 · 같은 화면 |
| [10](modes/variable-threshold-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [11](modes/variable-threshold-11-error-field-wide.png) | 1280×800 | 오류 조건 · 첫 소구간 길이 누락 |
| [12](modes/variable-threshold-12-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 첫 소구간 길이 누락 |
| [13](modes/variable-threshold-13-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [14](modes/variable-threshold-14-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/variable-threshold-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [02](modes/variable-threshold-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 · 같은 화면 |
| [03](modes/variable-threshold-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [04](modes/variable-threshold-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [05](modes/variable-threshold-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [06](modes/variable-threshold-06-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 소구간·신호 · 시점 표 3행부터 |
| [07](modes/variable-threshold-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 통행 조사자료 · 상단 |
| [08](modes/variable-threshold-08-result-special-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/variable-threshold-09-result-special-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 소구간 표 4행부터 |
| [10](modes/variable-threshold-10-result-special-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 서비스수준 표 4행부터 |
| [11](modes/variable-threshold-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 평균 통행시간 |
| [12](modes/variable-threshold-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 평균 통행속도 · 같은 화면 |
| [13](modes/variable-threshold-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 서비스수준 · 같은 화면 |
| [14](modes/travel-time-14-error-field-narrow.png) | 1024×720 | 오류 조건 · 첫 소구간 길이 누락 · 같은 화면 |
| [15](modes/travel-time-15-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 첫 소구간 길이 누락 · 같은 화면 |
| [16](modes/travel-time-16-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. · 같은 화면 |
| [17](modes/variable-threshold-17-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

[분석지 전체 쪽과 인쇄 미리보기 30장](reports/index.md)
