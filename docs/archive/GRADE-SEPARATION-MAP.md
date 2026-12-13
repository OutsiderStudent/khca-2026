> KHCA에서 제외됨(2026-12-13).

# 입체화검토 계산·검사 대응

K-GSS v5.1.0 dcaa0be의 src/interchange_review와 Edition2026/GradeSeparation을 대조했다. 교차로 설계 지침 2025.06 235~238쪽 그림 1-2·1-3, 도로용량편람 2026 331~332쪽 식 8-2~4·표 8-4, 353~355쪽 표 8-12~14·식 8-18, 434쪽 식 8-54를 따른다.

|모듈과 함수|대응 위치와 범위|
|---|---|
|engine.CorrectionFactors, SignalAssumptions|Traffic.Correction.Direct 및 Assumptions 생성 시 출처·수치 검증|
|engine.DirectionInput, calculate_direction|Detail.DirectionalDemand, Approach, Screening.Calculate의 Capacity. 실제 방향별 차로와 수요로 입력|
|engine.classify_capacity_area, round_to_hundred|Pair.Grade 및 Chart. 원값으로 비교하므로 백 단위 반올림은 제외|
|screening.uses_guideline_diagram, conflict_pairs|Screening.Calculate에서 전제와 대향축을 확인하고 Build에서 두 축의 모든 쌍 생성|
|screening.CoefficientAssumptions.applied_right_equivalent, ApproachInput.__post_init__|Correction.Automatic, Flow·Approach, IgrImport.Auto 및 Read|
|screening.total, left_ratio, through_ratio, right_ratio|Turns.Q 및 Correction.Factor 분모에 직접 적용|
|screening.calculate_approach, analyze_intersection, PairResult.name|Screening.Calculate, Supply·Chart·Pair의 각 방향 Code|
|screening.approach_to_dict, app.project_data|GradeFiles.Write·Read와 IgrImport.Read. 이전 결과 캐시는 읽지 않음|
|khcm2026._fraction, grade_adjustment_factor, lane_width_adjustment_factor|Check.Number와 SignalAnalysis.SaturationGradeFactor·SaturationWidthFactor|
|khcm2026.heavy_vehicle_adjustment_factor|Flow.CarsEquivalent와 SignalVolume.Equivalent|
|khcm2026.protected_left_equivalent, permissive_left_equivalent, left_turn_equivalent|Correction.ProtectedLeft, SignalAnalysis.LeftTurnEquivalent, Detail.PermissiveEquivalent의 보호 환산값 선택 인수|
|khcm2026.right_turn_equivalent, movement_adjustment_factor, automatic_factors|Correction.Automatic 및 Factor|
|khcm2026.AutomaticFactors.roadway_and_movement, total, lane_saturation_flow, lane_capacity|Correction.Road·Factor, LaneCheck.Calculate|
|detail.number, RoadConditions.__post_init__, left_equivalent, right_equivalent|Check.Number, IgrImport.Auto, Correction.Automatic|
|detail.LaneInput.__post_init__, total, calculate_lane|Flow·Turns, Detail.Observed에서 관측 유턴·손실·연장·PHF 반영|
|detail.validate_lane_totals, road_defaults|Approach 생성자, Correction.Automatic 기본 인수|
|phase_review.check_phase_plan, MovementResult.ratio, PhaseResult.feasible|IgrImport.Plan에서 공용차로 허용 현시 일치 검사, SignalPlan.Crosses·HoldReason·Review, Movement.Ratio와 CapacityStatus|

## 검증과 제한

|기준|처리|
|---|---|
|G14·G15|축별 녹색을 유지하고 두 축의 P′를 따로 비교|
|V4|SB의 EHV 2.1을 출처 있는 외부 보정곱으로 적용. 다른 접근로는 1.8|
|X05|무수요 SB의 P 표시는 —. P 비교만 제외하고 네 쌍 판정 포함|
|R1-T|보호좌회전과 대향 직진의 시간 분리 필요|
|합성 5·6지|명시 상충쌍 없이 교차 검출, 합류 근거가 없는 경우 보류|

2013 계산·업데이트·GUI 상태는 각각 현행 편람 적용, 별도 앱 관리, 새 문서 생성 원칙에 따라 제외한다. 기하 조건이 확인되지 않은 입력에 도표 전제를 자동 부여하지 않는다. 스키마 4만 지원하며 시간 단위가 생략된 파일은 호출 측에서 확인한 단위를 제공해야 한다. 차로 상세 묶음이 비어 있지 않거나 별도 유턴 신호 행이 있으면 재입력을 요구한다. 합성 파일은 공개 가능한 별도 전달본을 받지 못해 위 버전의 app.project_data와 phase_review 필드를 기준으로 KHCA 쪽에서 직접 작성했다.

## 3단계 화면 대응

|화면|Tools/GradeSeparation 구현과 계산|
|---|---|
|도면·차로별 이동량|GradeIntersectionView · 교통량 행 → EditLane → Approach.LaneFlows|
|교통량·보정·전제|GradeWindow.ReadModel → Turns, Correction, Assumptions, Preconditions|
|상충 확인|ReviewConflicts → SignalPlan.Crosses, 합류 및 공유 끝점 표시. 최종 판정은 Screening.Calculate에서 HoldReason을 거친다.|
|도표·차로군|Analyze → Screening.Calculate, LaneCheck.Calculate 및 GradeChart|
|프로젝트|Open, SaveProject → IgrImport.Read, GradeFiles.Read·Write|

### GS-04 화면 대응 (dcaa0be)

|src/interchange_review|Desktop2026/Tools/GradeSeparation|
|---|---|
|app.py IntersectionPreview._geometry, select_count, mousePressEvent, paintEvent|GradeIntersectionView의 Geometry, Defaults, OnMouseDown, OnPaint|
|LaneStepper, LanePanel|GradeWindow 교통량 행의 −/+와 차로별 상세, ChangeArm, EditLane|
|chart.py _nice_max, render_pair_chart|GradeDrawing 좌표와 눈금, GradeChart의 화면·상세·저장 렌더|
|CapacityChart|GradeChart.OnPaint에서 최초 표시 때 이미지 생성|
|app.py AREA_STYLE|Edition2026/GradeSeparation/Screening.cs의 영역별 안내와 공통 단서|

Checks/GradeSeparationCoordinates.json은 review.json의 각 ID별로 839·1800 크기의 눈금 상한, C·B·A 경계 꼭짓점, 분석점 및 영역 문자 좌표를 순서대로 둔다. 눈금 6개는 정확히, 각 축의 좌표는 1px 이내로 비교한다.

### GS-05 · 출력과 후속 범위

분석지는 제외한다. 화면 요약은 GradeWindow.Analyze, 차트 PNG 저장·복사는 GradeChart.Export를 사용한다. WorkspaceWindow.Commands.cs의 SupportsCommand에서 도구별 명령을 제한한다.

- 4단계 · DPI·실기기 검증과 beta.65 배포
- 5단계 · 신호교차로 연동(선택)
