#!/usr/bin/env python3
"""Inventory out-of-grid layout literals in WinForms tool sources."""

import re
from pathlib import Path

TOOLS = Path(__file__).resolve().parents[1] / "dotnet/Desktop2026/Tools"
# Mask strings, character literals and comments without shifting offsets.
NON_CODE = re.compile(
    r'//[^\n]*|/\*[\s\S]*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\''
)
LAYOUT_ARGUMENTS = re.compile(r"\bnew\s+(?:Padding|Size|Point|RowStyle|ColumnStyle)\s*\(((?:[^()]|\([^()]*\))*)\)")
LAYOUT_ASSIGNMENT = re.compile(
    r"\b(?:Width|Height|MinimumWidth|MinimumHeight|MaximumWidth|MaximumHeight|"
    r"ItemHeight|DropDownHeight|DropDownWidth|Left|Top|gap|inset|padding|rowHeight|columnWidth)"
    r"\s*=\s*(?:(?:DesktopTheme\.)?Px\([^,;]+,\s*)?(-?\d+)(?=\s*[,;)}])"
)
DIMENSION_ARGUMENT = re.compile(
    r"(?:^|,)\s*(?:(?:DesktopTheme\.)?Px\([^,()]+,\s*)?(-?\d+)\)?(?=\s*(?:,|$))"
)
EXCLUDED_FILE = re.compile(r"Sheet|Report|Sketch|Drawing|Diagram|Marking|Chart", re.IGNORECASE)


def count_literals(source):
    code = NON_CODE.sub(lambda match: " " * len(match.group()), source)
    literals = {match.start(1): int(match.group(1)) for match in LAYOUT_ASSIGNMENT.finditer(code)}
    for layout in LAYOUT_ARGUMENTS.finditer(code):
        for value in DIMENSION_ARGUMENT.finditer(layout.group(1)):
            literals[layout.start(1) + value.start(1)] = int(value.group(1))
    return sum(value and abs(value) != 4 and value % 8 != 0 for value in literals.values())


def main():
    print("| 도구 폴더 | 기준 밖 배치 리터럴 |")
    print("| --- | ---: |")
    total = 0
    for tool in sorted(path for path in TOOLS.iterdir() if path.is_dir()):
        files = (path for path in tool.rglob("*.cs") if not EXCLUDED_FILE.search(path.stem))
        count = sum(count_literals(path.read_text(encoding="utf-8-sig")) for path in files)
        total += count
        print(f"| {tool.name} | {count:,} |")
    print(f"| 합계 | {total:,} |")


if __name__ == "__main__":
    main()
