# KHCA 2026 AI 작업 안내

Codex(ChatGPT), Claude, Gemini, GitHub Copilot 등 **어느 AI에서 세션을 시작해도** 저장소 구조·규칙·현재 상태·검증 명령·CI 차단 규칙을 바로 파악해 수정·검토·실행할 수 있도록 정리한 문서입니다.

- 공동 작업 규칙(단일 기준): [AGENTS.md](../AGENTS.md)
- 현재 배포·도구 상태: [PROJECT-STATUS.md](PROJECT-STATUS.md)
- 과거 베타 인계·재현 기록: [HANDOFF.md](../HANDOFF.md)

## 1. 세션 시작 체크리스트 (3단계)

1. [AGENTS.md](../AGENTS.md) → [PROJECT-STATUS.md](PROJECT-STATUS.md)를 읽고 작업 규칙과 현재 버전을 확인한다.
2. 이 문서(`docs/AI-GUIDE.md`)로 코드 구조, 도구 매핑, 검증 명령, CI 함정을 확인한다.
3. 작업 대상 도구의 `docs/tools/<도구>.md`, `docs/decisions/<도구>.md`, [공통 결정](decisions/common.md)을 읽는다. `dotnet/Desktop2026/App/`, `Shared/`는 수정이 필요할 때만 읽는다.

## 2. 역할 모드

기본 협업은 **Claude(지시·검토·디자인·CI 분석)** 와 **Codex(구현·PR·병합·배포)** 분담이며, 사용량 제한 등으로 한쪽이 작업하지 못할 때 Gemini 등 다른 AI가 해당 역할을 대행한다.

| 모드 | 절차 |
| --- | --- |
| 구현 | `git fetch origin main --depth=50` → 작업 브랜치(`codex/`, `claude/`, `gemini/`) 생성 → 최소 범위 수정 → 로컬 검증 1회 → `python3 scripts/check-repository-hygiene.py` → [PR 템플릿](../.github/pull_request_template.md) 형식(`변경 / 검증 (실행·미실행) / 남은 일 / 사용자 결정 반영 / 문서 위치`)으로 PR 작성·푸시 후 CI를 기다리지 않고 종료 |
| 검토·CI 분석 | `gh pr view <번호>`, `gh pr diff <번호>`, `gh pr checks <번호>`, `gh run view <run-id> --log-failed`, 필요 시 `gh run download <run-id> -D /tmp/ci-artifacts`로 Windows 화면 캡처와 로그를 확인. 실패는 **검사 결함**(수정 후 재확인) / **프로그램 결함**(재현·영향 기록) / **사양 판단**(사용자 확인 요청)으로 분류 |
| 배포 | **사용자가 지시할 때만** 실행한다. 절차·체크리스트는 [RELEASING.md](RELEASING.md)를 따른다. 공개된 릴리스·자산·태그는 수정·삭제·이동하지 않는다 |

## 3. 코드 아키텍처와 14개 도구 화면 유형

솔루션은 4개의 .NET 8 프로젝트로 구성된다.

| 프로젝트 경로 | 대상 프레임워크 | 역할 |
| --- | --- | --- |
| `dotnet/Desktop2026/` | `net8.0-windows` (`KHCA-2026.exe`) | 데스크톱 앱. `App/`(시작·작업공간·업데이트), `Shared/`(`AnalysisTable/`, `SectionTable/`, `FacilityTable/`, `Sheets/`, `Drawing/`, `Lanes/`), `Tools/<도구>/`, `Checks/`(CI 확인 모드) |
| `dotnet/Edition2026/` | `net8.0` | 계산 엔진과 분석 파일 입출력. `Common/`(`ResultNumber.cs` 등), `SectionTable/`, `FacilityTable/`, `<도구>/` |
| `dotnet/Verification2026/` | `net8.0` (Linux·Windows 공용) | 편람 예제·수치·파일 왕복 검증. 전체 기본 실행 출력은 1,726줄 |
| `dotnet/ReportAudit2026/` | `net8.0` | Excel·PDF 분석지 대조 및 `--khcs-roundtrip` 검사 |

14개 분석 도구의 화면 구현 유형은 4가지로 나뉜다.

| 화면 유형 | 개수 | 도구 |
| --- | ---: | --- |
| 교차로 도면·전용 입력 | 3 | 신호교차로(`Signal`), 비신호교차로(`Unsignalized`), 회전교차로(`Roundabout`) |
| 구간 분석표 `SectionTableView` | 2 | 고속도로 기본구간(`Highway`), 다차로도로(`Multilane`) |
| 공통 분석표 `FacilityTableHost` / `FacilityTableView` | 8 | 연결로 접속부(`Connector`), 엇갈림구간(`Weaving`), 2차로도로(`TwoLane`), 도시부 간선도로(`Arterial`), 대중교통(`Transit`), 보행자시설(`Pedestrian`), 자전거도로(`Bicycle`), 고속도로 종합분석(`Corridor`: 노선 블록 도면 `CorridorDrawing` + `CorridorBuildDialog` 결합, 엑셀 버튼 없음) |
| 두 신호교차로 연계 `DiamondPairView` + 차로군 직접 입력 | 1 | 연결로–일반도로 결합부(`Diamond`) |

## 4. 14개 도구 마스터 매핑

| 도구명 | 편람 근거 | 코드 폴더 (`Desktop2026/Tools/`, `Edition2026/`) | `--only` 키 | `verified-tools.txt` 키 | 창 클래스 (`--ui-snapshot`) | 안내·결정 문서 |
| --- | --- | --- | --- | --- | --- | --- |
| 신호교차로 | 제8장 | `Signal` | `signal` | `signal` | `SignalWindow` | [안내](tools/signal.md) · [결정](decisions/signal.md) |
| 비신호교차로 | 제10장 | `Unsignalized` | `unsignalized` | `unsignalized` | `UnsignalizedWindow` | [안내](tools/unsignalized.md) · [결정](decisions/unsignalized.md) |
| 회전교차로 | 제11장 | `Roundabout` | `roundabout` | `roundabout` | `RoundaboutWindow` | [안내](tools/roundabout.md) · [결정](decisions/roundabout.md) |
| 고속도로 기본구간 | 제2장 | `Highway` | `highway` | `highway` | `HighwayWindow` | [안내](tools/highway.md) · [결정](decisions/highway.md) |
| 연결로 접속부 | 제3장 | `Connector` | `connector` | `connector` | `ConnectorWindow` | [안내](tools/connector.md) · [결정](decisions/connector.md) |
| 엇갈림구간 | 제4장 | `Weaving` | `weaving` | `weaving` | `WeavingWindow` | [안내](tools/weaving.md) · [결정](decisions/weaving.md) |
| 고속도로 종합분석 | 제5장 | `Corridor` | `corridor` | `corridor` | `CorridorWindow` | [안내](tools/corridor.md) · [결정](decisions/corridor.md) |
| 다차로도로 | 제6장 | `Multilane` | `multilane` | `multilane` | `MultilaneWindow` | [안내](tools/multilane.md) · [결정](decisions/multilane.md) |
| 2차로도로 | 제7장 | `TwoLane` | `two-lane` | `twolane` | `TwoLaneWindow` | [안내](tools/two-lane.md) · [결정](decisions/two-lane.md) |
| 연결로–일반도로 결합부 | 제9장 | `Diamond` | `diamond` | `diamond` | `DiamondWindow` | [안내](tools/diamond.md) · [결정](decisions/diamond.md) |
| 도시부 간선도로 | 제12장 | `Arterial` | `arterial` | `arterial` | `ArterialWindow` | [안내](tools/arterial.md) · [결정](decisions/arterial.md) |
| 보행자시설 | 제13장 | `Pedestrian` | `pedestrian` | `pedestrian` | `PedestrianWindow` | [안내](tools/pedestrian.md) · [결정](decisions/pedestrian.md) |
| 자전거도로 | 제14장 | `Bicycle` | `bicycle` | `bicycle` | `BicycleWindow` | [안내](tools/bicycle.md) · [결정](decisions/bicycle.md) |
| 대중교통 | 제15장 | `Transit` | `transit` | `transit` | `TransitWindow` | [안내](tools/transit.md) · [결정](decisions/transit.md) |

주의 사항:
- **2차로도로 키 불일치**: `--only two-lane`, `docs/tools/two-lane.md`, `docs/decisions/two-lane.md`는 하이픈을 쓰지만, `.github/verified-tools.txt`와 `.github/scripts/review-scope.py`는 `twolane`을 쓴다.
- **고속도로 종합분석 검증 위치**: `Corridor`의 `Verification2026` 검사는 `dotnet/Verification2026/Checks/Highway/`(`HighwayCorridorChecks.cs`, `CorridorTableChecks.cs`)에 있다.
- **검증 상태**: 14개 도구 모두 현재 [.github/verified-tools.txt](../.github/verified-tools.txt)에 `required`로 등록되어 있다.

## 5. CI 자동 차단 규칙과 필수 불변 조건

- **위생 검사 (`scripts/check-repository-hygiene.py`)**
  - `docs/PROJECT-STATUS.md`는 **3,000자 이하**여야 한다(일반 PR에서는 수정하지 않고 배포 PR에서만 갱신).
  - 루트 파일은 `ROOT_FILES` 허용 목록(`.gitattributes`, `.gitignore`, `.rgignore`, `AGENTS.md`, `CLAUDE.md`, `GEMINI.md`, `HANDOFF.md`, `README.md`, `THIRD-PARTY-NOTICES.txt`)에 있는 것만 허용한다.
  - `docs/` 바로 아래 새 `.md` 파일은 [docs/README.md](README.md)에 상대 링크(`[제목](파일명.md)`)로 등록해야 한다.
  - `dotnet/Desktop2026/Tools/` 및 `dotnet/Desktop2026/Shared/Sheets/`에서 `Delay`, `Density`, `EstimatedDensity`, `Saturation`, `Capacity`, `CapacityVehicles`, `VolumeCapacityRatio`에 직접 `.ToString("F1")` 등 반올림 서식을 쓰면 실패한다. 반드시 `ResultNumber`([RESULT-DISPLAY.md](RESULT-DISPLAY.md))를 쓴다.
- **KHCS 베타 비교 호출 금지 (`build.yml`)**
  - `dotnet/Desktop2026/`에서 `CalculateBeta`, `CalculateKhcs`, `BetaComparison`, `CompareKhcsFixedTiming`, `BetaBoundary`, `BetaBasicGeometry`, `BetaUrbanDefaults`, `CanCompareWithBeta`를 호출하면 실패한다.
- **테마·색상**
  - 라이트 4색(퍼플·그린·네이비·블랙)과 다크 1색(회색 바탕+퍼플)을 지원한다. 의미 색(도로·차선·신호등·엑셀 단추 등) 외에는 색을 직접 적지 말고 `DesktopTheme` 또는 `Theme.Tone`을 쓴다. CI(`CheckThemes`)가 도구마다 5종 왕복을 검사한다.
- **파일 확장자**
  - 자체 `.khca26`, 교환 `.khcs`만 지원한다. 이전 `.khcm26` 지원은 2026-12-28 결정으로 종료되었다.
- **모션·접근성**
  - 6종 버튼 반응(누름, 번지는 채움, 탭, 토글, 분석 실행, 차로 수)은 [UI-PATTERNS.md](UI-PATTERNS.md)와 [공통 결정](decisions/common.md)을 따른다. 모션 줄이기(`MotionClock`), 키보드 탐색, 고대비 모드(Windows 시스템 색 유지)를 보존한다.
- **저작권·코드 분리·환경 구분**
  - 타 프로그램 디컴파일 코드, 추출 그림·DB·화면 기록, 편람 PDF·본문을 커밋하지 않는다([COPYRIGHT-REVIEW.md](COPYRIGHT-REVIEW.md)).
  - 수정 파일이 1,500줄을 넘으면 기능별 `partial` 분리를 검토한다.
  - Linux 빌드·Wine 실행·실제 Windows 검증을 구분하고, 실행하지 않은 항목은 `미실행`으로 기록한다.

## 6. 자주 쓰는 명령어

```sh
# 최신 main 동기화 (release-screens는 받지 않음)
git fetch origin main --depth=50

# 저장소 위생 검사 (새 파일은 반드시 git add 뒤 실행)
python3 scripts/check-repository-hygiene.py

# 도구별 수치·파일 왕복 검증 (수정 완료 후 1회)
dotnet run --project dotnet/Verification2026 -c Release -- --only <도구키>

# 전체 수치·파일 왕복 검증 (기본 출력 1,726줄)
dotnet run --project dotnet/Verification2026 -c Release

# 데스크톱 앱 컴파일 확인 (Linux에서도 EnableWindowsTargeting=true로 빌드 가능, 실행·캡처는 Windows 전용)
dotnet build dotnet/Desktop2026/Desktop2026.csproj -c Release

# GitHub PR·CI 확인 (검토·CI 분석 모드)
gh pr list
gh pr view <번호>
gh pr diff <번호>
gh pr checks <번호>
gh run view <run-id> --log-failed
gh run download <run-id> -D /tmp/ci-artifacts
```

## 7. CI 워크플로와 배포 재사용

| 워크플로 | 주요 트리거 | 목적 |
| --- | --- | --- |
| `repository-hygiene.yml` | PR, `main` push, 수동 | `check-repository-hygiene.py` 실행 |
| `build.yml` | PR, `main` push, 수동, 호출 | `review-scope.py` 판별 후 Linux/Windows `Verification2026`, `Desktop2026` 빌드·베타 호출 금지·시작/교차로/툴바 검사 |
| `ui-snapshots.yml` | 앱·도구·공통 경로 PR, 수동, 호출 | Windows 100% DPI 화면 캡처(1440×900, 820×620) |
| `desktop-dpi.yml` | `Desktop2026/**` PR, 수동, 호출 | Windows 실배율 96·120·144 DPI 검사(수동 옵션으로 168·192 DPI) |
| `desktop-performance.yml` | `Desktop2026/**` PR | 144 DPI 도구 전환 성능 측정(SW-04 회귀 방지) |
| `facility-review.yml` | 도구·공통·`Edition2026` PR, 수동 | 도구별 화면·분석지 검토 캡처 |
| `signal-drawings.yml` | 신호·비신호·회전·공통 경로 PR, 수동, 호출 | 교차로 평면도·클릭 선택 검사 |
| `signal-phases.yml` | 신호·공통 경로 PR, 수동, 호출 | 신호 현시 입력·연동 검사 |
| `release.yml` | `v*` 태그 push, 수동 | x64 게시·설치 파일·ZIP·해시·공개 릴리스 생성 |
| `release-screens.yml` | 수동 | 게시된 태그의 DPI 캡처 ZIP 첨부 보조 |
| `desktop-arm64.yml` | 수동·호출(비활성) | 보관 중인 ARM64 진단(필수 검사·배포 제외) |

- **범위 판별 (`.github/scripts/review-scope.py`)**: PR 변경 경로로 `docs` 전용, 단일 도구(`--only`·해당 검사만), 공통 변경(`common=true`, 전체 검사)을 자동 분기한다.
- **배포 검사 재사용 (`.github/scripts/release-reuse.py`)**: `v*` 태그 배포 시 `docs/`와 루트 `.md` 외 변경이 없는 병합 PR에서 모든 단계를 통과한 기록(`build`, `signal-phases`, `signal-drawings`, `ui-snapshots`, `desktop-dpi`)이 있으면 해당 검사를 재사용하고, 확인 불가 시 태그에서 다시 실행한다.
