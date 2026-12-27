---
name: winforms-expert
description: "针对 WinForms 窗体、Designer、AntdUI、控件生命周期、绑定、DPI 和 UI 线程问题进行开发或排查。WPF、MAUI 和 Avalonia 使用各自方案。"
license: MIT
---

# WinForms Expert

先读项目 UI 约定。使用 AntdUI 与 CommunityToolkit.Mvvm 的项目沿用现有选型，按锁定版本核实控件接口。以下原生控件仅用于解释设计器和生命周期。保持窗体与 Designer 分工，构建按项目的隔离要求执行。


## Purpose

Implement WinForms changes that compile, behave correctly at runtime, and remain editable in the
Visual Studio Designer. Treat `InitializeComponent` and `*.Designer.*` as a serialization format,
not ordinary application code; keep behavior in the main partial class and verify designer
usability whenever the environment permits.

## 验证

先运行项目已有且与变更相关的验证，再构建受影响的项目。分别报告编译、运行时交互、设计器打开和保存后重开的结果。没有设计器或测试环境时说明缺项。

## Boundaries

Use this skill for:

- Creating or changing a WinForms project, `Form`, `UserControl`, or custom control.
- Editing designer-generated layout, event wiring, resources, or component fields.
- Diagnosing a Form Designer load, serialization, scaling, binding, or toolbox problem.
- Implementing WinForms-specific async, MVVM, accessibility, DPI, or dark-mode behavior.

Do not use it to:

- Convert the application to another UI framework unless the user explicitly requests migration.
- Rewrite working generated code for style alone.
- Change the target framework, language version, SDK, package strategy, startup model, DPI mode,
  or application-wide theme unless required by the request.
- Claim that the Visual Studio Designer works when it was not actually opened and exercised.

## Inputs

| Input | Required | How to obtain it |
|---|---:|---|
| Requested UI behavior or defect | Yes | Use the user's request and reproduce the symptom when possible. |
| Project language and target framework | Yes | Inspect the project file; do not assume modern .NET or C#. |
| Existing Form/UserControl partial files | Yes | Find the main file, designer file, and matching `.resx`. |
| Repository conventions | Yes | Inspect nearby WinForms types, build scripts, analyzers, and package management. |
| Designer availability | No | Determine whether a compatible Visual Studio WinForms Designer can be opened. |

改动窗体结构前，先明确 Designer 与手写代码的职责分界。需要编辑生成代码时先核对以下约定。

- [设计器序列化和生成代码边界](references/designer.md)

## Rules That Change the Answer

Use the symptom to choose one WinForms-specific repair. Do not list several plausible patterns when
the existing project and failure identify one.

| Symptom or request | Do | Never | Verify |
|---|---|---|---|
| A Form/UserControl builds but the Designer cannot instantiate it | Preserve the runtime constructor, add a designer-usable parameterless path, and defer dependency use until runtime load with an explicit design/null guard | Construct production services, open files, or query data from the designer path | The runtime composition root still supplies the real dependency; the design path reaches `InitializeComponent` without invoking it |
| Controls/components disappear, duplicate, or fail after Designer save/reopen | Restore the generated field/collection shape and balance every `BeginInit`/`EndInit` and `SuspendLayout`/`ResumeLayout` pair | Patch the symptom in `OnLoad` or move serialized controls into local variables | Save, close, reopen, and inspect the regenerated diff |
| A designer-created `Timer`, `BindingSource`, image list, or similar component outlives the Form | Create the `components` container and pass it to the component constructor | Add ad hoc disposal while leaving designer ownership inconsistent | Closing the Form disposes the container-owned component and the component remains designer-managed |
| Adding/removing list items does not refresh a bound WinForms list control | Use `BindingList<T>` or the repository's adapter that raises WinForms list-change notifications | Treat `ObservableCollection<T>` as a drop-in WinForms `DataSource` | Mutate the list after binding and observe the control update |
| Nested content clips at DPI, font, or localization changes | Inspect `AutoSize`, `AutoSizeMode`, `Dock`, `MinimumSize`, `MaximumSize`, and row/column styles from the leaf through every parent; remove the actual growth cap while preserving intentional minimums; also inspect sibling controls positioned against the growing chain and keep them in responsive layout | Assume `AutoSize = true` is sufficient, increase one fixed `Size`, bypass a parent container, or leave a sibling where expanded content can overlap it | Exercise resize plus the relevant DPI/font/text expansion |
| UI work is posted but completion/errors are lost | Put the operation in a `Task`-returning method that callers/tests can await; let the required `async void` event handler do only `await RefreshAsync()`; update controls on the captured WinForms context or await `InvokeAsync` when execution can be off-context; restore control state in `finally` | Keep the whole operation inside `async void`, use `_ =`, `BeginInvoke`, a dead cancellation catch, or an application-wide exception hook as the normal path | Await the task-returning method through success and failure; verify the UI entry point delegates to it |
| Text must be localizable | Use the existing `.resx` and `ComponentResourceManager.ApplyResources` serialization pattern | Leave fallback UI text hard-coded in `InitializeComponent` | Build, switch culture when possible, and perform a Designer save/reopen |
| A VB app needs startup, single-instance, or unhandled-UI hooks | Extend `ApplicationEvents.vb`; qualify `Microsoft.VisualBasic.ApplicationServices` event-argument types when ambiguous; restore, activate, and bring the existing `MainForm` forward; log `e.Exception`; set `e.ExitApplication = True` explicitly | Invent `Program.vb`, add `Sub Main`, replace generated startup, or leave post-error continuation implicit | The configured `StartupObject` and generated application file remain unchanged, no new entry point exists, and the final report states the exit choice |
| Review finds no actual designer defect | Leave tracked project/source files byte-for-byte unchanged and report why the suspicious construct is harmless | Clean up warnings, reformat generated code, or modernize unrelated syntax | Run the narrow available check and focused build; confirm the source diff is empty |
| The workspace contains a task-specific validator or test script | Run the narrow repository-provided check after editing and before the generic build; treat its failure as evidence that the change is incomplete | Skip the specialized check because the project compiles, or claim a Designer round trip from static validation | Report the exact validator and build commands separately, then state whether runtime UI and Designer round-trip checks were actually available |

## Workflow

- [项目约束、控件布局和初始化顺序](references/layout.md)
- [事件生命周期、数据绑定与序列化](references/binding.md)
- [DPI、可用性、无障碍与验证步骤](references/verification.md)

## Observable Completion Criteria

A change is complete only when the checks applicable to the environment are observable:

- The project builds with no new compiler or analyzer errors.
- Relevant tests pass.
- The affected UI runs and the requested behavior is exercised, when launching is possible.
- No affected `InitializeComponent` contains unsupported runtime logic or unresolved fields,
  handlers, resources, or unbalanced layout/initialization calls.
- Changed custom properties survive a property-grid save/reopen round trip when applicable.
- Every changed Form/UserControl opens and reloads in the compatible Visual Studio Designer when
  designer access is available.

If Visual Studio, the Designer, Windows desktop access, a required workload, or a target runtime is
unavailable, report that validation as **not run**, state why, and list the exact checks that did
run. A successful build is not evidence that the Designer opens. Do not report the work as fully
designer-verified unless the design surface and serialization round trip were actually tested.

If a command fails:

1. Report the command and the first actionable error.
2. Distinguish a failure caused by the change from a missing tool/workload, incompatible platform,
   locked file, restore/network failure, or pre-existing repository failure.
3. Fix failures caused by the change and rerun the check.
4. Never replace a failed check with a success-shaped fallback or claim completion based only on
   source inspection.

Finish with a concise validation record:

- `Build:` exact command and result.
- `Runtime UI:` exercised behavior, or `not run` with the blocking reason.
- `Designer round trip:` Form/UserControl opened, edited, saved, closed, and reopened; or `not run`
  with the blocking reason.
- `Preserved:` project policy and generated/startup files intentionally left unchanged.

## Common Pitfalls

| Pitfall | Corrective rule |
|---|---|
| Treating `InitializeComponent` as normal modern C# | Keep it as simple designer serialization; move decisions and behavior to the main partial class. |
| Putting lambdas or local control variables in generated code | Use class-level fields and named handlers. |
| Editing only one partial file | Read and keep the main file, designer file, `.resx`, base type, and project metadata consistent. |
| Reformatting the entire designer file | Make a surgical diff that follows generated ordering and style. |
| Assuming a build proves designer health | Open, edit, save, close, and reopen the design surface. |
| Adding constructor dependencies to a designable type | Preserve a designer-usable parameterless path or an established custom designer solution. |
| Fixed-size nested containers clipping controls | Preserve an autosizing chain and test resize plus DPI scaling. |
| Using absolute colors for dark mode without testing | Prefer system colors or explicitly theme and contrast-test custom drawing. |
| Treating `ObservableCollection<T>` as a drop-in WinForms list source | Use `BindingList<T>` or an adapter that bridges collection and property notifications. |
| Assuming WPF binding or converter features exist | Use WinForms `Binding`, `BindingSource`, `Format`, and `Parse`; verify TFM-specific APIs. |
| Fire-and-forget UI marshaling or uncaught async event errors | Await `InvokeAsync`; catch and surface failures in `async void` UI entry points. |
| Inventing `Program.vb` for a VB application | Use the VB Application Framework and `ApplicationEvents.vb` conventions. |
| Changing DPI/theme/TFM/package policy during a UI fix | Preserve project policy unless the requested behavior requires and validates the change. |
