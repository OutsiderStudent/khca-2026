#!/usr/bin/env python3
"""Check the repository layout in the Git checkout used by CI."""

import re
import subprocess
import sys
from pathlib import Path, PurePosixPath

ROOT_FILES = {
    ".gitattributes",
    ".gitignore",
    "AGENTS.md",
    "CLAUDE.md",
    "HANDOFF.md",
    "README.md",
    "THIRD-PARTY-NOTICES.txt",
}
STATUS_LIMIT = 3000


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

    if errors:
        for error in errors:
            print(error, file=sys.stderr)
        return 1
    print(f"Repository hygiene passed ({len(status)}/{STATUS_LIMIT} status characters).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
