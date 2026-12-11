# 고속도로 분석지 글꼴 미리보기

초안 #132의 `e87cca01`로 내장 예제를 열어 Windows Server 2025의 GDI 미리보기를 96 DPI에서 만들었습니다. KHCA 분석지의 표와 수치에 두 글꼴을 각각 적용했습니다. [Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48768786384)

| 파일 | 화면에서 확인할 항목 |
| --- | --- |
| `operation-flat-khca-square-01.png`, `operation-flat-malgun-gothic-01.png` | 평지 운영 예제 첫 쪽. 표제와 용량·밀도 표시의 글꼴 차이입니다. |
| `lane-design-khca-square-01.png`, `lane-design-malgun-gothic-01.png` | 차로수 설계 예제 첫 쪽. 항목명과 산정식 길이에 따른 배치 차이입니다. |

두 글꼴의 쪽 수는 고속도로 6개 예제 모두 같습니다. 실제 배포용 PDF는 KHCA Square를 사용하며, 두 글꼴 비교에는 Windows GDI 미리보기만 사용했습니다.
