# 다차로도로

## Claude 검토 체크포인트

- 도구와 창 제목을 확인합니다.
- 도구 모음과 넘침 메뉴의 명령을 확인합니다.
- 입력 항목의 라벨과 단위를 확인합니다.
- 결과 요약과 상세 표를 확인합니다.
- 좁은 화면의 높이와 스크롤 배치를 확인합니다.

## 통합 작업 창 · Windows CI

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [01](22-MultilaneWindow-1280-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1280×800 |
| [02](23-MultilaneWindow-1280-dropdown.png) | 입력 목록을 펼쳐 항목과 테마가 읽기 쉬운지 확인합니다. · 1280×800 |
| [03](24-MultilaneWindow-1280-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1280×800 |
| [04](57-MultilaneWindow-1024-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1024×720 |
| [05](58-MultilaneWindow-1024-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1024×720 |
| [06](sidebar-MultilaneWindow.png) | 분석 후 오른쪽 결과 패널을 따로 캡처해 제목과 수치, 내보내기 명령을 확인합니다. · 340×620 |

## 분석 방식별 화면 · Windows CI

Windows Server 2025, 96 DPI. 내장 편람 예제 및 합성 입력입니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48843337714)

### 새 분석 · 모드 공통

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 · 상단 |
| [02](modes/common-02-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 368px |
| [01](modes/common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 · 상단 |
| [02](modes/common-02-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 334px |
| [03](modes/common-03-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 480px |

### 예제 1 · 유형 I 운영

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/type-i-operation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/type-i-operation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 접힘 · 같은 화면 |
| [03](modes/type-i-operation-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 펼침 |
| [04](modes/type-i-operation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 접힘 · 같은 화면 |
| [05](modes/type-i-operation-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 펼침 |
| [06](modes/type-i-operation-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 368px |
| [07](modes/type-i-operation-07-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/type-i-operation-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 예제 1 · 유형 I 운영 수요·용량 |
| [09](modes/type-i-operation-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 예제 1 · 유형 I 운영 효과척도 · 같은 화면 |
| [10](modes/type-i-operation-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 전체 효과척도 · 같은 화면 |
| [11](modes/type-i-operation-11-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [12](modes/type-i-operation-12-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [13](modes/type-i-operation-13-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [14](modes/type-i-operation-14-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/type-i-operation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/type-i-operation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 접힘 · 같은 화면 |
| [03](modes/type-i-operation-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 펼침 |
| [04](modes/type-i-operation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 접힘 · 같은 화면 |
| [05](modes/type-i-operation-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 펼침 |
| [06](modes/type-i-operation-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [07](modes/type-i-operation-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 480px |
| [08](modes/type-i-operation-08-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/type-i-operation-09-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 예제 1 · 유형 I 운영 수요·용량 |
| [10](modes/type-i-operation-09-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 예제 1 · 유형 I 운영 효과척도 · 같은 화면 |
| [11](modes/type-i-operation-09-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 전체 효과척도 · 같은 화면 |
| [12](modes/type-i-operation-12-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [13](modes/type-i-operation-13-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [14](modes/type-i-operation-14-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [15](modes/type-i-operation-15-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 2 · 유형 II 운영

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/type-ii-operation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/type-ii-operation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 접힘 · 같은 화면 |
| [03](modes/type-ii-operation-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 펼침 |
| [04](modes/type-ii-operation-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 접힘 · 같은 화면 |
| [05](modes/type-ii-operation-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 펼침 |
| [06](modes/type-ii-operation-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 400px |
| [07](modes/type-ii-operation-07-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/type-ii-operation-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 구간 1 수요·용량 |
| [09](modes/type-ii-operation-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 구간 1 효과척도 · 같은 화면 |
| [10](modes/type-ii-operation-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 구간 2 수요·용량 · 같은 화면 |
| [11](modes/type-ii-operation-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 구간 2 효과척도 · 같은 화면 |
| [12](modes/type-ii-operation-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 전체 효과척도 · 같은 화면 |
| [13](modes/type-ii-operation-13-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [14](modes/type-ii-operation-14-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [15](modes/type-ii-operation-15-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [16](modes/type-ii-operation-16-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/type-ii-operation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/type-ii-operation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 접힘 · 같은 화면 |
| [03](modes/type-ii-operation-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 펼침 |
| [04](modes/type-ii-operation-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 접힘 · 같은 화면 |
| [05](modes/type-ii-operation-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 펼침 |
| [06](modes/type-ii-operation-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [07](modes/type-ii-operation-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 480px |
| [08](modes/type-ii-operation-08-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/type-ii-operation-09-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 구간 1 수요·용량 |
| [10](modes/type-ii-operation-09-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 구간 1 효과척도 · 같은 화면 |
| [11](modes/type-ii-operation-09-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 구간 2 수요·용량 · 같은 화면 |
| [12](modes/type-ii-operation-09-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 구간 2 효과척도 · 같은 화면 |
| [13](modes/type-ii-operation-09-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 전체 효과척도 · 같은 화면 |
| [14](modes/type-ii-operation-14-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [15](modes/type-ii-operation-15-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [16](modes/type-ii-operation-16-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [17](modes/type-ii-operation-17-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 3 · 필요 차로 수

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/lane-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/lane-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 접힘 · 같은 화면 |
| [03](modes/lane-design-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 펼침 |
| [04](modes/lane-design-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 접힘 · 같은 화면 |
| [05](modes/lane-design-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 펼침 |
| [06](modes/lane-design-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 317px |
| [07](modes/lane-design-07-result-special-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/lane-design-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 첨두 설계 교통량 |
| [09](modes/lane-design-08-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 소요 차로 · 같은 화면 |
| [10](modes/lane-design-10-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [11](modes/lane-design-11-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [12](modes/lane-design-12-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [13](modes/lane-design-13-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/lane-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/lane-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 접힘 · 같은 화면 |
| [03](modes/lane-design-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 펼침 |
| [04](modes/lane-design-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 접힘 · 같은 화면 |
| [05](modes/lane-design-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 펼침 |
| [06](modes/lane-design-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [07](modes/lane-design-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 397px |
| [08](modes/lane-design-08-result-special-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/lane-design-09-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 첨두 설계 교통량 |
| [10](modes/lane-design-09-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 소요 차로 · 같은 화면 |
| [11](modes/lane-design-11-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [12](modes/lane-design-12-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [13](modes/lane-design-13-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [14](modes/lane-design-14-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 예제 4 · 설계안 용량·속도

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/capacity-review-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/capacity-review-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 접힘 · 같은 화면 |
| [03](modes/capacity-review-03-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 펼침 |
| [04](modes/capacity-review-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 접힘 · 같은 화면 |
| [05](modes/capacity-review-05-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 펼침 |
| [06](modes/capacity-review-06-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 · 세로 스크롤 401px |
| [07](modes/capacity-review-07-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [08](modes/capacity-review-08-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 6행부터 |
| [09](modes/capacity-review-09-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 첨두 설계 교통량 |
| [10](modes/capacity-review-09-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 소요 차로 · 같은 화면 |
| [11](modes/capacity-review-11-error-field-wide.png) | 1280×800 | 오류 조건 · PHF 0 |
| [12](modes/capacity-review-12-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · PHF 0 |
| [13](modes/capacity-review-13-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [14](modes/capacity-review-14-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/capacity-review-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 상단 |
| [02](modes/capacity-review-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 접힘 · 같은 화면 |
| [03](modes/capacity-review-03-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 포화교통류율 펼침 |
| [04](modes/capacity-review-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 접힘 · 같은 화면 |
| [05](modes/capacity-review-05-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세부 조건 · 차로폭·측방 펼침 |
| [06](modes/capacity-review-06-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [07](modes/capacity-review-07-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 · 세로 스크롤 481px |
| [08](modes/capacity-review-08-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [09](modes/capacity-review-09-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 4행부터 |
| [10](modes/capacity-review-10-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 7행부터 |
| [11](modes/capacity-review-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 첨두 설계 교통량 |
| [12](modes/capacity-review-11-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 소요 차로 · 같은 화면 |
| [13](modes/capacity-review-13-error-field-narrow.png) | 1024×720 | 오류 조건 · PHF 0 |
| [14](modes/capacity-review-14-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · PHF 0 |
| [15](modes/capacity-review-15-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [16](modes/capacity-review-16-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

[분석지 전체 쪽과 인쇄 미리보기 24장](reports/index.md)
