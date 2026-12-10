# 교차로 외 11개 도구의 화면 원칙과 구성 제안

beta.57 main `dd453eea`를 기준으로 작성했습니다. 교차로 3종의 사용 규칙과 부품은 공용으로 재사용하고, 시설 분석의 작업 순서에 맞는 화면 구성은 아래에서 도구별로 제안합니다. 사용자 승인으로 화면 구성을 확정했습니다.

## 1. 교차로에서 가져올 세부 원칙과 부품

[beta.57 Windows 화면 모음][windows]은 Windows 96 DPI에서 직접 캡처한 자료입니다. 전용 대화상자나 분석지의 최신 단독 이미지가 없는 항목은 관련 화면을 연결하고 구현 위치에 실제 동작을 적었습니다.

| 원칙 | 기준 Windows 화면 | 구현 위치 | 11개 도구에 적용할 때 |
| --- | --- | --- | --- |
| 기본값은 숫자로 표시 | [신호 입력][signal-input] · [현시 카드 상세][signal-movement] | [SignalWindow.PhaseEntry.cs][phase-entry]의 황색 값, [DefaultHints.cs][default-hints] | 황색 칸처럼 표시값에 ‘(기본값)’을 붙이지 않습니다. 신규 문서 기본값과 열린 파일의 원값을 구분합니다. 기존 공용 기본값 글자 처리에는 도구 단위로 적용 범위를 둡니다. |
| 입력 컨트롤·단위·수치 | [비신호 도로 조건][unsignal-geometry] · [회전 입력][round-input] | [ReferenceField.cs][field], [NativeChrome.cs][native], [ResultNumber.cs][number] | 공용 숫자칸·콤보·카드 스타일을 재사용하고 단위 위치는 라벨 끝 괄호로 통일하는 안입니다. 정수 의미의 값에 군 구분을 쓰고 단위와 한 칸을 띄웁니다. 판정용 효과척도의 표시 방향과 필요 자릿수는 지표별 경계가 결정합니다. 계산·파일 값은 원값을 보존합니다. |
| 적용할 수 없는 입력 | [신호 현시 이동표][signal-movement] · [비신호 입력][unsignal-input] | [SignalWindow.MovementVolumes.cs][movement-volumes], [SignalWindow.Phases.cs][signal-phases] | 입력 가능 상태, 회색과 ‘—’, 포커스와 붙여넣기 제외를 함께 연결합니다. 모드나 시설 유형의 판정은 도구가 제공하고 공용 부품은 표시와 입력 가능 상태를 제어합니다. 파일에 남아 있는 기존 값의 보존·오류 경로는 도구별 검증 규칙을 따릅니다. |
| 오류 메시지와 돌아갈 위치 | [신호 입력 작업 화면][signal-input] · [회전 입력 경고 예][round-warning] | [SignalWindow.cs][signal]의 `DescribeInputError`와 해당 현시 이동, [AppDialogs.cs][dialogs]의 `AppMessage` | 위반한 항목과 고칠 위치를 전달하고 확인 뒤 해당 입력칸으로 이동합니다. 도구가 탭·카드·행·열을 지정하고 공용 이동 코드는 상위 탭과 접힘 구역을 연 뒤 포커스를 줍니다. 회전 링크는 과거의 경고 확인창 예입니다. |
| 저장 확인·문서 탭 | [신호 입력과 문서 탭][signal-input] · [회전 입력과 문서 탭][round-input] | [DocumentEdits.cs][edits], [AppDialogs.cs][dialogs]의 `AskToSaveChanges`, [WorkspaceWindow.cs][workspace]의 문서 전환 | 기존 저장·저장 안 함·취소 경로를 재사용합니다. 탭과 결과 카드는 같은 문서 이름을 씁니다. 파일 열기·닫기 확인과 포커스 순서를 도구별로 검사합니다. |
| 결과 사이드바·LOS 색 | [신호 결과][signal-result] · [비신호 결과][unsignal-result] · [회전 결과][round-result] | [AnalysisPresentation.cs][presentation]의 `ResultSidebar`, [KeyFigures.cs][figures], [DesktopTheme.cs][theme]의 `GradeColor` | 분석 전·완료·이전 결과 상태를 결과 발행 경로에서 전달합니다. 카드 재사용, 문서명, 클릭·키보드 동작을 유지합니다. 도구별 대표 지표는 데이터로 전달하고 LOS 색은 공용 팔레트를 씁니다. |
| 읽기 전용 결과 표 | [비신호 이동류 결과][unsignal-rows] · [회전 결과][round-result] | [AnalysisResultTable.cs][result-table], [DesktopTheme.cs][theme]의 표 도색 | 읽기 전용 결과 표는 탐색 가능한 현재 칸을 유지하고 초기 선택색이 업무 상태로 보이지 않게 합니다. 교차로의 기존 표시와 입력표의 선택 동작은 보존합니다. |
| 계산 과정 창 | [신호 결과의 계산 과정 진입][signal-result] · [회전 결과의 진입][round-result] | [CalculationDialog.cs][calculation], [SignalWindow.Explain.cs][signal-explain] | 공용 창과 단계별 상세 진입을 재사용합니다. 도구가 단계·식/표 번호·대입·결과/단위를 전달하고, 좁은 창에서는 창 폭과 본문 스크롤을 조정합니다. |
| 분석지와 인쇄 | [신호 결과·분석지 진입][signal-result] · [비신호 결과·분석지 진입][unsignal-result] | [SignalAnalysisSheet.cs][signal-sheet], [RoundaboutAnalysisSheet.cs][round-sheet], [XlsxSheetWriter.cs][xlsx], [PdfSheetWriter.cs][pdf] | KHCS 양식의 구역 순서·표 항목·단위·빈칸 원칙을 준용합니다. 공용 작성기에 첫 쪽 요약, 공통 폭과 인쇄 속성을 도구별 설정으로 전달합니다. 교차로의 기존 병합·스타일·출력은 유지합니다. |
| 시각·접근성 규칙 | [신호 이동표 상세][signal-movement] · [비신호 최소 창][unsignal-min] · [회전 최소 창][round-min] | [DesktopTheme.cs][theme], [RoundedChrome.cs][rounded], [TabHeader.cs][tab-header], [WorkspaceWindow.cs][workspace] | 18px 제목, 10px 카드, 공용 간격·강조색과 포커스 표시를 사용합니다. 스크롤·탭·접힘은 키보드로 접근 가능하게 합니다. 공용 도구 목록이 달라지면 교차로에서도 목록 끝까지 접근 가능한지 검사합니다. |

교차로 코드에서 부품을 분리하는 경우 신호 현시·도면, 비신호 입력·결과, 회전 입력·결과를 같은 Windows 조건으로 전후 비교합니다. 공유 네비게이션의 스크롤 변화는 별도로 표기합니다. 기존 교차로 탭 구성과 문서·계산 동작을 기준으로 회귀를 판단합니다.

## 2. 도구별 화면 구성 제안

### 2.1 고속도로 기본구간 · 제2장

- 흐름은 분석 방식 선택 → 구간·교통 조건 확인 → 운영 LOS 또는 확장 시기·차로 수 비교입니다. 교통량·PHF와 목표를 반복 수정하는 경우가 많습니다.
- **넓음** `입력 › 분석 조건 [기본 정보 | 도로 조건 | 교통 조건] → 모드별 조건`. 노선·시점·종점은 기본 정보 안의 접힘에 둡니다. 차로 배치도는 도로 조건 위 전체 폭에서 보여 줍니다.
- **좁음** 상단 그림 뒤에 기본·도로·교통 카드를 두 열 또는 한 열로 쌓습니다. 터널·공사·설계 필드는 각 모드에서만 입력 가능하게 합니다.
- 기존 상단 라벨 격자를 조건별 카드로 바꿉니다. 차로폭·양쪽 측방여유·장애물·경사·지형은 도로 조건 아래, 기상·야간 보정은 교통 조건 아래에 둡니다. [기존 캡처][highway]

### 2.2 엇갈림구간 · 제4장

- 흐름은 본선–연결로/연결로–연결로 선택 → 도면으로 이동 방향 확인 → 방향별 교통량 → 운영 길이 또는 설계 검토 범위 입력입니다. 시나리오마다 방향별 교통량과 설계 목표를 반복 비교합니다.
- **넓음** `입력 › [상단 도면] [차로 조건 | 이동류 교통량 | 운영·설계 조건]`. 설계에서 후보 범위와 목표를 교통량 바로 옆에 둡니다.
- **좁음** 도면을 얕게 유지하고 차로 → 교통량 → 운영·설계 순서로 쌓습니다. 결과 후보 표의 밀도, V/c, 채택 결과는 가까이 둡니다.
- 기존 카드형 화면의 흐름을 보존합니다. 차로폭·길어깨 여유·경사는 차로 조건, 승용차 구성비 직접 입력·KHCS 단일 속도는 교통량, 검토 간격은 설계 조건의 접힘에 둡니다. [기존 캡처][weaving]

### 2.3 연결로 접속부 · 제3장

- 흐름은 합류·분류와 접속 형태 선택 → 본선·연결로의 수요와 기하 확인 → 영향권 밀도 또는 필요 가속차로 길이 확인입니다.
- **넓음** `입력 › [접속부 도면] [기본 정보 | 접속 형태·기하 | 교통 조건]`. 인접부 정보는 접속 유형에 따라 해당 구역에 더합니다.
- **좁음** 기본 정보·접속 형태부터 보이고 본선과 연결로 자료는 같은 표 안에서 행으로 비교합니다. 가속차로 설계 입력은 설계 모드에만 보입니다.
- 도면과 접속 유형 선택을 위로 모아 유형에 맞는 입력을 찾기 쉽게 합니다. 차로폭·측방여유·경사·경사구간 길이·지형은 접속 형태·기하의 상세에 둡니다. [기존 캡처][connector]

### 2.4 연결로–일반도로 결합부 · 제9장

- 흐름은 두 교차로와 내부링크 길이 설정 → 기하·교통량 입력 → 차로군과 신호조건 검토 → 기종점/차로군 결과 대조입니다. 기종점 교통량, 신호, 독립 교차로 파일을 반복 수정합니다.
- **넓음** `입력 › 기본·연결 / 차로·기하구조 / 교통량 / 신호조건`. 기본·연결에 기본 조건과 독립 교차로 연결을 함께 두고, 교통량에는 교통량·보정과 기종점 교통량을 둡니다. 접근로 조사 자료는 교통량 탭의 접힌 구역에서 엽니다.
- **좁음** 같은 네 탭을 필요할 때 두 줄로 감쌉니다. 기본·연결의 도면과 카드는 세로로 배치하고, 다행 표는 식별 열과 세로 스크롤을 확보합니다.
- 세부 조건은 신호조건의 포화교통류율·진행연장·출발손실, 기본·연결의 차량 간 거리·포화차두·상하류 순행속도, 교통량의 분석기간·상하류 포화교통류율, 차로·기하구조의 경사입니다. [기존 캡처][diamond]

### 2.5 고속도로 종합분석 · 제5장

- 흐름은 노선 모드와 분석 목표 선택 → 상류에서 하류 순으로 소구간 등록 → 연결·병목 확인 → 가장 불리한 소구간을 찾아 재편집입니다.
- **넓음** `입력 › [노선도·분석 조건] [소구간 표]`. 행 추가·삭제·순서·편집 명령을 표 위에 붙입니다. 병목과 15분 수요는 혼잡 모드에 둡니다.
- **좁음** 노선도와 보조 조건을 접을 수 있게 하며, 소구간 및 결과 표는 가용 높이와 스크롤을 확보합니다.
- 연속구간 표에 공간을 먼저 배정합니다. 간선과 달리 표의 순서가 하류 연결을 정의합니다. 후속(필요 시)으로 소구간 표에 차로폭·측방여유·경사 열을 검토합니다. [기존 캡처][corridor]

### 2.6 다차로도로 · 제6장

- 흐름은 운영/계획/설계와 도로 유형 확인 → 공통 조건 입력 → 차로 수·교통량이 다른 소구간 수정 → 용량·효과척도 비교입니다.
- **넓음** `입력 › [기본 정보 | 도로 조건 | 교통·신호 조건] [소구간 표 또는 설계 조건]`. 단면 그림이 필요할 때 도로 조건 위에 얕게 둡니다.
- **좁음** 공통 카드 우선, 소구간 표 편집 명령은 표와 함께 둡니다. 유형 II의 신호 입력은 관련 조건이 있을 때만 활성화합니다.
- 널리 쓰는 공통값을 표 위에 두고 소구간별 값은 행과 함께 유지합니다. 차로폭·측방여유·경사는 도로 조건, 기본포화교통류율은 신호 구역의 세부 조건에 둡니다. [기존 캡처][multilane]

### 2.7 2차로도로 · 제7장

- 흐름은 평지·경사지와 판정/설계 목적 선택 → 일방향 교통량과 경사 입력 → 목표 LOS, 오르막차로 필요 여부 또는 확장 시기 비교입니다.
- **넓음** `입력 › [상단 단면·경사도] [도로 조건 | 교통 조건 | 모드별 설계]`. 평지와 경사지에서 도로 조건의 기본 위치를 유지합니다.
- **좁음** 도로 조건 → 교통 → 결과를 바꾸는 모드 조건 순으로 카드가 흐릅니다. 경사지·오르막차로에서는 경사와 경사 길이가 메인에 보입니다.
- 차로폭·측방여유는 도로 조건 상세, 표준트럭 곡선·경사 끝 속도는 경사지 보정 상세에 둡니다. 평지에서는 경사·길이를 관련 카드의 접힘으로 옮기고 개량시설 검토는 구역째 접습니다. [기존 캡처][twolane]

### 2.8 도시부 간선도로 · 제12장

- 흐름은 분석 방법과 시점·종점 설정 → 소구간·종점 유형 입력 → 통행 조사값이나 신호 접근지체 입력 → 평균속도와 등급 기준 확인입니다.
- **넓음** `입력 › 소구간·신호 / 통행 조사자료`. 각 탭은 표 중심입니다. 방법 선택과 구간 식별을 소구간 표 바로 위에 두고 이 작업에 큰 도면은 배정하지 않습니다.
- **좁음** 표가 높이를 채우고 통행 조사자료 탭은 해당 방식에서 활성화합니다. 선택한 소구간과 연결할 접근지체가 있는지 확인할 수 있게 합니다.
- 평소 필요한 위치·길이·종점 유형 열을 먼저 보입니다. ‘하류 횡단보도와 묶기’처럼 선택적으로 쓰는 열은 소구간 표의 ‘세부 열 보기’에 둡니다. [기존 캡처][arterial]

### 2.9 보행자시설 · 제13장

- 흐름은 보행자도로·계단·대기공간 선택 → 운영·설계 선택 → 폭·면적과 보행량 입력 → 효과척도나 필요 규모 확인입니다.
- **넓음** `입력 › 기본 조건 / 지장시설(보행자도로)`. 위에 작은 단면·평면도, 아래에 기본 정보·시설 조건·보행 조건을 둡니다.
- **좁음** 폭·면적과 보행량이 그림 아래에 먼저 보이도록 카드를 한 열로 흐르게 합니다. 지장시설은 다행 표에서 관리합니다.
- 기존 왼쪽 그림·링크를 상단 그림과 실제 입력카드로 대체합니다. 계단 손잡이 점유폭은 시설 조건, 보행속도는 보행 조건에 접어 두고 보행 방해폭은 메인에 둡니다. [기존 캡처][pedestrian]

### 2.10 자전거도로 · 제14장

- 기본구간은 단면과 방향별 교통량, 신호교차로는 횡단·신호, 도시가로는 부분 구간과 신호를 반복 수정합니다. 유형을 고르면 실제 데이터 입력부터 접근합니다.
- **넓음** 기본 조건은 공통입니다. 기본구간에는 방향별 교통량, 신호교차로에는 교차로 신호조건, 도시가로에는 도시가로 부분 구간을 두 번째 하위 탭으로 표시합니다.
- **좁음** 같은 두 탭을 유지합니다. 단면과 관련 입력을 세로로 배치하고, 도시가로에 필요한 신호 자료는 부분 구간 탭에서 편집합니다.
- 유형을 바꾸면 두 번째 탭을 교체합니다. 숨긴 하위 탭의 입력과 파일에 보존되는 값은 기존 저장 동작을 따릅니다. 좌·우 장애물 거리와 도로·설치 유형은 단면의 세부 조건에 둡니다. [기존 캡처][bicycle]

### 2.11 대중교통 · 제15장

- 흐름은 노선·차량·배차 조건 선택 → 정류장 순으로 승하차 입력 → 정차시간·정차면 설정 → 병목 정류장과 사람 용량 확인입니다.
- **넓음** `입력 › 노선·차량 조건 / 정류장별 승·하차 / 정차시간·정차면`. 노선·차량과 정차면 입력은 카드로 배치합니다. 정류장별 승·하차만 표로 묶고, 상단 그림 대신 입력 영역을 넓힙니다.
- **좁음** 정류장 표가 주요 영역을 차지하게 하고 선택 행과 대상 정류장을 유지합니다. 산정 방식에 따라 쓰지 않는 입력을 비활성화합니다.
- 링크로 그림과 입력을 오가던 구조를 세 구역으로 바꿉니다. 출입문 개폐시간·대기 실패율은 정차시간, 승하차 서비스시간은 메인에 둡니다. 정차면 효율 계수 직접 입력은 후속(필요 시)으로 검토합니다. [기존 캡처][transit]

## 3. 11개 도구 공통 규칙

- **머리글과 탭.** `도구명 · 2026 도로용량편람 제N장`을 같은 위치에 둡니다. 1단 탭은 `입력`과 `분석 결과`입니다. 입력 구역이 여럿이면 작은 알약형 하위 탭이나 카드 구역을 쓰며, 1024×700에서는 두 줄 또는 접힘으로 폭을 맞춥니다.
- **카드와 값.** 관련 조건을 카드로 모으고 라벨과 입력칸의 시작선을 맞춥니다. 단위는 라벨 끝 괄호에 표기합니다. 모드에서 쓰지 않는 입력은 입력과 포커스에서 제외합니다. PHF, 중방향계수 D, 보행 방해폭, 승하차 서비스시간은 적용 대상 도구의 메인에 두고 기존 기본값을 표시합니다.
- **세부 조건.** 각 카드 아래에 접힘 줄을 둡니다. 접혀도 현재 값 요약이 보이고, 기본값과 다른 값에는 강조색과 `변경 n`을 표시합니다. 일반 열기는 도구별 접힘 상태를 사용하되, 열린 파일에 변경값이 있으면 해당 줄을 먼저 펼칩니다. Enter·Space로 조작하고 포커스를 표시합니다. 판단이 남는 입력은 메인에 둡니다.
- **문서 및 다행 입력.** 시설명·구간명은 메인에 둡니다. 조사자·조사일자·조사시간대·관리자·노선명·시점·종점은 기본 정보의 관련 접힘에 둡니다. 소구간·정류장 등 행별 값은 해당 행에 두고, 관련 표에서 ‘세부 열 보기’를 제공합니다. 접힘 상태는 분석 파일의 저장값과 분리해서 기억합니다.
- **결과와 분석지.** 주요 교통량 → 효과척도 → 서비스수준을 같은 크기의 카드로 표시하고 단위는 작게 씁니다. 보조 지표는 위 카드와 같은 1/3 폭으로 왼쪽부터 놓습니다. 결과 표의 서비스수준은 가운데 등급 칩으로 표시합니다. 산정 항목 표는 `산정 항목 / 값 / 단위·근거`를 쓰며 글자는 왼쪽, 숫자는 오른쪽에 맞춥니다. 분석지에는 접힌 값도 포함하고 변경값은 `항목 / 값 / 기본값` 표에 모으고 항목의 `*`와 표 아래 `기본값에서 변경` 각주로 표시합니다. 해당 모드에서 적용되지 않는 행은 생략합니다.
- **좁은 창과 키보드.** 좌측 분석 도구 목록은 4개 그룹을 항상 펼쳐 14개 도구의 이름과 아이콘을 표시합니다. 창이 낮을 때는 세로 스크롤과 키보드로 목록 끝까지 이동할 수 있게 합니다. 좁은 창에서 표 스크롤, 라벨 줄바꿈, 탭 순회, 오류 수정 후 포커스를 검사합니다. 오류 위치가 접혀 있으면 공용 포커스 이동 코드가 해당 접힘을 먼저 엽니다.
- **실무 사용성 확인.** 왼쪽 목록의 `(검증 전)` 표시는 유지합니다. 화면 구성 PR에서 DECISIONS에 사용자 결정과 표시 해제 조건을 기록하고 PROJECT-STATUS는 `KHCS 1.1 대조 완료 · 실무 사용성 확인 전`으로 갱신합니다.

## 4. 확정 범위와 후속 검증

카드 중심의 기본구간·엇갈림·연결로·다차로·2차로·보행·자전거 기본구간과 표 중심의 종합분석·간선·대중교통·다이아몬드를 위 구성으로 확정했습니다. 자전거 신호/도시가로는 관련 데이터 탭의 표를 우선하는 안입니다.

②·③에서 두 창 크기로 입력 첫 화면, 접힘·펼침, 결과, 계산 과정, 분석지 첫 쪽을 비교합니다. 기본값 요약, 변경 표시, 저장 후 다시 열기, 분석지 각주와 오류 시 자동 펼침을 검사합니다. Windows Tab 순회·모션 설정을 기록하고 125%·150%와 Microsoft Excel 인쇄는 최종 검증 단계로 남깁니다.

[windows]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/README.md
[signal-input]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/01-SignalWindow-1024-input.png
[signal-result]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/03-SignalWindow-1024-result.png
[signal-movement]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/signal-movement-card-pr111/after/4-leg-1280x800.png
[unsignal-input]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/04-UnsignalizedWindow-1024-input.png
[unsignal-result]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/06-UnsignalizedWindow-1024-result.png
[unsignal-geometry]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/unsignalized-road-geometry-1024.png
[unsignal-rows]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/unsignalized-result-movements-1024.png
[unsignal-min]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/44-UnsignalizedWindow-1024-input.png
[round-input]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/07-RoundaboutWindow-1024-input.png
[round-result]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/09-RoundaboutWindow-1024-result.png
[round-min]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/v0.1.0-beta.57/windows-desktop/46-RoundaboutWindow-1024-input.png
[round-warning]: https://github.com/OutsiderStudent/khca-2026/blob/76cb0e18/beta49-roundabout-parity/windows-desktop/1280x800/example-2/21-unassigned-lane-warning.png
[highway]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/highway/index.md
[weaving]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/weaving/index.md
[connector]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/connector/index.md
[diamond]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/diamond/index.md
[corridor]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/corridor/index.md
[multilane]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/multilane/index.md
[twolane]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/twolane/index.md
[arterial]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/arterial/index.md
[pedestrian]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/pedestrian/index.md
[bicycle]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/bicycle/index.md
[transit]: https://github.com/OutsiderStudent/khca-2026/blob/97dcda51/review/beta.57-tools/transit/index.md
[signal]: ../dotnet/Desktop2026/Tools/Signal/SignalWindow.cs
[phase-entry]: ../dotnet/Desktop2026/Tools/Signal/SignalWindow.PhaseEntry.cs
[signal-phases]: ../dotnet/Desktop2026/Tools/Signal/SignalWindow.Phases.cs
[movement-volumes]: ../dotnet/Desktop2026/Tools/Signal/SignalWindow.MovementVolumes.cs
[default-hints]: ../dotnet/Desktop2026/App/DefaultHints.cs
[field]: ../dotnet/Desktop2026/Shared/ReferenceField.cs
[native]: ../dotnet/Desktop2026/Shared/NativeChrome.cs
[number]: ../dotnet/Edition2026/Common/ResultNumber.cs
[edits]: ../dotnet/Desktop2026/Shared/DocumentEdits.cs
[dialogs]: ../dotnet/Desktop2026/Shared/AppDialogs.cs
[workspace]: ../dotnet/Desktop2026/App/WorkspaceWindow.cs
[presentation]: ../dotnet/Desktop2026/Shared/AnalysisPresentation.cs
[figures]: ../dotnet/Desktop2026/Shared/KeyFigures.cs
[theme]: ../dotnet/Desktop2026/Shared/DesktopTheme.cs
[result-table]: ../dotnet/Desktop2026/Shared/AnalysisResultTable.cs
[calculation]: ../dotnet/Desktop2026/Shared/CalculationDialog.cs
[signal-explain]: ../dotnet/Desktop2026/Tools/Signal/SignalWindow.Explain.cs
[signal-sheet]: ../dotnet/Desktop2026/Tools/Signal/SignalAnalysisSheet.cs
[round-sheet]: ../dotnet/Desktop2026/Tools/Roundabout/RoundaboutAnalysisSheet.cs
[xlsx]: ../dotnet/Desktop2026/Shared/Sheets/XlsxSheetWriter.cs
[pdf]: ../dotnet/Desktop2026/Shared/Sheets/PdfSheetWriter.cs
[rounded]: ../dotnet/Desktop2026/Shared/RoundedChrome.cs
[tab-header]: ../dotnet/Desktop2026/Shared/TabHeader.cs

## 모션

| 위치 | 적용한 효과 | 시간 | 모션 줄이기 | 구현 |
| --- | --- | --- | --- | --- |
| 공용 입력 토글 | 노브 슬라이드와 트랙 색 전환 | 120ms | 즉시 전환 | `Shared/ToggleSwitch.cs` |
| 툴바 호버·누름 | 배경색 전환 | 120ms | 즉시 색 변경 | `Shared/AnalysisToolbarRenderer.cs` |
| 공용 탭 선택 | 활성 알약 슬라이드, 이즈 인 아웃 | 120ms | 즉시 이동 | `Shared/SlidingTabPill.cs` |
| 확인 안 한 도구 탭의 배지 | 고정된 항목 안에서 배지 바운스 | 4초 간격 | 강조색 | `App/WorkspaceWindow.cs` |

공용 시간은 `Shared/MotionClock.cs`의 120·200·320ms입니다. Windows 애니메이션 효과 또는 도움말 메뉴의 모션 줄이기가 전환을 제어합니다. 숫자와 계산 결과는 즉시 최종 상태를 표시합니다. 교통량 표의 셀 편집과 이동에는 효과를 넣지 않습니다.

| 영역 | 적용 대기 효과 | 모션 줄이기에서의 동작 |
| --- | --- | --- |
| 시작과 상단 메뉴 | 콘텐츠 페이드 인, 최근 파일·도구 버튼 호버 색 전환, 툴팁 지연·페이드, 메뉴 페이드와 4px 슬라이드, 분석 중 표시 | 즉시 전환. 분석 중에는 정지 아이콘과 문구 |
| 창과 하단 문서 탭 | 도구 선택 배경 슬라이드, 배지 등장·변경, 탭 추가·제거·활성화·넘침, 저장 안 됨 표시, 내용·상태 표시줄 페이드 | 즉시 전환 |
| 선택창과 메시지 | 도구 선택창, 그룹 아코디언과 화살표 회전, 확인·오류·업데이트창 페이드와 스케일 | 즉시 전환 |
| 입력 | 포커스 링, 되돌리기 회전, 기본값·특수 입력 강조, 세그먼트·접근로 칩, 세부 조건 아코디언과 변경 숫자, 콤보·날짜 목록, 차로 추가·제거 | 즉시 전환. 기본값 되돌리기는 배경 강조 |
| 오류 | 입력칸 흔들기, 인라인 문구, 첫 오류 칸 스크롤·강조 | 테두리 강조와 즉시 이동 |
| 결과 | 결과 페이드, LOS 칩 변경, 재분석 값 강조, 오래된 결과 띠, 계산 과정과 도면의 행 이동, 도면 라벨·접기, 내보내기 진행·토스트 | 즉시 전환. 값 강조는 1.5초 유지하고 행 강조는 1초 유지. 진행 표시와 문구 유지 |
| 신호·비신호·회전 | 현시 카드 추가·삭제·순서, 주기 팝, 이동 격자·도면, 접근로 추가·삭제, 노면표시 전환, PHF·최적화 강조, 운영 유형·정지 표시, 주도로 회전, 우회로·경고 띠 | 즉시 전환 |
| 고속도로 계열 | 차로 띠 확장·축소, 형식 도면 교체, 결합부 결과 탭, 종합분석 LOS 막대와 행 이동 | 즉시 전환 |
| 일반도로·기타 | 간선 기준 행 강조·세부 열, 오르막차로 추가 조건, 결과 하위 탭, 정류장·구간 행 확장·축소 | 즉시 전환 |

효과별 프레임·GIF와 연속 20회 전환 지연 검사는 미실행입니다.

### 로컬 KHCS 파일 열기 안내 집계

Windows에서 `KHCA-2026.exe --ui-snapshot <로컬출력폴더> local-import-review <KHCS파일폴더>`로 안내창을 집계합니다. 파일명이나 안내 내용, 화면은 저장하지 않고 정렬 순번·도구·열기 성공·안내 유형별 개수만 TSV에 작성합니다. KHCS 원본이 없는 CI에서는 실행하지 않습니다.
### 분석 명령 모음

새 분석, 파일 열기, 저장, 다른 이름으로 저장, 구분선, 편람 예제, 분석 실행, 도구 전용 명령, KHCS 파일로 변환하기, 분석지 내보내기, 결과 CSV, 일괄 분석 순입니다. 도구마다 제공하는 실제 명령만 보입니다. 매우 좁은 창은 일괄 분석·CSV·KHCS 변환·전용 명령·편람 예제를 먼저 넘깁니다.
