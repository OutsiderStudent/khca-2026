# KHCA 2026 · beta.59 이후 통합 화면 검토

통합 빌드 **24edeca9**와 현시·배지 추가 확인 빌드 **4e03faa5**, Windows Server 2025 CI, 96 DPI. 창은 1280×800과 1024×720입니다. 배지 경계 및 기존 화면 검사의 다른 크기는 파일 끝의 실제 캡처 크기로 표시했습니다. Excel·PDF 페이지는 KHCA 출력만 Linux에서 150 DPI로 렌더링했습니다.

| 도구 | 파일 색인 | PNG |
| --- | --- | ---: |
| 공통 창·배지·메뉴 | [common](./common/index.md) | 21 |
| 신호교차로 | [signal](./signal/index.md) | 218 |
| 비신호교차로 | [unsignalized](./unsignalized/index.md) | 51 |
| 회전교차로 | [roundabout](./roundabout/index.md) | 167 |
| 고속도로 기본구간 | [highway](./highway/index.md) | 318 |
| 엇갈림구간 | [weaving](./weaving/index.md) | 138 |
| 연결로 접속부 | [connector](./connector/index.md) | 238 |
| 연결로-일반도로 결합부 | [diamond](./diamond/index.md) | 277 |
| 고속도로 종합분석 | [corridor](./corridor/index.md) | 161 |
| 다차로도로 | [multilane](./multilane/index.md) | 153 |
| 2차로도로 | [twolane](./twolane/index.md) | 328 |
| 도시부 간선도로 | [arterial](./arterial/index.md) | 151 |
| 보행자시설 | [pedestrian](./pedestrian/index.md) | 155 |
| 자전거도로 | [bicycle](./bicycle/index.md) | 206 |
| 대중교통 | [transit](./transit/index.md) | 225 |

전체 **2,807장**입니다.

## 실행 기록

- [공용 화면·실행 중 두 번째 파일 열기·모션 줄이기](https://github.com/OutsiderStudent/khca-2026/actions/runs/48580618671)
- [11개 시설의 입력·결과·계산 과정·예상 대화상자·분석지](https://github.com/OutsiderStudent/khca-2026/actions/runs/48577738689)
- [회전·비신호 화면](https://github.com/OutsiderStudent/khca-2026/actions/runs/48577738720) · [신호 현시·비보호·PHF](https://github.com/OutsiderStudent/khca-2026/actions/runs/48580618802)

## 미수록 시나리오

- 배지의 색 강조, 바운스 중 프레임과 아이콘 전환은 Windows CI 캡처입니다. 연결 실패로 별도 창이 열리는 동작은 검사 로그에서 확인했습니다. 연결 프로그램과 탐색기 끌어놓기는 미실행입니다.
- 최근 합성 파일이 표시된 넓은 시작 화면과 일부 파일·도움말 메뉴를 담았습니다. 좁은 시작 화면과 설정, 버전·라이선스, 키 안내, 열기·저장·다른 이름 저장 화면 전수는 미실행입니다.
- 회전교차로와 비신호교차로 분석지는 Windows에서 내보낸 편람 예제를 렌더링했습니다. 신호교차로는 합성 Excel과 편람·합성 사례의 KHCA 자체 PDF 렌더를 포함했습니다. 인터랙티브 조작은 아침 보고서의 검증 상태를 참고합니다.
- 고객·사용자 자료와 KHCS 원본 또는 그 비교 이미지가 들어 있지 않습니다.
