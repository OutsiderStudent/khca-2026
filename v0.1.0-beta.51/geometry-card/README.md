# 신호교차로 접근로 기하구조

Windows Server 2025·96 DPI에서 화면을 직접 캡처했습니다. [PR #95](https://github.com/OutsiderStudent/khca-2026/pull/95) · [Windows 화면 검증](https://github.com/OutsiderStudent/khca-2026/actions/runs/47724676292)

| 입력 | 1024×720 | 1280×800 |
|---|---|---|
| 도류화 끔·부가차로 0m | [화면](1024x720-off.png) | [화면](1280x800-off.png) |
| 도류화 켬 | [화면](1024x720-channelized.png) | [화면](1280x800-channelized.png) |
| 부가차로 60m | [화면](1024x720-auxiliary-60m.png) | [화면](1280x800-auxiliary-60m.png) |
| 도류화 켬·부가차로 60m | [화면](1024x720-both.png) | [화면](1280x800-both.png) |

beta.50과 대조했을 때 도면과 접근로·차로 탭 외 화면의 픽셀 차이는 0이었습니다. 접근로·차로 탭에서는 기하구조 카드 높이 변화로 아래 항목의 위치도 함께 움직였습니다. [RGBA 비교 CSV](rgba-comparison.csv)
