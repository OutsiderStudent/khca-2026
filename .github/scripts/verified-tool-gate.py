"""Report tool-scoped checks without changing the underlying checks or measurements."""

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import sys

GITHUB = Path(__file__).resolve().parents[1]
POLICY_FILES = {
    ".github/verified-tools.txt",
    ".github/scripts/verified-tool-gate.py",
    *{f".github/workflows/{name}.yml" for name in
      ("build", "desktop-dpi", "desktop-performance", "facility-review", "ui-snapshots")},
}


def normalized(value):
    return re.sub(r"[–—-]", "-", value.strip()).casefold()


def load_tools():
    tools, aliases = {}, {}
    for line in (GITHUB / "verified-tools.txt").read_text(encoding="utf-8").splitlines():
        if not line.strip() or line.startswith("#"):
            continue
        key, title, policy = (part.strip() for part in line.split("|"))
        if not key or not title or key in tools or policy not in {"required", "advisory"}:
            raise ValueError(f"Invalid tool policy: {line}")
        tools[key] = (title, policy)
        for alias in (key, key + "Window", title):
            aliases[normalized(alias)] = key
    if not tools or not any(policy == "required" for _, policy in tools.values()):
        raise ValueError("The tool policy has no required tools.")
    return tools, aliases


TOOLS, ALIASES = load_tools()
TOOL_PREFIX = re.compile(
    r"^(?P<tool>" + "|".join(map(re.escape, sorted(ALIASES, key=len, reverse=True))) + r")(?=$|[\s:·|,\]]|\(검증 전\))"
)
STATUS = re.compile(r"^(?:FAIL(?:ED)?|ERROR|실패|오류)(?=$|[\s:·|\[])", re.IGNORECASE)
EXCEPTION_PREFIX = re.compile(r"^(?:[a-z_][a-z0-9_]*\.)+[a-z_][a-z0-9_]*(?:exception|failure):\s*")
DPI_PREFIX = re.compile(r"^\d+\s+DPI\s+", re.IGNORECASE)


def advisory(tool):
    return tool in TOOLS and TOOLS[tool][1] == "advisory"


def markdown(text):
    return str(text).replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;").replace("|", "&#124;").replace("\n", "<br>")


def summary(check, findings):
    if not findings:
        return
    rows = [
        f"\n### {markdown(check)}\n",
        "| 도구 | 판정 | 실패 내용 |",
        "| --- | --- | --- |",
    ]
    for tool, detail in findings:
        title = TOOLS[tool][0] if tool in TOOLS else "공통 또는 분류 불가"
        rows.append(f"| {markdown(title)} | {'기록만' if advisory(tool) else '실패'} | {markdown(detail)} |")
    output = "\n".join(rows) + "\n"
    print(output)
    if path := os.environ.get("GITHUB_STEP_SUMMARY"):
        with open(path, "a", encoding="utf-8") as stream:
            stream.write(output)


def read_text(path):
    # Windows diagnostic files may be produced by Windows PowerShell.
    raw = Path(path).read_bytes()
    return raw.decode("utf-16" if raw.startswith((b"\xff\xfe", b"\xfe\xff")) else "utf-8-sig")


def identify(line):
    text = normalized(line).lstrip("[-!✗❌ ").strip()
    status = STATUS.match(text)
    if status:
        text = text[status.end():].lstrip(" :·|[")
        text = EXCEPTION_PREFIX.sub("", text, count=1)
    dpi = DPI_PREFIX.match(text)
    if dpi:
        text = text[dpi.end():]
    match = TOOL_PREFIX.match(text)
    return ALIASES[match["tool"]] if match else None, bool(status or dpi)


def failure_lines(path, dpi):
    findings = []
    in_failure_block = False
    for line in read_text(path).splitlines():
        text = line.strip()
        if not text:
            in_failure_block = False
            continue
        tool, marked = identify(text)
        if normalized(text).rstrip(":") in {"fail", "failed", "errors", "실패", "오류"}:
            in_failure_block = True
            continue
        # DPI alignment errors can also begin directly with the tool title.
        if marked or in_failure_block or (dpi and tool):
            findings.append((tool, text))
    return findings


def record(args):
    tool = ALIASES.get(normalized(args.tool)) if args.tool else None
    findings = []
    if tool:
        details = [args.detail]
        if args.log and Path(args.log).is_file():
            errors = failure_lines(args.log, False)
            details += [detail for _, detail in errors] or [
                line for line in read_text(args.log).splitlines() if line.strip()
            ][-3:]
        findings = [(tool, detail) for detail in dict.fromkeys(details)]
    elif not args.tool and args.log and Path(args.log).is_file() and not args.unattributed:
        findings = failure_lines(args.log, args.dpi)
    if not findings:
        findings = [(None, args.detail)]
    summary(args.check, findings)
    return int(any(not advisory(key) for key, _ in findings))


def scope():
    changes = subprocess.check_output(["git", "diff", "--name-only", "HEAD^", "HEAD"], text=True).splitlines()
    with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as stream:
        stream.write(f"changed={str(bool(POLICY_FILES.intersection(changes))).lower()}\n")
        # 편람 예제와 분석지가 없는 입체화검토는 build.yml의 화면 검사에서 확인한다.
        tools = [tool for tool in TOOLS if tool != "grade-separation"]
        stream.write(f"tools={json.dumps(tools, separators=(',', ':'))}\n")


def performance(args):
    result = subprocess.run([sys.executable, str(args.comparator), str(args.metrics)],
                            capture_output=True, encoding="utf-8", check=False,
                            env={**os.environ, "PYTHONIOENCODING": "utf-8"})
    print(result.stdout, end="")
    print(result.stderr, end="", file=sys.stderr)
    if result.returncode == 0:
        return 0

    # The existing comparison emits this exact failure list on stderr after
    # applying SW-04 (including rechecks) to the complete set of measurements.
    failure = re.fullmatch(r"전환 기준 미달 ([a-zA-Z]+Window(?:, [a-zA-Z]+Window)*)", result.stderr.strip())
    if result.returncode != 1 or not failure:
        summary("SW-04 도구 전환", [(None, "측정 수집 또는 비교 오류. switch-times 아티팩트 참조.")])
        return 1
    failed = failure[1].split(", ")
    findings = []
    for name in failed:
        tool = ALIASES.get(normalized(name))
        row = next((line for line in result.stdout.splitlines()
                    if line.startswith(f"|{name}|") and line.endswith("|미달|")), None)
        if not row or not tool:
            summary("SW-04 도구 전환", [(None, f"실패 도구 또는 결과 행 확인 불가: {name}")])
            return 1
        _, _, base, candidate, change, _, base_return, candidate_return, _, _, _ = row.split("|")
        findings.append((tool, f"첫 열기 {base} → {candidate} ms ({change}), 복귀 {base_return} → {candidate_return} ms"))
    summary("SW-04 도구 전환", findings)
    return int(any(not advisory(tool) for tool, _ in findings))


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")

    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("scope")
    note = commands.add_parser("record")
    note.add_argument("check")
    note.add_argument("detail")
    note.add_argument("--tool")
    note.add_argument("--log")
    note.add_argument("--dpi", action="store_true")
    note.add_argument("--unattributed", action="store_true")
    perf = commands.add_parser("performance")
    perf.add_argument("comparator", type=Path)
    perf.add_argument("metrics", type=Path)
    args = parser.parse_args()
    if args.command == "scope":
        scope()
        return 0
    if args.command == "record":
        return record(args)
    return performance(args)


if __name__ == "__main__":
    sys.exit(main())
