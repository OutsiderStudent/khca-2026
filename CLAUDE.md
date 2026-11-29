# KHCA 2026 작업 안내

- 먼저 [HANDOFF.md](HANDOFF.md)에서 빌드, 검증, 배포 방법과 알려진 차이를 확인합니다.
- UI 변경은 `dotnet/Desktop2026/`의 WinForms 구성과 기존 공통 테마를 사용합니다. `design-references/los-program-layout-reference.html` 상단 주석과 `design-spec`을 먼저 읽습니다.
- UI 작업에서는 계산식, 편람 기준값, 분석 파일 형식, 입력 연동과 저장·열기 동작을 보존합니다. 결과는 요약과 표를 사용합니다.
- 계산의 근거는 2026 도로용량편람입니다. KHCS 베타 비교 결과와 편람 기준 기본 분석 결과는 각각의 기준으로 확인합니다.
- 변경 후 `dotnet run --project dotnet/Verification2026/Verification2026.csproj -c Release`로 수치·파일 왕복을 검증합니다. UI 변경은 넓고 좁은 창, 키보드 사용, 모션 줄이기 설정과 관련 입력 연동을 확인합니다. 실제 확인한 범위를 PR에 적습니다.
- 변경은 작업 브랜치에서 커밋하고 PR로 검토합니다.
