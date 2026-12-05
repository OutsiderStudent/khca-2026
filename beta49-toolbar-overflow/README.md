# beta.49 툴바 넘침 · Windows 직접 캡처

Windows Server 2025 · 96 DPI · [PR #84](https://github.com/OutsiderStudent/khca-2026/pull/84)

변경 전 화면은 beta.48 소스에 캡처 모드만 추가해 찍었습니다. 두 실행 모두 빈 분석 탭에서 같은 창 크기로 캡처했습니다.
[변경 전 Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47542556944) · [변경 후 Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47543621999)

| 도구 | 1280×800 변경 전 | 1280×800 변경 후 | 좁은 창 | 버튼 호버 | 메뉴 |
| --- | --- | --- | --- | --- | --- |
| 신호교차로 | [PNG](windows-desktop/SignalWindow/wide-before.png) | [PNG](windows-desktop/SignalWindow/wide-after.png) | [900×720](windows-desktop/SignalWindow/narrow.png) | [PNG](windows-desktop/SignalWindow/hover.png) | [PNG](windows-desktop/SignalWindow/menu.png) |
| 비신호교차로 | [PNG](windows-desktop/UnsignalizedWindow/wide-before.png) | [PNG](windows-desktop/UnsignalizedWindow/wide-after.png) | [900×720](windows-desktop/UnsignalizedWindow/narrow.png) | [PNG](windows-desktop/UnsignalizedWindow/hover.png) | [PNG](windows-desktop/UnsignalizedWindow/menu.png) |
| 회전교차로 | [PNG](windows-desktop/RoundaboutWindow/wide-before.png) | [PNG](windows-desktop/RoundaboutWindow/wide-after.png) | [900×720](windows-desktop/RoundaboutWindow/narrow.png) | [PNG](windows-desktop/RoundaboutWindow/hover.png) | [PNG](windows-desktop/RoundaboutWindow/menu.png) |

1280×800에서 세 도구의 툴바 띠(창 기준 x=12~1267, y=62~109)를 RGB 픽셀로 비교해 모두 일치했습니다. 900×720에서는 툴바와 넘침 버튼 중심 차이 1px 이내, 메뉴 명령의 원래 순서, 필수 명령 표시를 확인했습니다.
