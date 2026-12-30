# 桌面验证：无窗口冒烟、无鼠标截图、按键注入

> 何时读：桌面项目要自证「真库链路通 / UI 长这样 / 快捷键行为对」，而 CI 或用户机器不能弹窗、不能劫持鼠标键盘时。**桌面项目开工前先读**。

这套方法论的动机：AwAUI 自绘渲染 + 裁剪发布让「编译过」离「跑得对」很远（JSON 序列化、原生依赖、主题装配都要运行时才暴露）；同时开发机可能正被人使用，验证不能动他的光标和焦点。

## 1. 无窗口冒烟（`--smoke*`）

`Main` 顶部、建窗口之前分发参数，无 UI 直跑真实链路，最后一行输出 `SMOKE-OK` 供脚本判定：

```csharp
// --smoke <db> <user> <password> [host] [port]：真库元数据→生成→断言，只读，不打印口令
if (args.Length > 0 && args[0] == "--smoke")
    return Smoke.RunAsync(args).GetAwaiter().GetResult();
```

配方（实测 `Smoke.cs` 口径）：
- 每个功能域一个 `--smoke-xxx`：纯函数断言（合成对象，不连库）+ 真库端到端两段式；断言失败 `Console.Error` 打 `SMOKE-XXX-FAIL: 原因`、返回非 0。
- 冒烟写库要自清理（建临时表→验证→`finally` DROP），且只在隔离库跑；口令从参数来，绝不落日志。
- 对裁剪产物跑冒烟才有意义（发布验证入口的意义所在）。

## 2. 无鼠标 UI 截图：PrintWindow

`PrintWindow(hwnd, hdc, PW_RENDERFULL_CONTENT=2)` 能把**不在前台、被遮挡**的窗口完整画进位图，不需要激活、不动用户光标。实测流程：

1. 程序加 `--xxx-demo` 启动参数：自动完成连接/加载数据并**打开目标弹框**（不自动执行写操作），供截图。
2. 无头启动演示实例，轮询 `tasklist` 找进程 PID（自绘窗口 `GetWindowText` 可能只读到首字符，**按 PID 找窗口**：`EnumWindows` + `GetWindowThreadProcessId` 比对）。
3. PowerShell `Add-Type` 内嵌 C# 调 user32，截图核心：

```csharp
// wbshot.ps1 核心（完整可用：EnumWindows 按 PID 找窗口 + GetWindowRect 取尺寸）
var bmp = new System.Drawing.Bitmap(w, h, Imaging.PixelFormat.Format32bppArgb);
var g = System.Drawing.Graphics.FromImage(bmp);
var dc = g.GetHdc();
PrintWindow(hwnd, dc, 2);            // PW_RENDERFULLCONTENT：自绘/DirectComposition 窗口必须带 2
g.ReleaseHdc();
bmp.Save(outPath, Imaging.ImageFormat.Png);
```

4. 读图评审 UI（对照 ui-design-review / HIG 口径），完事 `Stop-Process` 收掉演示实例。

PowerShell 内嵌 C# 注意：脚本文件 UTF-8 保存；`Add-Type @" … "@` 里别用 `@'` 单引号混排；输出中文经控制台会乱码——**把结果写 UTF-8 文件再读**，不要靠 stdout。

## 3. 键盘注入：PostMessage

验证 Esc/快捷键行为，同样不劫持用户输入——`PostMessage` 直接投递到目标窗口消息队列：

```csharp
// wbesc.ps1 核心：VK_ESCAPE = 0x1B；WM_KEYDOWN 0x0100 / WM_KEYUP 0x0101
PostMessage(hwnd, 0x0100, (IntPtr)0x1B, (IntPtr)0x00010001);  // lParam: repeat=1, scan=1
PostMessage(hwnd, 0x0101, (IntPtr)0x1B, (IntPtr)0xC0010001);  // lParam: prev=1, transition=1
```

组合场景（打开弹框→Esc→断言关闭）= 一次进程生命周期内连拍：
`--xxx-demo` 启动 → sleep 等到窗口出现 → PrintWindow 截 before → PostMessage 注入 → PrintWindow 截 after → 对比（弹框消失 = 行为通过）。

坑：
- 同机残留多个演示实例会让「截图对象 PID」与「注入对象 PID」张冠李戴——**先杀干净再起**（`Get-Process App | Stop-Process -Force`），并核对 `tasklist` 只剩一个。
- `dotnet run` 包一层：宿主 `dotnet.exe` 与被测 `App.exe` 是两个进程，窗口在后者；杀进程用 powershell `Get-Process App | Stop-Process`，msys 下 `taskkill //F` 参数易被路径转换吞掉。
- 后台启动演示实例记得给足超时，别用默认短 deadline 把窗口掐死在半路。

## 4. 交付自查清单

- [ ] 功能链路有 `--smoke-xxx`，输出 `SMOKE-OK`，断言的是外部可观测结果（文件字节数、回读值），不是「没抛异常」。
- [ ] 每个新弹框/页签有 `--xxx-demo` + PrintWindow 截图证据，亮/暗两主题各一张。
- [ ] Esc/快捷键行为有 PostMessage 注入 + 前后截图对比。
- [ ] 演示参数不会执行写操作；冒烟自清理；全程无真实鼠标键盘事件。
