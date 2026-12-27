"""只用虚构输入和本机服务核对静态报告与可选交互。"""
import json
import os
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path
from urllib.request import urlopen

from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[2] / "skills" / "news-summary" / "lib"


@unittest.skipUnless(shutil.which("node"), "新闻摘要需要 Node.js")
class News(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        self.env = dict(os.environ, NEWS_WORK_DIR=str(self.root), NEWS_PORT="0")

    def generate(self):
        entries = [{"title": "<b>标题</b>", "category": "虚构", "source": "示例", "time": "2026-01-01",
                    "summary": "摘要", "url": "https://example.org/a"}]
        source = self.root / "news.json"
        source.write_text(json.dumps(entries), encoding="utf-8-sig")
        result = subprocess.run(["node", ROOT / "generator.js", "每日新闻", source], env=self.env,
                                cwd=self.root, capture_output=True, text=True, encoding="utf-8", timeout=10)
        self.assertEqual(0, result.returncode, result.stderr)
        return Path(result.stdout.strip())

    def test_static_summary_needs_no_server(self):
        report = self.generate()
        self.assertEqual(report.parent.parent, self.root / "news-summary")
        self.assertNotEqual(report, self.generate())
        html = report.read_text("utf-8")
        self.assertIn("&lt;b&gt;标题&lt;/b&gt;", html)
        self.assertIn('href="https://example.org/a"', html)
        self.assertNotIn("<script", html)
        self.assertNotIn("localhost", html)

    def test_interactive_mode_uses_own_port_and_preserves_static_file(self):
        report = self.generate()
        before = report.read_bytes()
        with subprocess.Popen(["node", ROOT / "server.js"], env=self.env, cwd=self.root,
                              stdout=subprocess.PIPE, text=True, encoding="utf-8") as server:
            try:
                origin = server.stdout.readline().strip()
                self.assertRegex(origin, r"^http://127[.]0[.]0[.]1:[1-9][0-9]*$")
                with urlopen(origin + "/" + report.relative_to(self.root).as_posix(), timeout=5) as response:
                    self.assertIn(b'/news-ai.js', response.read())
                with urlopen(origin + "/check-analysis?timestamp=" + report.parent.name + "&newsId=1",
                             timeout=5) as response:
                    self.assertFalse(json.load(response)["exists"])
                with sync_playwright() as playwright:
                    browser = playwright.chromium.launch()
                    page = browser.new_page()
                    page.goto(report.as_uri())
                    self.assertEqual(0, page.locator("button").count())
                    page.goto(origin + "/" + report.relative_to(self.root).as_posix())
                    page.locator(".ai-analyze-btn").wait_for(timeout=5000)
                    browser.close()
                self.assertEqual(before, report.read_bytes())
            finally:
                server.terminate()
