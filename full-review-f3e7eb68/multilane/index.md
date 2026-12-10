# 다차로도로

## Claude 검토 체크포인트

- 도로 종류와 입체교차 토글
- 도로·교통 세부 조건
- 요약 지체·속도·밀도 표시
- 운영과 설계 결과
- 표 머리글 줄바꿈

## 캡처

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [화면 01](dropdown-23-1280x800.png) | 메뉴 또는 입력 목록을 펼쳤습니다. 너비와 항목을 확인합니다. |
| [화면 02](input-22-1280x800.png) | 다차로도로 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 03](input-57-1024x720.png) | 다차로도로 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 04](result-24-1280x800.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |
| [화면 05](result-58-1024x720.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |

## 모드별 Windows CI 캡처

| 순번 | 예제·화면과 확인할 것 |
| --- | --- |
| [01](common-01-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 상단 |
| [02](common-02-blank-scroll-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 368px |
| [03](type-i-operation-01-input-1280x800.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 상단 |
| [04](type-i-operation-02-details-closed-1280x800.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [05](type-i-operation-03-details-open-1280x800.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [06](type-i-operation-04-details-closed-1280x800.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [07](type-i-operation-05-details-open-1280x800.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [08](type-i-operation-06-input-scroll-1280x800.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세로 스크롤 368px |
| [09](type-i-operation-07-result-1280x800.png) | 예제 1 · 유형 I 운영 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [10](type-i-operation-08-explain-step01-1280x800.png) | 예제 1 · 유형 I 운영 · 계산 설명 · 단계 1 예제 1 · 유형 I 운영 수요·용량 |
| [11](type-i-operation-09-explain-step02-1280x800.png) | 예제 1 · 유형 I 운영 · 계산 설명 · 단계 2 예제 1 · 유형 I 운영 효과척도 |
| [12](type-i-operation-10-explain-step03-1280x800.png) | 예제 1 · 유형 I 운영 · 계산 설명 · 단계 3 전체 효과척도 |
| [13](type-i-operation-11-error-field-1280x800.png) | 예제 1 · 유형 I 운영 · 오류 조건 · PHF 0 |
| [14](type-i-operation-12-error-dialog-1280x800.png) | 예제 1 · 유형 I 운영 · 입력 오류 안내 · PHF 0 |
| [15](type-i-operation-13-error-inline-1280x800.png) | 예제 1 · 유형 I 운영 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [16](type-i-operation-14-save-dialog-1280x800.png) | 예제 1 · 유형 I 운영 · 입력 수정 후 닫기 · 저장 확인 |
| [17](type-ii-operation-01-input-1280x800.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 상단 |
| [18](type-ii-operation-02-details-closed-1280x800.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [19](type-ii-operation-03-details-open-1280x800.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [20](type-ii-operation-04-details-closed-1280x800.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [21](type-ii-operation-05-details-open-1280x800.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [22](type-ii-operation-06-input-scroll-1280x800.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세로 스크롤 400px |
| [23](type-ii-operation-07-result-1280x800.png) | 예제 2 · 유형 II 운영 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [24](type-ii-operation-08-explain-step01-1280x800.png) | 예제 2 · 유형 II 운영 · 계산 설명 · 단계 1 구간 1 수요·용량 |
| [25](type-ii-operation-09-explain-step02-1280x800.png) | 예제 2 · 유형 II 운영 · 계산 설명 · 단계 2 구간 1 효과척도 |
| [26](type-ii-operation-10-explain-step03-1280x800.png) | 예제 2 · 유형 II 운영 · 계산 설명 · 단계 3 구간 2 수요·용량 |
| [27](type-ii-operation-11-explain-step04-1280x800.png) | 예제 2 · 유형 II 운영 · 계산 설명 · 단계 4 구간 2 효과척도 |
| [28](type-ii-operation-12-explain-step05-1280x800.png) | 예제 2 · 유형 II 운영 · 계산 설명 · 단계 5 전체 효과척도 |
| [29](type-ii-operation-13-error-field-1280x800.png) | 예제 2 · 유형 II 운영 · 오류 조건 · PHF 0 |
| [30](type-ii-operation-14-error-dialog-1280x800.png) | 예제 2 · 유형 II 운영 · 입력 오류 안내 · PHF 0 |
| [31](type-ii-operation-15-error-inline-1280x800.png) | 예제 2 · 유형 II 운영 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [32](type-ii-operation-16-save-dialog-1280x800.png) | 예제 2 · 유형 II 운영 · 입력 수정 후 닫기 · 저장 확인 |
| [33](lane-design-01-input-1280x800.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 상단 |
| [34](lane-design-02-details-closed-1280x800.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [35](lane-design-03-details-open-1280x800.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [36](lane-design-04-details-closed-1280x800.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [37](lane-design-05-details-open-1280x800.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [38](lane-design-06-input-scroll-1280x800.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세로 스크롤 317px |
| [39](lane-design-07-result-special-1280x800.png) | 예제 3 · 필요 차로 수 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [40](lane-design-08-explain-step01-1280x800.png) | 예제 3 · 필요 차로 수 · 계산 설명 · 단계 1 첨두 설계 교통량 |
| [41](lane-design-09-explain-step02-1280x800.png) | 예제 3 · 필요 차로 수 · 계산 설명 · 단계 2 소요 차로 |
| [42](lane-design-10-error-field-1280x800.png) | 예제 3 · 필요 차로 수 · 오류 조건 · PHF 0 |
| [43](lane-design-11-error-dialog-1280x800.png) | 예제 3 · 필요 차로 수 · 입력 오류 안내 · PHF 0 |
| [44](lane-design-12-error-inline-1280x800.png) | 예제 3 · 필요 차로 수 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [45](lane-design-13-save-dialog-1280x800.png) | 예제 3 · 필요 차로 수 · 입력 수정 후 닫기 · 저장 확인 |
| [46](capacity-review-01-input-1280x800.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 상단 |
| [47](capacity-review-02-details-closed-1280x800.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [48](capacity-review-03-details-open-1280x800.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [49](capacity-review-04-details-closed-1280x800.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [50](capacity-review-05-details-open-1280x800.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [51](capacity-review-06-input-scroll-1280x800.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세로 스크롤 401px |
| [52](capacity-review-07-result-1280x800.png) | 예제 4 · 설계안 용량·속도 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [53](capacity-review-08-result-rows-1280x800.png) | 예제 4 · 설계안 용량·속도 · 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 6행부터 |
| [54](capacity-review-09-explain-step01-1280x800.png) | 예제 4 · 설계안 용량·속도 · 계산 설명 · 단계 1 첨두 설계 교통량 |
| [55](capacity-review-10-explain-step02-1280x800.png) | 예제 4 · 설계안 용량·속도 · 계산 설명 · 단계 2 소요 차로 |
| [56](capacity-review-11-error-field-1280x800.png) | 예제 4 · 설계안 용량·속도 · 오류 조건 · PHF 0 |
| [57](capacity-review-12-error-dialog-1280x800.png) | 예제 4 · 설계안 용량·속도 · 입력 오류 안내 · PHF 0 |
| [58](capacity-review-13-error-inline-1280x800.png) | 예제 4 · 설계안 용량·속도 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [59](capacity-review-14-save-dialog-1280x800.png) | 예제 4 · 설계안 용량·속도 · 입력 수정 후 닫기 · 저장 확인 |
| [60](common-01-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 상단 |
| [61](common-02-blank-scroll-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 334px |
| [62](common-03-blank-scroll-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 480px |
| [63](type-i-operation-01-input-1024x720.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 상단 |
| [64](type-i-operation-02-details-closed-1024x720.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [65](type-i-operation-03-details-open-1024x720.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [66](type-i-operation-04-details-closed-1024x720.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [67](type-i-operation-05-details-open-1024x720.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [68](type-i-operation-06-input-scroll-1024x720.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [69](type-i-operation-07-input-scroll-1024x720.png) | 예제 1 · 유형 I 운영 · 편람 예제 입력 › 입력 · 세로 스크롤 480px |
| [70](type-i-operation-08-result-1024x720.png) | 예제 1 · 유형 I 운영 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [71](type-i-operation-09-explain-step01-1024x720.png) | 예제 1 · 유형 I 운영 · 계산 설명 · 단계 1 예제 1 · 유형 I 운영 수요·용량 |
| [72](type-i-operation-10-explain-step02-1024x720.png) | 예제 1 · 유형 I 운영 · 계산 설명 · 단계 2 예제 1 · 유형 I 운영 효과척도 |
| [73](type-i-operation-11-explain-step03-1024x720.png) | 예제 1 · 유형 I 운영 · 계산 설명 · 단계 3 전체 효과척도 |
| [74](type-i-operation-12-error-field-1024x720.png) | 예제 1 · 유형 I 운영 · 오류 조건 · PHF 0 |
| [75](type-i-operation-13-error-dialog-1024x720.png) | 예제 1 · 유형 I 운영 · 입력 오류 안내 · PHF 0 |
| [76](type-i-operation-14-error-inline-1024x720.png) | 예제 1 · 유형 I 운영 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [77](type-i-operation-15-save-dialog-1024x720.png) | 예제 1 · 유형 I 운영 · 입력 수정 후 닫기 · 저장 확인 |
| [78](type-ii-operation-01-input-1024x720.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 상단 |
| [79](type-ii-operation-02-details-closed-1024x720.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [80](type-ii-operation-03-details-open-1024x720.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [81](type-ii-operation-04-details-closed-1024x720.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [82](type-ii-operation-05-details-open-1024x720.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [83](type-ii-operation-06-input-scroll-1024x720.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [84](type-ii-operation-07-input-scroll-1024x720.png) | 예제 2 · 유형 II 운영 · 편람 예제 입력 › 입력 · 세로 스크롤 480px |
| [85](type-ii-operation-08-result-1024x720.png) | 예제 2 · 유형 II 운영 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [86](type-ii-operation-09-explain-step01-1024x720.png) | 예제 2 · 유형 II 운영 · 계산 설명 · 단계 1 구간 1 수요·용량 |
| [87](type-ii-operation-10-explain-step02-1024x720.png) | 예제 2 · 유형 II 운영 · 계산 설명 · 단계 2 구간 1 효과척도 |
| [88](type-ii-operation-11-explain-step03-1024x720.png) | 예제 2 · 유형 II 운영 · 계산 설명 · 단계 3 구간 2 수요·용량 |
| [89](type-ii-operation-12-explain-step04-1024x720.png) | 예제 2 · 유형 II 운영 · 계산 설명 · 단계 4 구간 2 효과척도 |
| [90](type-ii-operation-13-explain-step05-1024x720.png) | 예제 2 · 유형 II 운영 · 계산 설명 · 단계 5 전체 효과척도 |
| [91](type-ii-operation-14-error-field-1024x720.png) | 예제 2 · 유형 II 운영 · 오류 조건 · PHF 0 |
| [92](type-ii-operation-15-error-dialog-1024x720.png) | 예제 2 · 유형 II 운영 · 입력 오류 안내 · PHF 0 |
| [93](type-ii-operation-16-error-inline-1024x720.png) | 예제 2 · 유형 II 운영 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [94](type-ii-operation-17-save-dialog-1024x720.png) | 예제 2 · 유형 II 운영 · 입력 수정 후 닫기 · 저장 확인 |
| [95](lane-design-01-input-1024x720.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 상단 |
| [96](lane-design-02-details-closed-1024x720.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [97](lane-design-03-details-open-1024x720.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [98](lane-design-04-details-closed-1024x720.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [99](lane-design-05-details-open-1024x720.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [100](lane-design-06-input-scroll-1024x720.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [101](lane-design-07-input-scroll-1024x720.png) | 예제 3 · 필요 차로 수 · 편람 예제 입력 › 입력 · 세로 스크롤 397px |
| [102](lane-design-08-result-special-1024x720.png) | 예제 3 · 필요 차로 수 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [103](lane-design-09-explain-step01-1024x720.png) | 예제 3 · 필요 차로 수 · 계산 설명 · 단계 1 첨두 설계 교통량 |
| [104](lane-design-10-explain-step02-1024x720.png) | 예제 3 · 필요 차로 수 · 계산 설명 · 단계 2 소요 차로 |
| [105](lane-design-11-error-field-1024x720.png) | 예제 3 · 필요 차로 수 · 오류 조건 · PHF 0 |
| [106](lane-design-12-error-dialog-1024x720.png) | 예제 3 · 필요 차로 수 · 입력 오류 안내 · PHF 0 |
| [107](lane-design-13-error-inline-1024x720.png) | 예제 3 · 필요 차로 수 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [108](lane-design-14-save-dialog-1024x720.png) | 예제 3 · 필요 차로 수 · 입력 수정 후 닫기 · 저장 확인 |
| [109](capacity-review-01-input-1024x720.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 상단 |
| [110](capacity-review-02-details-closed-1024x720.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [111](capacity-review-03-details-open-1024x720.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [112](capacity-review-04-details-closed-1024x720.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [113](capacity-review-05-details-open-1024x720.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [114](capacity-review-06-input-scroll-1024x720.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [115](capacity-review-07-input-scroll-1024x720.png) | 예제 4 · 설계안 용량·속도 · 편람 예제 입력 › 입력 · 세로 스크롤 481px |
| [116](capacity-review-08-result-1024x720.png) | 예제 4 · 설계안 용량·속도 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [117](capacity-review-09-result-rows-1024x720.png) | 예제 4 · 설계안 용량·속도 · 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 4행부터 |
| [118](capacity-review-10-result-rows-1024x720.png) | 예제 4 · 설계안 용량·속도 · 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 7행부터 |
| [119](capacity-review-11-explain-step01-1024x720.png) | 예제 4 · 설계안 용량·속도 · 계산 설명 · 단계 1 첨두 설계 교통량 |
| [120](capacity-review-12-explain-step02-1024x720.png) | 예제 4 · 설계안 용량·속도 · 계산 설명 · 단계 2 소요 차로 |
| [121](capacity-review-13-error-field-1024x720.png) | 예제 4 · 설계안 용량·속도 · 오류 조건 · PHF 0 |
| [122](capacity-review-14-error-dialog-1024x720.png) | 예제 4 · 설계안 용량·속도 · 입력 오류 안내 · PHF 0 |
| [123](capacity-review-15-error-inline-1024x720.png) | 예제 4 · 설계안 용량·속도 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [124](capacity-review-16-save-dialog-1024x720.png) | 예제 4 · 설계안 용량·속도 · 입력 수정 후 닫기 · 저장 확인 |

## 계산서 페이지 · Linux 렌더

| 순번 | 예제와 결과 쪽 |
| --- | --- |
| [01](type-i-operation-report-excel-page01-1280x800.png) | 예제 1 · 유형 I 운영 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](type-i-operation-report-excel-page02-1280x800.png) | 예제 1 · 유형 I 운영 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [03](type-i-operation-report-pdf-page01-1280x800.png) | 예제 1 · 유형 I 운영 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [04](type-i-operation-report-pdf-page02-1280x800.png) | 예제 1 · 유형 I 운영 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [05](type-ii-operation-report-excel-page01-1280x800.png) | 예제 2 · 유형 II 운영 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](type-ii-operation-report-excel-page02-1280x800.png) | 예제 2 · 유형 II 운영 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [07](type-ii-operation-report-pdf-page01-1280x800.png) | 예제 2 · 유형 II 운영 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [08](lane-design-report-excel-page01-1280x800.png) | 예제 3 · 필요 차로 수 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [09](lane-design-report-excel-page02-1280x800.png) | 예제 3 · 필요 차로 수 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [10](lane-design-report-pdf-page01-1280x800.png) | 예제 3 · 필요 차로 수 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [11](capacity-review-report-excel-page01-1280x800.png) | 예제 4 · 설계안 용량·속도 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [12](capacity-review-report-excel-page02-1280x800.png) | 예제 4 · 설계안 용량·속도 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [13](capacity-review-report-pdf-page01-1280x800.png) | 예제 4 · 설계안 용량·속도 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [14](capacity-review-report-pdf-page02-1280x800.png) | 예제 4 · 설계안 용량·속도 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [01](type-i-operation-report-excel-page01-1280x800.png) | 예제 1 · 유형 I 운영 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](type-i-operation-report-excel-page02-1280x800.png) | 예제 1 · 유형 I 운영 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [03](type-i-operation-report-pdf-page01-1280x800.png) | 예제 1 · 유형 I 운영 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [04](type-i-operation-report-pdf-page02-1280x800.png) | 예제 1 · 유형 I 운영 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [05](type-ii-operation-report-excel-page01-1280x800.png) | 예제 2 · 유형 II 운영 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](type-ii-operation-report-excel-page02-1280x800.png) | 예제 2 · 유형 II 운영 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [07](type-ii-operation-report-pdf-page01-1280x800.png) | 예제 2 · 유형 II 운영 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [08](lane-design-report-excel-page01-1280x800.png) | 예제 3 · 필요 차로 수 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [09](lane-design-report-excel-page02-1280x800.png) | 예제 3 · 필요 차로 수 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [10](lane-design-report-pdf-page01-1280x800.png) | 예제 3 · 필요 차로 수 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [11](capacity-review-report-excel-page01-1280x800.png) | 예제 4 · 설계안 용량·속도 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [12](capacity-review-report-excel-page02-1280x800.png) | 예제 4 · 설계안 용량·속도 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [13](capacity-review-report-pdf-page01-1280x800.png) | 예제 4 · 설계안 용량·속도 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [14](capacity-review-report-pdf-page02-1280x800.png) | 예제 4 · 설계안 용량·속도 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
