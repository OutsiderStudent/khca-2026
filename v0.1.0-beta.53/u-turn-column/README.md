# 신호교차로 유턴 교통량 열

Windows Server 2025, 96 DPI, 1280×800 직접 캡처입니다.

- [유턴 차로 없음 · 좌·직·우](01-no-u-turn-lane.png)
- [좌·유턴 차로 적용 · 유턴 열 추가](02-u-turn-lane.png)
- [마지막 유턴 차로 해제 확인창](03-confirm-clear.png)
- [기존 파일의 유턴 교통량 오류 셀](04-imported-error.png)
- [5지 교통량 표](5-leg.png) · [6지 교통량 표](6-leg.png)

확인하면 승용차·버스·화물차 교통량을 0으로 정리합니다. 취소하면 차로와 세 차종 교통량을 유지합니다. 차로가 없는 기존 .khcm26·.khcs의 입력은 보존하고 분석을 막습니다. 5·6지는 현행 유턴 비지원 범위를 적용합니다. [Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/47750499532) · [실행 로그](../auto-pedestrian/log.txt)
