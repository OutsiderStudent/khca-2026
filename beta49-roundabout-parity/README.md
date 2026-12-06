# 회전교차로 입력과 비신호교차로 기능 대조

[최신 대각선 추가·삭제 화면과 실측](dynamic-approaches/README.md) · [#85·#86 결합 빌드 화면과 차로별 실측](combined-85-86/README.md)

Windows Server 2025, 96 DPI 데스크톱에서 직접 캡처했습니다.
PR #85의 커밋 `dc1084e`을 실행했습니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47547230727)

| 크기 | 대상 | 첫 화면 | 교통량 | 차로 구성 | 도로 조건 | 진출로별 상세 | 도면 메뉴 | 결과 |
|---|---|---|---|---|---|---|---|---|
| 1024x720 | 편람 예제 1 | [입력](windows-desktop/1024x720/example-1/01-intersection.png) | [교통량](windows-desktop/1024x720/example-1/03-traffic.png) | [차로 구성](windows-desktop/1024x720/example-1/04-lanes.png) | [도로 조건](windows-desktop/1024x720/example-1/02-road.png) | [펼침](windows-desktop/1024x720/example-1/04b-lane-destination.png) | [메뉴](windows-desktop/1024x720/example-1/17-plan-menu.png) | [결과](windows-desktop/1024x720/example-1/08-result-top.png) |
| 1024x720 | 편람 예제 2 | [입력](windows-desktop/1024x720/example-2/01-intersection.png) | [교통량](windows-desktop/1024x720/example-2/03-traffic.png) | [차로 구성](windows-desktop/1024x720/example-2/04-lanes.png) | [도로 조건](windows-desktop/1024x720/example-2/02-road.png) | [펼침](windows-desktop/1024x720/example-2/04b-lane-destination.png) | [메뉴](windows-desktop/1024x720/example-2/17-plan-menu.png) | [결과](windows-desktop/1024x720/example-2/08-result-top.png) |
| 1024x720 | 6지 합성 | [입력](windows-desktop/1024x720/six-leg/01-intersection.png) | [교통량](windows-desktop/1024x720/six-leg/03-traffic.png) | [차로 구성](windows-desktop/1024x720/six-leg/04-lanes.png) | [도로 조건](windows-desktop/1024x720/six-leg/02-road.png) | [펼침](windows-desktop/1024x720/six-leg/04b-lane-destination.png) | [메뉴](windows-desktop/1024x720/six-leg/17-plan-menu.png) | [결과](windows-desktop/1024x720/six-leg/08-result-top.png) |
| 1280x800 | 편람 예제 1 | [입력](windows-desktop/1280x800/example-1/01-intersection.png) | [교통량](windows-desktop/1280x800/example-1/03-traffic.png) | [차로 구성](windows-desktop/1280x800/example-1/04-lanes.png) | [도로 조건](windows-desktop/1280x800/example-1/02-road.png) | [펼침](windows-desktop/1280x800/example-1/04b-lane-destination.png) | [메뉴](windows-desktop/1280x800/example-1/17-plan-menu.png) | [결과](windows-desktop/1280x800/example-1/08-result-top.png) |
| 1280x800 | 편람 예제 2 | [입력](windows-desktop/1280x800/example-2/01-intersection.png) | [교통량](windows-desktop/1280x800/example-2/03-traffic.png) | [차로 구성](windows-desktop/1280x800/example-2/04-lanes.png) | [도로 조건](windows-desktop/1280x800/example-2/02-road.png) | [펼침](windows-desktop/1280x800/example-2/04b-lane-destination.png) | [메뉴](windows-desktop/1280x800/example-2/17-plan-menu.png) | [결과](windows-desktop/1280x800/example-2/08-result-top.png) |
| 1280x800 | 6지 합성 | [입력](windows-desktop/1280x800/six-leg/01-intersection.png) | [교통량](windows-desktop/1280x800/six-leg/03-traffic.png) | [차로 구성](windows-desktop/1280x800/six-leg/04-lanes.png) | [도로 조건](windows-desktop/1280x800/six-leg/02-road.png) | [펼침](windows-desktop/1280x800/six-leg/04b-lane-destination.png) | [메뉴](windows-desktop/1280x800/six-leg/17-plan-menu.png) | [결과](windows-desktop/1280x800/six-leg/08-result-top.png) |

| 크기 | 대각선 추가 | 5지 | 6지 | 3지 | 신호교차로 입력·결과 | 비신호교차로 입력·결과 |
|---|---|---|---|---|---|---|
| 1024x720 | [4지](windows-desktop/1024x720/example-1/01-intersection.png) | [5지](windows-desktop/1024x720/example-1/14-five-leg.png) | [6지](windows-desktop/1024x720/example-1/15-six-leg.png) | [3지](windows-desktop/1024x720/example-1/16-three-leg.png) | [입력](windows-desktop/1024x720/SignalWindow/input-after-shared-move.png) · [결과](windows-desktop/1024x720/SignalWindow/result-comparison.png) | [입력](windows-desktop/1024x720/UnsignalizedWindow/input-after-shared-move.png) · [결과](windows-desktop/1024x720/UnsignalizedWindow/result-comparison.png) |
| 1280x800 | [4지](windows-desktop/1280x800/example-1/01-intersection.png) | [5지](windows-desktop/1280x800/example-1/14-five-leg.png) | [6지](windows-desktop/1280x800/example-1/15-six-leg.png) | [3지](windows-desktop/1280x800/example-1/16-three-leg.png) | [입력](windows-desktop/1280x800/SignalWindow/input-after-shared-move.png) · [결과](windows-desktop/1280x800/SignalWindow/result-comparison.png) | [입력](windows-desktop/1280x800/UnsignalizedWindow/input-after-shared-move.png) · [결과](windows-desktop/1280x800/UnsignalizedWindow/result-comparison.png) |

[전체 PNG 폴더](windows-desktop)

공용 이름표 이동 전후의 Windows 평면도 검사에서 회전교차로 외 35장과 비신호교차로 전체 창 18장의 RGBA 픽셀이 일치했습니다.
[beta.48 기준 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47529108358) · [공용 이동 후 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47546822662)

실제 사용자 Windows 125%·150% 화면과 Microsoft Excel 인쇄는 최종 검증 단계 이관입니다.
