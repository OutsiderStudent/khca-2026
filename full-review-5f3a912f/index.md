# beta.60 통합 검토 · 5f3a912f

Windows Server 2025, 96 DPI, 1280×800과 1024×720에서 캡처했습니다. 편람 내장 예제와 합성 입력을 사용했습니다.

[공용 작업 창과 도구 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48829263431) · [시설별 캡처와 분석지 렌더링](https://github.com/OutsiderStudent/khca-2026/actions/runs/48829263591) · [모션 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48829264040)

| 도구 | 작업 창 | 분석 방식별 화면 | 도면 | 분석지 쪽 |
| --- | ---: | ---: | ---: | ---: |
| [작업 창](common/index.md) | 48 | — | — | — |
| [신호교차로](signal/index.md) | 7 | — | 19 | — |
| [비신호교차로](unsignalized/index.md) | 24 | — | 6 | — |
| [회전교차로](roundabout/index.md) | 6 | — | — | — |
| [고속도로 기본구간](highway/index.md) | 6 | 187 | — | 44 |
| [엇갈림구간](weaving/index.md) | 6 | 100 | — | 28 |
| [연결로 접속부](connector/index.md) | 6 | 143 | — | 40 |
| [연결로–일반도로 결합부](diamond/index.md) | 5 | 157 | — | 44 |
| [고속도로 종합분석](corridor/index.md) | 6 | 125 | — | 26 |
| [다차로도로](multilane/index.md) | 6 | 92 | — | 24 |
| [2차로도로](twolane/index.md) | 6 | 247 | — | 56 |
| [도시부 간선도로](arterial/index.md) | 6 | 91 | — | 30 |
| [보행자시설](pedestrian/index.md) | 6 | 107 | — | 36 |
| [자전거도로](bicycle/index.md) | 6 | 129 | — | 66 |
| [대중교통](transit/index.md) | 6 | 100 | — | 48 |

- [모션 77개 장면 · 프레임 462장 · GIF 8개](motion/index.md)
- [달력과 모션 줄이기 비교](motion/calendar-comparison.png)

분석지 442쪽은 Windows에서 내보낸 KHCA Excel·PDF를 Linux에서 150dpi로 렌더링한 것입니다. Excel 미리보기의 넓은 창 첫 쪽에서 가장 긴 구역 띠가 차지한 페이지 폭은 아래와 같습니다. 대중교통은 GitHub Linux 패키지 설치 시간 초과 뒤 같은 Windows 산출물을 Linux 작업 환경의 LibreOfficeDev 26.8로 렌더링했습니다.

| 도구 | LibreOffice Excel 미리보기 | KHCA PDF |
| --- | ---: | ---: |
| 고속도로 기본구간 | 29.8% | 88.3% |
| 엇갈림구간 | 29.8% | 89.7% |
| 연결로 접속부 | 57.2% | 89.7% |
| 연결로–일반도로 결합부 | 75.7% | 89.7% |
| 고속도로 종합분석 | 45.0% | 87.0% |
| 다차로도로 | 29.8% | 89.7% |
| 2차로도로 | 68.0% | 89.7% |
| 도시부 간선도로 | 86.2% | 88.3% |
| 보행자시설 | 64.7% | 89.7% |
| 자전거도로 | 86.5% | 89.7% |
| 대중교통 | 23.7% | 89.7% |

대중교통 KHCS 원본 Excel도 같은 LibreOffice에서 좁게 인쇄됐습니다. 대중교통 열 너비와 A4 가로·폭 맞춤 값은 KHCS와 같습니다. Microsoft Excel 인쇄는 최종 검증 단계입니다.
