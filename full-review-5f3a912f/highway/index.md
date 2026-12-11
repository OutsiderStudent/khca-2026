# 고속도로 기본구간

## Claude 검토 체크포인트

- 도구와 창 제목을 확인합니다.
- 도구 모음과 넘침 메뉴의 명령을 확인합니다.
- 입력 항목의 라벨과 단위를 확인합니다.
- 결과 요약과 상세 표를 확인합니다.
- 좁은 화면의 높이와 스크롤 배치를 확인합니다.

## 통합 작업 창 · Windows CI

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [01](10-HighwayWindow-1280-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1280×800 |
| [02](11-HighwayWindow-1280-dropdown.png) | 입력 목록을 펼쳐 항목과 테마가 읽기 쉬운지 확인합니다. · 1280×800 |
| [03](12-HighwayWindow-1280-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1280×800 |
| [04](49-HighwayWindow-1024-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1024×720 |
| [05](50-HighwayWindow-1024-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1024×720 |
| [06](sidebar-HighwayWindow.png) | 분석 후 오른쪽 결과 패널을 따로 캡처해 제목과 수치, 내보내기 명령을 확인합니다. · 340×620 |

## 분석 방식별 화면 · Windows CI

Windows Server 2025, 96 DPI. 내장 편람 예제 및 합성 입력입니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48829263591)

### 새 분석 · 모드 공통

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 분석 조건 · 상단 |
| [02](modes/common-02-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 분석 조건 · 세로 스크롤 230px |
| [03](modes/common-03-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 노선·위치 · 상단 |
| [01](modes/common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 분석 조건 · 상단 |
| [02](modes/common-02-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 분석 조건 · 세로 스크롤 310px |
| [03](modes/common-03-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 노선·위치 · 상단 |

### 예제 1 · 일반 평지

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/operation-flat-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/operation-flat-02-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [03](modes/operation-flat-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/operation-flat-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/operation-flat-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/operation-flat-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 230px |
| [07](modes/operation-flat-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/operation-flat-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/operation-flat-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/operation-flat-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/operation-flat-11-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/operation-flat-12-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/operation-flat-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 기본 용량 |
| [14](modes/operation-flat-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [15](modes/operation-flat-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [16](modes/operation-flat-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [17](modes/operation-flat-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 밀도 및 등급 · 같은 화면 |
| [18](modes/operation-flat-18-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [19](modes/operation-flat-19-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [20](modes/operation-flat-20-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [21](modes/operation-flat-21-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/operation-flat-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/operation-flat-02-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [03](modes/operation-flat-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/operation-flat-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/operation-flat-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/operation-flat-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 310px |
| [07](modes/operation-flat-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/operation-flat-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/operation-flat-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/operation-flat-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/operation-flat-11-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/operation-flat-12-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/operation-flat-13-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 19px |
| [14](modes/operation-flat-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 기본 용량 |
| [15](modes/operation-flat-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [16](modes/operation-flat-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [17](modes/operation-flat-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [18](modes/operation-flat-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 밀도 및 등급 · 같은 화면 |
| [19](modes/operation-flat-19-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [20](modes/operation-flat-20-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [21](modes/operation-flat-21-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [22](modes/operation-flat-22-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 2 · 일반 경사지

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/operation-grade-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/operation-grade-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/operation-grade-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/operation-grade-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/operation-grade-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/operation-grade-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 230px |
| [07](modes/operation-grade-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/operation-grade-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/operation-grade-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/operation-grade-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/operation-grade-11-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/operation-grade-12-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/operation-grade-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 기본 용량 |
| [14](modes/operation-grade-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [15](modes/operation-grade-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [16](modes/operation-grade-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [17](modes/operation-grade-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 밀도 및 등급 · 같은 화면 |
| [18](modes/operation-grade-18-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [19](modes/operation-grade-19-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [20](modes/operation-grade-20-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [21](modes/operation-grade-21-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/operation-grade-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/operation-grade-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/operation-grade-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/operation-grade-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/operation-grade-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/operation-grade-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 310px |
| [07](modes/operation-grade-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/operation-grade-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/operation-grade-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/operation-grade-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/operation-grade-11-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/operation-grade-12-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/operation-grade-13-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 49px |
| [14](modes/operation-grade-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 기본 용량 |
| [15](modes/operation-grade-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [16](modes/operation-grade-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [17](modes/operation-grade-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [18](modes/operation-grade-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 밀도 및 등급 · 같은 화면 |
| [19](modes/operation-grade-19-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [20](modes/operation-grade-20-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [21](modes/operation-grade-21-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [22](modes/operation-grade-22-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 3 · 확장 시기

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/planning-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/planning-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/planning-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/planning-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/planning-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/planning-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 415px |
| [07](modes/planning-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/planning-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/planning-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/planning-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/planning-11-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/planning-12-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/planning-13-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 112px |
| [14](modes/planning-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 기본 용량 |
| [15](modes/planning-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [16](modes/planning-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [17](modes/planning-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [18](modes/planning-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 밀도 및 등급 · 같은 화면 |
| [19](modes/planning-19-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [20](modes/planning-20-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [21](modes/planning-21-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [22](modes/planning-22-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/planning-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/planning-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/planning-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/planning-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/planning-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/planning-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 347px |
| [07](modes/planning-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 495px |
| [08](modes/planning-08-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [09](modes/planning-08-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [10](modes/planning-10-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [11](modes/planning-08-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [12](modes/planning-12-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [13](modes/planning-13-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [14](modes/planning-14-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 191px |
| [15](modes/planning-15-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 192px |
| [16](modes/planning-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 기본 용량 |
| [17](modes/planning-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [18](modes/planning-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [19](modes/planning-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [20](modes/planning-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 밀도 및 등급 · 같은 화면 |
| [21](modes/planning-21-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [22](modes/planning-22-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [23](modes/planning-23-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [24](modes/planning-24-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 4 · 설계 차로 수

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/lane-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/lane-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/lane-design-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/lane-design-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/lane-design-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/lane-design-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 166px |
| [07](modes/lane-design-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/lane-design-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/lane-design-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/lane-design-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/lane-design-11-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/lane-design-12-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/lane-design-13-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 134px |
| [14](modes/lane-design-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 기본 용량 |
| [15](modes/lane-design-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [16](modes/lane-design-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [17](modes/lane-design-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [18](modes/lane-design-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 필요 편도 차로 · 같은 화면 |
| [19](modes/lane-design-14-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 6 밀도 및 등급 · 같은 화면 |
| [20](modes/lane-design-20-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [21](modes/lane-design-21-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [22](modes/lane-design-22-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [23](modes/lane-design-23-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/lane-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/lane-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/lane-design-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/lane-design-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/lane-design-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/lane-design-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 244px |
| [07](modes/lane-design-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/lane-design-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/lane-design-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/lane-design-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/lane-design-11-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/lane-design-12-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/lane-design-13-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 191px |
| [14](modes/lane-design-14-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 214px |
| [15](modes/lane-design-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 기본 용량 |
| [16](modes/lane-design-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [17](modes/lane-design-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [18](modes/lane-design-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [19](modes/lane-design-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 필요 편도 차로 · 같은 화면 |
| [20](modes/lane-design-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 6 밀도 및 등급 · 같은 화면 |
| [21](modes/lane-design-21-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [22](modes/lane-design-22-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [23](modes/lane-design-23-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [24](modes/lane-design-24-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 5 · 터널

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/tunnel-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/tunnel-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/tunnel-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/tunnel-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/tunnel-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/tunnel-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 230px |
| [07](modes/tunnel-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/tunnel-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/tunnel-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/tunnel-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/tunnel-11-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/tunnel-12-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/tunnel-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 기본 용량 |
| [14](modes/tunnel-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [15](modes/tunnel-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [16](modes/tunnel-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [17](modes/tunnel-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 밀도 및 등급 · 같은 화면 |
| [18](modes/tunnel-18-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [19](modes/tunnel-19-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [20](modes/tunnel-20-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [21](modes/tunnel-21-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/tunnel-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/tunnel-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/tunnel-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/tunnel-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/tunnel-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/tunnel-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 310px |
| [07](modes/tunnel-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/tunnel-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/tunnel-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/tunnel-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/tunnel-11-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/tunnel-12-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/tunnel-13-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 49px |
| [14](modes/tunnel-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 기본 용량 |
| [15](modes/tunnel-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [16](modes/tunnel-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [17](modes/tunnel-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [18](modes/tunnel-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 밀도 및 등급 · 같은 화면 |
| [19](modes/tunnel-19-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [20](modes/tunnel-20-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [21](modes/tunnel-21-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [22](modes/tunnel-22-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 6 · 공사

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/work-zone-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/work-zone-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/work-zone-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/work-zone-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/work-zone-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/work-zone-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 230px |
| [07](modes/work-zone-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/work-zone-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/work-zone-09-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/work-zone-07-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/work-zone-11-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/work-zone-12-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/work-zone-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 기본 용량 |
| [14](modes/work-zone-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [15](modes/work-zone-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [16](modes/work-zone-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [17](modes/work-zone-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 밀도 및 등급 · 같은 화면 |
| [18](modes/work-zone-18-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [19](modes/work-zone-19-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [20](modes/work-zone-20-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [21](modes/work-zone-21-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/work-zone-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [02](modes/work-zone-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/work-zone-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [04](modes/work-zone-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [05](modes/work-zone-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [06](modes/work-zone-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 310px |
| [07](modes/work-zone-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [08](modes/work-zone-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [09](modes/work-zone-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [10](modes/work-zone-07-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 · 같은 화면 |
| [11](modes/work-zone-11-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [12](modes/work-zone-12-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](modes/work-zone-13-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 79px |
| [14](modes/work-zone-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 기본 용량 |
| [15](modes/work-zone-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 교통류 보정 · 같은 화면 |
| [16](modes/work-zone-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 보정 용량 · 같은 화면 |
| [17](modes/work-zone-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 교통량 대 용량비 · 같은 화면 |
| [18](modes/work-zone-14-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 밀도 및 등급 · 같은 화면 |
| [19](modes/work-zone-19-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [20](modes/work-zone-20-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [21](modes/work-zone-21-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [22](modes/work-zone-22-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

[분석지 전체 쪽과 인쇄 미리보기 44장](reports/index.md)
