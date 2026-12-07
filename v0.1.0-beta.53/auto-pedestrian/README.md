# 3지 자동 보행녹색 예외 핫픽스

Windows Server 2025, 96 DPI의 1280×800 직접 캡처입니다. 세 화면에 오류 대화상자가 없음을 확인했습니다. 5→6→3지 탭 교체와 3지 네 방향, 4·5·6지에서 분석과 Excel/PDF 내보내기, 저장 및 재열기를 검사했습니다.

- [현시 시간·이동](01-phase-cards.png)
- [교통량·기타](02-sb-traffic.png)
- [분석 결과](03-analysis-result.png)
- [7개 합성 입력 예외 0건 로그](log.txt)
- [beta.52 Windows 재현 스택](beta52-reproduction-stack.txt)

[Windows 검사](https://github.com/OutsiderStudent/khca-2026/actions/runs/47746196042) · [수정 PR](https://github.com/OutsiderStudent/khca-2026/pull/101)

기본 오류 창의 **Details**를 열어 추출한 스택입니다. 재현 실행의 `beta51-followups/beta52-dialog-details.txt`에 같은 스택을 보관했습니다. [Details 재현](https://github.com/OutsiderStudent/khca-2026/actions/runs/47746792007)
