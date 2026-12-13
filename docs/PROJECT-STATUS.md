# KHCA 2026 현재 상태

최신 배포는 **v0.1.0-beta.64** Windows x64 공개 베타입니다. 사용자 전용 설치 파일과 ZIP의 공개 다운로드 해시와 beta.63의 시작·도움말 [업데이트 인식](https://github.com/OutsiderStudent/khca-2026/actions/runs/49084605123)을 확인했습니다. [다운로드](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.64) · [100%·150%·175% 캡처](https://github.com/OutsiderStudent/khca-2026/tree/release-screens/v0.1.0-beta.64)

| 도구 | 상태 | 검증 근거 |
| --- | --- | --- |
| 신호교차로 | 실무 배포 | [검증 기록](SIGNAL-VERIFICATION.md) |
| 비신호교차로 | 실무 배포 | [분석 정책](UNSIGNALIZED-ANALYSIS-POLICY.md) |
| 회전교차로 | 실무 배포 | [분석 정책](ROUNDABOUT-ANALYSIS-POLICY.md), 운영자 승인 2026-12-06 |
| 고속도로·일반도로·기타시설 11개 도구 | KHCS 1.1 대조 완료 · 실무 사용성 확인 전 | [도구별 비교](OTHER-TOOLS-READINESS.md). KHCA 전용 고속도로 종합분석은 편람 예제로 검증 |

사용자 결정으로 Windows x64만 배포합니다. ARM64 빌드·설치 검사는 중단하고 업데이트는 x64 ZIP만 선택합니다.

[도구 전환 측정](PERFORMANCE.md)에서 Windows CI 144 DPI 기준 기존 14개 도구가 같은 러너 대비 첫 열기 +5% 이내, 복귀 100ms 이내였습니다(#149). 첫 열기 400ms는 추적 목표입니다. [입체화검토 3단계](https://github.com/OutsiderStudent/khca-2026/pull/150)는 main 반영 후 미배포입니다. 분석지 없이 화면 요약과 A~D 차트 PNG 저장·복사를 제공합니다.

**#149의 복귀 화면 갱신 결함은 #150에서 수정됨 · #150 이전 main은 배포 금지**

4단계는 DPI·실기기 검증과 beta.65 배포, 5단계는 신호교차로 연동(선택)입니다.

## 진행 중

11개 도구의 실무 배포 판정과 [공통 기반 다음 단계](SHARED-FOUNDATION.md)가 남았습니다.

[기타 도구 실무 배포 준비](OTHER-TOOLS-READINESS.md)에서 기타·일반도로·고속도로 11개 도구를 검토하고 KHCS 1.1 저장본 43세트 왕복을 확인했습니다. 대중교통·엇갈림 결정을 반영했고 [정오표 원본](DECISIONS-PENDING.md)을 확인 중입니다.

beta.61의 교차로·시설 13개 도구가 Excel 엄격 동일화 기준을 충족했습니다. 신호 KHCS 편람 예제 2·3-1·3-2가 가져오기·분석·왕복을 통과했습니다. [통합 작업 보고](WORK-REPORT.md) · [재현과 다음 작업](HANDOFF-REPORTS.md)

## 남은 확인

- 실사용 Windows에서 키보드·고대비·화면 읽기 프로그램, 업데이트 실제 설치·프록시·권한 경로 검증은 미실행입니다.
- 최신 KHCS 설치본과의 직접 대조, 비신호 신규 20건 및 사용자 PC 확인은 도구별 [비교 범위](KHCS-COMPARISON.md)에 기록합니다.
- KHCS 1.1과 일치를 확인한 범위는 f 0.01~0.13(방서사거리)이다. f가 1에 가까우면 기존식과의 경계에서 지체가 불연속이다(rtor-4-092-clears 64.32 D / persists 76.27 E). 초기대기가 큰 KHCS 1.1 자료를 확보하면 재검토한다.

## 최종 검증 단계

실제 Windows 125%·150%와 Surface 200%, Microsoft Excel 인쇄 PDF는 실기기 확인 항목입니다. beta.64의 Surface 200%와 도구 전환 실측(Claude)과 Microsoft Excel 인쇄 PDF(사용자)는 미실행입니다.

## 참조

- [문서 목록](README.md) · [사용자 결정](DECISIONS.md) · [배포 절차](RELEASING.md) · [저작권 점검](COPYRIGHT-REVIEW.md)
- 최근 릴리스 노트 [beta.64](release-notes/0.1.0-beta.64.md) · [beta.63](release-notes/0.1.0-beta.63.md) · [beta.62](release-notes/0.1.0-beta.62.md) · [beta.61](release-notes/0.1.0-beta.61.md) · [beta.59](release-notes/0.1.0-beta.59.md) · [beta.58](release-notes/0.1.0-beta.58.md)
