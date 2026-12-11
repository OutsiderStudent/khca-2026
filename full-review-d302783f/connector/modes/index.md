# 연결로 접속부 · 분석 모드별 화면

Windows CI 캡처 · Windows Server 2025 · 96 DPI · d302783f. [검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48713354623)

## Claude 검토 체크포인트

- 합류·분류·독립부·가속차로의 입출력 조건을 각각 확인합니다.
- 형태, 영향권 밀도와 판정 열을 화면에서 확인합니다.
- 좁은 창에서 라벨, 입력값과 단위가 읽히는지 확인합니다.
- 접힘·펼침 상태에 따라 해당 입력만 나타나는지 확인합니다.
- 결과 카드와 표, 계산 과정의 값을 대조합니다.

| 캡처 | 창 | 예제 | 화면·확인 항목 | 연 방법 |
| --- | --- | --- | --- | --- |
| [01](common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 상단 | 도구를 열고 입력 탭을 순회 |
| [02](common-02-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 446px | 도구를 열고 입력 탭을 순회 |
| [03](common-03-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 517px | 도구를 열고 입력 탭을 순회 |
| [04](diverge-01-input-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [05](diverge-02-details-closed-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [06](diverge-03-details-open-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [07](diverge-04-details-closed-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [08](diverge-05-details-open-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [09](diverge-06-input-scroll-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세로 스크롤 446px | 편람 예제를 불러와 입력 구역 표시 |
| [10](diverge-07-input-scroll-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세로 스크롤 606px | 편람 예제를 불러와 입력 구역 표시 |
| [11](diverge-08-result-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [12](diverge-09-result-scroll-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 85px | 분석 실행 후 결과 탭 순회 |
| [13](diverge-10-explain-step01-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 1 보정 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [14](diverge-11-explain-step02-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 2 분류 직전 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [15](diverge-12-explain-step03-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 3 분류 직후 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [16](diverge-13-explain-step04-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 4 분류 영향권 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [17](diverge-14-explain-step05-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 5 유출 연결로 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [18](diverge-15-explain-step06-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 6 영향권 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [19](diverge-16-explain-step07-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 7 밀도와 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [20](diverge-17-error-field-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [21](diverge-18-error-dialog-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [22](diverge-19-error-inline-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [23](diverge-20-save-dialog-wide.png) | 1280×800 | 예제 1 · 연속 구간 분류부 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [24](merge-01-input-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [25](merge-02-details-closed-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [26](merge-03-details-open-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [27](merge-04-details-closed-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [28](merge-05-details-open-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [29](merge-06-input-scroll-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세로 스크롤 414px | 편람 예제를 불러와 입력 구역 표시 |
| [30](merge-07-input-scroll-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세로 스크롤 638px | 편람 예제를 불러와 입력 구역 표시 |
| [31](merge-08-result-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [32](merge-09-result-scroll-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 87px | 분석 실행 후 결과 탭 순회 |
| [33](merge-10-explain-step01-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 1 보정 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [34](merge-11-explain-step02-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [35](merge-12-explain-step03-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 3 합류 영향권 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [36](merge-13-explain-step04-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 4 유입 연결로 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [37](merge-14-explain-step05-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 5 영향권 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [38](merge-15-explain-step06-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 6 밀도와 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [39](merge-16-error-field-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [40](merge-17-error-dialog-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [41](merge-18-error-inline-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [42](merge-19-save-dialog-wide.png) | 1280×800 | 예제 2 · 연속 구간 합류부 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [43](independent-merge-01-input-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [44](independent-merge-02-details-closed-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [45](independent-merge-03-details-open-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [46](independent-merge-04-details-closed-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [47](independent-merge-05-details-open-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [48](independent-merge-06-input-scroll-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세로 스크롤 414px | 편람 예제를 불러와 입력 구역 표시 |
| [49](independent-merge-07-input-scroll-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세로 스크롤 549px | 편람 예제를 불러와 입력 구역 표시 |
| [50](independent-merge-08-result-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [51](independent-merge-09-result-scroll-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 27px | 분석 실행 후 결과 탭 순회 |
| [52](independent-merge-10-explain-step01-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 1 보정 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [53](independent-merge-11-explain-step02-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [54](independent-merge-12-explain-step03-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 3 합류 영향권 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [55](independent-merge-13-explain-step04-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 4 유입 연결로 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [56](independent-merge-14-explain-step05-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 5 영향권 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [57](independent-merge-15-explain-step06-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 6 밀도와 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [58](independent-merge-16-error-field-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [59](independent-merge-17-error-dialog-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [60](independent-merge-18-error-inline-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [61](independent-merge-19-save-dialog-wide.png) | 1280×800 | 예제 3 · 본선 2차로 독립 합류부 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [62](independent-diverge-01-input-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [63](independent-diverge-02-details-closed-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [64](independent-diverge-03-details-open-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [65](independent-diverge-04-details-closed-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [66](independent-diverge-05-details-open-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [67](independent-diverge-06-input-scroll-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세로 스크롤 414px | 편람 예제를 불러와 입력 구역 표시 |
| [68](independent-diverge-07-input-scroll-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세로 스크롤 549px | 편람 예제를 불러와 입력 구역 표시 |
| [69](independent-diverge-08-result-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [70](independent-diverge-09-result-scroll-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 57px | 분석 실행 후 결과 탭 순회 |
| [71](independent-diverge-10-explain-step01-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 1 보정 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [72](independent-diverge-11-explain-step02-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 2 분류 직전 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [73](independent-diverge-12-explain-step03-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 3 분류 직후 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [74](independent-diverge-13-explain-step04-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 4 분류 영향권 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [75](independent-diverge-14-explain-step05-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 5 유출 연결로 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [76](independent-diverge-15-explain-step06-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 6 영향권 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [77](independent-diverge-16-explain-step07-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 7 밀도와 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [78](independent-diverge-17-error-field-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [79](independent-diverge-18-error-dialog-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [80](independent-diverge-19-error-inline-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [81](independent-diverge-20-save-dialog-wide.png) | 1280×800 | 예제 4 · 본선 4차로 독립 분류부 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [82](acceleration-design-01-input-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [83](acceleration-design-02-details-closed-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [84](acceleration-design-03-details-open-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [85](acceleration-design-04-details-closed-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [86](acceleration-design-05-details-open-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [87](acceleration-design-06-input-scroll-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세로 스크롤 414px | 편람 예제를 불러와 입력 구역 표시 |
| [88](acceleration-design-07-input-scroll-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세로 스크롤 638px | 편람 예제를 불러와 입력 구역 표시 |
| [89](acceleration-design-08-result-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [90](acceleration-design-09-result-scroll-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 219px | 분석 실행 후 결과 탭 순회 |
| [91](acceleration-design-10-explain-step01-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 1 보정 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [92](acceleration-design-11-explain-step02-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [93](acceleration-design-12-explain-step03-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 3 합류 영향권 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [94](acceleration-design-13-explain-step04-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 4 유입 연결로 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [95](acceleration-design-14-explain-step05-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 5 영향권 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [96](acceleration-design-15-explain-step06-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 6 밀도와 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [97](acceleration-design-16-explain-step07-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 7 가속차로 길이 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [98](acceleration-design-17-error-field-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [99](acceleration-design-18-error-dialog-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [100](acceleration-design-19-error-inline-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [101](acceleration-design-20-save-dialog-wide.png) | 1280×800 | 예제 5 · 가속차로 길이 설계 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [102](common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 상단 | 도구를 열고 입력 탭을 순회 |
| [103](common-02-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 334px | 도구를 열고 입력 탭을 순회 |
| [104](common-03-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 629px | 도구를 열고 입력 탭을 순회 |
| [105](diverge-01-input-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [106](diverge-02-details-closed-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [107](diverge-03-details-open-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [108](diverge-04-details-closed-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [109](diverge-05-details-open-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [110](diverge-06-input-scroll-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [111](diverge-07-input-scroll-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세로 스크롤 668px | 편람 예제를 불러와 입력 구역 표시 |
| [112](diverge-08-input-scroll-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 편람 예제 입력 › 입력 · 세로 스크롤 718px | 편람 예제를 불러와 입력 구역 표시 |
| [113](diverge-09-result-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [114](diverge-10-result-scroll-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 197px | 분석 실행 후 결과 탭 순회 |
| [115](diverge-11-explain-step01-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 1 보정 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [116](diverge-12-explain-step02-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 2 분류 직전 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [117](diverge-13-explain-step03-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 3 분류 직후 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [118](diverge-14-explain-step04-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 4 분류 영향권 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [119](diverge-15-explain-step05-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 5 유출 연결로 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [120](diverge-16-explain-step06-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 6 영향권 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [121](diverge-17-explain-step07-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 계산 설명 · 단계 7 밀도와 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [122](diverge-18-error-field-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [123](diverge-19-error-dialog-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [124](diverge-20-error-inline-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [125](diverge-21-save-dialog-narrow.png) | 1024×720 | 예제 1 · 연속 구간 분류부 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [126](merge-01-input-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [127](merge-02-details-closed-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [128](merge-03-details-open-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [129](merge-04-details-closed-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [130](merge-05-details-open-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [131](merge-06-input-scroll-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [132](merge-07-input-scroll-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세로 스크롤 668px | 편람 예제를 불러와 입력 구역 표시 |
| [133](merge-08-input-scroll-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 편람 예제 입력 › 입력 · 세로 스크롤 718px | 편람 예제를 불러와 입력 구역 표시 |
| [134](merge-09-result-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [135](merge-10-result-scroll-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 167px | 분석 실행 후 결과 탭 순회 |
| [136](merge-11-explain-step01-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 1 보정 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [137](merge-12-explain-step02-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [138](merge-13-explain-step03-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 3 합류 영향권 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [139](merge-14-explain-step04-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 4 유입 연결로 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [140](merge-15-explain-step05-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 5 영향권 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [141](merge-16-explain-step06-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 계산 설명 · 단계 6 밀도와 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [142](merge-17-error-field-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [143](merge-18-error-dialog-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [144](merge-19-error-inline-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [145](merge-20-save-dialog-narrow.png) | 1024×720 | 예제 2 · 연속 구간 합류부 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [146](independent-merge-01-input-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [147](independent-merge-02-details-closed-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [148](independent-merge-03-details-open-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [149](independent-merge-04-details-closed-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [150](independent-merge-05-details-open-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [151](independent-merge-06-input-scroll-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [152](independent-merge-07-input-scroll-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 편람 예제 입력 › 입력 · 세로 스크롤 629px | 편람 예제를 불러와 입력 구역 표시 |
| [153](independent-merge-08-result-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [154](independent-merge-09-result-scroll-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 107px | 분석 실행 후 결과 탭 순회 |
| [155](independent-merge-10-explain-step01-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 1 보정 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [156](independent-merge-11-explain-step02-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [157](independent-merge-12-explain-step03-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 3 합류 영향권 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [158](independent-merge-13-explain-step04-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 4 유입 연결로 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [159](independent-merge-14-explain-step05-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 5 영향권 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [160](independent-merge-15-explain-step06-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 계산 설명 · 단계 6 밀도와 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [161](independent-merge-16-error-field-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [162](independent-merge-17-error-dialog-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [163](independent-merge-18-error-inline-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [164](independent-merge-19-save-dialog-narrow.png) | 1024×720 | 예제 3 · 본선 2차로 독립 합류부 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [165](independent-diverge-01-input-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [166](independent-diverge-02-details-closed-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [167](independent-diverge-03-details-open-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [168](independent-diverge-04-details-closed-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [169](independent-diverge-05-details-open-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [170](independent-diverge-06-input-scroll-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [171](independent-diverge-07-input-scroll-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 편람 예제 입력 › 입력 · 세로 스크롤 629px | 편람 예제를 불러와 입력 구역 표시 |
| [172](independent-diverge-08-result-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [173](independent-diverge-09-result-scroll-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 137px | 분석 실행 후 결과 탭 순회 |
| [174](independent-diverge-10-explain-step01-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 1 보정 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [175](independent-diverge-11-explain-step02-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 2 분류 직전 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [176](independent-diverge-12-explain-step03-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 3 분류 직후 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [177](independent-diverge-13-explain-step04-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 4 분류 영향권 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [178](independent-diverge-14-explain-step05-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 5 유출 연결로 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [179](independent-diverge-15-explain-step06-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 6 영향권 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [180](independent-diverge-16-explain-step07-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 계산 설명 · 단계 7 밀도와 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [181](independent-diverge-17-error-field-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [182](independent-diverge-18-error-dialog-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [183](independent-diverge-19-error-inline-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [184](independent-diverge-20-save-dialog-narrow.png) | 1024×720 | 예제 4 · 본선 4차로 독립 분류부 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [185](acceleration-design-01-input-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [186](acceleration-design-02-details-closed-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [187](acceleration-design-03-details-open-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [188](acceleration-design-04-details-closed-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [189](acceleration-design-05-details-open-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [190](acceleration-design-06-input-scroll-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [191](acceleration-design-07-input-scroll-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세로 스크롤 668px | 편람 예제를 불러와 입력 구역 표시 |
| [192](acceleration-design-08-input-scroll-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 편람 예제 입력 › 입력 · 세로 스크롤 718px | 편람 예제를 불러와 입력 구역 표시 |
| [193](acceleration-design-09-result-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [194](acceleration-design-10-result-scroll-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 143px | 분석 실행 후 결과 탭 순회 |
| [195](acceleration-design-11-result-scroll-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 286px | 분석 실행 후 결과 탭 순회 |
| [196](acceleration-design-12-result-scroll-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 299px | 분석 실행 후 결과 탭 순회 |
| [197](acceleration-design-13-explain-step01-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 1 보정 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [198](acceleration-design-14-explain-step02-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 2 합류 직후 본선 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [199](acceleration-design-15-explain-step03-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 3 합류 영향권 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [200](acceleration-design-16-explain-step04-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 4 유입 연결로 용량 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [201](acceleration-design-17-explain-step05-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 5 영향권 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [202](acceleration-design-18-explain-step06-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 6 밀도와 서비스수준 | 결과 표 또는 계산 과정에서 단계 열기 |
| [203](acceleration-design-19-explain-step07-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 계산 설명 · 단계 7 가속차로 길이 검토 | 결과 표 또는 계산 과정에서 단계 열기 |
| [204](acceleration-design-20-error-field-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [205](acceleration-design-21-error-dialog-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [206](acceleration-design-22-error-inline-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [207](acceleration-design-23-save-dialog-narrow.png) | 1024×720 | 예제 5 · 가속차로 길이 설계 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |

검사 하네스의 관찰 기록은 0건입니다.
