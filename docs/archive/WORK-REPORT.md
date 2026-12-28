# KHCA 2026 beta.61 통합 검토 보고

공개 beta.59의 main 70cb3efe를 기준으로 통합 후보의 검증 결과를 기록했습니다. [통합 #133](https://github.com/OutsiderStudent/khca-2026/pull/133)

## beta.61 게시 확인

- #139를 병합 커밋 `b5d50acc`로 main에 반영했습니다. 작업 브랜치 `codex/b61`을 보존했고 beta.60 변경을 beta.61에 합쳤습니다. [병합 PR](https://github.com/OutsiderStudent/khca-2026/pull/139) · [릴리스](https://github.com/OutsiderStudent/khca-2026/releases/tag/v0.1.0-beta.61)
- Linux Verification2026 1,726줄이 기준과 순서까지 같습니다. 참조 54건을 다시 내보내 13개 도구의 Excel 차이 0건을 확인했습니다. [엄격 대조표](../KHCS-COMPARISON.md#beta60-최종-판정)
- Windows에서 사용자 전용 설치, 바로가기 선택, 세 파일 형식 연결, 덮어 설치·제거와 사용자 데이터 보존을 확인했습니다. 최근 저장 폴더는 별도의 휘발성 HKCU 키를 사용합니다. [비게시 전체 패키지 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48975061195) · [태그 빌드와 패키지 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48976463996)
- 공개 설치 파일·ZIP의 SHA-256이 목록과 일치했습니다. beta.59의 시작과 도움말 메뉴가 beta.61을 인식했습니다. [공개 다운로드와 업데이트 확인](https://github.com/OutsiderStudent/khca-2026/actions/runs/48977855213) · [Windows 캡처](https://github.com/OutsiderStudent/khca-2026/tree/bdbbf07fa00068346137b0c37faa0b8aeed44fe4/v0.1.0-beta.61)
- Windows CI에서 각각 5회 실행해 시작부터 작업 창까지의 중앙값이 3,029.3ms에서 3,064.0ms로 34.7ms 증가했습니다. [성능 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48975067654)
- 실제 PC의 Microsoft Excel PDF 인쇄, 125%·150% 배율과 SmartScreen은 미실행입니다.

## beta.61 배포 준비

#133은 병합 커밋 `4b86547f`로 main에 반영했습니다. 해당 변경은 beta.61에 포함합니다. [통합 병합](https://github.com/OutsiderStudent/khca-2026/pull/133)

- 포함 범위는 P1~P6의 화면·기능, 시설 10개와 교차로 3종의 Excel 동일화, 대중교통 정류장별 별도 출력, Excel 인쇄 PDF와 자체 PDF 대체, 신호 KHCS 가져오기 수정입니다. [검증 상태와 재현 명령](HANDOFF-REPORTS.md)
- 시설 참조 Excel 43건으로 대상 10개 도구를 대조했습니다. 미해결 수정 대상은 0개이며, 고속도로 종합분석은 KHCA 전용입니다. [의도된 차이](../KHCS-COMPARISON.md#beta60-엄격-동일화-점검)
- 신호 예제 2·3-1·3-2는 두 파일 형식 왕복에 성공했고 모든 지체가 KHCS 인쇄값과 0.05초/대 미만 차이입니다. LOS는 모두 일치했습니다. Linux Verification2026 1,726줄은 기존 기준과 순서까지 같습니다. [수치와 이전 버전 호환성](../SIGNAL-VERIFICATION.md)
- 실제 PC의 Microsoft Excel 인쇄와 125%·150% 배율은 미실행입니다. Excel 없는 Windows 환경에서 자체 PDF 저장·안내와 취소를 확인했습니다. [PDF 대체 경로](https://github.com/OutsiderStudent/khca-2026/actions/runs/48929685420)
- 배포 ZIP 검사에서 Windows 기본 해상도가 회전교차로 레이아웃 검사의 전제에 맞지 않아, 검사 도구가 화면 해상도를 설정하는 순서를 바로잡았습니다. 재실행에서 회전교차로 Excel과 자동 보행녹색을 통과했습니다. [배포 ZIP 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48932734575) · [검토용 ZIP과 SHA-256](https://github.com/OutsiderStudent/khca-2026/actions/runs/48932734575/artifacts/16598736800)
- 교차로 작업 전 후보 `cc9fc61f`의 CI 7종이 통과했습니다. ZIP 검사는 해상도 설정 순서만 바꾼 `da5fba01`에서 통과했습니다. [정리 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48932412040) · [빌드·Verification](https://github.com/OutsiderStudent/khca-2026/actions/runs/48932411954) · [현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48932411959) · [도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48932411983) · [시설](https://github.com/OutsiderStudent/khca-2026/actions/runs/48932412028) · [통합 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48932412012) · [성능](https://github.com/OutsiderStudent/khca-2026/actions/runs/48932411958)

### 최종 Excel 판정

교차로 11건과 시설 43건을 모두 다시 생성했습니다. 네 가지 허용 차이를 적용해 13/13 도구가 동일 기준을 충족했습니다. 신호 3지의 숫자 공란 8개는 합성 예제로 자료형과 서식을 확인했습니다. 고속도로 표시 규칙 설명 6건, 엇갈림 채택 길이 설명 1건, 대중교통 정류장별 파일 안내 3곳을 반영했습니다. [최종 대조표](../KHCS-COMPARISON.md#beta60-최종-판정)

### 최종 확인

통합 후보 `93a82fc2`에서 전체 CI 7종이 통과했습니다. Windows 빌드·UI와 Linux Verification을 포함합니다. [빌드·Verification](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944596917) · [저장소 정리](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944596992) · [신호 현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944596978) · [신호 도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944596923) · [시설 분석지](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944597004) · [통합 UI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944596905) · [성능](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944596949)

Windows에서 대중교통 예제의 화면 값과 정류장별 XLSX를 대조하고, 본표와 정류장별 자체 PDF가 함께 생성됨을 확인했습니다. 세 모드와 두 창 크기에서 별도 PDF의 표 90행을 추출해 XLSX와 값이 일치함을 확인했습니다. 1280×800·1024×720에서 본표와 별도 출력을 렌더했습니다. 신호 3지 합성 분석지의 RTOR·RTOG 공란은 숫자 자료형과 서식을 확인했습니다. Microsoft Excel 실제 인쇄와 사용자 PC의 125%·150% 배율은 미실행입니다. [대중교통 화면과 파일 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944597004/job/150537328477) · [신호 3지 회귀 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944596978)

1280×800과 1024×720에서 변경 분석지를 렌더했습니다. [고속도로](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944597004/artifacts/16603998332) · [엇갈림](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944597004/artifacts/16603854718) · [대중교통 본표·정류장별 출력](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944597004/artifacts/16604615447) · [신호](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944597004/artifacts/16604203071)

최종 앱 커밋 `1d3a6bb7`의 Windows 배포 ZIP 검사가 통과했습니다. [패키지 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944797197) · [검토용 ZIP과 SHA-256](https://github.com/OutsiderStudent/khca-2026/actions/runs/48944797197/artifacts/16604636282)

### 이전 교차로 Excel 재검사

확정된 참조 범위에 따라 비신호 로그와 회전 부록을 복원했습니다. 비신호 3/3, 회전 2/2가 동일합니다. 신호 6건 중 5건이 동일하며, 3지 예시에서 존재하지 않는 RTOR/RTOG 구간의 자료형·숫자 서식 16건이 남았습니다. 신호 예제 1의 공용차로 출력과 6개 신호 참조의 공란 왕복을 확인했습니다. 교차로 Excel 11건의 프로그램 표시·주석·추가 요소 검사는 0건입니다. [도구별 대조](../KHCS-COMPARISON.md#로그부록-포함-기준-확정-후-최종-대조)

Linux Verification2026은 1,726줄이 기준과 바이트 단위로 같습니다. 시설 86/86, 교차로 22/22가 왕복했습니다. 당시 세 가지 예외만 적용한 엄격 비교에서는 전체 9/13 도구가 동일했습니다.

최신 준비본의 교차로 Excel 캡처는 96 DPI의 1280×800과 1024×720에서 비신호 14쪽, 회전 12쪽, 신호 34쪽입니다. 기존 도로명이 있는 파일에서도 편집한 접근로 도로명이 우선하도록 보완하고, 5지 참조의 명시적 공란은 유지했습니다. 합성 5·6지 Excel에서 부록의 접근로 열 수와 회귀식 값을 확인했습니다. [최신 캡처와 재현 명령](HANDOFF-REPORTS.md)

최종 CI 7종이 통과했습니다. 정리·도면·시설·통합 화면·성능·빌드는 `85553c15`에서 확인했습니다. 도로명 우선순위를 고친 `da30b4b1`의 현시 재검사도 통과했습니다. [정리](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942054387) · [도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942054385) · [시설](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942054406) · [통합 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942054403) · [성능](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942054405) · [빌드](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942054427) · [현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942676229)

최신 패키지 검사와 ZIP 무결성을 `da30b4b1`에서 확인했습니다. [패키지 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942678384) · [검토용 ZIP과 SHA-256](https://github.com/OutsiderStudent/khca-2026/actions/runs/48942678384/artifacts/16603268355)

이전 작업의 Windows 실행에서 이전 인쇄 설정과 숫자 0을 기대한 회귀 검사 및 새 부가차로 기호의 글리프 누락을 발견했습니다. 참조의 인쇄·공란 규칙에 검사를 맞추고, 기존 □에 대각선을 그려 ☒를 추가했습니다. 96 DPI의 1280×800·1024×720에서 LibreOffice로 렌더한 Excel 캡처는 신호 34쪽, 비신호 14쪽, 회전 16쪽입니다. 설치된 Microsoft Excel 인쇄는 미실행입니다. [캡처](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935539636)

패키지는 `4d46a385`에서 통과했습니다. 회전 예제 1·2의 Excel 지체 59.03초/대 F 및 17.46초/대 C, 자동 보행녹색과 ZIP 무결성을 확인했습니다. [패키지 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936030530) · [검토용 ZIP과 SHA-256](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936030530/artifacts/16599992020)

전체 CI 7종은 최초 검사와 수정된 검사 재실행에서 통과했습니다. 정리·도면·시설·공용 화면·성능은 `c2d51303`, 현시는 `4d46a385`, 빌드는 `b53cf0fa`에서 확인했습니다. 두 폭의 교차로 분석지 재촬영은 글꼴 보완 커밋 `1369e891`에서 통과했습니다. [정리](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935362915) · [도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935362993) · [시설](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935362933) · [공용 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935362970) · [성능](https://github.com/OutsiderStudent/khca-2026/actions/runs/48935362916) · [현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936010462) · [빌드](https://github.com/OutsiderStudent/khca-2026/actions/runs/48936153237)

## 변경

| 묶음 | 검토할 변경 |
| --- | --- |
| [P1 #131](https://github.com/OutsiderStudent/khca-2026/pull/131) | 실행 중인 창의 새 탭으로 파일을 열고, 같은 경로는 기존 탭을 활성화합니다. 같은 탭 이름 구분, 넘침, 미확인 배지, 다중 탭 저장 확인을 보완했습니다. 평상시 도구 이름과 검증 상태가 보이고, 높이가 부족하거나 폭 950px 이하일 때 아이콘 모드로 바뀝니다. 1024×720에서 아이콘 14개, 배지, 1점 교차형 경로 등록, 통신 실패 대체 창과 대표 창 재선출을 확인했습니다. |
| [P2 #137](https://github.com/OutsiderStudent/khca-2026/pull/137) | 툴바와 넘침, 숫자 서식, 표 머리글·정렬, 오류 포커스, 빈 결과 안내, 테마와 분석시간대를 보완했습니다. 22개 사례·77지점의 모서리와 접근로 측대 차이는 1024×720에서 최대 0.395px, 1280×800에서 최대 0.582px입니다. |
| [P3 #132](https://github.com/OutsiderStudent/khca-2026/pull/132) | 분석지 순서와 셀 구조·서식, 신호 PHF 두 자리와 PDF 빈칸, 간선 F 행, 표 폭·쪽 나눔, 화면과 분석지의 같은 숫자 표기를 보완했습니다. 해당 비교 단계의 차이는 위 beta.60 배포 준비 범위와 이관 기록에 반영했습니다. |
| [P4 #135](https://github.com/OutsiderStudent/khca-2026/pull/135) | 공용 모션 시간, 모션 줄이기, 작업 탭·아이콘 목록·배지·펼침 목록·안내창·입력·결과 전환, 도면과 재분석 강조를 적용했습니다. 14개 일반 분석 명령에 300ms 지연 진행 표시를 연결했습니다. |
| [P5 #138](https://github.com/OutsiderStudent/khca-2026/pull/138) | 동일 입력의 신호 결과를 재사용하고 결과표 구성과 네이티브 객체 해제를 개선했습니다. 작업 창에서 파일 읽기와 Excel·PDF 쓰기를 백그라운드에서 처리하고 취소할 수 있습니다. 세 교차로 일괄 분석도 중단할 수 있습니다. 결과 도면 지연 생성과 신호 창 갱신을 묶는 실험은 개선이 재현되지 않아 되돌렸습니다. |
| [P6 #134](https://github.com/OutsiderStudent/khca-2026/pull/134) | 압축 단일 파일과 ReadyToRun을 비교하고 자체 포함 다중 파일을 유지했습니다. Windows 덮어 설치에서 설정·최근 파일과 .khca26·.khcm26·.khcs 등록 명령·아이콘이 유지됐습니다. |
| [P7 #136](https://github.com/OutsiderStudent/khca-2026/pull/136) | 14개 도구의 반복 작업, 유효하지 않은 수치 입력과 복구, 합성 KHCS 열기, 파일 경로와 작업 창 안의 현시 화면을 검사했습니다. |

## 실행한 검증

| 환경 | 결과 |
| --- | --- |
| Linux | Verification2026 1,726줄이 기준과 바이트 단위로 일치했습니다. Windows 대상 교차 빌드는 경고 0개, 오류 0개입니다. KHCS 예제 43/43과 beta.56~59 및 기준 main에서 만든 합성 이전 형식 70/70에서 기존 입력·결과를 확인했습니다. [빌드](https://github.com/OutsiderStudent/khca-2026/actions/runs/48843337696) |
| Windows CI · 교차로·공용 | 공용 창, 비신호·회전 화면과 F5, 회전 Excel, 패키지, 파일 연결, 신호 현시·도면을 통과했습니다. [공용 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48843337652) · [현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48843337598) · [도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48843337592) |
| Windows CI · 시설 | 시설 도구 11개 모드별로 넓은·좁은 창에서 입력·결과·설명·오류·분석지 내보내기를 확인했습니다. Ubuntu 종합분석 렌더는 최초 APT 시간 초과 후 같은 커밋의 재실행이 통과했습니다. [시설 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48843337714) · [종합분석 재실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48845198508) |
| Windows CI · 입력 | 숫자 입력 9,246건을 복구·재분석했습니다. 입력 중 대화상자 0건, 분석 실행의 오류 안내 4,810건입니다. 이후 신호를 별도로 936건 다시 검사했습니다. 오류 636건과 허용 300건이 기대와 같았고 936건 모두 복구·재분석했습니다. [후속 신호 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48839344393) · [입력 기록](OVERNIGHT-WORKFLOW-REVIEW.md) |
| Windows CI · 반복 작업 | 14/14 통과. 파일 열기, 교통량 등 1개 입력 수정, 재분석, Excel 저장에 명령 클릭 4~7회, 키 조합 10회, 1.54~4.26초였습니다. 간선도로는 조사 통행시간을 수정했습니다. 같은 교차로 대안을 만들 때 다른 이름으로 저장하면 접근로·현시·기하구조 값을 다시 입력할 필요가 없습니다. [도구별 로그](https://github.com/OutsiderStudent/khca-2026/actions/runs/48843337652/job/150191069989) |
| Linux · 분석지 렌더 | Windows 시설 도구 11개의 Excel과 자체 PDF 106쌍에서 숫자 표시 1,970개를 확인했습니다. 누락 0건입니다. Excel 인쇄 미리보기는 LibreOffice, PNG 변환은 Poppler입니다. |
| Windows CI · 성능과 덮어 설치 | 같은 러너에서 시작·재시작, 6지 열기 50회, 작업 탭·하위 탭 각각 20회, 분석, Excel, 설치 덮어쓰기와 클린 빌드를 비교했습니다. [원자료](https://github.com/OutsiderStudent/khca-2026/actions/runs/48843337606) |

## 화면 검토와 재검사

Windows Server 2025, 96 DPI, 1280×800·1024×720에서 캡처했습니다. PNG 3,149장, GIF 8개와 색인 상대 링크 3,697개를 검사했습니다. 모션 일반·줄이기의 시작·중간·끝 프레임 487장이 포함됩니다. 공용 창과 도구별 대표 화면, 교차로 분석지 첫 쪽을 직접 확인했습니다. [최종 검토 색인](https://github.com/OutsiderStudent/khca-2026/tree/a4eb7d8fd166e569123c45baa3c244ef83d52264/full-review-17f3153b)

| 검토 범위 | 확인한 동작과 재검사 |
| --- | --- |
| 툴팁·메뉴, 탭 이름, 배지, 툴바 | 입력 툴팁은 전환·클릭 후 사라지고 클릭이 전달됐습니다. 같은 파일명 탭은 폴더와 순번으로 구분했습니다. 전환 높이 경계, 아이콘 14개·99+, 툴바 넘침은 공용 창 색인에 있습니다. |
| 숫자, 머리글·열 정렬, 요약, 오류 | 신호 주기, 2차로 서비스교통량 요약, 연결로 판정 열, 보행 유효폭·대기공간, 자전거 분석지 숫자를 보완했습니다. 오류 첫 칸으로 이동하고 해당 세부 조건을 여는 시나리오를 확인했습니다. |
| 창 안 대화상자, 테마·모션 줄이기 | 좁은 창의 대표 계산 과정과 다중 저장 창을 확인했습니다. 날짜 선택 글자와 전환 중간 프레임을 고친 뒤 일반·줄이기에서 확인창, 오류 이동, 분석 진행을 다시 찍었습니다. |
| 도면과 분석지 | 모서리 측대를 먼저 칠해 두께 차이 1px 이내를 확인했습니다. 입구와 도류화 섬은 유지했습니다. Excel·PDF 양식의 차이는 아래에 기록했습니다. [측대 전후](https://github.com/OutsiderStudent/khca-2026/tree/8d9d921c/full-review-bb18c334) |

마지막 신호 현시 검사에서 이전 호출 방식을 사용하던 하네스를 고쳤습니다. 테스트용 단독 창과 실제 작업 창에 해당하는 실행 진입점을 각각 사용해 현시와 도면이 통과했습니다. [검사 수정](https://github.com/OutsiderStudent/khca-2026/commit/17f3153b)

## 분석지 검증 상태

이 보고서의 초기 측정은 통합 17f3153b에 해당합니다. 12월 12일 지시에 따른 분석지 검증은 세 가지 허용 차이만 적용하며, 기존 양식 집계는 기준 기록으로 남깁니다. [결정](../DECISIONS.md#2026-12-12-beta60-분석지-판정) · [비교](../KHCS-COMPARISON.md)

12월 12일 엄격 기준으로 Excel과 PDF 모두 동일 판정까지 끝난 도구는 0개입니다. 고속도로 종합분석은 KHCA 전용이며 회전교차로는 KHCS 참조 파일이 없어 직접 대조를 미실행으로 기록합니다. 시설 예제 43건과 첨부 교차로 4건은 Linux 자체 형식과 KHCS 형식 저장·재열기에서 입력과 계산 결과가 유지됐습니다. KHCS의 방향별 배열 순서를 정렬해 비교했고 신호 1건의 교차로 지체에 약 7.1×10⁻¹⁵초의 부동소수점 차이가 있었습니다. 접근로별 계산값과 LOS는 그대로였습니다. 신호 좌·우 공용 두 사례의 Excel은 참조와 207행 및 병합 237개가 일치합니다. 신호·비신호의 글자 단위 서식 차이는 0개입니다. 나머지 Excel 검토 대상은 신호 103개와 후보에만 값이 있는 속성 7개, 비신호 2개입니다. [대조 집계](../KHCS-COMPARISON.md#beta60-엄격-동일화-점검)

회전교차로 우회로 합산 사유는 계산 과정과 일괄 분석 요약에서 확인합니다. 교통량 0과 우회로·회전부의 동일 진출 안내는 결과 화면의 계산 조건에 있습니다. 비신호교차로의 진출로 누락 안내는 입력 검증·결과 상태에 남겼으며, 신호교차로 보행녹색 출처는 현시 카드에서 확인합니다. 엇갈림의 용량 초과 후보와 권장 길이 판단은 결과 화면과 계산 과정에 있습니다. 시설 도구의 기본값 변경 상태는 입력 카드의 세부 조건에 남겼습니다.

시설 Excel 43건의 대조에서 미분류 차이는 초기 606개에서 동일한 분석일시와 글자 단위 서식까지 검증한 61개입니다. 글자 안의 첨자·서식을 별도로 집계한 뒤 시설 475개 셀에서 10개 셀까지 줄었습니다. 보행 Windows 재검사에서 글꼴에 없던 아래첨자 ₅를 찾았고, ₅·ₒ를 번들 글꼴에 추가한 후 Windows 보행 캡처를 통과했습니다. 다차로도로 4건, 도시부 간선도로 3건, 다이아몬드 2건은 같은 분석일시의 Excel 수정 대상이 0입니다. 세 도구의 PDF 일치는 입증되지 않았습니다. 최신 후보의 시설 43건은 자체 형식과 KHCS 저장·재열기를 통과했습니다. 캡처 실행 14개는 두 창 크기에서 끝났고, Excel 인쇄와 자체 PDF의 쪽 수 차이가 있는 도구는 렌더 검사에서 실패합니다. 신호 예제 1·2에서 각각 5쪽/7쪽, 4쪽/6쪽입니다. [후속 신호 쪽 수](https://github.com/OutsiderStudent/khca-2026/actions/runs/48919232857/job/150455425885) 14개 도구의 분석지 전체를 최신 소스로 재검토한 최종 캡처 세트는 아직 없습니다. [Windows 캡처와 분석지 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48914488837)

좌·우 공용 분석지 회귀의 첫 Windows 실행에서 직진 전용 접근로에 이전 우회전 설정이 남아 입력 검증이 실패했습니다. 도구와 같은 계산을 호출하는 로컬 검사로 접근로 입력과 병합 표의 열 인덱스를 고쳤고, 노면표시·직진 공란·좌회전 용량 확인을 통과했습니다. [첫 Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48919915407/job/150456280140) · [수정 후 통과](https://github.com/OutsiderStudent/khca-2026/actions/runs/48920866430/job/150459468552)

후속 Windows 검사에서 방향별 대기행렬지체의 0을 모두 비웠을 때 합성 3지의 기존 표시 회귀가 실패했습니다. 기존 공란 조건을 되살린 뒤 Linux에서 같은 합성 Excel을 검사해 숫자 0 23칸과 지정 공란 55칸을 확인했습니다. [후속 Windows 로그](https://github.com/OutsiderStudent/khca-2026/actions/runs/48921472469/job/150461479049)

자체 분석지의 중복 빈 행을 정리해 고속도로 종합분석 내장 예제 3건의 LibreOffice 인쇄가 각각 1쪽입니다. Windows의 두 폭 Excel·자체 PDF 쪽 수 검사도 통과했습니다. Excel 문서 속성과 PDF 정보·XMP의 프로그램 표시는 별도 검사합니다. 합성 보고서에서 KHCA 문서 속성은 허용했고 KHCS 속성은 두 형식에서 각각 검출했습니다.

## 미실행

- Windows에서 실제 KHCS 원본 43세트의 안내창 판정은 원본이 Windows CI에 없어 미실행입니다. Windows 합성 열기와 Linux에서 원본 43세트의 입력·계산 결과 왕복은 실행했습니다.
- 회전교차로의 KHCS 분석지 직접 대조는 참조 파일이 없어 미실행입니다. KHCA 자체 Excel·PDF 내보내기와 렌더는 실행했습니다.
- 실제 PC 125%·150%와 Microsoft Excel 인쇄는 최종 검증 단계입니다. 설치된 탐색기의 연결 프로그램 선택 화면과 OS 캐시를 비운 실제 PC 냉시작은 미실행입니다. CI의 파일 연결·열기 명령, 끌어 놓기 전달, 4초 응답 실패 대체 창과 대표 창 재선출은 실행했습니다.
- Wine은 이번 최종 회귀에서 사용하지 않았습니다.

## 검토 순서

작업 창의 열기·저장과 아이콘 모드 → 14개 도구의 입력·오류·결과 → 분석지 잔여 항목 → 모션 줄이기와 성능·설치 순입니다. Claude와 사용자 검토가 끝나면 P1~P6을 beta.60 하나로 배포합니다.

## 통합 17f3153b 전후 측정

Windows Server 2025, 논리 프로세서 4개, 메모리 17,174,360,064 B의 같은 러너에서 기준 `70cb3efe`와 후보를 측정했습니다. 여러 회의 숫자는 중앙값입니다. OS 파일 캐시를 비운 실제 PC 냉시작은 미실행입니다. [측정 로그·상위 20개 파일](https://github.com/OutsiderStudent/khca-2026/actions/runs/48843337606)

| 항목 | 횟수 | 기준 | 후보 |
| --- | --- | ---: | ---: |
| 배포 파일 수 | 게시 1회 | 262 | 262 |
| 압축 전 / ZIP (B) | 게시 1회 | 157,896,134 / 68,807,825 | 158,567,407 / 69,055,249 |
| 첫 시작 / 후속 시작 (ms) | 1회 / 4회 | 3,472.8 / 3,057.6 | 3,090.2 / 3,068.8 |
| 후속 시작 후 작업 집합 (B) | 4회 | 77,731,840 | 79,263,744 |
| 합성 6지 열기 (ms) | 50회 | 2,852.776 | 2,369.198 |
| 작업 탭 / 하위 탭 (ms) | 각 20회 | 87.807 / 160.817 | 78.387 / 151.515 |
| 프로세스의 첫 신호 분석 (ms) | 1회 | 309.944 | 393.922 |
| 예열 뒤 각 신호 문서의 첫 분석 (ms) | 5회 | 156.785 | 268.517 |
| 같은 입력 후속 분석 (ms) | 4회 | 278.101 | 2.169 |
| 계산 엔진 단독 (ms) | 예열 25회 뒤 200회 | 0.2130 | 0.2238 |
| 결과 표시 / 작업 창 갱신 (ms) | 각 5회 | 79.984 / 72.199 | 99.302 / 120.288 |
| 회전교차로 파일 열기 / 첫 분석 (ms) | 10회 / 5회 | 1,128.303 / 215.276 | 1,048.334 / 268.062 |
| Excel 내보내기 (ms) | 5회 | 17.596 | 17.667 |
| 탭 50회 열고 닫은 뒤 작업 집합 증가 (B) | 1회 | 70,430,720 | 17,244,160 |
| 위 작업 뒤 프로세스 핸들 / GDI / USER 증감 | 1회 | -6 / +300 / +450 | -18 / +0 / -1 |
| CI 클린 Release 빌드 (ms) | 3회 | 7,186.007 | 7,827.833 |
| 덮어 설치 후 기존 형식 파일 열기 (ms) | 1회 | 6,063 | 5,954.8 |

같은 입력의 재분석은 빨라졌고, 새 문서의 첫 신호 분석은 156.785→268.517ms로 늘었습니다. 계산 엔진은 1ms 미만이며 결과 표시와 작업 창 갱신 구간이 늘었습니다. 회전교차로의 첫 분석과 클린 빌드도 길어졌습니다. 클린 빌드에는 러너 대기와 화면 검사 시간이 포함되지 않습니다.

| 자체 포함 게시 방식 | 파일 수 | 압축 전 (B) | ZIP (B) | 후속 시작 4회 (ms) |
| --- | ---: | ---: | ---: | ---: |
| 기본 다중 파일 | 262 | 158,567,407 | 69,055,249 | 3,068.8 |
| 압축 단일 파일 | 8 | 73,057,481 | 63,294,011 | 3,290.3 |
| ReadyToRun | 262 | 167,167,983 | 73,466,391 | 3,031.95 |

기본 다중 파일에 한국어 위성 어셈블리가 있고 PDB·XML 문서는 0개입니다. 덮어 설치 뒤 설정·최근 파일과 .khca26·.khcm26·.khcs의 열기 명령·아이콘이 유지됐습니다. 후보에서 새 형식 합성 파일은 6,175.7ms에 열렸습니다.
