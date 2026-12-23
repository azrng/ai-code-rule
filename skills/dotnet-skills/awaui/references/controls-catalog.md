# 控件速查

> 何时读：选控件、查属性名与易错默认值。类都在 `src/AwAUI.Controls/Controls/`（行号按 0.3.9 核实）。

## 高频控件

| 控件 | 关键成员（源码核实） | 备注 |
|---|---|---|
| `Button` | `Children`、`OnClick`（`Action<PointerEvent>`）、`IsEnabled`、`IsAccent` | 构建时套 `aw-button` 类（`Buttons.cs:36`），自定义 `Class` 样式叠加；异步点击写法见 nodes-and-state 的 CS0029 坑 |
| `ToggleButton` | `IsChecked`/`DefaultIsChecked`/`IsCheckedChanged` | 按住态开关 |
| `TextBox` | `DefaultText`/`Text`、`TextChanged`、`Watermark`、`IsPassword`、`AcceptsReturn`（多行走 TextArea） | `TextBox.cs:43-49`；重建重置语义见 nodes-and-state |
| `ComboBox` | `Items`（继承 ItemsControl）、`SelectedIndex`/`DefaultSelectedIndex`、`SelectedIndexChanged`、`Placeholder` | `ComboBox.cs:40-86`；`SelectedItem` 只读派生 |
| `TabControl` | `Items`（`IReadOnlyList<TabItem>`）、`SelectedIndex`/`DefaultSelectedIndex`/`SelectedIndexChanged` | `TabControl.cs:20-23` |
| `DropDownButton` | `Content` + `Items = new NodeList([ MenuFlyoutItem… ])` | 顶栏下拉菜单的标准做法；菜单项见下行 |
| `MenuFlyoutItem` | `TextValue`、`OnClick`、`IsEnabled` | `MenuFlyout.cs:347,349,354-356`；分隔行惯例 = `TextValue="──────────", IsEnabled=false`；页签图标/前缀用 `●/○` 文本表意 |
| `ItemsRepeater` | `ItemsSource`(IList)/`ItemTemplate`(Func<object?,Node>)/`ItemHeight`/`EstimatedItemHeight` | 见 layout-and-virtualization 的必读配方 |
| `Menu` | `Menu.cs:23` | 菜单栏形态 |
| `TreeView` / `ListBox` / `SplitView` / `Slider` / `ProgressBar` / `ProgressRing` / `NumericUpDown` / `InfoBar` / `DatePicker` / `ColorPicker` / `Calendar` | 各文件 `:20-70` 一带 | 全量属性读源码；DataGrid 在独立包 `AwAUI.Controls.DataGrid` |
| `Popup` | `Popup.cs:14`（ContentControl） | 框架弹层；焦点域行为读实现核实 |
| `DialogHost` | `Disclosures.cs:190`（ContentControl） | 弹框宿主原语 |
| `ToolTip` / `ContextMenu` / `Separator` / `GridSplitter` / `Viewbox` / `ScrollViewer(Decorator)` | 同名文件 | — |

## 没有的东西（找替代）

- **无 `CheckBox` 控件类**（目录核实）：勾选态用 `Button`/chip 自绘前缀字形（`☑/☐`）+ `on` 类；二态开关可用 `ToggleButton`。
- **无 `RadioButton` 组语义控件？**有 `RadioButton.cs`，但选中互斥用 store 状态 + 条件类更常见，用前读实现核实行为。
- **无绑定 / 无模板系统**：`Content`/`Children` 收 Node 或字符串，动态内容 = 重建时重算。
- **无 `ItemsControl` 全家族等价物**：`ItemsControl.cs` 是基类；数据驱动列表统一 `ItemsRepeater`。

## 易错默认值

- `TextBox.DefaultText` 只是初值；`DefaultSelectedIndex = -1`（ComboBox）；`ItemHeight = 32`（ItemsRepeater）。
- `NodeList` 集合初始化器写子节点：`Children = new NodeList([ a, b, c ])`；`null` 子节点会被跳过——条件渲染直接放三元 `? : null`。
- 顶栏图标：emoji 字符（⚡🗀）在实测工程里用作按钮前缀可显示，但正式产品建议换 `AwAUI.Icons.Lucide`。
