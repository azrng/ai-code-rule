# 键盘、弹框与无边框标题栏

> 何时读：做弹框（含 Esc 关闭）、全局快捷键、自绘标题栏时。

## 全局按键

`Component.OnMount`（`Component.cs:159`）订阅、`OnUnmount`（:162）退订 `Root.Input.PreviewKeyDown`（`UIRoot.Input` = `InputManager`，`UIRoot.cs:307`；预览事件在派发元素前触发，`InputManager.cs:99-102` 注释明示 Escape/Tab 类全局处理走这里）。官方范例：`samples/ShadcnGallery/ShadcnGallery/GalleryShell.awaui.cs:98-105`。

```csharp
protected override void OnMount()  { if (Root is { } r) r.Input.PreviewKeyDown += OnKey; }
protected override void OnUnmount() { if (Root is { } r) r.Input.PreviewKeyDown -= OnKey; }

void OnKey(KeyEvent e)
{
    if (e.Key != "Escape") return;             // Key 是 W3C 拼写（"Escape"/"Enter"/"Tab"…，Events.cs:172-176）
    if (store.ExportDialog is { } exp && !exp.Running) store.CloseExportDialog();
    else if (store.CommentDialog is not null) store.CloseCommentEditor();
    else if (store.Dialog is not null) store.CloseConnectionDialog();
    else return;                               // 没有弹框就不消费，别吞全局 Esc
    e.PreventDefault();
    e.StopPropagation();
}
```

口径：
- **多弹框栈按栈序消费**，一次 Esc 只关一层；进行中的写库/导出弹框不可关（与遮罩点击同口径）。
- 无弹框时必须 `return` 不消费，否则抢走输入框/引擎的 Escape。
- 修饰键快捷键用 `e.Matches("Mod+S")` / `HasPrimaryModifier`（`Events.cs` KeyEvent 成员）。

## 弹框配方（自绘遮罩式，实测范式）

框架有 `Popup`/`DialogHost`（自带焦点域等，用前回源码核实行为）；需要完全掌控视觉时用遮罩式，全部是普通节点：

```csharp
new Div {
    Class = "mask",                     // position:absolute; inset 四边0; display:flex 居中; z-index:50
    OnPointerDown = _ => store.CloseDialog(),          // 点遮罩关闭（进行中守卫）
    Children = [ new Div {
        Class = "modal",                 // 固定宽（420-560px 档位），surface 底 + 边框 + 阴影
        OnPointerDown = e => e.StopPropagation(),      // 卡片内点击不冒到遮罩
        Children = new NodeList([
            new Text("标题") { Class = "modal-title" },
            /* 表单字段：field-label + TextBox；chips 行；错误行 cmt-err；进度行 */
            new Text(hint) { Class = "hint" },         // 12px muted，说明后果与去向
            new Div { Class = "modal-foot", Children = [ spacer, 取消按钮, 主按钮 ] },
        ]),
    }],
}
```

- 弹框态 = store 上的可空草稿对象（`Dialog? X`），null 即关闭；关闭/提交方法负责清对象 + Bump。
- 按钮禁用与文案随状态：`IsEnabled = !running && draft.CanSubmit`；异步期文案「导出中…」，遮罩点击与 Esc 都要守卫 `Running`。
- 成功后结果行（路径/条数）留在弹框内让用户确认后再关，配合状态栏。
- Esc 关闭见上节全局按键；焦点归还（关弹框后焦点回打开者）框架侧未见承诺，重点弹框考虑迁 `DialogHost` 并实测。

## 无边框标题栏

`WindowOptions.Decorations = WindowDecorations.ExtendClientArea`（`src/AwAUI.UI/Hosting/Window.cs:21-24,139`）：客户区铺满但保留系统帧（贴靠、动画、原生按钮安全边距 :240）。顶栏即标题栏：可拖动区域标 `data-window-region`（用法读 `samples/TitleBarDemo` 与 Window.cs 注释核实），右侧给原生最小化/最大化/关闭按钮留安全内边距。另一条路 `Decorations=None` + `BeginDragMove/BeginDragResize` 手工接管，一般不需要。
