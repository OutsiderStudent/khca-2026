# 연결로 접속부

## Claude 검토 체크포인트

- 도구와 창 제목을 확인합니다.
- 도구 모음과 넘침 메뉴의 명령을 확인합니다.
- 입력 항목의 라벨과 단위를 확인합니다.
- 결과 요약과 상세 표를 확인합니다.
- 좁은 화면의 높이와 스크롤 배치를 확인합니다.

## 통합 작업 창 · Windows CI

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [01](13-ConnectorWindow-1280-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1280×800 |
| [02](14-ConnectorWindow-1280-dropdown.png) | 입력 목록을 펼쳐 항목과 테마가 읽기 쉬운지 확인합니다. · 1280×800 |
| [03](15-ConnectorWindow-1280-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1280×800 |
| [04](51-ConnectorWindow-1024-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1024×720 |
| [05](52-ConnectorWindow-1024-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1024×720 |
| [06](sidebar-ConnectorWindow.png) | 분석 후 오른쪽 결과 패널을 따로 캡처해 제목과 수치, 내보내기 명령을 확인합니다. · 340×620 |

## 분석 방식별 화면 · Windows CI

Windows Server 2025, 96 DPI. 내장 편람 예제 및 합성 입력입니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48843337714)

### 새 분석 · 모드 공통

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 · 상단 |
| [02](modes/common-02-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 446px |
| [03](modes/common-03-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 517px |
| [01](modes/common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 · 상단 |
| [02](modes/common-02-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 334px |
| [03](modes/common-03-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 629px |

### 예제 1 · 연속 구간 분류부

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/diverge-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/diverge-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/diverge-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/diverge-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/diverge-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/diverge-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 446px |
| [07](modes/diverge-07-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 606px |
| [08](modes/diverge-08-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/diverge-09-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 89px |
| [10](modes/diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 보정 교통량 |
| [11](modes/diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 분류 직전 본선 용량 검토 · 같은 화면 |
| [12](modes/diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 분류 직후 본선 용량 검토 · 같은 화면 |
| [13](modes/diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 분류 영향권 용량 검토 · 같은 화면 |
| [14](modes/diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 유출 연결로 용량 검토 · 같은 화면 |
| [15](modes/diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 6 영향권 교통량 · 같은 화면 |
| [16](modes/diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 7 밀도와 서비스수준 · 같은 화면 |
| [17](modes/diverge-17-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [18](modes/diverge-18-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [19](modes/diverge-19-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [20](modes/diverge-20-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/diverge-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/diverge-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/diverge-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/diverge-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/diverge-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/diverge-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [07](modes/diverge-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [08](modes/diverge-08-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 718px |
| [09](modes/diverge-09-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [10](modes/diverge-10-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 201px |
| [11](modes/diverge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 보정 교통량 |
| [12](modes/diverge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 분류 직전 본선 용량 검토 · 같은 화면 |
| [13](modes/diverge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 분류 직후 본선 용량 검토 · 같은 화면 |
| [14](modes/diverge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 분류 영향권 용량 검토 · 같은 화면 |
| [15](modes/diverge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 유출 연결로 용량 검토 · 같은 화면 |
| [16](modes/diverge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 6 영향권 교통량 · 같은 화면 |
| [17](modes/diverge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 7 밀도와 서비스수준 · 같은 화면 |
| [18](modes/diverge-18-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [19](modes/diverge-19-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [20](modes/diverge-20-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [21](modes/diverge-21-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 2 · 연속 구간 합류부

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/merge-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/merge-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/merge-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/merge-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/merge-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/merge-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [07](modes/merge-07-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 638px |
| [08](modes/merge-08-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/merge-09-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 91px |
| [10](modes/merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 보정 교통량 |
| [11](modes/merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 · 같은 화면 |
| [12](modes/merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 합류 영향권 용량 검토 · 같은 화면 |
| [13](modes/merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 유입 연결로 용량 검토 · 같은 화면 |
| [14](modes/merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 영향권 교통량 · 같은 화면 |
| [15](modes/merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 6 밀도와 서비스수준 · 같은 화면 |
| [16](modes/merge-16-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [17](modes/merge-17-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [18](modes/merge-18-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [19](modes/merge-19-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/merge-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/merge-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/merge-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/merge-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/merge-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/merge-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [07](modes/merge-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [08](modes/merge-08-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 718px |
| [09](modes/merge-09-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [10](modes/merge-10-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 171px |
| [11](modes/merge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 보정 교통량 |
| [12](modes/merge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 · 같은 화면 |
| [13](modes/merge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 합류 영향권 용량 검토 · 같은 화면 |
| [14](modes/merge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 유입 연결로 용량 검토 · 같은 화면 |
| [15](modes/merge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 영향권 교통량 · 같은 화면 |
| [16](modes/merge-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 6 밀도와 서비스수준 · 같은 화면 |
| [17](modes/merge-17-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [18](modes/merge-18-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [19](modes/merge-19-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [20](modes/merge-20-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 3 · 본선 2차로 독립 합류부

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/independent-merge-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/independent-merge-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/independent-merge-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/independent-merge-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/independent-merge-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/independent-merge-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [07](modes/independent-merge-07-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 549px |
| [08](modes/independent-merge-08-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/independent-merge-09-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 31px |
| [10](modes/independent-merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 보정 교통량 |
| [11](modes/independent-merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 · 같은 화면 |
| [12](modes/independent-merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 합류 영향권 용량 검토 · 같은 화면 |
| [13](modes/independent-merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 유입 연결로 용량 검토 · 같은 화면 |
| [14](modes/independent-merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 영향권 교통량 · 같은 화면 |
| [15](modes/independent-merge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 6 밀도와 서비스수준 · 같은 화면 |
| [16](modes/independent-merge-16-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [17](modes/independent-merge-17-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [18](modes/independent-merge-18-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [19](modes/independent-merge-19-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/independent-merge-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/independent-merge-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/independent-merge-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/independent-merge-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/independent-merge-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/independent-merge-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [07](modes/independent-merge-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 629px |
| [08](modes/independent-merge-08-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/independent-merge-09-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 111px |
| [10](modes/independent-merge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 보정 교통량 |
| [11](modes/independent-merge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 · 같은 화면 |
| [12](modes/independent-merge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 합류 영향권 용량 검토 · 같은 화면 |
| [13](modes/independent-merge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 유입 연결로 용량 검토 · 같은 화면 |
| [14](modes/independent-merge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 영향권 교통량 · 같은 화면 |
| [15](modes/independent-merge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 6 밀도와 서비스수준 · 같은 화면 |
| [16](modes/independent-merge-16-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [17](modes/independent-merge-17-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [18](modes/independent-merge-18-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [19](modes/independent-merge-19-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 4 · 본선 4차로 독립 분류부

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/independent-diverge-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/independent-diverge-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/independent-diverge-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/independent-diverge-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/independent-diverge-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/independent-diverge-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [07](modes/independent-diverge-07-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 549px |
| [08](modes/independent-diverge-08-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/independent-diverge-09-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 61px |
| [10](modes/independent-diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 보정 교통량 |
| [11](modes/independent-diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 분류 직전 본선 용량 검토 · 같은 화면 |
| [12](modes/independent-diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 분류 직후 본선 용량 검토 · 같은 화면 |
| [13](modes/independent-diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 분류 영향권 용량 검토 · 같은 화면 |
| [14](modes/independent-diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 유출 연결로 용량 검토 · 같은 화면 |
| [15](modes/independent-diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 6 영향권 교통량 · 같은 화면 |
| [16](modes/independent-diverge-10-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 7 밀도와 서비스수준 · 같은 화면 |
| [17](modes/independent-diverge-17-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [18](modes/independent-diverge-18-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [19](modes/independent-diverge-19-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [20](modes/independent-diverge-20-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/independent-diverge-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/independent-diverge-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/independent-diverge-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/independent-diverge-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/independent-diverge-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/independent-diverge-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [07](modes/independent-diverge-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 629px |
| [08](modes/independent-diverge-08-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/independent-diverge-09-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 141px |
| [10](modes/independent-diverge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 보정 교통량 |
| [11](modes/independent-diverge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 분류 직전 본선 용량 검토 · 같은 화면 |
| [12](modes/independent-diverge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 분류 직후 본선 용량 검토 · 같은 화면 |
| [13](modes/independent-diverge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 분류 영향권 용량 검토 · 같은 화면 |
| [14](modes/independent-diverge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 유출 연결로 용량 검토 · 같은 화면 |
| [15](modes/independent-diverge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 6 영향권 교통량 · 같은 화면 |
| [16](modes/independent-diverge-10-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 7 밀도와 서비스수준 · 같은 화면 |
| [17](modes/independent-diverge-17-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [18](modes/independent-diverge-18-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [19](modes/independent-diverge-19-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [20](modes/independent-diverge-20-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 5 · 가속차로 길이 설계

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/acceleration-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/acceleration-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 · 같은 화면 |
| [03](modes/acceleration-design-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/acceleration-design-04-details-closed-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/acceleration-design-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/acceleration-design-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [07](modes/acceleration-design-07-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 638px |
| [08](modes/acceleration-design-08-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/acceleration-design-09-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 220px |
| [10](modes/acceleration-design-10-result-scroll-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 223px |
| [11](modes/acceleration-design-11-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 보정 교통량 |
| [12](modes/acceleration-design-11-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 · 같은 화면 |
| [13](modes/acceleration-design-11-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 합류 영향권 용량 검토 · 같은 화면 |
| [14](modes/acceleration-design-11-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 유입 연결로 용량 검토 · 같은 화면 |
| [15](modes/acceleration-design-11-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 영향권 교통량 · 같은 화면 |
| [16](modes/acceleration-design-11-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 6 밀도와 서비스수준 · 같은 화면 |
| [17](modes/acceleration-design-11-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 7 가속차로 길이 검토 · 같은 화면 |
| [18](modes/acceleration-design-18-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [19](modes/acceleration-design-19-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [20](modes/acceleration-design-20-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [21](modes/acceleration-design-21-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/acceleration-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/acceleration-design-02-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [03](modes/acceleration-design-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [04](modes/acceleration-design-04-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](modes/acceleration-design-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](modes/acceleration-design-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [07](modes/acceleration-design-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [08](modes/acceleration-design-08-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 718px |
| [09](modes/acceleration-design-09-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [10](modes/acceleration-design-10-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 143px |
| [11](modes/acceleration-design-11-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 286px |
| [12](modes/acceleration-design-12-result-scroll-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 303px |
| [13](modes/acceleration-design-13-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 보정 교통량 |
| [14](modes/acceleration-design-13-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 · 같은 화면 |
| [15](modes/acceleration-design-13-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 합류 영향권 용량 검토 · 같은 화면 |
| [16](modes/acceleration-design-13-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 유입 연결로 용량 검토 · 같은 화면 |
| [17](modes/acceleration-design-13-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 영향권 교통량 · 같은 화면 |
| [18](modes/acceleration-design-13-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 6 밀도와 서비스수준 · 같은 화면 |
| [19](modes/acceleration-design-13-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 7 가속차로 길이 검토 · 같은 화면 |
| [20](modes/acceleration-design-20-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [21](modes/acceleration-design-21-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [22](modes/acceleration-design-22-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [23](modes/acceleration-design-23-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

[분석지 전체 쪽과 인쇄 미리보기 40장](reports/index.md)
