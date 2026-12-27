# 事件生命周期、数据绑定与序列化

### 4. Add behavior outside generated code

- Follow the project's language and style conventions; modern syntax belongs only in regular code.
- Keep UI-thread affinity explicit. Marshal control access from background work.
- A normal WinForms `async void` event handler resumes on its captured UI synchronization context
  after `await` unless that context was deliberately bypassed. Direct control access there is valid.
  Use and await `InvokeAsync` when code can continue off-context, or when the task/repository contract
  explicitly requires a marshaled operation; do not rely on an unawaited post.
- For modern .NET versions that support it, select the `Control.InvokeAsync` overload matching
  whether the delegate is synchronous/asynchronous and whether it returns a value. Await the
  returned operation; do not create fire-and-forget UI work.
- `async void` is acceptable for WinForms event handlers and overrides that must return `void`,
  but catch exceptions around awaited work, handle cancellation intentionally, and surface
  unexpected failures through the application's established error path.
- Do not use application-level exception hooks as a substitute for handling expected failures.
  `Application.ThreadException` covers UI-thread exceptions; `AppDomain.UnhandledException` is
  primarily a last-chance logging path and does not make continued execution safe.
- Preserve property allocation semantics. Do not change a cached property into
  `=> new ...` or vice versa without confirming lifetime and disposal behavior.

For application-wide startup:

- Preserve the current startup model. C# projects may configure application defaults in
  `Program.cs`; VB projects normally use the VB Application Framework and
  `ApplicationEvents.vb`, not a newly invented `Program.vb`.
- Use the APIs available to the actual TFM. Apply color mode or DPI defaults only when requested
  or consistent with the app's existing policy.
- Prefer `SystemAware` when maintaining the normal .NET WinForms DPI behavior. Use
  `PerMonitorV2` only when the application is designed and tested for per-monitor scaling.

### 5. Implement binding and serialization deliberately

For classic binding:

- Use `INotifyPropertyChanged` for mutable bound objects and `BindingList<T>` or an established
  adapter for list change notifications.
- Use `BindingSource` as the designer/runtime mediator when that matches the existing design.
- Put conversion logic in `Binding.Format` and `Binding.Parse` handlers rather than embedding
  executable logic in designer code.
- Treat one-way-to-source requests carefully: classic WinForms `Binding` does not provide a
  direct WPF-style mode. Document and test any workaround instead of implying native support.

For modern WinForms MVVM APIs, first confirm the TFM contains the requested API:

- Use `Control.DataContext` for ambient view-model context when available.
- Use `ButtonBase.Command`, `ToolStripItem.Command`, and `CommandParameter` when available.
- Keep view models in a UI-independent project when the solution already uses that separation or
  the requested change benefits from it; do not add a new architecture for a small fix.
- If design-time object data sources are required, preserve or add the project's established
  `.datasource` and `BindingSource` pattern and verify it in the Designer.

For custom `Component`/`Control` properties, choose one intentional CodeDOM serialization policy:

| Policy | Mechanism | Use |
|---|---|---|
| Serialize only when non-default | `[DefaultValue(...)]` or matching `ShouldSerializeX`/`ResetX` | Stable values with a meaningful default |
| Never serialize | `[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]` | Runtime-only, calculated, or unsupported state |
| Serialize content | `DesignerSerializationVisibility.Content` plus designer-compatible mutable content | Owned nested objects/collections intentionally edited in the property grid |

Import `System.ComponentModel` (or fully qualify its attributes). Keep default metadata and runtime
initialization directly aligned: for `[DefaultValue(typeof(Color), "Yellow")]`, initialize the
property or its backing field directly with `Color.Yellow`; do not hide the actual default behind a
second constant or factory. Do not combine contradictory policies. Test property-grid editing and
save/reload behavior for custom serialization changes.
