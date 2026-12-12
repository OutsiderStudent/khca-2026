#!/usr/bin/env python3
"""Export KHCA workbooks from local KHCS cases and align generated analysis timestamps."""
import argparse
import csv
from datetime import datetime
import os
from pathlib import Path
import subprocess

from openpyxl import load_workbook


ANALYSIS_CLOCK_CELLS = {
    "highway": ("D5",), "multilane": ("D5",), "transit": ("D5",),
    "arterial": ("E5",), "pedestrian": ("B6", "D6"), "diamond": ("D5",),
    "bicycle": ("E5",), "weaving": ("D5",), "connector": ("F5",),
    "twolane": ("D5", "E5"), "unsignalized": ("E5",), "roundabout": ("C7",),
}
AUDIT_HEADER = "case\ttool\tnative-roundtrip-input\tnative-roundtrip-result\treport"


def analysis_clock(workbook_path, tool):
    workbook = load_workbook(workbook_path, read_only=True)
    try:
        if tool == "signal":
            row = [cell.value for cell in workbook.active[7]]
            if "분석일시" not in row:
                return None
            components = [next((value for value in row[row.index("분석일시") + 1:] if value), None)]
        else:
            components = [workbook.active[cell].value for cell in ANALYSIS_CLOCK_CELLS[tool]]
        stamp = " ".join(str(value) for value in components if value not in (None, ""))
    finally:
        workbook.close()
    if stamp:
        return datetime.strptime(stamp, "%Y-%m-%d %H:%M").strftime("%Y-%m-%d %H:%M")
    return None


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path, help="new directory for numbered workbooks and audit logs")
    parser.add_argument("--dotnet", default="dotnet", help="path to the .NET CLI")
    parser.add_argument("--khcs-roundtrip", action="store_true", help="also verify KHCS writing and reopening")
    args = parser.parse_args()
    root = os.environ.get("KHCS_REFERENCE_ROOT")
    if not root:
        parser.error("set KHCS_REFERENCE_ROOT to the local directory containing the .khcs and .xlsx pairs")
    reference = Path(root).resolve()
    sources = sorted(reference.glob("*.khcs"), key=os.fsencode)
    if not sources:
        parser.error("KHCS_REFERENCE_ROOT contains no .khcs files")
    missing = sum(not source.with_suffix(".xlsx").is_file() for source in sources)
    if missing:
        parser.error(f"{missing} cases have no matching .xlsx")
    dll = Path(__file__).resolve().parents[1] / "dotnet/ReportAudit2026/bin/Release/net8.0/ReportAudit2026.dll"
    if not dll.is_file():
        parser.error("build dotnet/ReportAudit2026 in Release first")

    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    command = [args.dotnet, str(dll)]
    result = subprocess.run([*command, *(["--khcs-roundtrip"] if args.khcs_roundtrip else []),
                             str(output), *map(str, sources)],
                            capture_output=True, text=True, encoding="utf-8")
    (output / "audit.tsv").write_text(result.stdout, encoding="utf-8")
    (output / "audit-errors.txt").write_text(result.stderr, encoding="utf-8")
    lines = result.stdout.splitlines()
    if not lines or lines[0] != AUDIT_HEADER:
        raise RuntimeError("ReportAudit2026 did not write its audit header")
    rows = list(csv.DictReader(lines, delimiter="\t"))
    aligned = 0
    failed = 0
    for row, source in zip(rows, sources, strict=True):
        tool = row["tool"]
        if row["report"] != "OK" or (tool not in ANALYSIS_CLOCK_CELLS and tool != "signal"):
            continue
        case = row["case"]
        try:
            stamp = analysis_clock(source.with_suffix(".xlsx"), tool)
        except ValueError as error:
            with (output / "audit-errors.txt").open("a", encoding="utf-8") as log:
                log.write(f"{case}: {error}\n")
            failed += 1
            continue
        if stamp is None:
            continue
        candidate = output / "aligned" / case
        rerun = subprocess.run([*command, "--analysis-time", stamp, str(candidate), str(source)],
                               capture_output=True, text=True, encoding="utf-8")
        if rerun.returncode:
            with (output / "audit-errors.txt").open("a", encoding="utf-8") as log:
                log.write(f"{case}: {rerun.stderr}\n")
            failed += 1
            continue
        (candidate / "001.xlsx").replace(output / f"{case}.xlsx")
        aligned += 1
    exported = sum(row["report"] == "OK" for row in rows)
    print(f"cases={len(rows)} workbooks={exported} analysis_times_aligned={aligned} alignment_failures={failed}")
    return int(result.returncode != 0 or failed != 0)


if __name__ == "__main__":
    raise SystemExit(main())
