# 坑清单（交付前自查）

> 何时读：改完代码自查、或「编译过了但界面对不上」时逐条过。

## 渲染 / 布局

1. **大列表撑爆 flex → 整页空白**（连累同页 TextArea 内容消失）：`ItemsRepeater` + 内联 `Style` 覆盖主题 max-height（配方见 layout-and-virtualization）。加了 Repeater 仍空白 = 高度约束链断了，逐层补 `min-height:0`。
2. **重建把输入框打回默认值**：`Build()` 重建时 `TextBox` 按 `DefaultText` 重置。高频输入字段不触发重建（TextChanged 只写普通字段）；要刷初值就换 key / 换组件实例。
3. **条件子节点**：集合里放 `null` 会被跳过，`cond ? node : null` 可直接用于条件渲染；整段区域用 `BuildXxx()` 返回 `Node?` 再塞 Children。
4. **样式表冲突**：`GlobalStyleSheet` 是全局的，类名必须带前缀；两个页面同名类会互相污染。
5. **画布/自绘颜色不随主题切**：DrawingCanvas 用不了 CSS 变量，绘制色维护成 C# 常量表，主题 State 变化时同步切换（画布组件在 Build 里读主题信号即可自动重建）。

## C# 语言层

6. **CS0029（Task→PointerEvent）**：`OnClick = _ => _ = DoAsync()`——lambda 参数 `_` 遮蔽弃元。拆命名方法（nodes-and-state）。
7. **事件全是 `Action<T>`**：回调返回 Task 就是上面的错；异步一律 `_ =` 弃元或 `.Coroutine` 模式（以宿主样例为准）。
8. **`e` 参数别省**：`OnPointerDown = e => e.StopPropagation()` 需要参数时显式命名，别用 `_` 占位。

## 交互 / 可访问性（UI 评审会打的点）

9. **弹框没有 Esc**：订阅 `PreviewKeyDown` 补上（keyboard-and-modals）；进行中守卫与遮罩点击同口径。
10. **勾选态只靠颜色**：`chip.on` 要同时换描边+字重+前缀字形；`--aw-text-faint` 别写正文（≈2.8:1）。
11. **自绘 chip 高度 ~24px 踩线**：桌面端可接受，触控场景加 `padding` 撑到 32px+；点击回调判 `Running` 守卫禁用态。
12. **焦点环**：`aw-button` 等原生类自带 `:focus-visible`；自绘 Div 按钮没有——键盘可达的补 `outline` 样式（styling-and-tokens）。
13. **文件对话框当主路径**：`IsSupported=false` 时静默失败（platform-services 的退化配方）。

## 验证 / 发布

14. **只验证「没崩」**：冒烟断言外部可观测结果（回读值、文件字节数、锚点文本），别只 catch 异常。
15. **用截屏桌面/真实点击验证**：污染用户环境且 CI 不可复现——PrintWindow + PostMessage（testing-smoke-and-screenshots）。
16. **裁剪产物没冒烟**：JSON 序列化器与原生依赖（Npgsql 类驱动）在 trimming 下最易炸，发布配置变更后对 `dotnet publish` 产物重跑 `--smoke`。
17. **演示实例残留**：多实例互抢，先 `Stop-Process` 清场；`dotnet run` 宿主与 App 双进程，窗口在后者的 PID 上。

## 事实核对

18. **拿本 skill 行号当法规**：行号按 0.3.9 核实，升级后回源码重核（SKILL「上游源码按需查证」）。
19. **把 Avalonia/WPF 习惯带进来**：没有 Binding/XAML/StyledProperty；`Watermark` 在 AwAUI 是活的（Avalonia 12 已改名 PlaceholderText，别套）。
