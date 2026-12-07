# 3지 SB·EB 보행녹색 자동 추정

**정정** 01·02·03의 beta.52 화면에 처리되지 않은 예외 창이 남아 있었습니다. 오류 창이 없는 화면과 재현 스택은 [beta.53 검증 자료](../../v0.1.0-beta.53/auto-pedestrian/)에서 확인할 수 있습니다.

Windows Server 2025, 96 DPI의 1280×800 직접 캡처입니다. [Windows 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/47738632743)

- [01-phase-cards](01-phase-cards.png)
- [02-sb-traffic](02-sb-traffic.png)
- [03-analysis-result](03-analysis-result.png)

- [현시 지정 및 횡단보도 길이 입력 · 최소 보행시간](04-assigned-minimum.png)
- [횡단보도 길이 미입력 · 지정 현시 녹색 전체](05-assigned-full-green.png)

## 현시 지정과 횡단보도 길이를 함께 쓴 160초 합성 3지

Linux에서 beta.51 엔진에 당시 화면이 적용하던 지정 현시의 전체 녹색을 전달해 beta.52 기본 분석과 비교했습니다. EB는 이 사례에 우회전 차로가 없어 시간 표시만 비교했습니다.

| 지표 | beta.51 규칙 | beta.52 규칙 |
| --- | ---: | ---: |
| SB 시작·지속(초) | 60·65 | 60·29 |
| EB 시작·지속(초) | 0·57 | 0·32 |
| 교차로 평균지체(초/대) | 26.58143978 | 20.83477346 |
| 서비스수준 | B | B |

평균지체는 5.74666632초/대 감소했습니다. 같은 합성 사례의 beta.52 조사값 적용 결과는 20.40267458초/대입니다. 사용자 KHCS 직접 대조는 미실행입니다. [통합 Windows 현시 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/47743536362)
