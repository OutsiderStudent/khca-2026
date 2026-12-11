# 모션과 모션 줄이기

Windows CI 캡처 · Windows Server 2025 · 96 DPI · 통합 커밋 `8ed002ca`.
[전체 모션 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48717038577)

## Claude 검토 체크포인트

- 일반과 모션 줄이기의 전환을 각 효과의 세 프레임에서 비교합니다.
- 입력값과 결과 수치는 최종값을 바로 표시합니다.
- 탭 및 이동 설정의 키보드 포커스가 전환 후 보존됩니다.
- 회전교차로 도면의 설정을 바꾸어도 접근로가 그대로 선택됩니다.
- 바운스와 탭 넘침은 열려 있는 실제 문서가 있는 상태에서 확인합니다.

작업 창의 [배지 바운스](../../full-review-6bdc2dc7/workspace/index.md) · [넘침 스크롤](../../full-review-fcf4cfe5/motion/index.md)

| 화면·연 방법 | 일반 시작·중간·끝 | 모션 줄이기 시작·중간·끝 | GIF |
| --- | --- | --- | --- |
| 보행속도를 바꿔 접힌 세부 조건에 변경 1이 즉시 보이는지 확인 | [시작](detail-count-default-start.png) · [중간](detail-count-default-middle.png) · [끝](detail-count-default-end.png) | [시작](detail-count-reduced-start.png) · [중간](detail-count-reduced-middle.png) · [끝](detail-count-reduced-end.png) | — |
| 비신호 도면의 가운데 화살표를 눌러 주도로 축이 바뀌는지 확인 | [시작](major-axis-default-start.png) · [중간](major-axis-default-middle.png) · [끝](major-axis-default-end.png) | [시작](major-axis-reduced-start.png) · [중간](major-axis-reduced-middle.png) · [끝](major-axis-reduced-end.png) | — |
| 보행 세부 조건을 펼쳐 화살표와 접힘 높이 확인 | [시작](disclosure-default-start.png) · [중간](disclosure-default-middle.png) · [끝](disclosure-default-end.png) | [시작](disclosure-reduced-start.png) · [중간](disclosure-reduced-middle.png) · [끝](disclosure-reduced-end.png) | [재생](disclosure.gif) |
| 같은 작업 창의 분석 탭 전환과 입력 라벨 표시 | [시작](document-content-default-start.png) · [중간](document-content-default-middle.png) · [끝](document-content-default-end.png) | [시작](document-content-reduced-start.png) · [중간](document-content-reduced-middle.png) · [끝](document-content-reduced-end.png) | — |
| 보행량 입력으로 포커스를 이동해 테두리 확인 | [시작](focus-default-start.png) · [중간](focus-default-middle.png) · [끝](focus-default-end.png) | [시작](focus-reduced-start.png) · [중간](focus-reduced-middle.png) · [끝](focus-reduced-end.png) | — |
| 보행 분석 결과에서 입력 탭으로 돌아와 글자색 확인 | [시작](inner-tab-content-default-start.png) · [중간](inner-tab-content-default-middle.png) · [끝](inner-tab-content-default-end.png) | [시작](inner-tab-content-reduced-start.png) · [중간](inner-tab-content-reduced-middle.png) · [끝](inner-tab-content-reduced-end.png) | — |
| 보행량에 음수를 넣고 분석해 입력 오류 표시 확인 | [시작](input-error-default-start.png) · [중간](input-error-default-middle.png) · [끝](input-error-default-end.png) | [시작](input-error-reduced-start.png) · [중간](input-error-reduced-middle.png) · [끝](input-error-reduced-end.png) | [재생](input-error.gif) |
| 도움말 메뉴를 열어 메뉴 위치와 페이드 확인 | [시작](menu-default-start.png) · [중간](menu-default-middle.png) · [끝](menu-default-end.png) | [시작](menu-reduced-start.png) · [중간](menu-reduced-middle.png) · [끝](menu-reduced-end.png) | — |
| 4지 현시에서 직진 이동 설정을 Space로 전환 | [시작](movement-4-default-start.png) · [중간](movement-4-default-middle.png) · [끝](movement-4-default-end.png) | [시작](movement-4-reduced-start.png) · [중간](movement-4-reduced-middle.png) · [끝](movement-4-reduced-end.png) | — |
| 6지 현시에서 선택한 이동 설정을 Space로 전환 | [시작](movement-6-default-start.png) · [중간](movement-6-default-middle.png) · [끝](movement-6-default-end.png) | [시작](movement-6-reduced-start.png) · [중간](movement-6-reduced-middle.png) · [끝](movement-6-reduced-end.png) | — |
| 높이를 늘려 아이콘 목록에서 도구 이름 목록으로 전환 | [시작](navigation-default-start.png) · [중간](navigation-default-middle.png) · [끝](navigation-default-end.png) | [시작](navigation-reduced-start.png) · [중간](navigation-reduced-middle.png) · [끝](navigation-reduced-end.png) | [재생](navigation.gif) |
| 보행과 신호 도구 사이를 전환해 선택 배경 확인 | [시작](navigation-selection-default-start.png) · [중간](navigation-selection-default-middle.png) · [끝](navigation-selection-default-end.png) | [시작](navigation-selection-reduced-start.png) · [중간](navigation-selection-reduced-middle.png) · [끝](navigation-selection-reduced-end.png) | — |
| 4지에서 2현시를 선택해 이동 화살표가 바뀌는 도면 확인 | [시작](phase-guides-default-start.png) · [중간](phase-guides-default-middle.png) · [끝](phase-guides-default-end.png) | [시작](phase-guides-reduced-start.png) · [중간](phase-guides-reduced-middle.png) · [끝](phase-guides-reduced-end.png) | — |
| 신호 PHF 일괄 적용 뒤 알림과 취소 버튼 확인 | [시작](phf-apply-default-start.png) · [중간](phf-apply-default-middle.png) · [끝](phf-apply-default-end.png) | [시작](phf-apply-reduced-start.png) · [중간](phf-apply-reduced-middle.png) · [끝](phf-apply-reduced-end.png) | — |
| 고속도로 편도 차로 수를 기본값으로 되돌려 값과 포커스 확인 | [시작](reset-default-default-start.png) · [중간](reset-default-default-middle.png) · [끝](reset-default-default-end.png) | [시작](reset-default-reduced-start.png) · [중간](reset-default-reduced-middle.png) · [끝](reset-default-reduced-end.png) | — |
| 보행 분석 뒤 카드의 배경과 제목이 나타날 때 최종 수치가 즉시 보이는지 확인 | [시작](result-arrival-default-start.png) · [중간](result-arrival-default-middle.png) · [끝](result-arrival-default-end.png) | [시작](result-arrival-reduced-start.png) · [중간](result-arrival-reduced-middle.png) · [끝](result-arrival-reduced-end.png) | — |
| 보행량 변경 뒤 재분석해 달라진 결과 칸 확인 | [시작](result-change-default-start.png) · [중간](result-change-default-middle.png) · [끝](result-change-default-end.png) | [시작](result-change-reduced-start.png) · [중간](result-change-reduced-middle.png) · [끝](result-change-reduced-end.png) | [재생](result-change.gif) |
| 회전교차로 서비스수준 도면의 접힘 높이 확인 | [시작](result-plan-fold-default-start.png) · [중간](result-plan-fold-default-middle.png) · [끝](result-plan-fold-default-end.png) | [시작](result-plan-fold-reduced-start.png) · [중간](result-plan-fold-reduced-middle.png) · [끝](result-plan-fold-reduced-end.png) | — |
| 회전교차로 도면에서 방향키로 이동해 결과 행 포커스 확인 | [시작](result-plan-link-default-start.png) · [중간](result-plan-link-default-middle.png) · [끝](result-plan-link-default-end.png) | [시작](result-plan-link-reduced-start.png) · [중간](result-plan-link-reduced-middle.png) · [끝](result-plan-link-reduced-end.png) | — |
| 회전교차로 도면 표시를 서비스수준에서 평균제어지체로 전환 | [시작](result-plan-metric-default-start.png) · [중간](result-plan-metric-default-middle.png) · [끝](result-plan-metric-default-end.png) | [시작](result-plan-metric-reduced-start.png) · [중간](result-plan-metric-reduced-middle.png) · [끝](result-plan-metric-reduced-end.png) | — |
| 신호교차로 녹색신호 도착률 스위치를 Space로 전환 | [시작](special-row-default-start.png) · [중간](special-row-default-middle.png) · [끝](special-row-default-end.png) | [시작](special-row-reduced-start.png) · [중간](special-row-reduced-middle.png) · [끝](special-row-reduced-end.png) | — |
| 회전교차로 교통량을 바꿔 이전 결과 안내 띠 확인 | [시작](stale-result-default-start.png) · [중간](stale-result-default-middle.png) · [끝](stale-result-default-end.png) | [시작](stale-result-reduced-start.png) · [중간](stale-result-reduced-middle.png) · [끝](stale-result-reduced-end.png) | [재생](stale-result.gif) |
| 보행자시설 상태 표시줄 문구 전환 | [시작](status-default-start.png) · [중간](status-default-middle.png) · [끝](status-default-end.png) | [시작](status-reduced-start.png) · [중간](status-reduced-middle.png) · [끝](status-reduced-end.png) | — |
| 분석 탭을 닫아 옆 탭 자리와 포커스 확인 | [시작](tab-close-default-start.png) · [중간](tab-close-default-middle.png) · [끝](tab-close-default-end.png) | [시작](tab-close-reduced-start.png) · [중간](tab-close-reduced-middle.png) · [끝](tab-close-reduced-end.png) | [재생](tab-close.gif) |
| 도구 선택창에서 기타시설 그룹을 열어 목록과 화살표 확인 | [시작](tool-picker-default-start.png) · [중간](tool-picker-default-middle.png) · [끝](tool-picker-default-end.png) | [시작](tool-picker-reduced-start.png) · [중간](tool-picker-reduced-middle.png) · [끝](tool-picker-reduced-end.png) | — |
