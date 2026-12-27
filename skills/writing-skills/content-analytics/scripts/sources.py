"""读取逐篇 CSV / XLSX，保留指标定义与统计窗口，缺失值不补零。"""
import csv
import json
import re
from datetime import date, datetime
from pathlib import Path

GROUP = ("平台", "账号", "体裁", "观察小时", "口径")
FIELDS = (*GROUP, "作品ID", "标题", "发布日期", "题材")
COUNTS = ("曝光", "点击", "阅读", "点赞", "收藏", "评论", "分享", "作品新增关注")
MISSING = {"", "-", "--", "—", "未知", "暂无", "N/A", "NA", "NULL"}


def text(value):
    return "" if value is None else str(value).strip()


def missing(value):
    return text(value).upper() in MISSING


def integer(value, name):
    if missing(value):
        return None
    if isinstance(value, float) and value.is_integer():
        value = int(value)
    if not re.fullmatch(r"(?:[0-9]+|[0-9]{1,3}(?:,[0-9]{3})+)", text(value)):
        raise ValueError(f"{name} 需要非负整数。缩写、百分比或负数不能直接作为计数")
    return int(text(value).replace(",", ""))


def day(value):
    if isinstance(value, datetime):
        value = value.date()
    try:
        return date.fromisoformat(text(value).replace("/", "-")).isoformat()
    except ValueError as exc:
        raise ValueError("发布日期应为 YYYY-MM-DD 或 Excel 日期") from exc


def mapping(path):
    if not path:
        return {}, {}
    data = json.loads(path.read_text("utf-8-sig"))
    if not isinstance(data, dict) or set(data) - {"columns", "defaults"}:
        raise ValueError("映射文件仅支持 columns 与 defaults 对象")
    columns, defaults = data.get("columns", {}), data.get("defaults", {})
    if not isinstance(columns, dict) or not isinstance(defaults, dict):
        raise ValueError("columns 与 defaults 都应为对象")
    for key, value in columns.items():
        if key not in FIELDS + COUNTS or not isinstance(value, str) or not value.strip():
            raise ValueError(f"列映射无效：{key}")
    for key, value in defaults.items():
        if key not in (*GROUP, "题材") or type(value) not in (str, int) or missing(value):
            raise ValueError(f"固定值仅适用于分组字段和题材：{key}")
    if columns.keys() & defaults.keys():
        raise ValueError("同一字段不能既映射列又设固定值")
    return columns, defaults


def records(path, sheet, encoding):
    if path.suffix.lower() == ".csv":
        with path.open(encoding=encoding, newline="") as stream:
            # 单元格元组依次表示原始值和是否为公式或错误。
            for values in csv.reader(stream, strict=True):
                yield [(v, False) for v in values]
        return
    if path.suffix.lower() != ".xlsx":
        raise ValueError("仅支持 CSV 或 XLSX")
    try:
        import defusedxml  # 加载工作簿前确认防护依赖可用
        import openpyxl
    except ImportError as exc:
        raise ValueError("读取 XLSX 需要 openpyxl 和 defusedxml，也可以使用 CSV") from exc
    book = openpyxl.load_workbook(path, read_only=True, data_only=False, keep_links=False)
    try:
        if sheet is None and len(book.worksheets) != 1:
            raise ValueError("工作簿含多个工作表，请用 --sheet 指定工作表")
        if sheet is not None and sheet not in [s.title for s in book.worksheets]:
            raise ValueError(f"没有名为 {sheet} 的工作表")
        table = book[sheet] if sheet is not None else book.worksheets[0]
        table.reset_dimensions()
        for row in table.iter_rows():
            yield [(cell.value, cell.data_type in ("f", "e")) for cell in row]
    finally:
        book.close()


def resolve(header, columns, defaults):
    if not header or any(bad for _, bad in header):
        raise ValueError("首行应为普通列名")
    labels = [text(v) for v, _ in header]
    names = [v for v in labels if v]
    if len(names) != len(set(names)):
        raise ValueError("表头存在重名列")
    index = {}
    for key in FIELDS + COUNTS:
        label = columns.get(key, key)
        if key in defaults:
            if key in labels:
                raise ValueError(f"固定值不能覆盖已有列：{key}")
        elif label in labels:
            if key != label and key in labels:
                raise ValueError(f"同时存在标准列与映射列：{key}、{label}")
            index[key] = labels.index(label)
        elif key in columns or (key in FIELDS and key != "题材"):
            raise ValueError(f"缺少列 {label}，可用 --map 指定列名和分组")
    if len(index) != len(set(index.values())):
        raise ValueError("同一列不能映射为多个字段")
    if not index.keys() & set(COUNTS):
        raise ValueError("没有可识别的计数指标，请核对列映射")
    ignored = [name for i, name in enumerate(labels) if name and i not in index.values()]
    return index, ignored


def parse(values, index, defaults):
    data = dict(defaults)
    for name, pos in index.items():
        value, bad = values[pos] if pos < len(values) else (None, False)
        if bad:
            raise ValueError(f"{name} 含公式或错误，请先另存为已核对的值")
        if name == "作品ID" and isinstance(value, (int, float)) and abs(value) >= 10**15:
            raise ValueError("长作品ID应从原始来源以文本格式导入，防止 Excel 丢失精度")
        data[name] = value
    for key in FIELDS:
        if key != "题材" and missing(data.get(key)):
            raise ValueError(f"缺少{key}")
    result = {key: text(data.get(key)) for key in FIELDS}
    if missing(result["题材"]):
        result["题材"] = "未分类"
    result["发布日期"] = day(data["发布日期"])
    result["观察小时"] = integer(data["观察小时"], "观察小时")
    if not result["观察小时"]:
        raise ValueError("观察小时必须为正整数")
    for key in COUNTS:
        result[key] = integer(data.get(key), key)
    if all(result[k] is None for k in COUNTS):
        raise ValueError("没有任何可用计数")
    return result


def load(paths: list[Path], columns, defaults, sheet=None, encoding="utf-8-sig"):
    rows, warnings, seen = [], [], {}
    for number, path in enumerate(paths, 1):
        label = f"{number}. {path.name}"
        lines = records(path, sheet, encoding)
        try:
            header = next(lines, [])
            index, ignored = resolve(header, columns, defaults)
            if ignored:
                warnings.append(f"{label} 未使用列：{'、'.join(ignored)}")
            start = len(rows)
            for n, cells in enumerate(lines, 2):
                if all(not text(value) for value, _ in cells):
                    continue
                if any(text(v) for v, _ in cells[len(header):]):
                    raise ValueError(f"第 {n} 行有多余列，请检查分隔符")
                try:
                    row = parse(cells, index, defaults)
                except ValueError as exc:
                    raise ValueError(f"第 {n} 行：{exc}") from exc
                row["来源"] = f"{label} 第 {n} 行"
                key = tuple(row[k] for k in ("平台", "账号", "作品ID", "观察小时"))
                if key in seen:
                    raise ValueError(f"第 {n} 行与 {seen[key]} 重复，请先确定同窗口唯一记录")
                seen[key] = row["来源"]
                rows.append(row)
            if len(rows) == start:
                raise ValueError("没有作品记录")
        except (ValueError, csv.Error) as exc:
            raise ValueError(f"{label}：{exc}") from exc
        finally:
            lines.close()
    return rows, warnings
