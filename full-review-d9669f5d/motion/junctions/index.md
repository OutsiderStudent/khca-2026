# 비신호·회전교차로 전환

통합 후보 `d9669f5d` Windows CI 캡처입니다. Windows Server 2025, 96 DPI, 1280×800에서 내장 예제와 빈 비신호교차로를 사용했습니다. [모션 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48769601275)

| 파일 묶음 | 연 방법과 확인 항목 |
| --- | --- |
| `control-type-show-*` | 비신호의 운영 유형을 무통제에서 양방향정지로 바꿉니다. 주도로 화살표가 일반 모드에서 서서히 나타나고 모션 줄이기에서 즉시 나타납니다. |
| `control-type-hide-*` | 양방향정지에서 무통제로 바꿉니다. 주도로 화살표만 사라집니다. |
| `roundabout-lane-warning-open-*` | 회전교차로 예제의 SB 허용 차로를 없앱니다. 일반 모드 경고 띠의 픽셀 높이는 0→13→28이며 모션 줄이기는 즉시 28px입니다. |
| `roundabout-lane-warning-close-*` | 허용 차로를 복구합니다. 일반 모드는 28→13→0px이며 모션 줄이기는 즉시 0px입니다. |

각 묶음에 시작·중간·끝과 모션 줄이기 프레임이 있습니다. `frames.tsv`에 캡처 요청 시각을 기록했습니다.
