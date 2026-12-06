# beta.49 병합 전 검증 자료

- Windows Server 2025 · 96 DPI. 1024×720·1280×800에서 40개 상태, 274개 진입 차로 모두 표시, 최소 화살촉 3.047px. 접근로 내 렌더러 혼용 0건입니다. 예제 2 NB 직진의 표준 화살촉은 6.823px입니다. [실측 CSV](lane-measurements.csv) · [예제 수치](topology-checks.txt)
- Linux .NET 8에서 RB-01~24의 전체 계산 결과와 두 파일 형식의 왕복을 beta.48(`37cdc54`)과 대조했습니다. [회귀 CSV](rb-01-24-regression.csv)
- 신호교차로 평면도 35장(독립 출력 27장, 입력 탭 도면 영역 8장)과 비신호교차로 화면 18장을 PR #85 커밋 `5c6909a`에서 RGBA로 비교했습니다. 대상 중 노면표시 교체로 바뀐 장면은 49장이고, 4장은 동일했습니다. 비신호교차로 독립 평면도 8장도 추가로 대조했습니다. 노면표시 교체 외 픽셀 차이는 0입니다. [RGBA 비교 CSV](pixel-regression.csv)
- [도구 목록](windows-desktop/1024x720/verified-entry/01-tool-list.png) · [최근 파일 열기](windows-desktop/1024x720/verified-entry/02-open-recent.png) · [KHCS 열기](windows-desktop/1024x720/verified-entry/03-open-khcs.png)
- [1024×720 화면 폴더](windows-desktop/1024x720) · [1280×800 화면 폴더](windows-desktop/1280x800)
- [Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/47659534357) · [도면 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/47659652248)
- 1024px 툴바 넘침 [신호교차로](toolbar-overflow/toolbar-SignalWindow-menu.png) · [비신호교차로](toolbar-overflow/toolbar-UnsignalizedWindow-menu.png) · [회전교차로](toolbar-overflow/toolbar-RoundaboutWindow-menu.png)
