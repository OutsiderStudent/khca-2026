# 도구별 8-point 그리드 현황

[UI-GRID-01](decisions/common.md#ui-grid-01--8-point-그리드-2026-12-18) 도입 시점의 배치 후보를 도구별로 집계했다. 저장소 루트에서 `python3 scripts/audit-ui-grid.py`로 다시 센다. 이 집계는 CI 판정에 사용하지 않는다.

UI-GRID-01 예외로 분석 방식을 정하는 큰 선택 버튼(비신호 운영 유형·회전교차로 유형)은 56px를 사용한다. 그 밖의 선택 버튼은 32px다. 회전교차로 유형에 대한 적용은 세션 ②에 진행한다.

도구 폴더의 C#에서 레이아웃 속성 및 `Padding`, `Size`, `Point`, 행·열 스타일 인자에 직접 쓰인 정수와 `Px` 인자를 센다. 0, 4와 8의 배수를 제외하고, 그림·차트·노면표시·분석지 전용 파일은 이름으로 제외한다. 계산된 크기나 상수 참조는 집계하지 않는다. 화면 코드에 섞인 그림이나 예외 크기가 포함될 수 있으므로 도구를 수정할 때 문맥을 확인한다.

| 도구 폴더 | 기준 밖 배치 리터럴 |
| --- | ---: |
| Arterial | 9 |
| Bicycle | 9 |
| Connector | 14 |
| Corridor | 38 |
| Diamond | 13 |
| Highway | 16 |
| Multilane | 27 |
| Pedestrian | 2 |
| Roundabout | 24 |
| Signal | 178 |
| Transit | 0 |
| TwoLane | 27 |
| Unsignalized | 39 |
| Weaving | 17 |
| 합계 | 413 |
