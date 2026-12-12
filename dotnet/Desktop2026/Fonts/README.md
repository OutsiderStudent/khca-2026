# 프로그램 글꼴

KHCA 2026은 NAVER의 나눔스퀘어(NanumSquare) Regular·Bold를 실행파일에 넣어 씁니다(사용자 결정 2026-11-29). 설치하지 않아도 모든 PC에서 같은 글꼴로 보입니다.

| 파일 | 원본 | 바꾼 점 |
| --- | --- | --- |
| `KHCASquare-Regular.ttf` | NanumSquareR.ttf | 글꼴 이름 표와 분석지 기호 10개 |
| `KHCASquare-Bold.ttf` | NanumSquareB.ttf | 글꼴 이름 표, 굵기 표시(OS/2 fsSelection, head.macStyle), 분석지 기호 10개 |

- 원본 파일: GitHub `moonspam/NanumSquare` 저장소(나눔스퀘어 1.0 배포본 사본)에서 2026-11-29에 받았습니다. 공식 배포처는 [네이버 나눔글꼴](https://hangeul.naver.com/font)입니다.
- 원본 두 파일은 굵기마다 다른 글꼴 가족(`NanumSquareOTFR00`, `NanumSquareOTFB00`)으로 되어 있어, WinForms에서 굵은 글자를 만들 때 "Bold 스타일을 지원하지 않음" 오류가 납니다. 그래서 두 파일을 한 가족의 Regular와 Bold로 묶었습니다.
- 나눔글꼴은 SIL Open Font License 1.1입니다. 수정한 글꼴은 원래 이름(예약 글꼴 이름 "Nanum")을 쓸 수 없어서 가족 이름을 `KHCA Square`로 했습니다. 기존 글자 모양은 나눔스퀘어와 같습니다. 라이선스 전문은 [OFL.txt](OFL.txt)에 있습니다.
- 글꼴 파일 자체를 따로 판매하지 않습니다.

프로그램은 시작할 때 `Program.LoadBundledFont`로 두 파일을 메모리에서 등록합니다. 불러오지 못하면 맑은 고딕을 씁니다. 메시지 상자와 파일 대화상자처럼 Windows가 그리는 창은 Windows 글꼴을 씁니다.

다시 만드는 방법(fontTools): 이름 표 ID 1·2·3·4·6을 `KHCA Square` / `Regular`·`Bold` / `KHCASquare-Regular`·`KHCASquare-Bold`로, ID 13·14를 OFL 안내로 바꾸고, Bold 파일의 `OS/2.usWeightClass=700`, `fsSelection` BOLD 비트, `head.macStyle=1`을 설정합니다.

이름과 굵기를 수정한 글꼴에 `python scripts/add-report-font-glyphs.py dotnet/Desktop2026/Fonts/KHCASquare-*.ttf`를 실행하면 분석지의 ĝ, Ū, ₅, ₒ, ≦, ≧, ⌈, ⌉, ▪, ☒가 추가됩니다. ĝ와 Ū는 해당 글꼴의 기존 g와 U 위에 직접 그린 기호를 더합니다. ₅와 ₒ는 기존 5와 o의 윤곽을 기존 아래첨자 높이에 맞춰 축소하고 내립니다. 부등호는 각진 선과 등호 두 줄로, 괄호와 작은 사각점은 직선 꼭짓점으로 직접 그립니다. ☒는 기존 □에 두 대각선을 그려 만듭니다. 기존 글리프와 가로 폭, 임베딩 설정은 유지합니다.
