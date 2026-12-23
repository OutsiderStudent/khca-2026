"""Offline regression check. No GitHub API calls or deletions."""
from pathlib import Path
import runpy
import unittest


class BetaRetention(unittest.TestCase):
    def test_mixed_versions(self):
        published = runpy.run_path(str(Path(__file__).with_name("prune-beta-releases.py")))["published_betas"]
        tags = ["v0.1.0-beta.75", "v0.1.0-beta.76", "v0.1.0-beta.77", "v1.0.0-beta", "v1.0.0", "v1.0.1-beta"]
        releases = [dict(tag_name=tag, published_at=f"2026-12-{day:02}T00:00:00Z", id=day, draft=day == 6)
                    for day, tag in enumerate(tags, 1)]
        ordered = published(releases[::-1])
        self.assertEqual([r["tag_name"] for r in ordered[:3]], tags[3:0:-1])
        self.assertEqual([r["tag_name"] for r in ordered[3:]], tags[:1])


if __name__ == "__main__":
    unittest.main()
