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

- 새 분석은 구간별 분석표로 시작합니다. 한 행으로 복원할 수 없는 기존 자료에서만 다음 입력 화면을 씁니다.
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

- 새 분석은 구간별 분석표로 시작합니다. 여러 소구간 등 한 행으로 복원할 수 없는 기존 자료에서만 다음 입력 화면을 씁니다.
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

- **머리글과 탭.** `도구명 · 2026 도로용량편람 제N장`을 같은 위치에 둡니다. 1단 탭은 `입력`과 `분석 결과`입니다. 입력 구역이 여럿이면 작은 알약형 하위 탭이나 카드 구역을 쓰며, 1024×700에서는 두 줄 또는 접힘으로 폭을 맞춥니다. 하위 구역이 하나면 탭 머리글을 숨기고 내용을 바로 표시합니다.
- **카드와 값.** 관련 조건을 카드로 모으고 라벨과 입력칸의 시작선을 맞춥니다. 단위는 라벨 끝 괄호에 표기합니다. 모드에서 쓰지 않는 입력은 입력과 포커스에서 제외합니다. PHF, 중방향계수 D, 보행 방해폭, 승하차 서비스시간은 적용 대상 도구의 메인에 두고 기존 기본값을 표시합니다.
- **세부 조건.** 각 카드 아래에 접힘 줄을 둡니다. 접혀도 현재 값 요약이 보이고, 기본값과 다른 값에는 강조색과 `변경 n`을 표시합니다. 일반 열기는 도구별 접힘 상태를 사용하되, 열린 파일에 변경값이 있으면 해당 줄을 먼저 펼칩니다. Enter·Space로 조작하고 포커스를 표시합니다. 판단이 남는 입력은 메인에 둡니다.
- **문서 및 다행 입력.** 시설명·구간명은 메인에 둡니다. 조사자·조사일자·조사시간대·관리자·노선명·시점·종점은 기본 정보의 관련 접힘에 둡니다. 소구간·정류장 등 행별 값은 해당 행에 두고, 관련 표에서 ‘세부 열 보기’를 제공합니다. 접힘 상태는 분석 파일의 저장값과 분리해서 기억합니다.
- **결과와 분석지.** 주요 교통량 → 효과척도 → 서비스수준을 같은 크기의 카드로 표시하고 단위는 작게 씁니다. 보조 지표는 위 카드와 같은 1/3 폭으로 왼쪽부터 놓습니다. 결과 표의 서비스수준은 가운데 등급 칩으로 표시합니다. 산정 항목 표는 `산정 항목 / 값 / 단위·근거`를 쓰며 글자는 왼쪽, 숫자는 오른쪽에 맞춥니다. 분석지에는 접힌 값도 포함하고 변경값은 `항목 / 값 / 기본값` 표에 모으고 항목의 `*`와 표 아래 `기본값에서 변경` 각주로 표시합니다. 해당 모드에서 적용되지 않는 행은 생략합니다.
- **좁은 창과 키보드.** 좌측 목록에는 4개 그룹과 14개 도구가 모두 포함됩니다. 이름 목록이 들어가지 않거나 창 폭이 950px 이하이면 아이콘 모드로 전환합니다. 1024×720 아이콘 모드에서는 14개가 한 번에 보이고, 더 낮은 창에서는 세로 스크롤과 키보드로 끝까지 이동할 수 있습니다. 좁은 창에서 표 스크롤, 라벨 줄바꿈, 탭 순회, 오류 수정 후 포커스를 검사합니다. 오류 위치가 접혀 있으면 공용 포커스 이동 코드가 해당 접힘을 먼저 엽니다.
- **보정교통량.** 관측 교통량과 보정한 교통량을 구분합니다. 비신호 무통제 결과와 분석지에는 ‘주도로 보정교통량’과 ‘교차로 전체 보정교통량’을 사용하고 단위는 `pcph`로 표시합니다.
- **실무 사용성 확인.** 14개 도구가 모두 검증을 마쳤습니다. 연결로–일반도로 결합부는 교차로 그룹에서 회전교차로 다음에 둡니다.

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
| 단추 (`RoundedButton`, 대화상자, 툴바) | 마우스가 들어온 자리에서 색이 번진다. 누르면 5% 작아졌다가 튕겨 돌아온다 | 번짐 340ms, 누름 90ms, 되돌림 280ms | 즉시 | `Shared/PressMotion.cs`, `Shared/AnalysisToolbarRenderer.cs` |
| 분석 실행 | 금방 끝나면 아이콘이 잠깐 완료 표시로 바뀐다. 300ms를 넘으면 동그랗게 모여 진행을 보이고, 완료 표시 뒤에 펼쳐진다 | 모임 220ms, 완료 520ms, 펼침 260ms | 정지 아이콘 + '분석 중' | `Shared/RunMark.cs` |
| 차로 띠 | 늘린 차로가 도로 끝에서 밀려 나오고 줄인 차로는 들어간다. 입력칸은 바로 바뀐다 | 200ms | 즉시 | `Shared/Lanes/LaneRoadStrip.cs` |
| 공용 입력 토글 | 노브의 앞쪽 끝이 먼저 가고 뒤쪽 끝이 따라붙는다. 트랙 색 전환 | 앞 150ms, 뒤 300ms | 즉시 전환 | `Shared/ToggleSwitch.cs` |
| 입력·결과 탭 선택 | 알약의 앞쪽 끝이 먼저 가고 뒤쪽 끝이 따라붙는다. 탭 내용은 바로 바뀐다. 도구 목록과 아래 분석 탭은 움직이지 않는다 | 앞 150ms, 뒤 300ms | 즉시 이동 | `Shared/SlidingTabPill.cs` |
| 확인 안 한 도구 탭의 배지 | 고정된 항목 안에서 배지 바운스 | 4초 간격 | 강조색 | `App/WorkspaceWindow.NavigationBadges.cs` |
| 입력칸 포커스 | 테두리와 포커스 링 색 전환 | 120ms | 즉시 변경 | `Shared/ReferenceField.cs` |
| 공용 모달 테마 창 열기 | 페이드 인과 가운데 기준 0.96→1 확대 | 200ms | 즉시 표시 | `Shared/AppDialogs.cs`, `Shared/AppDialogs.Entrance.cs` |
| 공용 모달 확인·오류·업데이트 창 닫기 | 페이드 아웃 | 120ms | 즉시 닫기 | `Shared/AppDialogs.cs`의 `ThemedDialog`. 처음 선택한 응답을 유지합니다. |
| 다시 분석한 공용 결과 표 | 같은 행·열에서 값이 바뀐 칸의 강조색 페이드 | 1.5초 | 1.5초 강조 후 즉시 해제 | `Shared/PresentationGrid.cs` |
| 세부 조건의 펼침 화살표 | 90° 회전 | 200ms | 즉시 이동 | `Shared/DisclosureHeader.cs` |
| 공용 결과 표의 LOS 칩 | 등급 변경 시 색 전환과 크기 변화 | 200ms | 새 등급 색으로 즉시 변경 | `Shared/PresentationGrid.cs` |
| 회전교차로 결과 갱신 안내 | 입력 변경 시 안내 띠 슬라이드 다운, 재분석 시 슬라이드 업 | 200ms | 안내 띠 즉시 표시·숨김 | `Tools/Roundabout/RoundaboutWindow.ResultPlan.cs` |
| 하단 분석 탭 | 열기 시 폭 확장, 닫기 시 폭 축소·페이드, 옆 탭 이동 | 120ms | 즉시 열고 닫음 | `Shared/DocumentTabStrip.cs` |
| 입력 오류 테두리 | 좌우 4px 1회 진동, 빨간 테두리 유지 | 200ms | 빨간 테두리 즉시 표시 | `Shared/FacilityInputError.cs`, `Shared/NativeChrome.cs`, `Shared/ReferenceField.cs` |
| 인라인 오류 문구 | 고정된 문구 영역 안에서 4px 내려오며 페이드 인 | 120ms | 즉시 표시 | `Shared/FacilityInputError.cs`의 `InlineHint` |
| 오류 안내 뒤 첫 입력칸 | 포커스 즉시 이동, 해당 칸까지 부드럽게 스크롤 | 200ms | 즉시 표시 및 이동 | `Shared/FacilityInputError.cs`의 `ErrorScroll` |
| 교차로 입력의 기존 기본값 힌트 | 표시·숨김 시 글자색 전환 | 120ms | 즉시 표시·숨김 | `App/DefaultHints.cs` |
| 입력 콤보·달력 팝업 | Windows 팝업의 페이드 인과 4px 슬라이드 다운 | 120ms | 즉시 표시 | `Shared/NativeChrome.PopupMotion.cs` |

좌측 하단은 편람·프로그램 이름과 버전·제작자 표기로 고정합니다. 다른 곳에서 확인할 수 없는 안내는 오른쪽 아래에 4초간, 긴 문구는 8초간 표시합니다. 편람 예제의 답과 확인 기준은 분석표 위에서 값을 고쳐도 유지합니다.

공용 시간은 `Shared/MotionClock.cs`의 120·200·320ms입니다. Windows 애니메이션 효과 또는 보기 메뉴의 모션 줄이기가 전환을 제어합니다. 숫자와 계산 결과는 즉시 최종 상태를 표시합니다. 교통량 표의 셀 편집과 이동에는 효과를 넣지 않습니다.

아래 표에서 별도 구현 위치를 적지 않은 모션은 적용 예정입니다. 현재 구현은 입력 토글의 `Shared/ToggleSwitch.cs`, 탭 헤더의 `Shared/TabHeader.cs`, 툴바 색의 `Shared/AnalysisToolbarRenderer.cs`를 확인합니다. 미확인 배지 바운스와 모션 줄이기의 강조색은 통합 브랜치의 `App/WorkspaceWindow.NavigationBadges.cs`에 있습니다.

### 1. 공통 창
| 위치·동작 | 효과 | 시간 | 모션 줄이기 대체 |
|---|---|---|---|
| 시작 화면 처음 표시 (`Shared/ContentAppearance.cs`) | 콘텐츠 페이드 인 | 보통 | 즉시 |
| 최근 파일 행 호버 (`Shared/RecentFileButton.cs`) | 배경 색 전환 | 짧게 | 즉시 색 변경 |
| 툴팁 (`Shared/MotionToolTip.cs`) | 400ms 지연 후 페이드 인. 화면 전환·클릭·창 이동 시 즉시 숨김 | 짧게 | 즉시 |
| 사이드바 도구 항목 호버 | 배경 색 전환. `App/WorkspaceWindow.cs`에서 바뀐 행만 다시 그립니다. | 짧게 | 즉시 |
| 사이드바 선택 표시 | 활성 배경이 새 항목으로 슬라이드. `App/WorkspaceWindow.cs`, `Shared/SlidingTabPill.cs` | 보통 | 즉시 이동 |
| 사이드바 도구 목록 | 이름 목록을 표시할 높이가 부족하거나 폭이 950px 이하일 때 아이콘 14개 표시 | 보통 | 즉시 전환 |
| 배지 등장·사라짐 (`App/WorkspaceWindow.NavigationBadges.cs`) | 배율 0.6→1 / 1→0. 도구 행 위치와 클릭 영역을 유지 | 짧게 | 즉시 |
| 배지 숫자 변경 (`App/WorkspaceWindow.NavigationBadges.cs`) | 새 숫자를 바로 표시하고 배율 1→1.15→1 | 짧게 | 즉시 |
| 미확인 탭 배지 | 약 4초 간격 바운스. 확인하면 멈춤 | 보통 | 바운스 없이 강조색 |
| 메뉴 막대·툴바 드롭다운 | 드롭다운 메뉴 페이드 + 4px 슬라이드 다운 · `Shared/MenuRenderer.cs` | 짧게 | 즉시 |
| 분석 실행 버튼 | 14개 도구에서 300ms를 넘으면 버튼 안 인디케이터 표시, 끝나면 페이드 아웃. 기존 F5 지원 도구의 단축키도 같은 명령을 실행하며 분석지 생성은 동기 호출을 유지 (`Shared/AnalysisRunButton.cs`) | 짧게 | 정지 아이콘 + '분석 중' |
| 하단 분석 탭: 새 탭 | 폭 확장 + 페이드 인 | 짧게 | 즉시 |
| 하단 분석 탭: 닫기 | 폭 축소 + 페이드 아웃. 옆 탭이 슬라이드해 자리를 채움 | 짧게 | 즉시 |
| 하단 분석 탭: 활성 표시 | 활성 배경 슬라이드 | 짧게 | 즉시 |
| 하단 분석 탭: 넘침 스크롤 (`Shared/DocumentTabStrip.cs`) | 부드러운 스크롤 | 보통 | 즉시 |
| 저장 안 됨 '*' 표시 (`Shared/DocumentTabStrip.cs`) | 탭 이름은 바로 표시하고 별표만 페이드 인 | 짧게 | 즉시 |
| 분석 탭 전환(내용) (`App/WorkspaceWindow.cs`, `Shared/ContentAppearance.cs`) | 표시 문구 페이드 | 짧게 | 즉시 |
| 하위 탭 전환 (`Shared/DesktopTheme.cs`, `Shared/ContentAppearance.cs`) | 활성 알약 슬라이드 + 표시 문구 페이드 | 짧게 | 즉시 |
| 분석 도구 선택창 | 열기: 페이드 + 스케일(0.96→1) / 그룹: 아코디언 + 화살표 회전 · `App/AnalysisToolDialog.cs` | 보통 | 즉시 |
| 확인창·오류창·업데이트 안내창 | 열기: 페이드 + 스케일(0.96→1) / 닫기: 페이드 | 보통 / 짧게 | 즉시 |

### 2. 입력 공통
| 위치·동작 | 효과 | 시간 | 모션 줄이기 대체 |
|---|---|---|---|
| 입력칸 포커스 | 테두리 색 전환 + 포커스 링 페이드 | 짧게 | 즉시 |
| 기본값 되돌리기 ↺ (`Shared/FacilityInputLayout.cs`, `Shared/DesktopTheme.cs`) | 아이콘 1회 회전 + 되돌린 값 배경 하이라이트 후 페이드 아웃 | 보통 | 배경 하이라이트만 |
| '(기본값)' 힌트 | 값을 바꾸면 페이드 아웃, 되돌리면 페이드 인 | 짧게 | 즉시 |
| 토글 스위치 | 노브 슬라이드 + 트랙 색 전환 | 짧게 | 즉시 |
| 특수 입력 행 (`Shared/SpecialInputCard.cs`) | 배경 색 전환 | 짧게 | 즉시 |
| 세그먼트 선택 (`Shared/JunctionInputLayout.cs`) | 버튼 위치를 유지하면서 선택 배경 슬라이드 | 보통 | 즉시 |
| 접근로 칩 | 선택 알약 슬라이드 + 내용 페이드 | 짧게 | 즉시 |
| 세부 조건 펼침·접힘 (`Shared/FacilityDetails.cs`) | 아코디언 + ▸ 90° 회전 | 보통 | 즉시 |
| '변경 n' 숫자 (`Shared/FacilityDetails.cs`) | 숫자만 한 번 확대 후 복원 | 짧게 | 즉시 |
| 콤보 드롭다운·날짜 선택 | 페이드 + 4px 슬라이드 다운 | 짧게 | 즉시 |
| 차로 수 −/+ | 차로 그림 폭 확장(추가)·축소(제거) | 짧게 | 즉시 |
| 입력 오류(칸) | 흔들기(좌우 4px, 1회) + 빨간 테두리 | 보통 | 테두리 색만 |
| 입력 오류(인라인 문구) | 슬라이드 다운 + 페이드 | 짧게 | 즉시 |
| 오류 안내 '확인' 후 첫 오류 칸 이동 | 부드러운 스크롤 + 하이라이트 펄스 1회 | 보통 | 즉시 이동 + 테두리 강조 |
| 교통량 표 셀 편집·이동 | 효과 없음 | — | — |

### 3. 결과 공통
| 위치·동작 | 효과 | 시간 | 모션 줄이기 대체 |
|---|---|---|---|
| 분석 실행 후 결과 표시 | 결과 요약 카드의 바탕·테두리 페이드 인 (`Shared/KeyFigures.cs`). 값·단위·등급은 바로 표시 | 보통 | 즉시 |
| 요약 카드 숫자 | 효과 없이 최종값을 바로 표시(사용자 결정: 카운트 업 없음) | — | — |
| LOS 칩 | 등급이 바뀔 때만 색 전환 + 스케일 팝 | 보통 | 색만 즉시 변경 |
| 재분석 후 값이 바뀐 결과 칸 | 배경 하이라이트 후 1.5초에 걸쳐 페이드 아웃 | 길게 + 유지 | 1.5초 유지 후 즉시 해제 |
| 결과가 오래됨 | 노란 띠 슬라이드 다운 + 결과 영역 흐림·채도 낮춤 | 보통 | 띠 즉시, 흐림 유지 |
| 다시 분석(F5) | 띠 슬라이드 업 + 흐림 해제 | 보통 | 즉시 |
| 계산 과정 창 (`Shared/CalculationDialog.cs`) | 선택한 단계가 표 아래에 있으면 부드럽게 이동하고 행을 한 번 강조합니다. 직접 스크롤하거나 키를 누르면 이동을 멈춥니다. | 보통 | 즉시 |
| 도면 접근로 라벨 클릭 (`Tools/Roundabout/RoundaboutWindow.ResultPlan.cs`, `Shared/PresentationGrid.cs`) | 해당 행으로 부드러운 스크롤 + 하이라이트 펄스 1회 | 보통 | 즉시 이동 + 하이라이트 1초 |
| 도면 표시 항목 변경 (`Tools/Roundabout/RoundaboutPlan.cs`) | 이전 라벨과 새 라벨 크로스페이드 | 짧게 | 즉시 |
| 도면 접기·펼치기 (`Tools/Roundabout/RoundaboutWindow.ResultPlan.cs`) | 도면 높이 아코디언 | 보통 | 즉시 |
| 분석지 내보내기·일괄 분석 (`Shared/ToolbarActivity.cs`) | 300ms 뒤 명령 아이콘 자리에 진행 표시, 완료 후 120ms 동안 페이드 아웃. 일괄 분석은 도구 모음 단추의 도움말에 파일 순서를 표시. 분석지 저장 완료 알림에 '열기'·'폴더 열기' 제공 | 진행 중 | 점을 고정해 표시하고 명령 이름 유지. 완료 즉시 닫힘 |
| 큰 파일 열기 | 300ms 뒤 상태줄에 처리한 파일 수를 진행 막대로 표시합니다. `App/WorkspaceWindow.ProjectOpen.cs` | 작업 시간 | 동일한 진행 막대 |
| 토스트 | 오른쪽 아래에서 슬라이드 인 → 4초 후 페이드 아웃(취소 버튼이 있으면 8초). 마우스를 올리면 유지 | 보통 | 즉시 |

### 4. 도구별
**신호교차로**
- 현시 카드
  - 추가: 폭 확장 + 페이드 인 (보통)
  - 삭제: 폭 축소 + 페이드 아웃, 나머지 카드가 자리 슬라이드 (보통)
  - 끌기: 그림자 + 1.02배 확대, 나머지 카드는 자리 슬라이드, 놓으면 스냅 (짧게)
- 주기 값 변경 (`Shared/PulseValueLabel.cs`): 스케일 팝 (짧게)
- 재분석: 교차로 요약과 접근로별 결과를 다시 그릴 때 직전 결과에서 달라진 칸만 1.5초 동안 강조합니다. 모션 줄이기에서는 같은 시간을 고정 색으로 표시합니다. `Tools/Signal/SignalWindow.Results.cs`, `Shared/PresentationGrid.cs`.
- 이동 설정 격자 칸: 변경 칸의 배경과 이동 화살표 색을 전환합니다. 일반 현시의 새 체크는 짧게 확대합니다. 모션 줄이기에서는 즉시 표시합니다. `Tools/Signal/SignalWindow.Phases.cs`, `SignalWindow.FiveLegProtected.cs`.
- 현시 선택 시
  - 이전과 새 현시의 안내 화살표 크로스페이드 (보통). 모션 줄이기에서는 즉시 전환합니다. `Tools/Signal/SignalPlanSketch.cs`
  - 교통량 표에서 새로 선택한 경로를 한 번만 그립니다 (길게). 모션 줄이기에서는 완성 경로를 즉시 표시합니다.
- 접근로 추가: 새 접근로 외곽이 교차로 중심 쪽에서 바깥으로 슬라이드하면서 페이드 인합니다. 삭제는 반대로 페이드 아웃합니다(200ms). 교차로 면·인접 접근로와 적용한 입력은 즉시 표시하고, 모션 줄이기에서는 새 도면을 즉시 그립니다. `Tools/Signal/SignalPlanSketch.ApproachMotion.cs`, `Tools/Signal/SignalWindow.Documents.cs`.
- 노면표시 선택창 (`Tools/Signal/LaneMarkingDialog.cs`)
  - 공용 안내창과 같은 열기 투명도 전환
  - 선택 카드의 테두리와 바탕 색 전환 (짧게)
  - 이전·다음 차로로 넘어갈 때 제목 슬라이드 (짧게). 모션 줄이기에서는 즉시 표시합니다.
- PHF 일괄 적용: 현재 접근로의 PHF 입력칸 테두리를 한 번 강조합니다. 모션 줄이기에서는 값과 취소 알림, 기존 취소 버튼을 즉시 표시합니다. 테두리는 `Shared/ReferenceField.cs`, 적용과 취소는 `Tools/Signal/SignalWindow.BulkPhf.cs`에 있습니다. `Shared/AnalysisToast.cs`의 취소 알림은 8초간 표시합니다. 마우스나 키보드 포커스가 알림에 있으면 시간을 멈춥니다.
- 신호 최적화의 주기 범위 검색: 300ms 이상이면 진행 인디케이터를 표시합니다. 모션 줄이기와 비활성 창에는 정지 문구를 사용합니다. `Tools/Signal/SignalWindow.Optimization.cs`. 최적화 적용 직후 결과 탭에서 계산 결과를 확인할 수 있습니다. 현시 탭으로 돌아오면 바뀐 녹색시간과 주기가 1.5초 동안 강조됩니다. 모션 줄이기에서는 강조를 고정했다가 끕니다. 새 입력이나 파일로 바꾸면 강조를 지웁니다. `Tools/Signal/PhaseCardStrip.cs`.

**비신호교차로**
- 재분석 뒤 교차로 요약과 접근로·배분된 차로별 결과에서 값이 달라진 칸을 1.5초 동안 표시합니다. 파일을 열거나 새 분석을 시작하면 이전 표 기록을 비웁니다. `Tools/Unsignalized/UnsignalizedWindow.Explain.cs`, `Shared/PresentationGrid.cs`.
- 운영 유형을 바꾸면 선택 배경을 옮기고 중앙 주도로 화살표의 표시·숨김을 200ms 동안 페이드합니다. 차로 끝의 흰 선은 두 유형에 공통이므로 그대로 그립니다. 모션 줄이기에서는 배경과 화살표를 즉시 반영합니다. `Shared/JunctionInputLayout.cs`, `Tools/Unsignalized/UnsignalizedWindow.cs`, `Tools/Signal/SignalPlanSketch.cs`.
- 주도로 변경: 중앙 화살표 90° 회전(보통). 분석 방향은 클릭 즉시 적용합니다. 모션 줄이기에서는 새 각도를 즉시 표시합니다. `Tools/Signal/SignalPlanSketch.cs`, `Tools/Unsignalized/UnsignalizedWindow.cs`.
- 접근로 삭제·복원: 4→3→4지의 접근로 탭과 편집 가능 칸은 즉시 갱신합니다. 도면의 해당 접근로만 200ms 동안 중심 쪽으로 사라지거나 다시 나타납니다. 모션 줄이기에서는 도면도 즉시 갱신합니다. `Shared/Drawing/IntersectionPlan.cs`, `Tools/Unsignalized/UnsignalizedWindow.cs`.

**회전교차로**
- 유형 변경: 선택 배경 슬라이드와 도면 크로스페이드 (보통)
- 우회로 전환: 우회로 도형 페이드 인·아웃 (보통)
- 적용 위치는 `Tools/Roundabout/RoundaboutPlan.cs`의 유형 및 우회로 변경입니다. 공용 `DiagramCrossfade`가 이전 도면을 200ms 동안 겹쳐 그리고, 입력 버튼과 접근로 선택은 새 도면에 바로 반영합니다. 모션 줄이기에서는 즉시 그립니다.
- 5·6지 접근로 추가: 새 접근로 노면과 노면표시가 중심에서 바깥으로 이동하고 이전 도면은 200ms 동안 페이드합니다. 모션 줄이기에서는 즉시 반영합니다. 진입 방위와 선택은 클릭 즉시 확정합니다. `Tools/Roundabout/RoundaboutPlan.cs`, `Tools/Roundabout/RoundaboutWindow.Plan.cs`.
- 차로 미배정 경고 띠: 문제가 생기면 높이가 늘어나고 해결하면 줄어듭니다. 모션 줄이기에서는 즉시 표시하거나 닫습니다. `Tools/Roundabout/RoundaboutWindow.Lanes.cs`.

**고속도로 기본구간·엇갈림·연결로 접속부·결합부**
- 고속도로 기본구간 차로 띠 도면: 차로 수를 바꾸면 차로 경계를 200ms 동안 옮기고 가장자리 차로가 펼쳐지거나 접힙니다. 화살표는 각 차로 중앙에 고정합니다. 모션 줄이기에서는 차로 경계를 즉시 표시합니다. `Tools/Highway/HighwayPlan.cs`.
- 연결로 접속부의 본선 경계·연결로 폭과 고속도로 간 접속 도면의 세 도로 폭은 차로 수를 바꿀 때 200ms 동안 바뀝니다. 모션 줄이기에서는 즉시 그립니다. `Tools/Connector/ConnectorSketch.cs`.
- 엇갈림구간의 본선 상·하류와 연결로는 각 차로 수에 맞춰 도면의 띠 폭을 200ms 동안 변경합니다. 모션 줄이기에서는 입력과 도면을 즉시 맞춥니다. `Tools/Weaving/WeavingSketch.cs`.
- 다이아몬드 개요 도면의 내부링크 띠는 두 내부 접근로의 입력 차로 수를 개략 폭으로 보여 줍니다. 차로 구성을 바꾼 후 도면을 다시 열면 200ms 동안 폭을 바꾸고, 모션 줄이기에서는 즉시 그립니다. `Tools/Diamond/DiamondLinkMotion.cs`, `Shared/FacilityDiagram.cs`.
- 엇갈림·연결로 형식 변경: 도면 크로스페이드. 도면 폭과 DPI를 유지하고 모션 줄이기에서는 즉시 표시합니다. `Shared/Drawing/DiagramCrossfade.cs`, `Tools/Weaving/WeavingSketch.cs`, `Tools/Connector/ConnectorSketch.cs`.
- 결합부 결과 하위 탭: 알약 위치를 슬라이드하고 새 탭의 문구를 페이드합니다. 입력·결과 탭과 같은 `Shared/NativeChrome.cs`, `Shared/ContentAppearance.cs`를 사용합니다. 모션 줄이기에서는 즉시 표시합니다.

**고속도로 종합분석**
- 구간 LOS 막대 (`Tools/Corridor/CorridorSketch.cs`)
  - 첫 표시: 왼쪽에서 오른쪽으로 와이프 1회 (길게)
  - 재분석: 바뀐 구간만 색 전환
- 막대 클릭: 해당 행으로 부드러운 스크롤 + 하이라이트 펄스. 모션 줄이기는 즉시 이동 후 강조를 표시합니다. `Tools/Corridor/CorridorWindow.cs`, `Shared/PresentationGrid.cs`.
- 소구간 추가·삭제·이동: 추가·삭제는 행이 위에서 펼쳐지거나 접히면서 페이드하고, 이동하는 두 행은 서로의 위치로 슬라이드합니다(120ms). 표의 행 높이와 순서 변경은 한 번만 적용하고, 전환 중에는 이미 그린 행을 사용합니다. 모션 줄이기, 표 스크롤, 탭 전환에서는 최종 상태를 즉시 표시합니다. `Shared/AnimatedRowGrid.cs`, `Tools/Corridor/CorridorWindow.cs`.

**다차로·2차로·간선**
- 간선 기준표: 분석 직후 구간 LOS의 기준 행에 하이라이트 펄스 1회. 소구간 표의 순행시간·접근지체에 별도 등급은 부여하지 않습니다. `Tools/Arterial/ArterialWindow.cs`, `Shared/PresentationGrid.cs`.
- 간선도로 '세부 열 보기': 하류 횡단보도와 묶기 열은 추가할 때 가로로 펼쳐지며 페이드합니다. 열의 입력 가능 여부와 최종 폭은 즉시 반영합니다. 모션 줄이기에서는 즉시 표시합니다. `Tools/Arterial/ArterialWindow.cs`, `Shared/AnimatedRowGrid.cs`.
- 2차로도로의 오르막차로 검토를 선택하거나 해제하면 표준트럭 곡선 카드가 열리거나 접힙니다. 파일을 열 때와 모션 줄이기에서는 즉시 표시합니다. `Shared/CollapsibleCard.cs`, `Tools/TwoLane/TwoLaneWindow.cs`.

**대중교통·보행자시설·자전거도로**
- 결과 하위 탭이 있는 화면에서 알약과 새 탭 문구에 같은 공용 전환을 적용합니다. `Shared/NativeChrome.cs`, `Shared/ContentAppearance.cs`.
- 대중교통 정류장과 자전거 신호·부분 구간은 표에서 새 행을 입력하거나 행을 삭제할 때 120ms 동안 펼쳐지거나 접힙니다. 모션 줄이기에서는 즉시 반영합니다. `Shared/AnimatedRowGrid.cs`, `Tools/Transit/TransitWindow.cs`, `Tools/Bicycle/BicycleWindow.cs`.

### 5. 넣지 않는 효과
- 계속 움직이는 효과. 예외는 미확인 배지 바운스뿐입니다.
- 요약 카드 숫자의 카운트 업
- 표 행이 차례로 나타나는 효과
- 패럴랙스, 커서 효과, 배경 효과
- 표 셀 입력·이동, 키보드로 칸을 옮길 때의 효과
- 계산 완료를 늦추는 효과

교차로 접근로, 고속도로 차로 띠와 입력 표의 프레임 캡처는 같은 그리기 경로에 고정 시점을 주고 촬영합니다. PNG 저장 시간과 모션의 진행 시점을 구분해 `frames.tsv`에 기록합니다. 연속 탭 전환과 입력 지연 측정은 실제 시간을 사용합니다.

### 분석 명령 모음

새 분석, 파일 열기, 저장, 다른 이름으로 저장, 구분선, 편람 예제, 분석 실행, 도구 전용 명령, KHCS 파일로 변환하기, 분석지 내보내기, 결과 CSV, 일괄 분석 순입니다. 도구마다 제공하는 실제 명령만 보입니다. 매우 좁은 창은 일괄 분석·CSV·KHCS 변환·전용 명령·편람 예제를 먼저 넘깁니다.
