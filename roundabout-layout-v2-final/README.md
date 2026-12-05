# 회전교차로 화면 재검토

Windows Server 2025 · 96 DPI · 앱 커밋 `c5afd88` · [검증 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47520692051)

앱 창의 Windows 바탕화면 픽셀을 직접 캡처했습니다. 편람 예제 1·2의 우회로는 모두 남쪽 접근로에 있습니다. 보행상충계수는 상충교통류·용량 상세 표에서 엽니다.

## 1024×720

| 화면 | 예제 1 | 예제 2 | 합성 6지 |
|---|---|---|---|
| 교차로 | [PNG](windows-desktop/1024x720/example-1/01-intersection.png) | [PNG](windows-desktop/1024x720/example-2/01-intersection.png) | [PNG](windows-desktop/1024x720/six-leg/01-intersection.png) |
| 분석 계수 펼침 | [PNG](windows-desktop/1024x720/example-1/01b-coefficients.png) | [PNG](windows-desktop/1024x720/example-2/01b-coefficients.png) | [PNG](windows-desktop/1024x720/six-leg/01b-coefficients.png) |
| 도로 조건 | [PNG](windows-desktop/1024x720/example-1/02-road.png) | [PNG](windows-desktop/1024x720/example-2/02-road.png) | [PNG](windows-desktop/1024x720/six-leg/02-road.png) |
| 기종점 교통량 | [PNG](windows-desktop/1024x720/example-1/03-traffic.png) | [PNG](windows-desktop/1024x720/example-2/03-traffic.png) | [PNG](windows-desktop/1024x720/six-leg/03-traffic.png) |
| 차로 구성 | [PNG](windows-desktop/1024x720/example-1/04-lanes.png) | [PNG](windows-desktop/1024x720/example-2/04-lanes.png) | [PNG](windows-desktop/1024x720/six-leg/04-lanes.png) |
| 노면표시·진출로 선택 | [PNG](windows-desktop/1024x720/example-1/04b-lane-destination.png) | [PNG](windows-desktop/1024x720/example-2/04b-lane-destination.png) | [PNG](windows-desktop/1024x720/six-leg/04b-lane-destination.png) |
| 진출로별 상세 | — | — | [PNG](windows-desktop/1024x720/six-leg/04c-lane-detail.png) |
| 우회로 끔 | [PNG](windows-desktop/1024x720/example-1/05-bypass-off.png) | [PNG](windows-desktop/1024x720/example-2/05-bypass-off.png) | [PNG](windows-desktop/1024x720/six-leg/05-bypass-off.png) |
| 양보형 | [PNG](windows-desktop/1024x720/example-1/06-bypass-yield.png) | [PNG](windows-desktop/1024x720/example-2/06-bypass-yield.png) | [PNG](windows-desktop/1024x720/six-leg/06-bypass-yield.png) |
| 비양보형 | [PNG](windows-desktop/1024x720/example-1/07-bypass-free.png) | [PNG](windows-desktop/1024x720/example-2/07-bypass-free.png) | [PNG](windows-desktop/1024x720/six-leg/07-bypass-free.png) |
| 우회로 교통량을 제외한 분석 결과 | [PNG](windows-desktop/1024x720/example-1/05b-bypass-off-result.png) | [PNG](windows-desktop/1024x720/example-2/05b-bypass-off-result.png) | — |
| 결과 위 | [PNG](windows-desktop/1024x720/example-1/08-result-top.png) | [PNG](windows-desktop/1024x720/example-2/08-result-top.png) | [PNG](windows-desktop/1024x720/six-leg/08-result-top.png) |
| 결과 중간 | [PNG](windows-desktop/1024x720/example-1/09-result-middle.png) | [PNG](windows-desktop/1024x720/example-2/09-result-middle.png) | [PNG](windows-desktop/1024x720/six-leg/09-result-middle.png) |
| 결과 아래 | [PNG](windows-desktop/1024x720/example-1/10-result-bottom.png) | [PNG](windows-desktop/1024x720/example-2/10-result-bottom.png) | [PNG](windows-desktop/1024x720/six-leg/10-result-bottom.png) |
| 이전 결과 | [PNG](windows-desktop/1024x720/example-1/11-result-stale.png) | [PNG](windows-desktop/1024x720/example-2/11-result-stale.png) | [PNG](windows-desktop/1024x720/six-leg/11-result-stale.png) |
| 보행상충계수 계산 과정 | [PNG](windows-desktop/1024x720/example-1/12-calc-pedestrian.png) | [PNG](windows-desktop/1024x720/example-2/12-calc-pedestrian.png) | [PNG](windows-desktop/1024x720/six-leg/12-calc-pedestrian.png) |
| 평균제어지체 계산 과정 | [PNG](windows-desktop/1024x720/example-1/13-calc-delay.png) | [PNG](windows-desktop/1024x720/example-2/13-calc-delay.png) | [PNG](windows-desktop/1024x720/six-leg/13-calc-delay.png) |

| 신호교차로 결과 | 비신호교차로 결과 |
|---|---|
| ![신호교차로](windows-desktop/1024x720/SignalWindow/result-comparison.png) | ![비신호교차로](windows-desktop/1024x720/UnsignalizedWindow/result-comparison.png) |

## 1280×800

| 화면 | 예제 1 | 예제 2 | 합성 6지 |
|---|---|---|---|
| 교차로 | [PNG](windows-desktop/1280x800/example-1/01-intersection.png) | [PNG](windows-desktop/1280x800/example-2/01-intersection.png) | [PNG](windows-desktop/1280x800/six-leg/01-intersection.png) |
| 분석 계수 펼침 | [PNG](windows-desktop/1280x800/example-1/01b-coefficients.png) | [PNG](windows-desktop/1280x800/example-2/01b-coefficients.png) | [PNG](windows-desktop/1280x800/six-leg/01b-coefficients.png) |
| 도로 조건 | [PNG](windows-desktop/1280x800/example-1/02-road.png) | [PNG](windows-desktop/1280x800/example-2/02-road.png) | [PNG](windows-desktop/1280x800/six-leg/02-road.png) |
| 기종점 교통량 | [PNG](windows-desktop/1280x800/example-1/03-traffic.png) | [PNG](windows-desktop/1280x800/example-2/03-traffic.png) | [PNG](windows-desktop/1280x800/six-leg/03-traffic.png) |
| 차로 구성 | [PNG](windows-desktop/1280x800/example-1/04-lanes.png) | [PNG](windows-desktop/1280x800/example-2/04-lanes.png) | [PNG](windows-desktop/1280x800/six-leg/04-lanes.png) |
| 노면표시·진출로 선택 | [PNG](windows-desktop/1280x800/example-1/04b-lane-destination.png) | [PNG](windows-desktop/1280x800/example-2/04b-lane-destination.png) | [PNG](windows-desktop/1280x800/six-leg/04b-lane-destination.png) |
| 진출로별 상세 | — | — | [PNG](windows-desktop/1280x800/six-leg/04c-lane-detail.png) |
| 우회로 끔 | [PNG](windows-desktop/1280x800/example-1/05-bypass-off.png) | [PNG](windows-desktop/1280x800/example-2/05-bypass-off.png) | [PNG](windows-desktop/1280x800/six-leg/05-bypass-off.png) |
| 양보형 | [PNG](windows-desktop/1280x800/example-1/06-bypass-yield.png) | [PNG](windows-desktop/1280x800/example-2/06-bypass-yield.png) | [PNG](windows-desktop/1280x800/six-leg/06-bypass-yield.png) |
| 비양보형 | [PNG](windows-desktop/1280x800/example-1/07-bypass-free.png) | [PNG](windows-desktop/1280x800/example-2/07-bypass-free.png) | [PNG](windows-desktop/1280x800/six-leg/07-bypass-free.png) |
| 우회로 교통량을 제외한 분석 결과 | [PNG](windows-desktop/1280x800/example-1/05b-bypass-off-result.png) | [PNG](windows-desktop/1280x800/example-2/05b-bypass-off-result.png) | — |
| 결과 위 | [PNG](windows-desktop/1280x800/example-1/08-result-top.png) | [PNG](windows-desktop/1280x800/example-2/08-result-top.png) | [PNG](windows-desktop/1280x800/six-leg/08-result-top.png) |
| 결과 중간 | [PNG](windows-desktop/1280x800/example-1/09-result-middle.png) | [PNG](windows-desktop/1280x800/example-2/09-result-middle.png) | [PNG](windows-desktop/1280x800/six-leg/09-result-middle.png) |
| 결과 아래 | [PNG](windows-desktop/1280x800/example-1/10-result-bottom.png) | [PNG](windows-desktop/1280x800/example-2/10-result-bottom.png) | [PNG](windows-desktop/1280x800/six-leg/10-result-bottom.png) |
| 이전 결과 | [PNG](windows-desktop/1280x800/example-1/11-result-stale.png) | [PNG](windows-desktop/1280x800/example-2/11-result-stale.png) | [PNG](windows-desktop/1280x800/six-leg/11-result-stale.png) |
| 보행상충계수 계산 과정 | [PNG](windows-desktop/1280x800/example-1/12-calc-pedestrian.png) | [PNG](windows-desktop/1280x800/example-2/12-calc-pedestrian.png) | [PNG](windows-desktop/1280x800/six-leg/12-calc-pedestrian.png) |
| 평균제어지체 계산 과정 | [PNG](windows-desktop/1280x800/example-1/13-calc-delay.png) | [PNG](windows-desktop/1280x800/example-2/13-calc-delay.png) | [PNG](windows-desktop/1280x800/six-leg/13-calc-delay.png) |

| 신호교차로 결과 | 비신호교차로 결과 |
|---|---|
| ![신호교차로](windows-desktop/1280x800/SignalWindow/result-comparison.png) | ![비신호교차로](windows-desktop/1280x800/UnsignalizedWindow/result-comparison.png) |

## 1280×800 입력 도면 확대 보기

같은 접근로에서 우회로 설정 세 가지를 비교할 수 있도록 Windows 원본에서 도면 영역을 잘랐습니다.

| 설정 | 예제 1 | 예제 2 | 합성 6지 |
|---|---|---|---|
| 우회로 끔 | [PNG](windows-desktop/1280x800/example-1/05-bypass-off-plan-detail.png) | [PNG](windows-desktop/1280x800/example-2/05-bypass-off-plan-detail.png) | [PNG](windows-desktop/1280x800/six-leg/05-bypass-off-plan-detail.png) |
| 양보형 | [PNG](windows-desktop/1280x800/example-1/06-bypass-yield-plan-detail.png) | [PNG](windows-desktop/1280x800/example-2/06-bypass-yield-plan-detail.png) | [PNG](windows-desktop/1280x800/six-leg/06-bypass-yield-plan-detail.png) |
| 비양보형 | [PNG](windows-desktop/1280x800/example-1/07-bypass-free-plan-detail.png) | [PNG](windows-desktop/1280x800/example-2/07-bypass-free-plan-detail.png) | [PNG](windows-desktop/1280x800/six-leg/07-bypass-free-plan-detail.png) |

## 공용 차로 편집 컨트롤 이동 전후

| 도구 | 이전 · 1024×720 | 이후 · 1024×720 |
|---|---|---|
| 신호교차로 | [PNG](comparison/before/SignalWindow-1024-input.png) | [PNG](windows-desktop/1024x720/SignalWindow/input-after-shared-move.png) |
| 비신호교차로 | [PNG](comparison/before/UnsignalizedWindow-1024-input.png) | [PNG](windows-desktop/1024x720/UnsignalizedWindow/input-after-shared-move.png) |
