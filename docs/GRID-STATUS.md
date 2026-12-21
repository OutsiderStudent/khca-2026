# 도구별 8-point 그리드 현황

[UI-GRID-01](decisions/common.md#ui-grid-01--8-point-그리드-2026-12-18) 기준으로 공통 화면과 각 도구의 배치 후보를 집계한다. 저장소 루트에서 `python3 scripts/audit-ui-grid.py`로 다시 센다. 이 집계는 CI 판정에 사용하지 않는다.

UI-GRID-01 예외로 분석 방식을 정하는 큰 선택 버튼(비신호 운영 유형·회전교차로 유형)은 56px를 사용한다. 그 밖의 선택 버튼은 32px다.

## UI-GRID-03 · 공통 화면 정리

정리 전은 #183 병합 직후(`9f80b34b`), 정리 후는 이번 변경이다. 같은 확장 규칙으로 양쪽을 비교했다. 이번 범위 합계는 **493 → 19**다. 숫자는 코드에 남은 후보 수이며, 실제 배치 수정과 예외 표시를 모두 반영한다. [남긴 값과 근거](decisions/common.md#ui-grid-03).

Shared·App·Tools의 C#에서 직접 대입한 치수, 여백, 위치, 크기, 행·열 고정 치수와 Px·LogicalToDeviceUnits의 정수 인자를 센다. 같은 위치는 한 번만 센다. 0·4·8의 배수, 비율, 문자열·주석과 줄 끝에 `// grid-exempt: 이유`가 있는 줄은 제외한다. 파일명으로 제외하지 않는다. 계산식·상수 참조는 직접 대입으로 세지 않는다. 이전 집계와 달리 아직 정리하지 않은 도구의 도면·분석지 후보도 포함한다.

| 영역 | 정리 전 | 정리 후 |
| --- | ---: | ---: |
| 공통(Shared) | 336 | 6 |
| 앱(App) | 91 | 12 |
| Arterial | 10 | 10 |
| Bicycle | 10 | 10 |
| Connector | 16 | 16 |
| Corridor | 35 | 35 |
| Diamond | 13 | 13 |
| Highway | 15 | 15 |
| Multilane | 24 | 24 |
| Pedestrian | 6 | 6 |
| Roundabout | 39 | 1 |
| Signal | 218 | 218 |
| Transit | 4 | 4 |
| TwoLane | 29 | 29 |
| Unsignalized | 27 | 0 |
| Weaving | 17 | 17 |
| 합계 | 890 | 416 |
