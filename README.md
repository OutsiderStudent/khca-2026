# KHCA 2026

KHCA 2026(Korea Highway Capacity Analyzer)은 2026 도로용량편람 기반의 Windows 교통시설 분석 프로그램입니다. C#과 .NET 8 WinForms를 사용하며 현재 배포 대상은 Windows x64입니다.

Codex와 Claude의 공동 작업 규칙은 [AGENTS.md](AGENTS.md), 검증 현황과 남은 작업은 [현재 상태](docs/PROJECT-STATUS.md)에 있습니다. 빌드·배포 명령은 [HANDOFF.md](HANDOFF.md)에서 확인합니다.

| 경로 | 내용 |
| --- | --- |
| `dotnet/Desktop2026/` | KHCA 2026 데스크톱 앱 |
| `dotnet/Edition2026/` | 계산 엔진과 분석 파일 처리 |
| `dotnet/Verification2026/` | 편람 예제, 수치와 파일 왕복 검증 |
| `dotnet/Desktop/` | KHCM 2013 앱과 원본 삽도 |
| `design-references/` | UI 디자인 HTML 원본 |
| `samples/windows-beta/` | 분석 파일 저장·열기 검증 샘플 |
