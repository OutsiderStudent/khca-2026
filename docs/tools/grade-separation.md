# 입체화검토

- 화면 `dotnet/Desktop2026/Tools/GradeSeparation/`
- 계산과 파일 `dotnet/Edition2026/GradeSeparation/`
- 검증 `dotnet/Verification2026/Checks/GradeSeparation/`, 화면 검사 `dotnet/Desktop2026/Checks/GradeSeparation/`
- 근거 교차로 설계 지침(2025.06) 235~238쪽, 2026 도로용량편람 표 8-4·8-13·8-14
- [결정 GS-07](../decisions/common.md)

```sh
dotnet run --project dotnet/Verification2026 -c Release -- --only grade-separation
KHCA-2026.exe --check-grade-separation artifacts/grade-separation
```

교통량과 교차로 용량으로 영역 A~D를 판정합니다. 도로 기능에 따른 입체화 원칙과 상세 신호 분석은 다루지 않습니다.
