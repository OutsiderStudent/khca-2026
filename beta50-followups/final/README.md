# beta.50 최종 화면 검증

Windows Server 2025, 96 DPI 바탕화면 직접 캡처입니다. 검증 커밋은 `1bd36db`입니다. [Windows build](https://github.com/OutsiderStudent/khca-2026/actions/runs/47718770315) · [신호 도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/47718770411)

## 1280×800 카드와 선택창

| 도구 | beta.48 차로 카드 | beta.50 차로 카드 | beta.48 선택창 | beta.50 선택창 | RGBA 차이 |
|---|---|---|---|---|---:|
| 신호교차로 | [카드](cards/beta48/1280x800/SignalWindow/lane-card.png) | [카드](cards/candidate/1280x800/SignalWindow/lane-card.png) | [선택창](cards/beta48/1280x800/SignalWindow/picker.png) | [선택창](cards/candidate/1280x800/SignalWindow/picker.png) | 0 |
| 비신호교차로 | [카드](cards/beta48/1280x800/UnsignalizedWindow/lane-card.png) | [카드](cards/candidate/1280x800/UnsignalizedWindow/lane-card.png) | [선택창](cards/beta48/1280x800/UnsignalizedWindow/picker.png) | [선택창](cards/candidate/1280x800/UnsignalizedWindow/picker.png) | 0 |
| 회전교차로 | [카드](cards/beta48/1280x800/RoundaboutWindow/lane-card.png) | [카드](cards/candidate/1280x800/RoundaboutWindow/lane-card.png) | [선택창](cards/beta48/1280x800/RoundaboutWindow/picker.png) | [선택창](cards/candidate/1280x800/RoundaboutWindow/picker.png) | 0 |

동일한 차로 폭과 조합을 사용해 카드 3영역과 선택창 28영역을 대조했습니다. 회전교차로 카드에 비양보 우회전을 포함했습니다. [픽셀 비교표](card-pixel-comparison.csv) · [1024×720 캡처](cards/candidate/1024x720/)

## 도면과 기능

| 검증 | 결과 |
|---|---|
| 신호 도면 beta.49 대조 | 38/38, RGBA 차이 0 |
| 회전교차로 도면 beta.49 대조 | 40/40, RGBA 차이 0 |
| 회전교차로 진입 차로 | 전체 274차로 표시, 최소 3.047px, 접근로 안 렌더러 혼용 0건 |
| 1280×800 툴바 | 세 도구 모두 모든 명령 표시 |
| 계산 및 파일 | 편람 예제 1·2, RB-01~24, 두 형식 저장·재열기 일치 |

[도면 픽셀 비교표](plan-pixel-comparison.csv) · [40개 도면 캡처](plans/) · [차로 측정값](lane-measurements.csv) · [툴바 캡처](toolbar/) · [우회로 확인창과 직접 지정](windows-desktop/) · [RB-01~24](rb-01-24-regression.csv)
