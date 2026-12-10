# 대중교통

## Claude 검토 체크포인트

- 다른 이름으로 저장
- 노선·차량 조건의 세부 카드
- 정류장별 승하차 입력
- 차량·정류장 결과
- 좁은 창 계산 과정

## 캡처

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [화면 01](dropdown-34-1280x800.png) | 메뉴 또는 입력 목록을 펼쳤습니다. 너비와 항목을 확인합니다. |
| [화면 02](input-33-1280x800.png) | 대중교통 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 03](input-65-1024x720.png) | 대중교통 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 04](result-35-1280x800.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |
| [화면 05](result-66-1024x720.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |

## 모드별 Windows CI 캡처

| 순번 | 예제·화면과 확인할 것 |
| --- | --- |
| [01](common-01-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 노선·차량 조건 · 상단 |
| [02](common-02-blank-scroll-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 노선·차량 조건 · 세로 스크롤 97px |
| [03](common-03-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 정류장별 승·하차 · 상단 |
| [04](common-04-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 정차면 조건 · 상단 |
| [05](route-examples-1-6-01-input-1280x800.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 |
| [06](route-examples-1-6-02-input-scroll-1280x800.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 노선·차량 조건 · 세로 스크롤 97px |
| [07](route-examples-1-6-03-input-1280x800.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 |
| [08](route-examples-1-6-04-input-1280x800.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [09](route-examples-1-6-05-details-closed-1280x800.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [10](route-examples-1-6-06-details-open-1280x800.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [11](route-examples-1-6-07-details-closed-1280x800.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [12](route-examples-1-6-08-details-open-1280x800.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [13](route-examples-1-6-09-result-1280x800.png) | 편람 예제 1~6 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [14](route-examples-1-6-10-result-rows-1280x800.png) | 편람 예제 1~6 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 9행부터 |
| [15](route-examples-1-6-11-result-1280x800.png) | 편람 예제 1~6 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [16](route-examples-1-6-12-result-rows-1280x800.png) | 편람 예제 1~6 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 8행부터 |
| [17](route-examples-1-6-13-explain-step01-1280x800.png) | 편람 예제 1~6 · 계산 설명 · 단계 1 차내 서비스수준 |
| [18](route-examples-1-6-14-explain-step02-1280x800.png) | 편람 예제 1~6 · 계산 설명 · 단계 2 유효 배차간격 |
| [19](route-examples-1-6-15-explain-step03-1280x800.png) | 편람 예제 1~6 · 계산 설명 · 단계 3 일 운행시간 |
| [20](route-examples-1-6-16-explain-step04-1280x800.png) | 편람 예제 1~6 · 계산 설명 · 단계 4 정차시간 |
| [21](route-examples-1-6-17-explain-step05-1280x800.png) | 편람 예제 1~6 · 계산 설명 · 단계 5 정차면 용량 |
| [22](route-examples-1-6-18-explain-step06-1280x800.png) | 편람 예제 1~6 · 계산 설명 · 단계 6 정류장 용량 |
| [23](route-examples-1-6-19-explain-step07-1280x800.png) | 편람 예제 1~6 · 계산 설명 · 단계 7 승객 용량 |
| [24](route-examples-1-6-20-error-field-1280x800.png) | 편람 예제 1~6 · 오류 조건 · 세부 조건 출입문 개폐시간 |
| [25](route-examples-1-6-21-error-dialog-1280x800.png) | 편람 예제 1~6 · 입력 오류 안내 · 세부 조건 출입문 개폐시간 |
| [26](route-examples-1-6-22-error-inline-1280x800.png) | 편람 예제 1~6 · 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [27](route-examples-1-6-23-save-dialog-1280x800.png) | 편람 예제 1~6 · 입력 수정 후 닫기 · 저장 확인 |
| [28](route-stop-dwell-01-input-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 |
| [29](route-stop-dwell-02-input-scroll-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 노선·차량 조건 · 세로 스크롤 97px |
| [30](route-stop-dwell-03-input-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 |
| [31](route-stop-dwell-04-input-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [32](route-stop-dwell-05-details-closed-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [33](route-stop-dwell-06-details-open-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [34](route-stop-dwell-07-details-closed-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [35](route-stop-dwell-08-details-open-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [36](route-stop-dwell-09-result-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [37](route-stop-dwell-10-result-rows-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 9행부터 |
| [38](route-stop-dwell-11-result-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [39](route-stop-dwell-12-result-rows-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 8행부터 |
| [40](route-stop-dwell-13-explain-step01-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 1 차내 서비스수준 |
| [41](route-stop-dwell-14-explain-step02-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 2 유효 배차간격 |
| [42](route-stop-dwell-15-explain-step03-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 3 일 운행시간 |
| [43](route-stop-dwell-16-explain-step04-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 4 정차시간 |
| [44](route-stop-dwell-17-explain-step05-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 5 정차면 용량 |
| [45](route-stop-dwell-18-explain-step06-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 6 정류장 용량 |
| [46](route-stop-dwell-19-explain-step07-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 7 승객 용량 |
| [47](route-stop-dwell-20-error-field-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 오류 조건 · 세부 조건 출입문 개폐시간 |
| [48](route-stop-dwell-21-error-dialog-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 입력 오류 안내 · 세부 조건 출입문 개폐시간 |
| [49](route-stop-dwell-22-error-inline-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [50](route-stop-dwell-23-save-dialog-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 입력 수정 후 닫기 · 저장 확인 |
| [51](route-observed-dwell-01-input-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 |
| [52](route-observed-dwell-02-input-scroll-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 노선·차량 조건 · 세로 스크롤 97px |
| [53](route-observed-dwell-03-input-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 |
| [54](route-observed-dwell-04-input-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [55](route-observed-dwell-05-details-closed-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [56](route-observed-dwell-06-details-open-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [57](route-observed-dwell-07-details-closed-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [58](route-observed-dwell-08-details-open-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [59](route-observed-dwell-09-result-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [60](route-observed-dwell-10-result-rows-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 9행부터 |
| [61](route-observed-dwell-11-result-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [62](route-observed-dwell-12-result-rows-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 8행부터 |
| [63](route-observed-dwell-13-explain-step01-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 1 차내 서비스수준 |
| [64](route-observed-dwell-14-explain-step02-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 2 유효 배차간격 |
| [65](route-observed-dwell-15-explain-step03-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 3 일 운행시간 |
| [66](route-observed-dwell-16-explain-step04-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 4 정차시간 |
| [67](route-observed-dwell-17-explain-step05-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 5 정차면 용량 |
| [68](route-observed-dwell-18-explain-step06-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 6 정류장 용량 |
| [69](route-observed-dwell-19-explain-step07-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 7 승객 용량 |
| [70](route-observed-dwell-20-error-field-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 오류 조건 · 세부 조건 출입문 개폐시간 |
| [71](route-observed-dwell-21-error-dialog-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 입력 오류 안내 · 세부 조건 출입문 개폐시간 |
| [72](route-observed-dwell-22-error-inline-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [73](route-observed-dwell-23-save-dialog-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 입력 수정 후 닫기 · 저장 확인 |
| [74](common-01-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 노선·차량 조건 · 상단 |
| [75](common-02-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 정류장별 승·하차 · 상단 |
| [76](common-03-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 정차면 조건 · 상단 |
| [77](common-04-blank-scroll-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 정차면 조건 · 세로 스크롤 74px |
| [78](route-examples-1-6-01-input-1024x720.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 |
| [79](route-examples-1-6-02-input-scroll-1024x720.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 노선·차량 조건 · 세로 스크롤 177px |
| [80](route-examples-1-6-03-input-1024x720.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 |
| [81](route-examples-1-6-04-input-rows-1024x720.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정류장별 승·하차 · 정류장명 표 11행부터 |
| [82](route-examples-1-6-05-input-1024x720.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [83](route-examples-1-6-06-details-closed-1024x720.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [84](route-examples-1-6-07-details-open-1024x720.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [85](route-examples-1-6-08-details-closed-1024x720.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [86](route-examples-1-6-09-details-open-1024x720.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [87](route-examples-1-6-10-input-scroll-1024x720.png) | 편람 예제 1~6 · 편람 예제 입력 › 입력 › 정차면 조건 · 세로 스크롤 74px |
| [88](route-examples-1-6-11-result-1024x720.png) | 편람 예제 1~6 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [89](route-examples-1-6-12-result-rows-1024x720.png) | 편람 예제 1~6 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 6행부터 |
| [90](route-examples-1-6-13-result-rows-1024x720.png) | 편람 예제 1~6 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 11행부터 |
| [91](route-examples-1-6-14-result-1024x720.png) | 편람 예제 1~6 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [92](route-examples-1-6-15-result-rows-1024x720.png) | 편람 예제 1~6 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 6행부터 |
| [93](route-examples-1-6-16-result-rows-1024x720.png) | 편람 예제 1~6 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 11행부터 |
| [94](route-examples-1-6-17-explain-step01-1024x720.png) | 편람 예제 1~6 · 계산 설명 · 단계 1 차내 서비스수준 |
| [95](route-examples-1-6-18-explain-step02-1024x720.png) | 편람 예제 1~6 · 계산 설명 · 단계 2 유효 배차간격 |
| [96](route-examples-1-6-19-explain-step03-1024x720.png) | 편람 예제 1~6 · 계산 설명 · 단계 3 일 운행시간 |
| [97](route-examples-1-6-20-explain-step04-1024x720.png) | 편람 예제 1~6 · 계산 설명 · 단계 4 정차시간 |
| [98](route-examples-1-6-21-explain-step05-1024x720.png) | 편람 예제 1~6 · 계산 설명 · 단계 5 정차면 용량 |
| [99](route-examples-1-6-22-explain-step06-1024x720.png) | 편람 예제 1~6 · 계산 설명 · 단계 6 정류장 용량 |
| [100](route-examples-1-6-23-explain-step07-1024x720.png) | 편람 예제 1~6 · 계산 설명 · 단계 7 승객 용량 |
| [101](route-examples-1-6-24-error-field-1024x720.png) | 편람 예제 1~6 · 오류 조건 · 세부 조건 출입문 개폐시간 |
| [102](route-examples-1-6-25-error-dialog-1024x720.png) | 편람 예제 1~6 · 입력 오류 안내 · 세부 조건 출입문 개폐시간 |
| [103](route-examples-1-6-26-error-inline-1024x720.png) | 편람 예제 1~6 · 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [104](route-examples-1-6-27-save-dialog-1024x720.png) | 편람 예제 1~6 · 입력 수정 후 닫기 · 저장 확인 |
| [105](route-stop-dwell-01-input-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 |
| [106](route-stop-dwell-02-input-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 |
| [107](route-stop-dwell-03-input-rows-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정류장별 승·하차 · 정류장명 표 11행부터 |
| [108](route-stop-dwell-04-input-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [109](route-stop-dwell-05-details-closed-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [110](route-stop-dwell-06-details-open-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [111](route-stop-dwell-07-details-closed-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [112](route-stop-dwell-08-details-open-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [113](route-stop-dwell-09-input-scroll-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 편람 예제 입력 › 입력 › 정차면 조건 · 세로 스크롤 74px |
| [114](route-stop-dwell-10-result-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [115](route-stop-dwell-11-result-rows-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 6행부터 |
| [116](route-stop-dwell-12-result-rows-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 11행부터 |
| [117](route-stop-dwell-13-result-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [118](route-stop-dwell-14-result-rows-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 6행부터 |
| [119](route-stop-dwell-15-result-rows-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 11행부터 |
| [120](route-stop-dwell-16-explain-step01-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 1 차내 서비스수준 |
| [121](route-stop-dwell-17-explain-step02-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 2 유효 배차간격 |
| [122](route-stop-dwell-18-explain-step03-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 3 일 운행시간 |
| [123](route-stop-dwell-19-explain-step04-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 4 정차시간 |
| [124](route-stop-dwell-20-explain-step05-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 5 정차면 용량 |
| [125](route-stop-dwell-21-explain-step06-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 6 정류장 용량 |
| [126](route-stop-dwell-22-explain-step07-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 계산 설명 · 단계 7 승객 용량 |
| [127](route-stop-dwell-23-error-field-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 오류 조건 · 세부 조건 출입문 개폐시간 |
| [128](route-stop-dwell-24-error-dialog-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 입력 오류 안내 · 세부 조건 출입문 개폐시간 |
| [129](route-stop-dwell-25-error-inline-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [130](route-stop-dwell-26-save-dialog-1024x720.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 입력 수정 후 닫기 · 저장 확인 |
| [131](route-observed-dwell-01-input-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 |
| [132](route-observed-dwell-02-input-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 |
| [133](route-observed-dwell-03-input-rows-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정류장별 승·하차 · 정류장명 표 11행부터 |
| [134](route-observed-dwell-04-input-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [135](route-observed-dwell-05-details-closed-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [136](route-observed-dwell-06-details-open-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [137](route-observed-dwell-07-details-closed-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 접힘 |
| [138](route-observed-dwell-08-details-open-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 펼침 |
| [139](route-observed-dwell-09-input-scroll-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 편람 예제 입력 › 입력 › 정차면 조건 · 세로 스크롤 74px |
| [140](route-observed-dwell-10-result-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [141](route-observed-dwell-11-result-rows-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 6행부터 |
| [142](route-observed-dwell-12-result-rows-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 11행부터 |
| [143](route-observed-dwell-13-result-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [144](route-observed-dwell-14-result-rows-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 6행부터 |
| [145](route-observed-dwell-15-result-rows-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 11행부터 |
| [146](route-observed-dwell-16-explain-step01-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 1 차내 서비스수준 |
| [147](route-observed-dwell-17-explain-step02-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 2 유효 배차간격 |
| [148](route-observed-dwell-18-explain-step03-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 3 일 운행시간 |
| [149](route-observed-dwell-19-explain-step04-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 4 정차시간 |
| [150](route-observed-dwell-20-explain-step05-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 5 정차면 용량 |
| [151](route-observed-dwell-21-explain-step06-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 6 정류장 용량 |
| [152](route-observed-dwell-22-explain-step07-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 계산 설명 · 단계 7 승객 용량 |
| [153](route-observed-dwell-23-error-field-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 오류 조건 · 세부 조건 출입문 개폐시간 |
| [154](route-observed-dwell-24-error-dialog-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 입력 오류 안내 · 세부 조건 출입문 개폐시간 |
| [155](route-observed-dwell-25-error-inline-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [156](route-observed-dwell-26-save-dialog-1024x720.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 입력 수정 후 닫기 · 저장 확인 |

## 계산서 페이지 · Linux 렌더

| 순번 | 예제와 결과 쪽 |
| --- | --- |
| [01](route-examples-1-6-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-excel 1/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](route-examples-1-6-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-excel 2/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [03](route-examples-1-6-changed-details-report-excel-page03-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-excel 3/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [04](route-examples-1-6-changed-details-report-excel-page04-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-excel 4/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [05](route-examples-1-6-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-pdf 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](route-examples-1-6-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-pdf 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [07](route-examples-1-6-changed-details-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-pdf 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [01](route-examples-1-6-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · report-excel 1/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](route-examples-1-6-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · report-excel 2/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [03](route-examples-1-6-changed-details-report-excel-page03-1280x800.png) | 편람 예제 1~6 · report-excel 3/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [08](route-examples-1-6-report-excel-page04-1280x800.png) | 편람 예제 1~6 · report-excel 4/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [05](route-examples-1-6-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · report-pdf 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](route-examples-1-6-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · report-pdf 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [09](route-examples-1-6-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · report-pdf 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [10](route-stop-dwell-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-excel 1/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [11](route-stop-dwell-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-excel 2/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [12](route-stop-dwell-changed-details-report-excel-page03-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-excel 3/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [13](route-stop-dwell-changed-details-report-excel-page04-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-excel 4/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [14](route-stop-dwell-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-pdf 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [15](route-stop-dwell-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-pdf 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [16](route-stop-dwell-changed-details-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-pdf 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [10](route-stop-dwell-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-excel 1/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [11](route-stop-dwell-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-excel 2/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [12](route-stop-dwell-changed-details-report-excel-page03-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-excel 3/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [17](route-stop-dwell-report-excel-page04-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-excel 4/4쪽 · 150dpi · 1280×800에서 내보냄 |
| [14](route-stop-dwell-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-pdf 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [15](route-stop-dwell-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-pdf 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [18](route-stop-dwell-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-pdf 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [19](route-observed-dwell-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-excel 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](route-examples-1-6-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-excel 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [20](route-observed-dwell-changed-details-report-excel-page03-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-excel 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [21](route-observed-dwell-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-pdf 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](route-examples-1-6-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-pdf 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [22](route-observed-dwell-changed-details-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-pdf 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [19](route-observed-dwell-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-excel 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](route-examples-1-6-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-excel 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [23](route-observed-dwell-report-excel-page03-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-excel 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [21](route-observed-dwell-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-pdf 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](route-examples-1-6-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-pdf 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [24](route-observed-dwell-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-pdf 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [01](route-examples-1-6-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-excel 1/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](route-examples-1-6-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-excel 2/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [03](route-examples-1-6-changed-details-report-excel-page03-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-excel 3/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [04](route-examples-1-6-changed-details-report-excel-page04-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-excel 4/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [05](route-examples-1-6-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-pdf 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](route-examples-1-6-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-pdf 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [07](route-examples-1-6-changed-details-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · 출입문 개폐시간 변경 · report-pdf 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [01](route-examples-1-6-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · report-excel 1/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](route-examples-1-6-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · report-excel 2/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [03](route-examples-1-6-changed-details-report-excel-page03-1280x800.png) | 편람 예제 1~6 · report-excel 3/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [08](route-examples-1-6-report-excel-page04-1280x800.png) | 편람 예제 1~6 · report-excel 4/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [05](route-examples-1-6-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · report-pdf 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](route-examples-1-6-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · report-pdf 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [09](route-examples-1-6-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · report-pdf 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [10](route-stop-dwell-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-excel 1/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [11](route-stop-dwell-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-excel 2/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [12](route-stop-dwell-changed-details-report-excel-page03-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-excel 3/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [13](route-stop-dwell-changed-details-report-excel-page04-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-excel 4/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [14](route-stop-dwell-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-pdf 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [15](route-stop-dwell-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-pdf 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [16](route-stop-dwell-changed-details-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · 출입문 개폐시간 변경 · report-pdf 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [10](route-stop-dwell-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-excel 1/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [11](route-stop-dwell-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-excel 2/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [12](route-stop-dwell-changed-details-report-excel-page03-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-excel 3/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [17](route-stop-dwell-report-excel-page04-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-excel 4/4쪽 · 150dpi · 1024×720에서 내보냄 |
| [14](route-stop-dwell-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-pdf 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [15](route-stop-dwell-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-pdf 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [18](route-stop-dwell-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · 정류장 자료 산정 선택 · report-pdf 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [19](route-observed-dwell-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-excel 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](route-examples-1-6-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-excel 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [20](route-observed-dwell-changed-details-report-excel-page03-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-excel 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [21](route-observed-dwell-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-pdf 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](route-examples-1-6-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-pdf 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [22](route-observed-dwell-changed-details-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · 출입문 개폐시간 변경 · report-pdf 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [19](route-observed-dwell-changed-details-report-excel-page01-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-excel 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](route-examples-1-6-changed-details-report-excel-page02-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-excel 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [23](route-observed-dwell-report-excel-page03-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-excel 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [21](route-observed-dwell-changed-details-report-pdf-page01-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-pdf 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](route-examples-1-6-changed-details-report-pdf-page02-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-pdf 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [24](route-observed-dwell-report-pdf-page03-1280x800.png) | 편람 예제 1~6 · 정차시간 46.4초 직접 지정 · report-pdf 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
