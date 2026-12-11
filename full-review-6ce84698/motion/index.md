# 분석 실행 진행 표시

Windows Server 2025, 96 DPI, 1280×800, 통합 커밋 6ce84698.
신호교차로 편람 예제와 검사에 필요한 합성 입력을 사용했습니다.

[Windows 모션 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48840722705)

| 조작과 확인 항목 | 일반 | 모션 줄이기 |
| --- | --- | --- |
| 신호교차로 분석 중 입력을 수정합니다. 300ms 뒤 진행을 표시하고 변경 전 결과는 화면에 반영하지 않습니다. | [시작](signal-analysis-progress-default-start.png) · [중간](signal-analysis-progress-default-middle.png) · [끝](signal-analysis-progress-default-end.png) | [시작](signal-analysis-progress-reduced-start.png) · [중간](signal-analysis-progress-reduced-middle.png) · [끝](signal-analysis-progress-reduced-end.png) |
| 합성 작업에서 300ms 전에는 진행 표시가 숨겨집니다. 작업을 마치면 일반 모션에서 서서히 사라집니다. | [시작](toolbar-progress-default-start.png) · [중간](toolbar-progress-default-middle.png) · [끝](toolbar-progress-default-end.png) | [시작](toolbar-progress-reduced-start.png) · [중간](toolbar-progress-reduced-middle.png) · [끝](toolbar-progress-reduced-end.png) |

모션 줄이기에서는 링 대신 점과 ‘분석 중’을 표시합니다. 작업을 마치면 표시를 즉시 닫습니다.

[일반 모션에서 아이콘이 사라지는 중간 프레임](toolbar-progress-fade-default-middle.png)
