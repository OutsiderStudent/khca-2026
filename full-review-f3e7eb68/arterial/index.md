# 도시부 간선도로

## Claude 검토 체크포인트

- 다른 이름으로 저장과 제목
- 소구간 길이와 제한속도
- 시간 표와 평균 통행속도
- LOS 기준의 F 표기
- 표본 수의 해당 없음

## 캡처

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [화면 01](dropdown-29-1280x800.png) | 메뉴 또는 입력 목록을 펼쳤습니다. 너비와 항목을 확인합니다. |
| [화면 02](input-28-1280x800.png) | 도시부 간선도로 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 03](input-61-1024x720.png) | 도시부 간선도로 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 04](result-30-1280x800.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |
| [화면 05](result-62-1024x720.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |

## 모드별 Windows CI 캡처

| 순번 | 예제·화면과 확인할 것 |
| --- | --- |
| [01](common-01-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 소구간·신호 · 상단 |
| [02](common-02-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 통행 조사자료 · 상단 |
| [03](travel-time-01-input-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [04](travel-time-02-details-closed-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 |
| [05](travel-time-03-details-open-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [06](travel-time-04-details-closed-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [07](travel-time-05-details-open-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [08](travel-time-06-input-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 통행 조사자료 · 상단 |
| [09](travel-time-07-result-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [10](travel-time-08-explain-step01-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 계산 설명 · 단계 1 평균 통행시간 |
| [11](travel-time-09-explain-step02-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 계산 설명 · 단계 2 평균 통행속도 |
| [12](travel-time-10-explain-step03-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 계산 설명 · 단계 3 서비스수준 |
| [13](travel-time-11-error-field-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 오류 조건 · 첫 소구간 길이 누락 |
| [14](travel-time-12-error-dialog-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 입력 오류 안내 · 첫 소구간 길이 누락 |
| [15](travel-time-13-error-inline-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [16](travel-time-14-save-dialog-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · 입력 수정 후 닫기 · 저장 확인 |
| [17](approach-delay-01-input-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [18](approach-delay-02-details-closed-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 |
| [19](approach-delay-03-details-open-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [20](approach-delay-04-details-closed-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [21](approach-delay-05-details-open-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [22](approach-delay-06-result-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [23](approach-delay-07-explain-step01-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 계산 설명 · 단계 1 평균 통행시간 |
| [24](approach-delay-08-explain-step02-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 계산 설명 · 단계 2 평균 통행속도 |
| [25](approach-delay-09-explain-step03-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 계산 설명 · 단계 3 서비스수준 |
| [26](approach-delay-10-error-field-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 오류 조건 · 첫 소구간 길이 누락 |
| [27](approach-delay-11-error-dialog-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 입력 오류 안내 · 첫 소구간 길이 누락 |
| [28](approach-delay-12-error-inline-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [29](approach-delay-13-save-dialog-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · 입력 수정 후 닫기 · 저장 확인 |
| [30](grade-separation-01-input-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [31](grade-separation-02-details-closed-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 |
| [32](grade-separation-03-details-open-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [33](grade-separation-04-details-closed-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [34](grade-separation-05-details-open-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [35](grade-separation-06-result-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [36](grade-separation-07-explain-step01-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 계산 설명 · 단계 1 평균 통행시간 |
| [37](grade-separation-08-explain-step02-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 계산 설명 · 단계 2 평균 통행속도 |
| [38](grade-separation-09-explain-step03-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 계산 설명 · 단계 3 서비스수준 |
| [39](grade-separation-10-error-field-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 오류 조건 · 첫 소구간 길이 누락 |
| [40](grade-separation-11-error-dialog-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 입력 오류 안내 · 첫 소구간 길이 누락 |
| [41](grade-separation-12-error-inline-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [42](grade-separation-13-save-dialog-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · 입력 수정 후 닫기 · 저장 확인 |
| [43](variable-threshold-01-input-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [44](variable-threshold-02-details-closed-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 |
| [45](variable-threshold-03-details-open-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [46](variable-threshold-04-details-closed-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [47](variable-threshold-05-details-open-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [48](variable-threshold-06-input-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 통행 조사자료 · 상단 |
| [49](variable-threshold-07-result-special-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [50](variable-threshold-08-explain-step01-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 계산 설명 · 단계 1 평균 통행시간 |
| [51](variable-threshold-09-explain-step02-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 계산 설명 · 단계 2 평균 통행속도 |
| [52](variable-threshold-10-explain-step03-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 계산 설명 · 단계 3 서비스수준 |
| [53](variable-threshold-11-error-field-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 오류 조건 · 첫 소구간 길이 누락 |
| [54](variable-threshold-12-error-dialog-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 입력 오류 안내 · 첫 소구간 길이 누락 |
| [55](variable-threshold-13-error-inline-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [56](variable-threshold-14-save-dialog-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 입력 수정 후 닫기 · 저장 확인 |
| [57](common-01-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 소구간·신호 · 상단 |
| [58](common-02-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 통행 조사자료 · 상단 |
| [59](travel-time-01-input-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [60](travel-time-02-details-closed-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 |
| [61](travel-time-03-details-open-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [62](travel-time-04-details-closed-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [63](travel-time-05-details-open-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [64](travel-time-06-input-rows-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 소구간·신호 · 시점 표 3행부터 |
| [65](travel-time-07-input-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 편람 예제 입력 › 입력 › 통행 조사자료 · 상단 |
| [66](travel-time-08-result-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [67](travel-time-09-result-rows-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 결과 요약·표·사이드바(공간이 있는 창) · 소구간 표 4행부터 |
| [68](travel-time-10-result-rows-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 결과 요약·표·사이드바(공간이 있는 창) · 서비스수준 표 4행부터 |
| [69](travel-time-11-explain-step01-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 계산 설명 · 단계 1 평균 통행시간 |
| [70](travel-time-12-explain-step02-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 계산 설명 · 단계 2 평균 통행속도 |
| [71](travel-time-13-explain-step03-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 계산 설명 · 단계 3 서비스수준 |
| [72](travel-time-14-error-field-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 오류 조건 · 첫 소구간 길이 누락 |
| [73](travel-time-15-error-dialog-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 입력 오류 안내 · 첫 소구간 길이 누락 |
| [74](travel-time-16-error-inline-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [75](travel-time-17-save-dialog-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · 입력 수정 후 닫기 · 저장 확인 |
| [76](approach-delay-01-input-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [77](approach-delay-02-details-closed-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 |
| [78](approach-delay-03-details-open-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [79](approach-delay-04-details-closed-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [80](approach-delay-05-details-open-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [81](approach-delay-06-input-rows-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 편람 예제 입력 › 입력 › 소구간·신호 · 시점 표 3행부터 |
| [82](approach-delay-07-result-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [83](approach-delay-08-result-rows-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 결과 요약·표·사이드바(공간이 있는 창) · 서비스수준 표 4행부터 |
| [84](approach-delay-09-explain-step01-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 계산 설명 · 단계 1 평균 통행시간 |
| [85](approach-delay-10-explain-step02-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 계산 설명 · 단계 2 평균 통행속도 |
| [86](approach-delay-11-explain-step03-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 계산 설명 · 단계 3 서비스수준 |
| [87](approach-delay-12-error-field-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 오류 조건 · 첫 소구간 길이 누락 |
| [88](approach-delay-13-error-dialog-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 입력 오류 안내 · 첫 소구간 길이 누락 |
| [89](approach-delay-14-error-inline-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [90](approach-delay-15-save-dialog-1024x720.png) | 예제 2 · 교통신호 지체산정 결과 · 입력 수정 후 닫기 · 저장 확인 |
| [91](grade-separation-01-input-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [92](grade-separation-02-details-closed-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 |
| [93](grade-separation-03-details-open-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [94](grade-separation-04-details-closed-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [95](grade-separation-05-details-open-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [96](grade-separation-06-input-rows-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 편람 예제 입력 › 입력 › 소구간·신호 · 시점 표 3행부터 |
| [97](grade-separation-07-result-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [98](grade-separation-08-result-rows-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 결과 요약·표·사이드바(공간이 있는 창) · 서비스수준 표 4행부터 |
| [99](grade-separation-09-explain-step01-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 계산 설명 · 단계 1 평균 통행시간 |
| [100](grade-separation-10-explain-step02-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 계산 설명 · 단계 2 평균 통행속도 |
| [101](grade-separation-11-explain-step03-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 계산 설명 · 단계 3 서비스수준 |
| [102](grade-separation-12-error-field-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 오류 조건 · 첫 소구간 길이 누락 |
| [103](grade-separation-13-error-dialog-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 입력 오류 안내 · 첫 소구간 길이 누락 |
| [104](grade-separation-14-error-inline-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [105](grade-separation-15-save-dialog-1024x720.png) | 예제 3 · 신호교차로 입체화 후 · 입력 수정 후 닫기 · 저장 확인 |
| [106](variable-threshold-01-input-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 상단 |
| [107](variable-threshold-02-details-closed-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 접힘 |
| [108](variable-threshold-03-details-open-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 열 보기 펼침 |
| [109](variable-threshold-04-details-closed-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 접힘 |
| [110](variable-threshold-05-details-open-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 세부 조건 펼침 |
| [111](variable-threshold-06-input-rows-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 소구간·신호 · 시점 표 3행부터 |
| [112](variable-threshold-07-input-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 편람 예제 입력 › 입력 › 통행 조사자료 · 상단 |
| [113](variable-threshold-08-result-special-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [114](variable-threshold-09-result-special-rows-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 결과 요약·표·사이드바(공간이 있는 창) · 소구간 표 4행부터 |
| [115](variable-threshold-10-result-special-rows-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 결과 요약·표·사이드바(공간이 있는 창) · 서비스수준 표 4행부터 |
| [116](variable-threshold-11-explain-step01-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 계산 설명 · 단계 1 평균 통행시간 |
| [117](variable-threshold-12-explain-step02-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 계산 설명 · 단계 2 평균 통행속도 |
| [118](variable-threshold-13-explain-step03-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 계산 설명 · 단계 3 서비스수준 |
| [119](variable-threshold-14-error-field-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 오류 조건 · 첫 소구간 길이 누락 |
| [120](variable-threshold-15-error-dialog-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 입력 오류 안내 · 첫 소구간 길이 누락 |
| [121](variable-threshold-16-error-inline-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 오류 확인 후 입력 위치 · 1행의 길이 (m) 값을 입력하세요. |
| [122](variable-threshold-17-save-dialog-1024x720.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · 입력 수정 후 닫기 · 저장 확인 |

## 계산서 페이지 · Linux 렌더

| 순번 | 예제와 결과 쪽 |
| --- | --- |
| [01](travel-time-report-excel-page01-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](travel-time-report-excel-page02-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [03](travel-time-report-pdf-page01-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [04](travel-time-report-pdf-page02-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [05](approach-delay-report-excel-page01-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](approach-delay-report-excel-page02-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [07](approach-delay-report-pdf-page01-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [08](approach-delay-report-pdf-page02-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [09](grade-separation-report-excel-page01-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [10](grade-separation-report-excel-page02-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [11](grade-separation-report-pdf-page01-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [12](grade-separation-report-pdf-page02-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [13](variable-threshold-report-excel-page01-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · report-excel 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [14](variable-threshold-report-excel-page02-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · report-excel 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [15](variable-threshold-report-excel-page03-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · report-excel 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [16](variable-threshold-report-pdf-page01-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [17](variable-threshold-report-pdf-page02-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [01](travel-time-report-excel-page01-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](travel-time-report-excel-page02-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [03](travel-time-report-pdf-page01-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [04](travel-time-report-pdf-page02-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [05](approach-delay-report-excel-page01-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](approach-delay-report-excel-page02-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [07](approach-delay-report-pdf-page01-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [08](approach-delay-report-pdf-page02-1280x800.png) | 예제 2 · 교통신호 지체산정 결과 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [09](grade-separation-report-excel-page01-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [10](grade-separation-report-excel-page02-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [11](grade-separation-report-pdf-page01-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [12](grade-separation-report-pdf-page02-1280x800.png) | 예제 3 · 신호교차로 입체화 후 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [13](variable-threshold-report-excel-page01-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · report-excel 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [14](variable-threshold-report-excel-page02-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · report-excel 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [15](variable-threshold-report-excel-page03-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · report-excel 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [16](variable-threshold-report-pdf-page01-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [17](variable-threshold-report-pdf-page02-1280x800.png) | 예제 1 · 구간통행시간 조사자료 · C 하한 바로 위로 통행시간 조정 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
