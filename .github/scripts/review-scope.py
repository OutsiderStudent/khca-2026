"""Choose the tool jobs for a pull request from its merge-base file list."""
import json
import os
from pathlib import PurePosixPath
import subprocess

TOOLS = {
    "Highway": "highway", "Weaving": "weaving", "Connector": "connector",
    "Diamond": "diamond", "Corridor": "corridor", "Multilane": "multilane",
    "TwoLane": "twolane", "Arterial": "arterial", "Pedestrian": "pedestrian",
    "Bicycle": "bicycle", "Transit": "transit", "Signal": "signal",
    "Unsignalized": "unsignalized", "Roundabout": "roundabout",
}

# 편람 예제와 분석지가 없는 도구. 계산·파일 검증만 나누고 화면은 build.yml의 도구별 검사에서 확인한다.
VERIFICATION_ONLY = {"GradeSeparation": "grade-separation"}


def get_scope(paths):
    tools, extra = set(), set()
    common = False
    for path in paths:
        if path.parts[:2] == ("dotnet", "Edition2026") and len(path.parts) >= 4:
            directory = path.parts[2]
        elif path.parts[:3] in (("dotnet", "Desktop2026", "Tools"),
                               ("dotnet", "Desktop2026", "Checks"),
                               ("dotnet", "Verification2026", "Checks"),
                               ("dotnet", "Verification2026", "Fixtures")) and len(path.parts) >= 5:
            directory = path.parts[3]
        else:
            directory = None
        if directory in TOOLS:
            tools.add(TOOLS[directory])
        elif directory in VERIFICATION_ONLY:
            extra.add(VERIFICATION_ONLY[directory])
        elif path.parts[0] != "docs" or path.parts[:2] == ("docs", "release-notes"):
            common = True
    return common, sorted(TOOLS.values() if common else tools), sorted(extra)


if __name__ == "__main__":
    if os.environ.get("GITHUB_EVENT_NAME") == "pull_request":
        changed = subprocess.check_output(
            ["git", "diff", "--name-only", "-z", "HEAD^1", "HEAD"]).decode().split("\0")
        paths = [PurePosixPath(path) for path in changed if path]
        common, tools, extra = get_scope(paths)
        enforce = any(path.parts[:3] in (("dotnet", "Desktop2026", "App"),
                                          ("dotnet", "Desktop2026", "Shared"))
                      or path.parts[:2] == ("docs", "release-notes") for path in paths)
    else:
        common, tools, extra = True, sorted(TOOLS.values()), []
        enforce = True
    with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as output:
        print(f"common={str(common).lower()}", file=output)
        print(f"enforce={str(enforce).lower()}", file=output)
        print("tools=" + json.dumps(tools, separators=(",", ":")), file=output)
        print("verification=" + json.dumps(["two-lane" if t == "twolane" else t for t in tools] + extra), file=output)
