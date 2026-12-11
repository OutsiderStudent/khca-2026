# 다차로도로 · 분석 모드별 화면

Windows CI 캡처 · Windows Server 2025 · 96 DPI · d302783f. [검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48713354623)

## Claude 검토 체크포인트

- 유형 I·II·차로 수·용량의 입출력 조건을 각각 확인합니다.
- 차로폭·측방, 소구간과 교통류 조건을 화면에서 확인합니다.
- 좁은 창에서 라벨, 입력값과 단위가 읽히는지 확인합니다.
- 접힘·펼침 상태에 따라 해당 입력만 나타나는지 확인합니다.
- 결과 카드와 표, 계산 과정의 값을 대조합니다.

| 캡처 | 창 | 예제 | 화면·확인 항목 | 연 방법 |
| --- | --- | --- | --- | --- |
| [01](common-01-blank-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 상단 | 도구를 열고 입력 탭을 순회 |
| [02](common-02-blank-scroll-wide.png) | 1280×800 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 368px | 도구를 열고 입력 탭을 순회 |
| [03](type-i-operation-01-input-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [04](type-i-operation-02-details-closed-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [05](type-i-operation-03-details-open-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [06](type-i-operation-04-details-closed-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [07](type-i-operation-05-details-open-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [08](type-i-operation-06-input-scroll-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세로 스크롤 368px | 편람 예제를 불러와 입력 구역 표시 |
| [09](type-i-operation-07-result-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [10](type-i-operation-08-explain-step01-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 계산 설명 · 단계 1 예제 1 · 유형 I 운영 수요·용량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [11](type-i-operation-09-explain-step02-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 계산 설명 · 단계 2 예제 1 · 유형 I 운영 효과척도 | 결과 표 또는 계산 과정에서 단계 열기 |
| [12](type-i-operation-10-explain-step03-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 계산 설명 · 단계 3 전체 효과척도 | 결과 표 또는 계산 과정에서 단계 열기 |
| [13](type-i-operation-11-error-field-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [14](type-i-operation-12-error-dialog-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [15](type-i-operation-13-error-inline-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [16](type-i-operation-14-save-dialog-wide.png) | 1280×800 | 예제 1 · 유형 I 운영 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [17](type-ii-operation-01-input-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [18](type-ii-operation-02-details-closed-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [19](type-ii-operation-03-details-open-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [20](type-ii-operation-04-details-closed-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [21](type-ii-operation-05-details-open-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [22](type-ii-operation-06-input-scroll-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세로 스크롤 400px | 편람 예제를 불러와 입력 구역 표시 |
| [23](type-ii-operation-07-result-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [24](type-ii-operation-08-explain-step01-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 계산 설명 · 단계 1 구간 1 수요·용량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [25](type-ii-operation-09-explain-step02-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 계산 설명 · 단계 2 구간 1 효과척도 | 결과 표 또는 계산 과정에서 단계 열기 |
| [26](type-ii-operation-10-explain-step03-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 계산 설명 · 단계 3 구간 2 수요·용량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [27](type-ii-operation-11-explain-step04-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 계산 설명 · 단계 4 구간 2 효과척도 | 결과 표 또는 계산 과정에서 단계 열기 |
| [28](type-ii-operation-12-explain-step05-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 계산 설명 · 단계 5 전체 효과척도 | 결과 표 또는 계산 과정에서 단계 열기 |
| [29](type-ii-operation-13-error-field-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [30](type-ii-operation-14-error-dialog-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [31](type-ii-operation-15-error-inline-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [32](type-ii-operation-16-save-dialog-wide.png) | 1280×800 | 예제 2 · 유형 II 운영 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [33](lane-design-01-input-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [34](lane-design-02-details-closed-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [35](lane-design-03-details-open-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [36](lane-design-04-details-closed-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [37](lane-design-05-details-open-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [38](lane-design-06-input-scroll-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세로 스크롤 317px | 편람 예제를 불러와 입력 구역 표시 |
| [39](lane-design-07-result-special-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [40](lane-design-08-explain-step01-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 계산 설명 · 단계 1 첨두 설계 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [41](lane-design-09-explain-step02-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 계산 설명 · 단계 2 소요 차로 | 결과 표 또는 계산 과정에서 단계 열기 |
| [42](lane-design-10-error-field-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [43](lane-design-11-error-dialog-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [44](lane-design-12-error-inline-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [45](lane-design-13-save-dialog-wide.png) | 1280×800 | 예제 3 · 필요 차로 수 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [46](capacity-review-01-input-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [47](capacity-review-02-details-closed-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [48](capacity-review-03-details-open-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [49](capacity-review-04-details-closed-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [50](capacity-review-05-details-open-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [51](capacity-review-06-input-scroll-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세로 스크롤 401px | 편람 예제를 불러와 입력 구역 표시 |
| [52](capacity-review-07-result-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [53](capacity-review-08-result-rows-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 6행부터 | 분석 실행 후 결과 탭 순회 |
| [54](capacity-review-09-explain-step01-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 계산 설명 · 단계 1 첨두 설계 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [55](capacity-review-10-explain-step02-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 계산 설명 · 단계 2 소요 차로 | 결과 표 또는 계산 과정에서 단계 열기 |
| [56](capacity-review-11-error-field-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [57](capacity-review-12-error-dialog-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [58](capacity-review-13-error-inline-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [59](capacity-review-14-save-dialog-wide.png) | 1280×800 | 예제 4 · 설계안 용량·속도 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [60](common-01-blank-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 상단 | 도구를 열고 입력 탭을 순회 |
| [61](common-02-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 334px | 도구를 열고 입력 탭을 순회 |
| [62](common-03-blank-scroll-narrow.png) | 1024×720 | 새 분석 · 모드 공통 | 새 분석 · 모드 공통 › 입력 · 세로 스크롤 480px | 도구를 열고 입력 탭을 순회 |
| [63](type-i-operation-01-input-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [64](type-i-operation-02-details-closed-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [65](type-i-operation-03-details-open-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [66](type-i-operation-04-details-closed-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [67](type-i-operation-05-details-open-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [68](type-i-operation-06-input-scroll-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [69](type-i-operation-07-input-scroll-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 편람 예제 입력 › 입력 · 세로 스크롤 480px | 편람 예제를 불러와 입력 구역 표시 |
| [70](type-i-operation-08-result-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [71](type-i-operation-09-explain-step01-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 계산 설명 · 단계 1 예제 1 · 유형 I 운영 수요·용량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [72](type-i-operation-10-explain-step02-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 계산 설명 · 단계 2 예제 1 · 유형 I 운영 효과척도 | 결과 표 또는 계산 과정에서 단계 열기 |
| [73](type-i-operation-11-explain-step03-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 계산 설명 · 단계 3 전체 효과척도 | 결과 표 또는 계산 과정에서 단계 열기 |
| [74](type-i-operation-12-error-field-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [75](type-i-operation-13-error-dialog-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [76](type-i-operation-14-error-inline-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [77](type-i-operation-15-save-dialog-narrow.png) | 1024×720 | 예제 1 · 유형 I 운영 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [78](type-ii-operation-01-input-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [79](type-ii-operation-02-details-closed-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [80](type-ii-operation-03-details-open-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [81](type-ii-operation-04-details-closed-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [82](type-ii-operation-05-details-open-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [83](type-ii-operation-06-input-scroll-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [84](type-ii-operation-07-input-scroll-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 편람 예제 입력 › 입력 · 세로 스크롤 480px | 편람 예제를 불러와 입력 구역 표시 |
| [85](type-ii-operation-08-result-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [86](type-ii-operation-09-explain-step01-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 계산 설명 · 단계 1 구간 1 수요·용량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [87](type-ii-operation-10-explain-step02-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 계산 설명 · 단계 2 구간 1 효과척도 | 결과 표 또는 계산 과정에서 단계 열기 |
| [88](type-ii-operation-11-explain-step03-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 계산 설명 · 단계 3 구간 2 수요·용량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [89](type-ii-operation-12-explain-step04-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 계산 설명 · 단계 4 구간 2 효과척도 | 결과 표 또는 계산 과정에서 단계 열기 |
| [90](type-ii-operation-13-explain-step05-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 계산 설명 · 단계 5 전체 효과척도 | 결과 표 또는 계산 과정에서 단계 열기 |
| [91](type-ii-operation-14-error-field-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [92](type-ii-operation-15-error-dialog-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [93](type-ii-operation-16-error-inline-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [94](type-ii-operation-17-save-dialog-narrow.png) | 1024×720 | 예제 2 · 유형 II 운영 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [95](lane-design-01-input-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [96](lane-design-02-details-closed-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [97](lane-design-03-details-open-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [98](lane-design-04-details-closed-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [99](lane-design-05-details-open-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [100](lane-design-06-input-scroll-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [101](lane-design-07-input-scroll-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 편람 예제 입력 › 입력 · 세로 스크롤 397px | 편람 예제를 불러와 입력 구역 표시 |
| [102](lane-design-08-result-special-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [103](lane-design-09-explain-step01-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 계산 설명 · 단계 1 첨두 설계 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [104](lane-design-10-explain-step02-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 계산 설명 · 단계 2 소요 차로 | 결과 표 또는 계산 과정에서 단계 열기 |
| [105](lane-design-11-error-field-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [106](lane-design-12-error-dialog-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [107](lane-design-13-error-inline-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [108](lane-design-14-save-dialog-narrow.png) | 1024×720 | 예제 3 · 필요 차로 수 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |
| [109](capacity-review-01-input-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 상단 | 편람 예제를 불러와 입력 구역 표시 |
| [110](capacity-review-02-details-closed-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [111](capacity-review-03-details-open-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [112](capacity-review-04-details-closed-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세부 조건 접힘 | 세부 조건을 펼치거나 접음 |
| [113](capacity-review-05-details-open-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세부 조건 펼침 | 세부 조건을 펼치거나 접음 |
| [114](capacity-review-06-input-scroll-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세로 스크롤 334px | 편람 예제를 불러와 입력 구역 표시 |
| [115](capacity-review-07-input-scroll-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 편람 예제 입력 › 입력 · 세로 스크롤 481px | 편람 예제를 불러와 입력 구역 표시 |
| [116](capacity-review-08-result-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 결과 요약·표·사이드바(공간이 있는 창) · 상단 | 분석 실행 후 결과 탭 순회 |
| [117](capacity-review-09-result-rows-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 4행부터 | 분석 실행 후 결과 탭 순회 |
| [118](capacity-review-10-result-rows-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 결과 요약·표·사이드바(공간이 있는 창) · 산정 항목 표 7행부터 | 분석 실행 후 결과 탭 순회 |
| [119](capacity-review-11-explain-step01-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 계산 설명 · 단계 1 첨두 설계 교통량 | 결과 표 또는 계산 과정에서 단계 열기 |
| [120](capacity-review-12-explain-step02-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 계산 설명 · 단계 2 소요 차로 | 결과 표 또는 계산 과정에서 단계 열기 |
| [121](capacity-review-13-error-field-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 오류 조건 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [122](capacity-review-14-error-dialog-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 입력 오류 안내 · PHF 0 | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [123](capacity-review-15-error-inline-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. | 검사용 값을 넣어 분석 오류 안내를 열기 |
| [124](capacity-review-16-save-dialog-narrow.png) | 1024×720 | 예제 4 · 설계안 용량·속도 | 입력 수정 후 닫기 · 저장 확인 | 합성 입력을 수정하고 닫기 명령 |

검사 하네스의 관찰 기록은 0건입니다.
