### .NET 并行隔离
- **测试**用 `dotnet build <测试项目.csproj> -o artifacts/test/<任务名>`，再执行 `dotnet vstest <测试程序集.dll>`。输出缺配置与 wwwroot，不能当应用运行。
- **运行验收**用 `dotnet build <入口项目.csproj> -p:OutputPath=artifacts/run/<任务名>/`。相对路径从项目目录起算，要落在仓库根下用绝对路径。`dotnet publish -o` 仍写默认 `bin`，无法绕过输出锁。
- 只隔离输出。保留默认 `obj`，不改 `BaseIntermediateOutputPath`。同任务复用 `artifacts/<用途>/<任务名>/`，禁止按时间戳或序号累积。目录异常膨胀（如超过 1 GB）先停构建并诊断。
- 启动前核对 `ContentRoot` 和迁移脚本等物理资源位置。直接 `dotnet <dll>` 时默认以工作目录为根。
- 冒烟不得靠环境变量隔离用户目录。Windows 的 `Environment.GetFolderPath` 不读 `APPDATA` 等变量。先备份真实配置，再注入独立数据根与端口，冒烟后还原备份。
