# beta.60 분석지 동일화 인계

교차로 3종은 beta.60 검토 범위입니다. 교차로 참조 11건과 시설 참조 43건의 엄격 Excel 대조를 다시 실행했습니다. 이 표의 수는 검토 대상 셀 속성 수입니다.

| 도구 | 시작 → 남은 수 | 다음 첫 작업 |
| --- | ---: | --- |
| 비신호교차로 | 6 → 0 | 예제 1 A44, 예제 2 A62, 예제 3 A35의 참조 로그를 복원했습니다. |
| 회전교차로 | 762 → 0 | 1차로형과 2차로형의 회귀식·계수 부록과 산출 원칙을 복원했습니다. |
| 신호교차로 | 186 → 16 | 예제 1·2·3-1·3-2·5지는 0입니다. 3지 예시에서 RTOR/RTOG 구간 차이가 수치 셀 8개의 자료형·숫자 서식에 영향을 줍니다. 다음 작업은 표 8-46과 전용 우회전 처리의 분기에서 각 구간의 존재 여부를 대조하는 것입니다. |
| 시설 10개 | 기존 승인 규칙으로 0 | 고속도로 기본구간 6, 대중교통 3, 엇갈림 1의 문구 차이는 이전 승인 내역에 남아 있습니다. 세 값 예외만 적용하면 시설 7/10이 동일합니다. |

Excel만 동일화 판정에 사용합니다. 참조 원본과 비교 파일은 로컬에 둡니다. [도구별 대조](KHCS-COMPARISON.md#beta60-교차로-excel-대조)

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

교차로 11건은 `--intentional scripts/khcs-intersection-examples-comparison-rules.json`을 사용합니다. 시설에서 종전 승인 문구를 제외한 엄격 판정은 `jq '[.[] | select(.value_exception != "approved_note")]' scripts/khcs-report-comparison-rules.json > "$out/three-exceptions-rules.json"`으로 만든 규칙 파일을 지정합니다. 재내보내기 또는 엄격 비교가 1을 반환하면 생성된 `audit.tsv`·`audit-errors.txt`·`khcs-roundtrip.tsv`와 비교 JSON·TSV를 봅니다. 비교 프로그램은 사용자 파일에 기록하지 않습니다. Windows에서 Excel이 없는 대체 경로는 `KHCA-2026.exe --check-report-pdf-fallback <새 출력 폴더>`로 실행합니다.

### 검증과 미실행

- 시설 43/43, 교차로 11/11의 Excel을 생성했습니다. 자체 형식과 KHCS 교환을 포함한 왕복은 시설 86/86, 교차로 22/22를 통과했습니다. Verification2026의 1,726줄이 기준과 순서까지 같습니다.
- 교차로 Excel 11건에서 프로그램 표시, 설명용 추가 요소 표식, 셀 주석은 0건입니다. 재검사 명령은 `python scripts/compare-analysis-reports.py "$out/export" "$out/export" --check-output-content --xlsx-only --output "$out/content.json"`입니다. 엄격 비교 아래에서 참조의 빈칸에 값이 있는 7건은 날짜·도로명이며 별도 검토로 남습니다.
- [비신호 분석지 Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48934325942)와 [회전 분석지 Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48934677968), [신호 분석지 Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935136778)가 통과했습니다. [세 도구 분석지 재촬영](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935539636)은 두 폭에서 통과했습니다. Microsoft Excel 실제 인쇄와 사용자 PC의 125%·150% 배율은 미실행입니다.
- [최신 빌드·Verification CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936153237), [신호 현시 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936010462), [검토용 ZIP 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936030530)가 통과했습니다. 엄격 동일화는 위의 남은 항목을 해소해야 완료됩니다.
- 최종 교차로 Excel 11건의 프로그램 표시·주석·추가 요소 검사 0건, 조사일시·도로명 공란 왕복 6/6입니다. 참조 로그·부록 포함 여부는 비신호·회전 Windows 검사와 5·6지 합성 부록 검사로 검증합니다.
- 최신 96 DPI Excel 재촬영은 두 폭에서 비신호 14쪽, 회전 12쪽, 신호 34쪽입니다. [비신호](https://github.com/OutsiderStudent/khca-2026/actions/runs/48941256907/artifacts/16602648080) · [회전](https://github.com/OutsiderStudent/khca-2026/actions/runs/48941434402/artifacts/16603245389) · [신호](https://github.com/OutsiderStudent/khca-2026/actions/runs/48941932585/artifacts/16602409031)
- 마지막 [빌드·Verification](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942054427), [신호 현시 재검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942676229), [검토용 ZIP 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942678384)가 통과했습니다.
