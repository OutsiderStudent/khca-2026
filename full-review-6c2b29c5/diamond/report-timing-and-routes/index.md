# 연결로–일반도로 결합부 분석지 · 추가녹색손실과 기종점

Windows Server 2025·96 DPI에서 KHCA 내장 제9장 예제를 열고 분석한 뒤 PDF로 내보냈습니다. 1280×800과 1024×720 창에서 각각 생성했습니다. 이미지는 내보낸 PDF를 Linux Poppler에서 96 DPI로 렌더링한 것입니다. [Windows 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48739965448)

| 확인 항목 | 예제·쪽 | 넓은 창에서 내보낸 PDF | 좁은 창에서 내보낸 PDF |
| --- | --- | --- | --- |
| 상류 대기행렬 추가녹색손실 2.60초와 식 9-1 | 예제 1 · 3쪽 | [보기](queue-loss-wide.png) | [보기](queue-loss-narrow.png) |
| 기종점의 교차로 번호와 진출·유출 방향 | 예제 1 · 5쪽 | [보기](route-labels-wide.png) | [보기](route-labels-narrow.png) |
| 실질전용 판정의 VRF·VSTR과 직·우 공용 표시 | 예제 2 · 2쪽 | [보기](lane-thresholds-wide.png) | [보기](lane-thresholds-narrow.png) |
| 하류 미사용 녹색 23.96초와 식 9-6 | 예제 2 · 4쪽 | [보기](unused-green-wide.png) | [보기](unused-green-narrow.png) |

네 PDF 모두 A4 가로 6쪽이며 글자 크기는 8pt 이상입니다. 민감한 비교 원본과 양쪽의 겹침 이미지는 포함하지 않습니다.
