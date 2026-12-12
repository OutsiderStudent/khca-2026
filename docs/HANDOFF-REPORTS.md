# beta.60 분석지 동일화 인계

beta.61에서는 교차로 3종의 Excel 분석지 동일화를 이어갑니다. beta.60에서는 시설 43건과 대상 10개 도구의 Excel 대조를 마쳤습니다. 신호 예제 세 건의 가져오기와 왕복 결과는 [신호 검증](SIGNAL-VERIFICATION.md#beta60-편람-예제-23-신호-가져오기-조사)에 있습니다.

| 도구 | 이관 기준 수 | 시트 구조 차이와 다음 첫 작업 |
| --- | ---: | --- |
| 신호교차로 | 검토 4,758 + 후보에만 있는 속성 350 | 이관 기준은 기존 출력 가능 3건입니다. 먼저 같은 3건을 재확인한 후 새로 가져올 수 있는 예제 2·3-1·3-2를 별도로 집계합니다. 예제 1의 열 구조와 접근로별 숫자 서식부터 맞춥니다. |
| 비신호교차로 | 검토 670 | 양방향정지와 무통제의 시트 구조가 다릅니다. 예제 1의 빈칸·숫자 서식을 확인하고, 예제 3은 6열의 무통제 표와 구역별 스타일을 먼저 맞춥니다. 예제 2는 수정 대상 0입니다. |
| 회전교차로 | 검토 4,725 | 1차로형과 2차로형 예제의 병합·글꼴·테두리·정렬부터 맞춥니다. KHCS 5·6지 직접 대조는 해당 없음입니다. |

이관 집계는 셀별 비교 속성 수입니다. Excel만 동일화 판정에 사용합니다. KHCS 원본 및 비교본을 커밋하지 않습니다.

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

- Linux에서 Verification2026 1,726줄이 기존 기준과 바이트 단위로 일치했고 시설 43건의 두 파일 형식 왕복 86/86을 확인했습니다. 교차로는 8건에서 Excel을 생성했고, 3건은 분석 전 가져오기에서 멈췄습니다.
- [Windows 분석지 묶음](https://github.com/OutsiderStudent/khca-2026/actions/runs/48929685420)은 비신호·연결로·2차로의 내보내기와 렌더 검사 3/3을 통과했습니다. [Windows 대체 PDF 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48929685420/job/150488623363)에서 자체 PDF 저장, 대체 완료 안내, 취소 시 기존 파일 보존을 통과했습니다.
- 이전 Windows 일반 검사의 통과 근거는 [빌드·패키지](https://github.com/OutsiderStudent/khca-2026/actions/runs/48922635265), [신호 현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48922635243), [신호 도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48922635270)입니다. [이전 분석지 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48924234282)의 페이지 불일치는 새 기준에서 참고로 기록합니다.
- 설치된 Microsoft Excel의 인쇄, 기존에 열린 통합 문서 보존과 실제 타임아웃은 실제 Windows PC에서 확인합니다. 전체 CI 7종은 Excel 동일화를 마친 때 한 번 실행합니다.
