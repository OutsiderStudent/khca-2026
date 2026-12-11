# 도구 선택 배경과 메뉴 전환

Windows CI 캡처입니다. Windows Server 2025, 96 DPI, 1280×800을 사용했습니다. [실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48707106499)

- 도구 선택은 보행자시설에서 신호교차로로 이동합니다. 목록 행을 고정하고 선택 배경만 이동하는지 확인합니다.
- 도움말 메뉴는 열 때 짧게 움직이고 나타납니다. 모션 줄이기에서는 열자마자 메뉴가 제 위치에 불투명하게 표시됩니다.

| 순번 | 확인할 동작 | 조건 | 단계 | 경과(ms) |
| --- | --- | --- | --- | ---: |
| [00](navigation-selection-default-start.png) | 도구 선택 배경 | 일반 | 시작 | 28.5 |
| [01](navigation-selection-default-middle.png) | 도구 선택 배경 | 일반 | 중간 | 179.4 |
| [02](navigation-selection-default-end.png) | 도구 선택 배경 | 일반 | 끝 | 499.0 |
| [03](navigation-selection-reduced-start.png) | 도구 선택 배경 | 모션 줄이기 | 시작 | 18.4 |
| [04](navigation-selection-reduced-middle.png) | 도구 선택 배경 | 모션 줄이기 | 중간 | 161.8 |
| [05](navigation-selection-reduced-end.png) | 도구 선택 배경 | 모션 줄이기 | 끝 | 474.5 |
| [06](menu-default-start.png) | 도움말 메뉴 | 일반 | 시작 | 6.2 |
| [07](menu-default-middle.png) | 도움말 메뉴 | 일반 | 중간 | 118.2 |
| [08](menu-default-end.png) | 도움말 메뉴 | 일반 | 끝 | 339.3 |
| [09](menu-reduced-start.png) | 도움말 메뉴 | 모션 줄이기 | 시작 | 1.4 |
| [10](menu-reduced-middle.png) | 도움말 메뉴 | 모션 줄이기 | 중간 | 116.8 |
| [11](menu-reduced-end.png) | 도움말 메뉴 | 모션 줄이기 | 끝 | 326.4 |
