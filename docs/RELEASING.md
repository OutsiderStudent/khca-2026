# 배포 절차

KHCA 2026 실행파일은 저장소에 커밋하지 않습니다. 이 저장소 [`OutsiderStudent/khca-2026`](https://github.com/OutsiderStudent/khca-2026/releases)의 GitHub 릴리스로 올리고, 프로그램은 그 릴리스를 읽어 업데이트합니다.

저장소는 공개입니다. 소스와 실행파일에 편람 기준값이 들어 있고, 편람 재사용 권리 확인이 끝나지 않은 상태에서 공개하기로 한 사용자 결정(2026-11-29)은 [사용자 결정](DECISIONS.md)에 있습니다.

이 문서에서 릴리스는 GitHub 배포와 앱 업데이트를 뜻합니다. 베타와 정식판 구분은 버전 태그로 정합니다.

## 릴리스 만들기

1. 배포할 커밋을 정합니다. 보통 `main`의 최신 커밋입니다.
2. 사용자에게 보여 줄 변경 내용을 `docs/release-notes/<버전>.md`에 씁니다. 프로그램은 업데이트 알림 창에 이 내용의 앞부분(600자)을 보여 줍니다. 파일이 없으면 버전과 커밋만 적힌 기본 문구가 들어갑니다.
3. 태그를 만들어 푸시합니다.

   ```
   git tag v0.1.0-beta.2 <커밋>
   git push origin v0.1.0-beta.2
   ```

   Git이 없으면 GitHub 웹에서 `Releases > Draft a new release`를 열고, `Choose a tag`에 새 태그 이름(`v0.1.0-beta.2`)을 입력해 만든 뒤 `Target`에 배포할 브랜치를 고르고 `Publish release`를 눌러도 됩니다. 태그가 생기면서 같은 워크플로가 실행되고, 이미 있는 릴리스에 ZIP과 `SHA256SUMS.txt`를 올리고 제목과 내용을 채웁니다.

4. `release` 워크플로가 전체 화면·수치·파일 왕복 검증을 먼저 실행합니다. 통과하면 자체 포함 게시(win-x64), ZIP과 `SHA256SUMS.txt` 생성, 아티팩트 업로드를 하고, 워크플로의 기본 토큰으로 이 저장소에 릴리스를 만듭니다. 별도 비밀값은 필요 없습니다.

5. 배포 확인 후 아래 정리 체크리스트를 완료합니다. 화면 기록은 `release-screens`에서 일반 커밋으로 갱신합니다.

수동 실행(`workflow_dispatch`)은 빌드와 아티팩트만 만들고 릴리스는 올리지 않습니다. 시험용 빌드를 받을 때 씁니다. 이미 공개된 두 버전 사이의 업데이트 알림만 확인하려면 `release.yml`을 수동 실행하면서 `previous_version`과 대상 `version`을 입력합니다(예: `0.1.0-beta.48`, `0.1.0-beta.49`). Windows Server 2025에서 이전 ZIP의 해시를 확인하고 시작과 도움말 메뉴를 각각 실행합니다. 캡처는 워크플로 아티팩트에 저장합니다.

## 배포 정리 체크리스트

- [ ] `delete_branch_on_merge`가 켜져 있고 병합이 끝난 원격 작업 브랜치가 0개입니다. `main`, `release-screens`, 열린 PR 브랜치를 유지합니다. 수동 삭제 전에는 [브랜치 기록](archive/BRANCHES-2026-12-07.md)에 이름, 마지막 SHA와 근거를 남깁니다.
- [ ] [현재 상태](PROJECT-STATUS.md)는 3,000자 이내입니다.
- [ ] 새 문서를 [문서 목록](README.md)에 등록했습니다.
- [ ] 지난 문서와 검증 기록을 [보관소](archive/)로 옮겼습니다.
- [ ] `release-screens`에서 최신 버전 폴더 3개와 `baselines/`의 신호·비신호·회전교차로 기준 캡처 각 1세트를 보존합니다. 그보다 오래된 버전은 버전과 해당 경로를 마지막으로 바꾼 커밋 SHA를 `archive-index.md`에 기록한 뒤 폴더를 삭제합니다. 목록의 SHA에서 원본을 복원할 수 있습니다. 버전과 무관한 리뷰 자료의 상태는 별도로 유지합니다. [캡처 보존 현황](https://github.com/OutsiderStudent/khca-2026/tree/release-screens) · [복원 목록](https://github.com/OutsiderStudent/khca-2026/blob/release-screens/archive-index.md)

로컬에서는 `python3 scripts/check-repository-hygiene.py`로 문서 길이와 목록 등록, 루트 파일 허용 목록을 검사합니다. 새 파일은 Git에 추가한 뒤 확인합니다.

## 버전 규칙

- 태그는 `v<주>.<부>.<수>[-<사전 배포>]`입니다. 예: `v0.1.0-beta.1`, `v0.1.0`.
- `-`가 있는 버전은 사전 배포(pre-release)로 올립니다.
- 베타를 쓰는 사람은 베타와 정식 릴리스를 모두 받습니다. 정식 버전을 쓰는 사람은 정식 릴리스만 받습니다.
- 로컬 빌드와 PR 빌드는 `Desktop2026.csproj`의 `0.1.0-dev`이고, 시작할 때 업데이트를 확인하지 않습니다. 도움말 메뉴의 수동 확인은 됩니다.

## 릴리스에 있어야 하는 파일

| 파일 | 내용 |
| --- | --- |
| `KHCA-2026-<버전>-win-x64.zip` | `dotnet publish` 결과 폴더의 내용. ZIP 맨 위에 `KHCA-2026.exe`가 있어야 합니다. |
| `SHA256SUMS.txt` | `<SHA-256 소문자 16진수>  <ZIP 파일명>` 한 줄 |

둘 중 하나라도 없거나 이름이 다르면 프로그램은 그 릴리스를 업데이트로 제안하지 않습니다.

## 프로그램 쪽 동작

| 단계 | 동작 |
| --- | --- |
| 확인 | 시작하고 2.5초 뒤 GitHub API(`/repos/OutsiderStudent/khca-2026/releases`)를 읽어 지금보다 높은 버전을 찾습니다. 실패해도 알리지 않습니다. 도움말 > 업데이트 확인은 결과와 오류를 알립니다. 도움말 > 시작할 때 업데이트 확인으로 끌 수 있습니다(`%AppData%\KHCA 2026\settings.ini`의 `update.check`). |
| 알림 | 새 버전과 변경 내용을 보여 주고 지금 업데이트할지 묻습니다. 프로그램 폴더에 쓸 수 없으면 배포 페이지를 열지 묻습니다. |
| 내려받기 | `%LocalAppData%\KHCA 2026\update\<버전>\`에 받아 SHA-256을 확인하고 풉니다. 취소할 수 있습니다. |
| 설치 | 창을 닫으며 저장하지 않은 입력을 묻습니다. 창이 닫히면 `apply-update.cmd`가 프로그램이 끝나기를 최대 60초 기다린 뒤 `robocopy`로 새 파일을 덮어쓰고 프로그램을 다시 실행합니다. 기록은 `%LocalAppData%\KHCA 2026\update.log`에 남습니다. 예전 버전에만 있던 파일은 지우지 않습니다. |

## 제한

- 코드 서명이 없습니다. 브라우저로 처음 받은 ZIP은 SmartScreen 경고가 날 수 있습니다. 프로그램이 직접 받은 업데이트에는 인터넷 영역 표시가 붙지 않습니다.
- SHA-256은 같은 릴리스에서 받으므로 내려받기 손상만 막습니다. 저장소에 쓸 수 있는 사람이 올린 파일은 그대로 설치됩니다.
- 회사 방화벽이 `api.github.com`이나 `objects.githubusercontent.com`을 막으면 확인과 내려받기가 실패합니다. 프록시는 Windows 설정과 로그인 정보를 씁니다.
