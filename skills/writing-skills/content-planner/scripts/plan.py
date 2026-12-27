"""预览和维护本地内容日历。仅 --save 落盘，所有状态均为本地记录。"""
import argparse
import json
import os
import sys
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True
from schedule import STATES, calendar, day, merge, review, validate

SCHEMA = "content-planner/1"


def read(file):
    return json.loads(file.read_text("utf-8-sig"))


def materials_index(file):
    if not file:
        return None
    data = read(file)
    if not isinstance(data, dict) or data.get("schema") != "content-materials/1":
        raise ValueError("指定的素材库格式不匹配")
    index = {}
    items = data.get("materials")
    if not isinstance(items, list):
        raise ValueError("缺少素材数组")
    for item in items:
        if not isinstance(item, dict) or not all(isinstance(item.get(k), str)
                                                 for k in ("id", "check", "scope")):
            raise ValueError("素材记录缺少编号、核验或使用范围")
        if not isinstance(item.get("used_in"), list) or not all(isinstance(work, str) for work in item["used_in"]):
            raise ValueError("素材的使用记录应为作品数组")
        if item["check"] not in ("待核验", "已核验", "有争议") or item["scope"] not in ("内部", "可转述", "可引用"):
            raise ValueError("无法识别素材的核验状态或使用范围")
        if item["id"] in index:
            raise ValueError("素材编号重复")
        index[item["id"]] = item
    return index


def save(file, data, original):
    if file.suffix.lower() != ".json" or file.is_symlink():
        raise ValueError("请选择独立的 .json 排期文件，不能使用符号链接")
    lock = file.with_suffix(".json.lock")
    with lock.open("x") as handle:
        handle.write(str(os.getpid()))
    try:
        if (file.read_bytes() if file.exists() else None) != original:
            raise ValueError("排期已被其他操作修改，请重新预览")
        payload = json.dumps(data, ensure_ascii=False, indent=2) + "\n"
        with tempfile.NamedTemporaryFile(dir=file.parent, delete=False) as tmp:
            stage = Path(tmp.name)
        try:
            stage.write_text(payload, encoding="utf-8")
            stage.replace(file)
        finally:
            stage.unlink(missing_ok=True)
    finally:
        lock.unlink()


def run(args):
    baseline = args.file.read_bytes() if args.file.exists() else None
    data = json.loads(baseline.decode("utf-8-sig")) if baseline is not None else {"schema": SCHEMA, "items": []}
    if not isinstance(data, dict) or data.get("schema") != SCHEMA:
        raise ValueError("文件不是本技能的排期表，请沿用原格式或改用新路径")
    rows = data.get("items")
    validate(rows)
    materials = materials_index(args.library)
    if args.action == "list":
        if args.start and args.end and args.start > args.end:
            raise ValueError("起始日期晚于截止日期")
        return {"items": calendar(rows, args)}
    if args.action == "check":
        return {"count": len(rows), "warnings": review(rows, materials)}
    changes = read(args.batch)
    result, changed = merge(rows, changes, args.action)
    report = {
        "saved": args.save,
        "before": [row for row in rows if row["id"] in changed],
        "after": [row for row in result if row["id"] in changed],
        "warnings": review(result, materials),
    }
    if args.save:
        save(args.file, {**data, "items": result}, baseline)
    return report


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--file", required=True, type=Path, help="项目内的内容排期 JSON 路径")
    cli.add_argument("--library", type=Path, help="可选，只读核对素材编号与使用范围")
    commands = cli.add_subparsers(dest="action", required=True)
    commands.add_parser("check")
    view = commands.add_parser("list")
    for name in ("account", "platform", "series", "material"):
        view.add_argument("--" + name)
    view.add_argument("--state", choices=STATES)
    view.add_argument("--start", type=day)
    view.add_argument("--end", type=day)
    for name in ("add", "edit"):
        cmd = commands.add_parser(name)
        cmd.add_argument("batch", type=Path, help="待新增条目或指定编号的局部变更数组")
        cmd.add_argument("--save", action="store_true", help="写入本地排期表")
    args = cli.parse_args()
    try:
        print(json.dumps(run(args), ensure_ascii=False, indent=2))
    except (OSError, ValueError) as exc:
        cli.exit(1, f"排期操作失败：{exc}\n")


if __name__ == "__main__":
    main()
