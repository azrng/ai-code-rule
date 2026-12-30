# 版本与装配

> 何时读：建项目、加 NuGet 包、写组合根（Main）、配主题与主窗口时。

## 版本锚点（核实自上游源码）

| 项 | 值 | 出处 |
|---|---|---|
| AwAUI 包版本 | `0.3.9` | 仓库根 `Directory.Build.props:10`（`<Version>`） |
| TFM | `net10.0;net11.0`（net11 启用 runtime-async） | `build/TargetFrameworks.props` |
| AOT / 裁剪 | 全库 `IsAotCompatible` + `IsTrimmable` | 同上 |
| 上游仓库 | `github.com/AwAUI/AwAUI` | `git remote -v` |

0.x 阶段 API 会漂移：升级包版本后，本 skill references 里引用的行为以新源码重新核实为准。

## 最小装配（桌面）

桌面应用只引用一个包 `AwAUI.Desktop.App`（用 `.awaui` 标记语法时再加 `AwAUI.Markup`；纯 C# 不需要）。README.zh-CN.md 给出的官方最小组合根：

```csharp
using AwAUI.Desktop;

return AwAppBuilder.Create().Run<MainPage>(args);   // 窗口标题默认取程序集名
```

多窗口 / 需要应用级生命周期时用 `Application` + `RunApplication`（实测工程写法，可运行参照上游 `samples/PureCSharpTodo/Program.cs`）：

```csharp
return AwAppBuilder.Create()
    .UseDevToolsPanel()                    // 仅 DEBUG：F12 调试面板
    .ConfigureHost((host, _) =>
    {
        host.UseFluentTheme();             // 控件基础样式走 Fluent
        FluentTheme.SetVariant(host.Root, ThemeState.Dark.Value
            ? FluentThemeVariant.Dark : FluentThemeVariant.Light);   // 亮/暗变体
    })
    .RunApplication(new MyApplication(), args);

public sealed class MyApplication : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        if (Lifetime is DesktopApplicationLifetime desktop)
        {
            desktop.MainWindow = new Window(new WindowOptions
            {
                Title = "SmartSQL · AwAUI 工作台",
                Size = new Size(1440, 900),
            })
            {
                Content = new WorkbenchShell(),   // Content 就是任意 Component
            };
        }
    }
}
```

要点（出处）：
- `AwAppBuilder`：`src/AwAUI.Desktop/AwAppBuilder.cs:37`；平台 / GPU 渲染（不可用自动回退软件渲染）/ 文本引擎 / Fluent 主题均有默认值，只有要改时才调对应 `Use*`。
- 跨桌面+浏览器共用入口：`Lifetime` 分支处理 `DesktopApplicationLifetime`（建 Window）与 `SingleViewApplicationLifetime`（设 `MainView`），见 `samples/PureCSharpTodo/Program.cs`。
- 无边框自绘标题栏：`WindowOptions.Decorations = WindowDecorations.ExtendClientArea`（保留系统帧行为：贴靠、阴影、原生按钮安全边距），窗口宿主注释推荐桌面主窗口用此模式，见 `src/AwAUI.UI/Hosting/Window.cs:21` 附近；顶栏区域声明可拖动用 `data-window-region`（TitleBarDemo 样例）。
- 冒烟 / 演示入口模式：把 `--smoke*`、`--demo*` 命令行参数分发放在 `Main` 顶部、早于建窗口（见 references/testing-smoke-and-screenshots.md）。

## 项目引用速记

- 桌面宿主：`AwAUI.Desktop.App`（含 Windows/macOS/Linux 三后端，构建按 RID 只留目标平台）。
- 按需扩展：`AwAUI.Controls.DataGrid`、`AwAUI.Charts`、`AwAUI.Icons.Lucide`（图标）、`AwAUI.Extensions.Hosting`（宿主集成，内含 SynchronizationContext 适配）。
- 图标纪律：结构性图标用 Lucide 图标库或自绘，不用 emoji 字符当结构图标（文本状态前缀 ☑/✎ 一类可接受，评审时按 ui-design-review 口径）。
