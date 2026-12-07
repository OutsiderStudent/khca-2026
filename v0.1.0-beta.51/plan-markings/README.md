# beta.51 노면표시 검증

Windows Server 2025, 96 DPI 바탕화면 직접 캡처입니다.
검증 커밋 `2f1b3ab0888decb27efd02e03ce387d3f407f12b` · [신호·비신호 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/47729756893) · [회전교차로 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/47729756856)

[1442×932 합성 입력의 beta.48·beta.50·수정본 도면 비교](1442x932-beta48-beta50-candidate.png)

| 도구 | 창 크기 | 그림 표시 | 최소 화살촉(px) |
| --- | --- | ---: | ---: |
| 신호 | 1024x720 | 230/230 | 3.000 |
| 신호 | 1280x800 | 230/230 | 3.000 |
| 신호 | 1440x900 | 230/230 | 3.000 |
| 비신호 | 1024x720 | 20/20 | 3.001 |
| 비신호 | 1280x800 | 20/20 | 3.001 |
| 비신호 | 1440x900 | 20/20 | 3.001 |
| 회전 | 1024x720 | 137/137 | 3.047 |
| 회전 | 1280x800 | 137/137 | 3.047 |

[신호·비신호 실측](plan-markings.csv) · [회전교차로 40상태 실측](roundabout-lane-measurements.csv) · [RGBA 비교](pixel-regression.csv)

beta.50과 대조한 235개 화면·영역에서 허용 영역 밖 RGBA 차이는 0픽셀입니다. 변경 영역은 도면, 황색 기본값과 보행녹색의 현시 카드, 진출 갈래를 반영한 교통량 표입니다. 결과 화면 비교에서 Windows 테두리와 파일명에 따라 달라지는 문서 탭을 제외했습니다.
