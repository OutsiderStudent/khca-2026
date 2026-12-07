# beta.50 후속 검토

최종 적용 범위와 통과한 픽셀 대조는 [beta.50 최종 검증](final/)에 있습니다. 아래는 범위 조정 전 검토 기록입니다.

Windows Server 2025, 96 DPI에서 바탕화면을 직접 캡처했습니다. [PR #92](https://github.com/OutsiderStudent/khca-2026/pull/92) · [Windows 검증](https://github.com/OutsiderStudent/khca-2026/actions/runs/47717570269)

| 화면 | 1024×720 | 1280×800 |
|---|---|---|
| 신호교차로 툴바 | [넘침 메뉴](toolbar/toolbar-SignalWindow-1024-menu.png) | [툴바](toolbar/toolbar-SignalWindow-wide.png) |
| 비신호교차로 툴바 | [넘침 메뉴](toolbar/toolbar-UnsignalizedWindow-1024-menu.png) | [툴바](toolbar/toolbar-UnsignalizedWindow-wide.png) |
| 회전교차로 툴바 | [넘침 메뉴](toolbar/toolbar-RoundaboutWindow-1024-menu.png) | [툴바](toolbar/toolbar-RoundaboutWindow-wide.png) |
| 우회로 끄기 | [권장 선택](windows-desktop/1024x720/example-2/20-bypass-lane-confirmation.png) | [권장 선택](windows-desktop/1280x800/example-2/20-bypass-lane-confirmation.png) |
| 일반·유턴 포함 노면표시 | [신규 선택](windows-desktop/1024x720/example-2/30-marking-uturn-selected.png) · [직접 지정](windows-desktop/1024x720/example-2/31-marking-custom.png) | [신규 선택](windows-desktop/1280x800/example-2/30-marking-uturn-selected.png) · [직접 지정](windows-desktop/1280x800/example-2/31-marking-custom.png) |

- 기존 넘침 우선순위에 따라 일괄 분석은 신호와 회전 1024px, 비신호 [924px](toolbar/toolbar-UnsignalizedWindow-menu.png) 캡처에서 메뉴에 표시됩니다. 실제 메뉴 항목의 글자 시작은 모두 x=30px, 아이콘 시작은 x=9px입니다. [좌표 CSV](toolbar/overflow-text-positions.csv)
- 신호 도면 38개와 비신호 화면 18개의 RGBA 차이는 0이었습니다. 1280×800 툴바는 각 화면에서 일괄 분석 버튼 안 711픽셀이 달랐습니다. 기본 아이콘 배치를 적용하면서 버튼 윤곽과 라벨 위치도 달라져 아이콘에만 차이를 허용하는 기준을 통과하지 못했습니다. [픽셀 비교 CSV](rgba-comparison.csv)
- 회전교차로 도면 40개 상태에서 진입 차로 274개 모두 표시, 최소 화살촉 3.047px, 접근로 내 렌더러 혼용 0건입니다. [차로 실측 CSV](lane-measurements.csv) · [도면 상태 검사](topology-checks.txt)
- 우회전 표시의 그림 3-57 기준 최대 윤곽 편차는 22.31에서 22.17로 줄었으며 좌회전 경로는 동일합니다. [벡터 전후](markings/right-before-after.png) · [편차 CSV](markings/outline-deviation.csv)
- Linux .NET 8에서 RB-01~24의 beta.49 계산 및 두 파일 형식 왕복 결과를 확인했습니다. [결과 CSV](rb-01-24-regression.csv)

실제 Windows 125%·150%와 Microsoft Excel 인쇄는 최종 검증 단계 이관입니다.

## 2026-12-07 재검토

단독 우회전 연속 곡선 후보는 안쪽·바깥쪽 굽힘 부호 변화 0회 및 접합 각도 차이 1° 이하를 충족했습니다. 그림 3-57 대비 최대 윤곽 편차 37.55가 허용값 22.17을 초과해 beta.50 배포를 보류했습니다. [400% 확대 윤곽 대조](markings/right-400-percent-overlay.png) · [측정값](markings/right-curve-measurements.csv)

- 단독 우회전 1280×800 [선택창 5 우](windows-desktop/1280x800/example-2/33-right-marking-picker.png) · [차로 카드](windows-desktop/1280x800/example-2/32-right-marking-lane-and-plan.png) · [평면도, WB 방향 2차로](windows-desktop/1280x800/example-2/34-right-marking-on-plan.png)
- 세 도구에서 일괄 분석과 분석지 내보내기 아이콘을 각각 실측했습니다. 두 아이콘의 크기 11×13px, 최저 명도 101, 글자 간격 6px이 같았습니다. [아이콘 실측](toolbar/toolbar-icon-measurements.csv)
