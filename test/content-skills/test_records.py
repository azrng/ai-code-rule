"""在临时项目中验证两个可单独导入的记录工具。"""
import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

SKILLS = Path(__file__).resolve().parents[2] / "skills" / "writing-skills"
PLAN = SKILLS / "content-planner"
LIBRARY = SKILLS / "content-material-library"


class Records(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        self.plan = [PLAN / "scripts/plan.py", "--file", "排期.json"]
        self.library = [LIBRARY / "scripts/library.py", "--file", "素材.json"]
        self.add = ["add", PLAN / "assets/add.json", "--save"]

    def run_cli(self, cmd, *args, fails=False):
        proc = subprocess.run([sys.executable, "-X", "utf8", *cmd, *args], cwd=self.root,
                              capture_output=True, text=True, encoding="utf-8")
        if fails:
            self.assertNotEqual(proc.returncode, 0, proc.stdout)
            self.assertNotIn("Traceback", proc.stderr)
            return proc.stderr
        self.assertEqual(proc.returncode, 0, proc.stderr)
        return json.loads(proc.stdout)

    def batch(self, *rows):
        path = self.root / "本次变更.json"
        path.write_text(json.dumps(rows, ensure_ascii=False), encoding="utf-8-sig")
        return path

    def test_read_only(self):
        self.assertEqual([], self.run_cli(self.library, "find"))
        self.assertEqual([], self.run_cli(self.plan, "list")["items"])
        self.assertFalse(self.run_cli(self.plan, *self.add[:2])["saved"])
        self.assertEqual([], list(self.root.iterdir()))

    def test_library_provenance_filters_and_usage(self):
        fields = ["--kind", "网页", "--title", "箱号", "--tag", "收纳", "--tag", "生活"]
        link = "https://example.org/article"
        self.run_cli(self.library, "add", "M01", *fields, "--source", link, "--note", "箱号  放侧面",
                     "--scope", "可转述", "--check", "已核验")
        self.assertIn("重复", self.run_cli(self.library, "add", "M02", *fields, "--source",
                                       link + "?utm_source=test", "--note", "箱号 放侧面", fails=True))
        self.run_cli(self.library, "add", "M02", *fields, "--source", link, "--note", "另一个例子")
        result = self.run_cli(self.library, "find", "侧面", "--tag", "生活", "--tag", "收纳", "--scope", "可转述")
        self.assertEqual(["M01"], [row["id"] for row in result])
        row = self.run_cli(self.library, "edit", "M01", "--source", "新来源")
        self.assertEqual(("待核验", "内部"), (row["check"], row["scope"]))
        for _ in range(2):
            row = self.run_cli(self.library, "use", "M01", "--work", "作品一")
            self.assertEqual(["作品一"], row["used_in"])
        self.assertEqual(["M02"], [r["id"] for r in self.run_cli(self.library, "find", "--unused")])

    def test_calendar_conflicts_and_material_lookup(self):
        self.run_cli(self.plan, *self.add)
        self.assertEqual([], self.run_cli(self.plan, "check")["warnings"])
        updates = self.batch(dict(id="W01", date="2027-01-05", platform="小红书",
                                  series="搬家观察", position="01", materials=["M01", "失效编号"],
                                  angle="同一摞箱子从正面看，侧标改变了什么。"))
        report = self.run_cli(self.plan, "--library", LIBRARY / "assets/materials.json", "edit", updates)
        for word in ["同日安排", "栏目序号", "主题和角度", "待核验", "失效编号"]:
            self.assertIn(word, " ".join(report["warnings"]))
        self.assertEqual([], self.run_cli(self.plan, "check")["warnings"])
        self.run_cli(self.plan, "edit", PLAN / "assets/edit.json", "--save")
        rows = self.run_cli(self.plan, "list", "--start", "2027-01-06", "--end", "2027-01-06",
                            "--material", "M01", "--platform", "小红书", "--account", "生活整理")["items"]
        self.assertEqual(["X01"], [r["id"] for r in rows])

    def test_usage_matches_the_actual_work(self):
        self.run_cli(self.library, "add", "M01", "--source", "口述", "--kind", "经历", "--title", "装箱",
                     "--note", "箱号", "--scope", "可转述", "--check", "已核验")
        self.run_cli(self.library, "use", "M01", "--work", "箱号.md")
        self.run_cli(self.plan, *self.add)
        self.run_cli(self.plan, "edit", self.batch(dict(id="X01", work="箱号.md")), "--save")
        report = self.run_cli(self.plan, "--library", "素材.json", "check")
        self.assertEqual(1, len(report["warnings"]))
        self.assertIn("W01", report["warnings"][0])

    def test_frozen_and_atomic(self):
        self.run_cli(self.plan, *self.add)
        self.run_cli(self.plan, "edit", self.batch(dict(id="X01", state="已发布", published="2027-01-06")), "--save")
        before = (self.root / "排期.json").read_bytes()
        for patch in [dict(id="X01", topic="不应替换"), dict(id="W01", state="已发布"),
                      dict(id="W01", date="2027-02-29"), dict(id="未知"), dict(id="W01", typo="未知字段")]:
            self.run_cli(self.plan, "edit", self.batch(patch), "--save", fails=True)
        self.run_cli(self.plan, "edit", self.batch(dict(id="W01", state="搁置"), dict(id="X01", memo="覆盖")),
                     "--save", fails=True)
        self.assertEqual(before, (self.root / "排期.json").read_bytes())
        rows = self.run_cli(self.plan, "list", "--start", "2027-01-06", "--end", "2027-01-06")["items"]
        self.assertEqual("2027-01-05", rows[0]["date"])

    def test_foreign_files(self):
        for cmd, args in [(self.plan, self.add), (self.library, ["add", "M01", "--source", "口述",
                           "--kind", "经历", "--title", "装箱", "--note", "箱号"])]:
            for text in ["{}", "用户原有记录", '{"schema":"未知"}']:
                file = self.root / cmd[2]
                file.write_text(text, encoding="utf-8")
                self.run_cli(cmd, *args, fails=True)
                self.assertEqual(text, file.read_text("utf-8"))


if __name__ == "__main__":
    unittest.main()
