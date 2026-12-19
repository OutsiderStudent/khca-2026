"""Synthetic regression tests for tool attribution in wrapped errors."""

from pathlib import Path
import runpy
import unittest


identify = runpy.run_path(str(Path(__file__).with_name("verified-tool-gate.py")))["identify"]


class ToolAttributionTests(unittest.TestCase):
    def test_tool_after_exception_prefix(self):
        self.assertEqual(
            identify("오류: System.InvalidOperationException: 엇갈림구간(검증 전) · 목표 서비스수준 입력칸이 구역을 벗어납니다."),
            ("weaving", True),
        )
        self.assertEqual(identify("오류: Khcm.Checks.ScreenFailure: 엇갈림구간(검증 전) · 화면 실패"), ("weaving", True))

    def test_shared_failure_stays_unattributed(self):
        self.assertEqual(
            identify("오류: System.InvalidOperationException: 도구 전환 중 완성된 두 화면과 다른 프레임이 표시됐습니다."),
            (None, True),
        )


if __name__ == "__main__":
    unittest.main()
