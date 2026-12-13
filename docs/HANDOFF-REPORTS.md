# beta.64 배포 완료

- [화면 #146](https://github.com/OutsiderStudent/khca-2026/pull/146) 병합 e64dda6f. 독립된 입체화검토 [#147](https://github.com/OutsiderStudent/khca-2026/pull/147) 병합 09b1080c를 배포에서 제외하기 위해 화면 검사 통과 커밋 814500ce로 [x64 태그 빌드](https://github.com/OutsiderStudent/khca-2026/actions/runs/49083316770)를 진행했다. 두 작업 브랜치를 보존했다.
- Linux 기본 출력 1,726줄 바이트 일치. 13개 도구 Excel 54건 엄격 비교 수정 대상 0, 두 형식 108건 왕복 일치. Windows [전환 측정](PERFORMANCE.md) 14종 기준 통과, 불완전 프레임 0/12.
- [세 배율과 복원 캡처](https://github.com/OutsiderStudent/khca-2026/tree/release-screens/v0.1.0-beta.64) 224장. [공개 설치 파일·ZIP 해시와 beta.63 업데이트 인식](https://github.com/OutsiderStudent/khca-2026/actions/runs/49084605123) 확인.
- 다음 확인은 Claude의 Surface 200%·전환 실측과 사용자 PC의 Excel 인쇄 PDF다. 모두 미실행이다. 입체화검토 화면은 별도 지시 후 진행한다.

# beta.63 배포 완료

[개발 #142](https://github.com/OutsiderStudent/khca-2026/pull/142)와 [x64 단일 배포·검사 수정 #143](https://github.com/OutsiderStudent/khca-2026/pull/143)을 병합했다. 미게시 태그를 f2547720에서 직계 후속 c07719ca로 삭제·강제 갱신 없이 옮겼다. [태그 빌드](https://github.com/OutsiderStudent/khca-2026/actions/runs/49070795533)와 [공개 릴리스](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.63)는 x64 전용이다.

- 기존 Linux 대조에서 beta.62 대비 Verification2026 1,726줄 바이트 일치, 시설 43건·교차로 11건의 Excel 엄격 비교 미분류 0, 두 형식 왕복 108건. 후속 변경은 업데이트 선택과 검사·배포 절차에 한정했다.
- Windows 비신호 검사에서 첫 창 초기화와 두 폭의 차로 편집 시간을 분리했다. [기존 진단](https://github.com/OutsiderStudent/khca-2026/actions/runs/49069443024)에서 초기화 2.347초, 차로 추가부터 4지 복원까지 38.429초, 전체 95.5초였다. [수정 후](https://github.com/OutsiderStudent/khca-2026/actions/runs/49069742406) 각각 2.557초, 0.944초, 56.0초였다. 태그에서는 3.575초, 1.259초, 76.4초로 전체 제한 120초 안에 통과했다.
- [96→144→168→96 DPI](https://github.com/OutsiderStudent/khca-2026/actions/runs/49069742393) 두 폭의 [224장과 README](https://github.com/OutsiderStudent/khca-2026/tree/release-screens/v0.1.0-beta.63) 확인. [공개 설치 파일·ZIP 해시와 beta.62 시작 및 도움말 업데이트 확인](https://github.com/OutsiderStudent/khca-2026/actions/runs/49072561266)은 Windows PowerShell과 pwsh 모두 통과했다.
- 다음 단계는 Claude의 Surface 200% 재확인과 사용자의 Microsoft Excel 인쇄 PDF 확인이다. 둘 다 미실행이다.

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

## 입체화검토 1단계 · PR #145

- 엔진은 `dotnet/Edition2026/GradeSeparation/Screening.cs`의 `Screening.Calculate`에서 시작한다. 자동 보정 실패는 Outcome의 실패 방위와 오류를 먼저 보고, 결과가 있을 때만 판정 종류를 확인한다. 입력 첫 행의 축에 FirstGreen을 배정한다.
- `dotnet run --project dotnet/Verification2026 -c Release -- --grade-separation`으로 별도 검증한다. 인자 없는 회귀 출력과 분리했다. S1 일반 83건과 복잡형 18건을 검사하고 G14·G15·V4·X05는 합격에서 제외한다. HAND_CHECK와 반례는 중복 사례가 있어 S1 합계에 더하지 않는다.
- 사용자 지정 (Stable)입체화검토 기록의 S1 생성식과 독립 model.py로 재구성했다. 압축 전 reference.json의 SHA-256은 검토 기록과 같은 `a42648de5b5878607e3f9ec5e96d0bbdf2fbfccbddb58ffec5c488a818b1910c`이다. 근거는 교차로 설계 지침 2025.06 235~238쪽 그림 1-2·1-3과 도로용량편람 2026 331~332쪽 식 8-2~4·표 8-4, 353~355쪽 표 8-12~14, 430쪽 식 8-51, 434쪽 식 8-54이다.
- 다음 단계는 별도 지시 후 파일 입출력부터 진행한다. 방위 목록과 입력 행의 일치, 축 순서, 출처, 기종점별 상충 자료, 누락과 실제 0의 구분을 보존한다. 화면 등록·배포는 미실행이다.

## 입체화검토 2단계 · #147

상충·보정·파일 대응은 GRADE-SEPARATION-MAP.md에 기록했다. 일반 87건, 복잡형 18건, 파일 왕복 4건은 `dotnet run --project dotnet/Verification2026 -c Release -- --grade-separation`으로 확인한다. 다음 단계는 별도 지시 후 화면 연결이다. .igr3 시간 단위와 도표 전제를 확인한 후에만 변환 결과를 새 문서로 받는다. beta.64 배포 대상에 넣지 않는다.
