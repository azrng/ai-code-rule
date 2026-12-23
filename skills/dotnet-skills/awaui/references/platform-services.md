# 平台服务（文件 / 目录对话框）

> 何时读：写导出 / 导入 / 附件等要落盘文件的功能，或文件按钮「点了没反应」时。

## 入口

组件里 `Platform` 属性（`src/AwAUI.UI/Components/Component.cs:214`：`_root?.Platform ?? Application.Current?.Platform ?? PlatformServices.Detached`）。`Platform.Files` 即 `StorageProvider`（`src/AwAUI.Platform/PlatformServices.cs:56`）。

## 方法（`src/AwAUI.Platform/StorageProvider.cs`）

| 方法 | 签名要点 | 行号 |
|---|---|---|
| `IsSupported` | `virtual bool`，占位实现（无后端平台）为 false | :100 |
| `PickSaveFileAsync(FilePickerOptions, ct)` | 返回 `PickerResult<StorageFile>` | :117 |
| `PickFolderAsync(FilePickerOptions, ct)` | 返回 `PickerResult<StorageFolder>`；虚实现转调 `OpenFolderAsync` | :124 |
| `OpenFileAsync(FilePickerOptions)` | `StorageFile?` | :150 |
| `SaveFileAsync(FilePickerOptions)` | abstract，`StorageFile?` | :157 |

`PickerResult<T>`（`src/AwAUI.Platform/PlatformServices.cs:177`）：`Status`（Ok/Cancelled/Unsupported/Failed）、`Value`、`Error`、`IsOk`。**不要判 null，判 Status**——取消与失败语义不同。

`StorageFile`/`StorageFolder` 有 `Name` 与 `Path`；拿到 `Path` 后正常用 `System.IO` 读写即可。

## 能力缺失必须退化，不允许静默

平台后端缺能力时不抛异常，返回 null / `Unsupported`（文件头注释明示）。Windows 后端 `Win32StorageProvider` 已实现目录选择（`src/Windows/AwAUI.Win32/Win32StorageProvider.cs:71` `OpenFolderAsync`，`IFileOpenDialog` + `FOS_PICKFOLDERS`，:36/:534；历史版本曾缺失——**写前按当前源码核实**）。

UI 装配口径（实测范式）：

```csharp
var files = Platform.Files;
if (files.IsSupported)
    _store.PickFolderAsync = async () =>
    {
        var picked = await files.PickFolderAsync(new FilePickerOptions { Title = "选择导出目录" });
        return picked.Value?.Path;
    };
// 视图中：回调为 null 时隐藏「浏览…」，路径 TextBox 手输仍可用
_store.PickFolderAsync is null ? null : new Button { Children = [new Text("浏览…")], OnClick = _ => PickVoid(d) },
```

要点：功能主路径（手输路径 + 开始按钮）不依赖选择器；选择器只是加速器。回调里 `catch` 掉异常转状态栏错误（`e.Message.Split('\n')[0]` 取首行），别让 Picker 异常炸掉事件循环。

## 其他平台服务

`PlatformServices` 同文件还有剪贴板、对话框等其他服务属性，用前直接读 `PlatformServices.cs` 核实当前版本有什么；`samples/MobileServices` 演示移动端服务形态。
