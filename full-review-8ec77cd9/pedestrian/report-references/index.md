# 보행자시설 분석지 근거

Windows Server 2025 CI의 통합 후보 `8ec77cd9`에서 프로그램 배율 96 DPI로 열었습니다. 넓은 창은 1280×800, 좁은 창은 1024×720입니다. 프로그램에 내장된 편람 예제를 선택해 분석을 실행하고 KHCA PDF로 내보냈습니다. 아래 그림은 해당 PDF를 Linux Poppler 120 DPI로 렌더링한 결과입니다. [Windows 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48744095654)

| 사례 | 확인할 부분 | 넓은 창 | 좁은 창 |
| --- | --- | --- | --- |
| 보행자도로 운영 | 유효폭 차감, 보행류율, 표 13-1 기준과 적용 근거 | [1쪽](walkway-operation-report-page01-wide.png) | [1쪽](walkway-operation-report-page01-narrow.png) |
| 보행자도로 운영 | 결과와 기본값 변경 표의 쪽 나눔 | [2쪽](walkway-operation-report-page02-wide.png) | [2쪽](walkway-operation-report-page02-narrow.png) |
| 계단 설계 | 목표 LOS D, 소요 유효폭과 설치폭 | [1쪽](stairs-design-report-page01-wide.png) | [1쪽](stairs-design-report-page01-narrow.png) |
| 대기공간 운영 | 점유공간과 결과 표시, 표 13-3 근거 | [1쪽](waiting-operation-report-page01-wide.png) | [1쪽](waiting-operation-report-page01-narrow.png) |

운영·설계 6개 모드의 두 창 크기 PDF 12건 모두 페이지에 텍스트가 있고, □ 또는 대체 문자가 없었습니다. 보행자도로 운영·설계와 계단 설계는 2쪽이며, 계단 운영과 대기공간 운영·설계는 1쪽입니다. 각 모드에서 두 창 크기의 쪽 수가 같습니다. Microsoft Excel 인쇄는 최종 검증 단계 이관입니다.
