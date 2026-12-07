# 신호교차로 Excel 분석지 검토

[PR #39](https://github.com/OutsiderStudent/khca-2026/pull/39)의 160초 합성 3지 분석지를 생성해 시트 XML을 확인했습니다. 사용자가 전달한 KHCS 구조 A1:P205와 병합 198개가 합성 KHCA 결과와 일치합니다. 고객 자료나 원본 분석지는 포함하지 않았으며 원본과의 셀 단위 직접 대조는 미실행입니다.

합성 입력에서 0 셀 78개 중 55개가 지정한 항목에 따라 빈칸으로 바뀌었고, 79행 접근경사를 포함한 23개는 숫자 0으로 유지됐습니다. SB 보호 좌회전 초기대기 입력은 6·9·12대이며 분석지에 차로당 9대로 기록됩니다. Microsoft Excel 인쇄는 최종 검증 단계 이관입니다.

[시트 구조 대조표](comparison.csv) · [0 셀 주소 대조](zero-cells.csv)

Windows Server 2025 CI에서도 같은 55개가 빈칸이며 79행을 포함한 23개가 숫자 0인 것을 셀 주소별로 확인했습니다. [검사 실행](https://github.com/OutsiderStudent/khca-2026/actions/runs/47742638528)
