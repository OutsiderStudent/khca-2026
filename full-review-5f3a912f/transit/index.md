# 대중교통

## Claude 검토 체크포인트

- 도구와 창 제목을 확인합니다.
- 도구 모음과 넘침 메뉴의 명령을 확인합니다.
- 입력 항목의 라벨과 단위를 확인합니다.
- 결과 요약과 상세 표를 확인합니다.
- 좁은 화면의 높이와 스크롤 배치를 확인합니다.

## 통합 작업 창 · Windows CI

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [01](33-TransitWindow-1280-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1280×800 |
| [02](34-TransitWindow-1280-dropdown.png) | 입력 목록을 펼쳐 항목과 테마가 읽기 쉬운지 확인합니다. · 1280×800 |
| [03](35-TransitWindow-1280-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1280×800 |
| [04](65-TransitWindow-1024-input.png) | 도구를 열고 입력 값과 단위, 도구 모음 및 여백을 확인합니다. · 1024×720 |
| [05](66-TransitWindow-1024-result.png) | 내장 예제를 불러와 분석한 결과와 요약·세부 표를 확인합니다. · 1024×720 |
| [06](sidebar-TransitWindow.png) | 분석 후 오른쪽 결과 패널을 따로 캡처해 제목과 수치, 내보내기 명령을 확인합니다. · 340×620 |

## 분석 방식별 화면 · Windows CI

Windows Server 2025, 96 DPI. 내장 편람 예제 및 합성 입력입니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48829263591)

### 새 분석 · 모드 공통

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 노선·차량 조건 · 상단 |
| [02](modes/common-02-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 노선·차량 조건 · 세로 스크롤 97px |
| [03](modes/common-03-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 정류장별 승·하차 · 상단 |
| [04](modes/common-04-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 › 입력 › 정차면 조건 · 상단 |
| [01](modes/common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 노선·차량 조건 · 상단 |
| [02](modes/common-02-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 정류장별 승·하차 · 상단 |
| [03](modes/common-03-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 정차면 조건 · 상단 |
| [04](modes/common-04-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 › 입력 › 정차면 조건 · 세로 스크롤 74px |

### 편람 예제 1~6

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/route-examples-1-6-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 |
| [02](modes/route-examples-1-6-02-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·차량 조건 · 세로 스크롤 97px |
| [03](modes/route-examples-1-6-03-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 |
| [04](modes/route-examples-1-6-04-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [05](modes/route-examples-1-6-04-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 접힘 · 같은 화면 |
| [06](modes/route-examples-1-6-06-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 펼침 |
| [07](modes/route-examples-1-6-04-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 접힘 · 같은 화면 |
| [08](modes/route-examples-1-6-08-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 펼침 |
| [09](modes/route-examples-1-6-09-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [10](modes/route-examples-1-6-10-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 9행부터 |
| [11](modes/route-examples-1-6-11-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [12](modes/route-examples-1-6-12-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 8행부터 |
| [13](modes/route-examples-1-6-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 차내 서비스수준 |
| [14](modes/route-examples-1-6-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 유효 배차간격 · 같은 화면 |
| [15](modes/route-examples-1-6-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 일 운행시간 · 같은 화면 |
| [16](modes/route-examples-1-6-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 정차시간 · 같은 화면 |
| [17](modes/route-examples-1-6-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 정차면 용량 · 같은 화면 |
| [18](modes/route-examples-1-6-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 6 정류장 용량 · 같은 화면 |
| [19](modes/route-examples-1-6-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 7 정류장 승객 용량 · 같은 화면 |
| [20](modes/route-examples-1-6-20-error-field-wide.png) | 1280×800 | 오류 조건 · 세부 조건 출입문 개폐시간 |
| [21](modes/route-examples-1-6-21-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 세부 조건 출입문 개폐시간 |
| [22](modes/route-examples-1-6-22-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [23](modes/route-examples-1-6-23-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/route-examples-1-6-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 |
| [02](modes/route-examples-1-6-02-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·차량 조건 · 세로 스크롤 177px |
| [03](modes/route-examples-1-6-03-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 |
| [04](modes/route-examples-1-6-04-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정류장별 승·하차 · 정류장명 표 11행부터 |
| [05](modes/route-examples-1-6-05-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [06](modes/route-examples-1-6-06-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 접힘 |
| [07](modes/route-examples-1-6-07-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 펼침 |
| [08](modes/route-examples-1-6-08-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 접힘 |
| [09](modes/route-examples-1-6-09-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 펼침 |
| [10](modes/route-examples-1-6-10-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세로 스크롤 74px |
| [11](modes/route-examples-1-6-11-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [12](modes/route-examples-1-6-12-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 6행부터 |
| [13](modes/route-examples-1-6-13-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 11행부터 |
| [14](modes/route-examples-1-6-14-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [15](modes/route-examples-1-6-15-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 6행부터 |
| [16](modes/route-examples-1-6-16-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 11행부터 |
| [17](modes/route-examples-1-6-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 차내 서비스수준 |
| [18](modes/route-examples-1-6-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 유효 배차간격 · 같은 화면 |
| [19](modes/route-examples-1-6-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 일 운행시간 · 같은 화면 |
| [20](modes/route-examples-1-6-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 정차시간 · 같은 화면 |
| [21](modes/route-examples-1-6-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 정차면 용량 · 같은 화면 |
| [22](modes/route-examples-1-6-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 6 정류장 용량 · 같은 화면 |
| [23](modes/route-examples-1-6-17-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 7 정류장 승객 용량 · 같은 화면 |
| [24](modes/route-examples-1-6-24-error-field-narrow.png) | 1024×720 | 오류 조건 · 세부 조건 출입문 개폐시간 |
| [25](modes/route-examples-1-6-25-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 세부 조건 출입문 개폐시간 |
| [26](modes/route-examples-1-6-26-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [27](modes/route-examples-1-6-27-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 편람 예제 1~6 · 정류장 자료 산정 선택

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/route-stop-dwell-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 |
| [02](modes/route-stop-dwell-02-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·차량 조건 · 세로 스크롤 97px |
| [03](modes/route-stop-dwell-03-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 |
| [04](modes/route-stop-dwell-04-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [05](modes/route-stop-dwell-04-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 접힘 · 같은 화면 |
| [06](modes/route-stop-dwell-06-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 펼침 |
| [07](modes/route-stop-dwell-04-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 접힘 · 같은 화면 |
| [08](modes/route-stop-dwell-08-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 펼침 |
| [09](modes/route-stop-dwell-09-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [10](modes/route-stop-dwell-10-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 9행부터 |
| [11](modes/route-stop-dwell-11-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [12](modes/route-stop-dwell-12-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 8행부터 |
| [13](modes/route-stop-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 차내 서비스수준 |
| [14](modes/route-stop-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 유효 배차간격 · 같은 화면 |
| [15](modes/route-stop-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 일 운행시간 · 같은 화면 |
| [16](modes/route-stop-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 정차시간 · 같은 화면 |
| [17](modes/route-stop-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 정차면 용량 · 같은 화면 |
| [18](modes/route-stop-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 6 정류장 용량 · 같은 화면 |
| [19](modes/route-stop-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 7 정류장 승객 용량 · 같은 화면 |
| [20](modes/route-examples-1-6-20-error-field-wide.png) | 1280×800 | 오류 조건 · 세부 조건 출입문 개폐시간 · 같은 화면 |
| [21](modes/route-examples-1-6-21-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 세부 조건 출입문 개폐시간 · 같은 화면 |
| [22](modes/route-stop-dwell-22-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [23](modes/route-stop-dwell-23-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 |
| [01](modes/route-stop-dwell-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 |
| [02](modes/route-stop-dwell-02-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 |
| [03](modes/route-stop-dwell-03-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정류장별 승·하차 · 정류장명 표 11행부터 |
| [04](modes/route-stop-dwell-04-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [05](modes/route-stop-dwell-05-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 접힘 |
| [06](modes/route-stop-dwell-06-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 펼침 |
| [07](modes/route-stop-dwell-07-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 접힘 |
| [08](modes/route-stop-dwell-08-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 펼침 |
| [09](modes/route-stop-dwell-09-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세로 스크롤 74px |
| [10](modes/route-stop-dwell-10-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [11](modes/route-stop-dwell-11-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 6행부터 |
| [12](modes/route-stop-dwell-12-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 11행부터 |
| [13](modes/route-stop-dwell-13-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [14](modes/route-stop-dwell-14-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 6행부터 |
| [15](modes/route-stop-dwell-15-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 11행부터 |
| [16](modes/route-stop-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 차내 서비스수준 |
| [17](modes/route-stop-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 유효 배차간격 · 같은 화면 |
| [18](modes/route-stop-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 일 운행시간 · 같은 화면 |
| [19](modes/route-stop-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 정차시간 · 같은 화면 |
| [20](modes/route-stop-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 정차면 용량 · 같은 화면 |
| [21](modes/route-stop-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 6 정류장 용량 · 같은 화면 |
| [22](modes/route-stop-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 7 정류장 승객 용량 · 같은 화면 |
| [23](modes/route-stop-dwell-23-error-field-narrow.png) | 1024×720 | 오류 조건 · 세부 조건 출입문 개폐시간 |
| [24](modes/route-stop-dwell-24-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 세부 조건 출입문 개폐시간 |
| [25](modes/route-stop-dwell-25-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [26](modes/route-stop-dwell-26-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 |

### 편람 예제 1~6 · 정차시간 46.4초 직접 지정

| 화면 | 창 크기 | 연 방법과 확인할 것 |
| --- | --- | --- |
| [01](modes/route-stop-dwell-01-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 · 같은 화면 |
| [02](modes/route-stop-dwell-02-input-scroll-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 노선·차량 조건 · 세로 스크롤 97px · 같은 화면 |
| [03](modes/route-stop-dwell-03-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 · 같은 화면 |
| [04](modes/route-observed-dwell-04-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [05](modes/route-observed-dwell-04-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 접힘 · 같은 화면 |
| [06](modes/route-observed-dwell-06-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 펼침 |
| [07](modes/route-observed-dwell-04-input-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 접힘 · 같은 화면 |
| [08](modes/route-observed-dwell-08-details-open-wide.png) | 1280×800 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 펼침 |
| [09](modes/route-observed-dwell-09-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [10](modes/route-observed-dwell-10-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 9행부터 |
| [11](modes/route-observed-dwell-11-result-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [12](modes/route-observed-dwell-12-result-rows-wide.png) | 1280×800 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 8행부터 |
| [13](modes/route-observed-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 1 차내 서비스수준 |
| [14](modes/route-observed-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 2 유효 배차간격 · 같은 화면 |
| [15](modes/route-observed-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 3 일 운행시간 · 같은 화면 |
| [16](modes/route-observed-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 4 정차시간 · 같은 화면 |
| [17](modes/route-observed-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 5 정차면 용량 · 같은 화면 |
| [18](modes/route-observed-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 6 정류장 용량 · 같은 화면 |
| [19](modes/route-observed-dwell-13-explain-step01-wide.png) | 1280×800 | 계산 설명 · 단계 7 정류장 승객 용량 · 같은 화면 |
| [20](modes/route-examples-1-6-20-error-field-wide.png) | 1280×800 | 오류 조건 · 세부 조건 출입문 개폐시간 · 같은 화면 |
| [21](modes/route-examples-1-6-21-error-dialog-wide.png) | 1280×800 | 입력 오류 안내 · 세부 조건 출입문 개폐시간 · 같은 화면 |
| [22](modes/route-observed-dwell-22-error-inline-wide.png) | 1280×800 | 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [23](modes/route-examples-1-6-23-save-dialog-wide.png) | 1280×800 | 입력 수정 후 닫기 · 저장 확인 · 같은 화면 |
| [01](modes/route-stop-dwell-01-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 노선·차량 조건 · 상단 · 같은 화면 |
| [02](modes/route-stop-dwell-02-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정류장별 승·하차 · 상단 · 같은 화면 |
| [03](modes/route-stop-dwell-03-input-rows-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정류장별 승·하차 · 정류장명 표 11행부터 · 같은 화면 |
| [04](modes/route-observed-dwell-04-input-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 상단 |
| [05](modes/route-observed-dwell-05-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 접힘 |
| [06](modes/route-observed-dwell-06-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 대기 비율 펼침 |
| [07](modes/route-observed-dwell-07-details-closed-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 접힘 |
| [08](modes/route-observed-dwell-08-details-open-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세부 조건 · 개폐시간 펼침 |
| [09](modes/route-observed-dwell-09-input-scroll-narrow.png) | 1024×720 | 편람 예제 입력 › 입력 › 정차면 조건 · 세로 스크롤 74px |
| [10](modes/route-observed-dwell-10-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 상단 |
| [11](modes/route-observed-dwell-11-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 6행부터 |
| [12](modes/route-observed-dwell-12-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 요약 · 산정 항목 표 11행부터 |
| [13](modes/route-observed-dwell-13-result-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 상단 |
| [14](modes/route-observed-dwell-14-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 6행부터 |
| [15](modes/route-observed-dwell-15-result-rows-narrow.png) | 1024×720 | 결과 요약·표·사이드바(공간이 있는 창) › 정류장별 결과 · 번호 표 11행부터 |
| [16](modes/route-observed-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 1 차내 서비스수준 |
| [17](modes/route-observed-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 2 유효 배차간격 · 같은 화면 |
| [18](modes/route-observed-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 3 일 운행시간 · 같은 화면 |
| [19](modes/route-observed-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 4 정차시간 · 같은 화면 |
| [20](modes/route-observed-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 5 정차면 용량 · 같은 화면 |
| [21](modes/route-observed-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 6 정류장 용량 · 같은 화면 |
| [22](modes/route-observed-dwell-16-explain-step01-narrow.png) | 1024×720 | 계산 설명 · 단계 7 정류장 승객 용량 · 같은 화면 |
| [23](modes/route-stop-dwell-23-error-field-narrow.png) | 1024×720 | 오류 조건 · 세부 조건 출입문 개폐시간 · 같은 화면 |
| [24](modes/route-stop-dwell-24-error-dialog-narrow.png) | 1024×720 | 입력 오류 안내 · 세부 조건 출입문 개폐시간 · 같은 화면 |
| [25](modes/route-observed-dwell-25-error-inline-narrow.png) | 1024×720 | 오류 확인 후 입력 위치 · 출입문 개폐시간 (초) 값을 확인하세요. |
| [26](modes/route-examples-1-6-27-save-dialog-narrow.png) | 1024×720 | 입력 수정 후 닫기 · 저장 확인 · 같은 화면 |

[분석지 전체 쪽과 인쇄 미리보기 48장](reports/index.md)
