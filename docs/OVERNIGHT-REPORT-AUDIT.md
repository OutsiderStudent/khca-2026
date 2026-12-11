# 분석지 대조 실행 방법

원본·내보낸 파일·비교 이미지는 작업 트리 바깥의 로컬 폴더에 둡니다. Excel 비교는 Python openpyxl, PDF 비교는 Pillow와 Poppler의 pdftoppm을 사용합니다. 비교 도구는 Excel의 배치와 서식 속성 각각을 비교하고 값 차이의 원본 내용은 기본 출력에서 제외합니다.

- XLSX 작성과 자체 형식 왕복은 dotnet run --project dotnet/ReportAudit2026 -c Release -- <로컬출력폴더> <로컬입력파일…> 명령으로 확인합니다. 이 도구는 앱과 같은 분석·Excel 작성 소스를 사용합니다. 창에서 수집하는 세부 조건 변경 부록과 Windows PDF 출력을 별도로 검증합니다.
- python3 scripts/compare-analysis-reports.py <기존xlsx> <새xlsx> --output <로컬diff.json> 명령으로 비교하거나 두 PDF를 지정합니다. PDF는 새 출력 하위 폴더에서 페이지 겹침·차이 PNG를 생성합니다. 출력에는 대조 원본이 들어 있으므로 게시하지 않습니다.
- 의미를 확인한 표시 차이만 JSON의 sheet, at, property, reason 매치로 지정하고 --intentional로 전달합니다. 신호 RTOR 구간 표기는 사용자 결정입니다. 대조 방법 전체에서 계산 및 결과 표시 기준을 유지합니다.
- 검토용 문서에는 원본 자료 대신 집계와 근거만 남깁니다. 실제 Excel 인쇄는 최종 검증 단계로 이관합니다.

43개 예제의 속성 수를 한 번에 세려면 기준 .khcs 파일을 바이트 순서로 넘겨 ReportAudit2026의 표준 출력을 새 TSV에 저장합니다(Bash에서 `export LC_ALL=C` 후 `*.khcs` 확장). 이어서 `python3 scripts/compare-analysis-reports.py <기준 디렉터리> <생성 디렉터리> --audit-log <TSV> --output <새 JSON>`을 실행합니다. JSON에는 번호, 도구, 속성별 차이 수와 빈 문자열·공백 문자·수치 차이 구간별 집계가 들어갑니다. 두 숫자로 저장된 셀에 고정·선택 소수 자리 서식이 있을 때 표시가 같은지도 집계합니다. 날짜와 일반 서식, 조건식은 대조가 필요합니다. 표시 규칙과 계산 차이에 대한 판정은 개별 파일의 항목과 근거를 확인한 뒤 합니다.

### 의도된 차이의 주소 지정

단일 비교의 `--intentional` 규칙은 시트 또는 PDF 쪽과 셀 주소·속성에 이유를 붙입니다. 전체 예제 비교에서는 같은 규칙에 세 자리 `case`를 넣습니다. 예제별 및 도구별 `classifications`에서 의도된 차이, 같은 표시, 검토할 차이를 집계합니다. 빈 값과 빈 문자열은 같은 표시로 집계합니다. 숫자와 텍스트처럼 셀 자료형이 다른 경우는 값 차이와 별도의 속성으로 셉니다. 규칙과 원본 셀 내용은 로컬에 둡니다.
