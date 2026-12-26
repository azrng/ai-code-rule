"""只读核对表情目录。默认数值来自八张套图示例，可按本次委托调整。"""

import argparse
import csv
from pathlib import Path

from PIL import Image


def positive(value):
    number = int(value)
    if number < 1:
        raise argparse.ArgumentTypeError("必须为正整数")
    return number


def inspect_file(path, fmt, size, limit=None):
    errors = []
    try:
        with Image.open(path) as img:
            if img.format != fmt or img.size != size:
                errors.append(f"实际 {img.format} {img.size}，要求 {fmt} {size}")
            if fmt == "GIF":
                if path.stat().st_size > limit:
                    errors.append(f"超过 {limit} 字节")
                if img.info.get("loop") != 0:
                    errors.append("未设置无限循环")
                if img.n_frames < 2:
                    errors.append("仅一帧")
                print(f"{path.name}  {img.size[0]}×{img.size[1]}  {path.stat().st_size} 字节  "
                      f"{img.n_frames} 帧  无限循环{'是' if img.info.get('loop') == 0 else '否'}")
                for index in range(img.n_frames):
                    img.seek(index)
                    img.load()
            else:
                img.load()
                if fmt == "PNG" and path.stem in {"cover", "icon"}:
                    low, high = img.convert("RGBA").getchannel("A").getextrema()
                    if low > 0 or high == 0:
                        errors.append("需要透明区域和可见主体")
    except (OSError, ValueError, EOFError, Image.DecompressionBombError) as exc:
        errors.append(f"无法读取 {exc}")
    return [f"{path.name}：{error}" for error in errors]


def inspect_labels(path, gifs, limit):
    errors = []
    files = {gif.name for gif in gifs}
    seen, labels = set(), set()
    try:
        with path.open(encoding="utf-8-sig", newline="") as stream:
            rows = csv.reader(stream, strict=True)
            if next(rows, None) != ["文件名", "含义词"]:
                return ["含义词表首行应为 文件名,含义词"]
            for row in rows:
                if not row:
                    continue
                where = f"含义词表第 {rows.line_num} 行"
                if len(row) != 2:
                    errors.append(f"{where}：需要两列")
                    continue
                name, label = (item.strip() for item in row)
                if name not in files:
                    errors.append(f"{where}：未找到对应 GIF「{name}」")
                if name in seen:
                    errors.append(f"{where}：文件名重复「{name}」")
                seen.add(name)
                if not label or len(label) > limit or '\n' in label or '\r' in label:
                    errors.append(f"{where}：请填写 1 至 {limit} 字的单行含义词")
                elif label in labels:
                    errors.append(f"{where}：含义词重复「{label}」")
                labels.add(label)
    except (OSError, UnicodeError, csv.Error) as exc:
        return [f"无法读取含义词表：{exc}"]
    errors.extend(f"{name}：缺少含义词记录" for name in sorted(files - seen))
    return errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path, help="成品目录")
    parser.add_argument("--count", type=positive, default=8, help="GIF 数量")
    parser.add_argument("--size", type=positive, default=240, help="GIF 边长，单位为像素")
    parser.add_argument("--max-bytes", type=positive, default=500000, help="单张 GIF 字节上限")
    parser.add_argument("--gif-only", action="store_true", help="跳过封面、图标、横幅")
    parser.add_argument("--labels", type=Path, help="可选的 UTF-8 含义词 CSV 文件")
    parser.add_argument("--label-limit", type=positive, default=4, help="单个含义词字数上限")
    args = parser.parse_args()
    if not args.folder.is_dir():
        parser.error("成品目录不存在")
    gifs = sorted(p for p in args.folder.iterdir() if p.is_file() and p.suffix.lower() == ".gif")
    errors = []
    if len(gifs) != args.count:
        errors.append(f"需要 {args.count} 张 GIF，找到 {len(gifs)} 张")
    for gif in gifs:
        errors.extend(inspect_file(gif, "GIF", (args.size, args.size), args.max_bytes))
    if args.labels:
        errors.extend(inspect_labels(args.labels, gifs, args.label_limit))
    if not args.gif_only:
        for name, side in (("cover.png", 240), ("icon.png", 50)):
            errors.extend(inspect_file(args.folder / name, "PNG", (side, side)))
        banners = [args.folder / name for name in ("banner.png", "banner.jpg", "banner.jpeg")
                   if (args.folder / name).is_file()]
        if len(banners) != 1:
            errors.append("请提供一张 banner.png 或 banner.jpg 横幅")
        else:
            banner = banners[0]
            fmt = "PNG" if banner.suffix == ".png" else "JPEG"
            errors.extend(inspect_file(banner, fmt, (750, 400)))
    if errors:
        print("\n".join(errors))
        return 1
    extra = "和含义词表" if args.labels else ""
    print(f"已核对 {len(gifs)} 张 GIF 的文件规格{extra}，仍需人工检查视觉效果。")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
