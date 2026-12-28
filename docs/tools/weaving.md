# 엇갈림구간

- 화면 `dotnet/Desktop2026/Tools/Weaving/`
- 계산 `dotnet/Edition2026/Weaving/`
- 검증 `dotnet/Verification2026/Checks/Weaving/`
- 편람 근거 제4장, 표 4-5. 적용한 표·식과 현재 제약은 [검증 기록](../archive/OTHER-TOOLS-READINESS.md)을 참고합니다.
- [도구 결정](../decisions/weaving.md) · [공통 결정](../decisions/common.md)

```sh
dotnet run --project dotnet/Verification2026 -c Release -- --only weaving
KHCA-2026.exe --ui-snapshot artifacts/weaving WeavingWindow
```

화면 촬영은 Windows에서 실행합니다. 실무 사용성 및 KHCS 교환 범위는 검증 기록의 제한을 따릅니다.
