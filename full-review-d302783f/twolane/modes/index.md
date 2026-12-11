# 2차로도로 · 분석 모드별 화면

Windows CI 캡처 · Windows Server 2025 · 96 DPI · d302783f. [검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48713354623)

## Claude 검토 체크포인트

- 평지·경사지·오르막차로·계획의 입출력 조건을 각각 확인합니다.
- 서비스 교통량, 속도와 설계 LOS 적용 여부을 화면에서 확인합니다.
- 좁은 창에서 라벨, 입력값과 단위가 읽히는지 확인합니다.
- 접힘·펼침 상태에 따라 해당 입력만 나타나는지 확인합니다.
- 결과 카드와 표, 계산 과정의 값을 대조합니다.

| 캡처 | 창 | 예제 | 화면·확인 항목 | 연 방법 |
| --- | --- | --- | --- | --- |
| [01](common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 상단 | 도구를 열고 입력 탭을 순회 |
| [02](common-02-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 446px | 도구를 열고 입력 탭을 순회 |
| [03](common-03-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 524px | 도구를 열고 입력 탭을 순회 |
| [04](flat-service-flow-01-input-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [05](flat-service-flow-02-details-closed-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [06](flat-service-flow-03-details-open-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [07](flat-service-flow-04-details-closed-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [08](flat-service-flow-05-details-open-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [09](flat-service-flow-06-details-closed-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [10](flat-service-flow-07-details-open-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [11](flat-service-flow-08-details-closed-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [12](flat-service-flow-09-details-open-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [13](flat-service-flow-10-input-scroll-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세로 스크롤 446px | 편람 예제를 불러와 입력 구역 표시 |
| [14](flat-service-flow-11-input-scroll-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세로 스크롤 524px | 편람 예제를 불러와 입력 구역 표시 |
| [15](flat-service-flow-12-result-special-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [16](flat-service-flow-13-result-special-scroll-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 121px | 분석 실행 후 결과 탭 순회 |
| [17](flat-service-flow-14-explain-step01-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [18](flat-service-flow-15-error-field-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [19](flat-service-flow-16-error-dialog-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [20](flat-service-flow-17-error-inline-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [21](flat-service-flow-18-save-dialog-wide.png) | 1280×800 | 예제 1 · 평지 서비스 교통량 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [22](flat-service-level-01-input-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [23](flat-service-level-02-details-closed-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [24](flat-service-level-03-details-open-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [25](flat-service-level-04-details-closed-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [26](flat-service-level-05-details-open-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [27](flat-service-level-06-details-closed-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [28](flat-service-level-07-details-open-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [29](flat-service-level-08-details-closed-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [30](flat-service-level-09-details-open-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [31](flat-service-level-10-input-scroll-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세로 스크롤 414px | 편람 예제를 불러와 입력 구역 표시 |
| [32](flat-service-level-11-input-scroll-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세로 스크롤 556px | 편람 예제를 불러와 입력 구역 표시 |
| [33](flat-service-level-12-result-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [34](flat-service-level-13-result-scroll-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 220px | 분석 실행 후 결과 탭 순회 |
| [35](flat-service-level-14-result-scroll-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 250px | 분석 실행 후 결과 탭 순회 |
| [36](flat-service-level-15-explain-step01-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [37](flat-service-level-16-explain-step02-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 계산 설명 · 단계 2 첨두 환산 교통류율 | 결과 표 또는 계산 과정에서 단계 열기 |
| [38](flat-service-level-17-error-field-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [39](flat-service-level-18-error-dialog-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [40](flat-service-level-19-error-inline-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [41](flat-service-level-20-save-dialog-wide.png) | 1280×800 | 예제 2 · 평지 서비스수준 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [42](grade-service-flow-01-input-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [43](grade-service-flow-02-details-closed-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [44](grade-service-flow-03-details-open-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [45](grade-service-flow-04-details-closed-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [46](grade-service-flow-05-details-open-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [47](grade-service-flow-06-details-closed-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [48](grade-service-flow-07-details-open-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [49](grade-service-flow-08-input-scroll-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세로 스크롤 414px | 편람 예제를 불러와 입력 구역 표시 |
| [50](grade-service-flow-09-input-scroll-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세로 스크롤 692px | 편람 예제를 불러와 입력 구역 표시 |
| [51](grade-service-flow-10-result-special-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [52](grade-service-flow-11-result-special-scroll-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 153px | 분석 실행 후 결과 탭 순회 |
| [53](grade-service-flow-12-explain-step01-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [54](grade-service-flow-13-error-field-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [55](grade-service-flow-14-error-dialog-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [56](grade-service-flow-15-error-inline-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [57](grade-service-flow-16-save-dialog-wide.png) | 1280×800 | 예제 3 · 경사지 서비스 교통량 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [58](grade-service-level-01-input-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [59](grade-service-level-02-details-closed-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [60](grade-service-level-03-details-open-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [61](grade-service-level-04-details-closed-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [62](grade-service-level-05-details-open-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [63](grade-service-level-06-details-closed-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [64](grade-service-level-07-details-open-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [65](grade-service-level-08-input-scroll-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세로 스크롤 414px | 편람 예제를 불러와 입력 구역 표시 |
| [66](grade-service-level-09-input-scroll-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세로 스크롤 692px | 편람 예제를 불러와 입력 구역 표시 |
| [67](grade-service-level-10-result-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [68](grade-service-level-11-result-scroll-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 220px | 분석 실행 후 결과 탭 순회 |
| [69](grade-service-level-12-result-scroll-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 225px | 분석 실행 후 결과 탭 순회 |
| [70](grade-service-level-13-explain-step01-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [71](grade-service-level-14-explain-step02-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 계산 설명 · 단계 2 첨두 환산 교통류율 | 결과 표 또는 계산 과정에서 단계 열기 |
| [72](grade-service-level-15-error-field-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [73](grade-service-level-16-error-dialog-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [74](grade-service-level-17-error-inline-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [75](grade-service-level-18-save-dialog-wide.png) | 1280×800 | 예제 4 · 경사지 서비스수준 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [76](climbing-lane-01-input-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [77](climbing-lane-02-details-closed-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [78](climbing-lane-03-details-open-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [79](climbing-lane-04-details-closed-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [80](climbing-lane-05-details-open-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [81](climbing-lane-06-details-closed-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [82](climbing-lane-07-details-open-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [83](climbing-lane-08-details-closed-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [84](climbing-lane-09-details-open-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [85](climbing-lane-10-input-scroll-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세로 스크롤 414px | 편람 예제를 불러와 입력 구역 표시 |
| [86](climbing-lane-11-input-scroll-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세로 스크롤 692px | 편람 예제를 불러와 입력 구역 표시 |
| [87](climbing-lane-12-result-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [88](climbing-lane-13-result-scroll-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 220px | 분석 실행 후 결과 탭 순회 |
| [89](climbing-lane-14-result-scroll-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 275px | 분석 실행 후 결과 탭 순회 |
| [90](climbing-lane-15-explain-step01-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [91](climbing-lane-16-explain-step02-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 계산 설명 · 단계 2 첨두 환산 교통류율 | 결과 표 또는 계산 과정에서 단계 열기 |
| [92](climbing-lane-17-explain-step03-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 계산 설명 · 단계 3 표준트럭 속도 감소 | 결과 표 또는 계산 과정에서 단계 열기 |
| [93](climbing-lane-18-explain-step04-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 계산 설명 · 단계 4 설치 길이 | 결과 표 또는 계산 과정에서 단계 열기 |
| [94](climbing-lane-19-error-field-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [95](climbing-lane-20-error-dialog-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [96](climbing-lane-21-error-inline-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [97](climbing-lane-22-save-dialog-wide.png) | 1280×800 | 예제 5 · 오르막차로 설치 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [98](lane-planning-01-input-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [99](lane-planning-02-details-closed-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [100](lane-planning-03-details-open-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [101](lane-planning-04-details-closed-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [102](lane-planning-05-details-open-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [103](lane-planning-06-details-closed-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [104](lane-planning-07-details-open-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [105](lane-planning-08-details-closed-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [106](lane-planning-09-details-open-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [107](lane-planning-10-input-scroll-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세로 스크롤 414px | 편람 예제를 불러와 입력 구역 표시 |
| [108](lane-planning-11-input-scroll-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세로 스크롤 711px | 편람 예제를 불러와 입력 구역 표시 |
| [109](lane-planning-12-result-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [110](lane-planning-13-result-scroll-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 153px | 분석 실행 후 결과 탭 순회 |
| [111](lane-planning-14-explain-step01-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [112](lane-planning-15-error-field-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [113](lane-planning-16-error-dialog-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [114](lane-planning-17-error-inline-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [115](lane-planning-18-save-dialog-wide.png) | 1280×800 | 예제 6 · 계획 차로 수 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [116](expansion-planning-01-input-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [117](expansion-planning-02-details-closed-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [118](expansion-planning-03-details-open-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [119](expansion-planning-04-details-closed-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [120](expansion-planning-05-details-open-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [121](expansion-planning-06-details-closed-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [122](expansion-planning-07-details-open-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [123](expansion-planning-08-details-closed-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [124](expansion-planning-09-details-open-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [125](expansion-planning-10-input-scroll-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세로 스크롤 414px | 편람 예제를 불러와 입력 구역 표시 |
| [126](expansion-planning-11-input-scroll-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세로 스크롤 711px | 편람 예제를 불러와 입력 구역 표시 |
| [127](expansion-planning-12-result-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [128](expansion-planning-13-result-scroll-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 178px | 분석 실행 후 결과 탭 순회 |
| [129](expansion-planning-14-explain-step01-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [130](expansion-planning-15-explain-step02-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 계산 설명 · 단계 2 확장 시기 | 결과 표 또는 계산 과정에서 단계 열기 |
| [131](expansion-planning-16-error-field-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [132](expansion-planning-17-error-dialog-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [133](expansion-planning-18-error-inline-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [134](expansion-planning-19-save-dialog-wide.png) | 1280×800 | 예제 7 · 도로 확장 시기 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [135](common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 상단 | 도구를 열고 입력 탭을 순회 |
| [136](common-02-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 334px | 도구를 열고 입력 탭을 순회 |
| [137](common-03-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 623px | 도구를 열고 입력 탭을 순회 |
| [138](flat-service-flow-01-input-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [139](flat-service-flow-02-details-closed-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [140](flat-service-flow-03-details-open-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [141](flat-service-flow-04-details-closed-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [142](flat-service-flow-05-details-open-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [143](flat-service-flow-06-details-closed-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [144](flat-service-flow-07-details-open-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [145](flat-service-flow-08-details-closed-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [146](flat-service-flow-09-details-open-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [147](flat-service-flow-10-input-scroll-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [148](flat-service-flow-11-input-scroll-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 편람 예제 입력 › 입력 · 세로 스크롤 623px | 편람 예제를 불러와 입력 구역 표시 |
| [149](flat-service-flow-12-result-special-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [150](flat-service-flow-13-result-special-scroll-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 212px | 분석 실행 후 결과 탭 순회 |
| [151](flat-service-flow-14-result-special-scroll-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 233px | 분석 실행 후 결과 탭 순회 |
| [152](flat-service-flow-15-explain-step01-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [153](flat-service-flow-16-error-field-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [154](flat-service-flow-17-error-dialog-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [155](flat-service-flow-18-error-inline-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [156](flat-service-flow-19-save-dialog-narrow.png) | 1024×720 | 예제 1 · 평지 서비스 교통량 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [157](flat-service-level-01-input-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [158](flat-service-level-02-details-closed-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [159](flat-service-level-03-details-open-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [160](flat-service-level-04-details-closed-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [161](flat-service-level-05-details-open-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [162](flat-service-level-06-details-closed-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [163](flat-service-level-07-details-open-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [164](flat-service-level-08-details-closed-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [165](flat-service-level-09-details-open-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [166](flat-service-level-10-input-scroll-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [167](flat-service-level-11-input-scroll-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 편람 예제 입력 › 입력 · 세로 스크롤 623px | 편람 예제를 불러와 입력 구역 표시 |
| [168](flat-service-level-12-result-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [169](flat-service-level-13-result-scroll-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 143px | 분석 실행 후 결과 탭 순회 |
| [170](flat-service-level-14-result-scroll-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 286px | 분석 실행 후 결과 탭 순회 |
| [171](flat-service-level-15-result-scroll-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 330px | 분석 실행 후 결과 탭 순회 |
| [172](flat-service-level-16-explain-step01-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [173](flat-service-level-17-explain-step02-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 계산 설명 · 단계 2 첨두 환산 교통류율 | 결과 표 또는 계산 과정에서 단계 열기 |
| [174](flat-service-level-18-error-field-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [175](flat-service-level-19-error-dialog-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [176](flat-service-level-20-error-inline-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [177](flat-service-level-21-save-dialog-narrow.png) | 1024×720 | 예제 2 · 평지 서비스수준 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [178](grade-service-flow-01-input-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [179](grade-service-flow-02-details-closed-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [180](grade-service-flow-03-details-open-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [181](grade-service-flow-04-details-closed-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [182](grade-service-flow-05-details-open-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [183](grade-service-flow-06-details-closed-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [184](grade-service-flow-07-details-open-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [185](grade-service-flow-08-input-scroll-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [186](grade-service-flow-09-input-scroll-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세로 스크롤 668px | 편람 예제를 불러와 입력 구역 표시 |
| [187](grade-service-flow-10-input-scroll-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 편람 예제 입력 › 입력 · 세로 스크롤 759px | 편람 예제를 불러와 입력 구역 표시 |
| [188](grade-service-flow-11-result-special-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [189](grade-service-flow-12-result-special-scroll-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 212px | 분석 실행 후 결과 탭 순회 |
| [190](grade-service-flow-13-result-special-scroll-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 233px | 분석 실행 후 결과 탭 순회 |
| [191](grade-service-flow-14-explain-step01-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [192](grade-service-flow-15-error-field-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [193](grade-service-flow-16-error-dialog-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [194](grade-service-flow-17-error-inline-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [195](grade-service-flow-18-save-dialog-narrow.png) | 1024×720 | 예제 3 · 경사지 서비스 교통량 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [196](grade-service-level-01-input-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [197](grade-service-level-02-details-closed-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [198](grade-service-level-03-details-open-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [199](grade-service-level-04-details-closed-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [200](grade-service-level-05-details-open-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [201](grade-service-level-06-details-closed-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [202](grade-service-level-07-details-open-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [203](grade-service-level-08-input-scroll-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [204](grade-service-level-09-input-scroll-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세로 스크롤 668px | 편람 예제를 불러와 입력 구역 표시 |
| [205](grade-service-level-10-input-scroll-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 편람 예제 입력 › 입력 · 세로 스크롤 759px | 편람 예제를 불러와 입력 구역 표시 |
| [206](grade-service-level-11-result-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [207](grade-service-level-12-result-scroll-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 143px | 분석 실행 후 결과 탭 순회 |
| [208](grade-service-level-13-result-scroll-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 286px | 분석 실행 후 결과 탭 순회 |
| [209](grade-service-level-14-result-scroll-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 305px | 분석 실행 후 결과 탭 순회 |
| [210](grade-service-level-15-explain-step01-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [211](grade-service-level-16-explain-step02-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 계산 설명 · 단계 2 첨두 환산 교통류율 | 결과 표 또는 계산 과정에서 단계 열기 |
| [212](grade-service-level-17-error-field-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [213](grade-service-level-18-error-dialog-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [214](grade-service-level-19-error-inline-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [215](grade-service-level-20-save-dialog-narrow.png) | 1024×720 | 예제 4 · 경사지 서비스수준 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [216](climbing-lane-01-input-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [217](climbing-lane-02-details-closed-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [218](climbing-lane-03-details-open-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [219](climbing-lane-04-details-closed-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [220](climbing-lane-05-details-open-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [221](climbing-lane-06-details-closed-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [222](climbing-lane-07-details-open-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [223](climbing-lane-08-details-closed-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [224](climbing-lane-09-details-open-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [225](climbing-lane-10-input-scroll-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [226](climbing-lane-11-input-scroll-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세로 스크롤 668px | 편람 예제를 불러와 입력 구역 표시 |
| [227](climbing-lane-12-input-scroll-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 편람 예제 입력 › 입력 · 세로 스크롤 759px | 편람 예제를 불러와 입력 구역 표시 |
| [228](climbing-lane-13-result-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [229](climbing-lane-14-result-scroll-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 143px | 분석 실행 후 결과 탭 순회 |
| [230](climbing-lane-15-result-scroll-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 286px | 분석 실행 후 결과 탭 순회 |
| [231](climbing-lane-16-result-scroll-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 355px | 분석 실행 후 결과 탭 순회 |
| [232](climbing-lane-17-explain-step01-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [233](climbing-lane-18-explain-step02-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 계산 설명 · 단계 2 첨두 환산 교통류율 | 결과 표 또는 계산 과정에서 단계 열기 |
| [234](climbing-lane-19-explain-step03-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 계산 설명 · 단계 3 표준트럭 속도 감소 | 결과 표 또는 계산 과정에서 단계 열기 |
| [235](climbing-lane-20-explain-step04-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 계산 설명 · 단계 4 설치 길이 | 결과 표 또는 계산 과정에서 단계 열기 |
| [236](climbing-lane-21-error-field-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [237](climbing-lane-22-error-dialog-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [238](climbing-lane-23-error-inline-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [239](climbing-lane-24-save-dialog-narrow.png) | 1024×720 | 예제 5 · 오르막차로 설치 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [240](lane-planning-01-input-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [241](lane-planning-02-details-closed-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [242](lane-planning-03-details-open-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [243](lane-planning-04-details-closed-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [244](lane-planning-05-details-open-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [245](lane-planning-06-details-closed-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [246](lane-planning-07-details-open-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [247](lane-planning-08-details-closed-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [248](lane-planning-09-details-open-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [249](lane-planning-10-input-scroll-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [250](lane-planning-11-input-scroll-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세로 스크롤 668px | 편람 예제를 불러와 입력 구역 표시 |
| [251](lane-planning-12-input-scroll-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 편람 예제 입력 › 입력 · 세로 스크롤 776px | 편람 예제를 불러와 입력 구역 표시 |
| [252](lane-planning-13-result-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [253](lane-planning-14-result-scroll-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 212px | 분석 실행 후 결과 탭 순회 |
| [254](lane-planning-15-result-scroll-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 233px | 분석 실행 후 결과 탭 순회 |
| [255](lane-planning-16-explain-step01-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [256](lane-planning-17-error-field-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [257](lane-planning-18-error-dialog-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [258](lane-planning-19-error-inline-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [259](lane-planning-20-save-dialog-narrow.png) | 1024×720 | 예제 6 · 계획 차로 수 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [260](expansion-planning-01-input-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [261](expansion-planning-02-details-closed-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [262](expansion-planning-03-details-open-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [263](expansion-planning-04-details-closed-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [264](expansion-planning-05-details-open-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [265](expansion-planning-06-details-closed-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [266](expansion-planning-07-details-open-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [267](expansion-planning-08-details-closed-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [268](expansion-planning-09-details-open-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [269](expansion-planning-10-input-scroll-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [270](expansion-planning-11-input-scroll-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세로 스크롤 668px | 편람 예제를 불러와 입력 구역 표시 |
| [271](expansion-planning-12-input-scroll-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 편람 예제 입력 › 입력 · 세로 스크롤 776px | 편람 예제를 불러와 입력 구역 표시 |
| [272](expansion-planning-13-result-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [273](expansion-planning-14-result-scroll-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 212px | 분석 실행 후 결과 탭 순회 |
| [274](expansion-planning-15-result-scroll-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 258px | 분석 실행 후 결과 탭 순회 |
| [275](expansion-planning-16-explain-step01-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 계산 설명 · 단계 1 서비스 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [276](expansion-planning-17-explain-step02-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 계산 설명 · 단계 2 확장 시기 | 결과 표 또는 계산 과정에서 단계 열기 |
| [277](expansion-planning-18-error-field-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 오류 조건 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [278](expansion-planning-19-error-dialog-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 입력 오류 안내 · 중차량 비율 합계 100% 초과 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [279](expansion-planning-20-error-inline-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [280](expansion-planning-21-save-dialog-narrow.png) | 1024×720 | 예제 7 · 도로 확장 시기 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |

검사 하네스의 관찰 기록은 0건입니다.
