# 회전교차로 #85·#86 결합 검토

검증 브랜치에서 #85 화면 개편 `dc1084e`와 #86 공용 렌더러 및 도면 차로 폭 조정 `23ef6fa`를 결합했습니다. 실행 커밋은 `9939772`입니다. 캡처는 Windows Server 2025, 96 DPI의 바탕화면에서 직접 찍었습니다. [화면·수치·파일 왕복 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/47654112483) · [차로 실측과 선택창 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/47652679149)

## 1280×800 차로별 실측

| 도면 | 표시된 진입 차로 | 차로 폭 (px) | 가장 작은 화살촉 (px) |
| --- | ---: | ---: | ---: |
| 새 분석 | 4/4 | 25.312 | 3.225 |
| 편람 예제 1 | 4/4 | 25.312 | 3.225 |
| 편람 예제 2 | 8/8 | 15.621 | 3.047 |
| 6지 합성 | 12/12 | 15.621 | 3.047 |

차로별 저장 방향, 도면 표시 방향, 폭, 화살촉과 생략 여부를 기록했습니다. 유턴과 다른 방향이 공존하는 차로는 도면에서 유턴 갈고리를 생략하고, 선택창과 도면 툴팁에는 저장된 전체 방향을 표시합니다. [차로별 CSV](lane-measurements-1280x800.csv) · [새 분석 도면과 전체 방향 툴팁](../../road-markings-review/windows-roundabout-follow-up-1280x800/new-tooltip.png) · [6지 도면](../../road-markings-review/windows-roundabout-merge-review-1280x800/six-leg.png) · [노면표시 선택창](../../road-markings-review/windows-roundabout-merge-review-1280x800/picker-roundabout.png)

## 결합 빌드 Windows 캡처

| 창 크기 | 대상 | 입력 | 교통량 | 차로 구성 | 진출로별 상세 | 결과 |
| --- | --- | --- | --- | --- | --- | --- |
| 1024×720 | 편람 예제 1 | [입력](windows-desktop/1024x720/example-1/01-intersection.png) | [교통량](windows-desktop/1024x720/example-1/03-traffic.png) | [차로 구성](windows-desktop/1024x720/example-1/04-lanes.png) | [진출로별 상세](windows-desktop/1024x720/example-1/04b-lane-destination.png) | [결과](windows-desktop/1024x720/example-1/08-result-top.png) |
| 1024×720 | 편람 예제 2 | [입력](windows-desktop/1024x720/example-2/01-intersection.png) | [교통량](windows-desktop/1024x720/example-2/03-traffic.png) | [차로 구성](windows-desktop/1024x720/example-2/04-lanes.png) | [진출로별 상세](windows-desktop/1024x720/example-2/04b-lane-destination.png) | [결과](windows-desktop/1024x720/example-2/08-result-top.png) |
| 1024×720 | 6지 합성 | [입력](windows-desktop/1024x720/six-leg/01-intersection.png) | [교통량](windows-desktop/1024x720/six-leg/03-traffic.png) | [차로 구성](windows-desktop/1024x720/six-leg/04-lanes.png) | [진출로별 상세](windows-desktop/1024x720/six-leg/04b-lane-destination.png) | [결과](windows-desktop/1024x720/six-leg/08-result-top.png) |
| 1280×800 | 편람 예제 1 | [입력](windows-desktop/1280x800/example-1/01-intersection.png) | [교통량](windows-desktop/1280x800/example-1/03-traffic.png) | [차로 구성](windows-desktop/1280x800/example-1/04-lanes.png) | [진출로별 상세](windows-desktop/1280x800/example-1/04b-lane-destination.png) | [결과](windows-desktop/1280x800/example-1/08-result-top.png) |
| 1280×800 | 편람 예제 2 | [입력](windows-desktop/1280x800/example-2/01-intersection.png) | [교통량](windows-desktop/1280x800/example-2/03-traffic.png) | [차로 구성](windows-desktop/1280x800/example-2/04-lanes.png) | [진출로별 상세](windows-desktop/1280x800/example-2/04b-lane-destination.png) | [결과](windows-desktop/1280x800/example-2/08-result-top.png) |
| 1280×800 | 6지 합성 | [입력](windows-desktop/1280x800/six-leg/01-intersection.png) | [교통량](windows-desktop/1280x800/six-leg/03-traffic.png) | [차로 구성](windows-desktop/1280x800/six-leg/04-lanes.png) | [진출로별 상세](windows-desktop/1280x800/six-leg/04b-lane-destination.png) | [결과](windows-desktop/1280x800/six-leg/08-result-top.png) |

| 창 크기 | 대각선 추가·삭제 후 도면 |
| --- | --- |
| 1024×720 | [5지](windows-desktop/1024x720/example-1/14-five-leg.png) · [6지](windows-desktop/1024x720/example-1/15-six-leg.png) · [3지](windows-desktop/1024x720/example-1/16-three-leg.png) |
| 1280×800 | [5지](windows-desktop/1280x800/example-1/14-five-leg.png) · [6지](windows-desktop/1280x800/example-1/15-six-leg.png) · [3지](windows-desktop/1280x800/example-1/16-three-leg.png) |


결과 화면의 서비스수준 도면 [예제 1](windows-desktop/1280x800/example-1/09-result-middle.png) · [예제 2](windows-desktop/1280x800/example-2/09-result-middle.png) · [6지](windows-desktop/1280x800/six-leg/09-result-middle.png)

1024×720 예제 2의 차로 구성 카드에는 가로 스크롤이 표시됩니다. [해당 캡처](windows-desktop/1024x720/example-2/03-traffic.png)

## 결합 빌드 검사

- 회전교차로·비신호교차로 화면 검사, 수치·파일 왕복 검사가 통과했습니다. [검사 로그와 전체 화면 아티팩트](https://github.com/OutsiderStudent/khca-2026/actions/runs/47654112483)

실제 사용자 Windows 125%·150%와 Microsoft Excel 인쇄는 최종 검증 단계로 이관합니다.
