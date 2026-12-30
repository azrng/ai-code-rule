"""不依赖 Companion 工作区或发布程序的准备逻辑测试。"""

import unittest

from prepare import inject_failure, recommended


class PrepareTests(unittest.TestCase):
    def test_recommendation_groups(self):
        manifest = {"skills": [
            {"id": "manual"},
            {"id": "disabled", "when": []},
            {"id": "wrong", "when": {"form": "web", "backend": "other"}},
            {"id": "missing", "when": {"frontend": "react"}},
            {"id": "one", "when": {"form": "web"}},
            {"id": "two", "when": [
                {"form": "desktop"},
                {"form": "web", "backend": ["dotnet", "python"]},
            ]},
        ]}
        selection = {"form": "web", "backend": "DotNet"}
        self.assertEqual(["one", "two"], recommended(manifest, selection))

    def test_only_button_changes(self):
        source = '开头\r\n<Button onClick={() => setEditor("new")}>新建约定</Button>\r\n'
        self.assertEqual(source.replace('"new"', 'null'), inject_failure(source))

    def test_unknown_or_ambiguous_button_stops_setup(self):
        for source in ("新建约定", '新建约定\nsetEditor("new")', '新建约定 setEditor("new")' * 2):
            with self.subTest(source=source), self.assertRaises(ValueError):
                inject_failure(source)


if __name__ == "__main__":
    unittest.main()
