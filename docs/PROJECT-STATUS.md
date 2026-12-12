# KHCA 2026 현재 상태

최신 배포는 **v0.1.0-beta.59** Windows x64 공개 베타입니다. 신호교차로 좌·직 공용차로 비보호 좌회전, 현시의 좌·직 연동 편집, PHF 일괄 적용을 지원합니다. [다운로드](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.59)

| 도구 | 상태 | 검증 근거 |
| --- | --- | --- |
| 신호교차로 | 실무 배포 | [검증 기록](SIGNAL-VERIFICATION.md) |
| 비신호교차로 | 실무 배포 | [분석 정책](UNSIGNALIZED-ANALYSIS-POLICY.md) |
| 회전교차로 | 실무 배포 | [분석 정책](ROUNDABOUT-ANALYSIS-POLICY.md), 운영자 승인 2026-12-06 |
| 고속도로·일반도로·기타시설 11개 도구 | KHCS 1.1 대조 완료 · 실무 사용성 확인 전 | [도구별 비교](OTHER-TOOLS-READINESS.md). KHCA 전용 고속도로 종합분석은 편람 예제로 검증 |

## 진행 중

11개 도구의 실무 배포 판정과 [공통 기반 다음 단계](SHARED-FOUNDATION.md)가 남았습니다.

[기타 도구 실무 배포 준비](OTHER-TOOLS-READINESS.md)에서 기타·일반도로·고속도로 11개 도구를 검토하고 KHCS 1.1 저장본 43세트 왕복을 확인했습니다. 대중교통·엇갈림 결정을 반영했고 [정오표 원본](DECISIONS-PENDING.md)을 확인 중입니다.

beta.61 통합 초안의 시설 Excel은 대상 10개 도구가 동일 판정을 받았습니다. 신호 KHCS 편람 예제 2·3-1·3-2가 가져오기·분석·왕복을 통과했습니다. 교차로와 시설 Excel 13개 도구가 beta.61의 엄격 동일화 기준을 충족했습니다. [통합 작업 보고](WORK-REPORT.md) · [재현과 다음 작업](HANDOFF-REPORTS.md)

## 남은 확인

- 실사용 Windows에서 키보드·고대비·화면 읽기 프로그램, 업데이트 실제 설치·프록시·권한 경로 검증은 미실행입니다.
- 최신 KHCS 설치본과의 직접 대조, 비신호 신규 20건 및 사용자 PC 확인은 도구별 [비교 범위](KHCS-COMPARISON.md)에 기록합니다.
- KHCS 1.1과 일치를 확인한 범위는 f 0.01~0.13(방서사거리)이다. f가 1에 가까우면 기존식과의 경계에서 지체가 불연속이다(rtor-4-092-clears 64.32 D / persists 76.27 E). 초기대기가 큰 KHCS 1.1 자료를 확보하면 재검토한다.

## 최종 검증 단계

실제 Windows 125%·150% 화면과 Microsoft Excel 인쇄는 모든 도구를 제작한 뒤 함께 확인합니다.

## 참조

- [문서 목록](README.md) · [사용자 결정](DECISIONS.md) · [배포 절차](RELEASING.md) · [저작권 점검](COPYRIGHT-REVIEW.md)
- 최근 릴리스 노트 [beta.59](release-notes/0.1.0-beta.59.md) · [beta.58](release-notes/0.1.0-beta.58.md) · [beta.57](release-notes/0.1.0-beta.57.md)
