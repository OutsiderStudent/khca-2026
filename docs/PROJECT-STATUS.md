# KHCA 2026 현재 상태

최신 배포는 **v0.1.0-beta.75** Windows x64 공개 베타입니다. [다운로드와 Windows 배율 캡처](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.75)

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

## 남은 확인

- 실사용 Windows에서 키보드·고대비·화면 읽기 프로그램, 업데이트 실제 설치·프록시·권한 경로 검증은 미실행입니다.
- 최신 KHCS 설치본과의 직접 대조, 비신호 신규 20건 및 사용자 PC 확인은 도구별 [비교 범위](KHCS-COMPARISON.md)에 기록합니다.
- KHCS 1.1과 일치를 확인한 범위는 f 0.01~0.13(방서사거리)이다. f가 1에 가까우면 기존식과의 경계에서 지체가 불연속이다(rtor-4-092-clears 64.32 D / persists 76.27 E). 초기대기가 큰 KHCS 1.1 자료를 확보하면 재검토한다.

## 최종 검증 단계

- 배율 변경 직후 실행 시 창 미표시는 실기기·CI에서 미재현. 로그 유지, 재발 시 확인.

beta.75는 #189의 회전교차로 결과 초기화와 도면 조정, 신호 최적화 지체 표시 통일 및 이동 설정 표 정리를 포함합니다.

- beta.74 PC 실기기(1920×1080, 100%)에서 연속 입력 3회 동안 비신호교차로 도면의 빨간 X는 재현되지 않았습니다. 원인은 미확인입니다.
- 동일 앱 소스 #189의 [Windows 96·120·144 DPI](https://github.com/OutsiderStudent/khca-2026/actions/runs/50930200419)와 [성능 판정](https://github.com/OutsiderStudent/khca-2026/actions/runs/50930200448)이 통과했습니다.
- beta.75 실기기 확인(PC 100%, 서피스 150%)과 Microsoft Excel 인쇄 PDF는 미실행입니다. 회전교차로를 첫 화면으로 여는 경우는 미확인입니다.

## 참조

- [문서 목록](README.md) · [사용자 결정](DECISIONS.md) · [배포 절차](RELEASING.md) · [저작권 점검](COPYRIGHT-REVIEW.md)
- 최근 릴리스 노트 [beta.75](release-notes/0.1.0-beta.75.md) · [beta.74](release-notes/0.1.0-beta.74.md) · [beta.73](release-notes/0.1.0-beta.73.md)
