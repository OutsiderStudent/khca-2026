# KHCA 2026 v0.1.0-beta.49 Windows 검증

Windows Server 2025, 96 DPI에서 캡처했습니다. [main 빌드](https://github.com/OutsiderStudent/khca-2026/actions/runs/47668221271) · [main 도면 회귀](https://github.com/OutsiderStudent/khca-2026/actions/runs/47668222718)

- [도구 목록](windows-desktop/1024x720/verified-entry/01-tool-list.png) · [최근 파일 열기](windows-desktop/1024x720/verified-entry/02-open-recent.png) · [KHCS 열기](windows-desktop/1024x720/verified-entry/03-open-khcs.png)
- [1024×720 입력·교통량·차로·전체 접근로·결과](windows-desktop/1024x720) · [1280×800 입력·교통량·차로·전체 접근로·결과](windows-desktop/1280x800)
- [5지·6지·3지·복원 도면과 노면표시 선택창](dynamic)
- [1024px 툴바 넘침 메뉴](toolbar-overflow/toolbar-RoundaboutWindow-menu.png)
- [차로 실측 CSV](lane-measurements.csv)에서 40개 상태, 274개 진입 차로 모두 표시, 최소 화살촉 3.047px, 접근로 내 렌더러 혼용 0건을 확인했습니다.
- [예제 수치](topology-checks.txt) · [RB-01~24 회귀 CSV](rb-01-24-regression.csv) · [RGBA 픽셀 비교 CSV](pixel-regression.csv)

실제 Windows 125%·150% 화면과 Microsoft Excel 인쇄는 최종 검증 단계로 이관합니다.
