# KHCA 2026 Claude 인계

> 과거 베타(2026-11-29) 인계·재현 기록입니다. 현재 작업 규칙은 [AGENTS.md](AGENTS.md), 코드·검증 안내는 [docs/AI-GUIDE.md](docs/AI-GUIDE.md), 최신 배포 절차는 [docs/RELEASING.md](docs/RELEASING.md)를 따릅니다.

기존 프로젝트 루트는 `/workspace/khcm`입니다. 인계 ZIP을 푼 뒤에는 `dotnet/Desktop2026`이 보이는 폴더를 루트로 엽니다. 당시 원본 경로는 Git 저장소로 인식되지 않았습니다. 인계 ZIP을 기준으로 만든 이 저장소의 첫 커밋은 `f5698ed`입니다. 공동 작업 규칙은 [AGENTS.md](AGENTS.md), 최신 검증 상태는 [현재 상태](docs/PROJECT-STATUS.md)를 확인합니다.

## 구성

- beta.60 후보는 새 자체 파일에 `.khca26`을 사용합니다. 아래의 `.khcm26`은 이전 버전 호환을 확인하는 기록입니다.

- `dotnet/`에 2013·2026 데스크톱 앱, 계산 엔진, 파일 처리, 검증 프로젝트와 회귀 검증 데이터를 포함했습니다.
- `design-references/`에 원본 HTML 2개를 넣었습니다. `los-program-layout-reference.html`의 상단 주석과 `design-spec`부터 확인합니다.
- `samples/windows-beta/`에는 Windows 베타 검증에 쓰던 `.khcs` 14개와 `corridor.khca26` 1개가 있습니다. 신호교차로의 추가 예제와 예상 결과는 `dotnet/Verification2026/Fixtures/`에 있습니다.
- `docs/archive/review-2026/`에는 검증 코드, 문서와 프로젝트용 픽스처를 포함했습니다. 원본 실행 로그와 별도로 수집한 `review-2026/evidence/`는 기존 작업 공간에 있습니다.
- `bin/`, `obj/`, `publish/` 폴더는 ZIP에서 제외했습니다.

## 최신 베타를 실제로 만든 방법

최신 Windows x64 배포본은 `KHCA-2026-beta-win-x64-navigation.zip`입니다. 2026년 11월 29일 배포했으며, SHA-256은 `9fde01fd65a7f03720bea8f0cf8872166a69935ec9d789f1acd3a51487710b92`입니다. 마지막 변경은 분석 도구 그룹과 실행 버튼·결과 카드의 그림자입니다.

기존 복원 결과를 사용해 아래 명령으로 빌드했습니다.

```bash
cd /workspace/khcm/dotnet/Desktop2026
DOTNET_CLI_HOME=/tmp/khcm-dotnet-cli DOTNET_NOLOGO=1 /tmp/khcm-dotnet/dotnet build -c Release -r win-x64 --no-restore
```

이전 `KHCA-2026-beta-win-x64-layout.zip`에서 `KHCA-2026.dll`과 `KHCA-2026.pdb`만 교체했습니다. `Edition2026.dll`의 바이트가 동일한지 확인하고 새 ZIP의 CRC를 검사했습니다. 최신 배포 단계에는 별도의 `dotnet publish` 실행이 없었습니다. 아래 인계용 스크립트로 당시 인라인 Python 작업을 재현할 수 있습니다.

```bash
python3 scripts/repack-beta.py KHCA-2026-beta-win-x64-layout.zip KHCA-2026-beta-win-x64-navigation.zip
```

배포본에서 .NET 및 Windows Desktop Runtime 8.0.34 포함을 확인했습니다. 최초 런타임 패키지를 만들 때 사용한 전체 `dotnet publish` 명령은 확인 가능한 기록에 남아 있지 않습니다.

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

## 남은 항목

- 최신 UI는 Wine에서 14개 분석 화면 전환과 넓고 좁은 창을 점검했습니다. 최신 ZIP의 실제 Windows와 화면 읽기 프로그램 검증은 남아 있습니다. ARM64는 동등성 검증 범위에서 제외했습니다.
- 일부 신호교차로의 분리녹색·초기대기·적색 우회전 조합에서 편람 기준 기본 분석과 KHCS 베타의 지체 또는 LOS가 달랐습니다. 기본 분석과 비교 모드는 구분해 검증합니다.
- 후속 UI 작업에서는 계산식, 편람 기준값, 파일 형식, 단축키와 입력·저장·열기 동작을 보존합니다. 결과는 요약과 표 중심으로 유지합니다.
