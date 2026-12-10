# 엇갈림구간

## Claude 검토 체크포인트

- 관측값 사용 토글
- 구간·검토 길이의 소수 자릿수
- 목표 판정과 기본 LOS
- KHCS 비교와 기본 평가의 구분
- 용량 초과 안내

## 캡처

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [화면 01](dropdown-17-1280x800.png) | 메뉴 또는 입력 목록을 펼쳤습니다. 너비와 항목을 확인합니다. |
| [화면 02](input-16-1280x800.png) | 엇갈림구간 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 03](input-53-1024x720.png) | 엇갈림구간 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 04](result-18-1280x800.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |
| [화면 05](result-54-1024x720.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |

## 모드별 Windows CI 캡처

| 순번 | 예제·화면과 확인할 것 |
| --- | --- |
| [01](common-01-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 상단 |
| [02](common-02-blank-scroll-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 446px |
| [03](common-03-blank-scroll-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 456px |
| [04](a1-design-01-input-1280x800.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 상단 |
| [05](a1-design-02-details-closed-1280x800.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [06](a1-design-03-details-open-1280x800.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [07](a1-design-04-details-closed-1280x800.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [08](a1-design-05-details-open-1280x800.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [09](a1-design-06-details-closed-1280x800.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [10](a1-design-07-details-open-1280x800.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [11](a1-design-08-input-scroll-1280x800.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세로 스크롤 437px |
| [12](a1-design-09-result-special-1280x800.png) | 예제 1 · A1 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [13](a1-design-10-result-special-scroll-1280x800.png) | 예제 1 · A1 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 252px |
| [14](a1-design-11-result-special-scroll-1280x800.png) | 예제 1 · A1 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 253px |
| [15](a1-design-12-explain-step01-1280x800.png) | 예제 1 · A1 길이 설계 · 계산 설명 · 단계 1 수요 보정 |
| [16](a1-design-13-explain-step02-1280x800.png) | 예제 1 · A1 길이 설계 · 계산 설명 · 단계 2 엇갈림 비율 |
| [17](a1-design-14-explain-step03-1280x800.png) | 예제 1 · A1 길이 설계 · 계산 설명 · 단계 3 교통류별 속도 |
| [18](a1-design-15-explain-step04-1280x800.png) | 예제 1 · A1 길이 설계 · 계산 설명 · 단계 4 밀도와 서비스수준 |
| [19](a1-design-16-explain-step05-1280x800.png) | 예제 1 · A1 길이 설계 · 계산 설명 · 단계 5 설계 길이 채택 |
| [20](a1-design-17-error-field-1280x800.png) | 예제 1 · A1 길이 설계 · 오류 조건 · 중차량 비율 합계 100% 초과 |
| [21](a1-design-18-error-dialog-1280x800.png) | 예제 1 · A1 길이 설계 · 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [22](a1-design-19-error-inline-1280x800.png) | 예제 1 · A1 길이 설계 · 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [23](a1-design-20-save-dialog-1280x800.png) | 예제 1 · A1 길이 설계 · 입력 수정 후 닫기 · 저장 확인 |
| [24](b1-operation-01-input-1280x800.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 상단 |
| [25](b1-operation-02-details-closed-1280x800.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [26](b1-operation-03-details-open-1280x800.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [27](b1-operation-04-details-closed-1280x800.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [28](b1-operation-05-details-open-1280x800.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [29](b1-operation-06-details-closed-1280x800.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [30](b1-operation-07-details-open-1280x800.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [31](b1-operation-08-input-scroll-1280x800.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세로 스크롤 414px |
| [32](b1-operation-09-input-scroll-1280x800.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세로 스크롤 488px |
| [33](b1-operation-10-result-1280x800.png) | 예제 2 · B1 운영분석 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [34](b1-operation-11-explain-step01-1280x800.png) | 예제 2 · B1 운영분석 · 계산 설명 · 단계 1 수요 보정 |
| [35](b1-operation-12-explain-step02-1280x800.png) | 예제 2 · B1 운영분석 · 계산 설명 · 단계 2 엇갈림 비율 |
| [36](b1-operation-13-explain-step03-1280x800.png) | 예제 2 · B1 운영분석 · 계산 설명 · 단계 3 교통류별 속도 |
| [37](b1-operation-14-explain-step04-1280x800.png) | 예제 2 · B1 운영분석 · 계산 설명 · 단계 4 밀도와 서비스수준 |
| [38](b1-operation-15-error-field-1280x800.png) | 예제 2 · B1 운영분석 · 오류 조건 · 중차량 비율 합계 100% 초과 |
| [39](b1-operation-16-error-dialog-1280x800.png) | 예제 2 · B1 운영분석 · 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [40](b1-operation-17-error-inline-1280x800.png) | 예제 2 · B1 운영분석 · 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [41](b1-operation-18-save-dialog-1280x800.png) | 예제 2 · B1 운영분석 · 입력 수정 후 닫기 · 저장 확인 |
| [42](ramp-ramp-01-input-1280x800.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 상단 |
| [43](ramp-ramp-02-details-closed-1280x800.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [44](ramp-ramp-03-details-open-1280x800.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [45](ramp-ramp-04-details-closed-1280x800.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [46](ramp-ramp-05-details-open-1280x800.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [47](ramp-ramp-06-details-closed-1280x800.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [48](ramp-ramp-07-details-open-1280x800.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [49](ramp-ramp-08-input-scroll-1280x800.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세로 스크롤 358px |
| [50](ramp-ramp-09-result-1280x800.png) | 예제 3 · 연결로–연결로 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [51](ramp-ramp-10-explain-step01-1280x800.png) | 예제 3 · 연결로–연결로 · 계산 설명 · 단계 1 수요 보정 |
| [52](ramp-ramp-11-explain-step02-1280x800.png) | 예제 3 · 연결로–연결로 · 계산 설명 · 단계 2 엇갈림 비율 |
| [53](ramp-ramp-12-explain-step03-1280x800.png) | 예제 3 · 연결로–연결로 · 계산 설명 · 단계 3 교통류별 속도 |
| [54](ramp-ramp-13-explain-step04-1280x800.png) | 예제 3 · 연결로–연결로 · 계산 설명 · 단계 4 밀도와 서비스수준 |
| [55](ramp-ramp-14-error-field-1280x800.png) | 예제 3 · 연결로–연결로 · 오류 조건 · 중차량 비율 합계 100% 초과 |
| [56](ramp-ramp-15-error-dialog-1280x800.png) | 예제 3 · 연결로–연결로 · 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [57](ramp-ramp-16-error-inline-1280x800.png) | 예제 3 · 연결로–연결로 · 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [58](ramp-ramp-17-save-dialog-1280x800.png) | 예제 3 · 연결로–연결로 · 입력 수정 후 닫기 · 저장 확인 |
| [59](common-01-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 상단 |
| [60](common-02-blank-scroll-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 334px |
| [61](common-03-blank-scroll-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 세로 스크롤 568px |
| [62](a1-design-01-input-1024x720.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 상단 |
| [63](a1-design-02-details-closed-1024x720.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [64](a1-design-03-details-open-1024x720.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [65](a1-design-04-details-closed-1024x720.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [66](a1-design-05-details-open-1024x720.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [67](a1-design-06-details-closed-1024x720.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [68](a1-design-07-details-open-1024x720.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [69](a1-design-08-input-scroll-1024x720.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [70](a1-design-09-input-scroll-1024x720.png) | 예제 1 · A1 길이 설계 · 편람 예제 입력 › 입력 · 세로 스크롤 549px |
| [71](a1-design-10-result-special-1024x720.png) | 예제 1 · A1 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [72](a1-design-11-result-special-scroll-1024x720.png) | 예제 1 · A1 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 143px |
| [73](a1-design-12-result-special-scroll-1024x720.png) | 예제 1 · A1 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 286px |
| [74](a1-design-13-result-special-scroll-1024x720.png) | 예제 1 · A1 길이 설계 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 365px |
| [75](a1-design-14-explain-step01-1024x720.png) | 예제 1 · A1 길이 설계 · 계산 설명 · 단계 1 수요 보정 |
| [76](a1-design-15-explain-step02-1024x720.png) | 예제 1 · A1 길이 설계 · 계산 설명 · 단계 2 엇갈림 비율 |
| [77](a1-design-16-explain-step03-1024x720.png) | 예제 1 · A1 길이 설계 · 계산 설명 · 단계 3 교통류별 속도 |
| [78](a1-design-17-explain-step04-1024x720.png) | 예제 1 · A1 길이 설계 · 계산 설명 · 단계 4 밀도와 서비스수준 |
| [79](a1-design-18-explain-step05-1024x720.png) | 예제 1 · A1 길이 설계 · 계산 설명 · 단계 5 설계 길이 채택 |
| [80](a1-design-19-error-field-1024x720.png) | 예제 1 · A1 길이 설계 · 오류 조건 · 중차량 비율 합계 100% 초과 |
| [81](a1-design-20-error-dialog-1024x720.png) | 예제 1 · A1 길이 설계 · 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [82](a1-design-21-error-inline-1024x720.png) | 예제 1 · A1 길이 설계 · 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [83](a1-design-22-save-dialog-1024x720.png) | 예제 1 · A1 길이 설계 · 입력 수정 후 닫기 · 저장 확인 |
| [84](b1-operation-01-input-1024x720.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 상단 |
| [85](b1-operation-02-details-closed-1024x720.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [86](b1-operation-03-details-open-1024x720.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [87](b1-operation-04-details-closed-1024x720.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [88](b1-operation-05-details-open-1024x720.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [89](b1-operation-06-details-closed-1024x720.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [90](b1-operation-07-details-open-1024x720.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [91](b1-operation-08-input-scroll-1024x720.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [92](b1-operation-09-input-scroll-1024x720.png) | 예제 2 · B1 운영분석 · 편람 예제 입력 › 입력 · 세로 스크롤 568px |
| [93](b1-operation-10-result-1024x720.png) | 예제 2 · B1 운영분석 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [94](b1-operation-11-result-scroll-1024x720.png) | 예제 2 · B1 운영분석 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 69px |
| [95](b1-operation-12-explain-step01-1024x720.png) | 예제 2 · B1 운영분석 · 계산 설명 · 단계 1 수요 보정 |
| [96](b1-operation-13-explain-step02-1024x720.png) | 예제 2 · B1 운영분석 · 계산 설명 · 단계 2 엇갈림 비율 |
| [97](b1-operation-14-explain-step03-1024x720.png) | 예제 2 · B1 운영분석 · 계산 설명 · 단계 3 교통류별 속도 |
| [98](b1-operation-15-explain-step04-1024x720.png) | 예제 2 · B1 운영분석 · 계산 설명 · 단계 4 밀도와 서비스수준 |
| [99](b1-operation-16-error-field-1024x720.png) | 예제 2 · B1 운영분석 · 오류 조건 · 중차량 비율 합계 100% 초과 |
| [100](b1-operation-17-error-dialog-1024x720.png) | 예제 2 · B1 운영분석 · 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [101](b1-operation-18-error-inline-1024x720.png) | 예제 2 · B1 운영분석 · 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [102](b1-operation-19-save-dialog-1024x720.png) | 예제 2 · B1 운영분석 · 입력 수정 후 닫기 · 저장 확인 |
| [103](ramp-ramp-01-input-1024x720.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 상단 |
| [104](ramp-ramp-02-details-closed-1024x720.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [105](ramp-ramp-03-details-open-1024x720.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [106](ramp-ramp-04-details-closed-1024x720.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [107](ramp-ramp-05-details-open-1024x720.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [108](ramp-ramp-06-details-closed-1024x720.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 접힘 |
| [109](ramp-ramp-07-details-open-1024x720.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세부 조건 펼침 |
| [110](ramp-ramp-08-input-scroll-1024x720.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세로 스크롤 334px |
| [111](ramp-ramp-09-input-scroll-1024x720.png) | 예제 3 · 연결로–연결로 · 편람 예제 입력 › 입력 · 세로 스크롤 438px |
| [112](ramp-ramp-10-result-1024x720.png) | 예제 3 · 연결로–연결로 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [113](ramp-ramp-11-result-scroll-1024x720.png) | 예제 3 · 연결로–연결로 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 69px |
| [114](ramp-ramp-12-explain-step01-1024x720.png) | 예제 3 · 연결로–연결로 · 계산 설명 · 단계 1 수요 보정 |
| [115](ramp-ramp-13-explain-step02-1024x720.png) | 예제 3 · 연결로–연결로 · 계산 설명 · 단계 2 엇갈림 비율 |
| [116](ramp-ramp-14-explain-step03-1024x720.png) | 예제 3 · 연결로–연결로 · 계산 설명 · 단계 3 교통류별 속도 |
| [117](ramp-ramp-15-explain-step04-1024x720.png) | 예제 3 · 연결로–연결로 · 계산 설명 · 단계 4 밀도와 서비스수준 |
| [118](ramp-ramp-16-error-field-1024x720.png) | 예제 3 · 연결로–연결로 · 오류 조건 · 중차량 비율 합계 100% 초과 |
| [119](ramp-ramp-17-error-dialog-1024x720.png) | 예제 3 · 연결로–연결로 · 입력 오류 안내 · 중차량 비율 합계 100% 초과 |
| [120](ramp-ramp-18-error-inline-1024x720.png) | 예제 3 · 연결로–연결로 · 오류 확인 후 입력 위치 · 중차량 구성비의 합은 100% 이하여야 합니다. |
| [121](ramp-ramp-19-save-dialog-1024x720.png) | 예제 3 · 연결로–연결로 · 입력 수정 후 닫기 · 저장 확인 |

## 계산서 페이지 · Linux 렌더

| 순번 | 예제와 결과 쪽 |
| --- | --- |
| [01](a1-design-report-excel-page01-1280x800.png) | 예제 1 · A1 길이 설계 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](a1-design-report-excel-page02-1280x800.png) | 예제 1 · A1 길이 설계 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [03](a1-design-report-pdf-page01-1280x800.png) | 예제 1 · A1 길이 설계 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [04](b1-operation-report-excel-page01-1280x800.png) | 예제 2 · B1 운영분석 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [05](b1-operation-report-excel-page02-1280x800.png) | 예제 2 · B1 운영분석 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](b1-operation-report-pdf-page01-1280x800.png) | 예제 2 · B1 운영분석 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [07](ramp-ramp-report-excel-page01-1280x800.png) | 예제 3 · 연결로–연결로 · report-excel 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [08](ramp-ramp-report-pdf-page01-1280x800.png) | 예제 3 · 연결로–연결로 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [01](a1-design-report-excel-page01-1280x800.png) | 예제 1 · A1 길이 설계 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](a1-design-report-excel-page02-1280x800.png) | 예제 1 · A1 길이 설계 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [03](a1-design-report-pdf-page01-1280x800.png) | 예제 1 · A1 길이 설계 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [04](b1-operation-report-excel-page01-1280x800.png) | 예제 2 · B1 운영분석 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [05](b1-operation-report-excel-page02-1280x800.png) | 예제 2 · B1 운영분석 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](b1-operation-report-pdf-page01-1280x800.png) | 예제 2 · B1 운영분석 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [07](ramp-ramp-report-excel-page01-1280x800.png) | 예제 3 · 연결로–연결로 · report-excel 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [08](ramp-ramp-report-pdf-page01-1280x800.png) | 예제 3 · 연결로–연결로 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
