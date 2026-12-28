# 고속도로 기본구간

- 화면 `dotnet/Desktop2026/Tools/Highway/`
- 계산 `dotnet/Edition2026/Highway/`
- 검증 `dotnet/Verification2026/Checks/Highway/`
- 편람 근거 제2장. 적용한 표·식과 현재 제약은 [검증 기록](../archive/OTHER-TOOLS-READINESS.md)을 참고합니다.
- [도구 결정](../decisions/highway.md) · [공통 결정](../decisions/common.md)

```sh
dotnet run --project dotnet/Verification2026 -c Release -- --only highway
KHCA-2026.exe --ui-snapshot artifacts/highway HighwayWindow
```

화면 촬영은 Windows에서 실행합니다. 실무 사용성 및 KHCS 교환 범위는 검증 기록의 제한을 따릅니다.

## 엑셀 분석시트 v27

분석표 오른쪽 위에서 **엑셀 내려받기**를 누르면 직접 입력한 값과 계산 수식이 있는 .xlsx를 만든다. 빈 표에서는 빈 양식을 받는다. **엑셀 불러오기**는 저장된 구간을 도구별로 나누고 기존 구간을 덮어쓰지 않는다. 수식을 편집했다면 엑셀에서 계산하고 저장한 뒤 불러온다. 분석 보관은 .khca26 저장, 상세 입력의 보고서 작성은 분석지 내보내기를 사용한다.

구간 수에 따라 양식이 인쇄 영역을 조정한다. 입력 제목이 맞으면 이전 양식도 읽으며, 더 새 양식이면 업데이트 안내를 표시한다.
