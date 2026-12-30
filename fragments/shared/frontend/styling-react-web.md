### 样式规则
- 只用 Tailwind CSS 4。颜色、间距、圆角、阴影用工具类或 shadcn CSS 变量，禁止硬编码和 inline style。变体统一用 `class-variance-authority`，合并类名用上游 `cn` 包的 `cn()`。
- 主题用 `globals.css` 的 `@theme` token 与 shadcn CSS 变量。全局或复杂样式写入该文件，变量来自 `design-system.yaml`。 <!-- if-feature: design-system -->
- 主题用 `globals.css` 的 `@theme` token 与 shadcn CSS 变量。全局或复杂样式写入该文件，变量来自项目现有主题与样式资源。 <!-- unless-feature: design-system -->
- 用 Tailwind 断点（`sm:` / `md:` / `lg:` 等）。
<!-- include: shared/frontend/mobile-first.md -->
