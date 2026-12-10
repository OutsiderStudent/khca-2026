# beta.59 이후 아침 검토

## 변경과 완료한 것

| 초안 | 변경 및 재현 |
| --- | --- |
| [A · #131](https://github.com/OutsiderStudent/khca-2026/pull/131) | 실행 중인 창의 새 탭으로 다중 파일 열기, 기존 탭 재선택, 최소화 복원, 검증 전 보조 문구, 열린 탭 수와 미확인 배지, 높이 기반 아이콘 모드. Windows UI의 workspace-open 검사에서 합성 .khcm26·.khcs를 열어 재현합니다. |
| [B · #132](https://github.com/OutsiderStudent/khca-2026/pull/132) | Excel·PDF 비교 스크립트와 Excel 공통 인쇄 속성. 공통 속성은 43/43 일치했고, 같은 KHCA 입력에서 적용 전후 셀 값 차이는 0건입니다. [예제별 Excel·PDF 차이](https://github.com/OutsiderStudent/khca-2026/blob/codex/overnight-integration/docs/OVERNIGHT-REPORT-AUDIT.md#예제별-실행-결과) |
| [통합 · #133](https://github.com/OutsiderStudent/khca-2026/pull/133) | 두 변경을 합치고 96 DPI, 1280×800·1024×720 Windows 캡처 경로를 추가했습니다. [반복 분석 흐름과 단축 제안](https://github.com/OutsiderStudent/khca-2026/blob/codex/overnight-integration/docs/OVERNIGHT-WORKFLOW-REVIEW.md) |

시작 기준은 #129가 병합된 main 70cb3efe와 공개 beta.59입니다. 이후 작업은 초안 세 개에 담았습니다.

## 검증

- **Linux**. Verification2026의 실행 출력 1,726줄이 기준 main과 순서까지 일치했습니다. KHCS 1.1 예제 43세트와 제공 신호·비신호 사례 2세트는 KHCA 저장·재열기 후 입력과 계산 결과가 모두 유지됐습니다. beta.58에서 만든 신호·회전 합성 파일 2건은 한글·공백·물결표가 있는 260자 초과 경로에서 왕복했습니다.
- **Linux LibreOffice**. KHCA Excel을 PDF로 렌더링한 43세트를 대조했습니다. 공통 81쪽에 픽셀 차이가 있었고 17세트에서 22쪽이 대응하지 않았습니다. KHCA 자체 PDF의 직접 대조는 미실행입니다.
- **Windows CI**. A의 UI 검사에서 실제 두 번째 프로세스의 파일 전달과 최소화 복원, KHCS 중복 탭 선택, 13개 탭 배지, 모션 줄이기, 높이 739/741px 경계를 확인했습니다. 대표 창이 요청을 받을 수 없으면 합성 프로젝트가 별도 창에서 열렸고, 모션을 켠 조건의 배지 바운스도 캡처했습니다. [Windows 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48580618671)
- **Windows CI**. B의 회전·비신호 화면 검증과 신호 현시·도면, 공용 화면 검사가 통과했습니다. [빌드](https://github.com/OutsiderStudent/khca-2026/actions/runs/48576935452) · [현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48576935283) · [도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48576935424) · [공용 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48576935447)

## 통합 Windows 캡처

[화면 및 분석지 색인](https://github.com/OutsiderStudent/khca-2026/tree/3fd287be8f0051b6bf275c289b026ae193c453ca/full-review-24edeca9)에는 14개 도구와 공통 화면의 PNG 2,807장이 있습니다. Windows Server 2025 96 DPI 캡처, 현시 검사의 보조 렌더와 KHCA 분석지 페이지를 포함합니다.

- [공용 화면과 파일 전달](https://github.com/OutsiderStudent/khca-2026/actions/runs/48580618671), [회전·비신호 화면과 Linux 검증](https://github.com/OutsiderStudent/khca-2026/actions/runs/48580619005), [신호 현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48580618802), [신호 도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48580618642)이 통과했습니다.
- [11개 도구 화면 검사와 페이지 렌더](https://github.com/OutsiderStudent/khca-2026/actions/runs/48577738689)가 통과했습니다. 도시부 간선도로의 Ubuntu 렌더 도구 설치에 실패해 해당 작업만 두 번째 시도에서 통과했습니다. Windows에서는 도구별 오류·저장 확인을 열고 Tab 순회를 기록했습니다. PHF 0, 길이 빈칸, 보행량·자전거도로 폭 음수, 중차량비 초과와 배차 숫자 오류를 비롯한 기존 시나리오를 실행했습니다. 예제별 미촬영 항목은 캡처 색인에 적었습니다.

## 아침에 고를 것

1. **아이콘 모드**. 기본안은 기존 폭 조건에 창 높이 740px를 더하는 것입니다. Git에서 원래 높이 상수는 확인되지 않았습니다.
2. **분석지**. 기본안은 공통 인쇄 설정을 적용하고, 시설별 표 구조의 대조와 개편은 별도로 진행하는 것입니다.
3. **PHF 일괄 적용**. 기본안은 기존처럼 적용 직후 상태 표시와 취소를 제공하는 것입니다.
4. **열기 전달 실패**. 기본안은 최대 4초 내 확인을 받지 못하면 별도 창을 여는 것입니다.
5. **1점 교차형 KHCS 초안**. 기본안은 가져온 원본 경로만 창에서 기억하는 것입니다.
6. **통신 실패 이후의 대표 창**. 기본안은 별도 창을 독립 상태로 두고 원래 창이 닫힌 뒤 다음 실행이 대표 창을 다시 선출하게 하는 것입니다.

선택지, 이유, 변경 파일은 [아침 선택](https://github.com/OutsiderStudent/khca-2026/blob/codex/overnight-integration/docs/DECISIONS-PENDING.md#아침-선택)에 적었습니다.

## 발견한 결함과 차이

- 이전 코드에 폭 950px 기준 아이콘 모드가 남아 있었지만 1024×720에서는 작동하지 않았습니다. 높이 조건을 추가했습니다.
- A의 첫 Windows 회전교차로 검사에서 새 분석 선택창 텍스트에도 열린 탭 수가 붙었습니다. 회전교차로를 연 뒤 새 분석 선택창을 열면 재현됩니다. 도구 목록의 접근성 텍스트와 선택창에 표시하는 제목을 분리했습니다. [수정 커밋](https://github.com/OutsiderStudent/khca-2026/commit/224282d6) · [첫 검사 로그](https://github.com/OutsiderStudent/khca-2026/actions/runs/48576386097)
- 통합 신호 현시 검사는 중복 열기에 이전 안내창이 뜬다는 기대 때문에 실패했습니다. 73db6c6b에서 다른 탭에서 출발해 창 없이 기존 탭으로 이동하고 탭 수가 유지되는지 확인하도록 검사했습니다. [첫 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48577738886) · [갱신 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48580618802)
- 코드 점검에서 1점 교차형 KHCS를 신호교차로 초안으로 열 때 원본 경로 등록 전에 반환하는 흐름을 찾았습니다. 같은 .khcs를 다시 열 때 기존 탭을 찾지 못할 수 있습니다. 합성 픽스처가 없어 Windows 재현은 미실행이며, 원인과 수정 위치를 아침 선택에 적었습니다.
- 별도 창의 mutex 핸들이 원래 창 종료 후에도 유지될 가능성을 코드에서 확인했습니다. 기존 창 종료 후 후속 파일 실행의 Windows 재현은 미실행입니다. 원인과 대안은 아침 선택에 적었습니다.
- KHCS 분석지와의 셀 위치·병합·글꼴·문구 차이는 남아 있습니다. 43세트 기준 서식 속성 41,986건이 다릅니다. 분석지의 LOS 표시와 RTOR 분할 표기에는 기존 사용자 결정을 적용합니다. [도구별 비교](https://github.com/OutsiderStudent/khca-2026/blob/codex/overnight-integration/docs/KHCS-COMPARISON.md#분석지-셀인쇄-설정-대조)

## 남은 일과 미실행 검증

- 동일 입력의 회전교차로 KHCS 분석지 대조는 미실행(파일 없음)입니다.
- 전체 14개 도구의 클릭·입력 수 실측과 비정상값 5종의 입력→오류→수정→재계산 전수 검사는 미실행입니다. 43세트 비교에서 경고창의 표시 여부를 판정하는 Windows UI 검증은 미실행입니다.
- Windows에서 대표 창이 통신할 수 없는 경우는 합성 예제로 확인했습니다. 실제 UI 무응답 상태, Explorer에서 다중 파일을 동시에 열 때와 사용자·관리자 경계의 교차 실행은 미실행입니다.
- 1024×720 시작 화면, 일부 공통 메뉴 및 파일 대화상자의 전수 캡처는 미실행입니다. 신호교차로 분석지는 합성 Excel과 편람·합성 사례의 KHCA 자체 PDF 페이지를 담았습니다.
- 실제 PC 125%·150%와 Microsoft Excel 인쇄는 최종 단계로 이관합니다.

## 검토 순서

파일 열기와 배지 → Windows 캡처 → Excel 인쇄 속성과 시설별 양식 차이 → 남은 검증과 아침 선택 순서로 확인합니다.
