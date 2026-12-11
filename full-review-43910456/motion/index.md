# 계산 과정 스크롤과 노면표시 차로 변경

Windows CI 캡처 · Windows Server 2025 · 96 DPI · 1280×800 · 통합 후보 `43910456`. [Windows 검사와 행 로그](https://github.com/OutsiderStudent/khca-2026/actions/runs/48722446057) · [프레임 요청 시각](frames.tsv)

| 동작 | 일반 | 모션 줄이기 |
| --- | --- | --- |
| 계산 단계 45개 중 38단계를 선택하여 창을 열기 | [시작](calculation-step-default-start.png) · [중간](calculation-step-default-middle.png) · [끝](calculation-step-default-end.png) | [시작](calculation-step-reduced-start.png) · [중간](calculation-step-reduced-middle.png) · [끝](calculation-step-reduced-end.png) |
| 일괄 노면표시에서 1차로를 우회전으로 바꿔 2차로로 이동 | [시작](lane-marking-picker-default-start.png) · [중간](lane-marking-picker-default-middle.png) · [끝](lane-marking-picker-default-end.png) | [시작](lane-marking-picker-reduced-start.png) · [중간](lane-marking-picker-reduced-middle.png) · [끝](lane-marking-picker-reduced-end.png) |

계산 과정 검사 로그에서 일반 모드는 첫 표시 행 1과 선택 행 1로 시작해 첫 표시 행 18, 선택 행 38로 끝났습니다. 모션 줄이기에서는 시작부터 38행이 선택되어 표시됩니다. 배경을 새로 그리는 동안 화면의 스크롤 위치가 진행될 수 있어 프레임과 요청 시점의 첫 행은 다를 수 있습니다. 노면표시 검사에서는 1차로의 저장 값과 2차로 제목이 곧바로 갱신되는 것을 확인했습니다.
