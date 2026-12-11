# 분석도구 목록 · Windows CI 캡처

Windows Server 2025, 96 DPI. #131의 `25da4afd` 빌드를 `--ui-snapshot <폴더> workspace-open`으로 실행했습니다. 네 그룹에서 합성 분석을 하나 이상 연 상태입니다. [Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48684943631)

| 캡처 | 상태와 확인 항목 |
| --- | --- |
| [아이콘 모드](workspace-icons-four-groups-1024x720.png) | 1024×720. 도구 아이콘 14개가 한 번에 보이고 배지가 오른쪽에 있습니다. |
| [이름 목록](workspace-tool-list-1280x800.png) | 1280×800. 네 그룹 이름과 14개 도구, 11개 검증 상태가 보입니다. |
| [전환 높이 위](workspace-navigation-above-height-threshold.png) | 1024×778. 목록을 펼친 상태에서 낮추면 자전거도로까지 보입니다. |
| [전환 높이 아래](workspace-navigation-below-height-threshold.png) | 1024×776. 창을 2px 낮추면 아이콘 모드로 바뀌고, 1px를 다시 늘려도 펼쳐지지 않습니다. |
| [확인 전](workspace-badge-unread-1280x800.png) | 신호교차로의 미확인 탭이 생겨 배지가 강조됩니다. |
| [바운스](workspace-badge-bounce-1280x800.png) | 표시 애니메이션을 켠 상태에서 배지가 위로 움직입니다. |
| [모션 줄이기](workspace-badge-reduced-1024x720.png) | 검사에서 배지 애니메이션을 끄면 위치가 고정되고 색이 유지됩니다. |

1024px 전환 경계에서 오른쪽 결과 패널도 나타나는 현상을 확인했습니다. #137의 폭 기준 분리에서 추적합니다.
