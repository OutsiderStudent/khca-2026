# 사용자 결정

## 도구별 결정 찾기

- **공통** · [방위 표기](#방위-표기) · [노면표시](#노면표시)
- **신호** · [12월 2~4일 작업 기준](#12월-2일부터-4일까지) · [12월 7일 황색·교통량·신호 운영·보행녹색·분석지](#신호-입력과-분석지)
- **비신호** · [실무 배포 승인](#2026-12-05) · [양방향정지 용어](#khcs-11-교환과-용어)
- **회전** · [실무 배포·6지·AP 표기](#2026-12-06)
- **배포·작업 방식** · [릴리스의 의미와 중단 기준](#배포와-작업-방식)

## 2026-11-29~2026-12-01

| 날짜 | 결정 | 근거 PR 또는 브랜치 |
| --- | --- | --- |
| 2026-11-29 | 왼쪽 분석 목록은 방향키로 이동만 하고, 클릭이나 Enter·Space로 연다. | `claude/nav-enter-to-open` |
| 2026-11-29 | 최근 파일 목록을 추가한다. | `claude/recent-files` |
| 2026-11-29 | 디자인 캔버스 두 건(UI 시안, 애니메이션 레퍼런스)을 반영한다. 정리한 기준과 적용 상태는 [UI 시안 이식 기준](../design-references/khca-2026-ui-spec.md)에 있다. | `claude/design-khca-ui` |
| 2026-11-29 | 소스 저장소 `khca-2026`을 공개로 바꾸고, 실행파일을 이 저장소의 GitHub 릴리스로 배포한다. 소스와 실행파일에 편람 기준값이 들어 있고 편람 재사용 권리 확인은 끝나지 않은 상태에서 사용자가 공개를 결정했다. (처음에는 별도 공개 배포 저장소를 골랐다가 같은 날 기존 저장소 공개로 바꿨다.) | `claude/auto-update` |
| 2026-11-29 | 새 버전은 시작할 때 확인해 알리고, 사용자가 "지금 업데이트"를 고르면 내려받아 저장 여부를 확인한 뒤 재시작해 설치한다. | `claude/auto-update` |
| 2026-11-29 | 상단 메뉴 막대와 오른쪽 결과 패널은 시안과 달리 유지한다. | `claude/design-khca-ui` |
| 2026-11-29 | 버튼은 보라색 알약 모양, 입력칸·카드는 10px 모서리로 한다(캔버스 첫 줄 레이아웃 레퍼런스 기준). | `claude/ui-polish` |
| 2026-11-29 | 프로그램 글꼴을 나눔스퀘어로 바꾼다. OFL 규정에 따라 이름을 바꾼 `KHCA Square`로 실행파일에 넣는다(`dotnet/Desktop2026/Fonts/README.md`). 버튼·카드에 옅은 그림자를 둔다. | `claude/ui-polish` |
| 2026-11-29 | 다크 모드와 글꼴 선택은 하지 않는다. 같은 날 추가하기로 했다가 취소했다. 화면은 밝은 테마 하나로 유지한다. | 없음 |
| 2026-11-30 | 저작권 점검 권장안을 따른다: 디컴파일 유래 코드 삭제, 노면표시 직접 작도, 배포 앱에서 KHCS 베타 비교 제거(검증 프로젝트에만 유지), 공개 저장소 기록 정리. | `claude/cleanup-modules` |
| 2026-11-30 | KHCS 베타 비교 기능을 화면에서 없앤다. 계산 엔진과 검증 코드는 남기고, 편람 결과가 없는 엇갈림 베타 전용 결과는 표시한다. | `claude/ui-polish` |
| 2026-11-30 | Windows 기본 대화상자·메시지 상자·버튼·체크 상자를 프로그램 디자인으로 바꾼다. 파일 열기·저장 창과 고대비 모드는 Windows 기본을 유지한다. | `claude/release-beta5` |
| 2026-11-30 | 신호교차로 방향을 화면과 평면도에서 SB·NB·EB·WB로 표기한다. 계산 엔진 메시지와 KHCS 파일의 한글 방향명은 유지한다. | `claude/release-beta5` |
| 2026-11-30 | 새 분석 시작값(0 제외)이 그대로인 입력칸에 "(기본값)"을 표시한다. 단, 현시 황색 칸은 숫자만 표시한다(2026-12-07, [#99](https://github.com/OutsiderStudent/khca-2026/pull/99)). | `claude/release-beta5` |
| 2026-11-30 | KHCM 2013 교차로 도면(신호·비신호·회전)과 신호 현시 입력 방식을 반영한다. 유료 프로그램 화면은 기능만 참고하고 모양은 따라 하지 않는다. | `claude/signal-drawing-2013`, `claude/intersection-drawings`, `claude/signal-phase-2013` |
| 2026-11-30 | 모든 분석도구에 신호교차로처럼 오른쪽 분석 결과 패널(핵심 값·서비스수준·내보내기)을 둔다. 표 안 문구는 기본 가운데 정렬. 새 신호교차로 분석은 4지(접근로마다 좌·직·직우 3차로, 방향별 4현시)로 시작. 현시 입력은 2013 순서(카드 → 편집할 현시 시간 → 이동표)로, 평면도에서 차로 추가·삭제. | `claude/dialog-button-edges` (PR #12) |
| 2026-11-30 | 신호교차로가 2026 편람 조건으로 실제 분석되는지 검증한다([검증 기록](SIGNAL-VERIFICATION.md)). 노면표시는 도로교통법 시행규칙 별표 6(진행방향 537) 도안을 따른다. | `claude/dialog-button-edges` (PR #12) |
| 2026-12-01 | 신호교차로 37개 수정 요청에 답한다: 평균접근지체·조사시간 유지, 버스·화물차 구분 입력 후 중차량 합산, 5·6지 새 분석 버튼 삭제, 접근로·교통량 입력을 방향별 탭(SB→WB→NB→EB, 5·6지 포함)으로, 갈래는 8방위 45°·최대 6지, 우회전 신호가 없으면 우회전은 비보호 색, 예제는 편람 예제만, 교통량 소수점 제거, 분석 시트는 편람 양식 또는 KHCS 결과 내보내기 양식(양식 수령 후). | `claude/signal-ui-overhaul` (PR #14) |
| 2026-12-01 | 분석지는 편람 양식을 따르고, 없으면 KHCS 결과 내보내기 양식을 참고한다. 편람 부록 B에 신호교차로 양식이 없어 8장 3.4절 분석 과정과 예제 〈분석과정〉의 5단계 순서로 xlsx·pdf를 직접 만든다. 참고용 KHCS 내보내기 샘플은 저장소에 넣지 않고, KHCS 실행 파일은 디컴파일하지 않는다. | `claude/analysis-sheets` (PR #16) |
| 2026-12-01 | 애니메이션은 마지막 단계에 넣는다. 그때까지 모든 애니메이션을 끈다(`MotionClock.Enabled => false`, 코드는 남김). 새 애니메이션을 추가하지 않는다. | `claude/signal-followups` |
| 2026-12-01 | 디자인 효과·요소 이름은 오르르디자인 자료실(https://orrd.co.kr/archive)의 항목 이름(이징, 메뉴 모양, Form 요소, 배경·이미지·커서·텍스트 효과 등)을 기준으로 해석한다. 색은 참고하지 않는다. 애니메이션을 넣는 단계에서 위치별 효과를 이 용어로 지시받는다. | `claude/signal-workspace` |

## 12월 2일부터 4일까지

| 날짜 | 결정 | 근거 |
| --- | --- | --- |
| 2026-12-02 | 문서 탭 이동은 Ctrl+Page Up/Down으로 하고, 분석 결과 카드에는 교통량·지체·서비스수준을 표시한다. | [#18](https://github.com/OutsiderStudent/khca-2026/pull/18) · [beta.14](release-notes/0.1.0-beta.14.md) |
| 2026-12-02 | 5·6지 신호교차로는 접근로별 보호 이동과 편집한 유도선을 자체 형식으로 저장한다. | [beta.15](release-notes/0.1.0-beta.15.md) |
| 2026-12-03 | 신호교차로 분석지는 계산 과정과 중간값을 검증할 수 있는 시트로 제공한다. | [#22](https://github.com/OutsiderStudent/khca-2026/pull/22) · [#23](https://github.com/OutsiderStudent/khca-2026/pull/23) · [beta.19](release-notes/0.1.0-beta.19.md) |
| 2026-12-04 | 현시에서 지정한 보행녹색은 신호 분석 입력으로 반영하고 그 선택을 화면에 표시한다. | [#37](https://github.com/OutsiderStudent/khca-2026/pull/37) · [#38](https://github.com/OutsiderStudent/khca-2026/pull/38) · [beta.24](release-notes/0.1.0-beta.24.md) |

## 2026-12-05

| 날짜 | 결정 | 근거 |
| --- | --- | --- |
| 2026-12-05 | 비신호교차로의 실무 배포를 승인한다. 사용자 Windows 실기, KHCS 자체 파일 재열기와 신규 20건 대조는 별도 검증으로 남긴다. | [#67](https://github.com/OutsiderStudent/khca-2026/pull/67) · [beta.44](release-notes/0.1.0-beta.44.md) · [비신호교차로 정책](UNSIGNALIZED-ANALYSIS-POLICY.md) |

## 2026-12-06

### 방위 표기

| 날짜 | 결정 | 근거 |
| --- | --- | --- |
| 2026-12-06 | 회전교차로를 실무 배포로 전환하고 도구 목록과 열기의 검증 전 표시를 제거한다. | [#85](https://github.com/OutsiderStudent/khca-2026/pull/85) · [beta.49](release-notes/0.1.0-beta.49.md) |
| 2026-12-06 | 회전교차로는 8방위 도면과 최대 6개 갈래를 지원한다. 5·6지 적용 근거는 정책 문서에만 두고 화면·분석지·일괄 분석 결과에는 5·6지 안내를 표시하지 않는다. | [#85](https://github.com/OutsiderStudent/khca-2026/pull/85) · [beta.49](release-notes/0.1.0-beta.49.md) · [회전교차로 정책](ROUNDABOUT-ANALYSIS-POLICY.md) |
| 2026-12-06 | 모든 분석 도구에서 방위는 SB·WB 등 영문 약어로 표시한다. 회전교차로 분석지는 KHCS 양식에 맞춰 AP 번호를 유지한다. | [#85](https://github.com/OutsiderStudent/khca-2026/pull/85) · [beta.49](release-notes/0.1.0-beta.49.md) |

## 2026-12-07

### 노면표시

| 날짜 | 결정 | 근거 |
| --- | --- | --- |
| 2026-12-07 | 세 교차로의 도면은 벡터 노면표시를 쓰고 차로 구성 카드·노면표시 선택창은 beta.48 그림을 유지한다. 회전교차로 선택창의 유턴 조합은 확장하지 않는다. | [#86](https://github.com/OutsiderStudent/khca-2026/pull/86) · [#92](https://github.com/OutsiderStudent/khca-2026/pull/92) · [beta.50](release-notes/0.1.0-beta.50.md) |

### 신호 입력과 분석지

| 날짜 | 결정 | 근거 |
| --- | --- | --- |
| 2026-12-07 | 신호 분석 결과의 현시도 교체를 취소하고 beta.50 결과 화면을 유지한다. | [#94](https://github.com/OutsiderStudent/khca-2026/pull/94) |
| 2026-12-07 | 새 분석·신규 현시 황색 기본값은 3초로 두고 기존 값은 보존한다. 황색 입력칸에는 숫자만 표시한다. | [#96](https://github.com/OutsiderStudent/khca-2026/pull/96) · [#99](https://github.com/OutsiderStudent/khca-2026/pull/99) · [beta.51](release-notes/0.1.0-beta.51.md) · [beta.52](release-notes/0.1.0-beta.52.md) |
| 2026-12-07 | 진출 갈래가 없는 이동류의 교통량 입력을 차단한다. 4지 이하에서 유턴 열은 유턴 차로가 있을 때 표시한다. 기존 파일에 유턴 교통량이 남은 경우 편집을 위해 열을 표시한다. | [#96](https://github.com/OutsiderStudent/khca-2026/pull/96) · [#101](https://github.com/OutsiderStudent/khca-2026/pull/101) · [beta.51](release-notes/0.1.0-beta.51.md) · [beta.53](release-notes/0.1.0-beta.53.md) |
| 2026-12-07 | 우회전 운영은 상시 우회전과 적신호시 우회전 금지 중에서 선택한다. 보행 차단 없음은 횡단보도 입력으로, 전용신호는 현시의 우회전 지정으로 자동 판정한다. | [#101](https://github.com/OutsiderStudent/khca-2026/pull/101) · [beta.53](release-notes/0.1.0-beta.53.md) |
| 2026-12-07 | 신호 운영 카드를 현시 시간·이동 탭에 통합한다. 비보호 좌회전과 적신호시 우회전 금지는 탭의 토글, 우회전 보행녹색은 현시 카드에서 설정한다. | [#103](https://github.com/OutsiderStudent/khca-2026/pull/103) · [beta.54](release-notes/0.1.0-beta.54.md) |
| 2026-12-07 | 현시 지정 보행녹색에 횡단보도 길이가 있으면 경찰청 업무편람의 최소 보행시간(7초 + 길이/보행속도, 올림)을 적용한다. 지정 현시의 녹색 합을 상한으로 둔다. | [#98](https://github.com/OutsiderStudent/khca-2026/pull/98) · [beta.52](release-notes/0.1.0-beta.52.md) |
| 2026-12-07 | 신호 Excel 분석지는 KHCS 양식으로 맞춘다. 해당 없음·미입력·미산정과 지정된 교통량·중차량·차로별 이동류·증분지체의 0은 빈칸, 경사 보정 등의 0은 숫자로 표시한다. 초기대기행렬은 차로당 평균을 표시한다. | [#39](https://github.com/OutsiderStudent/khca-2026/pull/39) · [#98](https://github.com/OutsiderStudent/khca-2026/pull/98) · [beta.52](release-notes/0.1.0-beta.52.md) |
| 2026-12-07 | 신호 현시 탭의 이동표는 카드로 감싸고 머리글을 구분한다. | 사용자 요청 · 신호교차로 현시 탭 이동표 정리 |

### KHCS 1.1 교환과 용어

| 날짜 | 결정 | 근거 |
| --- | --- | --- |
| 2026-12-07 | KHCS 1.1 신호의 차로 유형 9(좌·우 공용)를 읽고 쓴다. 코드 8(좌·직·우)과 화살표·원형 녹색을 보존한다. | [#111](https://github.com/OutsiderStudent/khca-2026/pull/111) |
| 2026-12-07 | 비신호 양방향정지 화면·분석지·설명은 배분된 차로, cSH, cR = cSH − V, 평균운영지체 d, 교통량 가중 운영지체 (참고)를 사용한다. 교차로 요약은 지체가 가장 큰 차로와 평균운영지체 d를 각각 표시한다. | [#111](https://github.com/OutsiderStudent/khca-2026/pull/111) |
| 2026-12-07 | RTOR2 분석주기는 유효진입시간 + 보행녹색으로 현행 유지한다. 표 8-40(393쪽), 편람 예제 1(470쪽) 및 KHCS 1.1 대조와 일치한다. | [#111](https://github.com/OutsiderStudent/khca-2026/pull/111) |
| 2026-12-07 | 1차로 좌·우 공용의 지체는 직진 자리에 좌회전을 넣어 산정한다(KHCS 1.1 준용, 편람 좌·우 별도 절차 없음). | [#111](https://github.com/OutsiderStudent/khca-2026/pull/111) |
| 2026-12-07 | 적색 우회전으로 나뉜 우회전 전용차로의 초기대기 보정은 X < 1이고 f < 1일 때만 KHCS 1.1 재현식을 준용한다. 대기행렬이 남으면 적색 우회전 차량의 대기지체를 보존하도록 기존 표 8-45(401쪽)를 적용한다. 방향 가중의 근거는 식 8-35(400쪽)를 참고한다. | [#111](https://github.com/OutsiderStudent/khca-2026/pull/111) |
| 2026-12-10 | 횡단보도 없는 직·우 공용차로의 적색 우회전은 현행 유지한다. 비교 사례에서 KHCS 1.1의 RTOR1·RTOR2는 16.0초·17.3초, KHCA는 0초·33.3초다. 결과 동일, 분석지 2.2 표기만 다름. KHCS 분할 근거 확인 시 재검토한다. | | [#129](https://github.com/OutsiderStudent/khca-2026/pull/129) |

### 배포와 작업 방식

| 날짜 | 결정 | 근거 |
| --- | --- | --- |
| 2026-12-07 | 릴리스는 GitHub 배포와 앱 업데이트를 뜻한다. 공개 베타의 정식판 전환은 별도 결정이다. | [#109](https://github.com/OutsiderStudent/khca-2026/pull/109) · [beta.55](release-notes/0.1.0-beta.55.md) · [배포 절차](RELEASING.md) |
| 2026-12-07 | 검사 코드·입력 오류는 PR에 원인을 기록하고 수정 후 진행한다. 프로그램 결함, 계산·파일 왕복 차이, 배포 절차 실패, 판단이 필요한 사양 문제는 중단하고 보고한다. | [#103](https://github.com/OutsiderStudent/khca-2026/pull/103) · [#105](https://github.com/OutsiderStudent/khca-2026/pull/105) · [#107](https://github.com/OutsiderStudent/khca-2026/pull/107) |
| 2026-12-07 | beta.55는 저장소 정리, 파일 분리, CI 조정, 공통 기반을 순서대로 병합한 뒤 한 번 배포한다. | [#105](https://github.com/OutsiderStudent/khca-2026/pull/105)~[#109](https://github.com/OutsiderStudent/khca-2026/pull/109) · [beta.55](release-notes/0.1.0-beta.55.md) |
| 2026-12-07 | PR에서는 바뀐 화면만 캡처하고 전체 세트는 배포 때 게시한다. 무거운 화면 검사는 관련 경로가 바뀐 PR과 배포 후보에서 실행한다. | [#107](https://github.com/OutsiderStudent/khca-2026/pull/107) · [beta.55](release-notes/0.1.0-beta.55.md) |
| 2026-12-07 | 실제 Windows 125%·150% 화면과 Microsoft Excel 인쇄는 전체 도구의 최종 검증 단계로 이관한다. | [#104](https://github.com/OutsiderStudent/khca-2026/pull/104) · [beta.54](release-notes/0.1.0-beta.54.md) |

## 대중교통 정차시간

| 날짜 | 결정 | 근거 PR |
| --- | --- | --- |
| 2026-12-08 | 대중교통 정차시간은 편람 811~812쪽 본문·표 15-7·부록 A 정의에 따라 산정한다. 예제 1 표의 인쇄값(정류장 10: 56.44초)과는 다르다. 예제 4~6은 KHCS 1.1과 일치한다. | [#115](https://github.com/OutsiderStudent/khca-2026/pull/115) |

## 엇갈림 설계 길이

| 날짜 | 결정 | 근거 PR |
| --- | --- | --- |
| 2026-12-08 | 엇갈림 설계 길이는 밀도 LOS와 용량을 모두 만족하는 최소 길이로 한다. 밀도만 만족하는 길이는 용량 초과로 안내한다(편람 150~153쪽 예제 1: 300m. KHCS 1.1은 200m). | [#117](https://github.com/OutsiderStudent/khca-2026/pull/117) |

## 결과 표시

| 날짜 | 결정 | 근거 |
| --- | --- | --- |
| 2026-12-08 | 모든 분석도구의 결과는 표시값으로 다시 판정해도 같은 서비스수준이 되도록 표시한다. 기준값이 좋은 등급에 포함되면 작을수록 좋은 지표는 올림, 클수록 좋은 지표는 버림으로 표시하며 엄격 부등식은 반대로 처리한다. 용량·서비스 교통량은 버린다. 판정과 표시는 1e-9로 정리한 같은 값으로 한다. 고정 자릿수로 등급을 표현할 수 없는 경계에서만 최대 소수 3자리까지 늘리고 분석지에 기준을 같은 자릿수로 표시한다. 설계용 올림과 파일 저장값은 제외한다. | [결과 표시 규칙](RESULT-DISPLAY.md) |

## 2026-12-08

| 날짜 | 결정 | 근거 |
| --- | --- | --- |
| 2026-12-08 | 교차로 외 11개 도구는 실무진이 반복 사용을 확인하고 사용자가 따로 지시할 때까지 도구 목록에 ‘(검증 전)’을 표시한다. | [화면 구성 기준](UI-PATTERNS.md) · [#125](https://github.com/OutsiderStudent/khca-2026/pull/125) |
