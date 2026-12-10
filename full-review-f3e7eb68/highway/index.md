# 고속도로 기본구간

## Claude 검토 체크포인트

- 도로·교통 입력과 폭 자동 배치
- 편람 예제 메뉴와 권장 툴바 순서
- 관측 교통량과 평가 밀도
- 목표 서비스수준
- 설계 또는 운영 요약

## 캡처

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [화면 01](dropdown-11-1280x800.png) | 메뉴 또는 입력 목록을 펼쳤습니다. 너비와 항목을 확인합니다. |
| [화면 02](input-10-1280x800.png) | 고속도로 기본구간 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 03](input-49-1024x720.png) | 고속도로 기본구간 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 04](result-12-1280x800.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |
| [화면 05](result-50-1024x720.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |

## 모드별 Windows CI 캡처

| 순번 | 예제·화면과 확인할 것 |
| --- | --- |
| [01](common-01-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 분석 조건 · 상단 |
| [02](common-02-blank-scroll-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 분석 조건 · 세로 스크롤 230px |
| [03](common-03-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 노선·위치 · 상단 |
| [04](operation-flat-01-input-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [05](operation-flat-02-details-closed-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [06](operation-flat-03-details-open-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [07](operation-flat-04-details-closed-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [08](operation-flat-05-details-open-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [09](operation-flat-06-input-scroll-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 230px |
| [10](operation-flat-07-input-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [11](operation-flat-08-details-closed-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [12](operation-flat-09-details-open-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [13](operation-flat-10-details-closed-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [14](operation-flat-11-details-open-1280x800.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [15](operation-flat-12-result-1280x800.png) | 예제 1 · 일반 평지 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [16](operation-flat-13-explain-step01-1280x800.png) | 예제 1 · 일반 평지 · 계산 설명 · 단계 1 기본 용량 |
| [17](operation-flat-14-explain-step02-1280x800.png) | 예제 1 · 일반 평지 · 계산 설명 · 단계 2 교통류 보정 |
| [18](operation-flat-15-explain-step03-1280x800.png) | 예제 1 · 일반 평지 · 계산 설명 · 단계 3 보정 용량 |
| [19](operation-flat-16-explain-step04-1280x800.png) | 예제 1 · 일반 평지 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [20](operation-flat-17-explain-step05-1280x800.png) | 예제 1 · 일반 평지 · 계산 설명 · 단계 5 밀도 및 등급 |
| [21](operation-flat-18-error-field-1280x800.png) | 예제 1 · 일반 평지 · 오류 조건 · PHF 0 |
| [22](operation-flat-19-error-dialog-1280x800.png) | 예제 1 · 일반 평지 · 입력 오류 안내 · PHF 0 |
| [23](operation-flat-20-error-inline-1280x800.png) | 예제 1 · 일반 평지 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [24](operation-flat-21-save-dialog-1280x800.png) | 예제 1 · 일반 평지 · 입력 수정 후 닫기 · 저장 확인 |
| [25](operation-grade-01-input-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [26](operation-grade-02-details-closed-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [27](operation-grade-03-details-open-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [28](operation-grade-04-details-closed-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [29](operation-grade-05-details-open-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [30](operation-grade-06-input-scroll-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 230px |
| [31](operation-grade-07-input-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [32](operation-grade-08-details-closed-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [33](operation-grade-09-details-open-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [34](operation-grade-10-details-closed-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [35](operation-grade-11-details-open-1280x800.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [36](operation-grade-12-result-1280x800.png) | 예제 2 · 일반 경사지 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [37](operation-grade-13-explain-step01-1280x800.png) | 예제 2 · 일반 경사지 · 계산 설명 · 단계 1 기본 용량 |
| [38](operation-grade-14-explain-step02-1280x800.png) | 예제 2 · 일반 경사지 · 계산 설명 · 단계 2 교통류 보정 |
| [39](operation-grade-15-explain-step03-1280x800.png) | 예제 2 · 일반 경사지 · 계산 설명 · 단계 3 보정 용량 |
| [40](operation-grade-16-explain-step04-1280x800.png) | 예제 2 · 일반 경사지 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [41](operation-grade-17-explain-step05-1280x800.png) | 예제 2 · 일반 경사지 · 계산 설명 · 단계 5 밀도 및 등급 |
| [42](operation-grade-18-error-field-1280x800.png) | 예제 2 · 일반 경사지 · 오류 조건 · PHF 0 |
| [43](operation-grade-19-error-dialog-1280x800.png) | 예제 2 · 일반 경사지 · 입력 오류 안내 · PHF 0 |
| [44](operation-grade-20-error-inline-1280x800.png) | 예제 2 · 일반 경사지 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [45](operation-grade-21-save-dialog-1280x800.png) | 예제 2 · 일반 경사지 · 입력 수정 후 닫기 · 저장 확인 |
| [46](planning-01-input-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [47](planning-02-details-closed-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [48](planning-03-details-open-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [49](planning-04-details-closed-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [50](planning-05-details-open-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [51](planning-06-input-scroll-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 415px |
| [52](planning-07-input-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [53](planning-08-details-closed-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [54](planning-09-details-open-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [55](planning-10-details-closed-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [56](planning-11-details-open-1280x800.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [57](planning-12-result-1280x800.png) | 예제 3 · 확장 시기 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [58](planning-13-result-scroll-1280x800.png) | 예제 3 · 확장 시기 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 121px |
| [59](planning-14-explain-step01-1280x800.png) | 예제 3 · 확장 시기 · 계산 설명 · 단계 1 기본 용량 |
| [60](planning-15-explain-step02-1280x800.png) | 예제 3 · 확장 시기 · 계산 설명 · 단계 2 교통류 보정 |
| [61](planning-16-explain-step03-1280x800.png) | 예제 3 · 확장 시기 · 계산 설명 · 단계 3 보정 용량 |
| [62](planning-17-explain-step04-1280x800.png) | 예제 3 · 확장 시기 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [63](planning-18-explain-step05-1280x800.png) | 예제 3 · 확장 시기 · 계산 설명 · 단계 5 밀도 및 등급 |
| [64](planning-19-error-field-1280x800.png) | 예제 3 · 확장 시기 · 오류 조건 · PHF 0 |
| [65](planning-20-error-dialog-1280x800.png) | 예제 3 · 확장 시기 · 입력 오류 안내 · PHF 0 |
| [66](planning-21-error-inline-1280x800.png) | 예제 3 · 확장 시기 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [67](planning-22-save-dialog-1280x800.png) | 예제 3 · 확장 시기 · 입력 수정 후 닫기 · 저장 확인 |
| [68](lane-design-01-input-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [69](lane-design-02-details-closed-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [70](lane-design-03-details-open-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [71](lane-design-04-details-closed-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [72](lane-design-05-details-open-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [73](lane-design-06-input-scroll-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 166px |
| [74](lane-design-07-input-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [75](lane-design-08-details-closed-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [76](lane-design-09-details-open-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [77](lane-design-10-details-closed-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [78](lane-design-11-details-open-1280x800.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [79](lane-design-12-result-1280x800.png) | 예제 4 · 설계 차로 수 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [80](lane-design-13-result-scroll-1280x800.png) | 예제 4 · 설계 차로 수 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 134px |
| [81](lane-design-14-explain-step01-1280x800.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 1 기본 용량 |
| [82](lane-design-15-explain-step02-1280x800.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 2 교통류 보정 |
| [83](lane-design-16-explain-step03-1280x800.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 3 보정 용량 |
| [84](lane-design-17-explain-step04-1280x800.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [85](lane-design-18-explain-step05-1280x800.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 5 필요 편도 차로 |
| [86](lane-design-19-explain-step06-1280x800.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 6 밀도 및 등급 |
| [87](lane-design-20-error-field-1280x800.png) | 예제 4 · 설계 차로 수 · 오류 조건 · PHF 0 |
| [88](lane-design-21-error-dialog-1280x800.png) | 예제 4 · 설계 차로 수 · 입력 오류 안내 · PHF 0 |
| [89](lane-design-22-error-inline-1280x800.png) | 예제 4 · 설계 차로 수 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [90](lane-design-23-save-dialog-1280x800.png) | 예제 4 · 설계 차로 수 · 입력 수정 후 닫기 · 저장 확인 |
| [91](tunnel-01-input-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [92](tunnel-02-details-closed-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [93](tunnel-03-details-open-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [94](tunnel-04-details-closed-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [95](tunnel-05-details-open-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [96](tunnel-06-input-scroll-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 230px |
| [97](tunnel-07-input-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [98](tunnel-08-details-closed-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [99](tunnel-09-details-open-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [100](tunnel-10-details-closed-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [101](tunnel-11-details-open-1280x800.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [102](tunnel-12-result-1280x800.png) | 예제 5 · 터널 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [103](tunnel-13-explain-step01-1280x800.png) | 예제 5 · 터널 · 계산 설명 · 단계 1 기본 용량 |
| [104](tunnel-14-explain-step02-1280x800.png) | 예제 5 · 터널 · 계산 설명 · 단계 2 교통류 보정 |
| [105](tunnel-15-explain-step03-1280x800.png) | 예제 5 · 터널 · 계산 설명 · 단계 3 보정 용량 |
| [106](tunnel-16-explain-step04-1280x800.png) | 예제 5 · 터널 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [107](tunnel-17-explain-step05-1280x800.png) | 예제 5 · 터널 · 계산 설명 · 단계 5 밀도 및 등급 |
| [108](tunnel-18-error-field-1280x800.png) | 예제 5 · 터널 · 오류 조건 · PHF 0 |
| [109](tunnel-19-error-dialog-1280x800.png) | 예제 5 · 터널 · 입력 오류 안내 · PHF 0 |
| [110](tunnel-20-error-inline-1280x800.png) | 예제 5 · 터널 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [111](tunnel-21-save-dialog-1280x800.png) | 예제 5 · 터널 · 입력 수정 후 닫기 · 저장 확인 |
| [112](work-zone-01-input-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [113](work-zone-02-details-closed-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [114](work-zone-03-details-open-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [115](work-zone-04-details-closed-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [116](work-zone-05-details-open-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [117](work-zone-06-input-scroll-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 230px |
| [118](work-zone-07-input-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [119](work-zone-08-details-closed-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [120](work-zone-09-details-open-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [121](work-zone-10-details-closed-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [122](work-zone-11-details-open-1280x800.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [123](work-zone-12-result-1280x800.png) | 예제 6 · 공사 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [124](work-zone-13-explain-step01-1280x800.png) | 예제 6 · 공사 · 계산 설명 · 단계 1 기본 용량 |
| [125](work-zone-14-explain-step02-1280x800.png) | 예제 6 · 공사 · 계산 설명 · 단계 2 교통류 보정 |
| [126](work-zone-15-explain-step03-1280x800.png) | 예제 6 · 공사 · 계산 설명 · 단계 3 보정 용량 |
| [127](work-zone-16-explain-step04-1280x800.png) | 예제 6 · 공사 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [128](work-zone-17-explain-step05-1280x800.png) | 예제 6 · 공사 · 계산 설명 · 단계 5 밀도 및 등급 |
| [129](work-zone-18-error-field-1280x800.png) | 예제 6 · 공사 · 오류 조건 · PHF 0 |
| [130](work-zone-19-error-dialog-1280x800.png) | 예제 6 · 공사 · 입력 오류 안내 · PHF 0 |
| [131](work-zone-20-error-inline-1280x800.png) | 예제 6 · 공사 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [132](work-zone-21-save-dialog-1280x800.png) | 예제 6 · 공사 · 입력 수정 후 닫기 · 저장 확인 |
| [133](common-01-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 분석 조건 · 상단 |
| [134](common-02-blank-scroll-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 분석 조건 · 세로 스크롤 310px |
| [135](common-03-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 › 노선·위치 · 상단 |
| [136](operation-flat-01-input-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [137](operation-flat-02-details-closed-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [138](operation-flat-03-details-open-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [139](operation-flat-04-details-closed-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [140](operation-flat-05-details-open-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [141](operation-flat-06-input-scroll-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 310px |
| [142](operation-flat-07-input-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [143](operation-flat-08-details-closed-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [144](operation-flat-09-details-open-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [145](operation-flat-10-details-closed-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [146](operation-flat-11-details-open-1024x720.png) | 예제 1 · 일반 평지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [147](operation-flat-12-result-1024x720.png) | 예제 1 · 일반 평지 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [148](operation-flat-13-result-scroll-1024x720.png) | 예제 1 · 일반 평지 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 19px |
| [149](operation-flat-14-explain-step01-1024x720.png) | 예제 1 · 일반 평지 · 계산 설명 · 단계 1 기본 용량 |
| [150](operation-flat-15-explain-step02-1024x720.png) | 예제 1 · 일반 평지 · 계산 설명 · 단계 2 교통류 보정 |
| [151](operation-flat-16-explain-step03-1024x720.png) | 예제 1 · 일반 평지 · 계산 설명 · 단계 3 보정 용량 |
| [152](operation-flat-17-explain-step04-1024x720.png) | 예제 1 · 일반 평지 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [153](operation-flat-18-explain-step05-1024x720.png) | 예제 1 · 일반 평지 · 계산 설명 · 단계 5 밀도 및 등급 |
| [154](operation-flat-19-error-field-1024x720.png) | 예제 1 · 일반 평지 · 오류 조건 · PHF 0 |
| [155](operation-flat-20-error-dialog-1024x720.png) | 예제 1 · 일반 평지 · 입력 오류 안내 · PHF 0 |
| [156](operation-flat-21-error-inline-1024x720.png) | 예제 1 · 일반 평지 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [157](operation-flat-22-save-dialog-1024x720.png) | 예제 1 · 일반 평지 · 입력 수정 후 닫기 · 저장 확인 |
| [158](operation-grade-01-input-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [159](operation-grade-02-details-closed-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [160](operation-grade-03-details-open-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [161](operation-grade-04-details-closed-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [162](operation-grade-05-details-open-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [163](operation-grade-06-input-scroll-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 310px |
| [164](operation-grade-07-input-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [165](operation-grade-08-details-closed-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [166](operation-grade-09-details-open-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [167](operation-grade-10-details-closed-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [168](operation-grade-11-details-open-1024x720.png) | 예제 2 · 일반 경사지 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [169](operation-grade-12-result-1024x720.png) | 예제 2 · 일반 경사지 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [170](operation-grade-13-result-scroll-1024x720.png) | 예제 2 · 일반 경사지 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 49px |
| [171](operation-grade-14-explain-step01-1024x720.png) | 예제 2 · 일반 경사지 · 계산 설명 · 단계 1 기본 용량 |
| [172](operation-grade-15-explain-step02-1024x720.png) | 예제 2 · 일반 경사지 · 계산 설명 · 단계 2 교통류 보정 |
| [173](operation-grade-16-explain-step03-1024x720.png) | 예제 2 · 일반 경사지 · 계산 설명 · 단계 3 보정 용량 |
| [174](operation-grade-17-explain-step04-1024x720.png) | 예제 2 · 일반 경사지 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [175](operation-grade-18-explain-step05-1024x720.png) | 예제 2 · 일반 경사지 · 계산 설명 · 단계 5 밀도 및 등급 |
| [176](operation-grade-19-error-field-1024x720.png) | 예제 2 · 일반 경사지 · 오류 조건 · PHF 0 |
| [177](operation-grade-20-error-dialog-1024x720.png) | 예제 2 · 일반 경사지 · 입력 오류 안내 · PHF 0 |
| [178](operation-grade-21-error-inline-1024x720.png) | 예제 2 · 일반 경사지 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [179](operation-grade-22-save-dialog-1024x720.png) | 예제 2 · 일반 경사지 · 입력 수정 후 닫기 · 저장 확인 |
| [180](planning-01-input-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [181](planning-02-details-closed-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [182](planning-03-details-open-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [183](planning-04-details-closed-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [184](planning-05-details-open-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [185](planning-06-input-scroll-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 347px |
| [186](planning-07-input-scroll-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 495px |
| [187](planning-08-input-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [188](planning-09-details-closed-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [189](planning-10-details-open-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [190](planning-11-details-closed-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [191](planning-12-details-open-1024x720.png) | 예제 3 · 확장 시기 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [192](planning-13-result-1024x720.png) | 예제 3 · 확장 시기 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [193](planning-14-result-scroll-1024x720.png) | 예제 3 · 확장 시기 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 191px |
| [194](planning-15-result-scroll-1024x720.png) | 예제 3 · 확장 시기 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 201px |
| [195](planning-16-explain-step01-1024x720.png) | 예제 3 · 확장 시기 · 계산 설명 · 단계 1 기본 용량 |
| [196](planning-17-explain-step02-1024x720.png) | 예제 3 · 확장 시기 · 계산 설명 · 단계 2 교통류 보정 |
| [197](planning-18-explain-step03-1024x720.png) | 예제 3 · 확장 시기 · 계산 설명 · 단계 3 보정 용량 |
| [198](planning-19-explain-step04-1024x720.png) | 예제 3 · 확장 시기 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [199](planning-20-explain-step05-1024x720.png) | 예제 3 · 확장 시기 · 계산 설명 · 단계 5 밀도 및 등급 |
| [200](planning-21-error-field-1024x720.png) | 예제 3 · 확장 시기 · 오류 조건 · PHF 0 |
| [201](planning-22-error-dialog-1024x720.png) | 예제 3 · 확장 시기 · 입력 오류 안내 · PHF 0 |
| [202](planning-23-error-inline-1024x720.png) | 예제 3 · 확장 시기 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [203](planning-24-save-dialog-1024x720.png) | 예제 3 · 확장 시기 · 입력 수정 후 닫기 · 저장 확인 |
| [204](lane-design-01-input-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [205](lane-design-02-details-closed-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [206](lane-design-03-details-open-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [207](lane-design-04-details-closed-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [208](lane-design-05-details-open-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [209](lane-design-06-input-scroll-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 244px |
| [210](lane-design-07-input-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [211](lane-design-08-details-closed-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [212](lane-design-09-details-open-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [213](lane-design-10-details-closed-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [214](lane-design-11-details-open-1024x720.png) | 예제 4 · 설계 차로 수 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [215](lane-design-12-result-1024x720.png) | 예제 4 · 설계 차로 수 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [216](lane-design-13-result-scroll-1024x720.png) | 예제 4 · 설계 차로 수 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 191px |
| [217](lane-design-14-result-scroll-1024x720.png) | 예제 4 · 설계 차로 수 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 214px |
| [218](lane-design-15-explain-step01-1024x720.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 1 기본 용량 |
| [219](lane-design-16-explain-step02-1024x720.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 2 교통류 보정 |
| [220](lane-design-17-explain-step03-1024x720.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 3 보정 용량 |
| [221](lane-design-18-explain-step04-1024x720.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [222](lane-design-19-explain-step05-1024x720.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 5 필요 편도 차로 |
| [223](lane-design-20-explain-step06-1024x720.png) | 예제 4 · 설계 차로 수 · 계산 설명 · 단계 6 밀도 및 등급 |
| [224](lane-design-21-error-field-1024x720.png) | 예제 4 · 설계 차로 수 · 오류 조건 · PHF 0 |
| [225](lane-design-22-error-dialog-1024x720.png) | 예제 4 · 설계 차로 수 · 입력 오류 안내 · PHF 0 |
| [226](lane-design-23-error-inline-1024x720.png) | 예제 4 · 설계 차로 수 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [227](lane-design-24-save-dialog-1024x720.png) | 예제 4 · 설계 차로 수 · 입력 수정 후 닫기 · 저장 확인 |
| [228](tunnel-01-input-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [229](tunnel-02-details-closed-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [230](tunnel-03-details-open-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [231](tunnel-04-details-closed-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [232](tunnel-05-details-open-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [233](tunnel-06-input-scroll-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 310px |
| [234](tunnel-07-input-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [235](tunnel-08-details-closed-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [236](tunnel-09-details-open-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [237](tunnel-10-details-closed-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [238](tunnel-11-details-open-1024x720.png) | 예제 5 · 터널 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [239](tunnel-12-result-1024x720.png) | 예제 5 · 터널 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [240](tunnel-13-result-scroll-1024x720.png) | 예제 5 · 터널 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 49px |
| [241](tunnel-14-explain-step01-1024x720.png) | 예제 5 · 터널 · 계산 설명 · 단계 1 기본 용량 |
| [242](tunnel-15-explain-step02-1024x720.png) | 예제 5 · 터널 · 계산 설명 · 단계 2 교통류 보정 |
| [243](tunnel-16-explain-step03-1024x720.png) | 예제 5 · 터널 · 계산 설명 · 단계 3 보정 용량 |
| [244](tunnel-17-explain-step04-1024x720.png) | 예제 5 · 터널 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [245](tunnel-18-explain-step05-1024x720.png) | 예제 5 · 터널 · 계산 설명 · 단계 5 밀도 및 등급 |
| [246](tunnel-19-error-field-1024x720.png) | 예제 5 · 터널 · 오류 조건 · PHF 0 |
| [247](tunnel-20-error-dialog-1024x720.png) | 예제 5 · 터널 · 입력 오류 안내 · PHF 0 |
| [248](tunnel-21-error-inline-1024x720.png) | 예제 5 · 터널 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [249](tunnel-22-save-dialog-1024x720.png) | 예제 5 · 터널 · 입력 수정 후 닫기 · 저장 확인 |
| [250](work-zone-01-input-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 상단 |
| [251](work-zone-02-details-closed-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [252](work-zone-03-details-open-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [253](work-zone-04-details-closed-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 접힘 |
| [254](work-zone-05-details-open-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 세부 조건 펼침 |
| [255](work-zone-06-input-scroll-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 분석 조건 · 세로 스크롤 310px |
| [256](work-zone-07-input-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 노선·위치 · 상단 |
| [257](work-zone-08-details-closed-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [258](work-zone-09-details-open-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [259](work-zone-10-details-closed-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 접힘 |
| [260](work-zone-11-details-open-1024x720.png) | 예제 6 · 공사 · 편람 예제 입력 › 입력 › 노선·위치 · 세부 조건 펼침 |
| [261](work-zone-12-result-1024x720.png) | 예제 6 · 공사 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [262](work-zone-13-result-scroll-1024x720.png) | 예제 6 · 공사 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 79px |
| [263](work-zone-14-explain-step01-1024x720.png) | 예제 6 · 공사 · 계산 설명 · 단계 1 기본 용량 |
| [264](work-zone-15-explain-step02-1024x720.png) | 예제 6 · 공사 · 계산 설명 · 단계 2 교통류 보정 |
| [265](work-zone-16-explain-step03-1024x720.png) | 예제 6 · 공사 · 계산 설명 · 단계 3 보정 용량 |
| [266](work-zone-17-explain-step04-1024x720.png) | 예제 6 · 공사 · 계산 설명 · 단계 4 교통량 대 용량비 |
| [267](work-zone-18-explain-step05-1024x720.png) | 예제 6 · 공사 · 계산 설명 · 단계 5 밀도 및 등급 |
| [268](work-zone-19-error-field-1024x720.png) | 예제 6 · 공사 · 오류 조건 · PHF 0 |
| [269](work-zone-20-error-dialog-1024x720.png) | 예제 6 · 공사 · 입력 오류 안내 · PHF 0 |
| [270](work-zone-21-error-inline-1024x720.png) | 예제 6 · 공사 · 오류 확인 후 입력 위치 · 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다. |
| [271](work-zone-22-save-dialog-1024x720.png) | 예제 6 · 공사 · 입력 수정 후 닫기 · 저장 확인 |

## 계산서 페이지 · Linux 렌더

| 순번 | 예제와 결과 쪽 |
| --- | --- |
| [01](operation-flat-report-excel-page01-1280x800.png) | 예제 1 · 일반 평지 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](operation-flat-report-excel-page02-1280x800.png) | 예제 1 · 일반 평지 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [03](operation-flat-report-pdf-page01-1280x800.png) | 예제 1 · 일반 평지 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [04](operation-flat-report-pdf-page02-1280x800.png) | 예제 1 · 일반 평지 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [05](operation-grade-report-excel-page01-1280x800.png) | 예제 2 · 일반 경사지 · report-excel 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](operation-grade-report-excel-page02-1280x800.png) | 예제 2 · 일반 경사지 · report-excel 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [07](operation-grade-report-excel-page03-1280x800.png) | 예제 2 · 일반 경사지 · report-excel 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [08](operation-grade-report-pdf-page01-1280x800.png) | 예제 2 · 일반 경사지 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [09](operation-grade-report-pdf-page02-1280x800.png) | 예제 2 · 일반 경사지 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [10](planning-report-excel-page01-1280x800.png) | 예제 3 · 확장 시기 · report-excel 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [11](planning-report-excel-page02-1280x800.png) | 예제 3 · 확장 시기 · report-excel 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [12](planning-report-excel-page03-1280x800.png) | 예제 3 · 확장 시기 · report-excel 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [13](planning-report-pdf-page01-1280x800.png) | 예제 3 · 확장 시기 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [14](planning-report-pdf-page02-1280x800.png) | 예제 3 · 확장 시기 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [15](lane-design-report-excel-page01-1280x800.png) | 예제 4 · 설계 차로 수 · report-excel 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [16](lane-design-report-excel-page02-1280x800.png) | 예제 4 · 설계 차로 수 · report-excel 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [17](lane-design-report-excel-page03-1280x800.png) | 예제 4 · 설계 차로 수 · report-excel 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [18](lane-design-report-pdf-page01-1280x800.png) | 예제 4 · 설계 차로 수 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [19](lane-design-report-pdf-page02-1280x800.png) | 예제 4 · 설계 차로 수 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [20](tunnel-report-excel-page01-1280x800.png) | 예제 5 · 터널 · report-excel 1/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [21](tunnel-report-excel-page02-1280x800.png) | 예제 5 · 터널 · report-excel 2/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [22](tunnel-report-excel-page03-1280x800.png) | 예제 5 · 터널 · report-excel 3/3쪽 · 150dpi · 1280×800에서 내보냄 |
| [23](tunnel-report-pdf-page01-1280x800.png) | 예제 5 · 터널 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [24](tunnel-report-pdf-page02-1280x800.png) | 예제 5 · 터널 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [25](work-zone-report-excel-page01-1280x800.png) | 예제 6 · 공사 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [26](work-zone-report-excel-page02-1280x800.png) | 예제 6 · 공사 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [27](work-zone-report-pdf-page01-1280x800.png) | 예제 6 · 공사 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [28](work-zone-report-pdf-page02-1280x800.png) | 예제 6 · 공사 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [01](operation-flat-report-excel-page01-1280x800.png) | 예제 1 · 일반 평지 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](operation-flat-report-excel-page02-1280x800.png) | 예제 1 · 일반 평지 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [03](operation-flat-report-pdf-page01-1280x800.png) | 예제 1 · 일반 평지 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [04](operation-flat-report-pdf-page02-1280x800.png) | 예제 1 · 일반 평지 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [05](operation-grade-report-excel-page01-1280x800.png) | 예제 2 · 일반 경사지 · report-excel 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](operation-grade-report-excel-page02-1280x800.png) | 예제 2 · 일반 경사지 · report-excel 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [07](operation-grade-report-excel-page03-1280x800.png) | 예제 2 · 일반 경사지 · report-excel 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [08](operation-grade-report-pdf-page01-1280x800.png) | 예제 2 · 일반 경사지 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [09](operation-grade-report-pdf-page02-1280x800.png) | 예제 2 · 일반 경사지 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [10](planning-report-excel-page01-1280x800.png) | 예제 3 · 확장 시기 · report-excel 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [11](planning-report-excel-page02-1280x800.png) | 예제 3 · 확장 시기 · report-excel 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [12](planning-report-excel-page03-1280x800.png) | 예제 3 · 확장 시기 · report-excel 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [13](planning-report-pdf-page01-1280x800.png) | 예제 3 · 확장 시기 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [14](planning-report-pdf-page02-1280x800.png) | 예제 3 · 확장 시기 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [15](lane-design-report-excel-page01-1280x800.png) | 예제 4 · 설계 차로 수 · report-excel 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [16](lane-design-report-excel-page02-1280x800.png) | 예제 4 · 설계 차로 수 · report-excel 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [17](lane-design-report-excel-page03-1280x800.png) | 예제 4 · 설계 차로 수 · report-excel 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [18](lane-design-report-pdf-page01-1280x800.png) | 예제 4 · 설계 차로 수 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [19](lane-design-report-pdf-page02-1280x800.png) | 예제 4 · 설계 차로 수 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [20](tunnel-report-excel-page01-1280x800.png) | 예제 5 · 터널 · report-excel 1/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [21](tunnel-report-excel-page02-1280x800.png) | 예제 5 · 터널 · report-excel 2/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [22](tunnel-report-excel-page03-1280x800.png) | 예제 5 · 터널 · report-excel 3/3쪽 · 150dpi · 1024×720에서 내보냄 |
| [23](tunnel-report-pdf-page01-1280x800.png) | 예제 5 · 터널 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [24](tunnel-report-pdf-page02-1280x800.png) | 예제 5 · 터널 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [25](work-zone-report-excel-page01-1280x800.png) | 예제 6 · 공사 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [26](work-zone-report-excel-page02-1280x800.png) | 예제 6 · 공사 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [27](work-zone-report-pdf-page01-1280x800.png) | 예제 6 · 공사 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [28](work-zone-report-pdf-page02-1280x800.png) | 예제 6 · 공사 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
