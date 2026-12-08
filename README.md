# KHCA 2026 배포 검토 화면

## 최신 배포

- [v0.1.0-beta.57](v0.1.0-beta.57/README.md)
- [v0.1.0-beta.56](v0.1.0-beta.56/README.md)
- [v0.1.0-beta.55](v0.1.0-beta.55/README.md)

[도구별 실무 배포 기준 캡처](baselines/README.md) · [이전 버전 복원 목록](archive-index.md)

## beta.58 시설 도구 정비 검토

[11개 도구의 단계별 전후 캡처](review/beta.58-tools/README.md). 검토 종료 후 사용자 지시에 따라 정리합니다.

## beta.57 시설 도구 디자인 검토

[11개 도구 화면과 분석지](review/beta.57-tools/README.md). 이 검토 폴더는 최근 3개 버전 정리에서 제외하고 검토 후 사용자 지시로 삭제합니다.

## beta.49 노면표시 검토 (PR #86)

[벡터 시안, 치수와 검사 결과](road-markings-review/README.md)

## beta.49 회전교차로 입력·도면 (PR #85)

[Windows 직접 캡처와 신호·비신호 화면 대조](beta49-roundabout-parity/README.md)

## beta.49 툴바 넘침 (PR #84)

[Windows 직접 캡처 및 변경 전후 비교](beta49-toolbar-overflow/README.md)

설계·디자인·검토는 Claude가 맡고, Codex는 Claude의 지시를 구현하고 검증 화면을 기록합니다.

## 회전교차로 최신 재검토

[우회로 해제 확인창과 차로 배분 재검토](roundabout-layout-v2-lane-review/README.md)

[우회로 합산·양보 표시·결과 화면 재검토 캡처](roundabout-layout-v2-recheck/README.md)

[세그먼트·우회로·결과 카드 재검토 캡처](roundabout-layout-v2-final/README.md)

## 회전교차로 화면 2차 개선

[체크포인트별 Windows 캡처](roundabout-layout-v2/README.md)

## 회전교차로 화면 2차 개선 재검토

[재검토용 Windows 캡처](roundabout-layout-v2-review/README.md)

[v0.1.0-beta.47 릴리스](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.47)

## Windows 바탕화면에서 직접 캡처

Windows Server 2025 CI에서 실행 중인 창의 픽셀을 캡처했습니다. 1024×720px, 100% 배율(96 DPI)입니다. [캡처 실행 로그](https://github.com/OutsiderStudent/khca-2026/actions/runs/47514327183)

| 회전교차로 편람 예제 | 도면·기본 정보 | 도로 조건·교통량 | 분석 결과·서비스수준 도면 |
|---|---|---|---|
| 예제 1 · 네갈래 1차로형 | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/windows-desktop/example-1-input.png) | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/windows-desktop/example-1-traffic.png) | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/windows-desktop/example-1-result.png) |
| 예제 2 · 네갈래 2차로형 | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/windows-desktop/example-2-input.png) | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/windows-desktop/example-2-traffic.png) | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/windows-desktop/example-2-result.png) |

## 이전 비트맵 렌더링 자료

| 회전교차로 편람 예제 | 입력 · 1024px | 입력 · 넓은 배치 | 분석 결과 |
|---|---|---|---|
| 예제 1 · 네갈래 1차로형 | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/roundabout-input-1-1024.png) | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/roundabout-input-1-wide-document.png) | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/roundabout-1.png) |
| 예제 2 · 네갈래 2차로형 | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/roundabout-input-2-1024.png) | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/roundabout-input-2-wide-document.png) | [PNG](https://github.com/OutsiderStudent/khca-2026/blob/6849d32be2040147bf3dcb303335d48bd8683c25/v0.1.0-beta.47/roundabout-2.png) |

Windows Server 2025 CI에서 캡처했습니다. 넓은 배치 이미지는 1200px 작업공간에 해당하는 문서 영역입니다. [Windows 화면 검증](https://github.com/OutsiderStudent/khca-2026/actions/runs/47511273498)
