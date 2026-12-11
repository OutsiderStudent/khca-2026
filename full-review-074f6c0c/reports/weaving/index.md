# 엇갈림구간 분석지와 결과 대조

통합 후보 `074f6c0c`의 KHCA 내장 엇갈림구간 예제를 Windows Server 2025, 96 DPI에서 실행했습니다. 시설 도구 분석지 검사에 사용한 창은 1600×900과 1024×700입니다. PDF 그림은 Windows에서 생성한 KHCA PDF를 Linux에서 150dpi로 렌더링했습니다. [Windows 실행 및 렌더](https://github.com/OutsiderStudent/khca-2026/actions/runs/48766115447)

| 파일 | 열기와 확인 항목 |
| --- | --- |
| `b1-operation-10-result-wide.png`, `b1-operation-10-result-narrow.png` | Windows CI 캡처. 넓은 창의 결과 패널과 좁은 창의 표를 비교합니다. |
| `a1-design-report-pdf-page01~03-*.png` | 예제 1에서 내보낸 3쪽입니다. 2쪽 산정식과 한계 판정의 VR 표기가 모두 0.20인지 확인합니다. |
| `b1-operation-report-pdf-page01~03-*.png` | 예제 2에서 내보낸 3쪽입니다. 산정식과 한계 판정, 결과 화면의 VR 표기가 0.30인지 확인합니다. |
