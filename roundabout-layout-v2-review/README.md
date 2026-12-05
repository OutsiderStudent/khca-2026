# 회전교차로 입력·결과 2차 개선 재검토

Windows Server 2025, 96 DPI에서 열린 앱 창을 직접 캡처했습니다.
[Windows CI 기록](https://github.com/OutsiderStudent/khca-2026/actions/runs/47517759498) · [초안 PR #82](https://github.com/OutsiderStudent/khca-2026/pull/82)

## 입력

| 창 크기 | 입력 | 맨 위 | 교통량·경로 | 차로·노면표시 | 접근로 메뉴 | 분석 계수 | 추가 제원 | 차로 스크롤 끝 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1024×720 | 예제 1 | [PNG](checkpoint-1/1024x720/example-1/01-input.png) | [PNG](checkpoint-1/1024x720/example-1/02-traffic.png) | [PNG](checkpoint-1/1024x720/example-1/03-lanes.png) | [PNG](checkpoint-1/1024x720/example-1/04-approach-menu.png) | [PNG](checkpoint-1/1024x720/example-1/05a-coefficients.png) | [PNG](checkpoint-1/1024x720/example-1/05b-extra-geometry.png) | [PNG](checkpoint-1/1024x720/example-1/08-lanes-bottom.png) |
| 1024×720 | 예제 2 | [PNG](checkpoint-1/1024x720/example-2/01-input.png) | [PNG](checkpoint-1/1024x720/example-2/02-traffic.png) | [PNG](checkpoint-1/1024x720/example-2/03-lanes.png) | [PNG](checkpoint-1/1024x720/example-2/04-approach-menu.png) | [PNG](checkpoint-1/1024x720/example-2/05a-coefficients.png) | [PNG](checkpoint-1/1024x720/example-2/05b-extra-geometry.png) | [PNG](checkpoint-1/1024x720/example-2/08-lanes-bottom.png) |
| 1024×720 | 합성 6지 | [PNG](checkpoint-1/1024x720/six-leg/01-input.png) | [PNG](checkpoint-1/1024x720/six-leg/02-traffic.png) | [PNG](checkpoint-1/1024x720/six-leg/03-lanes.png) | [PNG](checkpoint-1/1024x720/six-leg/04-approach-menu.png) | [PNG](checkpoint-1/1024x720/six-leg/05a-coefficients.png) | [PNG](checkpoint-1/1024x720/six-leg/05b-extra-geometry.png) | [PNG](checkpoint-1/1024x720/six-leg/08-lanes-bottom.png) |
| 1280×800 | 예제 1 | [PNG](checkpoint-1/1280x800/example-1/01-input.png) | [PNG](checkpoint-1/1280x800/example-1/02-traffic.png) | [PNG](checkpoint-1/1280x800/example-1/03-lanes.png) | [PNG](checkpoint-1/1280x800/example-1/04-approach-menu.png) | [PNG](checkpoint-1/1280x800/example-1/05a-coefficients.png) | [PNG](checkpoint-1/1280x800/example-1/05b-extra-geometry.png) | [PNG](checkpoint-1/1280x800/example-1/08-lanes-bottom.png) |
| 1280×800 | 예제 2 | [PNG](checkpoint-1/1280x800/example-2/01-input.png) | [PNG](checkpoint-1/1280x800/example-2/02-traffic.png) | [PNG](checkpoint-1/1280x800/example-2/03-lanes.png) | [PNG](checkpoint-1/1280x800/example-2/04-approach-menu.png) | [PNG](checkpoint-1/1280x800/example-2/05a-coefficients.png) | [PNG](checkpoint-1/1280x800/example-2/05b-extra-geometry.png) | [PNG](checkpoint-1/1280x800/example-2/08-lanes-bottom.png) |
| 1280×800 | 합성 6지 | [PNG](checkpoint-1/1280x800/six-leg/01-input.png) | [PNG](checkpoint-1/1280x800/six-leg/02-traffic.png) | [PNG](checkpoint-1/1280x800/six-leg/03-lanes.png) | [PNG](checkpoint-1/1280x800/six-leg/04-approach-menu.png) | [PNG](checkpoint-1/1280x800/six-leg/05a-coefficients.png) | [PNG](checkpoint-1/1280x800/six-leg/05b-extra-geometry.png) | [PNG](checkpoint-1/1280x800/six-leg/08-lanes-bottom.png) |

## 분석 결과

| 창 크기 | 입력 | 서비스수준 | 재분석 안내 | 결과 상세 열 |
| --- | --- | --- | --- | --- |
| 1024×720 | 예제 1 | [PNG](checkpoint-2/1024x720/example-1/06-result.png) | [PNG](checkpoint-2/1024x720/example-1/07-stale-result.png) | [PNG](checkpoint-2/1024x720/example-1/09-result-details.png) |
| 1024×720 | 예제 2 | [PNG](checkpoint-2/1024x720/example-2/06-result.png) | [PNG](checkpoint-2/1024x720/example-2/07-stale-result.png) | [PNG](checkpoint-2/1024x720/example-2/09-result-details.png) |
| 1024×720 | 합성 6지 | [PNG](checkpoint-2/1024x720/six-leg/06-result.png) | [PNG](checkpoint-2/1024x720/six-leg/07-stale-result.png) | [PNG](checkpoint-2/1024x720/six-leg/09-result-details.png) |
| 1280×800 | 예제 1 | [PNG](checkpoint-2/1280x800/example-1/06-result.png) | [PNG](checkpoint-2/1280x800/example-1/07-stale-result.png) | [PNG](checkpoint-2/1280x800/example-1/09-result-details.png) |
| 1280×800 | 예제 2 | [PNG](checkpoint-2/1280x800/example-2/06-result.png) | [PNG](checkpoint-2/1280x800/example-2/07-stale-result.png) | [PNG](checkpoint-2/1280x800/example-2/09-result-details.png) |
| 1280×800 | 합성 6지 | [PNG](checkpoint-2/1280x800/six-leg/06-result.png) | [PNG](checkpoint-2/1280x800/six-leg/07-stale-result.png) | [PNG](checkpoint-2/1280x800/six-leg/09-result-details.png) |

