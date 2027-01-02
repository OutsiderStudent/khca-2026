#!/usr/bin/env python3
"""Check the repository layout in the Git checkout used by CI."""

import re
import subprocess
import sys
from pathlib import Path, PurePosixPath

ROOT_FILES = {
    ".gitattributes",
    ".gitignore",
    ".rgignore",
    "AGENTS.md",
    "CLAUDE.md",
    "GEMINI.md",
    "HANDOFF.md",
    "README.md",
    "THIRD-PARTY-NOTICES.txt",
}
STATUS_LIMIT = 3000

# Intermediate quantities and report/input labels retain their established formats.
RESULT_ROUNDING = re.compile(
    r'\b(?:Delay|Density|EstimatedDensity|Saturation|Capacity|CapacityVehicles|VolumeCapacityRatio)'
    r'(?:\.Value)?(?:\.ToString\("(?:[FN][0-3]|0(?:\.0{1,3})?)"|:(?:[FN][0-3]|0\.0{1,3})\})'
)


def main() -> int:
    root = Path(subprocess.check_output(
        ["git", "rev-parse", "--show-toplevel"], text=True
    ).rstrip("\n"))
    tracked = [
        PurePosixPath(name)
        for name in subprocess.check_output(["git", "ls-files", "-z"], cwd=root)
        .decode("utf-8").split("\0")
        if name
    ]

    status = (root / "docs/PROJECT-STATUS.md").read_text(encoding="utf-8")
    index = (root / "docs/README.md").read_text(encoding="utf-8")
    indexed = set(re.findall(r"\]\((?:\./)?([^/#)\s]+\.md)(?:#[^)]*)?\)", index))

    errors = []
    if len(status) > STATUS_LIMIT:
        errors.append(f"docs/PROJECT-STATUS.md: {len(status)} characters (limit {STATUS_LIMIT})")
    for path in tracked:
        if len(path.parts) == 1 and path.name not in ROOT_FILES:
            errors.append(f"{path}: root file is outside the allowlist")
        if path.parent == PurePosixPath("docs") and path.suffix.lower() == ".md":
            if path.name != "README.md" and path.name not in indexed:
                errors.append(f"{path}: register this document in docs/README.md")

        if path.suffix == ".cs" and (
            path.parts[:3] == ("dotnet", "Desktop2026", "Tools")
            or path.parts[:4] == ("dotnet", "Desktop2026", "Shared", "Sheets")
        ):
            for number, line in enumerate((root / path).read_text(encoding="utf-8-sig").splitlines(), 1):
                if RESULT_ROUNDING.search(line):
                    errors.append(f"{path}:{number}: use ResultNumber for LOS and capacity display")

    if errors:
        for error in errors:
            print(error, file=sys.stderr)
        return 1
    print(f"Repository hygiene passed ({len(status)}/{STATUS_LIMIT} status characters).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
