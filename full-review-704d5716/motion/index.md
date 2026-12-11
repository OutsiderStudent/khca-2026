# 통합 Windows 모션 후속 검토

Windows Server 2025, 96 DPI, 작업 창 1280×800, 통합 커밋 704d5716.
아래 장면은 KHCA 내장 예제와 합성 입력으로 촬영했습니다. 이 폴더에는 이번에 변경한 모션 화면을 담았습니다.

[Windows CI 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48837572520)

| 조작과 확인 항목 | 일반 | 모션 줄이기 |
| --- | --- | --- |
| 저장 확인창 열기 · 기본 선택과 창을 확대하며 표시하는 과정 | [시작](confirmation-open-default-start.png) · [중간](confirmation-open-default-middle.png) · [끝](confirmation-open-default-end.png) | [시작](confirmation-open-reduced-start.png) · [중간](confirmation-open-reduced-middle.png) · [끝](confirmation-open-reduced-end.png) |
| 저장 안 함 선택 · 닫힐 때 선택값이 유지되는지 확인 | [시작](confirmation-close-default-start.png) · [중간](confirmation-close-default-middle.png) · [끝](confirmation-close-default-end.png) | [시작](confirmation-close-reduced-start.png) · [중간](confirmation-close-reduced-middle.png) · [끝](confirmation-close-reduced-end.png) |
| 아래쪽 입력칸에 오류를 표시한 뒤 포커스와 화면 위치 확인 | [시작](error-reveal-scroll-default-start.png) · [중간](error-reveal-scroll-default-middle.png) · [끝](error-reveal-scroll-default-end.png) | [시작](error-reveal-scroll-reduced-start.png) · [중간](error-reveal-scroll-reduced-middle.png) · [끝](error-reveal-scroll-reduced-end.png) |
| 계산 과정의 아래쪽 38단계를 열고 실제 표가 이동하는지 확인 | [시작](calculation-step-default-start.png) · [중간](calculation-step-default-middle.png) · [끝](calculation-step-default-end.png) | [시작](calculation-step-reduced-start.png) · [중간](calculation-step-reduced-middle.png) · [끝](calculation-step-reduced-end.png) |

일반 모션에서 표의 첫 표시 행은 1 → 6 → 19행이며 마지막에 38단계를 강조합니다. 모션 줄이기에서는 처음부터 38단계가 선택됩니다.
