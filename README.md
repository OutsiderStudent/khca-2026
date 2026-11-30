# KHCA 2026

KHCA 2026(Korea Highway Capacity Analyzer)은 2026 도로용량편람 기반의 Windows 교통시설 분석 프로그램입니다. C#과 .NET 8 WinForms를 사용하며 현재 배포 대상은 Windows x64입니다.

Codex와 Claude의 공동 작업 규칙은 [AGENTS.md](AGENTS.md), 검증 현황과 남은 작업은 [현재 상태](docs/PROJECT-STATUS.md)에 있습니다. 빌드·배포 명령은 [HANDOFF.md](HANDOFF.md)에서 확인합니다.

| 경로 | 내용 |
| --- | --- |
| `dotnet/Desktop2026/` | KHCA 2026 데스크톱 앱. `App/`(시작·작업공간·업데이트), `Shared/`(공통 화면·도면), `Tools/<분석 도구>/`(도구별 화면), `Checks/`(CI 확인 모드) |
| `dotnet/Edition2026/` | 계산 엔진과 분석 파일 처리. `Common/`과 분석 도구별 폴더 |
| `dotnet/Verification2026/` | 편람 예제, 수치와 파일 왕복 검증. `Checks/<분석 도구>/` |
| `tools/road-markings/` | 노면표시 그림 작도 스크립트 |
| `design-references/` | UI 디자인 HTML 원본 |
| `samples/windows-beta/` | 분석 파일 저장·열기 검증 샘플 |

제3자 구성요소 고지는 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt), 저작권 점검 기록은 [docs/COPYRIGHT-REVIEW.md](docs/COPYRIGHT-REVIEW.md)에 있습니다.
