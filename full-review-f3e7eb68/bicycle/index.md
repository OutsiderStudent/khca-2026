# 자전거도로

## Claude 검토 체크포인트

- 다른 이름으로 저장
- 분석 방식에 따른 하위 탭
- 폭과 교통량
- 서비스수준 기준과 계산 과정
- 좁은 결과 표

## 캡처

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [화면 01](dropdown-40-1280x800.png) | 메뉴 또는 입력 목록을 펼쳤습니다. 너비와 항목을 확인합니다. |
| [화면 02](input-39-1280x800.png) | 자전거도로 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 03](input-69-1024x720.png) | 자전거도로 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 04](result-41-1280x800.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |
| [화면 05](result-70-1024x720.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |

## 모드별 Windows CI 캡처

| 순번 | 예제·화면과 확인할 것 |
| --- | --- |
| [01](common-01-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 기본 조건 · 상단 |
| [02](common-02-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 방향별 교통량 · 상단 |
| [03](basic-1-01-input-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [04](basic-1-02-details-closed-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [05](basic-1-03-details-open-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [06](basic-1-04-details-closed-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [07](basic-1-05-details-open-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [08](basic-1-06-input-1280x800.png) | 예제 1 · 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [09](basic-1-07-result-1280x800.png) | 예제 1 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [10](basic-1-08-explain-step01-1280x800.png) | 예제 1 · 계산 설명 · 단계 1 실질 유효폭 |
| [11](basic-1-09-explain-step02-1280x800.png) | 예제 1 · 계산 설명 · 단계 2 통행속도비 |
| [12](basic-1-10-error-field-1280x800.png) | 예제 1 · 오류 조건 · 도로 폭 −1 |
| [13](basic-1-11-error-dialog-1280x800.png) | 예제 1 · 입력 오류 안내 · 도로 폭 −1 |
| [14](basic-1-12-error-inline-1280x800.png) | 예제 1 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [15](basic-1-13-save-dialog-1280x800.png) | 예제 1 · 입력 수정 후 닫기 · 저장 확인 |
| [16](basic-2-01-input-1280x800.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [17](basic-2-02-details-closed-1280x800.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [18](basic-2-03-details-open-1280x800.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [19](basic-2-04-details-closed-1280x800.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [20](basic-2-05-details-open-1280x800.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [21](basic-2-06-input-1280x800.png) | 예제 2 · 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [22](basic-2-07-result-1280x800.png) | 예제 2 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [23](basic-2-08-explain-step01-1280x800.png) | 예제 2 · 계산 설명 · 단계 1 실질 유효폭 |
| [24](basic-2-09-explain-step02-1280x800.png) | 예제 2 · 계산 설명 · 단계 2 통행속도비 |
| [25](basic-2-10-error-field-1280x800.png) | 예제 2 · 오류 조건 · 도로 폭 −1 |
| [26](basic-2-11-error-dialog-1280x800.png) | 예제 2 · 입력 오류 안내 · 도로 폭 −1 |
| [27](basic-2-12-error-inline-1280x800.png) | 예제 2 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [28](basic-2-13-save-dialog-1280x800.png) | 예제 2 · 입력 수정 후 닫기 · 저장 확인 |
| [29](basic-3-01-input-1280x800.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [30](basic-3-02-details-closed-1280x800.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [31](basic-3-03-details-open-1280x800.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [32](basic-3-04-details-closed-1280x800.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [33](basic-3-05-details-open-1280x800.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [34](basic-3-06-input-1280x800.png) | 예제 3 · 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [35](basic-3-07-result-1280x800.png) | 예제 3 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [36](basic-3-08-explain-step01-1280x800.png) | 예제 3 · 계산 설명 · 단계 1 실질 유효폭 |
| [37](basic-3-09-explain-step02-1280x800.png) | 예제 3 · 계산 설명 · 단계 2 통행속도비 |
| [38](basic-3-10-error-field-1280x800.png) | 예제 3 · 오류 조건 · 도로 폭 −1 |
| [39](basic-3-11-error-dialog-1280x800.png) | 예제 3 · 입력 오류 안내 · 도로 폭 −1 |
| [40](basic-3-12-error-inline-1280x800.png) | 예제 3 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [41](basic-3-13-save-dialog-1280x800.png) | 예제 3 · 입력 수정 후 닫기 · 저장 확인 |
| [42](signal-4-01-input-1280x800.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [43](signal-4-02-details-closed-1280x800.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [44](signal-4-03-details-open-1280x800.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [45](signal-4-04-input-scroll-1280x800.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 45px |
| [46](signal-4-05-input-1280x800.png) | 예제 4 · 편람 예제 입력 › 입력 › 교차로 신호조건 · 상단 |
| [47](signal-4-06-result-1280x800.png) | 예제 4 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [48](signal-4-07-explain-step01-1280x800.png) | 예제 4 · 계산 설명 · 단계 1 교차로 1 용량 |
| [49](signal-4-08-explain-step02-1280x800.png) | 예제 4 · 계산 설명 · 단계 2 교차로 1 제어지체 |
| [50](signal-4-09-error-field-1280x800.png) | 예제 4 · 오류 조건 · 도로 폭 −1 |
| [51](signal-4-10-error-dialog-1280x800.png) | 예제 4 · 입력 오류 안내 · 도로 폭 −1 |
| [52](signal-4-11-error-inline-1280x800.png) | 예제 4 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [53](signal-4-12-save-dialog-1280x800.png) | 예제 4 · 입력 수정 후 닫기 · 저장 확인 |
| [54](signal-5-01-input-1280x800.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [55](signal-5-02-details-closed-1280x800.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [56](signal-5-03-details-open-1280x800.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [57](signal-5-04-input-scroll-1280x800.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 45px |
| [58](signal-5-05-input-1280x800.png) | 예제 5 · 편람 예제 입력 › 입력 › 교차로 신호조건 · 상단 |
| [59](signal-5-06-result-1280x800.png) | 예제 5 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [60](signal-5-07-explain-step01-1280x800.png) | 예제 5 · 계산 설명 · 단계 1 교차로 1 유효녹색 |
| [61](signal-5-08-explain-step02-1280x800.png) | 예제 5 · 계산 설명 · 단계 2 교차로 1 용량 |
| [62](signal-5-09-explain-step03-1280x800.png) | 예제 5 · 계산 설명 · 단계 3 교차로 1 제어지체 |
| [63](signal-5-10-error-field-1280x800.png) | 예제 5 · 오류 조건 · 도로 폭 −1 |
| [64](signal-5-11-error-dialog-1280x800.png) | 예제 5 · 입력 오류 안내 · 도로 폭 −1 |
| [65](signal-5-12-error-inline-1280x800.png) | 예제 5 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [66](signal-5-13-save-dialog-1280x800.png) | 예제 5 · 입력 수정 후 닫기 · 저장 확인 |
| [67](urban-6-01-input-1280x800.png) | 예제 6 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [68](urban-6-02-details-closed-1280x800.png) | 예제 6 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [69](urban-6-03-details-open-1280x800.png) | 예제 6 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [70](urban-6-04-input-scroll-1280x800.png) | 예제 6 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 45px |
| [71](urban-6-05-input-1280x800.png) | 예제 6 · 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 상단 |
| [72](urban-6-06-input-scroll-1280x800.png) | 예제 6 · 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 세로 스크롤 153px |
| [73](urban-6-07-input-rows-1280x800.png) | 예제 6 · 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 신호 유형 표 2행부터 |
| [74](urban-6-08-result-1280x800.png) | 예제 6 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [75](urban-6-09-explain-step01-1280x800.png) | 예제 6 · 계산 설명 · 단계 1 교차로 1 용량 |
| [76](urban-6-10-explain-step02-1280x800.png) | 예제 6 · 계산 설명 · 단계 2 교차로 1 제어지체 |
| [77](urban-6-11-explain-step03-1280x800.png) | 예제 6 · 계산 설명 · 단계 3 교차로 2 용량 |
| [78](urban-6-12-explain-step04-1280x800.png) | 예제 6 · 계산 설명 · 단계 4 교차로 2 제어지체 |
| [79](urban-6-13-explain-step05-1280x800.png) | 예제 6 · 계산 설명 · 단계 5 교차로 3 용량 |
| [80](urban-6-14-explain-step06-1280x800.png) | 예제 6 · 계산 설명 · 단계 6 교차로 3 제어지체 |
| [81](urban-6-15-explain-step07-1280x800.png) | 예제 6 · 계산 설명 · 단계 7 평균 통행속도 |
| [82](urban-6-16-error-field-1280x800.png) | 예제 6 · 오류 조건 · 도로 폭 −1 |
| [83](urban-6-17-error-dialog-1280x800.png) | 예제 6 · 입력 오류 안내 · 도로 폭 −1 |
| [84](urban-6-18-error-inline-1280x800.png) | 예제 6 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [85](urban-6-19-save-dialog-1280x800.png) | 예제 6 · 입력 수정 후 닫기 · 저장 확인 |
| [86](common-01-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 기본 조건 · 상단 |
| [87](common-02-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 방향별 교통량 · 상단 |
| [88](basic-1-01-input-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [89](basic-1-02-details-closed-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [90](basic-1-03-details-open-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [91](basic-1-04-details-closed-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [92](basic-1-05-details-open-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [93](basic-1-06-input-1024x720.png) | 예제 1 · 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [94](basic-1-07-result-1024x720.png) | 예제 1 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [95](basic-1-08-explain-step01-1024x720.png) | 예제 1 · 계산 설명 · 단계 1 실질 유효폭 |
| [96](basic-1-09-explain-step02-1024x720.png) | 예제 1 · 계산 설명 · 단계 2 통행속도비 |
| [97](basic-1-10-error-field-1024x720.png) | 예제 1 · 오류 조건 · 도로 폭 −1 |
| [98](basic-1-11-error-dialog-1024x720.png) | 예제 1 · 입력 오류 안내 · 도로 폭 −1 |
| [99](basic-1-12-error-inline-1024x720.png) | 예제 1 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [100](basic-1-13-save-dialog-1024x720.png) | 예제 1 · 입력 수정 후 닫기 · 저장 확인 |
| [101](basic-2-01-input-1024x720.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [102](basic-2-02-details-closed-1024x720.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [103](basic-2-03-details-open-1024x720.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [104](basic-2-04-details-closed-1024x720.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [105](basic-2-05-details-open-1024x720.png) | 예제 2 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [106](basic-2-06-input-1024x720.png) | 예제 2 · 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [107](basic-2-07-result-1024x720.png) | 예제 2 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [108](basic-2-08-explain-step01-1024x720.png) | 예제 2 · 계산 설명 · 단계 1 실질 유효폭 |
| [109](basic-2-09-explain-step02-1024x720.png) | 예제 2 · 계산 설명 · 단계 2 통행속도비 |
| [110](basic-2-10-error-field-1024x720.png) | 예제 2 · 오류 조건 · 도로 폭 −1 |
| [111](basic-2-11-error-dialog-1024x720.png) | 예제 2 · 입력 오류 안내 · 도로 폭 −1 |
| [112](basic-2-12-error-inline-1024x720.png) | 예제 2 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [113](basic-2-13-save-dialog-1024x720.png) | 예제 2 · 입력 수정 후 닫기 · 저장 확인 |
| [114](basic-3-01-input-1024x720.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [115](basic-3-02-details-closed-1024x720.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [116](basic-3-03-details-open-1024x720.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [117](basic-3-04-details-closed-1024x720.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [118](basic-3-05-details-open-1024x720.png) | 예제 3 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [119](basic-3-06-input-1024x720.png) | 예제 3 · 편람 예제 입력 › 입력 › 방향별 교통량 · 상단 |
| [120](basic-3-07-result-1024x720.png) | 예제 3 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [121](basic-3-08-explain-step01-1024x720.png) | 예제 3 · 계산 설명 · 단계 1 실질 유효폭 |
| [122](basic-3-09-explain-step02-1024x720.png) | 예제 3 · 계산 설명 · 단계 2 통행속도비 |
| [123](basic-3-10-error-field-1024x720.png) | 예제 3 · 오류 조건 · 도로 폭 −1 |
| [124](basic-3-11-error-dialog-1024x720.png) | 예제 3 · 입력 오류 안내 · 도로 폭 −1 |
| [125](basic-3-12-error-inline-1024x720.png) | 예제 3 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0 이상의 값을 입력하세요. |
| [126](basic-3-13-save-dialog-1024x720.png) | 예제 3 · 입력 수정 후 닫기 · 저장 확인 |
| [127](signal-4-01-input-1024x720.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [128](signal-4-02-details-closed-1024x720.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [129](signal-4-03-details-open-1024x720.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [130](signal-4-04-input-scroll-1024x720.png) | 예제 4 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 125px |
| [131](signal-4-05-input-1024x720.png) | 예제 4 · 편람 예제 입력 › 입력 › 교차로 신호조건 · 상단 |
| [132](signal-4-06-result-1024x720.png) | 예제 4 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [133](signal-4-07-explain-step01-1024x720.png) | 예제 4 · 계산 설명 · 단계 1 교차로 1 용량 |
| [134](signal-4-08-explain-step02-1024x720.png) | 예제 4 · 계산 설명 · 단계 2 교차로 1 제어지체 |
| [135](signal-4-09-error-field-1024x720.png) | 예제 4 · 오류 조건 · 도로 폭 −1 |
| [136](signal-4-10-error-dialog-1024x720.png) | 예제 4 · 입력 오류 안내 · 도로 폭 −1 |
| [137](signal-4-11-error-inline-1024x720.png) | 예제 4 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [138](signal-4-12-save-dialog-1024x720.png) | 예제 4 · 입력 수정 후 닫기 · 저장 확인 |
| [139](signal-5-01-input-1024x720.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [140](signal-5-02-details-closed-1024x720.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [141](signal-5-03-details-open-1024x720.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [142](signal-5-04-input-scroll-1024x720.png) | 예제 5 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 125px |
| [143](signal-5-05-input-1024x720.png) | 예제 5 · 편람 예제 입력 › 입력 › 교차로 신호조건 · 상단 |
| [144](signal-5-06-result-1024x720.png) | 예제 5 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [145](signal-5-07-explain-step01-1024x720.png) | 예제 5 · 계산 설명 · 단계 1 교차로 1 유효녹색 |
| [146](signal-5-08-explain-step02-1024x720.png) | 예제 5 · 계산 설명 · 단계 2 교차로 1 용량 |
| [147](signal-5-09-explain-step03-1024x720.png) | 예제 5 · 계산 설명 · 단계 3 교차로 1 제어지체 |
| [148](signal-5-10-error-field-1024x720.png) | 예제 5 · 오류 조건 · 도로 폭 −1 |
| [149](signal-5-11-error-dialog-1024x720.png) | 예제 5 · 입력 오류 안내 · 도로 폭 −1 |
| [150](signal-5-12-error-inline-1024x720.png) | 예제 5 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [151](signal-5-13-save-dialog-1024x720.png) | 예제 5 · 입력 수정 후 닫기 · 저장 확인 |
| [152](urban-6-01-input-1024x720.png) | 예제 6 · 편람 예제 입력 › 입력 › 기본 조건 · 상단 |
| [153](urban-6-02-details-closed-1024x720.png) | 예제 6 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 |
| [154](urban-6-03-details-open-1024x720.png) | 예제 6 · 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 |
| [155](urban-6-04-input-scroll-1024x720.png) | 예제 6 · 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 125px |
| [156](urban-6-05-input-1024x720.png) | 예제 6 · 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 상단 |
| [157](urban-6-06-input-scroll-1024x720.png) | 예제 6 · 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 세로 스크롤 217px |
| [158](urban-6-07-input-scroll-1024x720.png) | 예제 6 · 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 세로 스크롤 233px |
| [159](urban-6-08-input-rows-1024x720.png) | 예제 6 · 편람 예제 입력 › 입력 › 도시가로 부분 구간 · 신호 유형 표 2행부터 |
| [160](urban-6-09-result-1024x720.png) | 예제 6 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [161](urban-6-10-result-rows-1024x720.png) | 예제 6 · 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 10행부터 |
| [162](urban-6-11-explain-step01-1024x720.png) | 예제 6 · 계산 설명 · 단계 1 교차로 1 용량 |
| [163](urban-6-12-explain-step02-1024x720.png) | 예제 6 · 계산 설명 · 단계 2 교차로 1 제어지체 |
| [164](urban-6-13-explain-step03-1024x720.png) | 예제 6 · 계산 설명 · 단계 3 교차로 2 용량 |
| [165](urban-6-14-explain-step04-1024x720.png) | 예제 6 · 계산 설명 · 단계 4 교차로 2 제어지체 |
| [166](urban-6-15-explain-step05-1024x720.png) | 예제 6 · 계산 설명 · 단계 5 교차로 3 용량 |
| [167](urban-6-16-explain-step06-1024x720.png) | 예제 6 · 계산 설명 · 단계 6 교차로 3 제어지체 |
| [168](urban-6-17-explain-step07-1024x720.png) | 예제 6 · 계산 설명 · 단계 7 평균 통행속도 |
| [169](urban-6-18-error-field-1024x720.png) | 예제 6 · 오류 조건 · 도로 폭 −1 |
| [170](urban-6-19-error-dialog-1024x720.png) | 예제 6 · 입력 오류 안내 · 도로 폭 −1 |
| [171](urban-6-20-error-inline-1024x720.png) | 예제 6 · 오류 확인 후 입력 위치 · 자전거도로 폭에 0~3.5 m를 입력하세요. |
| [172](urban-6-21-save-dialog-1024x720.png) | 예제 6 · 입력 수정 후 닫기 · 저장 확인 |

## 계산서 페이지 · Linux 렌더

| 순번 | 예제와 결과 쪽 |
| --- | --- |
| [01](basic-1-report-excel-page01-1280x800.png) | 예제 1 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](basic-1-report-excel-page02-1280x800.png) | 예제 1 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [03](basic-1-report-pdf-page01-1280x800.png) | 예제 1 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [04](basic-1-report-pdf-page02-1280x800.png) | 예제 1 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [05](basic-2-report-excel-page01-1280x800.png) | 예제 2 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](basic-2-report-excel-page02-1280x800.png) | 예제 2 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [07](basic-2-report-pdf-page01-1280x800.png) | 예제 2 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [08](basic-2-report-pdf-page02-1280x800.png) | 예제 2 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [09](basic-3-report-excel-page01-1280x800.png) | 예제 3 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [10](basic-3-report-excel-page02-1280x800.png) | 예제 3 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [11](basic-3-report-pdf-page01-1280x800.png) | 예제 3 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [12](basic-3-report-pdf-page02-1280x800.png) | 예제 3 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [13](signal-4-report-excel-page01-1280x800.png) | 예제 4 · report-excel 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [14](signal-4-report-pdf-page01-1280x800.png) | 예제 4 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [15](signal-5-report-excel-page01-1280x800.png) | 예제 5 · report-excel 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [16](signal-5-report-pdf-page01-1280x800.png) | 예제 5 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [17](urban-6-report-excel-page01-1280x800.png) | 예제 6 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [18](urban-6-report-excel-page02-1280x800.png) | 예제 6 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [19](urban-6-report-pdf-page01-1280x800.png) | 예제 6 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [20](urban-6-report-pdf-page02-1280x800.png) | 예제 6 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [01](basic-1-report-excel-page01-1280x800.png) | 예제 1 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](basic-1-report-excel-page02-1280x800.png) | 예제 1 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [03](basic-1-report-pdf-page01-1280x800.png) | 예제 1 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [04](basic-1-report-pdf-page02-1280x800.png) | 예제 1 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [05](basic-2-report-excel-page01-1280x800.png) | 예제 2 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](basic-2-report-excel-page02-1280x800.png) | 예제 2 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [07](basic-2-report-pdf-page01-1280x800.png) | 예제 2 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [08](basic-2-report-pdf-page02-1280x800.png) | 예제 2 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [09](basic-3-report-excel-page01-1280x800.png) | 예제 3 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [10](basic-3-report-excel-page02-1280x800.png) | 예제 3 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [11](basic-3-report-pdf-page01-1280x800.png) | 예제 3 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [12](basic-3-report-pdf-page02-1280x800.png) | 예제 3 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [13](signal-4-report-excel-page01-1280x800.png) | 예제 4 · report-excel 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [14](signal-4-report-pdf-page01-1280x800.png) | 예제 4 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [15](signal-5-report-excel-page01-1280x800.png) | 예제 5 · report-excel 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [16](signal-5-report-pdf-page01-1280x800.png) | 예제 5 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [17](urban-6-report-excel-page01-1280x800.png) | 예제 6 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [18](urban-6-report-excel-page02-1280x800.png) | 예제 6 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [19](urban-6-report-pdf-page01-1280x800.png) | 예제 6 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [20](urban-6-report-pdf-page02-1280x800.png) | 예제 6 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
