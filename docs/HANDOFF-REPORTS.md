# beta.60 분석지 동일화 인계

통합 초안 [#133](https://github.com/OutsiderStudent/khca-2026/pull/133)의 `codex/overnight-integration`에서 이어갑니다. Excel만 동일화 판정에 사용합니다. 시설 43건에서 검토 속성이 **51 → 21개**로 줄었습니다. 참조와 같은 생성 시각으로 내보냈을 때 Excel의 세 기준을 충족한 시설 도구는 **7개**입니다.

| 도구 | Excel 남은 속성과 범위 | 판정 |
| --- | --- | --- |
| 신호교차로 | 출력 가능한 3건 검토 4,758 + 후보에만 있는 속성 350. 예제 2·3-1·3-2는 세부 구간의 허용 이동이 달라 가져오기 불가. 5지 사례는 KHCS 재열기 계산 동일, 입력 일부 차이 | 미달 |
| 비신호교차로 | 새 3건 검토 670. 예제 1은 18, 예제 2는 0, 무통제 예제 3은 652 | 미달 |
| 회전교차로 | 새 2건 검토 4,725. 1차로형 2,210, 2차로형 2,515. 5·6지 직접 대조 해당 없음 | 미달 |
| 고속도로 기본구간 | 6. A24에는 참조도 정밀도 설명을 둠. 참조 반올림 문구와 KHCA 올림·버림 안내의 차이 | 미달 |
| 엇갈림구간 | 9. 예제 1의 200m/300m 채택과 연관된 수식 대입·표기 | 미달 |
| 연결로 접속부 | 0. 편람 식 3-10의 값 차이 6개는 유지 | 동일 |
| 연결로–일반도로 결합부 | 0 | 동일 |
| 고속도로 종합분석 | KHCA 전용 | 해당 없음 |
| 다차로도로 | 0 | 동일 |
| 2차로도로 | 0 | 동일 |
| 도시부 간선도로 | 0 | 동일 |
| 보행자시설 | 0 | 동일 |
| 자전거도로 | 0 | 동일 |
| 대중교통 | 6. 별도 출력 안내 3자리의 값·자료형 | 미달 |

### 다음 첫 작업

1. 신호 예제 1의 새 참조와 후보 Excel을 먼저 비교합니다. 예제 1의 표 레이아웃과 접근로별 숫자 서식에는 수정 여지가 있습니다. 예제 2·3-1·3-2는 공식 파일의 세부 구간에 다른 이동 허용이 들어 있어 현재 현시 모델로 가져올 수 없습니다. 분석 조건을 바꿔 세 사례를 통과 처리하지 않습니다. 5지 재열기의 입력 차이도 비교 소스와 `khcs-roundtrip.tsv`에서 별도로 확인합니다.
2. 비신호 무통제와 회전은 시트 구조부터 봅니다. 새 교차로 세트의 번호는 파일명 바이트 순으로 고정합니다. 비신호 예제 2는 기존 첨부의 KHCA 분석 입력과 완전히 같고, 참조·후보 Excel 값 쌍도 동일한 34개에 한해 편람 값 29개와 LOS 표시값 5개를 새 규칙에 등록했습니다.
3. 대중교통은 참조에 나오는 정류장별 별도 출력의 실제 결과를 확인한 뒤 안내 3곳을 맞춥니다. 현재 앱에는 동일한 내보내기 경로가 없습니다. 고속도로는 A24가 있는 위치를 유지하며 LOS 표시 규칙을 보존합니다.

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
