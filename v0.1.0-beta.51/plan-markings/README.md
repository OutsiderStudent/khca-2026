# beta.51 노면표시 검증

Windows Server 2025, 96 DPI 바탕화면 직접 캡처입니다.
검증 커밋 `f0ca555b7ea52a34c59e893b8aad8723c5a84485` · [신호·비신호 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/47728304072) · [회전교차로 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/47728304089)

[1442×932 합성 입력의 beta.48·beta.50·수정본 도면 비교](1442x932-beta48-beta50-candidate.png)

| 도구 | 창 크기 | 그림 표시 | 최소 화살촉(px) |
| --- | --- | ---: | ---: |
| 신호 | 1024x720 | 230/230 | 3.000 |
| 신호 | 1280x800 | 230/230 | 3.000 |
| 신호 | 1440x900 | 230/230 | 3.000 |
| 비신호 | 1024x720 | 20/20 | 3.001 |
| 비신호 | 1280x800 | 20/20 | 3.001 |
| 비신호 | 1440x900 | 20/20 | 3.001 |
| 회전 | 1024x720 | 137/137 | 3.047 |
| 회전 | 1280x800 | 137/137 | 3.047 |

[신호·비신호 실측](plan-markings.csv) · [회전교차로 40상태 실측](roundabout-lane-measurements.csv) · [RGBA 비교](pixel-regression.csv)
