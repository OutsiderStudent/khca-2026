#!/usr/bin/env python3
"""Inventory out-of-grid layout literals in WinForms sources."""

import re
from pathlib import Path

TOOLS = Path(__file__).resolve().parents[1] / "dotnet/Desktop2026/Tools"
# Mask strings, character literals and comments without shifting offsets.
NON_CODE = re.compile(
    r'//[^\n]*|/\*[\s\S]*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\''
)
LAYOUT_ARGUMENTS = re.compile(
    r"\b(?:new\s+(?:Padding|Size|Point|RowStyle|ColumnStyle)|"
    r"(?:Margin|Padding|Size|MinimumSize|MaximumSize|ClientSize)\s*=\s*new)\s*\("
)
LAYOUT_ASSIGNMENT = re.compile(
    r"\b(?:Margin|Padding|Width|Height|MinimumWidth|MinimumHeight|MaximumWidth|MaximumHeight|"
    r"ItemHeight|DropDownHeight|DropDownWidth|Left|Top|gap|inset|padding|rowHeight|columnWidth)"
    r"\s*=\s*(-?\d+)(?=\s*[,;)}])"
)
SCALED = re.compile(r"\b(?:Px|LogicalToDeviceUnits)\(\s*(?:[^,;()\n]+,\s*)?(-?\d+)\s*\)")
EXEMPT = re.compile(r"//\s*grid-exempt:\s*\S")


def dimensions(code, start):
    """Only count direct arguments, never numbers inside nested expressions."""
    depth = 0
    for pos in range(start, len(code)):
        char = code[pos]
        if not depth and char in ",)":
            arg = code[start:pos]
            if "SizeType.Percent" in arg:
                return
            literal = re.fullmatch(r"\s*(-?\d+)\s*", arg)
            if literal:
                yield start + literal.start(1), int(literal[1])
            if char == ")":
                return
            start = pos + 1
        elif char == "(":
            depth += 1
        elif char == ")":
            depth -= 1


def candidates(source):
    excluded = set()

    def mask(match):
        if EXEMPT.match(match.group()):
            excluded.add(source.count("\n", 0, match.start()))
        return re.sub(r"[^\n]", " ", match.group())

    code = NON_CODE.sub(mask, source)
    literals = {m.start(1): int(m[1]) for pattern in (LAYOUT_ASSIGNMENT, SCALED)
                for m in pattern.finditer(code)}
    for layout in LAYOUT_ARGUMENTS.finditer(code):
        literals.update(dimensions(code, layout.end()))
    for offset, value in sorted(literals.items()):
        if abs(value) != 4 and value % 8 and code.count("\n", 0, offset) not in excluded:
            yield offset, value


def count_literals(source):
    return sum(1 for _ in candidates(source))


def main():
    print("| 도구 폴더 | 기준 밖 배치 리터럴 |")
    print("| --- | ---: |")
    total = 0
    labels = {"Shared": "공통(Shared)", "App": "앱(App)"}
    for tool in [TOOLS.parent / name for name in labels] + sorted(path for path in TOOLS.iterdir() if path.is_dir()):
        files = tool.rglob("*.cs")
        count = sum(count_literals(path.read_text(encoding="utf-8-sig")) for path in files)
        total += count
        print(f"| {labels.get(tool.name, tool.name)} | {count:,} |")
    print(f"| 합계 | {total:,} |")


if __name__ == "__main__":
    main()
