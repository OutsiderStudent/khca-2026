# beta.60 분석지 동일화 인계

통합 초안 [#133](https://github.com/OutsiderStudent/khca-2026/pull/133)의 `codex/overnight-integration`에서 이어갑니다. 시설 Excel 43건의 수정 대상은 **61 → 51개**입니다. 참조와 같은 분석일시로 대조해 수정 대상 0인 도구는 5개이며, Excel과 자체 PDF 모두에서 동일 판정을 받은 도구는 **0개**입니다. 집계는 셀 수가 아니라 셀별 비교 속성 수입니다.

| 도구 | Excel 남은 수 | PDF 남은 수·검증 범위 | 동일 판정 |
| --- | ---: | --- | --- |
| 신호교차로 | 검토 103 + 후보에만 있는 속성 7 | 첨부 참조 PDF 미제공. 내장 예제 자체 PDF 7·6쪽, LibreOffice에서 같은 KHCA Excel을 인쇄하면 5·4쪽 | 미달 |
| 비신호교차로 | 2 | 첨부 참조 PDF 미제공. Excel의 조사일시 값·자료형이 남음 | 미달 |
| 회전교차로 | 미실행 | KHCS 참조 XLSX·PDF 미제공 | 보류 |
| 고속도로 기본구간 | 6 | 최종 배치 차이 미산정. 정밀도 설명 한 곳이 여섯 예제에 반복됨 | 미달 |
| 엇갈림구간 | 15 | 양식 차이 미산정. 이전 A1·B1 자체 PDF 각 3쪽, Excel 인쇄 각 2쪽 | 미달 |
| 연결로 접속부 | 10 | 최종 배치 차이 미산정. Excel 조사일시의 값·자료형 5쌍 | 미달 |
| 연결로–일반도로 결합부 | 0 | 참조 PDF 12쪽 중 12쪽에 배치 차이, 잉크 차이율 60.56~96.55% (150 DPI). 바닥글 잉크 경계 12/12 일치. 자체 PDF는 참조처럼 각 6쪽, Excel 인쇄 각 5쪽 | 미달 |
| 고속도로 종합분석 | 해당 없음 | KHCA 전용. 이전 Windows 검사에서 Excel 인쇄와 자체 PDF 쪽 수 일치 | 해당 없음 |
| 다차로도로 | 0 | 참조 PDF 6쪽 중 6쪽에 배치 차이, 잉크 차이율 58.08~91.05% (150 DPI). 바닥글의 잉크 경계는 6쪽 모두 일치. 유형 II 자체 PDF 2쪽, Excel 인쇄 1쪽 | 미달 |
| 2차로도로 | 14 | 최종 배치 차이 미산정. Excel 조사일시의 값·자료형 7쌍 | 미달 |
| 도시부 간선도로 | 0 | 참조 PDF 6쪽 중 6쪽에 배치 차이, 잉크 차이율 79.46~95.86% (150 DPI). 바닥글 잉크 경계 6/6 일치. 예제 3 자체 PDF 2쪽, Excel 인쇄 1쪽 | 미달 |
| 보행자시설 | 0 | 최종 배치 차이 미산정. 보행자도로 운영·설계와 계단 설계는 자체 PDF 2쪽, Excel 인쇄 1쪽 | 미달 |
| 자전거도로 | 0 | 최종 배치 차이 미산정. 기본구간 1~3은 자체 PDF 각 4쪽, Excel 인쇄 각 3쪽 | 미달 |
| 대중교통 | 6 | 최종 배치 차이 미산정. 별도 출력 안내 3자리의 값·자료형이 남음 | 미달 |

### 다음 작업

1. Excel 잔여 중 고속도로 기본구간과 대중교통을 먼저 봅니다. 비교 색인에서 고속도로 6건의 `A24`는 참조의 반올림 설명과 KHCA 올림·버림 설명 차이입니다. 지시의 표시 원칙을 지킨 채 문구 처리 범위를 확인합니다. 대중교통 6개 속성은 예제 026의 `A12`·`A24`·`A42`에 있는 별도 출력 안내입니다. 연결되는 실제 정류장 내보내기와 파일을 확인한 뒤 안내를 맞춥니다. 조사일시가 없는 파일에는 날짜를 만들어 넣지 않습니다.
2. PDF 비교가 가능한 Excel 완료 도구 중 다차로 유형 II의 첫 쪽을 이어 봅니다. [Windows 렌더](https://github.com/OutsiderStudent/khca-2026/actions/runs/48923864135)의 참조와 같은 쪽에서 본문 표 시작 위치·줄 간격을 비교합니다. 원본 Excel도 LibreOffice 인쇄와 KHCS 제공 PDF의 쪽 수가 다른 사례가 43건 중 9건 있습니다. 예제별 참조 Excel·참조 PDF·KHCA Excel·KHCA PDF를 각각 확인합니다. Microsoft Excel 직접 인쇄는 미실행입니다.
3. [분석지만 묶은 후속 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48924234282)은 자전거·간선도로·결합부의 Windows 내보내기와 숫자·프로그램 표시 검사 3/3을 통과했습니다. LibreOffice 인쇄 쪽 수 검사는 세 도구에서 실패했습니다. [작업 창 좁은 폭 재검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48924434820)는 탭 13개가 열린 신호교차로로 돌아가 `+` 버튼을 두 폭에서 확인합니다. 전 단계 오류는 좁은 창에서 다른 도구를 선택한 상태로 넘침을 검사한 것이었습니다. 전체 7종은 동일화 마무리 때 실행합니다.

### 비교 명령

작업 디렉터리는 이 저장소입니다. 로컬 참조는 `/tmp/khca-khcs11-examples/source`에 있습니다. 압축과 참조 원본·대조 이미지는 로컬에 둡니다.

```bash
sdk=/tmp/khca-regression-sdk/dotnet
ref=/tmp/khca-khcs11-examples/source
out=$(mktemp -d /tmp/khca-report-audit.XXXXXX)
mapfile -d '' -t sources < <(find "$ref" -maxdepth 1 -name '*.khcs' -print0 | sort -z)
"$sdk" build dotnet/ReportAudit2026 -c Release
"$sdk" dotnet/ReportAudit2026/bin/Release/net8.0/ReportAudit2026.dll \
    --khcs-roundtrip "$out/export" "${sources[@]}" > "$out/roundtrip.tsv"
mkdir "$out/paired"
python /tmp/b60-reexport-with-same-time.py "$out/paired"
python scripts/compare-analysis-reports.py "$ref" "$out/paired" \
    --audit-log "$out/roundtrip.tsv" --strict-khcs \
    --intentional scripts/khcs-report-comparison-rules.json \
    --output "$out/strict.json" --review-index "$out/review.tsv"
python scripts/compare-analysis-reports.py "$reference_pdf" "$native_pdf" \
    --dpi 150 --output "$out/pdf.json"
```

시간 보정 스크립트는 43건을 정렬해 번호를 붙이고, 분석일시를 쓰는 시설 예제 28건을 참조의 분석일시로 한 건씩 내보냅니다. 스크립트가 없으면 같은 `ReportAudit2026`의 `--analysis-time "yyyy-MM-dd HH:mm"` 인자로 생성 시각만 맞춥니다. 최신 Excel 비교본 위치는 `/tmp/b60-bicycle-finished.latest`, 첨부 교차로 참조와 내보내기는 `/tmp/b60-intersect-terms.latest`의 `references/`와 `/tmp/b60-signal-lr-report.latest`에서 확인합니다. 교차로에는 `scripts/khcs-intersection-comparison-rules.json`을 사용합니다. 미해결 속성이 있으면 엄격 비교는 종료 코드 1과 함께 TSV를 씁니다.

### 검증 근거

- Linux에서 Verification2026 출력 1,726줄을 재실행해 기준과 바이트 단위로 일치했습니다. 시설 43건의 자체 형식과 KHCS 형식 왕복은 합계 86/86 통과했습니다. 계산 코드 변경은 없습니다.
- [다차로·보행·자전거 묶음](https://github.com/OutsiderStudent/khca-2026/actions/runs/48923864135)에서 Windows 분석지 내보내기 3/3, Excel·PDF 숫자와 프로그램 표시 검사 3/3을 통과했습니다. LibreOffice 인쇄 쪽 수는 3개 도구에 차이가 남았습니다.
- 마지막 일반 Windows 통과 링크는 [빌드·패키지](https://github.com/OutsiderStudent/khca-2026/actions/runs/48922635265), [신호 현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48922635243), [신호 도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48922635270)입니다. 앞선 실행 커밋은 `6aef34e2`입니다.
