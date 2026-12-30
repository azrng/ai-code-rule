---
name: awaui
description: "AwAUI 纯 C# 自绘桌面 UI 开发与验证指南（.NET 10/11 + AwAUI 0.3.9 + Fluent 主题，无 XAML：UI = C# 节点树 + CSS）。在编写或修改 Component/Build 节点树、State 信号驱动重建、GlobalStyleSheet 样式 token、亮/暗双主题、ItemsRepeater 虚拟化、弹框体系、Platform.Files 文件对话框、PreviewKeyDown 键盘处理或无边框窗口（ExtendClientArea）时使用，也用于排查大列表撑爆 flex 布局致整页空白、TextBox.DefaultText 重建重置、lambda 弃元遮蔽编译错 CS0029，以及无窗口冒烟（--smoke 直连真服务）、无鼠标 PrintWindow 截图、PostMessage 键盘注入等桌面自动化验证。Keywords: AwAUI, 纯 C# UI, 自绘 UI, .NET 桌面, Component, Build, Node, Div, Text, ItemsRepeater, GlobalStyleSheet, CSS token, 亮暗主题, 虚拟化, 弹框, StorageProvider, PreviewKeyDown, PrintWindow, 冒烟, 截图, Fluent。"
---

# AwAUI 纯 C# 桌面 UI 开发指南

指导在 .NET 桌面项目中正确使用 AwAUI（锁定 0.3.9，TFM net10.0/net11.0，AOT/裁剪兼容）：组件与节点树、State 信号驱动、CSS 样式管线与主题 token、布局虚拟化、弹框与键盘、平台服务，以及「无窗口冒烟 + 无鼠标截图」这套桌面验证方法论。

**适用场景**：
- 新建 / 修改 AwAUI 组件（`Component.Build()` 返回节点树）、样式表（`GlobalStyleSheet`）、亮/暗主题
- 界面整页空白、大列表把布局撑爆、TextArea / 输入框内容不渲染、重建把输入框打回默认值
- 写弹框（遮罩 + 中心卡）、Esc 关闭、文件/目录选择、全局快捷键
- 列表性能（`ItemsRepeater` 虚拟化）、无边框自绘标题栏（`WindowDecorations.ExtendClientArea`）
- 桌面自动化验证：CI / 无人值守下跑真服务冒烟、截 UI 图、注入按键，全程不劫持用户鼠标键盘
- 排查 `CS0029`（lambda 参数 `_` 遮蔽弃元）、`IsSupported=false` 平台能力缺失

**范围外**：业务分层（ViewModel/Service/Repository 怎么摆）归 onion-architecture skill；Avalonia（XAML 系 .NET 桌面）归 avalonia skill——两者同为 .NET 自绘桌面但形态完全不同（XAML + 绑定 vs 纯 C# + CSS），API 严禁互套；Web 前端归 frontend-design / ui-design-review。

## 工作原则

1. **版本纪律**：AwAUI 处于 0.x 快速演进期，包版本与源码可能漂移。写不确定的 API 前**回源码核实**（查证方式见下节），不凭 WPF / Avalonia / WinForms 经验书写。
2. **一切皆 C# + CSS**：没有 XAML、没有数据绑定引擎。视图 = `Component.Build()` 里的 C# 表达式树；样式 = 字符串 CSS（组件 `GlobalStyleSheet` 或宿主样式表）挂 `Class`；状态 = `State<T>` / 信号自增触发重建。不要用「绑定」「模板」「Trigger」的思路找 API。
3. **样式走 token**：颜色 / 边框 / 圆角一律 `var(--aw-*)`（Fluent 主题定义在 `fluent.css`，应用可整块覆盖）；正文文本用 `--aw-text-muted` 及以上对比度的 token，`--aw-text-faint` 只做装饰。禁止在样式串里散落十六进制字面量（确需兜底用 `var(--aw-x, #hex)` 形式）。
4. **重建是渲染模型**：信号 `Bump()` 后组件整体重建，`TextBox.DefaultText` 会重置为初值。高频输入字段（编辑器类）在 `TextChanged` 回调里只写 store 字段、**不回写触发重建的信号**，否则每击键整树重建。
5. **大列表必须虚拟化**：几百行以上网格用 `ItemsRepeater`（见 references/layout-and-virtualization.md），普通 Div 逐行渲染会把 flex 布局撑爆、整页空白。

## 上游源码按需查证（不确定就查，禁止凭经验写）

本 skill 的事实来源是上游官方仓库 `github.com/AwAUI/AwAUI`。本机有源码克隆（示例路径 `D:\SourceCode\dotnetui\AwAUI`）时直接读；没有就先浅克隆对应 tag（`git clone --depth 1 --branch <tag> git@github.com:AwAUI/AwAUI.git`，版本锚定 tag，main 可能超前；PowerShell 禁止 `&&`，用 `git -C <目录> ...`）：

| 查什么 | 在哪查（仓库内路径） | 怎么查 |
|---|---|---|
| 版本号 / TFM / AOT 支持 | 根 `Directory.Build.props`（`<Version>`）、`build/TargetFrameworks.props` | 直接读 |
| 内置 HTML 式节点（Div/Span/Text/Image/Input/TextArea/Button 节点版） | `src/AwAUI.UI/Nodes/BuiltIns.cs` | 列类名与属性 |
| 控件库（Button/TextBox/ItemsRepeater/Popup/Menu/TabControl…） | `src/AwAUI.Controls/Controls/*.cs` | grep 类名与公共属性 |
| Component 生命周期（Build/Root/Platform/GlobalStyleSheet/OnMount） | `src/AwAUI.UI/Components/Component.cs` | 直接读 |
| 状态原语（State / ReactiveCell） | `src/AwAUI.UI/Reactive/State.cs` | 直接读 |
| 事件与键盘（KeyEvent/PreviewKeyDown/PreventDefault） | `src/AwAUI.UI/Events/Events.cs`、`Events/InputManager.cs` | grep `PreviewKeyDown` |
| Fluent 主题 token / 焦点环 / 控件 CSS 类 | `src/AwAUI.Themes.Fluent/Styles/fluent.css` | grep `--aw-`、`focus-visible` |
| 平台服务（StorageProvider/PickerResult） | `src/AwAUI.Platform/PlatformServices.cs`、`StorageProvider.cs`；Windows 后端 `src/Windows/AwAUI.Win32/Win32StorageProvider.cs` | 直接读 |
| 装配与宿主（AwAppBuilder/Window/WindowOptions/Decorations） | `src/AwAUI.Desktop/AwAppBuilder.cs`、`src/AwAUI.UI/Hosting/{Window,Application,UIHost}.cs` | 直接读 |
| 官方可运行示例（纯 C# 最小应用 / 控件全家桶 / 弹层焦点环 / 无边框标题栏 / 画布） | `samples/{PureCSharpTodo,ControlCatalog,ShadcnGallery,TitleBarDemo,DrawingCanvas,WorkspaceApp}` | 写弹框 / 全局按键 / 虚拟化前先找对应样例 |

查不到、核实不了的一律不写，向用户说明。

## 高频坑速查（源码+实测核实，详见 references/pitfalls-checklist.md）

| 症状 | 根因 | 正确写法 |
|---|---|---|
| 大结果集 / 长列表渲染后整页空白，同页 TextArea 内容也消失 | 非虚拟化逐行 Div 撑爆 flex 布局 | `ItemsRepeater` 虚拟化 + 内联 `Style` 覆盖主题默认 max-height（`flex:1 1 0;min-height:0;height:auto;max-height:100%`）才能真正被父 flex 约束 |
| `CS0029: 无法将 Task 隐式转换为 PointerEvent` | `OnClick = _ => _ = Async()`：lambda 参数 `_` 遮蔽弃元，`_ =` 被解析为给参数赋值 | 拆命名方法：`OnClick = _ => RunVoid(d)`，方法体 `=> _ = RunAsync(d)` |
| 输入框打字时整树重建、内容被打回默认值 | `TextChanged` 里回写了触发重建的信号；重建重置 `DefaultText` | 高频输入只写普通字段不 Bump；需要初值随状态刷新时再引入重建 |
| 弹框里按 Esc 没反应 / Tab 跳出弹框 | 没订阅全局按键 / 未用框架弹层原语 | `OnMount` 订阅 `Root.Input.PreviewKeyDown`，`OnUnmount` 退订（references/keyboard-and-modals.md） |
| 文件对话框按钮点了没反应（Windows 旧版后端） | 平台能力缺失：`Platform.Files.IsSupported == false` | 启动时判 `IsSupported`，false 时 UI 退化为手输路径输入框，而不是隐藏功能或吞点击 |

## 决策入口

- **选形态**：单页面小工具 → 一个 `Component` + `AwAppBuilder.Create().Run<页面>(args)`；多页签工作台 → 外壳组件持有页签枚举信号，页签内容子组件（实战范例见 references/nodes-and-state.md）。
- **选状态写法**：局部 UI 态 → 闭包捕获字段；跨组件共享态 → store 类 + `State<T>`/Rev 信号，UI 读信号值、动作方法 `Bump()`。
- **选弹框实现**：按钮附带菜单 → `Button.Flyout`/`MenuFlyout`；框架弹层（含焦点域）→ `Popup`/`DialogHost`（`src/AwAUI.Controls/Controls/{Popup,Disclosures}.cs`）；需要完全掌控视觉 → 绝对定位遮罩层 + 中心卡片 + `OnPointerDown` 冒泡控制（`StopPropagation`）自绘弹框（实战范例同下）。
- **选列表控件**：≤50 行静态展示 → Div 逐行可接受；大列表 / 表格 → `ItemsRepeater`（references/layout-and-virtualization.md）。
- **写样式**：页面级样式集中到一个常量 CSS 串走 `GlobalStyleSheet`（全局生效、组件销毁不残留）；类名走 `前缀-语义` 约定（references/styling-and-tokens.md）。
- **要验证 UI / 行为**：先做无窗口冒烟参数，再做无鼠标 PrintWindow 截图，按键行为用 PostMessage 注入——见 references/testing-smoke-and-screenshots.md，桌面项目开工前先读。

## references 导航

下表是提炼后的速查；**超出覆盖范围或与源码疑有不符的细节，一律按「上游源码按需查证」回源码核实，不猜**。

| 文件 | 何时读 |
|---|---|
| `references/version-and-setup.md` | 建项目、加包（AwAUI.Desktop.App）、AwAppBuilder 装配、Fluent 主题与窗口创建 |
| `references/nodes-and-state.md` | 写组件 / 节点树 / store 信号重建 / 事件回调 |
| `references/styling-and-tokens.md` | 写 CSS、主题 token、亮/暗切换、焦点环 |
| `references/layout-and-virtualization.md` | flex 布局约束、整页空白排查、ItemsRepeater 虚拟化 |
| `references/controls-catalog.md` | 选控件、查属性与易错默认值（无 CheckBox、DefaultText 语义等） |
| `references/platform-services.md` | 文件 / 目录对话框、PickerResult、能力缺失退化 |
| `references/keyboard-and-modals.md` | 全局按键、弹框体系与 Esc、无边框标题栏 |
| `references/testing-smoke-and-screenshots.md` | 无窗口冒烟、PrintWindow 截图、PostMessage 按键注入（桌面项目必读） |
| `references/pitfalls-checklist.md` | 编译过但行为不对 / 渲染异常 / 交付前自查 |

## 代码生成优先级

```text
项目既有样式 token / 既有组件与弹框结构（复用优先）
        ↓
AwAUI 内建节点 + Controls 控件库（Button/TextBox/ItemsRepeater/Popup…）
        ↓
Fluent 主题能力（--aw-* token、fluent.css 类）
        ↓
自绘组件（确有一致视觉需求的复合结构才抽象；弹框/画布类允许自绘）
        ↓
DrawingCanvas 自绘（拖拽画布、图状物）
```

## 禁止事项

- 禁止把 Avalonia / WPF / MAUI 概念往 AwAUI 套：XAML、`{Binding}`、`StyledProperty`、`Trigger`、`ControlTheme`、`axaml` 都不存在；AwAUI 的对应物是 C# 表达式、信号重建、CSS 类
- 禁止用 Avalonia skill 里的 API 名（如 `PlaceholderText`）：AwAUI 的 `TextBox` 用 `Watermark`（源码 `src/AwAUI.Controls/Controls/TextBox.cs`，以源码为准）
- 禁止在样式串硬编码颜色而无 token 兜底；禁止用 `--aw-text-faint` 写正文（对比度不足）
- 禁止在大列表上用逐行 Div；禁止在 `TextChanged` 高频路径触发整树重建
- 禁止用「截屏当前桌面」或劫持真实鼠标键盘的方式验证 UI（会干扰用户）：用 PrintWindow + PostMessage（references/testing-smoke-and-screenshots.md）
- 禁止 `OnClick`/`TextChanged` 回调里返回 Task（事件是 `Action<T>`）；禁止 lambda 参数命名 `_` 后又想用弃元

## 版本与事实来源

- 版本锚点：AwAUI `0.3.9`（`Directory.Build.props`，2026-12 源码），TFM net10.0/net11.0，全库 `IsAotCompatible`/`IsTrimmable`。上游 `github.com/AwAUI/AwAUI`。
- 实战来源：一个真实 AwAUI 桌面工作台（数据库工作台：对象树 / SQL 编辑器 / 拖拽生成器 / 弹框 / 双主题 / 冒烟与截图链路）的完整工程实践，其范式已提炼进各 references。
