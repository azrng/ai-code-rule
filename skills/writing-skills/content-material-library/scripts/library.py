"""在项目指定的本地索引中收录、检索和追踪素材，不请求外部资源。"""
import argparse
import json
import os
import re
import sys
import tempfile
import unicodedata
from contextlib import contextmanager
from pathlib import Path
from urllib.parse import urlsplit, urlunsplit

SCOPES = ("内部", "可转述", "可引用")
CHECKS = ("待核验", "已核验", "有争议")
FIELDS = ("title", "kind", "source", "note", "check", "scope")


def normalized(text):
    return " ".join(unicodedata.normalize("NFKC", text).casefold().split())


def origin(text):
    url = urlsplit(text)
    if url.scheme not in ("http", "https"):
        return text.strip()
    # 只忽略常见追踪参数。路径、页内位置和其他查询值可能决定材料内容。
    query = "&".join(p for p in url.query.split("&") if not p.lower().startswith("utm_"))
    return urlunsplit((url.scheme, url.netloc.lower(), url.path, query, url.fragment))


def filled(value):
    return isinstance(value, str) and bool(value.strip())


def validate(items):
    if not isinstance(items, list):
        raise ValueError("索引中的 materials 应为数组")
    ids, facts = set(), {}
    for row in items:
        if not isinstance(row, dict) or not all(filled(row.get(k)) for k in ("id", *FIELDS)):
            raise ValueError("素材编号、标题、类别、出处、摘要、核验和使用范围均须填写")
        for key in ("tags", "used_in"):
            if not isinstance(row.get(key), list) or not all(map(filled, row[key])):
                raise ValueError(f"{key} 必须为字符串数组")
        if row["check"] not in CHECKS or row["scope"] not in SCOPES:
            raise ValueError("请检查核验状态和使用范围")
        ident = row["id"]
        if not re.fullmatch(r"[\w-]+", ident) or ident in ids:
            raise ValueError(f"素材编号重复或含非法字符：{ident}")
        ids.add(ident)
        key = origin(row["source"]), normalized(row["note"])
        if key in facts:
            raise ValueError(f"与 {facts[key]} 的出处和摘要重复，请复用或修订原条目")
        facts[key] = ident


def read(file):
    if not file.exists():
        return {"schema": "content-materials/1", "materials": []}
    data = json.loads(file.read_text("utf-8-sig"))
    if not isinstance(data, dict) or data.get("schema") != "content-materials/1":
        raise ValueError("文件不是本技能的素材索引，请沿用原格式或改用新路径")
    validate(data.get("materials"))
    return data


@contextmanager
def update(file):
    if file.suffix.lower() != ".json" or file.is_symlink():
        raise ValueError("请选择独立的 .json 索引文件，不能使用符号链接")
    lock = file.with_suffix(".json.lock")
    with lock.open("x") as handle:
        handle.write(str(os.getpid()))
    try:
        data = read(file)
        yield data["materials"]
        validate(data["materials"])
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


def matches(row, args):
    if args.unused and row["used_in"]:
        return False
    if args.kind and normalized(args.kind) != normalized(row["kind"]):
        return False
    if args.check and args.check != row["check"]:
        return False
    if args.scope and args.scope != row["scope"]:
        return False
    if not set(map(normalized, args.tag)).issubset(map(normalized, row["tags"])):
        return False
    content = normalized(" ".join([row["id"], row["title"], row["source"], row["note"],
                                    *row["tags"], *row["used_in"]]))
    return all(normalized(term) in content for term in args.words)


def change(items, args):
    row = next((r for r in items if r["id"] == args.id), None)
    if args.action == "add":
        if row:
            raise ValueError("编号已存在，请使用 edit 或更换编号")
        row = dict(id=args.id, tags=[], used_in=[], check="待核验", scope="内部")
        items.append(row)
    if row is None:
        raise ValueError("素材不存在")
    if args.action == "use":
        work = args.work.strip()
        if work not in row["used_in"]:
            row["used_in"].append(work)
        return row
    if args.action == "edit" and any(getattr(args, k) is not None and getattr(args, k) != row[k]
                                     for k in ("source", "note")):
        # 旧出处的核验与使用许可不能直接套在新内容上。
        row.update(check="待核验", scope="内部")
    for key in FIELDS:
        value = getattr(args, key)
        if value is not None:
            row[key] = value.strip()
    if args.tag is not None:
        row["tags"] = list(dict.fromkeys(tag.strip() for tag in args.tag))
    if any(other is not row and (normalized(other["title"]) == normalized(row["title"])
           or normalized(other["note"]) == normalized(row["note"])) for other in items):
        print("提醒：有同题或同摘要记录，请核对来源和角度", file=sys.stderr)
    return row


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--file", type=Path, required=True, help="项目内的素材索引 JSON 路径")
    commands = cli.add_subparsers(dest="action", required=True)
    for name in ("add", "edit", "find"):
        cmd = commands.add_parser(name)
        if name == "find":
            cmd.add_argument("words", nargs="*")
            cmd.add_argument("--unused", action="store_true")
        else:
            cmd.add_argument("id")
            for field in ("title", "source", "note"):
                cmd.add_argument("--" + field, required=name == "add")
        cmd.add_argument("--kind", required=name == "add")
        cmd.add_argument("--scope", choices=SCOPES)
        cmd.add_argument("--check", choices=CHECKS)
        cmd.add_argument("--tag", action="append", default=[] if name == "find" else None)
    use = commands.add_parser("use")
    use.add_argument("id")
    use.add_argument("--work", required=True)
    args = cli.parse_args()
    try:
        if args.action == "find":
            result = [row for row in read(args.file)["materials"] if matches(row, args)]
        else:
            with update(args.file) as items:
                result = change(items, args)
        print(json.dumps(result, ensure_ascii=False, indent=2))
    except (OSError, ValueError) as exc:
        cli.exit(1, f"素材操作失败：{exc}\n")


if __name__ == "__main__":
    main()
