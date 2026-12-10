# beta.60 성능 측정

Windows 시작 측정은 별도 Windows 사용자 세션에서 실행 중인 KHCA를 모두 닫은 뒤 `scripts/measure-desktop-startup.ps1 -App <실행 파일> -Repeats 5`로 재현합니다. 입력 대기와 작업 창 제목 감지 시간을 별도로 기록합니다. 첫 실행과 이후 실행을 분리해 해석하며, 작업 창 제목 감지는 실제 첫 렌더 프레임 측정과 구별합니다.

| 항목 | beta.59 | beta.60 | 환경 |
| --- | --- | --- | --- |
| 배포 파일 수 | 262 | 262 | 같은 Linux SDK에서 Windows x64 교차 게시 |
| 압축 전 크기 | 157,633,728 B | 157,682,368 B | 게시 디렉터리 합계 |
| 압축 크기 | 66,525,499 B | 66,543,376 B | Python ZIP deflate 레벨 6 |
| 냉시작·재시작 | 미실행 | 미실행 | Windows 실측 필요 |
| 큰 신호 파일 열기·분석·탭 전환·내보내기 | 미실행 | 미실행 | 같은 Windows CI·합성 입력으로 비교 필요 |
| 메모리·탭 50회 후 자원 | 미실행 | 미실행 | 작업 집합과 핸들 변화 측정 필요 |
| CI 경과 시간 | 미실행 | 미실행 | 동일 러너에서 반복 후 중앙값 비교 필요 |

Ubuntu 렌더러 설치에는 APT 다운로드 재시도를 적용합니다. 캐시, 무거운 탭 지연 생성, 파일 입출력의 비동기 작업 및 분석 결과 재사용은 화면과 저장 경로를 따로 검증해야 합니다.

### 배포 옵션 비교

| 옵션 | 파일 수 | 압축 전 | ZIP |
| --- | ---: | ---: | ---: |
| 기존 공개 beta.59 자산 | 262 | 157,863,398 B | 68,794,986 B |
| 자체 포함 교차 게시 기준 | 262 | 157,633,728 B | 66,525,499 B |
| 통합 후보 자체 포함 | 262 | 157,682,368 B | 66,543,376 B |
| 단일 파일 내부 압축 시험 | 8 | 72,804,128 B | 62,744,476 B |
| ReadyToRun 시험 | 262 | 164,827,840 B | 70,064,411 B |

표의 공개 자산과 교차 게시 ZIP은 런타임 패치와 압축 도구가 다릅니다. 앞뒤 비교는 동일 SDK와 ZIP 도구의 교차 게시 두 행을 사용합니다. 변형 빌드의 Windows 동작이 검증될 때까지 자체 포함 다중 파일을 기본으로 유지합니다.

### 큰 파일 20개

| 파일 | 기준 B | 통합 후보 B |
| --- | ---: | ---: |
| PresentationFramework.dll | 16,128,272 | 16,128,272 |
| System.Windows.Forms.dll | 13,564,168 | 13,564,168 |
| System.Private.CoreLib.dll | 13,175,088 | 13,175,088 |
| PresentationCore.dll | 8,542,480 | 8,542,480 |
| System.Private.Xml.dll | 7,997,752 | 7,997,752 |
| System.Windows.Forms.Design.dll | 5,564,720 | 5,564,720 |
| coreclr.dll | 4,995,376 | 4,995,376 |
| D3DCompiler_47_cor3.dll | 4,741,504 | 4,741,504 |
| System.Linq.Expressions.dll | 3,676,464 | 3,676,464 |
| KHCA-2026.dll | 3,474,432 | 3,521,024 |
| System.Windows.Forms.Primitives.dll | 3,012,880 | 3,012,880 |
| System.Data.Common.dll | 2,861,320 | 2,861,320 |
| WindowsBase.dll | 2,255,112 | 2,255,112 |
| Microsoft.DiaSymReader.Native.amd64.dll | 2,195,504 | 2,195,504 |
| System.Private.DataContractSerialization.dll | 2,083,088 | 2,083,088 |
| System.Security.Cryptography.dll | 2,050,320 | 2,050,320 |
| wpfgfx_cor3.dll | 1,951,504 | 1,951,504 |
| clrjit.dll | 1,778,480 | 1,778,480 |
| System.Net.Http.dll | 1,730,824 | 1,730,824 |
| ReachFramework.dll | 1,603,856 | 1,603,856 |
