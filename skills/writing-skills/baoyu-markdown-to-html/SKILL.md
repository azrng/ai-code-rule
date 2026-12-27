---
name: baoyu-markdown-to-html
description: "把确认的 Markdown 稿件转成本地 HTML，支持公众号主题、外链尾注、代码、公式和可选 Mermaid 渲染。只写稿、制作网站或发布文章不触发。"
license: MIT
---

# Markdown 转 HTML

使用本技能 scripts/ 下的转换器。只做排版，不改稿、不登录、不上传。先确认素材可信，检查原始 HTML、外链图片与图表。远程图片可能触发下载，Mermaid 需要浏览器，含私密素材或来源不明时先在副本中移除外部请求或改用本地素材。不要直接打开不可信 HTML。

1. 使用现有 Bun。依赖为 baoyu-md 和 baoyu-chrome-cdp，首次安装需要包源。把 scripts/ 复制到临时工作目录，在副本中运行以下命令，避免 node_modules 写入受管理的技能目录。原稿使用绝对路径，资源相对原稿解析。
2. 根据需要选择参数，默认移除正文首标题，公众号标题单独填写时保留该默认值。需要完整页面用 --keep-title，外部链接转底部引用用 --cite，覆盖元数据标题用 --title。用 --help 核实主题与字体。普通文章可关闭 Mermaid，确需转 PNG 时移除 --no-mermaid 并检查浏览器环境。

```powershell
bun install --frozen-lockfile --ignore-scripts
bun main.ts --help
bun main.ts "D:\文章\示例.md" --theme grace --cite --no-mermaid
```

3. 转换器在原稿旁输出同名 .html，已有 HTML 会先改名备份。要保留原位置文件时请在带相对素材的稿件副本上运行。失败时核对备份和日志，不把半成品当结果。
4. 读取标准输出 JSON 的 htmlPath、backupPath、contentImages 与 mermaidImages。检查标题是否重复、图片路径、代码块、中文标点、尾注顺序和窄屏溢出。分享前检查本机路径和私密元数据。报告实际预览范围，浏览器预览不代表已在公众号编辑器验证。
