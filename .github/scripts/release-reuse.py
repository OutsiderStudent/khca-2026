"""배포 태그의 화면 검사 중 병합된 PR에서 같은 코드로 이미 통과한 것을 찾습니다.

문서만 다른 병합 PR을 최근 순서로 살펴, 검사별로 모든 단계를 실행해 통과한 기록이 있을 때만
다시 쓰기로 표시합니다. 확인할 수 없으면 표시하지 않고, 이때는 태그에서 전부 실행합니다.
"""
import json
import os
import re
import subprocess
import sys

# 배포 작업 이름: 워크플로 파일, 태그에서 실행하는 작업
CHECKS = {
    "desktop": ("build.yml", ("windows", "verification-linux")),
    "signal-phases": ("signal-phases.yml", ("check",)),
    "signal-drawings": ("signal-drawings.yml", ("render",)),
    "ui-snapshots": ("ui-snapshots.yml", ("snapshots",)),
    "desktop-dpi": ("desktop-dpi.yml", ("capture",)),
}
# 태그에서도 건너뛰는 단계. 이 밖의 단계를 건너뛴 PR 기록은 일부만 검사한 것이므로 쓰지 않습니다.
SKIPPED_ON_TAG = {
    "Run actions/upload-artifact@v4",
    "beta.65의 첫 화면 검사 재현",
    "검증 실패 로그 저장",
    "검토용 모션 캡처를 두 묶음으로 나누기",
    "두 창 크기의 통합 검토 화면",
    "모션 프레임과 검증 로그 뒷부분 저장",
    "모션 프레임과 검증 로그 앞부분 저장",
    "신호 문서 탭의 네이티브 목록 객체 추적",
    "최종 검토 화면을 따로 저장",
    "합성 KHCS 가져오기 안내 검사",
    "화면 검증 실패 로그 저장",
    "회전교차로 화면 검증 실패 로그",
}


def run(*command):
    return subprocess.check_output(command, encoding="utf-8")


def program_changes(before, after):
    paths = run("git", "diff-tree", "-r", "-z", "--name-only", "--no-renames", before, after).split("\0")
    return [path for path in paths if path and not path.startswith("docs/") and not re.fullmatch(r"[^/]+\.md", path)]


def candidates(commit):
    """commit과 프로그램·검사 코드가 같은 병합 PR의 마지막 커밋."""
    for line in run("git", "rev-list", "--first-parent", "--parents", "-n", "30", commit).splitlines():
        merge, *parents = line.split()
        if program_changes(merge, commit):
            return
        # PR이 병합 직전 main을 포함하면 PR 검사 때의 파일이 병합 결과와 같습니다.
        if len(parents) == 2 and subprocess.run(
                ["git", "merge-base", "--is-ancestor", *parents], check=False).returncode == 0:
            yield parents[1]


def complete(jobs, names):
    found = {job["name"]: job for job in jobs}
    return all(name in found and found[name]["conclusion"] == "success" and
               all(step["conclusion"] == "success" or
                   step["conclusion"] == "skipped" and step["name"] in SKIPPED_ON_TAG
                   for step in found[name]["steps"]) for name in names)


def passed_run(api, repository, head, workflow, names):
    runs = api(f"actions/workflows/{workflow}/runs?event=pull_request&status=success&head_sha={head}&per_page=20")
    for item in runs["workflow_runs"]:
        if item["head_sha"] != head or (item["head_repository"] or {}).get("full_name") != repository:
            continue
        if not complete(api(f"actions/runs/{item['id']}/jobs?per_page=100")["jobs"], names):
            continue
        if workflow == "desktop-dpi.yml" and not any(
                entry["name"] == "desktop-dpi" and not entry["expired"]
                for entry in api(f"actions/runs/{item['id']}/artifacts?per_page=100")["artifacts"]):
            continue
        return item["id"]
    return None


def main(commit):
    repository = os.environ["GITHUB_REPOSITORY"]

    def api(path):
        return json.loads(run("gh", "api", f"repos/{repository}/{path}"))

    heads = list(candidates(commit))
    lines = []
    for check, (workflow, names) in CHECKS.items():
        found = next((item for head in heads if (item := passed_run(api, repository, head, workflow, names))), "")
        lines.append(f"{check}={found}")
        print(f"{check}: " + (f"PR에서 통과한 실행 {found} 사용" if found else "태그에서 실행"))
    if output := os.environ.get("GITHUB_OUTPUT"):
        with open(output, "a", encoding="utf-8") as file:
            file.write("\n".join(lines) + "\n")


if __name__ == "__main__":
    main(sys.argv[1])
