# KHCA 2026 공동 작업 인계

[AGENTS.md](AGENTS.md)의 공동 규칙을 따르고, [현재 상태](docs/PROJECT-STATUS.md)와 해당 PR에서 사용자가 결정한 범위와 검증 결과를 확인합니다. Claude의 진입점인 [CLAUDE.md](CLAUDE.md)도 같은 문서를 참조합니다.

## 다음 작업 시작

1. 저장소 `OutsiderStudent/khca-2026`를 엽니다. 루트에서 `git status --short --branch`, `git fetch origin main --tags`, `git log -5 --oneline origin/main`, `gh pr list`로 최신 작업을 확인합니다. 환경마다 로컬 경로가 달라질 수 있습니다.
2. 진행 중인 작업을 이어받으면 그 PR의 브랜치와 마지막 커밋을 기준으로 작업합니다. 새 요청은 최신 `origin/main`에서 작업 브랜치를 시작합니다.
3. 작업을 넘길 때 PR에 사용자 결정, 변경한 코드 또는 문서, 재현 입력과 명령, 실행 환경과 결과 링크, 다음 확인 항목을 기록합니다. 결과가 실제 Windows인지, Windows CI인지, Wine인지 명시합니다.

## 배포 기준점

2026-12-03 신호교차로 검토 대상은 [`v0.1.0-beta.20` Windows x64 사전 배포](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.20)입니다. [PR #25](https://github.com/OutsiderStudent/khca-2026/pull/25)를 병합한 커밋 `71e10bd0be83c7cc1149107345dcda1c17c78192`에 태그를 달았습니다. [릴리스 워크플로](https://github.com/OutsiderStudent/khca-2026/actions/runs/47050512056)에서 Windows 자체 포함 게시를 마쳤으며, 공개 ZIP 재다운로드 후 SHA-256, 전체 항목 CRC, 실행파일의 x64 형식과 버전을 확인했습니다.

- 파일명 `KHCA-2026-0.1.0-beta.20-win-x64.zip`
- SHA-256 `d8eb878a9a30da18bf57e44a873da104c19e8cda88156b3a6ae645cac3853b61`
- [릴리스 노트](docs/release-notes/0.1.0-beta.20.md) · [GitHub 배포 절차](docs/RELEASING.md) · [제8장 최종 대조와 재현 입력](docs/SIGNAL-VERIFICATION.md)

### beta.20 변경을 다시 확인할 때

- 새 3·4지 분석의 ‘현시 시간·이동’ 탭을 800px·1024px 작업창에서 열고 카드의 녹색시간을 편집합니다. `SignalWindow.BuildPhases`에서 숨은 데이터 그리드를 채움 도킹으로 두면 `AutoHideScroll`이 붙인 스크롤 패널이 카드를 덮을 수 있습니다.
- 우회전 차로가 없는 접근로에 승용차·화물차·버스 우회전 교통량을 입력하고 자체 파일에 저장한 뒤 다시 엽니다. 분석 실행 시 대응 차로가 없으면 해당 접근로를 안내합니다. `SignalWindow.Directions.cs`와 `SignalWindow.cs`에서 편집, 저장, 실행 검사를 찾을 수 있습니다.
- 업데이트 알림 제목은 ‘새 업데이트가 있습니다.’입니다. 정보와 경고 기호의 점·막대는 공통 대화상자에서 그립니다. [Windows 현시·저장·업데이트 제목 점검](https://github.com/OutsiderStudent/khca-2026/actions/runs/47049599127)

2026-11-29의 수동 ZIP 재패키징 기록은 최초 인계 시점의 [이전 문서](https://github.com/OutsiderStudent/khca-2026/blob/v0.1.0-beta.20/HANDOFF.md)에 있습니다.

## 코드와 검증 자료

| 위치 | 내용 |
| --- | --- |
| `dotnet/Edition2026/Signal/` | 신호교차로 계산, 검증 조건, 자체 파일 및 KHCS 교환 |
| `dotnet/Desktop2026/Tools/Signal/` | WinForms 입력, 도면, Excel·PDF 분석지 조립 |
| `dotnet/Desktop2026/Checks/SignalPhaseCheck.cs` | 편집, 작업창, 저장·재열기, 출력 검증 |
| `dotnet/Verification2026/Checks/Signal/`, `dotnet/Verification2026/Fixtures/` | 수치 검증과 공개 재현 입력 |
| `design-references/` | UI 이식 기준과 원본 HTML |

## 소스에서 새 Windows x64 배포 폴더 만들기

.NET SDK 8.0.428에서 실행을 확인한 재생성 명령입니다. 프로젝트 루트에서 실행합니다. 첫 복원에는 필요한 런타임 팩을 받을 수 있는 NuGet 접근이 필요합니다.

```text
dotnet restore dotnet/Desktop2026/Desktop2026.csproj -r win-x64 -p:SelfContained=true -p:RuntimeFrameworkVersion=8.0.34
dotnet build dotnet/Desktop2026/Desktop2026.csproj -c Release -r win-x64 --no-restore
dotnet publish dotnet/Desktop2026/Desktop2026.csproj -c Release -r win-x64 --self-contained true --no-restore -p:RuntimeFrameworkVersion=8.0.34 --output artifacts/publish-win-x64
```

Bash에서는 `bash scripts/build-release.sh`로 같은 명령을 실행합니다. 첫 인자로 출력 경로를 지정할 수 있습니다. Windows PowerShell에서는 위 세 줄을 그대로 실행할 수 있습니다. 배포 ZIP에는 게시 폴더의 모든 파일을 함께 넣습니다. 압축을 풀고 `KHCA-2026.exe`를 실행합니다.

## 수치 및 파일 왕복 검증

```text
dotnet run --project dotnet/Verification2026/Verification2026.csproj -c Release
```

일부 자체 프로젝트와 KHCS 교환용 분석 파일을 보관하려면 빈 출력 폴더를 지정합니다. 검증 코드가 동일한 이름의 파일을 덮어쓸 수 있습니다.

```text
dotnet run --project dotnet/Verification2026/Verification2026.csproj -c Release -- artifacts/verification-exports
```

## 작업 재개 시 확인할 항목

- 신호교차로의 일반 3·4지는 제8장 기본 산정식과 편람 예제를 기준으로 회귀 확인합니다. 5·6지의 사용자 지정 양방향 보호현시와 단일 좌·우 공용차로의 적용 근거, 입력 가정과 남은 실측 확인은 [최종 대조 기록](docs/SIGNAL-VERIFICATION.md)에 있습니다.
- 실제 Windows PC의 고배율, 기존판에서의 업데이트·재시작, Microsoft Excel 인쇄 미리보기는 [현재 상태의 남은 확인](docs/PROJECT-STATUS.md#남은-확인)에 기록합니다.
