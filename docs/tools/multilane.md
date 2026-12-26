# 다차로도로

- 화면 `dotnet/Desktop2026/Tools/Multilane/`
- 계산 `dotnet/Edition2026/Multilane/`
- 검증 `dotnet/Verification2026/Checks/Multilane/`
- 편람 근거 제6장. 적용한 표·식과 현재 제약은 [검증 기록](../OTHER-TOOLS-READINESS.md)을 참고합니다.
- [도구 결정](../decisions/multilane.md) · [공통 결정](../decisions/common.md)

```sh
dotnet run --project dotnet/Verification2026 -c Release -- --only multilane
KHCA-2026.exe --ui-snapshot artifacts/multilane MultilaneWindow
```

화면 촬영은 Windows에서 실행합니다. 실무 사용성 및 KHCS 교환 범위는 검증 기록의 제한을 따릅니다.

## 구간 분석표

새 분석의 첫 탭에서 구간을 한 줄씩 입력한다. 노선이 빈 줄에 구간이나 교통량을 넣으면 바로 위의 도로구분·지역·차로수·종류·설계속도를 이어받는다. 기울임 값은 위에서 받은 값이고 회색 K·D·PHF는 지역 기본값이다. Delete로 직접 입력을 지우면 다시 적용된다. 시간교통량을 직접 넣으면 K·D는 보관하고 계산에서 제외한다.

- Ctrl+C/V로 범위를 옮긴다. 외부 글자를 노선 열부터 19열 이상 붙이면 엑셀 분석시트 v26 A~S 순서를 사용하고 g/C와 계산된 시간교통량은 건너뛴다. 한 값은 선택 범위에 채운다.
- 행 안내를 누르면 해당 구간으로 이동한다. F5는 전체를 다시 계산한다. ‘참고’는 정식 서비스수준이 아니다. 선택 구간의 보정 조건과 참고 사유는 오른쪽 패널 또는 좁은 화면의 표 아래에서 확인한다.
- 상세 입력 열기로 한 구간을 복사한 뒤 분석지·KHCS·CSV를 만든다. 상세 입력 변경은 분석표에 반영되지 않는다. 기존 파일과 편람 예제는 상세 입력 탭에서 열린다.
- 공통 계산은 `dotnet/Edition2026/SectionTable/`, 화면은 `dotnet/Desktop2026/Shared/SectionTable/`, 검사는 `SectionTableChecks.cs`에 있다. 결정 ML-01 참조.
- 표 안에서 복사하면 직접 입력만 옮긴다. 노선부터 중차량까지 모두 고르면 추가 조건도 복사된다. 빈칸은 대상의 직접 입력을 지운다. 한 칸을 여러 칸에 붙이면 표시된 값을 직접 채운다.
- 좁은 창은 서비스수준을 구간 옆에 고정한다. 접힌 안내는 클릭하거나 Enter로 펼친다. 길이·신호 수가 비어 있어도 주기와 녹색이 있으면 참고로 계산한다. 추가 조건 입력이 허용 범위를 벗어나면 이전 값으로 돌아가며 상태줄에 표시된다.
