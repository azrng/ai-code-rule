"""只读扫描纯文本或 Markdown 中值得复看的中文句子。"""

import argparse
import re
from pathlib import Path


def review(text):
    fence = None
    previous = None
    for number, raw in enumerate(text.splitlines(), 1):
        line = raw.strip()
        if fence:
            if re.fullmatch(re.escape(fence[0]) + "{" + str(len(fence)) + ",}", line):
                fence = None
            continue
        marker = re.match(r"(`{3,}|~{3,})", line)
        if marker:
            fence = marker[1]
            previous = None
            continue
        if not line:
            continue
        if re.match(r"^(?:[>#|]|[-*+]\s|\d+[.)、]|「|“)", line):
            previous = None
            continue
        for sentence in re.split(r"[。！？]+", line):
            sentence = sentence.strip()
            if len(sentence) < 5:
                continue
            start = re.match(r"[一-鿿]{4}", sentence)
            if previous and start and previous[0] == start[0]:
                yield f"第{previous[1]}、{number}行相邻句起句相同，检查是否有意强调"
            previous = (start[0], number) if start else None
            if len(re.findall(r"(?:^|[，；])\s*(?:因此|于是|然而|此外|同时|不过|换句话说|也就是说|更重要的是)", sentence)) >= 2:
                yield f"第{number}行多次衔接，核对逻辑关系"


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("draft", type=Path)
    args = parser.parse_args()
    for finding in review(args.draft.read_text(encoding="utf-8-sig")):
        print(finding)
