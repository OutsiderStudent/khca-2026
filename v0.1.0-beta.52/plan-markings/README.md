# beta.52 도면 실측

Windows CI에서 추출한 신호·비신호 도면 및 회전교차로 차로 노면표시 실측입니다. [신호·비신호](https://github.com/OutsiderStudent/khca-2026/actions/runs/47743539740) · [회전교차로](https://github.com/OutsiderStudent/khca-2026/actions/runs/47743535577)

최종 main(655f55a)의 Windows Server 2025, 96 DPI 결과는 후보 CSV와 행별로 일치했습니다. 신호 690/690(최소 3.000px), 비신호 60/60(3.001px), 회전 40개 상태 274/274(3.047px)였고 회전교차로 접근로 안에서 렌더러를 섞은 경우는 없었습니다.
