# 회전교차로 대각선 추가·삭제 검증

#85, #84, #86을 합친 검증 브랜치를 Windows Server 2025, 96 DPI에서 실행했습니다. [동적 실측 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47657446022) · [Windows 화면·수치·파일 왕복 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/47657445498)

## 원인과 결과

- 예제 1에 대각선을 추가하면 기준 4지용 차로 폭 규칙에서 벗어나 차로 폭이 25.312px에서 21.870px로 줄었습니다. 좌·직·우 기존 표시의 화살촉이 2.786px가 되어 3px 규칙으로 빠졌습니다. 측정된 방향 조합은 이미 렌더러에 있었고, 방위별로 대조한 저장값에서 기존 진출로 연결과 교통량이 일치했습니다.
- 표준 표시가 좁거나 대응 모양이 없는 경우 형상이 허용 방향을 모두 보여 주는 짧은 별표 6 구성 표시를 사용합니다. 기준은 실제로 그린 화살촉의 가장 짧은 변입니다. 예제 1의 해당 좌·직·우 화살촉은 5.367px입니다.
- 3지 축소 후 NB의 직진 화살대는 도면·차로 카드·선택창 모두 곧게 그립니다. 카드와 선택창은 유턴을 포함한 전체 방향을 확인할 수 있습니다.
- 신규 대각선은 추가 시점의 새 분석 기본 진출 방향을 갖고 교통량 0으로 시작합니다. 예제 1·2는 대각선을 한 개와 두 개 추가한 뒤에도 각각 59.0284초/대 F와 17.4584초/대 C였습니다. 정방향 삭제 후 복원도 같은 결과였습니다. [수치 로그](topology-checks.txt)
- 새 분석과 예제 1·2에 대해 두 창 크기의 추가·삭제·복원 포함 30개 상태에서 170개 차로 모두 표시됐으며 전체 최소 화살촉은 3.047px였습니다. [차로별 실측 CSV](lane-measurements.csv)

## RB-01~24 회귀

보관된 합성 입력을 Linux .NET 8로 실행했습니다. beta.48 배포 기준 `37cdc54`와 결합 검증 `a682335`의 24건 전체 계산 결과를 비교해 동일함을 확인했습니다. 각 시나리오에서 .khcm26의 저장·재열기 입력값이 같았고, 보관 .khcs와 다시 변환한 .khcs의 평균제어지체 및 서비스수준도 일치했습니다. [RB-01~24 회귀 CSV](rb-01-24-regression.csv)

## Windows 캡처 · 대각선 추가와 복원

| 크기 | 입력 | 5지 | 6지 | 3지 | 4지 복원 |
| --- | --- | --- | --- | --- | --- |
| 1024×720 | 새 분석 | [5지 · 5/5](1024x720/new-5-add.png) | [6지 · 6/6](1024x720/new-6-add.png) | [3지 · 3/3](1024x720/new-3-delete.png) | [복원 · 4/4](1024x720/new-4-restore.png) |
| 1024×720 | 예제 1 | [5지 · 5/5](1024x720/example-1-5-add.png) | [6지 · 6/6](1024x720/example-1-6-add.png) | [3지 · 3/3](1024x720/example-1-3-delete.png) | [복원 · 4/4](1024x720/example-1-4-restore.png) |
| 1024×720 | 예제 2 | [5지 · 9/9](1024x720/example-2-5-add.png) | [6지 · 10/10](1024x720/example-2-6-add.png) | [3지 · 6/6](1024x720/example-2-3-delete.png) | [복원 · 8/8](1024x720/example-2-4-restore.png) |
| 1280×800 | 새 분석 | [5지 · 5/5](1280x800/new-5-add.png) | [6지 · 6/6](1280x800/new-6-add.png) | [3지 · 3/3](1280x800/new-3-delete.png) | [복원 · 4/4](1280x800/new-4-restore.png) |
| 1280×800 | 예제 1 | [5지 · 5/5](1280x800/example-1-5-add.png) | [6지 · 6/6](1280x800/example-1-6-add.png) | [3지 · 3/3](1280x800/example-1-3-delete.png) | [복원 · 4/4](1280x800/example-1-4-restore.png) |
| 1280×800 | 예제 2 | [5지 · 9/9](1280x800/example-2-5-add.png) | [6지 · 10/10](1280x800/example-2-6-add.png) | [3지 · 6/6](1280x800/example-2-3-delete.png) | [복원 · 8/8](1280x800/example-2-4-restore.png) |

## 차로 편집과 전체 접근로 보기

[양보형 선택 상자 재캡처 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47657998812)

| 크기 | NB 직진 차로 카드 | 노면표시 선택창 | 예제 1 우회로 | 예제 2 우회로 | 6지 우회로 | 전체 접근로 보기 |
| --- | --- | --- | --- | --- | --- | --- |
| 1024×720 | [카드](1024x720/straight-card.png) | [선택창](1024x720/straight-picker.png) | [예제 1](1024x720/example-1-06-bypass-yield.png) | [예제 2](1024x720/example-2-06-bypass-yield.png) | [6지](1024x720/six-leg-06-bypass-yield.png) | [펼친 표](1024x720/six-leg-18-all-approaches.png) |
| 1280×800 | [카드](1280x800/straight-card.png) | [선택창](1280x800/straight-picker.png) | [예제 1](1280x800/example-1-06-bypass-yield.png) | [예제 2](1280x800/example-2-06-bypass-yield.png) | [6지](1280x800/six-leg-06-bypass-yield.png) | [펼친 표](1280x800/six-leg-18-all-approaches.png) |
