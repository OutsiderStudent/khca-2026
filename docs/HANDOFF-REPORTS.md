# beta.60 분석지 동일화 인계

교차로 3종은 beta.60 검토 범위입니다. 교차로 참조 11건과 시설 참조 43건의 엄격 Excel 대조를 다시 실행했습니다. 이 표의 수는 검토 대상 셀 속성 수입니다.

| 도구 | 시작 → 남은 수 | 다음 첫 작업 |
| --- | ---: | --- |
| 비신호교차로 | 670 → 6 | 예제 1 A44, 예제 2 A62, 예제 3 A35의 참조 로그 문구와 자료형 차이입니다. 분석지 안내문 금지 기준과 참조의 로그 원문 일치 기준 중 어느 쪽을 적용할지 확인합니다. |
| 회전교차로 | 4,725 → 762 | 1차로형 309, 2차로형 453입니다. 참조의 회귀식·계수 부록과 로그를 빼면 참조와 표 끝 위치도 달라집니다. 기본 표는 4지 비교로 맞췄고 같은 작성기를 5·6지에도 사용합니다. 먼저 참고 부록의 범위를 확인합니다. |
| 신호교차로 | 기존 3건 5,108 · 새 6건 11,419 → 186 | 3지 50, 5지 4, 예제 1 120, 예제 2 5, 예제 3-1 5, 예제 3-2 2입니다. 먼저 예제 1의 2.2 북향 좌·직 유효시간과 4·5절 방향별 용량·지체 값을 추적합니다. 3지는 RTOR 분할을 편람 근거와 대조합니다. 원본 조사일시가 공란이지만 프로젝트에 날짜가 들어 있는 여섯 건은 모델에서 원본 공란의 출처가 구분될 때까지 남깁니다. |
| 시설 10개 | 기존 승인 규칙으로 0 | 기존 문구 예외 10건은 고속도로 기본구간·대중교통·엇갈림의 이전 결정으로 별도 기록합니다. |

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

교차로 새 11건은 `--intentional scripts/khcs-intersection-examples-comparison-rules.json`을 사용합니다. 재내보내기 또는 엄격 비교가 1을 반환하면 생성된 `audit.tsv`·`audit-errors.txt`·`khcs-roundtrip.tsv`와 비교 JSON·TSV를 봅니다. 비교 프로그램은 사용자 파일에 기록하지 않습니다. Windows에서 Excel이 없는 대체 경로는 `KHCA-2026.exe --check-report-pdf-fallback <새 출력 폴더>`로 실행합니다.

### 검증과 미실행

- 시설 43/43, 교차로 11/11의 Excel을 생성했습니다. 자체 형식과 KHCS 교환을 포함한 왕복은 시설 86/86, 교차로 22/22를 통과했습니다. Verification2026의 1,726줄이 기준과 순서까지 같습니다.
- 교차로 Excel 11건에서 프로그램 표시, 설명용 추가 요소 표식, 셀 주석은 0건입니다. 재검사 명령은 `python scripts/compare-analysis-reports.py "$out/export" "$out/export" --check-output-content --xlsx-only --output "$out/content.json"`입니다. 엄격 비교 아래에서 참조의 빈칸에 값이 있는 7건은 날짜·도로명이며 별도 검토로 남습니다.
- [비신호 분석지 Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48934325942)와 [회전 분석지 Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48934677968), [신호 분석지 Windows CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935136778)가 통과했습니다. [세 도구 분석지 재촬영](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935539636)은 두 폭에서 통과했습니다. Microsoft Excel 실제 인쇄와 사용자 PC의 125%·150% 배율은 미실행입니다.
- [최신 빌드·Verification CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936153237), [신호 현시 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936010462), [검토용 ZIP 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936030530)가 통과했습니다. 엄격 동일화는 위의 남은 항목을 해소해야 완료됩니다.
