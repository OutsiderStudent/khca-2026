# 신호교차로 배포·검증 인계 기록

[PR #26](https://github.com/OutsiderStudent/khca-2026/pull/26)의 현재 반영 근거는 [빌드·배포 인계](../../HANDOFF.md)와 [신호교차로 검증](../SIGNAL-VERIFICATION.md)입니다. 과거 배포 명령, 환경, 판정 서술은 당시 커밋에 보존합니다. 열람 시 현재 지침은 [문서 목록](../README.md)을 기준으로 삼습니다.

- [당시 인계 전문](https://github.com/OutsiderStudent/khca-2026/blob/a1f25745c19ac73c9f2c3191c1004c2dcf1cb48d/HANDOFF.md)
- [당시 검증 전문](https://github.com/OutsiderStudent/khca-2026/blob/a1f25745c19ac73c9f2c3191c1004c2dcf1cb48d/docs/SIGNAL-VERIFICATION.md)

## 당시 제안 변경

````diff
diff --git a/CLAUDE.md b/CLAUDE.md
index 6c1dd407..7ea7f682 100644
--- a/CLAUDE.md
+++ b/CLAUDE.md
@@ -1,3 +1,5 @@
 @AGENTS.md

 작업 상태는 [docs/PROJECT-STATUS.md](docs/PROJECT-STATUS.md)에서 확인합니다. 이어서 작업할 브랜치와 테스트 결과는 해당 PR을 기준으로 확인합니다.
+
+[공동 작업 인계](HANDOFF.md)에서 현재 배포의 태그·커밋, 재현 명령, 신호교차로 편람 대조 기록의 위치를 확인합니다.
diff --git a/HANDOFF.md b/HANDOFF.md
index d4e00c17..fc9e1982 100644
--- a/HANDOFF.md
+++ b/HANDOFF.md
@@ -1,33 +1,38 @@
-# KHCA 2026 Claude 인계
+# KHCA 2026 공동 작업 인계

-기존 프로젝트 루트는 `/workspace/khcm`입니다. 인계 ZIP을 푼 뒤에는 `dotnet/Desktop2026`이 보이는 폴더를 루트로 엽니다. 당시 원본 경로는 Git 저장소로 인식되지 않았습니다. 인계 ZIP을 기준으로 만든 이 저장소의 첫 커밋은 `f5698ed`입니다. 공동 작업 규칙은 [AGENTS.md](AGENTS.md), 최신 검증 상태는 [현재 상태](docs/PROJECT-STATUS.md)를 확인합니다.
+[AGENTS.md](AGENTS.md)의 공동 규칙을 따르고, [현재 상태](docs/PROJECT-STATUS.md)와 해당 PR에서 사용자가 결정한 범위와 검증 결과를 확인합니다. Claude의 진입점인 [CLAUDE.md](CLAUDE.md)도 같은 문서를 참조합니다.

-## 구성
+## 다음 작업 시작

-- `dotnet/`에 2013·2026 데스크톱 앱, 계산 엔진, 파일 처리, 검증 프로젝트와 회귀 검증 데이터를 포함했습니다.
-- `design-references/`에 원본 HTML 2개를 넣었습니다. `los-program-layout-reference.html`의 상단 주석과 `design-spec`부터 확인합니다.
-- `samples/windows-beta/`에는 Windows 베타 검증에 쓰던 `.khcs` 14개와 `corridor.khcm26` 1개가 있습니다. 신호교차로의 추가 예제와 예상 결과는 `dotnet/Verification2026/Fixtures/`에 있습니다.
-- `review-2026/`에는 검증 코드, 문서와 프로젝트용 픽스처를 포함했습니다. 원본 실행 로그와 별도로 수집한 `review-2026/evidence/`는 기존 작업 공간에 있습니다.
-- `bin/`, `obj/`, `publish/` 폴더는 ZIP에서 제외했습니다.
+1. 저장소 `OutsiderStudent/khca-2026`를 엽니다. 루트에서 `git status --short --branch`, `git fetch origin main --tags`, `git log -5 --oneline origin/main`, `gh pr list`로 최신 작업을 확인합니다. 환경마다 로컬 경로가 달라질 수 있습니다.
+2. 진행 중인 작업을 이어받으면 그 PR의 브랜치와 마지막 커밋을 기준으로 작업합니다. 새 요청은 최신 `origin/main`에서 작업 브랜치를 시작합니다.
+3. 작업을 넘길 때 PR에 사용자 결정, 변경한 코드 또는 문서, 재현 입력과 명령, 실행 환경과 결과 링크, 다음 확인 항목을 기록합니다. 결과가 실제 Windows인지, Windows CI인지, Wine인지 명시합니다.

-## 최신 베타를 실제로 만든 방법
+## 배포 기준점

-최신 Windows x64 배포본은 `KHCA-2026-beta-win-x64-navigation.zip`입니다. 2026년 11월 29일 배포했으며, SHA-256은 `9fde01fd65a7f03720bea8f0cf8872166a69935ec9d789f1acd3a51487710b92`입니다. 마지막 변경은 분석 도구 그룹과 실행 버튼·결과 카드의 그림자입니다.
+2026-12-03 신호교차로 검토 대상은 [`v0.1.0-beta.20` Windows x64 사전 배포](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.20)입니다. [PR #25](https://github.com/OutsiderStudent/khca-2026/pull/25)를 병합한 커밋 `71e10bd0be83c7cc1149107345dcda1c17c78192`에 태그를 달았습니다. [릴리스 워크플로](https://github.com/OutsiderStudent/khca-2026/actions/runs/47050512056)에서 Windows 자체 포함 게시를 마쳤으며, 공개 ZIP 재다운로드 후 SHA-256, 전체 항목 CRC, 실행파일의 x64 형식과 버전을 확인했습니다.

-기존 복원 결과를 사용해 아래 명령으로 빌드했습니다.
+- 파일명 `KHCA-2026-0.1.0-beta.20-win-x64.zip`
+- SHA-256 `d8eb878a9a30da18bf57e44a873da104c19e8cda88156b3a6ae645cac3853b61`
+- [릴리스 노트](docs/release-notes/0.1.0-beta.20.md) · [GitHub 배포 절차](docs/RELEASING.md) · [제8장 최종 대조와 재현 입력](docs/SIGNAL-VERIFICATION.md)

-```bash
-cd /workspace/khcm/dotnet/Desktop2026
-DOTNET_CLI_HOME=/tmp/khcm-dotnet-cli DOTNET_NOLOGO=1 /tmp/khcm-dotnet/dotnet build -c Release -r win-x64 --no-restore
-```
+### beta.20 변경을 다시 확인할 때

-이전 `KHCA-2026-beta-win-x64-layout.zip`에서 `KHCA-2026.dll`과 `KHCA-2026.pdb`만 교체했습니다. `Edition2026.dll`의 바이트가 동일한지 확인하고 새 ZIP의 CRC를 검사했습니다. 최신 배포 단계에는 별도의 `dotnet publish` 실행이 없었습니다. 아래 인계용 스크립트로 당시 인라인 Python 작업을 재현할 수 있습니다.
+- 새 3·4지 분석의 ‘현시 시간·이동’ 탭을 800px·1024px 작업창에서 열고 카드의 녹색시간을 편집합니다. `SignalWindow.BuildPhases`에서 숨은 데이터 그리드를 채움 도킹으로 두면 `AutoHideScroll`이 붙인 스크롤 패널이 카드를 덮을 수 있습니다.
+- 우회전 차로가 없는 접근로에 승용차·화물차·버스 우회전 교통량을 입력하고 자체 파일에 저장한 뒤 다시 엽니다. 분석 실행 시 대응 차로가 없으면 해당 접근로를 안내합니다. `SignalWindow.Directions.cs`와 `SignalWindow.cs`에서 편집, 저장, 실행 검사를 찾을 수 있습니다.
+- 업데이트 알림 제목은 ‘새 업데이트가 있습니다.’입니다. 정보와 경고 기호의 점·막대는 공통 대화상자에서 그립니다. [Windows 현시·저장·업데이트 제목 점검](https://github.com/OutsiderStudent/khca-2026/actions/runs/47049599127)

-```bash
-python3 scripts/repack-beta.py KHCA-2026-beta-win-x64-layout.zip KHCA-2026-beta-win-x64-navigation.zip
-```
+2026-11-29의 수동 ZIP 재패키징 기록은 최초 인계 시점의 [이전 문서](https://github.com/OutsiderStudent/khca-2026/blob/v0.1.0-beta.20/HANDOFF.md)에 있습니다.
+
+## 코드와 검증 자료

-배포본에서 .NET 및 Windows Desktop Runtime 8.0.34 포함을 확인했습니다. 최초 런타임 패키지를 만들 때 사용한 전체 `dotnet publish` 명령은 확인 가능한 기록에 남아 있지 않습니다.
+| 위치 | 내용 |
+| --- | --- |
+| `dotnet/Edition2026/Signal/` | 신호교차로 계산, 검증 조건, 자체 파일 및 KHCS 교환 |
+| `dotnet/Desktop2026/Tools/Signal/` | WinForms 입력, 도면, Excel·PDF 분석지 조립 |
+| `dotnet/Desktop2026/Checks/SignalPhaseCheck.cs` | 편집, 작업창, 저장·재열기, 출력 검증 |
+| `dotnet/Verification2026/Checks/Signal/`, `dotnet/Verification2026/Fixtures/` | 수치 검증과 공개 재현 입력 |
+| `design-references/` | UI 이식 기준과 원본 HTML |

 ## 소스에서 새 Windows x64 배포 폴더 만들기

@@ -53,8 +58,7 @@ dotnet run --project dotnet/Verification2026/Verification2026.csproj -c Release
 dotnet run --project dotnet/Verification2026/Verification2026.csproj -c Release -- artifacts/verification-exports
 ```

-## 남은 항목
+## 작업 재개 시 확인할 항목

-- 최신 UI는 Wine에서 14개 분석 화면 전환과 넓고 좁은 창을 점검했습니다. 최신 ZIP의 실제 Windows와 화면 읽기 프로그램 검증은 남아 있습니다. ARM64는 동등성 검증 범위에서 제외했습니다.
-- 일부 신호교차로의 분리녹색·초기대기·적색 우회전 조합에서 편람 기준 기본 분석과 KHCS 베타의 지체 또는 LOS가 달랐습니다. 기본 분석과 비교 모드는 구분해 검증합니다.
-- 후속 UI 작업에서는 계산식, 편람 기준값, 파일 형식, 단축키와 입력·저장·열기 동작을 보존합니다. 결과는 요약과 표 중심으로 유지합니다.
+- 신호교차로의 일반 3·4지는 제8장 기본 산정식과 편람 예제를 기준으로 회귀 확인합니다. 5·6지의 사용자 지정 양방향 보호현시와 단일 좌·우 공용차로의 적용 근거, 입력 가정과 남은 실측 확인은 [최종 대조 기록](docs/SIGNAL-VERIFICATION.md)에 있습니다.
+- 실제 Windows PC의 고배율, 기존판에서의 업데이트·재시작, Microsoft Excel 인쇄 미리보기는 [현재 상태의 남은 확인](docs/PROJECT-STATUS.md#남은-확인)에 기록합니다.
diff --git a/docs/PROJECT-STATUS.md b/docs/PROJECT-STATUS.md
index f119dbe4..fb5628c1 100644
--- a/docs/PROJECT-STATUS.md
+++ b/docs/PROJECT-STATUS.md
@@ -1,6 +1,6 @@
 # KHCA 2026 현재 상태

-2026년 12월 1일 기준. 소스의 기준 커밋은 Windows x64 베타 인계본을 가져온 `f5698ed`입니다. 최신 작업은 저장소의 `main`과 작업 PR을 함께 확인합니다.
+2026년 12월 3일 기준 최신 공개 시험판은 [`v0.1.0-beta.20`](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.20)입니다. 검토 기준은 PR #25 병합 커밋 `71e10bd`이며, 최신 작업은 `main`과 작업 PR에서 확인합니다. [공동 작업 인계](../HANDOFF.md)

 ## 구현 및 검증

@@ -15,7 +15,8 @@
 | KHCS 비교 범위 | 일부 신호교차로 분리녹색·초기대기·적색 우회전 조합에서 편람 기준 기본 분석과 KHCS 베타의 지체 또는 LOS 차이가 기록돼 있습니다. ARM64는 동등성 검증 범위에서 제외했습니다. |
 | 삽도 | 기타시설 삽도(`Desktop2026/Shared/FacilityDiagram.cs`)와 입력표 간 연동을 유지합니다. 2013판 재현 앱(`dotnet/Desktop`)은 저작권 점검에 따라 삭제했습니다. |
 | 신호교차로 평면도 | 8방위 교차로 도면 형상(`Desktop2026/Shared/Drawing/RoadPlanGeometry.cs`)과 클릭 방식을 씁니다(PR #8). 방향·노면표시 대응은 `Desktop2026/Tools/Signal/SignalDrawingMap.cs`에 있습니다. 노면표시 그림은 도로교통법 시행규칙 별표 6 모양으로 직접 작도했습니다(`tools/road-markings`). 도류화 여부와 진출 가속차로 길이는 `.khcm26`의 선택 항목 `drawing`에 저장하며 계산에는 쓰지 않습니다. 기본값과 같으면 저장하지 않아 기존 파일은 그대로 저장됩니다. GitHub Actions Windows 실행기의 캡처로 확인했고, 실제 Windows 확인은 미실행입니다. |
-| 최신 배포 | `v0.1.0-beta.19` Windows x64 시험판은 PR #24의 분석 도구 선택, 접근로 도로명 입력, 차로 구성 카드, 3·4지 현시 탭과 교통량 도면 개선을 담습니다. [릴리스 노트](release-notes/0.1.0-beta.19.md). 이전 `v0.1.0-beta.18` Windows x64 시험판은 PR #23의 5·6지 이동류 자동 맞춤, 우회전 부가차로 표기, 넓은 Excel·PDF 출력 개선을 담습니다. [릴리스 노트](release-notes/0.1.0-beta.18.md). 이전 `v0.1.0-beta.17` Windows x64 시험판은 PR #21의 도구 선택·탐색과 신호교차로 입력 UI 개선, PR #22의 3~6지 신호교차로 분석지 보완을 담습니다. [릴리스 노트](release-notes/0.1.0-beta.17.md). 이전 `v0.1.0-beta.16` Windows x64 시험판은 PR #20의 시작 화면 도구 선택, 5·6지 현시 카드, 교통량 입력 유도선, 접근로 입력과 결과 표시 개선을 담습니다. [릴리스 노트](release-notes/0.1.0-beta.16.md). 이전 `v0.1.0-beta.15` Windows x64 시험판은 PR #19의 5·6지 보호현시 분석, 차로별 이동류와 현시 도면 개선을 담습니다. [릴리스 노트](release-notes/0.1.0-beta.15.md). 이전 `v0.1.0-beta.14` Windows x64 시험판의 소스는 PR #18입니다. 문서 탭·단축키, 신호교차로 6지→5지 편집, 전용 분석지와 고배율 화면 수정이 포함됩니다. 그 전 `v0.1.0-beta.13`(2026-12-01)은 PR #17(신호교차로 작은 수정: 빈 4지 갈래, 특수 입력 행 구분, 차로 띠 색, 이름표·버튼 정렬, 현시 화면 스크롤·주기 표시, 꺼진 입력칸, 교통량 좌·직·우, 애니메이션·결과 CSV 제거)을 `main`에 병합한 뒤 만들었습니다. 그 전 `v0.1.0-beta.12`(2026-12-01). PR #15·#16(분석지 내보내기, 일괄 분석, 특수 입력 체크, 횡단보도 길이와 보행녹색 추정, 새 분석 빈 접근로)을 `main`에 병합한 뒤 `main`에서 만들었습니다. 그 전 `v0.1.0-beta.11`은 PR #16 브랜치에서 만들었습니다. 그 전 `v0.1.0-beta.10`은 PR #12·#13·#14를 `main`에 병합한 뒤 `main`에서 만들었습니다. 릴리스 워크플로(검증·게시·ZIP·SHA-256)가 GitHub Actions에서 통과했고, 실제 Windows 설치·업데이트 확인은 미실행입니다. Windows 실행기에서는 `.gitattributes`(LF 고정, 분석 파일 바이트 보존)가 있어야 `Verification2026`의 공식 파일 문자열 치환 검증이 통과합니다. |
+| 최신 배포 | `v0.1.0-beta.20`은 PR #25의 현시 카드 복구, 우회전 교통량 입력·저장, 정보·경고 아이콘과 업데이트 문구 개선을 담습니다. Windows CI 및 공개 ZIP 무결성을 확인했습니다. [릴리스 노트](release-notes/0.1.0-beta.20.md). 이전 `v0.1.0-beta.19` Windows x64 시험판은 PR #24의 분석 도구 선택, 접근로 도로명 입력, 차로 구성 카드, 3·4지 현시 탭과 교통량 도면 개선을 담습니다. [릴리스 노트](release-notes/0.1.0-beta.19.md). 이전 `v0.1.0-beta.18` Windows x64 시험판은 PR #23의 5·6지 이동류 자동 맞춤, 우회전 부가차로 표기, 넓은 Excel·PDF 출력 개선을 담습니다. [릴리스 노트](release-notes/0.1.0-beta.18.md). 이전 `v0.1.0-beta.17` Windows x64 시험판은 PR #21의 도구 선택·탐색과 신호교차로 입력 UI 개선, PR #22의 3~6지 신호교차로 분석지 보완을 담습니다. [릴리스 노트](release-notes/0.1.0-beta.17.md). 이전 `v0.1.0-beta.16` Windows x64 시험판은 PR #20의 시작 화면 도구 선택, 5·6지 현시 카드, 교통량 입력 유도선, 접근로 입력과 결과 표시 개선을 담습니다. [릴리스 노트](release-notes/0.1.0-beta.16.md). 이전 `v0.1.0-beta.15` Windows x64 시험판은 PR #19의 5·6지 보호현시 분석, 차로별 이동류와 현시 도면 개선을 담습니다. [릴리스 노트](release-notes/0.1.0-beta.15.md). 이전 `v0.1.0-beta.14` Windows x64 시험판의 소스는 PR #18입니다. 문서 탭·단축키, 신호교차로 6지→5지 편집, 전용 분석지와 고배율 화면 수정이 포함됩니다. 그 전 `v0.1.0-beta.13`(2026-12-01)은 PR #17(신호교차로 작은 수정: 빈 4지 갈래, 특수 입력 행 구분, 차로 띠 색, 이름표·버튼 정렬, 현시 화면 스크롤·주기 표시, 꺼진 입력칸, 교통량 좌·직·우, 애니메이션·결과 CSV 제거)을 `main`에 병합한 뒤 만들었습니다. 그 전 `v0.1.0-beta.12`(2026-12-01). PR #15·#16(분석지 내보내기, 일괄 분석, 특수 입력 체크, 횡단보도 길이와 보행녹색 추정, 새 분석 빈 접근로)을 `main`에 병합한 뒤 `main`에서 만들었습니다. 그 전 `v0.1.0-beta.11`은 PR #16 브랜치에서 만들었습니다. 그 전 `v0.1.0-beta.10`은 PR #12·#13·#14를 `main`에 병합한 뒤 `main`에서 만들었습니다. 릴리스 워크플로(검증·게시·ZIP·SHA-256)가 GitHub Actions에서 통과했고, 실제 Windows 설치·업데이트 확인은 미실행입니다. Windows 실행기에서는 `.gitattributes`(LF 고정, 분석 파일 바이트 보존)가 있어야 `Verification2026`의 공식 파일 문자열 치환 검증이 통과합니다. |
+| 신호교차로 편람 대조 | 일반 3·4지 운영분석은 제8장 기본 산정식과 편람 예제 1~3을 대조했습니다. 5·6지 양방향 보호현시는 기본 산정식을 적용한 확장으로, 합성 입력의 독립 계산과 파일 왕복을 검증했습니다. 적용 범위, 실무 입력값과 남은 현장 검증은 [최종 대조 기록](SIGNAL-VERIFICATION.md)에 있습니다. |
 | 신호교차로 현시 입력 | 2013 현시 입력 방식(현시 드롭다운, 전체 현시 카드, 진입→진출 이동표)을 2026 현시 표에 연결했습니다(PR #10). 계산식과 파일 형식은 그대로입니다. GitHub Actions Windows 실행기의 확인 모드(`--check-signal-phases`)로 확인했고, 실제 Windows 확인은 미실행입니다. |
 | 저작권 점검 | 2026-11-30 점검. 디컴파일 흔적이 있는 2013 계산 코드와 이를 쓰던 앱·검증·Python 도구, KHCS 베타 내부 호출 코드를 삭제했고, 노면표시 그림을 직접 작도한 그림으로 바꿨습니다. 배포 폴더에 제3자 고지와 글꼴 라이선스를 넣습니다. 배포 앱 화면의 KHCS 베타 비교 코드를 지웠고(엔진 분기는 검증용으로 남음), 공개 저장소 과거 기록 정리는 계정 소유자 작업이 필요합니다. [저작권 점검](COPYRIGHT-REVIEW.md) |
 | 배포 폴더 | .NET 런타임 위성 리소스를 한국어만 넣어(`SatelliteResourceLanguages=ko`) beta.9 기준 464개 파일 중 약 200개(15 MB)를 줄입니다. `signal-phases` CI가 배포와 같은 설정으로 게시한 폴더에서 앱을 실행해 확인합니다. |
diff --git a/docs/SIGNAL-VERIFICATION.md b/docs/SIGNAL-VERIFICATION.md
index 13951544..07fb0e74 100644
--- a/docs/SIGNAL-VERIFICATION.md
+++ b/docs/SIGNAL-VERIFICATION.md
@@ -1,4 +1,53 @@
-# 신호교차로 분석 가능 여부 검증 (2026-11-30)
+# 신호교차로 편람 대조와 배포 검증
+
+## 최종 대조 · 2026-12-03
+
+대상은 [`v0.1.0-beta.20`](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.20)의 기본 분석 엔진입니다. 사용자가 제공한 2026 도로용량편람 제8장을 소스, 편람 예제, 합성 입력의 독립 계산과 대조했습니다. 일반 3·4지 운영분석과 개선안 비교는 이 버전의 검증된 적용 범위입니다.
+
+### 산정 근거와 검증 결과
+
+| 범위 | 확인한 근거와 결과 |
+| --- | --- |
+| 교통량 보정 | 식 8-53~8-55의 PHF와 중차량 승용차환산계수 1.8을 적용합니다. 승용차·화물차·버스로 입력하며 화물차와 버스에는 같은 환산계수를 적용합니다. |
+| 유효진입신호와 용량 | 식 8-2~8-4 및 표 8-4의 산정식에 따라 유효진입신호시간과 주기의 비율을 사용합니다. 출발손실 2.3초, 진입연장 2.0초, 분석기간 0.25시간이 기본값입니다. |
+| 지체와 LOS | 식 8-5~8-7, 표 8-6·8-7, §3.4.5.5의 균일·증분·대기행렬 지체와 수요 가중 평균, 표 8-3의 등급을 확인했습니다. 아래 합성 3·4지에서는 초기대기 없음, 기간 중 해소, 기간 말 지속, 과포화 조건의 계산값이 일치했습니다. |
+| 편람 예제 1·2 | 교차로 평균접근지체는 예제 1 편람 84.8초/대 대 프로그램 84.860998초/대(차이 약 0.061초/대, 둘 다 LOS E), 예제 2 편람 30.4초/대 대 프로그램 30.398353초/대(둘 다 LOS C)입니다. |
+| 편람 예제 3 | 북향 기존안→개선안의 지체는 편람 71.1→38.1초/대, 프로그램 71.14274→38.12678초/대로 검증 허용오차 내입니다. |
+| 5·6지 양방향 보호현시 | 대향 직진·보호좌회전의 비상충 조합에 제8장 기본 산정식을 적용한 확장입니다. 합성 예제에서 주기, 유효녹색, 용량, 지체, LOS를 독립 계산과 대조하고 상충 오류와 자체 파일의 저장·재열기를 확인했습니다. 사용자 지정 양방향 현시는 `.khcm26`에 저장합니다. |
+| 3·4지 단일 좌·우 공용차로 | 제8장에 별도 산정 절차가 없어 좌·직·우 공용차로 식에 직진 0대를 넣는 확장입니다. 지원 조건은 접근로 1차로와 직진 수요 0대이며 결과 화면에 확장 적용을 표시합니다. |
+
+[Windows 수치·파일 왕복 및 입력 경계 78건](https://github.com/OutsiderStudent/khca-2026/actions/runs/47050512056) · [Windows 현시 입력·분석지 확인](https://github.com/OutsiderStudent/khca-2026/actions/runs/47049599127)
+
+### 합성 3·4지 독립 계산 재현
+
+3지는 아래 첫 세 접근로, 4지는 네 접근로를 모두 사용합니다. 접근로마다 직진 전용 1차로를 두고 북향→남향→동향→서향 순서로 한 접근로씩 직진합니다. 현시당 황색 3초, 전적색 1초를 적용합니다. 전용 우회전, 연동 도착률 및 상류 포화도는 이 사례에서 지정하지 않습니다. 후자는 식 8-7에서 해당 접근로 포화도(최대 1)로 대체합니다.
+
+| 접근로 | 승용차 / 화물차 / 버스 (대/시) | PHF | 경사 (%) | 폭 (m) | 초기대기 (승용차 환산 대) | 녹색 (초) |
+| --- | --- | --- | --- | --- | --- | --- |
+| 북향 | 260 / 20 / 5 | 0.91 | 0 | 3.0 | 0 | 24 |
+| 남향 | 230 / 12 / 8 | 0.88 | 2 | 2.9 | 4 | 31 |
+| 동향 | 610 / 10 / 0 | 0.94 | -2 | 3.2 | 8 | 19 |
+| 서향 | 275 / 15 / 5 | 0.90 | 3 | 2.8 | 70 | 28 |
+
+제8장 식 8-2~8-7, 8-53~8-55와 표 8-6·8-7로 접근로별 결과를 계산하고 승용차환산 첨두 수요로 평균을 구합니다. 일반 .NET 8 환경의 배포 소스 계산 엔진과 별도로 작성한 식을 대조했으며, 용량·시간·지체는 절대 또는 상대 허용오차 범위 내에서 일치했습니다.
+
+| 방식 | 주기 (초) | 북향 / 남향 / 동향 / 서향 지체 (초/대) | 교차로 평균접근지체 (초/대) | LOS |
+| --- | --- | --- | --- | --- |
+| 3지 | 86 | 29.566427 / 22.900041 / 272.315377 / 해당 없음 | 152.246711 | F |
+| 4지 | 118 | 51.268902 / 42.259193 / 544.562959 / 475.280737 | 337.965596 | FF |
+
+저장소 검증은 루트에서 `dotnet run --project dotnet/Verification2026/Verification2026.csproj -c Release`를 실행합니다. 5·6지 양방향 수계산 사례는 [SignalMultilegProtectedChecks.cs](../dotnet/Verification2026/Checks/Signal/SignalMultilegProtectedChecks.cs), 현시 입력과 Excel·PDF 확인 명령은 [signal-phases.yml](../.github/workflows/signal-phases.yml)에 있습니다.
+
+### 실무 조건과 추가 검증
+
+- 조사한 PHF, 방향별·차종별 회전교통량, 접근로별 차로 수와 진행방향, 실제 신호시간과 허용 이동을 입력합니다. 5·6지는 조사한 진입→진출 교통량과 실제 허용 이동이 도면의 연결과 일치하는지 확인합니다.
+- 차로폭 3.0m와 초기대기 0대는 현장 조건에 맞으면 기본값을 사용합니다. 좁은 차로나 분석기간 시작 시 남은 대기행렬의 영향이 있으면 조사값을 반영합니다. 적색 우회전 등에 보행신호가 영향을 주면 조사 신호시간을 사용합니다. 횡단보도 길이와 보행속도로 계산한 시간은 추정치입니다.
+- 5·6지 보호현시의 현장 관측 지체 대조는 미실행입니다. 이어서 검증할 때는 동일 분석시간대의 실제 현시·진입→진출 교통량·차로 구성과 접근로별 관측 지체를 준비하고, 유효녹색·차로군 용량·평균접근지체·LOS를 비교합니다.
+- Windows CI에서 Excel·PDF 분석지의 구조와 상태 표기를 확인했습니다. 기관 PC의 Microsoft Excel 인쇄 미리보기, 실제 Windows 125·150% 배율, 기존 베타에서 내려받아 업데이트·재시작하는 점검은 미실행입니다. KHCS 비교 수치와 산정 근거는 아래 비교 기록을 참고합니다.
+
+## 최초 검증 기록 · 2026-11-30
+
+이하 표는 최초 점검 당시의 상태를 보존합니다. 분석기간과 상류 포화도 등 당시의 제한 중 후속 변경은 아래 ‘반영한 결정과 수정’에 있습니다.

 2026 도로용량편람 제8장 신호교차로를 이 프로그램으로 실제 분석할 수 있는지, 입력 조건과 제한이 어떻게 처리되는지 확인한 기록입니다. 확인 환경은 GitHub Actions `windows-latest`(100% DPI)이며, 사용자 PC에서는 아직 확인하지 않았습니다. 같은 날 사용자가 제공한 2026 도로용량편람 원문(PDF, 845쪽)의 제8장과 대조했습니다(아래 "편람 원문 대조").

````
