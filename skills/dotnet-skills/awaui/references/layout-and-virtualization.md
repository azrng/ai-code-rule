# 布局与虚拟化

> 何时读：界面整页空白 / 某块不渲染 / 大列表性能，或给可滚动区域定高度时。

## 头号坑：非虚拟化大列表撑爆 flex 布局

症状（实测复盘）：执行查询返回几百行后**整页空白**，同页其他区域（含预先有内容的多行 `TextArea`）一并消失。根因不是 TextArea 的 bug：逐行 Div 的网格按内容撑开，flex 容器没有下限约束时被推到视口外。

结论：**≥ 几十行的表格 / 列表一律 `ItemsRepeater`**，且必须显式约束高度。

## ItemsRepeater 虚拟化（实测可用配方）

API（`src/AwAUI.Controls/Controls/ItemsRepeater.cs:72-88`）：

```csharp
new ItemsRepeater
{
    // 内联覆盖主题默认样式：必须约束高度，否则大结果集把整页撑开
    Style = "flex:1 1 0;min-height:0;height:auto;max-height:100%;border:none;border-radius:0;",
    ItemsSource = rows,                       // IList
    ItemHeight = 25,                          // 定高行：double? 默认 32
    ItemTemplate = item => new Div
    {
        Class = "grid-row",
        Children = new NodeList([.. ((IReadOnlyList<string>)item).Select(v => new Text(v) { Class = "cell" })]),
    },
}
```

要点：
- `ItemTemplate` 是 `Func<object?, Node>`——直接返回节点，无绑定、无容器回收 API，重建即重画可见行。
- **内联 `Style` 覆盖主题默认 max-height 是必须的**：主题给交互控件默认 `max-height` 约束，ItemsRepeater 在 flex 列里要 `flex:1 1 0;min-height:0;max-height:100%` 才能真正被父容器限高，否则照样撑爆（这是「加了 ItemsRepeater 仍然整页空白」的下一步排查点）。
- 定高行给 `ItemHeight`（先按 padding+行高+边线手算常量并注释算法），变高内容用 `EstimatedItemHeight` 估算。
- 表头单独一行固定在 Repeater 外；表头与数据行共用同一列宽估算函数保证对齐（等宽字体按「最长内容×字宽+padding，clamp 上下限」）。

## flex 布局心法

AwAUI 的布局是 CSS flex 语义，web 经验直接适用：
- 可滚动的中间区域链路上，每一层都要 `min-height:0`；`flex:1` 的子项默认 `min-height:auto` 会被内容撑破。
- 绝对定位弹层：遮罩 `position:absolute; left/top/right/bottom:0; display:flex; align-items:center; justify-content:center; z-index:50`，挂在页面根 Div 的 Children 末尾（条件为 null 时不占位）。
- 左右分栏：外层 `display:flex`，固定侧 `flex:0 0 320px`，弹性侧加 `min-width:0` 防内容撑破。

## 其他量级口径

- ≤50 行、低频重建：Div 逐行可接受（对象树、chip 行都是这么做的）。
- 树形结构（懒加载展开）：Div 手搭缩进树即可，节点数受展开态天然约束；行数徽标、分组计数在装配时顺带算。
- 画布类（拖拽布点、连线）：用 `Canvas` / DrawingCanvas 自绘（`samples/DrawingCanvas`），绘制色读主题 token 的 C# 镜像（主题切换时画布常量表跟着切，见 pitfalls 清单）。
