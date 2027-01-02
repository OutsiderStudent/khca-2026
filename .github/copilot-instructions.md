# KHCA 2026 Copilot·ChatGPT 작업 지침

KHCA 2026은 2026 도로용량편람 기반의 .NET 8 WinForms Windows x64 교통시설 분석 프로그램(14개 분석 도구)입니다.

## 필독 문서

- 공동 작업 규칙(단일 기준): [AGENTS.md](../AGENTS.md)
- 코드 구조·14개 도구 매핑·검증 명령·CI 요약: [docs/AI-GUIDE.md](../docs/AI-GUIDE.md)
- 현재 배포·검증 상태: [docs/PROJECT-STATUS.md](../docs/PROJECT-STATUS.md)
- 사용자 결정: [docs/DECISIONS.md](../docs/DECISIONS.md)

## 핵심 불변 규칙

- **결과 수치 반올림**: `Desktop2026/Tools/`와 `Shared/Sheets/`에서 `Delay`, `Density`, `EstimatedDensity`, `Saturation`, `Capacity`, `CapacityVehicles`, `VolumeCapacityRatio`에 `.ToString("F1")` 등 직접 서식을 쓰지 말고 `ResultNumber`([docs/RESULT-DISPLAY.md](../docs/RESULT-DISPLAY.md))를 사용합니다.
- **테마 색**: 하드코딩된 색 대신 `DesktopTheme` 또는 `Theme.Tone`을 사용합니다(의미 색 제외).
- **KHCS 베타 비교 호출 금지**: `dotnet/Desktop2026/`에서 `CalculateBeta`, `CalculateKhcs`, `BetaComparison`, `CompareKhcsFixedTiming`, `BetaBoundary`, `BetaBasicGeometry`, `BetaUrbanDefaults`, `CanCompareWithBeta`를 호출하지 않습니다.
- **파일 확장자**: 자체 `.khca26`, 교환 `.khcs`만 지원합니다. 이전 `.khcm26` 지원은 종료되었습니다(2026-12-28).
- **저작권**: 디컴파일 코드, 타 프로그램 추출 그림·DB·화면 기록, 편람 PDF·본문을 커밋하지 않습니다([docs/COPYRIGHT-REVIEW.md](../docs/COPYRIGHT-REVIEW.md)).
- **상태 문서 보호**: 일반 PR에서 `docs/PROJECT-STATUS.md`를 수정하지 않습니다(배포 PR 전용, 3,000자 제한).
- **위생 검사**: 커밋 전 새 파일을 `git add`한 뒤 `python3 scripts/check-repository-hygiene.py` 통과를 확인합니다. `docs/*.md` 신규 파일은 `docs/README.md`에 등록해야 합니다.
- **PR·검증 원칙**: 계산·파일 처리 변경 시 `Verification2026`을 실행하고, 미실행 항목과 환경(Linux/Wine/실제 Windows)을 구분해 기록합니다. push·PR 작성 후 CI 완료를 기다리지 않고 세션을 종료합니다.
