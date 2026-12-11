# 신호 최적화 적용 뒤 녹색시간과 주기 강조

Windows CI 캡처 · Windows Server 2025 · 96 DPI · 1280×800 · 통합 14b5b5f3. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48736546336)

두 현시 합성 교차로에서 유효한 최적화 후보를 적용하면 결과 탭을 바로 표시합니다. 현시 시간·이동 탭으로 돌아와 주기와 첫 현시의 바뀐 녹색시간을 확인합니다.

| 검토 항목 | 시작 | 중간 | 끝 |
| --- | --- | --- | --- |
| 기본 모션의 강조가 사라지는 과정 | [처음 표시](signal-timing-applied-default-start.png) | [강조가 옅어짐](signal-timing-applied-default-middle.png) | [강조 종료](signal-timing-applied-default-end.png) |
| 모션 줄이기의 고정 강조와 해제 | [즉시 강조](signal-timing-applied-reduced-start.png) | [같은 강조 유지](signal-timing-applied-reduced-middle.png) | [강조 해제](signal-timing-applied-reduced-end.png) |

두 번째 현시의 녹색시간은 바뀌지 않아 추가 강조가 나타나지 않습니다. 검사에서 최적화 적용 직후 결과 탭이 표시되는 것과 강조가 약 1.5초 후 해제되는 것을 확인했습니다.
