# PR #86 노면표시 검토

공개 시트에는 새로 작도한 벡터와 치수·검사 결과를 담았습니다. 별표 6과 업무편람 그림을 넣은 원본 대조 PDF는 사용자 대화에서 검토합니다.

| 검토 항목 | 자료 |
| --- | --- |
| 일반 진행방향 7종과 541 참고 도안 | [일반 PNG](01-general-markings.png) |
| 회전교차로 진행방향 5종 | [회전교차로 PNG](02-roundabout-markings.png) |
| 522 양보표시, 526의2 양보선, 530 정지선 | [양보와 선 PNG](03-yield-and-stop.png) |
| 15종씩 차로 폭 20·40·80px 크기 비교 | [일반 PNG](04-general-20-40-80px.png) · [회전교차로 PNG](05-roundabout-20-40-80px.png) |
| 20px 차로의 길이 제한과 축소 규칙 | [일반 예 PNG](06-small-general-20px.png) · [회전교차로 예 PNG](06-small-roundabout-20px.png) |
| 회전교차로 직진 화살촉 폭 A/B | [선택한 A안 PNG](07-roundabout-arrowhead-A.png) · [이전 A/B 비교](07-roundabout-arrowhead-options.png) |
| 기준 시안 크기별 통과 건수와 최소 빈틈 | [검사 요약 CSV](geometry-check-summary.csv) · [개별 90건 CSV](geometry-check.csv) · [그림 3-57 편차 CSV](roundabout-outline-deviation.csv) |

## 병합 전 Windows 캡처 · 1280×800, 96 DPI

#85를 결합한 Windows 실측에서 진입 차로 28개 모두 노면표시가 나왔습니다. 차로별 수치와 최소 화살촉 3.047px는 승인본의 실측값과 일치합니다. [6지 도면](windows-roundabout-merge-review-1280x800/six-leg.png) · [선택창의 새 안내](windows-roundabout-merge-review-1280x800/picker-roundabout.png) · [Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47652679149)

## 제품에 적용한 표시 규칙

1. 정지선·양보선과 차로 끝 또는 회전부 경계 사이에서, 선 앞 여유를 뺀 길이를 높이 상한으로 씁니다. 폭은 차로의 80%로 제한합니다.
2. 경로를 비례 축소하고 가는 화살대는 앤티앨리어싱으로 표시합니다.
3. 어느 화살촉의 짧은 변이라도 3px 미만이면 그 차로의 화살표 전체를 도면에서 생략합니다. 차로에 마우스를 올리면 원래 방향 전체가 툴팁에 표시됩니다. 차로 구성 카드와 선택창에는 전체 조합을 그립니다.

20px 예시의 길이는 일반 32px, 회전교차로 22px입니다. 둘 다 도면에서는 화살표를 생략합니다. 검사 CSV의 90건은 해당 차로 폭에서 조합 윤곽의 겹침·빈틈을 검사한 기록입니다.

## 그림 3-57 윤곽 편차

| 표시 | 최대 양방향 절대 편차 | 95백분위 | 면적 중첩(IoU) |
| --- | ---: | ---: | ---: |
| 좌·직 | 10.66 | 7.24 | 84.66% |
| 직·우 | 15.13 | 8.28 | 85.84% |
| 좌 | 19.45 | 16.53 | 77.18% |
| 우 | 22.31 | 16.49 | 82.11% |
| 좌·직·우 | 12.98 | 7.46 | 86.67% |

원본 그림과 새 윤곽을 공통 진입 축과 상단에 맞춘 후 높이 500으로 환산했습니다. 최대치는 양방향 최근접 윤곽의 거리입니다. 단독 좌·우의 곡선 이음부를 접선이 이어지게 보정하고 화살대 폭을 조합과 같은 28로 통일했습니다. 높이 500 환산 최대 편차는 폭 38의 승인 시안 대비 좌 9.69 → 19.45, 우 15.15 → 22.31입니다. 원본 곡선 일부가 더 두꺼워 곡선 위치를 다시 맞춘 뒤에도 약 15를 넘었습니다. 앱 내장 벡터의 편차는 좌 19.46, 우 22.31입니다. 직진 화살촉은 승인된 A안 104/500입니다. 원본 그림을 담은 겹침 이미지는 대화에서 전달합니다.

## Windows 기본 도면 실측 · 1280×800, 96 DPI

beta.48 main `37cdc54`을 기준으로, 도면이 실제 Windows 데스크톱에 표시될 때 그리기 단계에서 차로 폭과 배치 길이를 기록했습니다. 신호 새 분석은 진입 차로가 0개여서, 4지에 좌·직·직우 각 1개를 넣은 표준 구성도 같이 측정했습니다. 각 도구에서 진입 방향 4곳의 치수가 동일했습니다.

| 도구 | 접근로별 진입 차로 수 | 차로 폭(px) | 선에서 차로 끝(px) | 기존 표시 상자 높이(px) | 제안 높이 상한(px) | 시안으로 모의 적용한 표시 |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| 신호 새 분석 | 0 | 해당 없음 | 해당 없음 | 해당 없음 | 해당 없음 | 빈 도면 |
| 신호 4지·3차로 구성 | 3 | 20.7 | 66.1 | 38.3 | 57.8 | 좌 → 좌, 직 → 직, 직·우 → 직·우 |
| 비신호 새 분석 | 1 | 16.9 | 61.8 | 33.0 | 55.1 | 좌·직·우 → 좌·직·우 |
| 회전 새 분석 | 1 | 23.8 | 120.1 | 46.3 | 89.2 | 좌·직·우·유턴 → 좌·직·우·유턴 |

제안 상한은 선에서 차로 끝까지의 길이에서 현행 그림의 선 앞 여유를 뺀 값입니다. 마지막 열은 이전 시안(02a1540)으로 오프라인 계산했습니다. 가장 작은 화살촉은 신호 4.79~5.22px, 비신호 3.72px, 회전 3.60px였습니다. 이 측정은 beta.48의 화면 기준입니다. #85 배치와 결합한 재측정은 아래에 기록했습니다.

[접근로·표시별 실측 및 모의 결과 CSV](lane-measurements-1280x800.csv) · [Windows 실측 로그와 원본 캡처 아티팩트](https://github.com/OutsiderStudent/khca-2026/actions/runs/47631955744)

## #85 결합 후 회전교차로 재검증 · Windows Server 2025, 1280×800, 96 DPI

공용 차로의 화살표에서 유턴 갈고리를 생략하고, 4지 1차로형과 진입·진출 각 2차로 이하 배치에는 차로 폭을 더 배분한 뒤 다시 측정했습니다. [차로별 CSV](combined-lane-measurements-1280x800.csv) · [Windows 검사 로그](https://github.com/OutsiderStudent/khca-2026/actions/runs/47650986322)

| 도면 | 표시 차로 / 전체 진입 차로 | 최소 화살촉 범위(px) | 데스크톱 직접 캡처 |
| --- | ---: | ---: | --- |
| 새 분석 | 4/4 | 3.225 | [새 분석 PNG](windows-roundabout-follow-up-1280x800/new.png) |
| 예제 1 | 4/4 | 3.225~5.045 | [예제 1 PNG](windows-roundabout-follow-up-1280x800/example-1.png) |
| 예제 2 | 8/8 | 3.047~6.823 | [예제 2 PNG](windows-roundabout-follow-up-1280x800/example-2.png) |
| 6지 합성 사례 | 12/12 | 3.047~6.823 | [6지 합성 사례 PNG](windows-roundabout-follow-up-1280x800/six-leg.png) |

네 도면의 모든 진입 차로가 3px 기준을 충족했습니다.

[새 분석 전체 방향 툴팁](windows-roundabout-follow-up-1280x800/new-tooltip.png) · [직접 지정 선택창](windows-roundabout-follow-up-1280x800/picker-roundabout.png) · [좌·유턴 카드만 강조](windows-roundabout-follow-up-1280x800/picker-selected-roundabout.png) · [유턴 단독 선택](windows-roundabout-follow-up-1280x800/picker-uturn-roundabout.png)

## 이전 #85 결합 실측 (e7041ab) · Windows Server 2025, 1280×800, 96 DPI

| 기본 도면 | 차로 폭(px) | 선에서 차로 끝(px) | 선 앞 여유를 뺀 길이(px) | 실제 표시 상자 높이(px) | 최소 화살촉(px) | 생략 |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| 신호 4지·3차로 구성 | 20.724 | 66.084 | 51.281 | 43.520 | 4.787~5.222 | 0 |
| 비신호 새 분석 | 16.909 | 61.836 | 49.758 | 35.509 | 3.720 | 0 |
| 회전 새 분석 | 20.700 | 109.875 | 95.089 | 43.470 | 2.637 | 접근로마다 1차로 |

회전교차로 도면에서 화살표가 생략된 차로에 마우스를 올렸을 때 전체 방향인 “좌·직·우·유턴”이 표시됐습니다. 검증용 분기에서 두 PR을 결합했습니다. [접근로별 실측 CSV](combined-lane-measurements-e7041ab-1280x800.csv) · [Windows 측정 및 툴팁 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/47648748843)

## 이전 Windows 데스크톱 캡처 (e7041ab)

| 대상 | 캡처 |
| --- | --- |
| #85와 결합한 기본 도면 | [신호](windows-desktop-1280x800/SignalWindow.png) · [비신호](windows-desktop-1280x800/UnsignalizedWindow.png) · [회전](windows-desktop-1280x800/RoundaboutWindow.png) · [생략된 회전 차로의 전체 방향 툴팁](windows-desktop-1280x800/RoundaboutWindow-omitted-tooltip.png) |
| 노면표시 선택 컨트롤 | [일반](windows-desktop-1280x800/picker-general.png) · [회전](windows-desktop-1280x800/picker-roundabout.png) |
| 회전교차로 예제 1 | [도면](windows-desktop-1280x800/example-1/01-intersection.png) · [차로 구성](windows-desktop-1280x800/example-1/04-lanes.png) · [양보형 우회로](windows-desktop-1280x800/example-1/06-bypass-yield.png) |
| 회전교차로 예제 2 | [도면](windows-desktop-1280x800/example-2/01-intersection.png) · [차로 구성](windows-desktop-1280x800/example-2/04-lanes.png) · [양보형 우회로](windows-desktop-1280x800/example-2/06-bypass-yield.png) · [진입 양보선과 합류부 3배 확대](windows-desktop-1280x800/example-2/06-bypass-yield-detail.png) |
| 회전교차로 6지 | [도면](windows-desktop-1280x800/six-leg/01-intersection.png) · [차로 구성](windows-desktop-1280x800/six-leg/04-lanes.png) · [양보형 우회로](windows-desktop-1280x800/six-leg/06-bypass-yield.png) |

예제 1·2와 6지 캡처는 PR #86에서 직접 찍었습니다. [직접 캡처 아티팩트](https://github.com/OutsiderStudent/khca-2026/actions/runs/47648473550) · [최종 화면 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/47648869172)

## 전후 비교

- 신호 도면의 동일한 45개 사례에서 91,817px이 바뀌었습니다. 양쪽 도면의 노면표시 영역 밖에서 달라진 픽셀은 0개였습니다. 두 렌더러에서 노면표시를 모두 숨긴 비교도 차이가 0px이었습니다. [차이 CSV](signal-drawings-pixel-diff.csv) · [전후 비교 1](windows-drawing-diff-1.png) · [전후 비교 2](windows-drawing-diff-2.png) · [전후 비교 3](windows-drawing-diff-3.png)
- 신호·비신호·회전 편람 예제 각 1건의 Excel 셀·병합·스타일 XML이 일치했고, PDF는 각각 8·2·5쪽에서 픽셀 차이가 0개였습니다. 신호 분석 시각을 동일하게 맞춰 비교했습니다. 세 양식에 삽입된 도면이 없어 PDF 도면 캡처는 해당하지 않습니다. [분석지 대조 CSV](analysis-sheet-comparison.csv)
- 실제 사용자 Windows 125%·150% 화면과 Microsoft Excel 인쇄는 프로그램 전체 최종 검증 단계로 이관합니다.
