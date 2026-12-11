# KHCA 2026 beta.60 통합 작업 보고

기준은 공개 beta.59와 main `70cb3efe`입니다. P1~P7은 초안으로 열어 두었고, [통합 #133](https://github.com/OutsiderStudent/khca-2026/pull/133)에서 변경을 합쳤습니다.

## 완료한 것과 남은 일

| 묶음 | 반영한 내용 | 남은 일 |
| --- | --- | --- |
| [P1 · #131](https://github.com/OutsiderStudent/khca-2026/pull/131) | 탭 중간 줄임, 아이콘·경로 툴팁·넘침 목록, 4개 그룹의 도구 목록, 최근 파일 수정 시각, 공통 창 제목·메뉴, 다중 탭 저장 대상 선택. 1점 교차형 원본 경로 등록과 별도 창의 mutex 보유를 수정했습니다. 같은 제목·파일명에는 폴더와 순번을 추가하고 최근 파일 행에 도구 아이콘을 표시합니다. | 탐색기 연결 프로그램·끌어놓기·실제 UI 무응답, 레거시 검사 하네스의 전환과 다중 저장 화면 전수 검증 |
| [P2 · #137](https://github.com/OutsiderStudent/khca-2026/pull/137) | 공용 툴바 순서·넘침, 네 도구의 다른 이름으로 저장, 일부 토글·정수 표기·결과 요약, 계산 창의 너비와 선택색, 회전·비신호 분석시간대 표시, 결합부 독립 결과의 해당 없음 안내, 종합분석 충격파 속도 열과 연결로 판정 칸을 수정했습니다. 엇갈림의 KHCS 비교를 별도로 표시하고 비신호 차로 설정을 닫으면 입력표를 다시 그립니다. | 숫자·표·오류·화면 14개 도구의 전체 점검 |
| [P3 · #132](https://github.com/OutsiderStudent/khca-2026/pull/132) | PDF A4 방향·여백·빈칸 정책, Excel 글꼴·테두리·채우기와 띠 텍스트, 신호 PHF 2자리, 간선도로 F 기준과 표본 수, 보행량 대입식과 종합분석 충격파 속도 자릿수를 수정했습니다. Windows 자체 PDF 레이아웃과 Excel은 기존 공통 분석지 데이터 정의를 사용합니다. | KHCS와 Excel 셀 단위 완전 일치, Excel 인쇄와 PDF 페이지 배치의 직접 대조, 회전교차로 KHCS 분석지(파일 없음) |
| [P4 · #135](https://github.com/OutsiderStudent/khca-2026/pull/135) | 모션 줄이기 사용자 설정, 공용 시간 토큰, 노브·탭 전환, 툴바 호버·누름 색 전환을 적용했습니다. 통합 브랜치에서 배지도 프로그램 설정에 연결했습니다. | 나머지 화면별 모션, 20회 전환 지연과 효과별 프레임·GIF |
| [P5 · #138](https://github.com/OutsiderStudent/khca-2026/pull/138) | 빈 결과 패널의 반복 갱신 감소, FF·FFF 표시, WinForms 이름 가림·nullable 경고 정리, APT 재시도와 Windows 시작 계측 경로를 추가했습니다. | 무거운 탭 지연 생성, 비동기 I/O, 도면 캐시, 전체 자원 측정과 CI 시간 비교 |
| [P6 · #134](https://github.com/OutsiderStudent/khca-2026/pull/134) | ZIP 구조 확인, 배포 크기와 상위 파일 집계, 압축 단일 파일·ReadyToRun 교차 게시 시험을 했습니다. Windows CI용 덮어 설치 회귀 검사를 추가했습니다. 자체 포함 다중 파일은 현재 기본입니다. | 최종 배포 ZIP과 실제 PC의 탐색기 기본 앱 설정 확인 |
| [P7 · #136](https://github.com/OutsiderStudent/khca-2026/pull/136) | 로컬 Windows에서 KHCS 가져오기 안내 건수를 파일명 없이 집계하는 검사와 합성 실행 경로를 추가했습니다. 합성 6지 11개 대안의 작업 탭·하위 탭 각 20회, 50회 열고 닫기, 분석과 Excel 내보내기 계측을 추가했습니다. | 실제 원본 43세트의 Windows 안내 판정, 반복 조작 수·비정상 입력 전수, 교차로와 공용 창의 남은 상태 |

## 1차 검증 기준

- **Linux**. P1~P7과 통합 코드에서 Verification2026 출력은 기준 1,726줄과 순서까지 일치했습니다. Windows 대상 교차 빌드도 성공했습니다. 교차 빌드 컴파일 경고는 기준 12건에서 0건으로 줄었습니다.
- **Linux 분석지**. KHCS 예제 43세트는 KHCA 저장·재열기 후 입력과 계산 결과가 43/43 유지됐습니다. 합성 신호 PHF 적용 셀 12개가 0.87과 `0.00` 형식입니다. Excel 공통 인쇄 설정은 43/43 일치하지만, 셀 서식 속성 차이는 41,986건에서 **31,037건**으로 줄었고 셀 위치 기준 값 차이 **6,302건**이 남았습니다. 위치 차이로 생긴 값 차이도 이 집계에 포함됩니다.
- **Windows CI**. 통합 코드 `f3e7eb68`에서 [빌드와 교차로 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48593719781), [공용 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48593719820), [신호 도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48593719710)이 통과했습니다. 화면 검사에서 당시 1024×720의 도구 아이콘 14개, 1점 교차형 중복 열기 방지, 파일 전달 실패 후 별도 창과 대표 창 재선출을 확인했습니다. 합성 KHCS 1개 열기는 안내 0건이었습니다.
- **이전 통합 Windows CI**. 통합 코드 `cef26f59`의 [빌드](https://github.com/OutsiderStudent/khca-2026/actions/runs/48597628286), [공용 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48597628501), [현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48597628361), [도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48597628299)이 통과했습니다. [Linux 기준 출력](https://github.com/OutsiderStudent/khca-2026/actions/runs/48597628286)도 1,726줄이 일치했습니다.
- **후속 Windows CI**. 통합 `81f22860`의 Windows 빌드·공용 화면·현시·도면과 결합부 화면 검사가 통과했습니다. [빌드](https://github.com/OutsiderStudent/khca-2026/actions/runs/48671097970), [공용 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48671097940), [현시](https://github.com/OutsiderStudent/khca-2026/actions/runs/48671097947), [도면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48671097958), [시설 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48671097977), [계측·덮어 설치](https://github.com/OutsiderStudent/khca-2026/actions/runs/48671097938) 링크에서 결과를 볼 수 있습니다. 교통량 저장 그리드 해제 후 `82e2dd79`의 Windows 계측과 신호 현시 검사가 통과했습니다. [Windows 계측](https://github.com/OutsiderStudent/khca-2026/actions/runs/48672753819)과 [현시 재검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48672753824)
- **캡처**. 14개 도구 및 공용 화면의 대표 장면과 시설 도구 11개의 넓은·좁은 창 모드별 검사를 포함해 2,486장을 게시했습니다. 통합 `f3e7eb68` Windows CI 96 DPI 캡처, P1 `d9ad1570` 업데이트 안내 2장, 최종 통합 `cef26f59` 현시 검사의 보완 화면 35장, KHCA 분석지의 Linux 렌더가 들어 있습니다. [캡처 색인](https://github.com/OutsiderStudent/khca-2026/tree/444ee3207901ca0af9675f685ad00871fe0c62e3/full-review-f3e7eb68) · [같은 파일명 탭 후속 캡처](https://github.com/OutsiderStudent/khca-2026/tree/823e1445b32b038e120d996a9c33f38a06968e64/full-review-bf796e19) · [시설 결과 후속 캡처](https://github.com/OutsiderStudent/khca-2026/tree/2a87e2251ee8775cb92a00e3bd80afae9f380e6c/full-review-798da32c) · [후속 통합 빌드의 대표 화면 84장](https://github.com/OutsiderStudent/khca-2026/tree/c67677bc43c202b3374a9f73f599c6698dd7ff78/full-review-81f22860)
- **덮어 설치**. Windows에서 같은 경로에 후보 파일을 덮은 후 두 설정 파일의 SHA256과 두 파일 형식의 등록 명령·아이콘을 확인했습니다. 합성 4지 파일 제목 표시까지 기준 4,479.6ms, 후보 4,903.0ms로 각 1회입니다. [Windows 덮어 설치 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48666578839)
- **성능**. Windows에서 시작 시간과 별도로 합성 6지·대안 11개의 전후 계측을 실행했습니다. 아래 수치는 신호 입력 툴팁·글꼴, 툴바 아이콘 및 5·6지 저장 그리드 해제를 보완한 후보 `82e2dd79`입니다. [시작 시간 측정](https://github.com/OutsiderStudent/khca-2026/actions/runs/48593376220) · [6지 작업 계측](https://github.com/OutsiderStudent/khca-2026/actions/runs/48672753819)

시설 도구 11개의 Windows 모드별 캡처 작업은 모두 통과했습니다. 같은 실행의 Linux 분석지 렌더도 통과했습니다. Windows에서 내보낸 Excel·PDF를 로컬 Linux에서 150dpi로 다시 렌더해, 시설 도구 11개의 두 창 크기 색인에 추가했습니다. 바이트가 같은 페이지의 중복을 제외한 시설 분석지 이미지는 204장입니다. [시설 도구 모드별 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48593720025)

## 2차 변경과 확인

- **Windows 이상값 검사**. 14개 도구의 입력과 종합분석·다차로 소구간 편집창을 포함한 9,120건에서 입력 복원 뒤 모두 재분석했습니다. 엇갈림 경사 길이 여섯 건은 안내 뒤 포커스가 이동하지 않아 P2에서 연결을 고쳤습니다. 최신 반복 실측의 명령 클릭은 도구당 4~7회, 키 조합 10회, 편집 1건이며 14/14 Excel을 저장했습니다. [이상값 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48691993771) · [소구간 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48695318251) · [반복 실측](https://github.com/OutsiderStudent/khca-2026/actions/runs/48750436775)

- **공용 모션 후속**. 탭 닫기, 입력 오류, 아이콘 모드 전환의 Windows GIF를 추가했습니다. 아이콘 모드 목록이 150px로 돌아오는 사례는 사용자가 설정한 폭을 기억하도록 수정했습니다. 별도 #131 Windows 화면에서 220px로 복원됨을 확인했습니다. [목록 네 상태](https://github.com/OutsiderStudent/khca-2026/tree/3c7548ee/full-review-96224085/workspace/navigation) [후속 모션 GIF](https://github.com/OutsiderStudent/khca-2026/tree/8f10f717/full-review-7bc559b4/motion/gifs)

- **최신 Linux 후보**. 통합 `ba8144a3`는 Windows 대상 교차 빌드 오류·경고 0건이고, Verification2026 출력 1,726줄이 기준과 순서까지 일치했습니다. [최신 후보](https://github.com/OutsiderStudent/khca-2026/commit/ba8144a3)
- **Excel과 PDF**. 앞 Windows 후보의 시설 분석지 106쌍에서 숫자 표시를 확인해 자전거 분석지의 쉼표와 자릿수가 다른 5개 위치를 고쳤습니다. 후속 Windows 출력의 자전거 예제 6개를 두 크기로 내보낸 12쌍은 숫자 표시 488칸에 누락이 없었습니다. 다차로·보행의 수식 근거를 반영한 Linux Excel 집계는 43/43 왕복, 같은 표시 237개, 의도된 차이 605개, 검토 대상 180개입니다. Windows `ba8144a3`의 시설 Excel·PDF 106쌍은 숫자 표시 1,970칸에 누락이 없고, KHCS와 PDF 43건의 쪽 수가 일치했습니다. 대응하는 95쪽에는 렌더 차이가 남았습니다. Linux LibreOffice로 인쇄한 넓은 창 Excel 53건은 자체 PDF와 용지 방향이 모두 같고, 쪽 수는 42건이 같습니다. [인쇄 대조](OVERNIGHT-REPORT-AUDIT.md#시설-분석지-excel-인쇄-렌더-재확인) [분석지 검토](https://github.com/OutsiderStudent/khca-2026/pull/132)
- **Windows 성능**. 통합 `4b99a5ef`에서 기준→후보 첫 분석은 332.297→474.164ms로 각 1회였고, 같은 입력의 후속 네 번 중앙값은 297.340→2.506ms였습니다. 후속 실행에서도 첫 분석 240.466→262.306ms, 후속 네 번은 163.292→2.335ms였습니다. 두 실행에서 각각 50회 탭 열기·닫기 뒤 후보의 GDI·USER 증가는 모두 0이었습니다. [Windows 계측](https://github.com/OutsiderStudent/khca-2026/actions/runs/48748337446)
- **모션 캡처**. 세부 조건, 결과 오래됨, 재분석 강조, 미확인 배지의 Windows 3프레임 GIF 4개를 게시했습니다. 탭 닫기와 입력 오류는 별도 중간 프레임을 검증합니다. [모션 GIF](https://github.com/OutsiderStudent/khca-2026/tree/b45dff3b/full-review-8ec77cd9/motion/gifs)

- **P1**. 새 저장 확장자를 `.khca26`으로 바꾸고, 두 자체 확장자의 열기·최근 파일·탐색기 등록을 유지했습니다. 이전 파일의 첫 저장은 동명 새 사본을 만들고, 사본이 이미 있으면 확인합니다. 탭의 글자 폭과 공통 이름 줄임을 보완하고 두 창 크기의 이름 검사를 추가했습니다. [구현](https://github.com/OutsiderStudent/khca-2026/commit/c7fc745a)
- **P2**. 신호의 비정시 분석시간대를 선택형 분 필드로 저장하고, 비신호 새 문서는 00:00으로 시작합니다. 정시·비정시·KHCS 왕복을 Linux에서 검사했습니다. Linux에서 beta.59 읽기 코드에 이전 확장자를 붙인 새 파일을 읽혀 09:00을 확인했습니다. [구현](https://github.com/OutsiderStudent/khca-2026/commit/fb271a8a)
- **P3**. 신호의 미입력 일반사항을 두 출력 모두 빈칸으로 맞추고 엇갈림의 밀도·V/c 표시를 통일했습니다. Linux의 `.khcs → .khca26 → 재열기`에서 43/43 입력·결과가 유지됐습니다. 시설 예제 43세트의 Excel을 다시 비교해 서식 속성 31,037건, 셀 위치 기준 값 6,302건이 남은 상태를 확인했습니다. [빈칸 수정](https://github.com/OutsiderStudent/khca-2026/commit/9e50137a) · [왕복 검사](https://github.com/OutsiderStudent/khca-2026/commit/b5913c61) · [엇갈림 표시](https://github.com/OutsiderStudent/khca-2026/commit/6a282928)
- **P4**. 화면별 모션과 모션 줄이기 대체를 설계 문서에 기록했습니다. 전체 효과 구현과 프레임·GIF는 미실행입니다. 모션 줄이기는 보기 메뉴에서 설정합니다. [모션](UI-PATTERNS.md#모션)
- **P6**. 덮어 설치 검사에 두 자체 확장자와 KHCS 등록, 새 확장자 열기 옵션을 추가했습니다. 이번 변경의 Windows 덮어 설치는 미실행입니다. [스크립트 수정](https://github.com/OutsiderStudent/khca-2026/commit/c3725f5e)
- **P5**. Linux 교차 게시 후보 파일은 262개, 전체 157,706,432 B, ZIP 66,551,581 B였습니다. 기준은 각각 262개, 157,633,728 B, 66,525,499 B입니다. 2차 Windows 성능 재계측은 이 Linux 결과에 포함되지 않습니다. [성능 표](PERFORMANCE.md#2차-windows-x64-게시-크기)
- **P7**. Linux에서 한글·공백·물결표가 포함된 344자 합성 경로의 입력 및 결과 왕복을 확인했습니다. 시설 도구의 오류 수정 후 재분석 검사를 추가했습니다. 14개 도구별 한 번씩 편집·재분석·Excel 저장을 실행했고, 입력칸별 이상값 검사와 복제 작업의 클릭 계측은 별도로 추적합니다. [반복 작업 실측](OVERNIGHT-WORKFLOW-REVIEW.md#windows-반복-작업-계측) · [재분석 검사](https://github.com/OutsiderStudent/khca-2026/commit/8b8b341a)

**이번 Windows에서 확인한 범위**. P1의 셸 열기 단계에서 `.khca26`, `.khcm26`, `.khcs`가 통과했습니다. 통합 `b0f9ce11`의 파일 열기·배지 단계에서 이전 파일 원본 보존, 새 사본 저장, 최근 파일 등록과 덮어쓰기 취소가 통과했습니다. 그 실행 전체는 새 커밋의 CI로 교체됐습니다. [Windows 파일 연결](https://github.com/OutsiderStudent/khca-2026/actions/runs/48676456252) · [작업 창 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48676903148)

신호 도면과 안내창 16장을 직접 확인했습니다. 3~6지 도면의 접근로 라벨과 도류화 상태를 볼 수 있었으며, 확인한 캡처에 처리되지 않은 오류창은 없었습니다. 도면 자체 폭은 640px입니다. [캡처](https://github.com/OutsiderStudent/khca-2026/tree/36cb416210ba0188d0bc13d05512f89624e20510/full-review-b0f9ce11) · [Windows 신호 도면 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48676903339)

기존 통합 Windows 빌드에서 내보낸 PDF 중 고속도로 기본구간 6건과 간선도로 3건을 KHCS PDF와 로컬에서 비교했습니다. 9건 모두 렌더 차이가 있었고 6건은 쪽 수가 달랐습니다. [PDF 비교](KHCS-COMPARISON.md#pdf-페이지-비교)

Windows의 최신 P1 독립 검사에서 1024×720·1280×800 작업 창, 탭 이름과 파일 변환을 다시 확인했습니다. 이 캡처는 아이콘 모드를 복원하기 전의 화면입니다. [P1 캡처 9장](https://github.com/OutsiderStudent/khca-2026/tree/a4b525ab/full-review-525ee231) · [Windows 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48677394785) · [Windows build·Linux Verification](https://github.com/OutsiderStudent/khca-2026/actions/runs/48677394723)

#137에서 모서리 측대를 포장보다 먼저 그리도록 변경했습니다. 비신호는 같은 렌더러에 적용됩니다. 회전교차로와 결합부 개요도는 각각 다른 경계선과 도형을 사용합니다. 기존 도면의 4지 표본은 접근로 약 2.1px, 모서리 약 3.9px였습니다. 수정 후 창 크기별 22개 사례·77지점에서 최대 차이는 1024×720에서 0.244px, 1280×800에서 0.582px였습니다. 640px 렌더 12쌍의 바깥 윤곽과 도류화 섬이 있는 6쌍의 섬 채움 위치도 각각 일치했습니다. [측대 수정과 검사](https://github.com/OutsiderStudent/khca-2026/pull/137#교차로-측대-두께) · [전후 캡처](https://github.com/OutsiderStudent/khca-2026/tree/8d9d921c/full-review-bb18c334)

Windows 시작 시간 재계측에서 첫 제목 표시는 3,236.9 → 3,070.1ms, 재시작 중앙값은 3,064.75 → 3,058.7ms였습니다. 6지 50회 작업의 기준 실행은 3분 한도에 걸렸습니다. 다음 실행에 진행 기록을 추가하고 한도를 5분으로 바꿨습니다. [측정 표](PERFORMANCE.md#2차-windows-시작-재측정) · [1차 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48676903314) · [재실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48678841447)

### 자체 반복 검토

| 회차 | 범위 | 확인한 문제 | 조치 |
| --- | --- | ---: | --- |
| 1 | P1 · Windows build·signal-phases | 2 | 비신호와 신호의 저장 후 일반 재열기 검사가 각각 이전 경로를 열었습니다. 일반 합성 검사 파일은 `.khca26`으로 옮기고 이전 파일 호환 검사는 유지했습니다. [build](https://github.com/OutsiderStudent/khca-2026/actions/runs/48676456252) · [signal-phases](https://github.com/OutsiderStudent/khca-2026/actions/runs/48676456363) · [수정](https://github.com/OutsiderStudent/khca-2026/commit/0d247911) |
| 2 | P1 및 통합 · Linux 회귀·왕복과 Windows 캡처 일부 | 0 | 1,726줄, 43건 왕복, 작업 창의 이전 파일 호환, 신호 도면·안내창 캡처 16장을 확인했습니다. 전체 Windows 시각 검토는 남았습니다. |
| 3 | #137 · Windows 측대 실측 | 1 | 포장에 가려진 5·6지 다각형 변을 실측에 포함해 12개 지점이 어긋났습니다. 측대 폭 밖 양쪽에서 배경과 포장이 확인되는 노출 구간을 재검사해 차이 1px 기준을 통과했습니다. [최초 실측](https://github.com/OutsiderStudent/khca-2026/actions/runs/48678774425) · [검사 수정](https://github.com/OutsiderStudent/khca-2026/commit/09e8aa05) · [재실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48680018131) |

## 발견한 결함과 확인한 범위

- 전체 Windows 화면 검사의 도구 선택 배경이 첫 프레임부터 목적 행에 있었습니다. 문서 준비 전에 모션이 시작돼 무거운 화면 전환 중 200ms가 지났습니다. 입력·결과 화면을 붙이고 갱신한 뒤 이전 행에서 새 행으로 모션을 시작하도록 바꿨습니다. 모션 줄이기는 첫 프레임부터 목적 행이어야 합니다. [실패 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48754681847)

- 업데이트 안내에서 한 줄짜리 변경 항목을 제목으로 잘못 읽었습니다. 실제 제목만 배포 페이지로 연결하도록 고쳤습니다. [수정](https://github.com/OutsiderStudent/khca-2026/commit/d9ad1570) · [P1 현시 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/48594574690)
- 첫 P1 Windows 현시 검사에서 넓은 창의 결과 카드가 숨겨졌고, 업데이트 내용 검사는 기존 텍스트 입력 컨트롤을 기대했습니다. 결과 패널은 1280px에서 유지되도록 보정했고 새 읽기 전용 레이블을 검사하도록 바꿨습니다. [첫 Windows 실패](https://github.com/OutsiderStudent/khca-2026/actions/runs/48589983807)
- P2에서 별도 기록 토글이 추가되자 현시 검사가 화면의 첫 토글을 보행녹색으로 잘못 선택해 두 항목이 실패했습니다. 색·정렬·설명 8개 조건은 그대로 검사하고, 보행녹색 항목을 이름으로 찾도록 바꿨습니다. [재현](https://github.com/OutsiderStudent/khca-2026/actions/runs/48595910196) · [수정](https://github.com/OutsiderStudent/khca-2026/commit/0b130431) · [재실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/48597628361)
- P2를 통합하면서 세 기존 도구의 저장 경로 변수 이름이 달라 다른 이름으로 저장 호출이 컴파일되지 않았습니다. 기존 각 도구의 저장 처리 안에 분기를 추가해 통합 교차 빌드를 다시 통과했습니다. [수정 커밋](https://github.com/OutsiderStudent/khca-2026/commit/64e47550)
- 같은 제목과 파일명의 합성 문서 두 개를 연 직후 Windows 검사가 기존 탭 설명을 읽었습니다. 파일 경로 등록이 끝날 때 탭을 즉시 갱신하도록 보완했습니다. [재현](https://github.com/OutsiderStudent/khca-2026/actions/runs/48666924675) · [수정](https://github.com/OutsiderStudent/khca-2026/commit/bf796e19) · [통과](https://github.com/OutsiderStudent/khca-2026/actions/runs/48669013095)
- 최초 6지 계측용 입력은 별도 녹색 분기의 교통량이 빠져 Linux 사전 검사에서 분석이 거부됐습니다. 저장·재열기와 분석지 생성이 통과한 리포지터리 합성 입력으로 교체했습니다. [입력 교체](https://github.com/OutsiderStudent/khca-2026/commit/9ed3bf86)
- 기준과 후보 모두 합성 6지 탭 50회 후 GDI가 300개, USER가 약 450개 늘었습니다. 주소로 열고 닫기를 반복한 결과이며 메모리 누수 원인 전체를 아직 특정하지 못했습니다. 신호 입력 툴팁 두 경로, 제목·주기 글꼴, 툴바 아이콘을 명시적으로 해제한 뒤 GDI 증가는 0개로 줄었습니다. USER 객체는 여전히 300개 늘어 부모가 없는 5·6지 교통량 저장 그리드에도 수명 관리를 추가했습니다. [첫 수정](https://github.com/OutsiderStudent/khca-2026/commit/dcc22aeb) · [저장 그리드 수정](https://github.com/OutsiderStudent/khca-2026/commit/be8844b9)
- 결합부의 빈 독립 결과에 안내문을 붙였지만, Windows 캡처에서 자동 스크롤 컨테이너가 안내문을 덮고 있었습니다. 그 컨테이너를 함께 숨기고, 사용자에게 보이는 최상위 컨트롤이 안내문인지 검사합니다. [수정](https://github.com/OutsiderStudent/khca-2026/commit/18198f6c) · [검사](https://github.com/OutsiderStudent/khca-2026/commit/b4e2fa34)
- 보행자도로 예제 1의 대입식에 있던 `1,827.00`을 공용 보고서 정의에서 `1,827`로 수정했습니다. Linux에서 새 Excel과 공용 대입식을 확인했습니다. [수정](https://github.com/OutsiderStudent/khca-2026/commit/f2a40bc2)
- 신호 현시의 사이드바 없는 창은 신호 화면 검사와 도면 렌더 경로에서도 생성됩니다. 일반 작업 창의 신호 도구 생성은 `AnalysisWindows.ShowAnalysis`를 통해 작업 창에 올라갑니다. 기존 현시 검사 전체를 작업 창 하네스로 이전하는 일은 미완료입니다.

## 전후 측정

| 항목 | 기준 교차 게시 | 후보 | 환경 |
| --- | ---: | ---: | --- |
| 배포 파일 수 | 262 | 262 | 같은 SDK, Windows x64 자체 포함 |
| 압축 전 크기 | 157,633,728 B | 157,682,368 B | Linux 교차 게시 |
| ZIP | 66,525,499 B | 66,543,376 B | Python ZIP deflate 레벨 6 |
| Windows 첫 실행 | 3,301.10ms | 3,044.70ms | 작업 창 제목 감지, 각 첫 표본 |
| Windows 재시작 | 3,038.25ms | 3,036.20ms | 이후 각 4회 중앙값 |
| 시작 직후 메모리 | 77,901,824 B | 78,757,888 B | 작업 집합, 이후 각 4회 중앙값 |
| 6지 열기, 50회 중앙값 | 2,158.84ms | 1,971.98ms | 합성 6지 반복 열기 |
| 분석 실행, 5회 중앙값 | 211.30ms | 200.84ms | 같은 6지 대안 |
| 작업 탭·하위 탭, 각 20회 중앙값 | 68.55ms · 118.35ms | 63.91ms · 110.12ms | 대안 11개, 작업 호출부터 UI 갱신까지 |
| Excel 내보내기, 5회 중앙값 | 10.72ms | 17.53ms | 여러 표가 있는 합성 6지 |
| 50회 후 작업 집합·프로세스 핸들 | +68,390,912 B · −8 | +15,130,624 B · −8 | 같은 파일을 반복해 열고 닫음 |
| 50회 후 GDI·USER 객체 | +300 · +450 | 0 · +300 | 툴팁·글꼴·아이콘 해제 보완 후 |
| CI build 작업 시간 | Windows 7분 20초 · Linux 49초 | Windows 6분 32초 · Linux 78초 | 서로 다른 러너의 각 1회 기록. 큐 대기 제외, 반복 비교 미실행 |

Windows Server 2025 러너는 논리 프로세서 4개, 메모리 약 16GB입니다. 시작 비교는 기준 70cb3efe와 후보 23e4a714의 실행 각각 5회입니다. 캐시를 비운 냉시작은 미실행입니다. 압축 단일 파일은 Windows ZIP 63,060,305 B로 작아졌지만, 후보보다 재시작이 약 251ms 길고 작업 집합이 약 71MB 컸습니다. ReadyToRun은 재시작에서 약 16ms 줄고 ZIP이 약 3.73MB 커졌습니다. Windows 실행 검증과 비교 범위는 [성능 측정](https://github.com/OutsiderStudent/khca-2026/blob/codex/overnight-integration/docs/PERFORMANCE.md)에 기록합니다.

CI 시간은 기준 main과 후보 `f3e7eb68`의 build 작업 기록입니다. 동일 러너 반복 측정은 미실행입니다. [기준 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48565237716) · [후보 CI](https://github.com/OutsiderStudent/khca-2026/actions/runs/48593719781)

## 이번에 적용한 결정과 검토할 항목

1. 신호 분석시간대는 자체 파일에 분을 선택 저장합니다. 정시는 기존 표현을 유지하고, KHCS 사본의 정시 변환을 알립니다.
2. KHCS 양식의 목표는 수정할 차이 0으로 유지합니다. 도구별 표 정의를 근거에 맞춰 고치는 방식을 기본으로 두었습니다.
3. PHF 범위는 현재 도구별 계산·교환 기준 유지가 기본입니다.
4. 패키지는 런타임과 시작 시간 검증을 마칠 때까지 자체 포함 다중 파일을 기본으로 둡니다.
5. 반복 분석의 단축은 현재 다른 이름으로 저장 흐름을 유지합니다. 대안 복제와 교통량 붙여넣기는 전수 계측 뒤 검토합니다.

결정 근거와 코드 위치는 [beta.60 기본안](https://github.com/OutsiderStudent/khca-2026/blob/codex/overnight-integration/docs/DECISIONS.md#beta60-기본안과-확인-범위), 분석지 잔여 수치는 [KHCS 비교](https://github.com/OutsiderStudent/khca-2026/blob/codex/overnight-integration/docs/KHCS-COMPARISON.md#beta60-분석지-재대조)에 있습니다.

## 미실행과 검토 순서

Windows 실제 PC 125%·150% 배율과 Microsoft Excel 인쇄는 최종 단계로 이관합니다. 교차로·공용 창의 나머지 상태와 모션 프레임·GIF, 원본 43세트의 Windows 안내창 판정이 남았습니다. 반복 분석의 도구별 실측은 완료했습니다. 원본 자료와 비교 이미지는 로컬에만 뒀습니다. [14개 도구의 반복 입력 위치와 단계 단축 제안](https://github.com/OutsiderStudent/khca-2026/blob/codex/overnight-integration/docs/OVERNIGHT-WORKFLOW-REVIEW.md)

| 범위 | 남은 검증과 이유 |
| --- | --- |
| 3~4 · 작업 창 | 연결 프로그램 선택 대화상자와 탐색기 끌어 놓기, 실제 UI 정지 주입, 작업 창 기반으로 바꾸지 않은 현시 하네스 및 공용 대화상자 전수. 셸 열기와 통신 실패 대체 창은 독립 시나리오로 확인했습니다. |
| 5 · 화면 일관성 | 14개 도구 입력·표·오류 정책 전수와 신호 직접 입력 시간대의 Windows 시각 검증. 일부 기능만 적용되어 전체 규칙의 완료 판정이 남았습니다. |
| 6 · 분석지 | Excel 서식과 PDF 페이지 차이의 해소. 회전교차로 KHCS 분석지와 Windows 실제 PC의 Microsoft Excel 출력은 각각 파일 없음과 최종 단계 이관입니다. |
| 7~8 · 모션 | 문서에 적용 예정으로 표시한 효과, 프레임·GIF, 모션이 켜진 상태의 키 입력 지연 계측. |
| 9~13 · 성능·패키지 | 지연 생성·비동기 입출력·도면 캐시 후보와 같은 러너 반복 CI 시간 비교. Windows 6지 장시간 기준 실행과 새 확장자의 덮어 설치는 재검사 결과가 필요합니다. |
| 14~15 · 점검·캡처 | 숫자 칸의 이상값 검사 집계와 편집 후 분석 품질 확인, 나머지 통합 화면. 실제 KHCS 43세트의 Windows 입력 경고는 Windows에 로컬 원본이 없어 미실행입니다. |
| 16~17 · 보고·검토 | 측정한 전후 값과 검토한 화면만 기록했습니다. 모든 화면에 대한 반복 시각 검토 완료 판정은 남았습니다. |

작업 창 저장과 열기 → 공통 툴바와 시간대 → 분석지 잔여 차이 → 모션 줄이기와 성능·설치 순으로 검토합니다. 검증과 Claude 검토 완료 뒤 P1~P6을 beta.60으로 한 번에 배포하는 안이 기본입니다. P1·P2 우선 배포가 대안입니다.
