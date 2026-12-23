"""Keep the three most recently published beta releases and preserve Git tags."""

import argparse
import base64
from html import escape
import json
import os
from pathlib import Path
import re
import subprocess

BETA_TAG = re.compile(r"(v0\.1\.0-beta\.[0-9]+|v[0-9]+\.[0-9]+\.[0-9]+-beta)")
ARCHIVE_PATH = "docs/archive/releases.md"


def api(endpoint, *args, fields=None):
    result = subprocess.run(
        ["gh", "api", endpoint, *args, *(["--input", "-"] if fields is not None else [])],
        input=json.dumps(fields) if fields is not None else None,
        capture_output=True,
        text=True,
        check=False,
    )
    if result.returncode:
        raise SystemExit(result.stderr.strip())
    if "--paginate" in args:
        return [json.loads(line) for line in result.stdout.splitlines()]
    return json.loads(result.stdout) if result.stdout else None


def published_betas(releases):
    return sorted(
        (release for release in releases
         if not release["draft"] and release["published_at"] and BETA_TAG.fullmatch(release["tag_name"])),
        key=lambda release: (release["published_at"], release["id"]),
        reverse=True,
    )


def archive_row(release):
    def asset_label(asset):
        name = escape(asset["name"]).replace("|", "&#124;").replace("\n", " ").replace("\r", " ")
        return f"<code>{name}</code> ({asset['size']:,} bytes)"

    assets = "<br>".join(asset_label(asset) for asset in release["assets"]) or "—"
    return f"| `{release['tag_name']}` | {release['published_at']} | {assets} |"


def add_rows(document, releases):
    lines = set(document.splitlines())
    rows = [row for release in reversed(releases) if (row := archive_row(release)) not in lines]
    return document.rstrip() + "\n" + "\n".join(rows) + "\n" if rows else document


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", default=os.environ.get("GITHUB_REPOSITORY"), required=not os.environ.get("GITHUB_REPOSITORY"))
    parser.add_argument("--published-tag", required=True, help="Verified published beta required before cleanup")
    parser.add_argument("--expect-delete", type=Path, help="JSON array of exactly the tags authorized for manual cleanup")
    parser.add_argument("--apply", action="store_true", help="Commit the inventory and delete the recorded releases")
    args = parser.parse_args()
    repo = f"repos/{args.repo}"

    def current():
        releases = api(f"{repo}/releases?per_page=100", "--paginate", "--jq", ".[]")
        betas = published_betas(releases)
        return [
            {
                **{key: release[key] for key in ("id", "tag_name", "published_at")},
                "assets": [
                    {key: asset[key] for key in ("id", "name", "size", "digest")}
                    for asset in release["assets"]
                ],
            }
            for release in betas
        ]

    betas = current()
    if args.published_tag not in {release["tag_name"] for release in betas[:3]}:
        raise SystemExit(f"{args.published_tag} is not among the three newest published betas")
    expired = betas[3:]
    tags = {release["tag_name"] for release in expired}
    if args.expect_delete and tags != set(json.loads(args.expect_delete.read_text())):
        raise SystemExit("Expired releases do not match the authorized list.")
    size = sum(asset["size"] for release in expired for asset in release["assets"])
    print(f"Keep: {', '.join(release['tag_name'] for release in betas[:3])}", flush=True)
    print(f"Prune: {len(expired)} releases, {size:,} bytes", flush=True)
    if not args.apply or not expired:
        return

    branch = api(repo)["default_branch"]
    archive = f"{repo}/contents/{ARCHIVE_PATH}"
    stored = api(archive, "--method", "GET", "-f", f"ref={branch}")
    document = base64.b64decode(stored["content"]).decode()
    updated = add_rows(document, expired)
    if updated != document:
        commit = api(archive, "--method", "PUT", fields={
            "branch": branch,
            "message": "Archive expiring beta release metadata",
            "sha": stored["sha"],
            "content": base64.b64encode(updated.encode()).decode(),
        })
        print(f"Archive commit: {commit['commit']['sha']}", flush=True)

    saved = api(archive, "--method", "GET", "-f", f"ref={branch}")
    lines = set(base64.b64decode(saved["content"]).decode().splitlines())
    if any(archive_row(release) not in lines for release in expired):
        raise SystemExit("The archive is incomplete. No releases were deleted.")
    if current() != betas:
        raise SystemExit("The published beta list changed during archiving. No releases were deleted.")
    for release in expired:
        api(f"{repo}/releases/{release['id']}", "--method", "DELETE")
        print(f"Deleted {release['tag_name']}", flush=True)


if __name__ == "__main__":
    main()
