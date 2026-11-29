# 배포 절차

KHCA 2026 실행파일은 소스 저장소에 커밋하지 않습니다. 공개 배포 전용 저장소 [`OutsiderStudent/khca-2026-releases`](https://github.com/OutsiderStudent/khca-2026-releases)의 GitHub 릴리스로 올리고, 프로그램은 그 릴리스를 읽어 업데이트합니다.

실행파일에는 편람 기준값이 들어 있습니다. 편람 재사용 권리 확인이 끝나지 않은 상태에서 공개 배포하기로 한 사용자 결정(2026-11-29)은 [현재 상태](PROJECT-STATUS.md)에 있습니다. 소스 저장소는 비공개로 유지합니다.

## 릴리스 만들기

1. 배포할 커밋을 정합니다. 보통 `main`의 최신 커밋입니다.
2. 사용자에게 보여 줄 변경 내용을 `docs/release-notes/<버전>.md`에 씁니다. 프로그램은 업데이트 알림 창에 이 내용의 앞부분(600자)을 보여 줍니다. 파일이 없으면 버전과 커밋만 적힌 기본 문구가 들어갑니다.
3. 태그를 만들어 푸시합니다.

   ```
   git tag v0.1.0-beta.2 <커밋>
   git push origin v0.1.0-beta.2
   ```

4. `release` 워크플로가 실행됩니다. 수치·파일 왕복 검증, 자체 포함 게시(win-x64), ZIP과 `SHA256SUMS.txt` 생성, 아티팩트 업로드를 하고, `RELEASES_TOKEN` 비밀값이 있으면 배포 저장소에 릴리스를 만듭니다.
5. 비밀값이 없으면 워크플로 요약에 경고가 남습니다. 이때는 실행 화면의 아티팩트에서 ZIP과 `SHA256SUMS.txt`를 내려받아 배포 저장소에 같은 태그 이름으로 릴리스를 만들고 두 파일을 올립니다.

수동 실행(`workflow_dispatch`)은 빌드와 아티팩트만 만들고 릴리스는 올리지 않습니다. 시험용 빌드를 받을 때 씁니다.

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

## 비밀값 `RELEASES_TOKEN` 설정 (한 번만)

소스 저장소의 워크플로가 다른 저장소에 릴리스를 만들려면 토큰이 필요합니다.

1. GitHub `Settings > Developer settings > Personal access tokens > Fine-grained tokens`에서 새 토큰을 만듭니다.
2. `Repository access`는 `Only select repositories`로 `khca-2026-releases`만 고릅니다.
3. `Permissions > Repository permissions > Contents`를 `Read and write`로 둡니다. 다른 권한은 필요 없습니다.
4. 소스 저장소 `khca-2026`의 `Settings > Secrets and variables > Actions`에서 `RELEASES_TOKEN` 이름으로 저장합니다.
5. 토큰에는 만료일이 있습니다. 만료되면 4번을 다시 합니다.

## 프로그램 쪽 동작

| 단계 | 동작 |
| --- | --- |
| 확인 | 시작하고 2.5초 뒤 GitHub API(`/repos/OutsiderStudent/khca-2026-releases/releases`)를 읽어 지금보다 높은 버전을 찾습니다. 실패해도 알리지 않습니다. 도움말 > 업데이트 확인은 결과와 오류를 알립니다. 도움말 > 시작할 때 업데이트 확인으로 끌 수 있습니다(`%AppData%\KHCA 2026\settings.ini`의 `update.check`). |
| 알림 | 새 버전과 변경 내용을 보여 주고 지금 업데이트할지 묻습니다. 프로그램 폴더에 쓸 수 없으면 배포 페이지를 열지 묻습니다. |
| 내려받기 | `%LocalAppData%\KHCA 2026\update\<버전>\`에 받아 SHA-256을 확인하고 풉니다. 취소할 수 있습니다. |
| 설치 | 창을 닫으며 저장하지 않은 입력을 묻습니다. 창이 닫히면 `apply-update.cmd`가 프로그램이 끝나기를 최대 60초 기다린 뒤 `robocopy`로 새 파일을 덮어쓰고 프로그램을 다시 실행합니다. 기록은 `%LocalAppData%\KHCA 2026\update.log`에 남습니다. 예전 버전에만 있던 파일은 지우지 않습니다. |

## 제한

- 코드 서명이 없습니다. 브라우저로 처음 받은 ZIP은 SmartScreen 경고가 날 수 있습니다. 프로그램이 직접 받은 업데이트에는 인터넷 영역 표시가 붙지 않습니다.
- SHA-256은 같은 릴리스에서 받으므로 내려받기 손상만 막습니다. 배포 저장소에 쓸 수 있는 사람이 올린 파일은 그대로 설치됩니다.
- 회사 방화벽이 `api.github.com`이나 `objects.githubusercontent.com`을 막으면 확인과 내려받기가 실패합니다. 프록시는 Windows 설정과 로그인 정보를 씁니다.
