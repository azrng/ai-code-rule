"""通过独立命令与离线浏览器核对作品统计和数据边界。"""
import json
import subprocess
import sys
import tempfile
import unittest
from datetime import date
from pathlib import Path

from openpyxl import Workbook
from playwright.sync_api import sync_playwright

SKILL = Path(__file__).resolve().parents[2] / "skills" / "writing-skills" / "content-analytics"
HEADER = "平台,账号,体裁,观察小时,口径,作品ID,标题,发布日期,阅读,收藏"
MAPPED = "笔记编号,笔记标题,发布日,阅读次数,收藏次数"
MAP = SKILL / "assets/mapping.json"


class Analytics(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        self.out = self.root / "复盘"

    def run_cli(self, *args, fails=False):
        cmd = [sys.executable, "-X", "utf8", SKILL / "scripts/analyze.py", *args, "--out", self.out]
        proc = subprocess.run(cmd, cwd=self.root, capture_output=True, text=True, encoding="utf-8")
        if fails:
            self.assertNotEqual(proc.returncode, 0, proc.stdout)
            self.assertNotIn("Traceback", proc.stderr)
            return proc.stderr
        self.assertEqual(proc.returncode, 0, proc.stderr)
        return json.loads((self.out / "summary.json").read_text("utf-8"))

    def test_group_keys_and_duplicate_snapshots(self):
        one = self.root / "甲.csv"
        two = self.root / "乙.csv"
        row = "公众号,甲,图文,24,自然,01,标题,2026-04-05,100,10"
        one.write_text(HEADER + "\n" + row, "utf-8")
        self.assertIn("重复", self.run_cli(one, one, fails=True))
        self.assertFalse(self.out.exists())
        rows = [row.replace("24", "48"), row.replace("甲", "乙"), row.replace("公众号", "小红书"),
                row.replace("图文", "视频").replace("01", "02"), row.replace("自然", "活动").replace("01", "03")]
        two.write_text("\n".join([HEADER, *rows]), "utf-8-sig")
        result = self.run_cli(one, two)
        self.assertEqual(6, len(result["分组"]))
        self.assertTrue(all(g["统计"]["阅读"]["汇总值"] == 100 for g in result["分组"]))
        self.assertIn("已存在", self.run_cli(one, fails=True))
        self.assertEqual(result, json.loads((self.out / "summary.json").read_text("utf-8")))

    def test_pair_coverage_zero_and_missing(self):
        path = self.root / "丙.csv"
        path.write_text("\n".join([
            MAPPED + ",备注", '01,甲,2026-05-02,"1,000",0,保留',
            "02,乙,2026-05-01,100,10,", "03,丙,2026-05-04,0,2,", "04,丁,2026-05-03,50,—,",
        ]), "gb18030")
        result = self.run_cli(path, "--map", MAP, "--encoding", "gb18030")
        self.assertIn("备注", result["提醒"][0])
        g = result["分组"][0]
        self.assertEqual(["02", "01", "04", "03"], [row["作品ID"] for row in g["作品"]])
        self.assertEqual([10, 0, None, None], [row["每百阅读收藏"] for row in g["作品"]])
        self.assertEqual(3, g["统计"]["收藏"]["有效篇数"])
        stat = g["题材对照"][0]["统计"]["每百阅读收藏"]
        self.assertEqual(2, stat["有效篇数"])
        self.assertEqual(5, stat["中位数"])
        self.assertAlmostEqual(100 * 10 / 1100, stat["汇总值"])

    def test_invalid_values_and_conflicting_columns(self):
        path = self.root / "明细.csv"
        for value in ["-1", "1万", "5%"]:
            path.write_text(f"{MAPPED}\n01,标题,2026-04-05,100,{value}", "utf-8")
            self.assertIn("第 2 行", self.run_cli(path, "--map", MAP, fails=True))
        for field, reason in [("账号", "覆盖"), ("阅读", "标准列"), ("阅读次数", "重名列")]:
            path.write_text(f"{MAPPED},{field}\n01,标题,2026-04-05,100,1,2", "utf-8")
            self.assertIn(reason, self.run_cli(path, "--map", MAP, fails=True))
        self.assertFalse(self.out.exists())

    def test_invalid_clicks_no_valid_pair(self):
        path = self.root / "明细.csv"
        path.write_text(f"{MAPPED},曝光,点击\n01,标题,2026-04-05,20,2,50,51", "utf-8")
        result = self.run_cli(path, "--map", MAP)
        self.assertIn("点击超过曝光", result["提醒"][0])
        stats = result["分组"][0]["统计"]
        self.assertEqual(51, stats["点击"]["汇总值"])
        self.assertIsNone(stats["点击率（%）"]["汇总值"])

    def test_workbook_dates_formulas_and_text_ids(self):
        path = self.root / "导出.xlsx"
        book = Workbook()
        sheet = book.create_sheet("明细")
        sheet.append(MAPPED.split(","))
        sheet.append([1234567890123456, "乙", date(2026, 5, 6), 100, "=1+2"])
        book.save(path)
        self.assertIn("--sheet", self.run_cli(path, "--map", MAP, fails=True))
        args = [path, "--map", MAP, "--sheet", "明细"]
        self.assertIn("长作品ID", self.run_cli(*args, fails=True))
        sheet["A2"] = "01234567890123456"
        book.save(path)
        self.assertIn("公式", self.run_cli(*args, fails=True))
        sheet["E2"] = 3
        book.save(path)
        book.close()
        row = self.run_cli(*args)["分组"][0]["作品"][0]
        self.assertEqual("01234567890123456", row["作品ID"])
        self.assertEqual("2026-05-06", row["发布日期"])
        self.assertEqual(3, row["每百阅读收藏"])

    def test_offline_report_and_untrusted_titles(self):
        sample = (SKILL / "assets/example.csv").read_text("utf-8")
        title = "</script><b>按原样显示</b>"
        path = self.root / "样例.csv"
        path.write_text(sample.replace("新家第一晚", title), "utf-8")
        self.run_cli(path)
        with sync_playwright() as playwright:
            browser = playwright.chromium.launch()
            page = browser.new_page(offline=True, viewport={"width": 375, "height": 800})
            page.goto((self.out / "report.html").as_uri())
            self.assertIn(title, page.locator("#chart").inner_text())
            self.assertEqual("825", page.locator("#median").inner_text())
            self.assertIn("W05", page.locator("#review").inner_text())
            self.assertIn("W04", page.locator("#review").inner_text())
            self.assertEqual(2, page.locator("#topics tr").count())
            page.select_option("#group", "1")
            page.select_option("#metric", "点击率（%）")
            self.assertEqual("2 / 3", page.locator("#coverage").inner_text())
            self.assertEqual("5.38", page.locator("#total").inner_text())
            self.assertIn("不足三篇", page.locator("#review").inner_text())
            self.assertTrue(page.evaluate("document.documentElement.scrollWidth <= innerWidth"))
            browser.close()
