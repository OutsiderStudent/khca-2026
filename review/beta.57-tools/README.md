# KHCA 2026 beta.57 · 교차로 외 11개 도구 디자인 검토

- 앱 기준 `dd453eea9bf3c0a81be968500616decb8c287d74`. 캡처 도구 `344ae74e52d4ffd1b3288a3f0f64e0941df338aa`. [Windows·Linux CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48031284375) · [캡처 PR #121](https://github.com/OutsiderStudent/khca-2026/pull/121)
- Windows Server 2025, 100% 배율(96 DPI). 실제 데스크톱에서 넓은 창 1600×900 및 좁은 창 1024×700을 캡처했습니다. 기본 모션에서 탭 전환이 끝날 때까지 500ms 이상 기다렸습니다.
- KHCA 내장 편람 예제를 사용했습니다. 오류와 저장 확인은 예제 입력을 일시 변경했습니다. 가변 기준, 정상류 운영 및 정차시간 방식의 파생 조건은 각 색인에 적었습니다.
- 분석지의 XLSX는 Linux LibreOffice Calc로 PDF로 변환했습니다. 이 PDF와 KHCA 자체 PDF를 Poppler로 페이지별 PNG(150dpi)로 렌더링했습니다.
- 디자인 검토가 끝나면 사용자 지시를 받아 정리합니다. 최근 3개 배포 캡처 순환 정리에서 이 폴더를 제외합니다.

| 도구 | 넓은 창 | 좁은 창 | 총 PNG |
| --- | ---: | ---: | ---: |
| [고속도로 기본구간](highway/index.md) | 82 | 95 | 177 |
| [엇갈림구간](weaving/index.md) | 30 | 36 | 66 |
| [연결로 접속부](connector/index.md) | 68 | 77 | 145 |
| [다이아몬드](diamond/index.md) | 45 | 53 | 98 |
| [고속도로 종합분석](corridor/index.md) | 47 | 46 | 93 |
| [다차로도로](multilane/index.md) | 39 | 44 | 83 |
| [2차로도로](twolane/index.md) | 81 | 94 | 175 |
| [도시부 간선도로](arterial/index.md) | 53 | 51 | 104 |
| [보행자시설](pedestrian/index.md) | 66 | 75 | 141 |
| [자전거도로](bicycle/index.md) | 78 | 96 | 174 |
| [대중교통](transit/index.md) | 63 | 107 | 170 |

## 캡처 중 관찰

- corridor/narrow · `mainline-design` · `mainline-design-03-result-narrow.png` · 캡처 중 관찰 · 번호 표의 행이 보이지 않음 (7행, 표 높이 0px)
- corridor/narrow · `side-road-design` · `side-road-design-03-result-narrow.png` · 캡처 중 관찰 · 번호 표의 행이 보이지 않음 (9행, 표 높이 0px)
- corridor/narrow · `congestion` · `congestion-04-result-narrow.png` · 캡처 중 관찰 · 번호 표의 행이 보이지 않음 (7행, 표 높이 0px)
- corridor/narrow · `operation` · `operation-02-result-narrow.png` · 캡처 중 관찰 · 번호 표의 행이 보이지 않음 (7행, 표 높이 0px)

## 미실행

- corridor/narrow · `mainline-design` · 세부 결과 행 미실행 (창 안에 표의 행이 보이지 않음)
- corridor/narrow · `side-road-design` · 세부 결과 행 미실행 (창 안에 표의 행이 보이지 않음)
- corridor/narrow · `congestion` · 세부 결과 행 미실행 (창 안에 표의 행이 보이지 않음)
- corridor/narrow · `operation` · 세부 결과 행 미실행 (창 안에 표의 행이 보이지 않음)
