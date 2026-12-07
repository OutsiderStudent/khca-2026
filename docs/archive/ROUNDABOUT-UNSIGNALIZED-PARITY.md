# beta.49 회전교차로 기능 대조표

검토 기준은 beta.48의 main `37cdc54`입니다. 아래는 구현 전 확인안입니다. 위치는 `dotnet/Desktop2026/` 기준입니다. **공용 이동**은 기존 도구의 렌더링과 이벤트 동작을 보존하는 범위입니다.

| 비신호 구현 위치 및 기능 | 회전교차로 현재 상태 | 적용 방법 | 해당 없음일 때 이유 |
| --- | --- | --- | --- |
| `UnsignalizedWindow` 생성자, `WorkspaceWindow.Adopt`: 화면 제목, 입력·분석 결과 탭, 명령과 상태줄 분리 | 상위 두 탭과 공용 작업 공간 사용 | 그대로 사용 | |
| `UnsignalizedWindow.BuildInput`: 상단 기본 정보와 도면 42:58, 하단에 접근로 편집과 제원, 페이지 전체 세로 스크롤 | `RoundaboutWindow.BuildInput`의 고정 도면·세그먼트·선택 목록 및 별도 스크롤 | 공용 이동. 비율·간격·페이지 스크롤을 구성하는 부분만 추출 | |
| `BuildInput`: 교차로명과 그 아래 조사일자·조사시간대, 조사 도움말 | `BuildInput`과 `SurveyDateEditor`·`SurveyTimeEditor`에 존재 | 그대로 사용. `ReferenceField`로 같은 순서와 간격 적용 | |
| `NewInput`, `LoadInput`, `ReadInput`: 조사일자 오늘, 조사시간대 공란·직접 입력 | `RoundaboutWindow.NewInput/LoadInput/ReadInput`에 존재 | 그대로 사용 | |
| `ModeCard` 및 `BuildInput`: 알약 탭과 구분된 운영 유형 선택 카드, 접근성 그룹 | 유형은 콤보 상자 | 공용 이동. 3개 유형과 도로 조건의 운영 방식에 적용 | |
| `BuildInput`, `FormatHours`, `DisplayHours`: 기본값·단위·아이콘이 있는 분석시간, 모드에 따른 잠금 | 분석기간·내접원·회전차로 수·PHF·중차량 계수가 여러 섹션에 있음 | 회전교차로에 맞게 적용. 분석기간과 내접원은 기본 정보, 나머지는 분석 계수 카드. 반올림과 저장값 보존 | |
| `BuildInput`, `UpdateInputs`, `SpecialInputCard.BuildWithToolTips`: 우회전 전용과 광폭·양보 토글, 도움말과 비활성 표시 | `BuildLaneCard`의 접근로별 양보형·비양보형 우회로 | 회전교차로에 맞게 적용. 상단 카드의 모양은 재사용하고 PHF 등 분석 계수를 표시. 우회로 토글은 차로 카드에 둠 | |
| `Shared/Drawing/IntersectionPlan`, `SignalPlanSketch`: 중앙 화살표로 주도로 전환, 정지선, 주도로/부도로 배치 | 원형 회전부와 진입부 양보, 주도로 없음 | 해당 없음 | 주도로 축과 양방향정지는 제10장 분석 입력에만 사용 |
| `IntersectionPlan` 생성자 및 메뉴: 안내 문구, 이름표·차로 선택과 키보드, 접근로별 −/+ 버튼, 우클릭 | `RoundaboutPlan`, `ShowPlanMenu`, `ApproachCommands`에서 편집. −/+는 차로 카드, 별도 도면 명령줄 존재 | 공용 이동. 이름표·−/+·추가 복원 버튼의 작도, 히트 영역과 입력 표식을 공유. 회전부·우회로·선택 경로는 전용 유지 | |
| `IntersectionPlan.AddApproachCommands`, `SignalPlanSketch.DiagonalApproaches`: 접근로 삭제/복원, 신호 대각선 추가 | `AddApproach/RemoveApproach/RestoreApproach`로 3~6지 지원. 각도는 현재 등간격 | 회전교차로에 맞게 적용. 대각선 버튼 배치와 표기는 공유하고 추가·삭제·복원과 재번호는 방위로 연결. 3지까지 삭제 허용 | |
| `BuildApproachEditor`, `RefreshApproachTabs`, `SelectApproach`: 접근로 탭과 도면·표 동기화 | 접근로 콤보·고정 머리글, 세그먼트, 개요 표 선택 | 공용 이동. 접근로 탭·편집 갱신 패턴 적용, 개요 표 선택과 양방향 연동 | |
| `BuildApproachEditor`, `ApplyApproachMarkings`, `CreateApproachMarkingDialog`: 좌우 카드, 공용 차로 그림·노면표시 창, 초기화 0 | `BuildLaneCard`, `OpenLaneMarking`에서 공용 차로 컨트롤 사용. 차로폭, 진출로별 상세, 우회로 토글 존재 | 공용 이동. 좌우 카드 구조를 공유. 기존 회전교차로 편집, 받을 차로 없음 경고, 초기화, 우회로 확인 유지 | |
| `RefreshApproachEditor`, `EndTrafficEdit`, `UpdateInputs`: 이동 방향별 교통량 행렬, 셀 편집/이동류 가능 여부, 도면 경로 강조 | `ConfigureTraffic`, `RefreshApproachEditors`, `SelectedMovement`: 진출 갈래별 행 목록, 선택 경로·우회로 상태 툴팁 존재 | 회전교차로에 맞게 적용. 열은 진출 갈래·유턴·우회로, 행은 승용차·중차량. 6지 축약 표제와 툴팁, 편집 확정·잘못된 값 처리·누락과 0 유지 | |
| `BuildRoadGeometry`: 세 칸짜리 도로 제원 카드 및 카드 하단 설명 | `BuildApproachCard` 안 도로 조건/추가 제원 | 공용 이동. 3열 카드 뼈대 재사용. 운영 방식, 보행자, 상충 차로, 지명, 폭, 분리섬 및 설명 | |
| `BuildRoadGeometry`: 주·부도로 길어깨 폭, 속도 | 회전교차로 교환 입력에 없음 | 해당 없음 | 제10장 전용 제원이고 제11장·KHCS 회전교차로에 대응 필드가 없음 |
| `UnsignalizedWindow` 생성자와 `WorkspaceWindow.Adopt/Redirect`: 새 분석·파일 열기·저장·다른 이름으로 저장, 순서·아이콘·툴팁 | 모두 있음. 공용 작업 공간으로 새 탭, 공용 열기·최근 파일, 저장 확인 | 그대로 사용. 툴팁과 순서를 대조 | |
| `HandleShortcut`, `ProcessCmdKey`, `WorkspaceWindow.ProcessCmdKey`: Ctrl+N/O/S/Shift+S 및 F5 | 도구 자체는 F5만 처리. 작업 공간에 나머지 Ctrl 단축키의 공용 디스패치가 이미 있음 | 공용 이동. 호스트와 도구에 포커스가 있을 때를 각각 검사하고 이중 실행 방지 | |
| `WorkspaceWindow.ProcessCmdKey`, `MoveToAdjacentDocument`: Ctrl+W, 문서 전환, Ctrl+Tab 안쪽 탭 | 공용 작업 공간에서 동일 | 그대로 사용 | |
| `AnalysisToolbarRenderer.HandbookExamples`: 편람 예제 목록, 저장 확인 후 로드·분석 | 2건 로드·자동 분석, 메뉴 제목 `예제 1/2` | 회전교차로에 맞게 적용. 메뉴와 문서 이름을 `편람 예제 1 · 1차로형` / `편람 예제 2 · 2차로형`으로 통일 | |
| `UpdateTitle`, `Changed`, `IAnalysisDocument`, `WorkspaceWindow.TabTitle`: 창 제목·문서명·수정 표식, 상태줄 | 교차로명은 문서 인터페이스에 있음. 저장/분석/입력 변경 상태가 개별 경로에 있음 | 공용 이동. 비신호의 문구와 제목 업데이트 패턴을 사용. 회전교차로의 이전 결과 유지는 별도로 보존 | |
| `Run`, `ClearResult`, `BuildResults`, `AddExplainedResult`: 첫 안내, 요약 카드, 교차로 요약·상세 표, 클릭 계산 설명, 주석 | `BuildResultPlan`, `PresentResults`, `ShowCalculation`: 기존 결과 페이지·정보 띠·이전 결과·서비스수준 도면 | 그대로 사용. 화면 이름·문구·표기를 대조하고 계산 과정·조건 안내·이전 결과는 유지 | |
| `Run`의 양방향정지/무통제별 지표: 주도로 비율, 상충횟수, 이동류·차로군 | 제11장 접근로·차로·상충 및 용량 상세 | 해당 없음 | 제10장에만 있는 지표는 추가하지 않고 화면 구성과 조작만 통일 |
| `AnalysisPresentation.Publish`, `WorkspaceWindow.UpdateSidebar`: 우측 결과 카드·등급 및 결과 메뉴 | 이미 공용. 회전교차로 교통량·지체·서비스수준 | 그대로 사용 | |
| `Export`, `Csv`: 결과 CSV 메뉴·툴바, UTF-8 BOM, 숫자 표기, 따옴표 | CSV 없음 | 공용 이동. 인코딩과 필드 이스케이프 재사용. 회전교차로 요약 → 접근로 → 차로 → 상충·용량 순서 | |
| `BuildAnalysisSheet`, `WorkspaceWindow`의 분석지 내보내기: 최신 입력 자동 분석, 실패 대화상자, Excel·PDF | 전용 `RoundaboutAnalysisSheet` 및 동일 진입점 | 그대로 사용. KHCS 분석지 번호·접근지명과 양식 보존 | |
| `Open`, `Save`, `ExportKhcs`, `Program.ExportKhcs`: KHCM26·KHCS 열기, 최근 파일, 저장, 파일 메뉴·툴바의 KHCS 변환, 기본 파일명 | 동일 진입점과 교환 경고 존재 | 그대로 사용. 회전교차로 조사일시·차로폭·꺼진 우회로 경고 보존 | |
| `RunBatch`, `UnsignalizedBatch`: 폴더, 혼합 입력, 실패 요약, Excel·PDF | `RoundaboutWindow.RunBatch`, `RoundaboutBatch` | 그대로 사용. 파일과 결과 시트 그대로 | |
| `ConfirmLeave`, `Guard`, `AppMessage`: 저장·폐기·취소, 입력/파일 오류 및 완료 상태 | `DocumentEdits`, 작업 공간 공통 확인, 전용 우회로 및 확인 대화상자 | 회전교차로에 맞게 적용. 우회로 권장 버튼을 Enter·강조에 연결하고 실제 차로와 갈래를 표기 | |

## 구현 전 결정

- 공용화는 상단·접근로 카드의 배치, 유형 선택 카드, 이름표·−/+·대각선 버튼의 그리기·히트 영역, 화면 동작의 공용 부분에 한정하는 안입니다. 두 도면의 도로 형상·경로와 엔진별 모델은 각 도구에 유지합니다.
- 표의 **해당 없음** 3건은 주도로 축·정지 제어, 제10장의 길어깨·속도, 제10장의 분석 지표입니다.
- 기존 파일에는 방위 값이 없으므로 3지 기본을 SB·WB·NB, 5지를 SB·SWB·WB·NB·EB, 6지를 SB·SWB·WB·NB·NEB·EB 순으로 제안합니다. 파일은 기존 순서를 먼저 보존하고 방위가 생긴 뒤에는 모든 참조를 방위 키로 재매핑합니다. 진출 노면표시 분류를 시각적 각도로 바꾸는 결정은 기존 차로별 상세·계산 입력과 분리합니다.
- 검증 항목은 화면과 단축키, 파일 호환, 대각선 추가/삭제 및 비신호·신호 회귀입니다. 교통량 0인 대각선이 기존 갈래의 상충량·용량·지체·서비스수준을 보존하는지도 비교합니다. 편람 근거와 5·6지 일반화 설명은 회전교차로 정책 문서에 기록합니다.
- 툴바 자체의 변경은 ②, 노면표시 벡터는 ③에 두고 ② → ③ → ① 순서로 반영하는 안입니다. 화면 검사, 회전교차로 도면과 차로 카드가 만나는 변경을 ①에서 마지막에 맞춥니다.

대조표와 기본 방위는 승인됐습니다. 회귀 및 직접 캡처 결과는 PR에 기록합니다. 실제 Windows 125%·150%와 Microsoft Excel 인쇄는 최종 검증 단계 이관.

## 방위 기반 노면표시 대조

표시 판정은 신호교차로 도면과 같은 진입·진출 벡터와 ±50° 직진 범위를 씁니다. 자기 갈래는 유턴입니다. 기본 4지의 16개 출발·진출 조합은 기존과 같습니다. 아래는 회전교차로 기본 방위에서 등각 배치와 판정이 달라지는 모든 조합입니다. 저장한 진출 갈래 번호와 분석에 쓰는 이동류는 그대로입니다.

| 갈래 수 | 출발 → 진출 | 종전 → 새 표시 |
| --- | --- | --- |
| 5 | SB→WB | 직진 → 좌회전 |
| 5 | WB→SB | 직진 → 우회전 |
| 6 | SB→NEB | 우회전 → 직진 |
| 6 | SWB→NB | 좌회전 → 직진 |
| 6 | SWB→EB | 우회전 → 직진 |
| 6 | WB→NEB | 좌회전 → 직진 |
| 6 | NB→SWB | 우회전 → 직진 |
| 6 | NEB→SB | 좌회전 → 직진 |
| 6 | NEB→WB | 우회전 → 직진 |
| 6 | EB→SWB | 좌회전 → 직진 |

우회로가 활성화된 갈래는 계산과 KHCS 교환에서 바로 앞 갈래로 나갑니다. 두 갈래 사이에 새 갈래를 넣을 경우 기존 우회로의 목적지를 보존할 수 없어 해당 추가를 차단합니다.
