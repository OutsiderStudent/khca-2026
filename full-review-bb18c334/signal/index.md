# 교차로 가운데 모서리 측대

Windows CI 캡처 · Server 2025 · 96 DPI. 왼쪽은 통합 `b0f9ce11`, 오른쪽은 P2 `bb18c334`입니다. 두 쪽은 1024×720과 1280×800 작업 창에서 도면을 잘라 나란히 배치했습니다. [기준 Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48676903339) · [수정 후 Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48678774425)

## 검토 체크포인트

- 모서리와 접근로 측대 두께를 비교합니다.
- 두 측대가 만나는 자리에서 끊김이 없는지 확인합니다.
- 가속·감속차로로 넓어진 입구의 모양을 확인합니다.
- 따로 칠한 우회전 도류화 섬과 경계선의 모양을 확인합니다.
- 시야를 가리는 뜻밖의 대화상자가 없는지 확인합니다.

| 화면 | 조건 |
| --- | --- |
| [1024x720](signal-three-before-after-1024x720.png) | 3지 |
| [1024x720](signal-handbook-1-before-after-1024x720.png) | 4지 편람 예제 1 |
| [1024x720](signal-five-before-after-1024x720.png) | 5지 |
| [1024x720](signal-six-before-after-1024x720.png) | 6지 |
| [1024x720](4-exclusive-85-off-before-after-1024x720.png) | 감속차로 · 도류화 끔 |
| [1024x720](4-exclusive-85-on-before-after-1024x720.png) | 감속차로 · 도류화 켬 |
| [1024x720](unsignalized-handbook-1-before-after-1024x720.png) | 비신호 편람 예제 1 |
| [1280x800](signal-three-before-after-1280x800.png) | 3지 |
| [1280x800](signal-handbook-1-before-after-1280x800.png) | 4지 편람 예제 1 |
| [1280x800](signal-five-before-after-1280x800.png) | 5지 |
| [1280x800](signal-six-before-after-1280x800.png) | 6지 |
| [1280x800](4-exclusive-85-off-before-after-1280x800.png) | 감속차로 · 도류화 끔 |
| [1280x800](4-exclusive-85-on-before-after-1280x800.png) | 감속차로 · 도류화 켬 |
| [1280x800](unsignalized-handbook-1-before-after-1280x800.png) | 비신호 편람 예제 1 |
| [1024x720](wide-mouth-after-1024x720.png) | 감속·가속차로가 있는 새 합성 사례 |
| [1280x800](wide-mouth-after-1280x800.png) | 감속·가속차로가 있는 새 합성 사례 |

[감속·가속차로 입구의 전후 비교](wide-mouth-before-after-640px.png)는 도면 자체 640px 렌더입니다. 동일 크기의 도면 12쌍에서 배경색과 다른 픽셀의 위치는 모두 동일했습니다. 도류화 섬이 있는 6쌍의 섬 채움색 픽셀 위치도 모두 동일했습니다.

[Windows 실측 CSV](shoulder-thickness.csv)는 노출된 측대 154지점입니다. 각 창 크기에서 22개 사례·77지점을 실측했습니다. 접근로와 모서리의 두께 차이는 1024×720에서 최대 0.244px, 1280×800에서 최대 0.582px였습니다. [실측 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48680018131)
