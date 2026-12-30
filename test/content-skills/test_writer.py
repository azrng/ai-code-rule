"""通过命令行验证表达诊断的提示范围和原稿保护。"""

import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


SCRIPT = Path(__file__).resolve().parents[2] / "skills/writing-skills/writer/scripts/tone.py"


class ToneTests(unittest.TestCase):
    def scan(self, text):
        with tempfile.TemporaryDirectory() as tmp:
            draft = Path(tmp) / "原稿 1.md"
            original = text.encode("utf-8-sig")
            draft.write_bytes(original)
            result = subprocess.run(
                [sys.executable, "-X", "utf8", str(SCRIPT), str(draft)],
                capture_output=True, encoding="utf-8", check=True, cwd=tmp,
            )
            self.assertEqual(original, draft.read_bytes())
            self.assertEqual([draft], list(Path(tmp).iterdir()))
            return result.stdout.splitlines()

    def test_reports_locations_without_reprinting_text(self):
        lines = self.scan("这次修改减少了填表次数。\n\n这次修改保留了原来的地址。\n然而等到下单时，同时还有另一个问题。")
        self.assertEqual(2, len(lines))
        self.assertIn("1、3", lines[0])
        self.assertIn("4", lines[1])
        self.assertNotIn("地址", "".join(lines))

    def test_skips_markdown_examples_and_direct_quotes(self):
        sample = "于是出门，因此迟到了。"
        for fenced in ["~~~", "````"]:
            text = f"# {sample}\n> {sample}\n- {sample}\n“{sample}”\n{fenced}text\n{sample}\n{fenced}"
            self.assertEqual([], self.scan(text))
            self.assertEqual(1, len(self.scan(text + "\n" + sample)))


if __name__ == "__main__":
    unittest.main()
