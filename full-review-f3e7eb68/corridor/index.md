# 고속도로 종합분석

## Claude 검토 체크포인트

- 소구간 입력과 도로 유형
- 평가 밀도와 평가 LOS 열
- 대기행렬과 충격파 단위
- 최저 LOS 요약
- 좁은 창 스크롤

## 캡처

| 화면 | 연 방법과 확인할 것 |
| --- | --- |
| [화면 01](dropdown-20-1280x800.png) | 메뉴 또는 입력 목록을 펼쳤습니다. 너비와 항목을 확인합니다. |
| [화면 02](input-19-1280x800.png) | 고속도로 종합분석 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 03](input-55-1024x720.png) | 고속도로 종합분석 도구를 선택했습니다. 입력칸, 도움말, 도구 모음과 여백을 확인합니다. |
| [화면 04](result-21-1280x800.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |
| [화면 05](result-56-1024x720.png) | 편람 예제를 불러와 실행했습니다. 요약과 상세 표의 표시·정렬을 확인합니다. |

## 모드별 Windows CI 캡처

| 순번 | 예제·화면과 확인할 것 |
| --- | --- |
| [01](common-01-blank-1280x800.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 상단 |
| [02](mainline-design-01-input-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 상단 |
| [03](mainline-design-02-input-rows-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [04](mainline-design-03-result-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [05](mainline-design-04-result-scroll-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 23px |
| [06](mainline-design-05-result-rows-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [07](mainline-design-06-result-rows-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [08](mainline-design-07-explain-step01-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 계산 설명 · 단계 1 소구간 평가 |
| [09](mainline-design-08-explain-step02-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 계산 설명 · 단계 2 노선 평가 |
| [10](mainline-design-09-error-field-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [11](mainline-design-10-error-dialog-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [12](mainline-design-11-error-inline-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [13](mainline-design-12-save-dialog-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 입력 수정 후 닫기 · 저장 확인 |
| [14](side-road-design-01-input-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 상단 |
| [15](side-road-design-02-input-rows-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 4행부터 |
| [16](side-road-design-03-input-rows-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 7행부터 |
| [17](side-road-design-04-result-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [18](side-road-design-05-result-scroll-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 55px |
| [19](side-road-design-06-result-rows-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [20](side-road-design-07-result-rows-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [21](side-road-design-08-result-rows-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 7행부터 |
| [22](side-road-design-09-explain-step01-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 계산 설명 · 단계 1 소구간 평가 |
| [23](side-road-design-10-explain-step02-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 계산 설명 · 단계 2 노선 평가 |
| [24](side-road-design-11-error-field-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [25](side-road-design-12-error-dialog-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [26](side-road-design-13-error-inline-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [27](side-road-design-14-save-dialog-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 입력 수정 후 닫기 · 저장 확인 |
| [28](congestion-01-input-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 편람 예제 입력 › 입력 · 상단 |
| [29](congestion-02-input-rows-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 편람 예제 입력 › 입력 · 번호 표 3행부터 |
| [30](congestion-03-input-rows-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [31](congestion-04-result-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [32](congestion-05-result-scroll-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 55px |
| [33](congestion-06-result-rows-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 2행부터 |
| [34](congestion-07-result-rows-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [35](congestion-08-result-rows-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 4행부터 |
| [36](congestion-09-result-rows-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [37](congestion-10-explain-step01-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 계산 설명 · 단계 1 소구간 평가 |
| [38](congestion-11-explain-step02-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 계산 설명 · 단계 2 병목 방출과 혼잡 전이 |
| [39](congestion-12-explain-step03-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 계산 설명 · 단계 3 노선 평가 |
| [40](congestion-13-error-field-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 오류 조건 · 15분 환산 수요 두 구간 누락 |
| [41](congestion-14-error-dialog-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 입력 오류 안내 · 15분 환산 수요 두 구간 누락 |
| [42](congestion-15-error-inline-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 오류 확인 후 입력 위치 · 15분 환산 수요 4개를 슬래시(/)로 구분해 입력하세요. |
| [43](congestion-16-save-dialog-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · 입력 수정 후 닫기 · 저장 확인 |
| [44](operation-01-input-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 편람 예제 입력 › 입력 · 상단 |
| [45](operation-02-result-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [46](operation-03-result-scroll-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 55px |
| [47](operation-04-result-rows-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [48](operation-05-result-rows-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [49](operation-06-explain-step01-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 계산 설명 · 단계 1 소구간 평가 |
| [50](operation-07-explain-step02-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 계산 설명 · 단계 2 노선 평가 |
| [51](operation-08-error-field-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [52](operation-09-error-dialog-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [53](operation-10-error-inline-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [54](operation-11-save-dialog-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 입력 수정 후 닫기 · 저장 확인 |
| [55](common-01-blank-1024x720.png) | 새 분석 · 모드 공통 · 새 분석 · 모드 공통 › 입력 · 상단 |
| [56](mainline-design-01-input-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 상단 |
| [57](mainline-design-02-input-rows-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 2행부터 |
| [58](mainline-design-03-input-rows-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 3행부터 |
| [59](mainline-design-04-input-rows-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 4행부터 |
| [60](mainline-design-05-input-rows-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [61](mainline-design-06-result-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [62](mainline-design-07-result-scroll-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 30px |
| [63](mainline-design-08-result-scroll-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 60px |
| [64](mainline-design-09-result-scroll-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 90px |
| [65](mainline-design-10-result-scroll-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 120px |
| [66](mainline-design-11-result-scroll-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 135px |
| [67](mainline-design-12-result-rows-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [68](mainline-design-13-result-rows-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [69](mainline-design-14-explain-step01-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 계산 설명 · 단계 1 소구간 평가 |
| [70](mainline-design-15-explain-step02-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 계산 설명 · 단계 2 노선 평가 |
| [71](mainline-design-16-error-field-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [72](mainline-design-17-error-dialog-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [73](mainline-design-18-error-inline-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [74](mainline-design-19-save-dialog-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 입력 수정 후 닫기 · 저장 확인 |
| [75](side-road-design-01-input-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 상단 |
| [76](side-road-design-02-input-rows-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 2행부터 |
| [77](side-road-design-03-input-rows-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 3행부터 |
| [78](side-road-design-04-input-rows-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 4행부터 |
| [79](side-road-design-05-input-rows-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [80](side-road-design-06-input-rows-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 6행부터 |
| [81](side-road-design-07-input-rows-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 편람 예제 입력 › 입력 · 번호 표 7행부터 |
| [82](side-road-design-08-result-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [83](side-road-design-09-result-scroll-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 30px |
| [84](side-road-design-10-result-scroll-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 60px |
| [85](side-road-design-11-result-scroll-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 90px |
| [86](side-road-design-12-result-scroll-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 120px |
| [87](side-road-design-13-result-scroll-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 135px |
| [88](side-road-design-14-result-rows-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [89](side-road-design-15-result-rows-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [90](side-road-design-16-result-rows-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 7행부터 |
| [91](side-road-design-17-explain-step01-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 계산 설명 · 단계 1 소구간 평가 |
| [92](side-road-design-18-explain-step02-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 계산 설명 · 단계 2 노선 평가 |
| [93](side-road-design-19-error-field-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [94](side-road-design-20-error-dialog-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [95](side-road-design-21-error-inline-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [96](side-road-design-22-save-dialog-1024x720.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · 입력 수정 후 닫기 · 저장 확인 |
| [97](congestion-01-input-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 편람 예제 입력 › 입력 · 상단 |
| [98](congestion-02-input-rows-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 편람 예제 입력 › 입력 · 번호 표 2행부터 |
| [99](congestion-03-input-rows-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 편람 예제 입력 › 입력 · 번호 표 3행부터 |
| [100](congestion-04-input-rows-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 편람 예제 입력 › 입력 · 번호 표 4행부터 |
| [101](congestion-05-input-rows-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [102](congestion-06-input-rows-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 편람 예제 입력 › 입력 · 번호 표 6행부터 |
| [103](congestion-07-input-rows-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 편람 예제 입력 › 입력 · 번호 표 7행부터 |
| [104](congestion-08-result-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [105](congestion-09-result-scroll-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 30px |
| [106](congestion-10-result-scroll-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 60px |
| [107](congestion-11-result-scroll-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 90px |
| [108](congestion-12-result-scroll-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 120px |
| [109](congestion-13-result-scroll-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 135px |
| [110](congestion-14-result-rows-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [111](congestion-15-result-rows-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [112](congestion-16-explain-step01-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 계산 설명 · 단계 1 소구간 평가 |
| [113](congestion-17-explain-step02-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 계산 설명 · 단계 2 병목 방출과 혼잡 전이 |
| [114](congestion-18-explain-step03-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 계산 설명 · 단계 3 노선 평가 |
| [115](congestion-19-error-field-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 오류 조건 · 15분 환산 수요 두 구간 누락 |
| [116](congestion-20-error-dialog-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 입력 오류 안내 · 15분 환산 수요 두 구간 누락 |
| [117](congestion-21-error-inline-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 오류 확인 후 입력 위치 · 15분 환산 수요 4개를 슬래시(/)로 구분해 입력하세요. |
| [118](congestion-22-save-dialog-1024x720.png) | 5.5절 · 첨두 15분 혼잡 · 입력 수정 후 닫기 · 저장 확인 |
| [119](operation-01-input-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 편람 예제 입력 › 입력 · 상단 |
| [120](operation-02-input-rows-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 편람 예제 입력 › 입력 · 번호 표 3행부터 |
| [121](operation-03-input-rows-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 편람 예제 입력 › 입력 · 번호 표 5행부터 |
| [122](operation-04-result-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 상단 |
| [123](operation-05-result-scroll-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 30px |
| [124](operation-06-result-scroll-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 60px |
| [125](operation-07-result-scroll-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 90px |
| [126](operation-08-result-scroll-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 120px |
| [127](operation-09-result-scroll-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 세로 스크롤 135px |
| [128](operation-10-result-rows-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 3행부터 |
| [129](operation-11-result-rows-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 결과 요약·표·사이드바(공간이 있는 창) · 번호 표 5행부터 |
| [130](operation-12-explain-step01-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 계산 설명 · 단계 1 소구간 평가 |
| [131](operation-13-explain-step02-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 계산 설명 · 단계 2 노선 평가 |
| [132](operation-14-error-field-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 오류 조건 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [133](operation-15-error-dialog-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 입력 오류 안내 · 필수 소구간 전체 제거 · 저장하지 않을 임시 상태 |
| [134](operation-16-error-inline-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 오류 확인 후 입력 위치 · 소구간을 한 개 이상 추가하세요. |
| [135](operation-17-save-dialog-1024x720.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · 입력 수정 후 닫기 · 저장 확인 |

## 계산서 페이지 · Linux 렌더

| 순번 | 예제와 결과 쪽 |
| --- | --- |
| [01](mainline-design-report-excel-page01-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](mainline-design-report-excel-page02-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [03](mainline-design-report-pdf-page01-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [04](side-road-design-report-excel-page01-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [05](side-road-design-report-excel-page02-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [06](side-road-design-report-pdf-page01-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [07](congestion-report-excel-page01-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [08](congestion-report-excel-page02-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [09](congestion-report-pdf-page01-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · report-pdf 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [10](congestion-report-pdf-page02-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · report-pdf 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [11](operation-report-excel-page01-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · report-excel 1/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [02](mainline-design-report-excel-page02-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · report-excel 2/2쪽 · 150dpi · 1280×800에서 내보냄 |
| [12](operation-report-pdf-page01-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · report-pdf 1/1쪽 · 150dpi · 1280×800에서 내보냄 |
| [01](mainline-design-report-excel-page01-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](mainline-design-report-excel-page02-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [03](mainline-design-report-pdf-page01-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [04](side-road-design-report-excel-page01-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [05](side-road-design-report-excel-page02-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [06](side-road-design-report-pdf-page01-1280x800.png) | 3.3절 · 측도–연결로 엇갈림 설계안 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
| [07](congestion-report-excel-page01-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [08](congestion-report-excel-page02-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [09](congestion-report-pdf-page01-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · report-pdf 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [10](congestion-report-pdf-page02-1280x800.png) | 5.5절 · 첨두 15분 혼잡 · report-pdf 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [11](operation-report-excel-page01-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · report-excel 1/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [02](mainline-design-report-excel-page02-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · report-excel 2/2쪽 · 150dpi · 1024×720에서 내보냄 |
| [12](operation-report-pdf-page01-1280x800.png) | 3.3절 · 본선–연결로 엇갈림 설계안 · 정상류 운영 선택 · report-pdf 1/1쪽 · 150dpi · 1024×720에서 내보냄 |
