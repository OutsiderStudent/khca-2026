# beta.63 작업 인계

[PR #142](https://github.com/OutsiderStudent/khca-2026/pull/142) · 검증 헤드 `44528377`. 필수 9종 통과 후 `f2547720`으로 병합하고 v0.1.0-beta.63 태그를 생성했다. codex/b63은 유지했다. 공개 릴리스는 beta.62다.

## beta.63 태그 빌드 중단

[릴리스 실행 49067646633의 Windows 작업](https://github.com/OutsiderStudent/khca-2026/actions/runs/49067646633/job/150933634895)에서 비신호교차로 화면 검사가 120초 안에 종료되지 않아 워크플로가 프로세스를 종료했다. UTC 04:40:39 시작, 04:42:40 실패. 같은 커밋의 [main 빌드](https://github.com/OutsiderStudent/khca-2026/actions/runs/49067642949)는 해당 단계를 통과했다. PR에서도 같은 제한에 한 번 걸린 뒤 변경 없이 통과했으므로 지연 원인은 미확정이다. 실패 시 log.txt 출력보다 먼저 throw하여 마지막 동작은 콘솔에서 확인되지 않는다.

Windows 재현은 태그 v0.1.0-beta.63의 저장소 루트에서 PowerShell로 실행한다.

```powershell
dotnet build dotnet/Desktop2026/Desktop2026.csproj -c Release
$app = (Resolve-Path 'dotnet/Desktop2026/bin/Release/net8.0-windows/KHCA-2026.exe').Path
$out = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
$p = Start-Process -FilePath $app -ArgumentList '--check-unsignalized', $out -PassThru
$p.WaitForExit(120000)
Get-Content (Join-Path $out 'log.txt') -Tail 20
```

다음 첫 작업은 해당 실행의 unsignalized-screen 아티팩트에서 마지막 로그와 캡처를 확인하고, 같은 입력을 반복해 지연 구간을 계측하는 것이다. 저장된 새 예제 탭 수에 따른 누적 비용과 이벤트 처리 지연을 구분한다. 태그의 필수 검사가 통과하기 전까지 게시하지 않는다. 설치 파일·ZIP 공개 해시, 업데이트 인식, release-screens 보관, PROJECT-STATUS 배포 상태 갱신은 미실행이다.

- Linux에서 beta.62와 Verification2026 1,726줄 바이트 일치. Excel 엄격 비교 시설 43건 및 교차로 11건 미분류 0, 두 형식 왕복 108건.
- [Windows DPI 최종 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/49066293706)에서 96→144→168→96, 두 폭의 224장 통과. 비신호 검사는 동일한 예제를 재선택하면 새 탭 번호가 생기는 동작에 맞춰 수정했다. 재현은 Windows 앱의 `--check-unsignalized <새 폴더>`.
- ARM64는 네이티브 설치까지 통과한 경우에만 포함한다. 배포 후 release-screens 워크플로에 태그와 최종 desktop-dpi 실행 번호를 전달한다. Surface 200% 재확인과 Microsoft Excel 인쇄는 미실행이다.

# beta.62 통합 작업 인계

[PR #140](https://github.com/OutsiderStudent/khca-2026/pull/140). 검증 헤드 `71cda46a`, main 병합과 v0.1.0-beta.62 태그 `fc358c2f`. `codex/b62`는 병합 후에도 남아 있습니다.

| 항목 | 실행 결과 또는 재현 |
| --- | --- |
| Linux Release 빌드 | 경고·오류 0. |
| Verification2026 | beta.61 기준 `f7607598`과 1,726줄 바이트 동일. |
| 엄격 Excel 대조 | 시설 43건과 교차로 11건의 워크북을 다시 생성했습니다. 13개 도구 미분류 차이 0건, 자체 및 KHCS 입력·결과 왕복 108건 통과. |
| Windows 배율 | `KHCA-2026.exe --ui-snapshot <새 폴더> dpi-layout`. 96·144·168 DPI와 실제 96→144→96·96→168→96, 두 폭에서 176장 확인. 192 DPI 지원 여부 및 전체 캡처는 수동 선택입니다. [필수 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/49010608745) |
| 전환 프레임·모션 | `--ui-snapshot <새 폴더> tool-switch`와 `motion-review`. 연결로→엇갈림 비교점 1,322개, 불완전 프레임 0/12. 전체 모션·모션 줄이기 통과. [검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/49010608794) |
| ARM64 | `KHCA-2026.exe --check-roundabout <새 폴더>`. 네이티브 게시·수치 기준은 통과했습니다. Windows ARM 러너에서 회전교차로 파일을 연 뒤 화면 검사 360초 제한, 설치 검사 미실행. [최종 후보 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/49010609103) |
| x64 리허설 | `release.yml` 수동 실행 `version=0.1.0-beta.62`. ZIP과 설치 검사 통과. [리허설](https://github.com/OutsiderStudent/khca-2026/actions/runs/49010602895) |
| 실기기 | Surface 200%(Claude), Microsoft Excel 인쇄 PDF(사용자) 미실행. |

공개 릴리스의 Windows x64 설치 파일과 ZIP을 내려받아 SHA-256을 확인했습니다. beta.61의 시작·도움말 업데이트 검사도 통과했습니다. [공개 릴리스](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.62) · [태그 패키지](https://github.com/OutsiderStudent/khca-2026/actions/runs/49011934426) · [업데이트](https://github.com/OutsiderStudent/khca-2026/actions/runs/49013742455)

[배율 캡처](https://github.com/OutsiderStudent/khca-2026/tree/release-screens/v0.1.0-beta.62) 커밋 `2d21136a230a500fe69d2dd0055f7958f107d164`. [필수 CI 전체](https://github.com/OutsiderStudent/khca-2026/actions?query=branch%3Acodex%2Fb62) · [성능 기록](PERFORMANCE.md#최종-후보-71cda46a).

다음 확인은 Surface 200%와 Microsoft Excel 인쇄 PDF입니다. ARM64는 태그에서 왕복·화면과 배포 ZIP의 회전교차로 검사를 통과했으나, 압축을 푼 네이티브 앱에서 `KHCA-2026.exe --check-beta53-pedestrian <새 출력 폴더>`로 자동 보행녹색을 확인하는 단계가 120초 제한에 걸렸습니다. 설치 검사에 도달하지 않아 ARM64 자산은 제외했습니다. ARM64에서 업데이트할 때는 x64 ZIP을 선택합니다.

아래 beta.60 인계의 명령으로 엄격 Excel과 왕복을 재현할 수 있습니다.

# beta.60 분석지 동일화 인계

교차로 11건과 시설 43건을 엄격 대조해 13개 도구 모두 동일 판정을 확인했습니다. 남은 Excel 차이는 0건입니다.

| 항목 | 상태 |
| --- | --- |
| 비신호·회전교차로 | 참조 로그와 계산 부록을 복원했습니다. |
| 신호교차로 | 6건 모두 동일입니다. 미산정 RTOR·RTOG 슬롯은 숫자 서식이 있는 빈칸으로 출력합니다. |
| 고속도로·엇갈림 | A24의 숫자 표시 설명은 새 예외 기준을 적용했습니다. 엇갈림은 편람에 따라 300m를 채택한다는 값을 기록했습니다. |
| 대중교통 | 화면의 정류장별 결과를 별도 Excel 또는 PDF로 내보냅니다. 참조 별도 파일은 확인하지 못해 공용 분석지 원칙을 적용했습니다. |

[최종 대조표](KHCS-COMPARISON.md#beta60-최종-판정) · [검증과 배포 준비](WORK-REPORT.md)

### 저장소 기준 실행 명령

시설 43세트는 `/tmp/khca-khcs11-examples/source`, 교차로 11세트는 `/tmp/khca-khcs11-intersections/khcs예제분석지`에 있습니다. 별도 `KHCS예제_41세트_xlsx_pdf.zip`은 작업 환경에서 확인하지 못했습니다. 43세트에는 .khcs·.xlsx·.pdf가 모두 있습니다. ZIP, 참조 원본과 비교본은 로컬에 둡니다.

```bash
# 시설과 교차로를 따로 실행합니다. 해당 세트의 로컬 폴더를 지정합니다.
export KHCS_REFERENCE_ROOT=/path/to/references
out=$(mktemp -d)
dotnet build dotnet/ReportAudit2026 -c Release
python scripts/reexport-analysis-workbooks.py "$out/export" --khcs-roundtrip
python scripts/compare-analysis-reports.py "$KHCS_REFERENCE_ROOT" "$out/export" \
    --audit-log "$out/export/audit.tsv" --strict-khcs \
    --intentional scripts/khcs-report-comparison-rules.json \
    --output "$out/strict.json" --review-index "$out/review.tsv"
```

교차로 11건은 `--intentional scripts/khcs-intersection-examples-comparison-rules.json`을 사용합니다. 재내보내기 또는 엄격 비교가 1을 반환하면 생성된 `audit.tsv`·`audit-errors.txt`·`khcs-roundtrip.tsv`와 비교 JSON·TSV를 봅니다. 비교 프로그램은 사용자 파일에 기록하지 않습니다. Windows에서 Excel이 없는 대체 경로는 `KHCA-2026.exe --check-report-pdf-fallback <새 출력 폴더>`로 실행합니다.

### 검증과 미실행

- 통합 후보 `93a82fc2`의 전체 CI 7종이 통과했습니다. 최신 앱 커밋 `1d3a6bb7`도 Windows 배포 ZIP 검사를 통과했습니다. [CI·캡처 상세](WORK-REPORT.md#최종-확인) · [패키지 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944797197)
- 시설 43/43, 교차로 11/11의 Excel을 생성했습니다. 자체 형식과 KHCS 교환을 포함한 왕복은 시설 86/86, 교차로 22/22를 통과했습니다. Verification2026의 1,726줄이 기준과 순서까지 같습니다.
- 교차로 Excel 11건에서 프로그램 표시, 설명용 추가 요소 표식, 셀 주석은 0건입니다. 재검사 명령은 `python scripts/compare-analysis-reports.py "$out/export" "$out/export" --check-output-content --xlsx-only --output "$out/content.json"`입니다. 조사일시와 도로명은 참조의 공란을 보존합니다.
- [비신호 분석지 Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48934325942)와 [회전 분석지 Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48934677968), [신호 분석지 Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935136778)가 통과했습니다. [세 도구 분석지 재촬영](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935539636)은 두 폭에서 통과했습니다. Microsoft Excel 실제 인쇄와 사용자 PC의 125%·150% 배율은 미실행입니다.
- [이전 빌드·Verification CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936153237), [신호 현시 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936010462), [검토용 ZIP 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936030530)가 통과했습니다.
- 최종 교차로 Excel 11건의 프로그램 표시·주석·추가 요소 검사 0건, 조사일시·도로명 공란 왕복 6/6입니다. 참조 로그·부록 포함 여부는 비신호·회전 Windows 검사와 5·6지 합성 부록 검사로 검증합니다.
- 최신 96 DPI Excel 재촬영은 두 폭에서 비신호 14쪽, 회전 12쪽, 신호 34쪽입니다. [비신호](https://github.com/OutsiderStudent/khca-2026/actions/runs/48941256907/artifacts/16602648080) · [회전](https://github.com/OutsiderStudent/khca-2026/actions/runs/48941434402/artifacts/16603245389) · [신호](https://github.com/OutsiderStudent/khca-2026/actions/runs/48941932585/artifacts/16602409031)
- 마지막 [빌드·Verification](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942054427), [신호 현시 재검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942676229), [검토용 ZIP 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942678384)가 통과했습니다.
