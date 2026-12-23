# 组件、节点树与状态

> 何时读：写 `Component` / 节点树 / store / 事件回调，或界面不随状态刷新时。

## 模型一句话

`Component.Build()` 返回一棵**描述树**（不是控件树）；协调器 diff 后只写变化部分（`samples/PureCSharpTodo/App.cs` 头注释）。状态写入 → 读过该状态的组件重建。等价于 React 函数组件 + 信号，没有 Binding。

## 官方范式：State + Provide/Use（首选）

store 是普通 C# 类，不依赖 UI 基类（`samples/PureCSharpTodo/TodoStore.cs` 头注释，官方口径）：

```csharp
public sealed class TodoStore
{
    public State<List<TodoItem>> Items { get; } = new(Seed());   // 写入只让读过它的组件重建
    public State<string> Draft { get; } = new("");
    public Computed<int> ActiveCount { get; }                    // 惰性派生并缓存
    // Computed 在构造里 new Computed<int>(() => …Items.Value…)
}
```

- 根组件注入：`Provide(_store, new Div { … })`（`App.cs`）；子组件 `Use<TodoStore>()` 读取，无需逐层传参。
- 在 `Build()` 里读 `store.Items.Value` 即完成订阅；动作方法里 `store.Items.Value = newList` 即触发最小重建。
- 原语出处：`src/AwAUI.UI/Reactive/State.cs`（`State<T> : ReactiveCell`，同文件有 `Computed<T>`）。

## 粗粒度变体：单 Rev 计数器（大页面可用）

实测工程（多工作区工作台）用一个 `State<int> Rev` 当全局脏信号，所有动作收尾 `Bump()`：

```csharp
public readonly State<int> Rev = new(0);
public void Bump() => Rev.Value++;
public void Say(string msg) { Status = msg; Bump(); }
```

`Build()` 开头读一次 `Rev.Value`，此后整树按最新字段重建。简单可靠，但重建范围大——高频路径（输入框打字）必须避开 Bump（见下节），高频页面优先改细粒度 State。

## TextBox 与高频输入（高频坑）

`src/AwAUI.Controls/Controls/TextBox.cs:43-45`：`DefaultText`（初始值）/ `TextChanged`（回调）/ `Watermark`（占位）/ `IsPassword`。
**重建会按当前 `DefaultText` 重置文本**。编辑器类字段：

```csharp
new TextBox {
    DefaultText = _store.SqlText,
    TextChanged = v => _store.SqlText = v,   // 只写普通字段，不回写 Rev——每击键重建整树是灾难
}
```

需要「外部换内容时刷新输入框」时，把内容包进一个仅在切换上下文时 Bump 的 State，或者靠 key 变化重建该子树。

## 事件回调签名（C# 坑）

- `Button.OnClick` 是 `Action<PointerEvent>`；`OnClick = _ => _ = DoAsync()` 编译失败 **CS0029**（lambda 参数 `_` 遮蔽弃元，返回的 Task 被当成 PointerEvent 赋值目标）。正确写法拆命名方法：

```csharp
void PickVoid(Draft d) => _ = PickAsync(d);              // 方法体里 _ = 是真弃元
new Button { OnClick = _ => PickVoid(d) }
```

- 事件对象支持 `StopPropagation()` / `PreventDefault()`：遮罩层关闭 + 卡片阻止冒泡的标准弹框写法见 references/keyboard-and-modals.md。
- 完整节点与事件清单：`src/AwAUI.UI/Nodes/BuiltIns.cs`（Div/Span/Text/Paragraph/Image/Svg/Button/Input/TextArea…）、`src/AwAUI.UI/Events/Events.cs`。

## 异步动作模式

UI 动作 = `async Task` 后台跑 + 完成后写状态 `Bump()`，失败路径必须把错误写进 store 并回到可交互态（按钮 `IsEnabled` 复位、错误文案上屏）。等待期在状态栏回显进度（`Progress<T>` 回调里更新 store + Bump 是可接受的；AwAUI 的 UI 线程模型允许从同步上下文直接写 State，实测未见线程校验，跨线程刷新异常场景回 `AwAUI.Extensions.Hosting` 的 SynchronizationContext 适配核实）。

## 组件生命周期

`Component`：`Build()`（`src/AwAUI.UI/Components/Component.cs:156`）、`Root`（:208）、`Platform`（:214，见 platform-services）、`GlobalStyleSheet`（:200，virtual，首次挂载登记到当前 UIRoot）、`OnMount`/`OnUnmount`（订阅/退订全局事件的挂点，见 keyboard-and-modals）。
