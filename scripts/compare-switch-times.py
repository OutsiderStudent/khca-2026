"""Compare seven fresh alternating sessions on one Windows desktop."""
import csv
import math
import os
import statistics
import sys
from pathlib import Path


def samples(root, source, expected):
    runs = []
    for i in range(1, 8):
        with (root / f"{source}-{i}" / "switch-times.csv").open(encoding="utf-8-sig") as f:
            rows = list(csv.DictReader(f))
        values = {r["tool"]: (float(r["first_ms"]), float(r["return_ms"])) for r in rows}
        if len(values) != len(rows) or len(rows) != expected or any(
            not math.isfinite(t) or t <= 0 for pair in values.values() for t in pair
        ) or (runs and values.keys() != runs[0].keys()):
            raise ValueError(f"Invalid switch measurements: {source}-{i}")
        runs.append(values)
    return {name: tuple(statistics.median(run[name][k] for run in runs) for k in (0, 1))
            for name in runs[0]}


def read_pair(root, expected):
    baseline, candidate = (samples(root, source, expected) for source in ("baseline", "candidate"))
    if baseline.keys() != candidate.keys():
        raise ValueError("Tool coverage changed")
    return baseline, candidate


def slowed(baseline, candidate):
    return candidate > baseline * 1.05 and round(candidate - baseline, 1) >= 20


def report(root, suspects_only=False, report_only=False):
    base, pr = read_pair(root, 14)

    suspects = [tool for tool, (first, _) in pr.items() if slowed(base[tool][0], first)]
    if suspects_only:
        print("\n".join(suspects), end="")
        return
    confirmed = set()
    rechecks = []
    for tool in suspects:
        before, after = read_pair(root / "recheck" / tool, 1)
        a, b = before[tool][0], after[tool][0]
        repeats = slowed(a, b)
        if repeats:
            confirmed.add(tool)
        rechecks.append(f"|{tool}|{a:.1f}|{b:.1f}|{b-a:+.1f}|{b/a-1:+.1%}|{'재현' if repeats else '미재현'}|")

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
            ok &= tool not in confirmed
        if not ok:
            failed.append(tool)
        lines.append(f"|{tool}|{old}|{first:.1f}|{delta}|{first-400:+.1f}|{old_back}|{back:.1f}|{delta_back}|{'통과' if ok else '미달'}|")
    table = "\n".join(lines) + "\n"
    if rechecks:
        table += "\n|도구 재측정|main 첫 열기|PR 첫 열기|증가 ms|증가율|판정|\n"
        table += "|---|---:|---:|---:|---:|---|\n" + "\n".join(rechecks) + "\n"
    sys.stdout.reconfigure(encoding="utf-8")
    print(table)
    (root / "comparison.md").write_text(table, encoding="utf-8")
    if "GITHUB_STEP_SUMMARY" in os.environ:
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as f:
            f.write(table)
    performance = Path(__file__).resolve().parents[1] / "docs" / "PERFORMANCE.md"
    (root / "PERFORMANCE.md").write_text(performance.read_text(encoding="utf-8") +
        "\n## 이번 실행 · " + os.environ.get("GITHUB_SHA", "local") + "\n\n" + table, encoding="utf-8")
    if failed and not report_only:
        raise SystemExit("전환 기준 미달 " + ", ".join(failed))


if __name__ == "__main__":
    report(Path(sys.argv[1]), "--suspects" in sys.argv[2:], "--report-only" in sys.argv[2:])
