# 고속도로 기본구간 운영 PDF 쪽 나눔

Windows Server 2025, 96 DPI에서 KHCA 내장 예제 1·2를 열고 앱에서 PDF를 내보냈습니다. 1280×800과 1024×720에서 같은 조건으로 확인했습니다. 수정 전 후보는 `7d58e8f5`, 수정 후 후보는 `2203331c`입니다. [수정 전 Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48718320190) · [수정 후 Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48719773117)

| 예제 | 수정 전 | 수정 후 | 검토 항목 |
| --- | --- | --- | --- |
| 운영 평지 | [본문과 결과](operation-flat-before-wide-1.png), [변경표와 각주](operation-flat-before-wide-2.png) | [1280×800](operation-flat-wide.png), [1024×720](operation-flat-narrow.png) | 길어깨측·중앙분리대측 여유 두 행이 본문, 결과, 각주와 한 쪽에 나옵니다. |
| 운영 경사 | [본문과 결과](operation-grade-before-wide-1.png), [변경표와 각주](operation-grade-before-wide-2.png) | [1280×800](operation-grade-wide.png), [1024×720](operation-grade-narrow.png) | 차로폭·중앙분리대측 여유·종단경사·경사구간 길이 네 행이 한 쪽에 나옵니다. |

두 예제 모두 기존 글꼴 크기를 유지했습니다. PDF에서 추출한 텍스트로 각주와 두 예제의 밀도·서비스수준이 출력되는 것을 확인했습니다. 페이지 수는 두 창 크기에서 실제 내보낸 PDF를 각각 검사했습니다.
