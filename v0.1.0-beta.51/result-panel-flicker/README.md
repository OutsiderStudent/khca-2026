# 결과 카드 입력 중 깜빡임 검증

Windows Server 2025, 1280×800, 96 DPI. 검증 커밋 `2f1b3ab0888decb27efd02e03ce387d3f407f12b`. [실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47729756933)

문서 두 개를 연 뒤 교차로명에 한글 열 글자를 입력했습니다. 카드 참조, 최종 제목, 분석 후 등급, 문서 닫기와 일괄 결과 표시도 확인했습니다.

| 도구 | 프레임 | 활성 카드가 비어 있던 프레임 | 마지막 캡처 시각 | 결과 영역이 달라진 프레임 | 화면 |
| --- | ---: | ---: | ---: | ---: | --- |
| 신호 | 90 | 0 | 2967ms | 10 | [MP4](signal.mp4) · [PNG](signal-after.png) |
| 비신호 | 90 | 0 | 2972ms | 10 | [MP4](unsignalized.mp4) · [PNG](unsignalized-after.png) |
| 회전 | 90 | 0 | 2966ms | 10 | [MP4](roundabout.mp4) · [PNG](roundabout-after.png) |

[프레임별 기록](frames.csv)
