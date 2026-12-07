# 신호교차로 3지 보행녹색 자동 추정

Windows Server 2025, 96 DPI, 1280×800에서 직접 캡처한 PR #98 후속 검증입니다. [Windows 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/47738080931)

주기 160초이며 현시 지정 보행녹색은 없습니다. 북측 SB 횡단보도는 22m, EB는 25m이고 WB 횡단보도는 없습니다. 자동 추정은 2현시 SB 60·29초, 1현시 EB 0·32초이며 분석을 완료했습니다. 이 실행의 개별 자동 추정 검사는 통과했고, 전체 현시 검사의 85m 조건식은 후속 CI에서 수정했습니다.

- [1·2현시 카드](01-phase-cards.png)
- [교통량·기타 SB](02-sb-traffic.png)
- [분석 결과](03-analysis-result.png)
