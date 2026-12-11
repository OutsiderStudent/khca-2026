# 창 크기에 따른 분석 도구 목록

#131 후보 `96224085`의 Windows Server 2025, 96 DPI 화면입니다. 연달아 창 높이와 폭을 바꾼 뒤 펼친 목록의 폭이 기본 220px로 돌아오는지 검사했습니다. [Windows 캡처와 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48753601815)

| 화면 | 조작으로 확인할 점 |
| --- | --- |
| [1024×720](workspace-icons-four-groups-1024x720.png) | 낮은 창에서 네 그룹의 도구 14개와 열린 탭 배지가 모두 보입니다. |
| [1024×776](workspace-navigation-below-height-threshold.png) | 펼친 목록이 들어가지 않는 높이에서 아이콘을 표시합니다. |
| [1024×778](workspace-navigation-above-height-threshold.png) | 높이 경계 위에서 도구 이름과 ‘(검증 전)’ 보조 글씨가 표시됩니다. |
| [1280×800](workspace-tool-list-1280x800.png) | 크기를 여러 번 바꾼 뒤에도 원래 목록 폭과 그룹 순서가 복원됩니다. |

[네 화면 나란히 비교](compare.png)
