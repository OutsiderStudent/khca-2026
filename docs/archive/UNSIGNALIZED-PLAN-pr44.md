> PR #44 당시 착수 계획입니다. 현재 범위는 [비신호교차로 분석 정책](../UNSIGNALIZED-ANALYSIS-POLICY.md)을 따릅니다.

# 비신호교차로 착수 계획 (인계용)

작성 2026-12-04, Claude. 기준 커밋은 `main` `b70b987`(PR #43 병합)이고, 신호교차로 1차 실무 배포판 `v0.1.0-beta.29`와 같은 시점입니다.

이 문서는 저장소를 읽고 정리한 착수 계획입니다. 코드는 바꾸지 않았고, 빌드·실행·화면 확인도 하지 않았습니다(**미실행**). **[확인]**은 코드에서 직접 본 사실, **[제안]**은 판단입니다. 작업을 시작하기 전에 [AGENTS.md](../AGENTS.md)와 [현재 상태](PROJECT-STATUS.md)를 먼저 읽습니다.

진행 중인 신호교차로 초안 PR이 있습니다: #39(Excel 분석지 정리), #31(횡단보도·보행녹색), #26(배포 검증 기록). 공통 파일(`Desktop2026/Shared/Sheets/*`, `App/WorkspaceWindow.cs`)을 고칠 때 충돌하는지 확인합니다.

## 대상 코드

| 구분 | 파일 |
| --- | --- |
| 화면 | `dotnet/Desktop2026/Tools/Unsignalized/UnsignalizedWindow.cs` (654줄) |
| 도면 | `dotnet/Desktop2026/Shared/Drawing/IntersectionPlan.cs`. 신호교차로 `Tools/Signal/SignalPlanSketch.cs`를 감싸서 씀 |
| 계산 | `dotnet/Edition2026/Unsignalized/UnsignalizedAnalysis.cs`, `UnsignalizedInput.cs`, `UnsignalizedExamples.cs` |
| 파일 | `dotnet/Edition2026/Unsignalized/UnsignalizedFiles.cs` (`.khcm26`, KHCS `2026KHCS-UNSIGNAL|v1`) |
| 검증 | `dotnet/Verification2026/Checks/Unsignalized/UnsignalizedBetaChecks.cs`, `Verification2026/Program.cs` 6318행 이후, `Fixtures/Unsignalized/` |
| 작업공간 | `dotnet/Desktop2026/App/WorkspaceWindow.cs`, `App/Program.cs` |

## 1. 이미 공통 적용 [확인]

아래는 모든 도구에 이미 적용되어 있어, 비신호교차로에서 따로 만들 필요가 없습니다.

| 항목 | 상태 | 근거 |
| --- | --- | --- |
| 최근 파일 | 열기·저장 때 `RecentFiles.Add`를 호출하고, 시작 화면에서 도구별 열로 표시 | `App/RecentFiles.cs`, `UnsignalizedWindow.Open/Save`, `WorkspaceWindow` |
| 문서 탭·저장 확인 | `IAnalysisDocument`(경로·변경 여부)를 구현. 새 분석과 파일 열기는 새 탭으로 열림. 이미 열린 파일은 안내하고, 닫을 때는 바뀐 탭만 저장 여부를 물음 | `Shared/AnalysisDocument.cs`, `WorkspaceWindow.Adopt/Redirect`, `Program.ShowAnalysis`, `UnsignalizedWindow.ConfirmLeave` |
| 단축키 | F5, Ctrl+N/O/S/Shift+S는 자체 `HandleShortcut`이 처리(Ctrl+N/O는 작업공간 새 탭으로 연결). Ctrl+W, Ctrl+PageUp/PageDown은 작업공간이 처리 | `UnsignalizedWindow.HandleShortcut`, `WorkspaceWindow.ProcessCmdKey` |
| 공통 테마 | 탭으로 붙일 때 `DesktopTheme.Apply`, `DefaultHints.Record`, `StretchFieldGrids`, `AutoHideScroll.Wrap`을 적용 | `WorkspaceWindow.Adopt`, `Shared/DesktopTheme.cs` |
| 휠 스크롤 | 앱 전체 메시지 필터로 적용 | `Shared/PanelWheelScroll.cs`, `App/Program.cs` |
| 오른쪽 결과 패널 | `AnalysisPresentation.Publish`로 전체 관측 교통량, 최대 운영지체(또는 상충횟수), 서비스수준, 보정교통량을 보냄 | `UnsignalizedWindow.Run`, `Shared/AnalysisPresentation.cs` |
| Excel·PDF 경로 | `결과 CSV` 버튼을 숨기고 범용 `분석지 내보내기`를 넣음. xlsx·pdf 작성기는 공통 | `WorkspaceWindow.AddGenericSheet`, `Shared/Sheets/GenericAnalysisSheet.cs`, `XlsxSheetWriter.cs`, `PdfSheetWriter.cs` |
| '검증 전' 표시·안내 | 목록 이름에 붙이고, 새 분석·열기 때 안내 | `WorkspaceWindow`의 `ValidationSuffix`, `ShowValidationNotice` |

## 2. 공통으로 고칠 것

1. **KHCS 변환 명령이 파일 메뉴에 없음**
   - [확인] 파일 메뉴는 툴바 항목 이름이 정확히 `KHCS 파일로 변환하기`일 때만 넣습니다(`WorkspaceWindow`의 `fileMenu` 조건).
   - [확인] 비신호교차로의 툴바 이름은 `KHCS 파일 내보내기`입니다. 그래서 툴바에서는 실행되지만 파일 메뉴에는 나오지 않습니다. 결합부·대중교통·회전교차로도 같은 상태입니다.
   - [제안] 명령 이름을 `KHCS 파일로 변환하기`로 통일하고, 확인창 제목·상태 문구도 맞춥니다.
2. **'(검증 전)'이 제목에 섞임**
   - [확인] `ToolTitle`이 목록 글자를 그대로 쓰므로 범용 분석지 제목과 빈 탭 제목에 '비신호교차로(검증 전)'이 들어갑니다.
   - [제안] 도구 이름과 검증 상태를 분리합니다. 근거: `WorkspaceWindow.ToolTitle`, `Item<T>`
3. **범용 분석지에서 입력값이 빠짐**
   - [확인] `GenericAnalysisSheet.Collect`는 `ReferenceField`, `DataGridView`, `CheckBox`, `GroupBox`만 읽습니다.
   - [확인] 비신호교차로의 교차로명·운영 유형·접근로 수·주도로·편도 차로·분석시간·도로 제원은 '이름표 + TextBox/ComboBox' 구성이라 분석지에 빠집니다. 결과 카드 숫자와 안내문도 빠집니다.
   - [확인] 셀 값이 모두 문자열이라 Excel에서 숫자로 쓸 수 없습니다.
4. **숫자 표기 규칙이 도구마다 다름**
   - [확인] 비신호교차로 화면은 반올림 경계에서 내림 쪽으로 처리합니다(`MidpointRounding.ToNegativeInfinity`, `N1`). 계산 불가는 "산정 불가", 값 없음은 "—"입니다.
   - [확인] 신호교차로 분석지는 경계에서 올림 쪽(`AwayFromZero`)으로 처리하고 처리 불가·미산정·미입력·해당 없음을 구분합니다.
   - [제안] 숫자 형식과 상태 문구를 공통 도우미로 뺍니다. 신호교차로 출력은 바뀌지 않게 둡니다.
   - 근거: `UnsignalizedWindow.Number`, `SignalAnalysisSheet.N/Metric/Entered`
5. **꺼진 표 칸 색이 공통 테마와 다름**
   - [확인] Windows 기본 회색(`SystemColors.Control`/`GrayText`)을 씁니다.
   - [제안] 공통 테마의 꺼진 칸 색(`DisabledFill`) 함수로 바꿉니다. 근거: `UnsignalizedWindow.SetTrafficCellEnabled`
6. **탭 이름·파일명이 교차로명을 따르지 않음**
   - [확인] '탭 이름 = 교차로명'(`DocumentName`)과 저장 때 교차로명 파일명 제안은 신호교차로에만 있습니다.
   - [제안] 교차로명이 있는 도구(비신호·회전)에 같은 규칙을 적용합니다.

## 3. 비신호교차로에서 고칠 것

### A. 입력 화면 구성
- **현재 [확인]**
  - 기본 정보가 '이름표 + 입력칸' 쌍이라 단위 표기, "(기본값)" 표시, 공통 입력칸 스타일이 없습니다.
  - 3지는 콤보 상자('3지 · 북측 없음' 등)로 고르고, 방향은 북·동·남·서와 "측"으로 표기합니다.
- **고칠 점 [제안]**
  - 입력칸을 공통 입력칸(`ReferenceField`)으로 바꿉니다.
  - 방향 표기를 SB·WB·NB·EB로 통일합니다. 도면은 이미 북→SB, 동→WB, 남→NB, 서→EB로 대응합니다(`IntersectionPlan.Legs`).
  - KHCS 파일과 엔진 메시지의 한글 방향명은 그대로 둡니다. 신호교차로의 2026-11-30 결정과 같습니다.
- **관련:** `UnsignalizedWindow.BuildInput`, `BuildRoadGeometry`, `IntersectionPlan`
- **검증:** 넓은·좁은 창 캡처, 125·150% 캡처, Tab 순서, 분석지에 입력값이 나오는지

### B. 도면과 입력 연동
- **현재 [확인]**
  - 입력값이 도면에 반영됩니다: 차로 구성, 2×1형, 주도로 우회전 전용차로, 없는 갈래, 주도로 축, 정지 표시.
  - 도면을 누르면 해당 접근로의 교통량 칸으로 이동만 합니다. 도면에서 차로 구성이나 갈래를 바꾸는 기능은 없습니다.
- **고칠 점 [제안]**
  - 도면 차로를 누르면 차로 구성(공용·좌전용·우전용·전용)을 고르게 합니다.
  - 갈래 끝에서 3지와 4지를 바꿀 수 있게 합니다.
  - 차로 구성은 편람 제10장의 네 가지로 계속 제한합니다.
- **관련:** `IntersectionPlan`, `SignalPlanSketch`(신호교차로와 공유)
- **검증:** 3지 4방향과 4지에서 클릭하며 입력값↔도면이 맞는지. `signal-drawings` CI의 신호교차로 PNG가 바뀌지 않았는지

### C. 3지·4지, 양방향정지·무통제에 따른 입력 변화
- **현재 [확인] (잘 되어 있음)** — 근거: `UpdateInputs`, `Run`
  - 무통제를 고르면 주도로·편도 차로·주도로 우회전·부도로 우회전·분석시간·차로 구성이 꺼집니다.
  - 3지는 없는 갈래 행을 숨기고, 그 갈래로 가는 이동류 칸을 끕니다.
  - '오른쪽 차로 직진'은 양방향정지 2×1형에서만 보입니다.
  - 무통제 결과는 차로군 표를 숨깁니다.
- **고칠 점 [제안]**
  - 무통제는 교통량으로 주도로를 자동 판정하므로(`AnalyzeUncontrolled`), 꺼진 '주도로' 칸 대신 판정 결과를 표시합니다.
  - 꺼진 항목에는 이유를 안내합니다.
- **검증:** 운영 유형 2가지 × 접근로(4지, 3지 4방향) 5가지 = 10조합의 캡처와 분석

### D. 무통제 결과 지표
- **현재 [확인]** 서비스수준은 표 10-4 **교통량 기준**입니다(`Grade = byVolume`). 그런데 요약 카드와 오른쪽 패널의 두 번째 지표는 상충횟수입니다.
- **고칠 점 [제안]** 판정에 쓴 보정교통량과 주도로 비율 구간을 앞에 두고, 상충횟수와 그 등급은 참고로 둡니다. 두 판정이 다를 때의 안내문은 지금도 있습니다.
- **관련:** `UnsignalizedWindow.Run`, `UnsignalizedAnalysis.AnalyzeUncontrolled`
- **검증:** 편람 예제 3(교통량 기준 C, 상충 기준 B)이 화면·오른쪽 패널·분석지에 같게 나오는지

### E. 미입력·미산정·실제 0 구분
- **현재 [확인]**
  - 교통량 공란을 0으로 읽습니다(`ReadInput`의 `?? 0`). 예외로 '오른쪽 차로 직진'은 공란이면 직진의 절반을 적용합니다.
  - "—"가 세 경우에 똑같이 쓰입니다: 우선통행 이동류라 지체를 계산하지 않는 경우, 수요가 0이라 미산정인 경우, 무통제라 해당 없는 경우.
  - 수요 0인 차로군은 표에서 빠집니다.
- **고칠 점 [제안]**
  - 표시를 해당 없음 / 미산정(수요 0) / 처리 불가(용량 0)로 나눕니다.
  - 입력 공란 처리는 4장 결정에 따릅니다.
- **관련:** `UnsignalizedWindow.Run`, `ReadInput`, `Number`
- **검증:** 공란, 0, 용량 0을 섞은 픽스처로 화면과 분석지 문구 비교

### F. 비신호교차로 전용 분석지
- **현재 [확인]** 범용 분석지입니다(2장 3번).
- **고칠 점 [제안]** 연결로·엇갈림·보행자 도구처럼 `IAnalysisSheetSource`로 전용 분석지를 만듭니다. 구성은 편람 제10장 절차를 따릅니다:
  1. 기본 조건
  2. 보정교통량
  3. 상충교통량, 임계간격·추종시간, 잠재용량
  4. 저항계수, 이동용량, 차로군 용량
  5. 운영지체와 서비스수준

  무통제는 표 10-3·10-4 판정을 따로 싣습니다. 셀에는 숫자를 숫자로 넣고 단위는 머리글에 씁니다.
- **관련:** `Shared/Sheets/FacilityAnalysisSheets.cs`(새 함수), `UnsignalizedWindow`
- **검증:** 편람 예제 1~3에서 화면 값과 xlsx 셀 값·단위가 같은지, PDF에서 글자가 추출되는지

### G. 툴바·결과 카드
- **툴바 [제안]** 명령 이름과 순서를 신호교차로와 맞춥니다: 새 분석, 파일 열기, 저장, 다른 이름으로 저장 | 편람 예제, 분석 실행, KHCS 파일로 변환하기, 분석지 내보내기
- **결과 카드 [제안]** `RoundedGroupBox` 대신 공통 `KeyFigures`를 씁니다(신호교차로·고속도로와 같게).

## 4. 검증 후 결정할 것

### 계산·판정 (편람 제10장 확인 필요)
- **교차로 대표 서비스수준**
  - [확인] 지금은 '최대 운영지체 차로군'으로 판정합니다.
  - [확인] 예제 2에서 편람 604쪽 풀이는 공용차로군 B인데, 앱은 남측 좌회전 전용차로군을 포함해 C(15.48초/대)로 판정합니다(`UnsignalizedExamples.Comparison`, `AnalyzeTwoWayStop`). 대표 등급을 무엇으로 할지 정해야 합니다.
- **그림 10-9 저항계수:** 그래프를 0.05 간격으로 읽은 표(`Resistance`)를 유지할지
- **분석시간 공란·0을 1시간으로 보는 규칙**을 유지할지
- **차종 구분:** 소형·대형 2분류(대형 1.8 환산)를 유지할지. 신호교차로는 승용차·버스·화물차 3분류입니다.
- **우회전 상충 제외 조건:** 편람(부도로 광폭·양보)과 KHCS 베타(주도로 우회전 전용차로)가 다릅니다. 2×1형 주도로 우회전 전용차로 사례에서 베타 B, 앱 C로 기록돼 있습니다([동등성 검증](../review-2026/동등성-검증.md)).
- **교통량 공란:** 0으로 볼지, 미입력으로 막을지

### 확보된 검증 [확인]
- `Verification2026`
  - 편람 예제 3건의 수치·서비스수준
  - KHCS 베타 비교: 양방향정지 56건, 무통제 67건
  - 경계 사례: 운영지체·보정교통량 정밀 경계 30건, 도로 제원 8건, 분석시간·이름·공란 교환 14건
  - `.khcm26`·`.khcs` 파일 왕복
- `signal-drawings` CI가 비신호교차로 예제 2건을 그립니다.
- `ui-snapshots` CI가 예제 1을 실행해 캡처합니다. 값 판정은 하지 않습니다(`Desktop2026/Checks/UiSnapshot.cs`).
- 과거 Wine에서 경계 사례 3건의 열기·저장·표시를 확인했습니다.

### 남은 검증 [미실행]
- 실제 Windows에서의 화면 조작: 키보드, 좁은 창, 125·150% 배율
- 3지·4지 × 운영 유형 10조합의 화면
- 화면과 xlsx·pdf 값 비교 (전용 분석지 이후)
- KHCS로 변환한 파일을 KHCS에서 다시 연 최신 결과
- 비신호교차로 전용 화면 확인 모드: 신호교차로의 `--check-signal-phases` 같은 것이 아직 없습니다.

## 5. PR 순서

1. **첫 PR — 공통 정리·버그 수정 (계산 변경 없음)**
   - KHCS 변환 명령 이름 통일 → 파일 메뉴에 노출
   - '(검증 전)'을 제목에서 분리
   - 꺼진 칸 색을 공통 테마로
   - 비신호교차로 화면 확인 모드와 CI: 예제 1~3을 실행해 지표·문구·메뉴 항목을 검사
2. **입력 화면 개편:** 공통 입력칸, SB·WB·NB·EB 표기, 3지·4지와 운영 유형별 표시, 무통제 주도로 판정 표시
3. **결과 표시:** 무통제 지표 순서, 해당 없음·미산정·처리 불가 구분, 공통 숫자 형식 도우미, `KeyFigures`
4. **전용 분석지:** 편람 제10장 절차의 xlsx·pdf와 화면·분석지 값 비교 검사
5. **도면 편집:** 차로 구성 선택, 3지·4지 전환. `SignalPlanSketch`를 공유하므로 마지막에 둡니다.
6. **4장 결정 반영:** 결정이 나면 엔진을 바꾸고, 편람 예제·베타 비교 수치와 [동등성 검증](../review-2026/동등성-검증.md)을 갱신합니다.

## 신호교차로 회귀 검증 (매 PR)

- `dotnet run --project dotnet/Verification2026/Verification2026.csproj -c Release` 전체 통과
- `signal-phases` CI 통과
- `signal-drawings` CI: 신호교차로 평면도 PNG가 이전과 같은지 (특히 5번 PR)
- `ui-snapshots` CI
- 신호교차로 분석지 (특히 공통 숫자 형식을 넣는 3번 PR)
  - 4지 예제 2·3-1·3-2의 Excel 숫자 1,839셀
  - 5지 776셀, 6지 841셀의 주소·값·병합 범위
  - PDF 쪽수
- 신호교차로 툴바 항목, 파일·분석·결과 메뉴 항목, 단축키가 그대로인지
- 문서 탭: 새 탭, 열기, 닫을 때 저장 확인, 이미 열린 파일 안내
