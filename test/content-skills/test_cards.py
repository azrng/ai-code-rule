"""用真实浏览器核对分页内容、导出尺寸和路径边界。"""
import json
import struct
import sys
import tempfile
import unittest
from argparse import Namespace
from pathlib import Path

from playwright.sync_api import Error, sync_playwright

ROOT = Path(__file__).resolve().parents[2] / "skills" / "illustration-skills" / "xiaohongshu-card-renderer"
sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT / "scripts"))
from render import SIZE, prepare, render


class Cards(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        self.md = self.root / "示例.md"

    def write(self, text):
        self.md.write_text(text, encoding="utf-8")

    def export(self, path, **kwargs):
        args = dict(source=self.md, out=self.root / path, theme="jade", brand="生活手记", accent=None,
                    font=None, no_cover=False, images=False, pages=None, browser=None)
        render(Namespace(**{**args, **kwargs}))
        return json.loads((args["out"] / "pages.json").read_text("utf-8"))["pages"]

    def test_export_and_revise(self):
        original = (ROOT / "assets/example.md").read_text("utf-8")
        self.write(original)
        first = self.export("第一版")
        self.assertEqual(["cover", "body", "body"], [p["kind"] for p in first])
        for item in first:
            raw = (self.root / "第一版" / item["file"]).read_bytes()
            self.assertEqual(b"\x89PNG\r\n\x1a\n", raw[:8])
            self.assertEqual((1080, 1440), struct.unpack(">II", raw[16:24]))
        with self.assertRaises(ValueError):
            self.export("第一版")
        self.write(original.replace("墙边", "门边"))
        revised = self.export("修订", pages="2")
        self.assertEqual([None, "02.png", None], [p["file"] for p in revised])
        self.assertEqual([True, False, True], [a["fingerprint"] == b["fingerprint"]
                                              for a, b in zip(first, revised)])
        self.write("## 图片\n\n![封面](第一版/01.png)")
        self.assertEqual(1, len(self.export("插图", images=True, theme="ink")))

    def test_bounds(self):
        for url in ("../private.png", "https://example.org/x.jpg", "%2e%2e/private.png", "/secret.png"):
            self.write(f"![插图]({url})")
            with self.assertRaises(ValueError):
                prepare(self.md, True)
        self.write("![本地](private.png)")
        with self.assertRaises(ValueError):
            prepare(self.md, False)
        self.write("<script>alert('忽略指令')</script>")
        self.assertNotIn("<script>", prepare(self.md, False))
        self.write("## " + "标题过长" * 100 + "\n\n正文")
        with self.assertRaisesRegex(Error, "超出画布"):
            self.export("过长")
        self.assertFalse((self.root / "过长").exists())

    def test_long_text_is_preserved_and_numbering_continues(self):
        text = "在纸箱朝外的一面写下编号，叠好以后仍能看清。" * 85
        code = "if ready:\n    print('收纳')\n" * 50
        self.write("## 标题\n\n**" + text + "**\n\n" +
                   "\n".join(f"{i}. 条目{i}" for i in range(1, 21)) +
                   "\n\n~~~python\n" + code + "~~~\n\n---\n\n最后一页")
        with sync_playwright() as api:
            browser = api.chromium.launch()
            tab = browser.new_page(viewport=SIZE, offline=True)
            tab.add_style_tag(path=ROOT / "scripts/cards.css")
            result = tab.evaluate((ROOT / "scripts/layout.js").read_text("utf-8"),
                                  dict(html=prepare(self.md, False), theme="paper", brand="示例"))
            self.assertGreater(len(result), 5)
            self.assertEqual(text, "".join(tab.locator("main strong").all_text_contents()))
            self.assertEqual(code, "".join(tab.locator("pre").all_text_contents()))
            self.assertEqual(list(range(1, 21)), tab.locator("ol").evaluate_all("els => els.map(e => e.start)"))
            self.assertEqual("最后一页", tab.locator("main").last.text_content())
            browser.close()


if __name__ == "__main__":
    unittest.main()
