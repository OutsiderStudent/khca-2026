# 고속도로 종합분석

## Claude 검토 체크포인트

- 도구와 창 제목을 확인합니다.
- 도구 모음과 넘침 메뉴의 명령을 확인합니다.
- 입력 항목의 라벨과 단위를 확인합니다.
- 결과 요약과 상세 표를 확인합니다.
- 좁은 화면의 높이와 스크롤 배치를 확인합니다.

## 통합 작업 창 · Windows CI

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [01](19-CorridorWindow-1280-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1280×800 |
| [02](20-CorridorWindow-1280-dropdown.png) | 입력 목록을 펼쳐 항목과 테마가 읽기 쉬운지 확인합니다. · 1280×800 |
| [03](21-CorridorWindow-1280-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1280×800 |
| [04](55-CorridorWindow-1024-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1024×720 |
| [05](56-CorridorWindow-1024-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1024×720 |
| [06](sidebar-CorridorWindow.png) | 분석 후 오른쪽 결과 패널을 따로 캡처해 제목과 수치, 내보내기 명령을 확인합니다. · 340×620 |

## 분석 방식별 화면 · Windows CI

Windows Server 2025, 96 DPI. 내장 편람 예제 및 합성 입력입니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48819503374)

### 새 분석 · 모드 공통

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 · 상단 |
| [01](modes/common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 · 상단 |

### 3.3절 · 본선–연결로 엇갈림 설계안

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/mainline-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/mainline-design-02-input-rows-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [03](modes/mainline-design-03-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [04](modes/mainline-design-04-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 23px |
| [05](modes/mainline-design-05-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [06](modes/mainline-design-06-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [07](modes/mainline-design-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 소구간 평가 |
| [08](modes/mainline-design-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 노선 평가 · 같은 화면 |
| [09](modes/mainline-design-09-error-field-wide.png) | 1280×800 | 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [10](modes/mainline-design-10-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [11](modes/mainline-design-11-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [12](modes/mainline-design-12-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/mainline-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/mainline-design-02-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 2행부터 |
| [03](modes/mainline-design-03-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 3행부터 |
| [04](modes/mainline-design-04-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 4행부터 |
| [05](modes/mainline-design-05-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [06](modes/mainline-design-06-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 6행부터 |
| [07](modes/mainline-design-07-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/mainline-design-08-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 30px |
| [09](modes/mainline-design-09-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 60px |
| [10](modes/mainline-design-10-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 90px |
| [11](modes/mainline-design-11-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 120px |
| [12](modes/mainline-design-11-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 135px · 같은 화면 |
| [13](modes/mainline-design-13-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [14](modes/mainline-design-14-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [15](modes/mainline-design-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 소구간 평가 |
| [16](modes/mainline-design-15-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 노선 평가 · 같은 화면 |
| [17](modes/mainline-design-17-error-field-narrow.png) | 1024×720 | 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [18](modes/mainline-design-18-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [19](modes/mainline-design-19-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [20](modes/mainline-design-20-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 3.3절 · 측도–연결로 엇갈림 설계안

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/side-road-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/side-road-design-02-input-rows-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 번호 표 4행부터 |
| [03](modes/side-road-design-03-input-rows-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 번호 표 7행부터 |
| [04](modes/side-road-design-04-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [05](modes/side-road-design-05-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 55px |
| [06](modes/side-road-design-06-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [07](modes/side-road-design-07-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [08](modes/side-road-design-08-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 7행부터 |
| [09](modes/side-road-design-09-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 소구간 평가 |
| [10](modes/side-road-design-09-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 노선 평가 · 같은 화면 |
| [11](modes/side-road-design-11-error-field-wide.png) | 1280×800 | 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [12](modes/side-road-design-12-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [13](modes/side-road-design-13-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [14](modes/side-road-design-14-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/side-road-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/side-road-design-02-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 2행부터 |
| [03](modes/side-road-design-03-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 3행부터 |
| [04](modes/side-road-design-04-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 4행부터 |
| [05](modes/side-road-design-05-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [06](modes/side-road-design-06-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 6행부터 |
| [07](modes/side-road-design-07-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 7행부터 |
| [08](modes/side-road-design-08-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 8행부터 |
| [09](modes/side-road-design-09-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [10](modes/side-road-design-10-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 30px |
| [11](modes/side-road-design-11-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 60px |
| [12](modes/side-road-design-12-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 90px |
| [13](modes/side-road-design-13-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 120px |
| [14](modes/side-road-design-13-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 135px · 같은 화면 |
| [15](modes/side-road-design-15-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [16](modes/side-road-design-16-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [17](modes/side-road-design-17-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 7행부터 |
| [18](modes/side-road-design-18-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 소구간 평가 |
| [19](modes/side-road-design-18-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 노선 평가 · 같은 화면 |
| [20](modes/side-road-design-20-error-field-narrow.png) | 1024×720 | 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [21](modes/side-road-design-21-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [22](modes/side-road-design-22-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [23](modes/side-road-design-23-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 5.5절 · 첨두 15분 혼잡

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/congestion-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/congestion-02-input-rows-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 번호 표 3행부터 |
| [03](modes/congestion-03-input-rows-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [04](modes/congestion-04-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [05](modes/congestion-05-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 55px |
| [06](modes/congestion-06-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 2행부터 |
| [07](modes/congestion-07-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [08](modes/congestion-08-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 4행부터 |
| [09](modes/congestion-09-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [10](modes/congestion-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 소구간 평가 |
| [11](modes/congestion-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 병목 방출과 혼잡 전이 · 같은 화면 |
| [12](modes/congestion-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 노선 평가 · 같은 화면 |
| [13](modes/congestion-13-error-field-wide.png) | 1280×800 | 오류 조건 · 15분 환산 수요 두 구간 누락 |
| [14](modes/congestion-14-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 15분 환산 수요 두 구간 누락 |
| [15](modes/congestion-15-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 15분 환산 수요 4개를 슬래시(/)로 구분해 입력하세요. |
| [16](modes/congestion-16-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/congestion-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/congestion-02-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 2행부터 |
| [03](modes/congestion-03-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 3행부터 |
| [04](modes/congestion-04-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 4행부터 |
| [05](modes/congestion-05-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [06](modes/congestion-06-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 6행부터 |
| [07](modes/congestion-07-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 7행부터 |
| [08](modes/congestion-08-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/congestion-09-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 30px |
| [10](modes/congestion-10-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 60px |
| [11](modes/congestion-11-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 90px |
| [12](modes/congestion-12-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 120px |
| [13](modes/congestion-13-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 135px |
| [14](modes/congestion-14-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [15](modes/congestion-15-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [16](modes/congestion-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 소구간 평가 |
| [17](modes/congestion-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 병목 방출과 혼잡 전이 · 같은 화면 |
| [18](modes/congestion-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 노선 평가 · 같은 화면 |
| [19](modes/congestion-19-error-field-narrow.png) | 1024×720 | 오류 조건 · 15분 환산 수요 두 구간 누락 |
| [20](modes/congestion-20-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 15분 환산 수요 두 구간 누락 |
| [21](modes/congestion-21-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 15분 환산 수요 4개를 슬래시(/)로 구분해 입력하세요. |
| [22](modes/congestion-22-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/operation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/operation-02-input-rows-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [03](modes/operation-03-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [04](modes/operation-04-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 55px |
| [05](modes/operation-05-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [06](modes/operation-06-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [07](modes/operation-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 소구간 평가 |
| [08](modes/operation-07-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 노선 평가 · 같은 화면 |
| [09](modes/operation-09-error-field-wide.png) | 1280×800 | 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [10](modes/operation-10-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [11](modes/operation-11-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [12](modes/operation-12-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/operation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/operation-02-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 3행부터 |
| [03](modes/operation-03-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [04](modes/operation-04-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [05](modes/operation-05-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 30px |
| [06](modes/operation-06-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 60px |
| [07](modes/operation-07-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 90px |
| [08](modes/operation-08-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 120px |
| [09](modes/operation-08-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 135px · 같은 화면 |
| [10](modes/operation-10-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [11](modes/operation-11-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [12](modes/operation-12-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 소구간 평가 |
| [13](modes/operation-12-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 노선 평가 · 같은 화면 |
| [14](modes/operation-14-error-field-narrow.png) | 1024×720 | 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [15](modes/operation-15-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [16](modes/operation-16-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [17](modes/operation-17-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

[15분 후 대기행렬 표시 전후](queue-length-comparison.png)

[분석지 전체 쪽과 인쇄 미리보기 26장](reports/index.md)
