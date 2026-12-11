# 탭 스크롤, 결과 행, 특수 입력

Windows CI 캡처 · Windows Server 2025 · 96 DPI · 1280×800 · 통합 `fcf4cfe5`.

[작업 창 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48711395971) · [개별 모션 프레임](https://github.com/OutsiderStudent/khca-2026/actions/runs/48711396219)

회전교차로 결과 행과 신호 특수 입력의 시나리오를 확인했습니다. 뒤이어 기본값 버튼을 찾는 검사에서 중단돼 전체 모션 검사를 재실행합니다.

## Claude 검토 체크포인트

- 탭 스크롤 중 분석 탭과 닫기 버튼이 같은 방향으로 이동합니다.
- 모션 줄이기에서 탭 이동은 즉시 끝납니다.
- 회전교차로는 도면에서 선택한 접근로의 결과 행에 포커스가 갑니다.
- 신호 특수 입력은 키보드로 켜고 끌 수 있습니다.
- 모션 줄이기에서도 특수 입력의 강조색과 결과 행 강조가 보입니다.

| 캡처 | 화면 | 연 방법 | 확인 항목 | 설정·단계 |
| --- | --- | --- | --- | --- |
| [01](workspace-tab-scroll-default-end-1280x800.png) | 열린 분석 탭 스크롤 | 합성 탭 13개를 열고 넘침 화살표 누르기 | 이동 위치와 모션 줄이기 즉시 표시 | 일반 · 끝 |
| [02](workspace-tab-scroll-default-middle-1280x800.png) | 열린 분석 탭 스크롤 | 합성 탭 13개를 열고 넘침 화살표 누르기 | 이동 위치와 모션 줄이기 즉시 표시 | 일반 · 중간 |
| [03](workspace-tab-scroll-default-start-1280x800.png) | 열린 분석 탭 스크롤 | 합성 탭 13개를 열고 넘침 화살표 누르기 | 이동 위치와 모션 줄이기 즉시 표시 | 일반 · 시작 |
| [04](workspace-tab-scroll-reduced-1280x800.png) | 열린 분석 탭 스크롤 | 합성 탭 13개를 열고 넘침 화살표 누르기 | 이동 위치와 모션 줄이기 즉시 표시 | 모션 줄이기 |
| [05](result-plan-link-default-end.png) | 회전교차로 도면과 접근로별 결과 행 | 도면에 포커스를 주고 방향키로 다음 접근로 선택 | 행 초점과 강조색 | 일반 · 끝 |
| [06](result-plan-link-default-middle.png) | 회전교차로 도면과 접근로별 결과 행 | 도면에 포커스를 주고 방향키로 다음 접근로 선택 | 행 초점과 강조색 | 일반 · 중간 |
| [07](result-plan-link-default-start.png) | 회전교차로 도면과 접근로별 결과 행 | 도면에 포커스를 주고 방향키로 다음 접근로 선택 | 행 초점과 강조색 | 일반 · 시작 |
| [08](result-plan-link-reduced-end.png) | 회전교차로 도면과 접근로별 결과 행 | 도면에 포커스를 주고 방향키로 다음 접근로 선택 | 행 초점과 강조색 | 모션 줄이기 · 끝 |
| [09](result-plan-link-reduced-middle.png) | 회전교차로 도면과 접근로별 결과 행 | 도면에 포커스를 주고 방향키로 다음 접근로 선택 | 행 초점과 강조색 | 모션 줄이기 · 중간 |
| [10](result-plan-link-reduced-start.png) | 회전교차로 도면과 접근로별 결과 행 | 도면에 포커스를 주고 방향키로 다음 접근로 선택 | 행 초점과 강조색 | 모션 줄이기 · 시작 |
| [11](special-row-default-end.png) | 신호교차로 특수 입력 행 | 기본 정보의 녹색신호 도착률 스위치를 Space로 전환 | 설정 즉시 변경과 행 강조색 | 일반 · 끝 |
| [12](special-row-default-middle.png) | 신호교차로 특수 입력 행 | 기본 정보의 녹색신호 도착률 스위치를 Space로 전환 | 설정 즉시 변경과 행 강조색 | 일반 · 중간 |
| [13](special-row-default-start.png) | 신호교차로 특수 입력 행 | 기본 정보의 녹색신호 도착률 스위치를 Space로 전환 | 설정 즉시 변경과 행 강조색 | 일반 · 시작 |
| [14](special-row-reduced-end.png) | 신호교차로 특수 입력 행 | 기본 정보의 녹색신호 도착률 스위치를 Space로 전환 | 설정 즉시 변경과 행 강조색 | 모션 줄이기 · 끝 |
| [15](special-row-reduced-middle.png) | 신호교차로 특수 입력 행 | 기본 정보의 녹색신호 도착률 스위치를 Space로 전환 | 설정 즉시 변경과 행 강조색 | 모션 줄이기 · 중간 |
| [16](special-row-reduced-start.png) | 신호교차로 특수 입력 행 | 기본 정보의 녹색신호 도착률 스위치를 Space로 전환 | 설정 즉시 변경과 행 강조색 | 모션 줄이기 · 시작 |
