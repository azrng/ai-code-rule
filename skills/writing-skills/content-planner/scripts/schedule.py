"""栏目排期校验与冲突提示。计划日期和实际发稿日期分开记录。"""
import re
import unicodedata
from datetime import date

STATES = ("备选", "已排期", "制作中", "已定稿", "已发布", "搁置")
REQUIRED = {"id", "account", "platform", "series", "topic", "angle"}
OPTIONAL = {"date", "state", "published", "materials", "work", "position", "memo"}


def day(value):
    if not isinstance(value, str) or not re.fullmatch(r"\d{4}-\d{2}-\d{2}", value):
        raise ValueError(f"日期应为 YYYY-MM-DD：{value}")
    date.fromisoformat(value)
    return value


def normalize(text):
    return "".join(c for c in unicodedata.normalize("NFKC", text).casefold() if c.isalnum())


def validate(rows):
    if not isinstance(rows, list):
        raise ValueError("排期记录应为数组")
    seen = set()
    for row in rows:
        if not isinstance(row, dict) or not REQUIRED.issubset(row):
            raise ValueError("每项应有编号、账号、平台、栏目、主题和角度")
        for key, value in row.items():
            if key == "materials":
                if not isinstance(value, list) or not all(isinstance(v, str) and v.strip() for v in value):
                    raise ValueError("materials 应为素材编号数组")
            elif not isinstance(value, str) or (key in REQUIRED and not value.strip()):
                raise ValueError(f"{key} 应为文本，必填项不能为空")
        ident = row["id"]
        if not re.fullmatch(r"[\w-]+", ident) or ident in seen:
            raise ValueError(f"编号重复或含非法字符：{ident}")
        seen.add(ident)
        state = row.get("state")
        if state not in STATES:
            raise ValueError(f"{ident} 状态不合法")
        if row.get("date"):
            day(row["date"])
        elif state == "已排期":
            raise ValueError(f"{ident} 缺少计划日期")
        if (state == "已发布") != bool(row.get("published")):
            raise ValueError(f"{ident} 已发布状态与实际日期 published 必须同时填写")
        if row.get("published"):
            day(row["published"])


def merge(rows, patches, mode):
    if not isinstance(patches, list) or not patches:
        raise ValueError("变更文件须为非空数组")
    index = {row["id"]: row for row in rows}
    changed = set()
    for patch in patches:
        if not isinstance(patch, dict) or not isinstance(patch.get("id"), str):
            raise ValueError("每项变更须提供 id")
        ident = patch["id"]
        if ident in changed:
            raise ValueError(f"批次中重复变更 {ident}")
        extra = patch.keys() - REQUIRED - OPTIONAL
        if extra:
            raise ValueError(f"{ident} 未知字段：{sorted(extra)}")
        changed.add(ident)
        if mode == "add":
            if ident in index:
                raise ValueError(f"{ident} 已存在，请用 edit 局部修改")
            index[ident] = {"state": "已排期" if patch.get("date") else "备选", **patch}
        else:
            if ident not in index:
                raise ValueError(f"{ident} 不存在")
            if index[ident]["state"] == "已发布":
                raise ValueError(f"{ident} 已发布，保留原记录，请给新版另编编号")
            index[ident] = {**index[ident], **patch}
    result = list(index.values())
    validate(result)
    return result, changed


def review(rows, materials=None):
    issues = []
    found = {}
    for row in rows:
        if row["state"] == "搁置":
            continue
        ident = row["id"]
        owner = (normalize(row["platform"]), normalize(row["account"]))

        def compare(kind, *parts):
            key = (*owner, kind, *parts)
            if key in found:
                issues.append(f"{ident} 与 {found[key]} {kind}")
            else:
                found[key] = ident

        when = row.get("published") or row.get("date")
        if when:
            compare("同日安排", when)
        if row.get("position"):
            compare("栏目序号相同", normalize(row["series"]), normalize(row["position"]))
        compare("主题和角度相同", normalize(row["topic"]), normalize(row["angle"]))
        if materials is not None:
            for key in row.get("materials", []):
                if key not in materials:
                    issues.append(f"{ident} 找不到素材 {key}")
                    continue
                item = materials[key]
                if item["check"] != "已核验" or item["scope"] == "内部":
                    issues.append(f"{ident} 素材 {key} 需核对：{item['check']}、{item['scope']}")
                if any(work != row.get("work") for work in item.get("used_in", [])):
                    issues.append(f"{ident} 素材 {key} 已在其他记录使用，请核对角度")
    return issues


def calendar(rows, filters):
    def selected(row):
        if any(getattr(filters, key) and row.get(key) != getattr(filters, key)
               for key in ("account", "platform", "series", "state")):
            return False
        if filters.material and filters.material not in row.get("materials", []):
            return False
        value = row.get("published") or row.get("date")
        if not filters.start and not filters.end:
            return True
        return bool(value and (not filters.start or value >= filters.start)
                    and (not filters.end or value <= filters.end))

    return sorted(filter(selected, rows),
                  key=lambda row: (row.get("published") or row.get("date") or "待定", row["id"]))
