# 시설 결과 검토

Windows Server 2025, 96 DPI, 1024×720 작업 창, 통합 빌드 `47389714`. 화면은 Windows CI에서 캡처했고 분석지 첫 쪽은 KHCA가 만든 PDF를 Linux Poppler로 150dpi에 렌더링했습니다. [실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48772484587)

| 도구 | 화면 | 분석지 | 연 방법과 확인할 것 |
| --- | --- | --- | --- |
| 연결로 분류부 | [결과](connector-diverge-09-result-narrow.png) | [첫 쪽](connector-diverge-pdf-page01.png) | 분류부 예제를 실행해 보정 수요·용량·판정 열이 분리되는지 봅니다. |
| 자전거 도시가로 | [결과](bicycle-urban-6-08-result-narrow.png) | [첫 쪽](bicycle-urban-6-pdf-page01.png) | 예제 6을 열고 분석해 속도 11.4 km/h, B 칩과 표의 단위를 확인합니다. |
| 보행 계단 설계 | [결과](pedestrian-stairs-design-05-result-narrow.png) | [첫 쪽](pedestrian-stairs-design-pdf-page01.png) | 계단 설계 예제를 실행해 필요 유효폭과 최소 실제폭, 목표 서비스수준을 확인합니다. |
| 대중교통 노선 | [결과](transit-route-examples-1-6-11-result-narrow.png) | [첫 쪽](transit-route-examples-1-6-pdf-page01.png) | 노선 예제를 실행해 요약 카드와 정류장별 탭을 확인합니다. 좌석당 탑승인원은 화면과 Excel이 2.1입니다. |
