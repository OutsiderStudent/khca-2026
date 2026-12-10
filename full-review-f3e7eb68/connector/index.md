# 연결로 접속부

## Claude 검토 체크포인트

- 접속 종류와 본선 차로 변경
- 고속도로 간 접속부 입력
- 용량 검토의 판정 열
- 가속차로 길이와 표시 단위
- 좁은 결과 표의 가로 폭

## 캡처

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [화면 01](dropdown-14-1280x800.png) | 메뉴 또는 입력 목록을 펼쳤습니다. 너비와 항목을 확인합니다. |
| [화면 02](input-13-1280x800.png) | 연결로 접속부 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 03](input-51-1024x720.png) | 연결로 접속부 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 04](result-15-1280x800.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |
| [화면 05](result-52-1024x720.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |

## 모드별 Windows CI 캡처

| 순번 | 예제·화면과 확인할 것 |
| --- | --- |
| [01](common-01-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 상단 |
| [02](common-02-blank-scroll-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 446px |
| [03](common-03-blank-scroll-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 517px |
| [04](diverge-01-input-1280x800.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 상단 |
| [05](diverge-02-details-closed-1280x800.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [06](diverge-03-details-open-1280x800.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [07](diverge-04-details-closed-1280x800.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [08](diverge-05-details-open-1280x800.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [09](diverge-06-input-scroll-1280x800.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세로 스크롤 446px |
| [10](diverge-07-input-scroll-1280x800.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세로 스크롤 606px |
| [11](diverge-08-result-1280x800.png) | 예제 1 · 연속 구간 분류부 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [12](diverge-09-result-scroll-1280x800.png) | 예제 1 · 연속 구간 분류부 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 85px |
| [13](diverge-10-explain-step01-1280x800.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 1 보정 교통량 |
| [14](diverge-11-explain-step02-1280x800.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 2 분류 직전 본선 용량 검토 |
| [15](diverge-12-explain-step03-1280x800.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 3 분류 직후 본선 용량 검토 |
| [16](diverge-13-explain-step04-1280x800.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 4 분류 영향권 용량 검토 |
| [17](diverge-14-explain-step05-1280x800.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 5 유출 연결로 용량 검토 |
| [18](diverge-15-explain-step06-1280x800.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 6 영향권 교통량 |
| [19](diverge-16-explain-step07-1280x800.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 7 밀도와 서비스수준 |
| [20](diverge-17-error-field-1280x800.png) | 예제 1 · 연속 구간 분류부 · 오류 조건 · PHF 0 |
| [21](diverge-18-error-dialog-1280x800.png) | 예제 1 · 연속 구간 분류부 · 입력 오류 안내 · PHF 0 |
| [22](diverge-19-error-inline-1280x800.png) | 예제 1 · 연속 구간 분류부 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [23](diverge-20-save-dialog-1280x800.png) | 예제 1 · 연속 구간 분류부 · 입력 수정 후 닫기 · 저장 확인 |
| [24](merge-01-input-1280x800.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 상단 |
| [25](merge-02-details-closed-1280x800.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [26](merge-03-details-open-1280x800.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [27](merge-04-details-closed-1280x800.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [28](merge-05-details-open-1280x800.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [29](merge-06-input-scroll-1280x800.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [30](merge-07-input-scroll-1280x800.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세로 스크롤 638px |
| [31](merge-08-result-1280x800.png) | 예제 2 · 연속 구간 합류부 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [32](merge-09-result-scroll-1280x800.png) | 예제 2 · 연속 구간 합류부 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 87px |
| [33](merge-10-explain-step01-1280x800.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 1 보정 교통량 |
| [34](merge-11-explain-step02-1280x800.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 2 합류 직후 본선 용량 검토 |
| [35](merge-12-explain-step03-1280x800.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 3 합류 영향권 용량 검토 |
| [36](merge-13-explain-step04-1280x800.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 4 유입 연결로 용량 검토 |
| [37](merge-14-explain-step05-1280x800.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 5 영향권 교통량 |
| [38](merge-15-explain-step06-1280x800.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 6 밀도와 서비스수준 |
| [39](merge-16-error-field-1280x800.png) | 예제 2 · 연속 구간 합류부 · 오류 조건 · PHF 0 |
| [40](merge-17-error-dialog-1280x800.png) | 예제 2 · 연속 구간 합류부 · 입력 오류 안내 · PHF 0 |
| [41](merge-18-error-inline-1280x800.png) | 예제 2 · 연속 구간 합류부 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [42](merge-19-save-dialog-1280x800.png) | 예제 2 · 연속 구간 합류부 · 입력 수정 후 닫기 · 저장 확인 |
| [43](independent-merge-01-input-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 상단 |
| [44](independent-merge-02-details-closed-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [45](independent-merge-03-details-open-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [46](independent-merge-04-details-closed-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [47](independent-merge-05-details-open-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [48](independent-merge-06-input-scroll-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [49](independent-merge-07-input-scroll-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세로 스크롤 549px |
| [50](independent-merge-08-result-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [51](independent-merge-09-result-scroll-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 27px |
| [52](independent-merge-10-explain-step01-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 1 보정 교통량 |
| [53](independent-merge-11-explain-step02-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 2 합류 직후 본선 용량 검토 |
| [54](independent-merge-12-explain-step03-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 3 합류 영향권 용량 검토 |
| [55](independent-merge-13-explain-step04-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 4 유입 연결로 용량 검토 |
| [56](independent-merge-14-explain-step05-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 5 영향권 교통량 |
| [57](independent-merge-15-explain-step06-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 6 밀도와 서비스수준 |
| [58](independent-merge-16-error-field-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 오류 조건 · PHF 0 |
| [59](independent-merge-17-error-dialog-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 입력 오류 안내 · PHF 0 |
| [60](independent-merge-18-error-inline-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [61](independent-merge-19-save-dialog-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · 입력 수정 후 닫기 · 저장 확인 |
| [62](independent-diverge-01-input-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 상단 |
| [63](independent-diverge-02-details-closed-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [64](independent-diverge-03-details-open-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [65](independent-diverge-04-details-closed-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [66](independent-diverge-05-details-open-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [67](independent-diverge-06-input-scroll-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [68](independent-diverge-07-input-scroll-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세로 스크롤 549px |
| [69](independent-diverge-08-result-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [70](independent-diverge-09-result-scroll-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 57px |
| [71](independent-diverge-10-explain-step01-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 1 보정 교통량 |
| [72](independent-diverge-11-explain-step02-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 2 분류 직전 본선 용량 검토 |
| [73](independent-diverge-12-explain-step03-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 3 분류 직후 본선 용량 검토 |
| [74](independent-diverge-13-explain-step04-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 4 분류 영향권 용량 검토 |
| [75](independent-diverge-14-explain-step05-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 5 유출 연결로 용량 검토 |
| [76](independent-diverge-15-explain-step06-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 6 영향권 교통량 |
| [77](independent-diverge-16-explain-step07-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 7 밀도와 서비스수준 |
| [78](independent-diverge-17-error-field-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 오류 조건 · PHF 0 |
| [79](independent-diverge-18-error-dialog-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 입력 오류 안내 · PHF 0 |
| [80](independent-diverge-19-error-inline-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [81](independent-diverge-20-save-dialog-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · 입력 수정 후 닫기 · 저장 확인 |
| [82](acceleration-design-01-input-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 상단 |
| [83](acceleration-design-02-details-closed-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [84](acceleration-design-03-details-open-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [85](acceleration-design-04-details-closed-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [86](acceleration-design-05-details-open-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [87](acceleration-design-06-input-scroll-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [88](acceleration-design-07-input-scroll-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세로 스크롤 638px |
| [89](acceleration-design-08-result-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [90](acceleration-design-09-result-scroll-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 219px |
| [91](acceleration-design-10-explain-step01-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 1 보정 교통량 |
| [92](acceleration-design-11-explain-step02-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 2 합류 직후 본선 용량 검토 |
| [93](acceleration-design-12-explain-step03-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 3 합류 영향권 용량 검토 |
| [94](acceleration-design-13-explain-step04-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 4 유입 연결로 용량 검토 |
| [95](acceleration-design-14-explain-step05-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 5 영향권 교통량 |
| [96](acceleration-design-15-explain-step06-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 6 밀도와 서비스수준 |
| [97](acceleration-design-16-explain-step07-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 7 가속차로 길이 검토 |
| [98](acceleration-design-17-error-field-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 오류 조건 · PHF 0 |
| [99](acceleration-design-18-error-dialog-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 입력 오류 안내 · PHF 0 |
| [100](acceleration-design-19-error-inline-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [101](acceleration-design-20-save-dialog-1280x800.png) | 예제 5 · 가속차로 길이 설계 · 입력 수정 후 닫기 · 저장 확인 |
| [102](common-01-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 상단 |
| [103](common-02-blank-scroll-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 334px |
| [104](common-03-blank-scroll-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 629px |
| [105](diverge-01-input-1024x720.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 상단 |
| [106](diverge-02-details-closed-1024x720.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [107](diverge-03-details-open-1024x720.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [108](diverge-04-details-closed-1024x720.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [109](diverge-05-details-open-1024x720.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [110](diverge-06-input-scroll-1024x720.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [111](diverge-07-input-scroll-1024x720.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [112](diverge-08-input-scroll-1024x720.png) | 예제 1 · 연속 구간 분류부 · 편람 예제 입력 › 입력 · 세로 스크롤 718px |
| [113](diverge-09-result-1024x720.png) | 예제 1 · 연속 구간 분류부 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [114](diverge-10-result-scroll-1024x720.png) | 예제 1 · 연속 구간 분류부 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 197px |
| [115](diverge-11-explain-step01-1024x720.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 1 보정 교통량 |
| [116](diverge-12-explain-step02-1024x720.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 2 분류 직전 본선 용량 검토 |
| [117](diverge-13-explain-step03-1024x720.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 3 분류 직후 본선 용량 검토 |
| [118](diverge-14-explain-step04-1024x720.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 4 분류 영향권 용량 검토 |
| [119](diverge-15-explain-step05-1024x720.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 5 유출 연결로 용량 검토 |
| [120](diverge-16-explain-step06-1024x720.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 6 영향권 교통량 |
| [121](diverge-17-explain-step07-1024x720.png) | 예제 1 · 연속 구간 분류부 · 계산 설명 · 단계 7 밀도와 서비스수준 |
| [122](diverge-18-error-field-1024x720.png) | 예제 1 · 연속 구간 분류부 · 오류 조건 · PHF 0 |
| [123](diverge-19-error-dialog-1024x720.png) | 예제 1 · 연속 구간 분류부 · 입력 오류 안내 · PHF 0 |
| [124](diverge-20-error-inline-1024x720.png) | 예제 1 · 연속 구간 분류부 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [125](diverge-21-save-dialog-1024x720.png) | 예제 1 · 연속 구간 분류부 · 입력 수정 후 닫기 · 저장 확인 |
| [126](merge-01-input-1024x720.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 상단 |
| [127](merge-02-details-closed-1024x720.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [128](merge-03-details-open-1024x720.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [129](merge-04-details-closed-1024x720.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [130](merge-05-details-open-1024x720.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [131](merge-06-input-scroll-1024x720.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [132](merge-07-input-scroll-1024x720.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [133](merge-08-input-scroll-1024x720.png) | 예제 2 · 연속 구간 합류부 · 편람 예제 입력 › 입력 · 세로 스크롤 718px |
| [134](merge-09-result-1024x720.png) | 예제 2 · 연속 구간 합류부 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [135](merge-10-result-scroll-1024x720.png) | 예제 2 · 연속 구간 합류부 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 167px |
| [136](merge-11-explain-step01-1024x720.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 1 보정 교통량 |
| [137](merge-12-explain-step02-1024x720.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 2 합류 직후 본선 용량 검토 |
| [138](merge-13-explain-step03-1024x720.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 3 합류 영향권 용량 검토 |
| [139](merge-14-explain-step04-1024x720.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 4 유입 연결로 용량 검토 |
| [140](merge-15-explain-step05-1024x720.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 5 영향권 교통량 |
| [141](merge-16-explain-step06-1024x720.png) | 예제 2 · 연속 구간 합류부 · 계산 설명 · 단계 6 밀도와 서비스수준 |
| [142](merge-17-error-field-1024x720.png) | 예제 2 · 연속 구간 합류부 · 오류 조건 · PHF 0 |
| [143](merge-18-error-dialog-1024x720.png) | 예제 2 · 연속 구간 합류부 · 입력 오류 안내 · PHF 0 |
| [144](merge-19-error-inline-1024x720.png) | 예제 2 · 연속 구간 합류부 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [145](merge-20-save-dialog-1024x720.png) | 예제 2 · 연속 구간 합류부 · 입력 수정 후 닫기 · 저장 확인 |
| [146](independent-merge-01-input-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 상단 |
| [147](independent-merge-02-details-closed-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [148](independent-merge-03-details-open-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [149](independent-merge-04-details-closed-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [150](independent-merge-05-details-open-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [151](independent-merge-06-input-scroll-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [152](independent-merge-07-input-scroll-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 편람 예제 입력 › 입력 · 세로 스크롤 629px |
| [153](independent-merge-08-result-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [154](independent-merge-09-result-scroll-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 107px |
| [155](independent-merge-10-explain-step01-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 1 보정 교통량 |
| [156](independent-merge-11-explain-step02-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 2 합류 직후 본선 용량 검토 |
| [157](independent-merge-12-explain-step03-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 3 합류 영향권 용량 검토 |
| [158](independent-merge-13-explain-step04-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 4 유입 연결로 용량 검토 |
| [159](independent-merge-14-explain-step05-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 5 영향권 교통량 |
| [160](independent-merge-15-explain-step06-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 계산 설명 · 단계 6 밀도와 서비스수준 |
| [161](independent-merge-16-error-field-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 오류 조건 · PHF 0 |
| [162](independent-merge-17-error-dialog-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 입력 오류 안내 · PHF 0 |
| [163](independent-merge-18-error-inline-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [164](independent-merge-19-save-dialog-1024x720.png) | 예제 3 · 본선 2차로 독립 합류부 · 입력 수정 후 닫기 · 저장 확인 |
| [165](independent-diverge-01-input-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 상단 |
| [166](independent-diverge-02-details-closed-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [167](independent-diverge-03-details-open-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [168](independent-diverge-04-details-closed-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [169](independent-diverge-05-details-open-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [170](independent-diverge-06-input-scroll-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [171](independent-diverge-07-input-scroll-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 편람 예제 입력 › 입력 · 세로 스크롤 629px |
| [172](independent-diverge-08-result-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [173](independent-diverge-09-result-scroll-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 137px |
| [174](independent-diverge-10-explain-step01-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 1 보정 교통량 |
| [175](independent-diverge-11-explain-step02-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 2 분류 직전 본선 용량 검토 |
| [176](independent-diverge-12-explain-step03-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 3 분류 직후 본선 용량 검토 |
| [177](independent-diverge-13-explain-step04-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 4 분류 영향권 용량 검토 |
| [178](independent-diverge-14-explain-step05-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 5 유출 연결로 용량 검토 |
| [179](independent-diverge-15-explain-step06-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 6 영향권 교통량 |
| [180](independent-diverge-16-explain-step07-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 계산 설명 · 단계 7 밀도와 서비스수준 |
| [181](independent-diverge-17-error-field-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 오류 조건 · PHF 0 |
| [182](independent-diverge-18-error-dialog-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 입력 오류 안내 · PHF 0 |
| [183](independent-diverge-19-error-inline-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [184](independent-diverge-20-save-dialog-1024x720.png) | 예제 4 · 본선 4차로 독립 분류부 · 입력 수정 후 닫기 · 저장 확인 |
| [185](acceleration-design-01-input-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 상단 |
| [186](acceleration-design-02-details-closed-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [187](acceleration-design-03-details-open-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [188](acceleration-design-04-details-closed-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [189](acceleration-design-05-details-open-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [190](acceleration-design-06-input-scroll-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [191](acceleration-design-07-input-scroll-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세로 스크롤 668px |
| [192](acceleration-design-08-input-scroll-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 편람 예제 입력 › 입력 · 세로 스크롤 718px |
| [193](acceleration-design-09-result-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [194](acceleration-design-10-result-scroll-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 143px |
| [195](acceleration-design-11-result-scroll-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 286px |
| [196](acceleration-design-12-result-scroll-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 299px |
| [197](acceleration-design-13-explain-step01-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 1 보정 교통량 |
| [198](acceleration-design-14-explain-step02-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 2 합류 직후 본선 용량 검토 |
| [199](acceleration-design-15-explain-step03-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 3 합류 영향권 용량 검토 |
| [200](acceleration-design-16-explain-step04-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 4 유입 연결로 용량 검토 |
| [201](acceleration-design-17-explain-step05-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 5 영향권 교통량 |
| [202](acceleration-design-18-explain-step06-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 6 밀도와 서비스수준 |
| [203](acceleration-design-19-explain-step07-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 계산 설명 · 단계 7 가속차로 길이 검토 |
| [204](acceleration-design-20-error-field-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 오류 조건 · PHF 0 |
| [205](acceleration-design-21-error-dialog-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 입력 오류 안내 · PHF 0 |
| [206](acceleration-design-22-error-inline-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [207](acceleration-design-23-save-dialog-1024x720.png) | 예제 5 · 가속차로 길이 설계 · 입력 수정 후 닫기 · 저장 확인 |

## 계산서 페이지 · Linux 렌더

| 순번 | 예제와 결과 쪽 |
| --- | --- |
| [01](diverge-report-excel-page01-1280x800.png) | 예제 1 · 연속 구간 분류부 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](diverge-report-excel-page02-1280x800.png) | 예제 1 · 연속 구간 분류부 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [03](diverge-report-pdf-page01-1280x800.png) | 예제 1 · 연속 구간 분류부 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [04](diverge-report-pdf-page02-1280x800.png) | 예제 1 · 연속 구간 분류부 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [05](merge-report-excel-page01-1280x800.png) | 예제 2 · 연속 구간 합류부 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](merge-report-excel-page02-1280x800.png) | 예제 2 · 연속 구간 합류부 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [07](merge-report-pdf-page01-1280x800.png) | 예제 2 · 연속 구간 합류부 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [08](merge-report-pdf-page02-1280x800.png) | 예제 2 · 연속 구간 합류부 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [09](independent-merge-report-excel-page01-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [10](independent-merge-report-excel-page02-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [11](independent-merge-report-pdf-page01-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [12](independent-merge-report-pdf-page02-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [13](independent-diverge-report-excel-page01-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [14](independent-diverge-report-excel-page02-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [15](independent-diverge-report-pdf-page01-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [16](independent-diverge-report-pdf-page02-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [17](acceleration-design-report-excel-page01-1280x800.png) | 예제 5 · 가속차로 길이 설계 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [18](acceleration-design-report-excel-page02-1280x800.png) | 예제 5 · 가속차로 길이 설계 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [19](acceleration-design-report-pdf-page01-1280x800.png) | 예제 5 · 가속차로 길이 설계 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [20](acceleration-design-report-pdf-page02-1280x800.png) | 예제 5 · 가속차로 길이 설계 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [01](diverge-report-excel-page01-1280x800.png) | 예제 1 · 연속 구간 분류부 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](diverge-report-excel-page02-1280x800.png) | 예제 1 · 연속 구간 분류부 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [03](diverge-report-pdf-page01-1280x800.png) | 예제 1 · 연속 구간 분류부 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [04](diverge-report-pdf-page02-1280x800.png) | 예제 1 · 연속 구간 분류부 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [05](merge-report-excel-page01-1280x800.png) | 예제 2 · 연속 구간 합류부 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](merge-report-excel-page02-1280x800.png) | 예제 2 · 연속 구간 합류부 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [07](merge-report-pdf-page01-1280x800.png) | 예제 2 · 연속 구간 합류부 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [08](merge-report-pdf-page02-1280x800.png) | 예제 2 · 연속 구간 합류부 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [09](independent-merge-report-excel-page01-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [10](independent-merge-report-excel-page02-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [11](independent-merge-report-pdf-page01-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [12](independent-merge-report-pdf-page02-1280x800.png) | 예제 3 · 본선 2차로 독립 합류부 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [13](independent-diverge-report-excel-page01-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [14](independent-diverge-report-excel-page02-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [15](independent-diverge-report-pdf-page01-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [16](independent-diverge-report-pdf-page02-1280x800.png) | 예제 4 · 본선 4차로 독립 분류부 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [17](acceleration-design-report-excel-page01-1280x800.png) | 예제 5 · 가속차로 길이 설계 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [18](acceleration-design-report-excel-page02-1280x800.png) | 예제 5 · 가속차로 길이 설계 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [19](acceleration-design-report-pdf-page01-1280x800.png) | 예제 5 · 가속차로 길이 설계 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [20](acceleration-design-report-pdf-page02-1280x800.png) | 예제 5 · 가속차로 길이 설계 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
