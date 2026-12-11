# 보행자시설 · 분석 모드별 화면

Windows CI 캡처 · Windows Server 2025 · 96 DPI · d302783f. [검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48713354623)

## Claude 검토 체크포인트

- 보도·계단·대기공간 운영과 설계의 입출력 조건을 각각 확인합니다.
- 유효폭, 보행류율과 분석 모드을 화면에서 확인합니다.
- 좁은 창에서 라벨, 입력값과 단위가 읽히는지 확인합니다.
- 접힘·펼침 상태에 따라 해당 입력만 나타나는지 확인합니다.
- 결과 카드와 표, 계산 과정의 값을 대조합니다.

| 캡처 | 창 | 예제 | 화면·확인 항목 | 연 방법 |
| --- | --- | --- | --- | --- |
| [01](common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 › 기본 조건 · 상단 | 도구를 열고 입력 탭을 순회 |
| [02](common-02-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 › 기본 조건 · 세로 스크롤 56px | 도구를 열고 입력 탭을 순회 |
| [03](common-03-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 › 보행지장시설 · 상단 | 도구를 열고 입력 탭을 순회 |
| [04](walkway-operation-01-input-wide.png) | 1280×800 | 예제 1 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [05](walkway-operation-02-details-closed-wide.png) | 1280×800 | 예제 1 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [06](walkway-operation-03-details-open-wide.png) | 1280×800 | 예제 1 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [07](walkway-operation-04-input-scroll-wide.png) | 1280×800 | 예제 1 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 56px | 편람 예제를 불러와 입력 구역 표시 |
| [08](walkway-operation-05-input-wide.png) | 1280×800 | 예제 1 | 편람 예제 입력 › 입력 › 보행지장시설 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [09](walkway-operation-06-result-wide.png) | 1280×800 | 예제 1 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [10](walkway-operation-07-explain-step01-wide.png) | 1280×800 | 예제 1 | 계산 설명 · 단계 1 유효폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [11](walkway-operation-08-explain-step02-wide.png) | 1280×800 | 예제 1 | 계산 설명 · 단계 2 보행교통류율 | 결과 표 또는 계산 과정에서 단계 열기 |
| [12](walkway-operation-09-explain-step03-wide.png) | 1280×800 | 예제 1 | 계산 설명 · 단계 3 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [13](walkway-operation-10-error-field-wide.png) | 1280×800 | 예제 1 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [14](walkway-operation-11-error-dialog-wide.png) | 1280×800 | 예제 1 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [15](walkway-operation-12-error-inline-wide.png) | 1280×800 | 예제 1 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [16](walkway-operation-13-save-dialog-wide.png) | 1280×800 | 예제 1 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [17](stairs-operation-01-input-wide.png) | 1280×800 | 예제 2 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [18](stairs-operation-02-input-scroll-wide.png) | 1280×800 | 예제 2 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 51px | 편람 예제를 불러와 입력 구역 표시 |
| [19](stairs-operation-03-result-wide.png) | 1280×800 | 예제 2 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [20](stairs-operation-04-explain-step01-wide.png) | 1280×800 | 예제 2 | 계산 설명 · 단계 1 유효폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [21](stairs-operation-05-explain-step02-wide.png) | 1280×800 | 예제 2 | 계산 설명 · 단계 2 보행교통류율 | 결과 표 또는 계산 과정에서 단계 열기 |
| [22](stairs-operation-06-explain-step03-wide.png) | 1280×800 | 예제 2 | 계산 설명 · 단계 3 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [23](stairs-operation-07-error-field-wide.png) | 1280×800 | 예제 2 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [24](stairs-operation-08-error-dialog-wide.png) | 1280×800 | 예제 2 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [25](stairs-operation-09-error-inline-wide.png) | 1280×800 | 예제 2 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [26](stairs-operation-10-save-dialog-wide.png) | 1280×800 | 예제 2 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [27](waiting-operation-01-input-wide.png) | 1280×800 | 예제 3 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [28](waiting-operation-02-input-scroll-wide.png) | 1280×800 | 예제 3 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 9px | 편람 예제를 불러와 입력 구역 표시 |
| [29](waiting-operation-03-result-wide.png) | 1280×800 | 예제 3 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [30](waiting-operation-04-explain-step01-wide.png) | 1280×800 | 예제 3 | 계산 설명 · 단계 1 점유공간 | 결과 표 또는 계산 과정에서 단계 열기 |
| [31](waiting-operation-05-explain-step02-wide.png) | 1280×800 | 예제 3 | 계산 설명 · 단계 2 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [32](waiting-operation-06-error-field-wide.png) | 1280×800 | 예제 3 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [33](waiting-operation-07-error-dialog-wide.png) | 1280×800 | 예제 3 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [34](waiting-operation-08-error-inline-wide.png) | 1280×800 | 예제 3 | 오류 확인 후 입력 위치 · 최대 대기자 수 (인)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [35](waiting-operation-09-save-dialog-wide.png) | 1280×800 | 예제 3 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [36](walkway-design-01-input-wide.png) | 1280×800 | 예제 4 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [37](walkway-design-02-input-scroll-wide.png) | 1280×800 | 예제 4 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 51px | 편람 예제를 불러와 입력 구역 표시 |
| [38](walkway-design-03-input-wide.png) | 1280×800 | 예제 4 | 편람 예제 입력 › 입력 › 보행지장시설 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [39](walkway-design-04-result-wide.png) | 1280×800 | 예제 4 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [40](walkway-design-05-explain-step01-wide.png) | 1280×800 | 예제 4 | 계산 설명 · 단계 1 필요 유효폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [41](walkway-design-06-explain-step02-wide.png) | 1280×800 | 예제 4 | 계산 설명 · 단계 2 최소 실제폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [42](walkway-design-07-explain-step03-wide.png) | 1280×800 | 예제 4 | 계산 설명 · 단계 3 목표 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [43](walkway-design-08-error-field-wide.png) | 1280×800 | 예제 4 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [44](walkway-design-09-error-dialog-wide.png) | 1280×800 | 예제 4 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [45](walkway-design-10-error-inline-wide.png) | 1280×800 | 예제 4 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [46](walkway-design-11-save-dialog-wide.png) | 1280×800 | 예제 4 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [47](stairs-design-01-input-wide.png) | 1280×800 | 예제 5 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [48](stairs-design-02-details-closed-wide.png) | 1280×800 | 예제 5 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [49](stairs-design-03-details-open-wide.png) | 1280×800 | 예제 5 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [50](stairs-design-04-input-scroll-wide.png) | 1280×800 | 예제 5 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 51px | 편람 예제를 불러와 입력 구역 표시 |
| [51](stairs-design-05-result-wide.png) | 1280×800 | 예제 5 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [52](stairs-design-06-explain-step01-wide.png) | 1280×800 | 예제 5 | 계산 설명 · 단계 1 필요 유효폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [53](stairs-design-07-explain-step02-wide.png) | 1280×800 | 예제 5 | 계산 설명 · 단계 2 최소 실제폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [54](stairs-design-08-explain-step03-wide.png) | 1280×800 | 예제 5 | 계산 설명 · 단계 3 목표 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [55](stairs-design-09-error-field-wide.png) | 1280×800 | 예제 5 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [56](stairs-design-10-error-dialog-wide.png) | 1280×800 | 예제 5 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [57](stairs-design-11-error-inline-wide.png) | 1280×800 | 예제 5 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [58](stairs-design-12-save-dialog-wide.png) | 1280×800 | 예제 5 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [59](waiting-design-01-input-wide.png) | 1280×800 | 예제 6 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [60](waiting-design-02-result-wide.png) | 1280×800 | 예제 6 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [61](waiting-design-03-explain-step01-wide.png) | 1280×800 | 예제 6 | 계산 설명 · 단계 1 필요 면적 | 결과 표 또는 계산 과정에서 단계 열기 |
| [62](waiting-design-04-explain-step02-wide.png) | 1280×800 | 예제 6 | 계산 설명 · 단계 2 목표 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [63](waiting-design-05-error-field-wide.png) | 1280×800 | 예제 6 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [64](waiting-design-06-error-dialog-wide.png) | 1280×800 | 예제 6 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [65](waiting-design-07-error-inline-wide.png) | 1280×800 | 예제 6 | 오류 확인 후 입력 위치 · 목표 대기자 수 (인)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [66](waiting-design-08-save-dialog-wide.png) | 1280×800 | 예제 6 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [67](common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 › 기본 조건 · 상단 | 도구를 열고 입력 탭을 순회 |
| [68](common-02-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 › 보행지장시설 · 상단 | 도구를 열고 입력 탭을 순회 |
| [69](walkway-operation-01-input-narrow.png) | 1024×720 | 예제 1 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [70](walkway-operation-02-details-closed-narrow.png) | 1024×720 | 예제 1 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [71](walkway-operation-03-details-open-narrow.png) | 1024×720 | 예제 1 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [72](walkway-operation-04-input-scroll-narrow.png) | 1024×720 | 예제 1 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 136px | 편람 예제를 불러와 입력 구역 표시 |
| [73](walkway-operation-05-input-narrow.png) | 1024×720 | 예제 1 | 편람 예제 입력 › 입력 › 보행지장시설 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [74](walkway-operation-06-result-narrow.png) | 1024×720 | 예제 1 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [75](walkway-operation-07-explain-step01-narrow.png) | 1024×720 | 예제 1 | 계산 설명 · 단계 1 유효폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [76](walkway-operation-08-explain-step02-narrow.png) | 1024×720 | 예제 1 | 계산 설명 · 단계 2 보행교통류율 | 결과 표 또는 계산 과정에서 단계 열기 |
| [77](walkway-operation-09-explain-step03-narrow.png) | 1024×720 | 예제 1 | 계산 설명 · 단계 3 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [78](walkway-operation-10-error-field-narrow.png) | 1024×720 | 예제 1 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [79](walkway-operation-11-error-dialog-narrow.png) | 1024×720 | 예제 1 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [80](walkway-operation-12-error-inline-narrow.png) | 1024×720 | 예제 1 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [81](walkway-operation-13-save-dialog-narrow.png) | 1024×720 | 예제 1 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [82](stairs-operation-01-input-narrow.png) | 1024×720 | 예제 2 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [83](stairs-operation-02-result-narrow.png) | 1024×720 | 예제 2 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [84](stairs-operation-03-explain-step01-narrow.png) | 1024×720 | 예제 2 | 계산 설명 · 단계 1 유효폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [85](stairs-operation-04-explain-step02-narrow.png) | 1024×720 | 예제 2 | 계산 설명 · 단계 2 보행교통류율 | 결과 표 또는 계산 과정에서 단계 열기 |
| [86](stairs-operation-05-explain-step03-narrow.png) | 1024×720 | 예제 2 | 계산 설명 · 단계 3 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [87](stairs-operation-06-error-field-narrow.png) | 1024×720 | 예제 2 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [88](stairs-operation-07-error-dialog-narrow.png) | 1024×720 | 예제 2 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [89](stairs-operation-08-error-inline-narrow.png) | 1024×720 | 예제 2 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [90](stairs-operation-09-save-dialog-narrow.png) | 1024×720 | 예제 2 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [91](waiting-operation-01-input-narrow.png) | 1024×720 | 예제 3 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [92](waiting-operation-02-result-narrow.png) | 1024×720 | 예제 3 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [93](waiting-operation-03-explain-step01-narrow.png) | 1024×720 | 예제 3 | 계산 설명 · 단계 1 점유공간 | 결과 표 또는 계산 과정에서 단계 열기 |
| [94](waiting-operation-04-explain-step02-narrow.png) | 1024×720 | 예제 3 | 계산 설명 · 단계 2 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [95](waiting-operation-05-error-field-narrow.png) | 1024×720 | 예제 3 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [96](waiting-operation-06-error-dialog-narrow.png) | 1024×720 | 예제 3 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [97](waiting-operation-07-error-inline-narrow.png) | 1024×720 | 예제 3 | 오류 확인 후 입력 위치 · 최대 대기자 수 (인)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [98](waiting-operation-08-save-dialog-narrow.png) | 1024×720 | 예제 3 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [99](walkway-design-01-input-narrow.png) | 1024×720 | 예제 4 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [100](walkway-design-02-input-narrow.png) | 1024×720 | 예제 4 | 편람 예제 입력 › 입력 › 보행지장시설 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [101](walkway-design-03-result-narrow.png) | 1024×720 | 예제 4 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [102](walkway-design-04-explain-step01-narrow.png) | 1024×720 | 예제 4 | 계산 설명 · 단계 1 필요 유효폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [103](walkway-design-05-explain-step02-narrow.png) | 1024×720 | 예제 4 | 계산 설명 · 단계 2 최소 실제폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [104](walkway-design-06-explain-step03-narrow.png) | 1024×720 | 예제 4 | 계산 설명 · 단계 3 목표 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [105](walkway-design-07-error-field-narrow.png) | 1024×720 | 예제 4 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [106](walkway-design-08-error-dialog-narrow.png) | 1024×720 | 예제 4 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [107](walkway-design-09-error-inline-narrow.png) | 1024×720 | 예제 4 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [108](walkway-design-10-save-dialog-narrow.png) | 1024×720 | 예제 4 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [109](stairs-design-01-input-narrow.png) | 1024×720 | 예제 5 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [110](stairs-design-02-details-closed-narrow.png) | 1024×720 | 예제 5 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [111](stairs-design-03-details-open-narrow.png) | 1024×720 | 예제 5 | 편람 예제 입력 › 입력 › 기본 조건 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [112](stairs-design-04-input-scroll-narrow.png) | 1024×720 | 예제 5 | 편람 예제 입력 › 입력 › 기본 조건 · 세로 스크롤 131px | 편람 예제를 불러와 입력 구역 표시 |
| [113](stairs-design-05-result-narrow.png) | 1024×720 | 예제 5 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [114](stairs-design-06-explain-step01-narrow.png) | 1024×720 | 예제 5 | 계산 설명 · 단계 1 필요 유효폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [115](stairs-design-07-explain-step02-narrow.png) | 1024×720 | 예제 5 | 계산 설명 · 단계 2 최소 실제폭 | 결과 표 또는 계산 과정에서 단계 열기 |
| [116](stairs-design-08-explain-step03-narrow.png) | 1024×720 | 예제 5 | 계산 설명 · 단계 3 목표 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [117](stairs-design-09-error-field-narrow.png) | 1024×720 | 예제 5 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [118](stairs-design-10-error-dialog-narrow.png) | 1024×720 | 예제 5 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [119](stairs-design-11-error-inline-narrow.png) | 1024×720 | 예제 5 | 오류 확인 후 입력 위치 · 첨두 15분 보행량 (인/15분)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [120](stairs-design-12-save-dialog-narrow.png) | 1024×720 | 예제 5 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [121](waiting-design-01-input-narrow.png) | 1024×720 | 예제 6 | 편람 예제 입력 › 입력 › 기본 조건 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [122](waiting-design-02-result-narrow.png) | 1024×720 | 예제 6 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [123](waiting-design-03-explain-step01-narrow.png) | 1024×720 | 예제 6 | 계산 설명 · 단계 1 필요 면적 | 결과 표 또는 계산 과정에서 단계 열기 |
| [124](waiting-design-04-explain-step02-narrow.png) | 1024×720 | 예제 6 | 계산 설명 · 단계 2 목표 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [125](waiting-design-05-error-field-narrow.png) | 1024×720 | 예제 6 | 오류 조건 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [126](waiting-design-06-error-dialog-narrow.png) | 1024×720 | 예제 6 | 입력 오류 안내 · 보행량 −1 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [127](waiting-design-07-error-inline-narrow.png) | 1024×720 | 예제 6 | 오류 확인 후 입력 위치 · 목표 대기자 수 (인)에 0 이상의 숫자를 입력하세요. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [128](waiting-design-08-save-dialog-narrow.png) | 1024×720 | 예제 6 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |

검사 하네스의 관찰 기록은 0건입니다.
