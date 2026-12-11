# 공용 모션 중간 검토

Windows CI 캡처 · Windows Server 2025 · 96 DPI · 1280×800 · ecdcec30

이미지는 실제 화면입니다. GIF는 변경 영역으로 자른 프레임 세 장을 이어 만들었습니다. 전체 프레임은 표에서 열 수 있습니다. [Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48701689628)

## Claude 검토 체크포인트

- 초점 테두리가 입력 위치를 그대로 둔 채 바뀝니다.
- 세부 조건 전환의 높이와 화살표를 살펴봅니다.
- 잘못된 수치는 같은 칸의 테두리와 안내로 확인합니다.
- 재분석 후 결과 숫자와 등급은 바로 읽을 수 있습니다.
- 모션 줄이기 상태에서 각 숫자와 텍스트가 동일하게 표시됩니다.

| 효과 | 연 방법 | 확인 항목 | 일반 | 모션 줄이기 |
| --- | --- | --- | --- | --- |
| [입력 초점 GIF](focus.gif) | 보행량 입력칸에 초점을 둠 | 테두리 색 전환과 모션 줄이기의 즉시 강조 | [시작](focus-default-start.png) / [중간](focus-default-middle.png) / [끝](focus-default-end.png) | [시작](focus-reduced-start.png) / [중간](focus-reduced-middle.png) / [끝](focus-reduced-end.png) |
| [세부 조건 GIF](disclosure.gif) | 보행속도의 세부 조건을 펼침 | 화살표와 카드 높이 변화. 아래쪽 일부는 뷰포트 밖입니다. | [시작](disclosure-default-start.png) / [중간](disclosure-default-middle.png) / [끝](disclosure-default-end.png) | [시작](disclosure-reduced-start.png) / [중간](disclosure-reduced-middle.png) / [끝](disclosure-reduced-end.png) |
| [입력 오류 GIF](input-error.gif) | 보행량 −1로 분석 실행 | 입력칸 테두리 위치 변화와 오류 문구 | [시작](input-error-default-start.png) / [중간](input-error-default-middle.png) / [끝](input-error-default-end.png) | [시작](input-error-reduced-start.png) / [중간](input-error-reduced-middle.png) / [끝](input-error-reduced-end.png) |
| [재분석 강조 GIF](result-change.gif) | 보행량을 바꿔 재분석 | 바뀐 행의 강조. 모션 줄이기에서는 색을 유지한 뒤 해제합니다. | [시작](result-change-default-start.png) / [중간](result-change-default-middle.png) / [끝](result-change-default-end.png) | [시작](result-change-reduced-start.png) / [중간](result-change-reduced-middle.png) / [끝](result-change-reduced-end.png) |
| [상태 표시줄 GIF](status.gif) | 입력 확인 문구를 바꿈 | 이전 문구가 사라지고 새 문구가 나타나는 과정 | [시작](status-default-start.png) / [중간](status-default-middle.png) / [끝](status-default-end.png) | [시작](status-reduced-start.png) / [중간](status-reduced-middle.png) / [끝](status-reduced-end.png) |

이 회차에서 화면 전환 기준 높이는 797px이었습니다. 도구 목록 캡처는 고정 800px 검사에서 멈췄으며 새 후보에서 실제 전환 높이로 확인합니다. 결과 오래됨 띠와 탭 닫기는 같은 전환을 연속 촬영하는 검사로 다시 확인합니다.
