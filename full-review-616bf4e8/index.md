# KHCA 2026 beta.60 통합 검토

통합 커밋 `616bf4e8`의 Windows Server 2025, 96 DPI에서 내장 편람 예제와 합성 입력을 검토했습니다. 창은 1280×800과 1024×720입니다. 전환 기준과 Windows 공통 대화상자는 화면별 색인에 크기를 적었습니다.

[Windows 작업 창·모션 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48819503329) · [도구별 Windows 화면과 분석지](https://github.com/OutsiderStudent/khca-2026/actions/runs/48819503374) · [교차로 도면 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48819503241)

- [모션 68개 장면, 408프레임](motion/index.md)에서 시작·중간·끝과 모션 줄이기를 비교합니다.
- [보행·종합분석 표시 전후](comparisons/index.md)에서 숫자와 단위를 확인합니다.

| 도구 | 작업 창과 도구 화면 | 도면 | 분석지 쪽 이미지 |
| --- | ---: | ---: | ---: |
| [공통 작업 창](common/index.md) | 49 | — | — |
| [신호교차로](signal/index.md) | 7 | 19 | — |
| [비신호교차로](unsignalized/index.md) | 24 | 6 | — |
| [회전교차로](roundabout/index.md) | 6 | — | — |
| [고속도로 기본구간](highway/index.md) | 193 | — | 44 |
| [엇갈림구간](weaving/index.md) | 106 | — | 28 |
| [연결로 접속부](connector/index.md) | 149 | — | 40 |
| [연결로–일반도로 결합부](diamond/index.md) | 162 | — | 44 |
| [고속도로 종합분석](corridor/index.md) | 132 | — | 26 |
| [다차로도로](multilane/index.md) | 98 | — | 24 |
| [2차로도로](twolane/index.md) | 254 | — | 56 |
| [도시부 간선도로](arterial/index.md) | 99 | — | 30 |
| [보행자시설](pedestrian/index.md) | 114 | — | 36 |
| [자전거도로](bicycle/index.md) | 135 | — | 66 |
| [대중교통](transit/index.md) | 108 | — | 48 |

작업 창·도구 화면에서 PNG가 완전히 같으면 도구별 색인의 여러 조작이 같은 파일을 가리킵니다. 표는 실제 PNG의 수입니다. 모션과 전후 비교는 위 별도 색인에서 확인할 수 있습니다.

실제 PC의 125%·150% 배율과 Microsoft Excel 인쇄는 최종 검증 단계로 이관했습니다.
