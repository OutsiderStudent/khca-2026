"""Compare five fresh alternating sessions on one Windows desktop."""
import csv
import math
import os
import statistics
import sys
from pathlib import Path


def samples(root, source):
    runs = []
    for i in range(1, 6):
        with (root / f"{source}-{i}" / "switch-times.csv").open(encoding="utf-8-sig") as f:
            rows = list(csv.DictReader(f))
        values = {r["tool"]: (float(r["first_ms"]), float(r["return_ms"])) for r in rows}
        if len(values) != len(rows) or len(rows) < 14 or any(
            not math.isfinite(t) or t <= 0 for pair in values.values() for t in pair
        ) or (runs and values.keys() != runs[0].keys()):
            raise ValueError(f"Invalid switch measurements: {source}-{i}")
        runs.append(values)
    return {name: tuple(statistics.median(run[name][k] for run in runs) for k in (0, 1))
            for name in runs[0]}


def report(root):
    base, pr = (samples(root, source) for source in ("baseline", "candidate"))
    if not base.keys() <= pr.keys() or pr.keys() - base.keys() - {"GradeWindow"}:
        raise ValueError("Tool coverage changed")
    lines = ["|도구|main 첫 열기|PR 첫 열기|증감|400ms 대비|main 복귀|PR 복귀|복귀 증감|판정|",
             "|---|---:|---:|---:|---:|---:|---:|---:|---|"]
    failed = []
    for tool, (first, back) in pr.items():
        ok = back <= 100
        old = old_back = delta = delta_back = "—"
        if tool in base:
            a, b = base[tool]
            old, old_back = f"{a:.1f}", f"{b:.1f}"
            delta, delta_back = f"{first/a-1:+.1%}", f"{back/b-1:+.1%}"
            ok &= first <= a * 1.05
        if not ok:
            failed.append(tool)
        lines.append(f"|{tool}|{old}|{first:.1f}|{delta}|{first-400:+.1f}|{old_back}|{back:.1f}|{delta_back}|{'통과' if ok else '미달'}|")
    table = "\n".join(lines) + "\n"
    sys.stdout.reconfigure(encoding="utf-8")
    print(table)
    (root / "comparison.md").write_text(table, encoding="utf-8")
    if "GITHUB_STEP_SUMMARY" in os.environ:
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as f:
            f.write(table)
    performance = Path(__file__).resolve().parents[1] / "docs" / "PERFORMANCE.md"
    (root / "PERFORMANCE.md").write_text(performance.read_text(encoding="utf-8") +
        "\n## 이번 실행 · " + os.environ.get("GITHUB_SHA", "local") + "\n\n" + table, encoding="utf-8")
    if failed:
        raise SystemExit("전환 기준 미달 " + ", ".join(failed))


if __name__ == "__main__":
    report(Path(sys.argv[1]))
