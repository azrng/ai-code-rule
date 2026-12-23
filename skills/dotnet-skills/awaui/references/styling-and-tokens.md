# 样式、token 与亮/暗主题

> 何时读：写 CSS、定义设计 token、做亮/暗切换、查焦点环为何不显示时。

## 样式管线

- 组件重写 `protected internal virtual string? GlobalStyleSheet`（`src/AwAUI.UI/Components/Component.cs:200`），返回一整段 CSS 字符串；首次挂载登记到当前 `UIRoot`，**全局生效**（类名必须带页面/组件前缀防碰撞，如 `wb-`、`exp-`）。
- 节点挂类：`Class = "wb-card"`，多类空格分隔；条件类用三元：`Class = on ? "chip on" : "chip"`。
- 单节点临时样式：`Style = "..."`（内联），虚拟化网格覆盖主题默认值时用（见 layout-and-virtualization）。
- CSS 是现代子集：flex 布局、`color-mix(in srgb, var(--aw-accent) 8%, transparent)`、`position:absolute` + `inset` 语义、圆角/阴影/transition 均可用。`:pointerover` 等伪类以实际引擎支持为准，写前在样例或实测确认（fluent.css 里用的就是它）。

## token 体系

Fluent 主题在 `src/AwAUI.Themes.Fluent/Styles/fluent.css` 定义根 token：`--aw-bg / --aw-surface / --aw-text / --aw-text-muted / --aw-border / --aw-accent / --aw-accent-text / --aw-focus / --aw-success…`（Light 段约 8-15 行，Dark 段约 55-61 行，以文件为准）。

页面自定义 token 块写在全局样式表根选择器上，可整组覆盖 Fluent 值——实测工程口径：

```css
.wb-page {
  --aw-bg:#f6f7f9; --aw-surface:#ffffff; --aw-text:#1f2329; --aw-text-muted:#6b7280;
  --aw-border:#dde1e6; --aw-accent:#2563eb; --aw-focus:#2563eb; --aw-radius:6px; /* …控件/输入边缘 token */
}
.wb-page.dark {
  --aw-bg:#14161a; --aw-surface:#191c21; --aw-text:#d6d9de; --aw-text-muted:#8a919c;
  --aw-border:#2a2e35; --aw-accent:#7aa2f7; --aw-focus:#7aa2f7; /* … */
}
```

亮/暗切换 = 根节点 `Class` 在 `"wb-page"` / `"wb-page dark"` 间切换 + Fluent 变体同步：`FluentTheme.SetVariant(host.Root, FluentThemeVariant.Dark/Light)`（version-and-setup）。全局开关用静态 `State<bool>`，多个组件（顶栏按钮、画布绘制色）共读。

## 对比度纪律（UI 审查口径）

- 正文 / 提示文字：`--aw-text`（亮 #1f2329）或 `--aw-text-muted`（亮 #6b7280，≈4.8:1）；11px 提示建议 12px + muted。
- `--aw-text-faint`（示例 #9aa1ab，≈2.8:1）**只做装饰**（占位图标、水印），禁止写正文——评审会按 WCAG 4.5:1 打回。
- 选中/勾选态不能只靠颜色：`chip.on` 同时变描边色 + 字重 + 前缀字形（☑/☐），双通道表达。
- 组件里引用一律 `var(--aw-x, #兜底)` 形式，token 缺失时有兜底不白屏。

## 焦点环

Fluent 焦点环是类选择器：`fluent.css:215` `:where(:root[data-aw-fluent])` 段只给 `.aw-button, .aw-checkbox, .aw-toggle-switch, .aw-radio-button, .aw-hyperlink-button` 配 `:focus-visible { outline:2px solid var(--aw-focus); outline-offset:2px }`。

含义：AwAUI.Controls 的 `Button` 自带 `aw-button` 类（`src/AwAUI.Controls/Controls/Buttons.cs:36` `Apply(button, "aw-button …")`），自定义 `Class` 样式叠加不丢焦点环；但**纯 `Button` 节点（BuiltIns 版）或自绘 Div 按钮不在名单里**，键盘可达的自绘控件需自己补 `:focus-visible` 样式。

## 状态类命名约定

`.x` / `.x.on`（选中）/ `.x.err` / `.x.on`+`.x.disabled`…与 `IsEnabled=false` 组件态区分：自绘 chip 的禁用要用独立类 + 点击回调里判守卫，`Button.IsEnabled` 只覆盖控件版按钮。
