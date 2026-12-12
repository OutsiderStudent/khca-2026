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
