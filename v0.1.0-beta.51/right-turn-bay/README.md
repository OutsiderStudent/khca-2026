# beta.51 우회전 부가차로와 도류화

Windows Server 2025, 96 DPI. [실행 결과](https://github.com/OutsiderStudent/khca-2026/actions/runs/47729756893)

| 합성 파일 | 입력 | 보이는 차로 | 정지선 | 상류 | 테이퍼 | 우회전 전용 도로 |
| --- | ---: | ---: | ---: | ---: | --- | ---: |
| [3-exclusive-85-on](1280x800/3-exclusive-85-on.png) | 4 | 4 | 3 | 3 | True | 1 |
| [4-exclusive-0-off](1280x800/4-exclusive-0-off.png) | 4 | 4 | 4 | 4 | False | 0 |
| [4-exclusive-0-on](1280x800/4-exclusive-0-on.png) | 4 | 4 | 3 | 4 | False | 1 |
| [4-exclusive-85-off](1280x800/4-exclusive-85-off.png) | 4 | 4 | 4 | 3 | True | 0 |
| [4-exclusive-85-on](1280x800/4-exclusive-85-on.png) | 4 | 4 | 3 | 3 | True | 1 |
| [4-shared-0-off](1280x800/4-shared-0-off.png) | 4 | 4 | 4 | 4 | False | 0 |
| [4-shared-0-on](1280x800/4-shared-0-on.png) | 4 | 4 | 4 | 4 | False | 1 |
| [4-shared-85-off](1280x800/4-shared-85-off.png) | 4 | 5 | 5 | 4 | True | 0 |
| [4-shared-85-on](1280x800/4-shared-85-on.png) | 4 | 5 | 4 | 4 | True | 1 |
| [5-exclusive-85-on](1280x800/5-exclusive-85-on.png) | 4 | 4 | 3 | 3 | True | 1 |

[세 크기 전체 실측 CSV](right-turn-bay.csv)

1024×720, 1280×800 폴더의 `-400.png`는 해당 도면을 400%로 확대한 그림입니다.

[교통섬 접합부 수정 전후 400%](island-before-after-400.png). 양쪽 그림은 1280×800 Windows에서 같은 4지 합성 입력을 실행한 결과입니다.

| 바깥 차로 | 부가차로 (m) | 도류화 | 교차로 지체 (초/대) | WB 지체 (초/대) | WB 용량 (pcph) | WB LOS |
| --- | ---: | --- | ---: | ---: | ---: | --- |
| 우회전 전용 | 0·85 | 켬·끔 | 84.27996198 | 25.08325161 | 2441.28994709 | B |
| 직·우 공용 | 0 | 켬·끔 | 84.41386468 | 25.61886241 | 1908.45680257 | B |
| 직·우 공용 | 85 | 켬·끔 | 83.76690568 | 23.03102640 | 3028.68994709 | B |
