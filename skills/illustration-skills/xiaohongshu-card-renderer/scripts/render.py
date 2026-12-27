# /// script
# requires-python = ">=3.10"
# dependencies = ["markdown-it-py==4.4.0", "playwright==1.66.1"]
# ///
"""本地 Markdown 排版。浏览器只加载本技能样式和已核准的本地图片。"""
import argparse
import base64
import hashlib
import json
import re
import tempfile
from pathlib import Path
from urllib.parse import unquote, urlsplit

from markdown_it import MarkdownIt
from playwright.sync_api import Error, sync_playwright

ROOT = Path(__file__).resolve().parent
SIZE = {"width": 1080, "height": 1440}
TYPES = {".jpg": "jpeg", ".jpeg": "jpeg", ".png": "png", ".webp": "webp"}


def prepare(path, images):
    text = path.read_text("utf-8-sig")
    if re.match(r"\s*---[ \t]*\r?\n[\s\S]+?\n---[ \t]*(?:\r?\n|$)", text):
        raise ValueError("稿件可能包含 YAML 头部，请移除元数据，从可展示的内容开始")
    md = MarkdownIt("commonmark", {"html": False}).enable("table")
    tokens = md.parse(text)
    for block in tokens:
        for token in block.children or []:
            if token.type == "link_open":
                token.attrSet("href", "#")
            if token.type != "image":
                continue
            url = urlsplit(token.attrGet("src"))
            if not images or url.scheme or url.netloc or url.query or url.fragment:
                raise ValueError("只支持经 --images 启用的稿件目录内相对图片，不能使用外链")
            relative = Path(unquote(url.path))
            if relative.anchor or ".." in relative.parts:
                raise ValueError("图片必须在稿件目录内")
            file = (path.parent / relative).resolve(strict=True)
            mime = TYPES.get(file.suffix.lower())
            if not file.is_relative_to(path.parent) or not file.is_file() or not mime:
                raise ValueError("仅允许稿件目录内的 PNG、JPEG 和 WebP 文件")
            data = base64.b64encode(file.read_bytes()).decode("ascii")
            token.attrSet("src", f"data:image/{mime};base64,{data}")
    return md.renderer.render(tokens, md.options, {})


def selected_pages(value, count):
    if not value:
        return set(range(1, count + 1))
    pages = {int(n) for n in value.split(",")}
    if min(pages) < 1 or max(pages) > count:
        raise ValueError(f"页码超出 1 到 {count} 的范围")
    return pages


def render(args):
    source = args.source.resolve(strict=True)
    if source.suffix.lower() != ".md":
        raise ValueError("请传入 .md 文件")
    out = args.out.absolute()
    if out.exists() or out.is_symlink():
        raise ValueError("输出路径已存在，请指定新目录以保留旧版本")
    content = prepare(source, args.images)
    css = (ROOT / "cards.css").read_text("utf-8")
    with sync_playwright() as api:
        browser = api.chromium.launch(executable_path=args.browser)
        page = browser.new_page(viewport=SIZE, offline=True, device_scale_factor=1)
        page.route("**/*", lambda route: route.abort())
        page.set_content('<!doctype html><html lang="zh-CN"><meta charset="utf-8"><body></body></html>')
        page.add_style_tag(content=css)
        info = page.evaluate((ROOT / "layout.js").read_text("utf-8"), {
            "html": content, "theme": args.theme, "brand": args.brand,
            "accent": args.accent, "font": args.font, "cover": not args.no_cover,
        })
        chosen = selected_pages(args.pages, len(info))
        out.parent.mkdir(parents=True, exist_ok=True)
        with tempfile.TemporaryDirectory(dir=out.parent) as tmp:
            stage = Path(tmp) / "cards"
            stage.mkdir()
            for number, item in enumerate(info, 1):
                # 指纹用来判断改单页后，其他页是否也因分页、页码或样式改变。
                markup = item.pop("markup")
                item["fingerprint"] = hashlib.sha256((css + markup).encode()).hexdigest()
                item["file"] = None
                if number in chosen:
                    item["file"] = f"{number:02d}.png"
                    page.locator("article").nth(number - 1).screenshot(
                        path=stage / item["file"], animations="disabled")
            manifest = {"size": SIZE, "pages": info}
            (stage / "pages.json").write_text(
                json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
            if out.exists() or out.is_symlink():
                raise ValueError("输出位置已被占用")
            stage.rename(out)
        browser.close()
    print(f"共 {len(info)} 页，已导出 {len(chosen)} 页至 {out}")


def main():
    parser = argparse.ArgumentParser(description="将 UTF-8 Markdown 排版为 1080×1440 的 PNG 组图")
    parser.add_argument("source", type=Path)
    parser.add_argument("--out", type=Path, required=True, help="新的输出目录")
    parser.add_argument("--theme", choices=["paper", "jade", "ink"], default="paper")
    parser.add_argument("--brand", default="", help="账号名或栏目名")
    parser.add_argument("--accent", help="强调色，如 #B53F25")
    parser.add_argument("--font", help="本机已安装的字体族名称")
    parser.add_argument("--images", action="store_true", help="允许读取稿件目录中的本地插图")
    parser.add_argument("--no-cover", action="store_true", help="首个一级标题也在正文排版")
    parser.add_argument("--pages", help="仅导出的页码，如 1,3")
    parser.add_argument("--browser", help="已有 Chromium 浏览器的可执行文件路径")
    args = parser.parse_args()
    if args.accent and not re.fullmatch("#[a-fA-F0-9]{6}", args.accent):
        parser.error("强调色需要六位十六进制色值")
    if args.font and not re.fullmatch(r"[\w .-]+", args.font):
        parser.error("字体应为单一字体族名称")
    try:
        render(args)
    except (ValueError, OSError, Error) as exc:
        parser.exit(1, f"未导出：{str(exc).split('Call log:')[0].strip()}\n")


if __name__ == "__main__":
    main()
