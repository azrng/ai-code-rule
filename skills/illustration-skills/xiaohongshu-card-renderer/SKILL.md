---
name: xiaohongshu-card-renderer
description: "把确定的 Markdown 文案本地排版为可滑动的 PNG 图文卡片，支持自动分页、手动分隔、主题、账号标识、溢出检查和单页重导。适合小红书文字卡、读书笔记、中文教程和代码卡。仅写笔记、画系列插画、制作漫画或公众号 HTML 时不触发。"
---

# 文字卡片渲染

使用本地浏览器将定稿排成 1080×1440 的 PNG。标题、正文和数字取自原稿。仅要求排版时不要改写内容。画面叙事和系列插画可另用 baoyu-xhs-images。单独的公众号 HTML 排版用 baoyu-markdown-to-html。本技能不调用绘图服务，不访问平台。

## 准备稿件

- 参考[可运行样例](assets/example.md)。直接读取 UTF-8 Markdown。开头一级标题单独做封面，用 `--no-cover` 保留在正文。已有封面时不要重复造封面。栏目或账号由 `--brand` 指定，未提供时留空。
- 正文支持标题、段落、强调、引用、列表、表格、围栏代码和经允许的本地插图。链接显示可见文字，需要保留出处时将可读来源写入稿件。清除编辑备注、YAML 元数据及私密路径。HTML 按普通文字呈现。
- 按语义分段，标题与段落间保留空行。独占一行的 `---` 可强制换页，前后留空行以免被解释成标题下划线。脚本按字体和实际高度自动换页，标题尽量跟随下一块，超长段落和代码可跨页。过高的图片组合、单个列表项或表格会报错，拆分后重试。复杂表格或代码分段时复核表头、缩进和换行。
- `--images` 只在确认要嵌入原稿所列图片后启用。使用稿件目录内的相对 PNG、JPEG 或 WebP 路径。远程图片、越界路径和缺失文件应先处理。渲染时浏览器离线。

## 运行与交付

[render.py](scripts/render.py) 需要 Python 3.10+、Playwright、Chromium 和能覆盖稿件文字的字体。首次准备环境需要包源，缺少浏览器时下载 Chromium 或用 `--browser` 指定已有 Chromium 可执行文件。优先复用已有环境，使用 uv 时可按下面执行。未使用 uv 时在独立虚拟环境安装脚本头部锁定的两个依赖，运行 `python -m playwright install chromium`，然后用 `python` 代替 `uv run --script`。

```powershell
$tool = "技能目录/scripts/render.py"
uv run --with playwright==1.66.1 python -m playwright install chromium
uv run --script $tool 稿件.md --brand "生活整理手记" --theme jade --out 初版
uv run --script $tool 修订稿.md --brand "生活整理手记" --theme jade --pages 2 --out 二页修订
```

- `--theme` 可用 paper、jade 或 ink。`--accent "#AD452A"` 可改强调色，`--font "Microsoft YaHei"` 可指定已安装的字体族。系统缺字或字体替换会影响分页，跨机导出前先看实图。
- 输出必须是新目录。先全量分页和检查，成功后导出 `01.png` 等图片和 `pages.json`。`--pages 2,4` 按最终页码仅导出指定页，清单仍包含所有页面，未导出项的 file 为空。比对同环境、同版本的清单，页数或其他页的 fingerprint 改变时一并重导受影响的页。指纹用于比较页面内容与样式，不能代替像素检查。
- 先看组图顺序，再看原图中的错字、缺字、文字对比度、行尾、代码与分页。内容过长优先拆分，不悄悄删除或缩小文字。给出实际页数、目录、抽检范围与未核验项。
