"""每组单独计算。逐篇的典型表现与汇总后的比率分别呈现。"""
from collections import defaultdict
from statistics import median

from sources import COUNTS, GROUP

RATIOS = {
    "点击率（%）": ("点击", "曝光"),
    **{f"每百阅读{key}": (key, "阅读") for key in ("点赞", "收藏", "评论", "分享", "作品新增关注")},
}


def review_pair(rows, key, mid):
    # 只给出回看线索。并列最高时保留按发布日期排在前面的样本。
    valid = [row for row in rows if row[key] is not None]
    if len(valid) < 3:
        return None
    high = max(valid, key=lambda row: row[key])
    if high[key] <= mid:
        return None
    lower = (row for row in valid if row[key] < high[key])
    near = min(lower, key=lambda row: (abs(row[key] - mid), row[key]))
    return [high["作品ID"], near["作品ID"]]


def summarize(rows, metrics, *, review=False):
    result = {}
    for key in metrics:
        values = [row[key] for row in rows if row[key] is not None]
        summary = {"有效篇数": len(values), "中位数": median(values) if values else None}
        if review:
            summary["回看作品"] = review_pair(rows, key, summary["中位数"])
        if key in RATIOS:
            a, b = RATIOS[key]
            pairs = [row for row in rows if row[key] is not None]
            num, den = sum(row[a] for row in pairs), sum(row[b] for row in pairs)
            summary.update(分子合计=num, 分母合计=den, 汇总值=100 * num / den if den else None)
        else:
            summary["汇总值"] = sum(values) if values else None
        result[key] = summary
    return result


def group_report(keys, rows):
    rows.sort(key=lambda row: (row["发布日期"], row["作品ID"]))
    topics = defaultdict(list)
    metrics = [key for key in COUNTS if any(row[key] is not None for row in rows)]
    formulas = {}
    for key, (a, b) in RATIOS.items():
        if a not in metrics or b not in metrics:
            continue
        metrics.append(key)
        formulas[key] = [a, b]
        for row in rows:
            valid = row[a] is not None and row[b] and (a != "点击" or row[a] <= row[b])
            row[key] = 100 * row[a] / row[b] if valid else None
    for row in rows:
        topics[row["题材"]].append(row)
    return {
        **dict(zip(GROUP, keys)),
        "作品": rows,
        "公式": formulas,
        "统计": summarize(rows, metrics, review=True),
        "题材对照": [
            {"题材": title, "篇数": len(items), "统计": summarize(items, metrics)}
            for title, items in topics.items()
        ],
    }


def analyze(rows, warnings):
    groups = defaultdict(list)
    for row in rows:
        if row["点击"] is not None and row["曝光"] is not None and row["点击"] > row["曝光"]:
            warnings.append(f'{row["来源"]} 点击超过曝光，保留原数，暂不计算该篇点击率，请核实单位和来源范围')
        groups[tuple(row[k] for k in GROUP)].append(row)
    return {"提醒": warnings, "分组": [group_report(keys, group) for keys, group in groups.items()]}
