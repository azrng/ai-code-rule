"""分析本地导出文件，写入离线网页与结构化结果。"""
import argparse
import json
import sys
from pathlib import Path
from zipfile import BadZipFile

sys.dont_write_bytecode = True
from metrics import analyze
from sources import load, mapping


def export(directory, data):
    template = Path(__file__).with_name("report.html").read_text("utf-8-sig")
    # 数据嵌入不可执行的 JSON 元素，防止标题中的闭合标签被网页解析。
    payload = json.dumps(data, ensure_ascii=False, allow_nan=False)
    report = template.replace("<!--DATA-->", payload.replace("<", r"\u003c"))
    directory.mkdir(parents=True, exist_ok=False)
    (directory / "summary.json").write_text(payload + "\n", encoding="utf-8")
    (directory / "report.html").write_text(report, encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("files", type=Path, nargs="+", help="同一列映射的 CSV 或 XLSX")
    parser.add_argument("--map", type=Path, help="列名映射及固定分组 JSON")
    parser.add_argument("--sheet", help="XLSX 工作表名")
    parser.add_argument("--encoding", choices=["utf-8-sig", "gb18030"], default="utf-8-sig")
    parser.add_argument("--out", required=True, type=Path, help="尚不存在的报告目录")
    args = parser.parse_args()
    try:
        columns, defaults = mapping(args.map)
        rows, warnings = load(args.files, columns, defaults, args.sheet, args.encoding)
        result = analyze(rows, warnings)
        export(args.out, result)
    except FileExistsError:
        parser.error(f"输出已存在，请改用新目录：{args.out}")
    except (ValueError, OSError, BadZipFile, KeyError, OverflowError) as exc:
        parser.error(str(exc))
    print(f'{len(rows)} 条记录，{len(result["分组"])} 组。报告 {args.out / "report.html"}')
    for warning in warnings:
        print(f"提醒：{warning}", file=sys.stderr)


if __name__ == "__main__":
    main()
