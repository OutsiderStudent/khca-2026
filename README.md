# KHCA 2026

KHCA 2026(Korea Highway Capacity Analyzer)은 2026 도로용량편람 기반의 Windows 교통시설 분석 프로그램입니다. C#과 .NET 8 WinForms를 사용하며 현재 배포 대상은 Windows x64입니다.

- 최신 정식판: **[v1.1.0](https://github.com/OutsiderStudent/khca-2026/releases/tag/v1.1.0)** (Windows x64, 14개 분석 도구 모두 검증 완료 · CI 필수)

## AI·기여자 빠른 시작

| 문서 | 용도 |
| --- | --- |
| [AGENTS.md](AGENTS.md) | 모든 AI와 기여자의 공통 작업 규칙(단일 기준) |
| [CLAUDE.md](CLAUDE.md) | Claude Code 진입 안내 (`@AGENTS.md`) |
| [GEMINI.md](GEMINI.md) | Gemini 진입 안내 |
| [.github/copilot-instructions.md](.github/copilot-instructions.md) | GitHub Copilot·ChatGPT 작업 지침 |
| [docs/AI-GUIDE.md](docs/AI-GUIDE.md) | 코드 구조, 14개 도구 매핑, 검증 명령, CI 차단 규칙 요약 |
| [docs/PROJECT-STATUS.md](docs/PROJECT-STATUS.md) | 최신 배포, 도구별 검증 현황, 남은 확인 |
| [docs/DECISIONS.md](docs/DECISIONS.md) | 공통·배포·도구별 사용자 결정 |

과거 베타(2026-11-29) 패키징·재현 기록은 [HANDOFF.md](HANDOFF.md), 최신 배포 절차는 [docs/RELEASING.md](docs/RELEASING.md)에 있습니다.

## 저장소 구성

| 경로 | 내용 |
| --- | --- |
| `dotnet/Desktop2026/` | KHCA 2026 데스크톱 앱. `App/`(시작·작업공간·업데이트), `Shared/`(공통 화면·분석표·분석지·도면), `Tools/<분석 도구>/`(도구별 화면), `Checks/`(CI 확인 모드) |
| `dotnet/Edition2026/` | 계산 엔진과 분석 파일 처리. `Common/`, `SectionTable/`, `FacilityTable/`, 분석 도구별 폴더 |
| `dotnet/Verification2026/` | 편람 예제, 수치와 파일 왕복 검증. `Checks/<분석 도구>/` (기본 전체 출력 1,726줄) |
| `dotnet/ReportAudit2026/` | Excel·PDF 분석지 대조 및 `--khcs-roundtrip` 검사 |
| `docs/` | 현재 상태, AI 작업 안내, 도구별 안내(`tools/`), 사용자 결정(`decisions/`), 보관소(`archive/`) |
| `scripts/` | 저장소 위생 검사, 패키징, 설치·업데이트 검증, 분석지 대조 스크립트 |
| `tools/road-markings/` | 노면표시 그림 작도 스크립트 |
| `design-references/` | UI 디자인 HTML 원본과 이식 기준 |
| `samples/windows-beta/` | 분석 파일 저장·열기 검증 샘플 |

## 기본 검증·빌드

```sh
python3 scripts/check-repository-hygiene.py
dotnet run --project dotnet/Verification2026 -c Release -- --only <도구키>
dotnet run --project dotnet/Verification2026 -c Release
dotnet build dotnet/Desktop2026/Desktop2026.csproj -c Release
```

제3자 구성요소 고지는 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt), 저작권 점검 기록은 [docs/COPYRIGHT-REVIEW.md](docs/COPYRIGHT-REVIEW.md)에 있습니다.
