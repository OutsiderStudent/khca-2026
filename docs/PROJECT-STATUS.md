# KHCA 2026 현재 상태

최신 배포는 **v0.1.0-beta.71** Windows x64 공개 베타입니다. [다운로드와 Windows 배율 캡처](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.71)

| 도구 | 상태 | 검증 근거 |
| --- | --- | --- |
| 신호교차로 | 실무 배포 | [검증 기록](SIGNAL-VERIFICATION.md) |
| 비신호교차로 | 실무 배포 | [분석 정책](UNSIGNALIZED-ANALYSIS-POLICY.md) |
| 회전교차로 | 실무 배포 | [분석 정책](ROUNDABOUT-ANALYSIS-POLICY.md), 운영자 승인 2026-12-06 |
| 고속도로·일반도로·기타시설 11개 도구 | KHCS 1.1 대조 완료 · 실무 사용성 확인 전 | [도구별 비교](OTHER-TOOLS-READINESS.md). KHCA 전용 고속도로 종합분석은 편람 예제로 검증 |

사용자 결정으로 Windows x64만 배포합니다. ARM64 빌드·설치 검사는 중단하고 업데이트는 x64 ZIP만 선택합니다.

[SW-07](decisions/common.md#sw-07--실기기-전환-속도-수용-2026-12-13)에 따라 실기기 전환 속도를 수용했고 첫 열기 400ms 목표는 추적 중단했습니다. SW-04는 회귀 검사에 사용합니다. 입체화검토는 독립 프로그램 K-GSS에서 사용합니다.

## 진행 중

11개 도구의 실무 배포 판정과 [공통 기반 다음 단계](SHARED-FOUNDATION.md)가 남았습니다.

[기타 도구 실무 배포 준비](OTHER-TOOLS-READINESS.md)에서 기타·일반도로·고속도로 11개 도구를 검토하고 KHCS 1.1 저장본 43세트 왕복을 확인했습니다. 대중교통·엇갈림 결정을 반영했고 [정오표 원본](DECISIONS-PENDING.md)을 확인 중입니다.

beta.61의 교차로·시설 13개 도구가 Excel 엄격 동일화 기준을 충족했습니다. 신호 KHCS 편람 예제 2·3-1·3-2가 가져오기·분석·왕복을 통과했습니다. [통합 작업 보고](WORK-REPORT.md) · [재현과 다음 작업](HANDOFF-REPORTS.md)

## 남은 확인

- 실사용 Windows에서 키보드·고대비·화면 읽기 프로그램, 업데이트 실제 설치·프록시·권한 경로 검증은 미실행입니다.
- 최신 KHCS 설치본과의 직접 대조, 비신호 신규 20건 및 사용자 PC 확인은 도구별 [비교 범위](KHCS-COMPARISON.md)에 기록합니다.
- KHCS 1.1과 일치를 확인한 범위는 f 0.01~0.13(방서사거리)이다. f가 1에 가까우면 기존식과의 경계에서 지체가 불연속이다(rtor-4-092-clears 64.32 D / persists 76.27 E). 초기대기가 큰 KHCS 1.1 자료를 확보하면 재검토한다.

## 최종 검증 단계

beta.66 실기기 확인 완료(Claude, Surface Laptop 7, x64 에뮬레이션).
- 150%: 첫 열기 신호 4~5초, 회전 3~4초, 비신호 3초. 제목·도구 모음 정상, 나눠 그리기 없음. 복귀 0.7~1.5초.
- 200%: 다차로 첫 열기 3초, 신호 복귀 2초. ‘신호등 밀도 직접 입력’ 잘림 없음, 입력/분석 결과 탭 높이 통일, 실행 중 배율 변경 뒤 화면 정상.
- 100%: 실기기 미실행. CI 96 DPI로 대체.
- 배율 변경 직후 실행 시 창 미표시는 실기기·CI에서 미재현. 로그 유지, 재발 시 확인.

beta.67 실기기는 사용자 결정(2026-12-13)으로 생략했고 [Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/49115374290)로 갈음합니다. [공개 해시와 beta.66 시작·도움말 업데이트 검사 기록](https://github.com/OutsiderStudent/khca-2026/actions/runs/49116802643). Microsoft Excel 인쇄 PDF는 미실행입니다.

beta.70은 수치 1,726줄, Excel 13개 도구, 왕복 108건과 Windows 96·144·168 DPI를 확인했습니다. [배포 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/50459402606) · [공개 해시와 beta.69 업데이트 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/50460696865). 회전교차로 성능 재측정은 [#172 사용자 수용](https://github.com/OutsiderStudent/khca-2026/pull/172#issuecomment-7862945395). 실기기는 미실행입니다.

beta.71은 수치 1,726줄 바이트 동일, Excel 엄격 대조 13개 도구, 두 형식 왕복 108건을 확인했습니다. [Windows 96·120·144 DPI](https://github.com/OutsiderStudent/khca-2026/actions/runs/50576548696)와 [동일 러너 성능](https://github.com/OutsiderStudent/khca-2026/actions/runs/50576548739) 검사를 통과했습니다. 화면 배율 지원 범위는 150% 이하입니다. [배포 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/50579089151) · [beta.70 업데이트 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/50580439636). 공개 다운로드 해시와 캡처 ZIP을 확인했습니다. beta.68은 보관 기록 후 릴리스만 정리했고 태그는 보존했습니다. 실제 PC와 Microsoft Excel 인쇄는 미실행입니다.

## 참조

- [문서 목록](README.md) · [사용자 결정](DECISIONS.md) · [배포 절차](RELEASING.md) · [저작권 점검](COPYRIGHT-REVIEW.md)
- 최근 릴리스 노트 [beta.71](release-notes/0.1.0-beta.71.md) · [beta.70](release-notes/0.1.0-beta.70.md) · [beta.69](release-notes/0.1.0-beta.69.md) · [beta.68](release-notes/0.1.0-beta.68.md) · [beta.67](release-notes/0.1.0-beta.67.md) · [beta.66](release-notes/0.1.0-beta.66.md) · [beta.65](release-notes/0.1.0-beta.65.md) · [beta.64](release-notes/0.1.0-beta.64.md) · [beta.63](release-notes/0.1.0-beta.63.md) · [beta.62](release-notes/0.1.0-beta.62.md) · [beta.61](release-notes/0.1.0-beta.61.md)
