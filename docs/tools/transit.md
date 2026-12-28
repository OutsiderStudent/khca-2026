# 대중교통

- 화면 `dotnet/Desktop2026/Tools/Transit/`
- 계산 `dotnet/Edition2026/Transit/`
- 검증 `dotnet/Verification2026/Checks/Transit/`
- 편람 근거 제15장, 표 15-7. 적용한 표·식과 현재 제약은 [검증 기록](../archive/OTHER-TOOLS-READINESS.md)을 참고합니다.
- [도구 결정](../decisions/transit.md) · [공통 결정](../decisions/common.md)

```sh
dotnet run --project dotnet/Verification2026 -c Release -- --only transit
KHCA-2026.exe --ui-snapshot artifacts/transit TransitWindow
```

화면 촬영은 Windows에서 실행합니다. 실무 사용성 및 KHCS 교환 범위는 검증 기록의 제한을 따릅니다.
