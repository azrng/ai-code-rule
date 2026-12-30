namespace RuleAssembler.Tests;

public sealed class ProjectDetectorTests : IDisposable
{
    private readonly string _root;
    private readonly Manifest _manifest;

    public ProjectDetectorTests()
    {
        _manifest = new ManifestLoader(new ResourceStore()).Load();
        _root = Path.Combine(Path.GetTempPath(), $"rule-detector-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Detect_WailsProject_RecommendsReactWailsExe()
    {
        File.WriteAllText(Path.Combine(_root, "wails.json"), "{\"name\":\"demo\"}");
        File.WriteAllText(Path.Combine(_root, "go.mod"), "module demo\n\ngo 1.22\n");
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"react\":\"^18.0.0\"}}");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("reactWailsExe", result!.SampleProfileId);
        Assert.Contains(result.Reasons, reason => reason.Contains("wails.json"));
    }

    [Fact]
    public void Detect_WebReactLayeredBackend_AwaitsDeployTopologyChoice()
    {
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"react\":\"^18.0.0\"}}");
        Directory.CreateDirectory(Path.Combine(_root, "backend", "src"));
        File.WriteAllText(Path.Combine(_root, "backend", "src", "Api.csproj"),
            """<Project Sdk="Microsoft.NET.Sdk.Web"><ItemGroup><ProjectReference Include="Application.csproj" /></ItemGroup></Project>""");
        File.WriteAllText(Path.Combine(_root, "backend", "src", "Application.csproj"),
            """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><ProjectReference Include="Infrastructure.csproj" /></ItemGroup></Project>""");
        File.WriteAllText(Path.Combine(_root, "backend", "src", "Infrastructure.csproj"),
            """<Project Sdk="Microsoft.NET.Sdk" />""");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        // 宿主引用链只能确定工程结构，AI 能力和部署拓扑分别选择。
        Assert.False(result!.Converged);
        Assert.Equal("layered", result.Confirmed["arch-style"]);
        Assert.Contains("deploy-topology", result.Unconfirmed);
        Assert.Contains("ai-capability", result.Unconfirmed);
        Assert.Equal(6, result.Candidates.Count);
        foreach (var suffix in new[] { "", "-single-container", "-none" })
            Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNet-layered-ai" + suffix);
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNet");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNet-single-container");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNet-none");
    }

    [Fact]
    public void Detect_WebReactSingleBackend_ConfirmsArchStyleSingle()
    {
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"react\":\"^18.0.0\"}}");
        Directory.CreateDirectory(Path.Combine(_root, "backend", "src"));
        File.WriteAllText(
            Path.Combine(_root, "backend", "src", "Demo.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        // 单项目后端：arch-style=single 证据确认，候选含单项目变体（AI 与否留待补答）
        Assert.Equal("single", result!.Confirmed["arch-style"]);
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNetSingle");
    }

    [Fact]
    public void Detect_WebHostWithTwoTestProjects_ConfirmsSingleProductionProject()
    {
        File.WriteAllText(Path.Combine(_root, "package.json"), """{"dependencies":{"react":"*"}}""");
        File.WriteAllText(Path.Combine(_root, "Api.csproj"), """<Project Sdk="Microsoft.NET.Sdk.Web" />""");
        Directory.CreateDirectory(Path.Combine(_root, "tests"));
        File.WriteAllText(Path.Combine(_root, "tests", "Unit.csproj"),
            """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Microsoft.NET.Test.Sdk" /><ProjectReference Include="../Api.csproj" /></ItemGroup></Project>""");
        File.WriteAllText(Path.Combine(_root, "tests", "Integration.csproj"),
            """<Project Sdk="Microsoft.NET.Sdk.Web"><PropertyGroup><IsTestProject>true</IsTestProject></PropertyGroup><ItemGroup><ProjectReference Include="../Api.csproj" /></ItemGroup></Project>""");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("single", result.Confirmed["arch-style"]);
        Assert.DoesNotContain(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNet");
    }

    [Fact]
    public void Detect_WebHostWithOneCompanionProject_LeavesArchitectureOpen()
    {
        File.WriteAllText(Path.Combine(_root, "package.json"), """{"dependencies":{"react":"*"}}""");
        File.WriteAllText(Path.Combine(_root, "Api.csproj"),
            """<Project Sdk="Microsoft.NET.Sdk.Web"><ItemGroup><ProjectReference Include="Data.csproj" /></ItemGroup></Project>""");
        File.WriteAllText(Path.Combine(_root, "Data.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Contains("arch-style", result.Unconfirmed);
        Assert.DoesNotContain("arch-style", result.Confirmed.Keys);
    }

    [Fact]
    public void Detect_ImportedBlazorSkillExamples_AreNotProjectEvidence()
    {
        // 换栈后残留的旧栈技能（.zcode/skills/mudblazor 的 .razor 示例）不是项目源码：
        // 计入会让 React 项目的前端维度报 Blazor / React 证据冲突，并压掉后端架构风格证据
        File.WriteAllText(Path.Combine(_root, "package.json"), """{"dependencies":{"react":"*"}}""");
        File.WriteAllText(Path.Combine(_root, "Api.csproj"), """<Project Sdk="Microsoft.NET.Sdk.Web" />""");
        var skillExamples = Path.Combine(_root, ".zcode", "skills", "mudblazor", "examples");
        Directory.CreateDirectory(skillExamples);
        File.WriteAllText(Path.Combine(skillExamples, "crud-page.razor"), "<Page />");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("react", result!.Confirmed["frontend"]);
        Assert.Equal("single", result.Confirmed["arch-style"]);
        Assert.DoesNotContain(result.Notes, note => note.Contains("证据冲突"));
    }

    [Fact]
    public void Detect_ReactSpaWithFastapi_AwaitsDeployTopologyChoice()
    {
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"react\":\"^18.0.0\"}}");
        File.WriteAllText(
            Path.Combine(_root, "pyproject.toml"),
            "[project]\ndependencies = [\"fastapi\", \"uvicorn\"]\n");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        // 前端工程 + Python 后端工程：web+python 组合直接命中分离组合；
        // 部署拓扑是用户选择而非文件证据，经典 / 单容器 / 非容器化三候选待确认
        Assert.False(result!.Converged);
        Assert.Contains("deploy-topology", result.Unconfirmed);
        Assert.Equal(3, result.Candidates.Count);
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkPython");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkPython-single-container");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkPython-none");
        Assert.Equal("python", result.Confirmed["backend"]);
    }

    [Fact]
    public void Detect_BlazorWebAppComponentLayout_ConfirmsWebAppFlavor_AwaitsAiChoice()
    {
        // .NET 8+ Blazor Web App 模板：csproj 深度 2（src/<项目>）、razor 在 <项目>/Components 下。
        // 深度 2 扫不到 razor 时不再误判为纯 API 后端，Components 结构直接确认 webapp 形态；
        // AI 能力是用户选择而非文件证据，flavor 收敛后仍剩 no / yes 两候选待确认
        Directory.CreateDirectory(Path.Combine(_root, "src", "Demo.Web", "Components", "Pages"));
        File.WriteAllText(
            Path.Combine(_root, "src", "Demo.Web", "Demo.Web.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"></Project>");
        File.WriteAllText(Path.Combine(_root, "src", "Demo.Web", "Components", "App.razor"), "<App />");
        File.WriteAllText(
            Path.Combine(_root, "src", "Demo.Web", "Components", "Pages", "Home.razor"), "<h1>Home</h1>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.False(result!.Converged);
        Assert.Equal("blazor", result.Confirmed["frontend"]);
        Assert.Equal("webapp", result.Confirmed["blazor-flavor"]);
        Assert.Contains("ai-capability", result.Unconfirmed);
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "dotnetBlazorWebApp");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "dotnetBlazorWebApp-ai");
    }

    [Fact]
    public void Detect_BlazorTraditionalPagesLayout_StaysUnconfirmedForFlavor()
    {
        // 传统 Blazor Server：razor 在项目根 / Pages 下，无 Components 结构特征，
        // flavor 证据不足时保持待确认，候选同时含传统与 Web App 两个样例
        Directory.CreateDirectory(Path.Combine(_root, "src", "Demo.Web", "Pages"));
        File.WriteAllText(
            Path.Combine(_root, "src", "Demo.Web", "Demo.Web.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"></Project>");
        File.WriteAllText(Path.Combine(_root, "src", "Demo.Web", "Pages", "Home.razor"), "<h1>Home</h1>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.False(result!.Converged);
        Assert.Equal("blazor", result.Confirmed["frontend"]);
        Assert.Contains("blazor-flavor", result.Unconfirmed);
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "dotnetBlazor");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "dotnetBlazorWebApp");
    }

    [Fact]
    public void Detect_NuxtProject_RecommendsNuxtFullstack()
    {
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"nuxt\":\"^3.13.0\"}}");
        File.WriteAllText(Path.Combine(_root, "nuxt.config.ts"), "export default defineNuxtConfig({})");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        // Nuxt 工程：nuxt.config / 依赖直接给出 web + vue + node 证据，收敛到 Nuxt 全栈
        Assert.Equal("nuxtFullstack", result!.SampleProfileId);
        Assert.Equal("node", result.BuildSampleAnswers()["backend"]);
    }

    [Fact]
    public void Detect_TauriReactProject_RecommendsReactTauriExe()
    {
        Directory.CreateDirectory(Path.Combine(_root, "src-tauri"));
        File.WriteAllText(Path.Combine(_root, "src-tauri", "tauri.conf.json"), "{\"productName\":\"demo\"}");
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"react\":\"^18.0.0\"}}");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("reactTauriExe", result!.SampleProfileId);
        // Tauri 壳即 Rust 后端证据，回答组合必须带 backend=rust 才能重放回同一组合
        Assert.Equal("rust", result.BuildSampleAnswers()["backend"]);
    }

    [Fact]
    public void Detect_TauriVueProject_RecommendsVueTauri()
    {
        Directory.CreateDirectory(Path.Combine(_root, "src-tauri"));
        File.WriteAllText(Path.Combine(_root, "src-tauri", "tauri.conf.json"), "{\"productName\":\"demo\"}");
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"vue\":\"^3.4.0\"}}");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("vueTauri", result!.SampleProfileId);
    }

    [Fact]
    public void Detect_WpfProject_RecommendsWpfExe()
    {
        File.WriteAllText(
            Path.Combine(_root, "Demo.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>WinExe</OutputType><UseWPF>true</UseWPF></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("wpfExe", result!.SampleProfileId);
    }

    [Fact]
    public void Detect_WinFormsTrayProject_RecommendsWinformsExe()
    {
        // sso-launcher 真实形态：net8.0-windows + UseWindowsForms 的托盘常驻程序（无窗体）
        File.WriteAllText(
            Path.Combine(_root, "sso-launcher.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0-windows</TargetFramework><UseWindowsForms>true</UseWindowsForms></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("winformsExe", result!.SampleProfileId);
    }

    [Fact]
    public void Detect_AwauiProject_RecommendsAwauiExe()
    {
        // AwAUI 桌面工程形态：net10.0 + PackageReference AwAUI.Desktop.App（纯 C# 自绘跨平台）
        File.WriteAllText(
            Path.Combine(_root, "AppName.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include=\"AwAUI.Desktop.App\" Version=\"0.3.9\" /></ItemGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("awauiExe", result!.SampleProfileId);
    }

    [Fact]
    public void Detect_WorkerSdkProject_RecommendsDotnetWorker()
    {
        // Worker SDK 强特征：后台常驻服务（Windows 服务 / systemd / 容器 worker）
        File.WriteAllText(
            Path.Combine(_root, "Sync.Service.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Worker\"><PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("dotnetWorker", result!.SampleProfileId);
    }

    [Fact]
    public void Detect_WindowsServicesPackageProject_RecommendsDotnetWorker()
    {
        // 普通 SDK + Windows 服务托管包：无专用 SDK 也是 Worker 强特征
        File.WriteAllText(
            Path.Combine(_root, "Sync.Service.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include=\"Microsoft.Extensions.Hosting.WindowsServices\" Version=\"8.0.0\" /></ItemGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("dotnetWorker", result!.SampleProfileId);
    }

    [Fact]
    public void Detect_HostingOnlyConsoleProject_DoesNotRecommendDotnetWorker()
    {
        // 仅引用 Microsoft.Extensions.Hosting（控制台模板默认）不构成 daemon 强特征，不得误判为 Worker 服务
        File.WriteAllText(
            Path.Combine(_root, "Tool.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include=\"Microsoft.Extensions.Hosting\" Version=\"8.0.0\" /></ItemGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.True(result is null || !result.Candidates.Any(candidate =>
            candidate.SampleProfileId == "dotnetWorker"));
    }

    [Fact]
    public void Detect_WpfAppWithWorkerLibrary_KeepsWpfForm()
    {
        // WPF 主程序 + Worker 辅助工程：方案形态由 UI 定义，Worker 不声明方案级 daemon 证据
        Directory.CreateDirectory(Path.Combine(_root, "src"));
        Directory.CreateDirectory(Path.Combine(_root, "worker"));
        File.WriteAllText(
            Path.Combine(_root, "src", "App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><UseWPF>true</UseWPF><TargetFramework>net8.0-windows</TargetFramework></PropertyGroup></Project>");
        File.WriteAllText(
            Path.Combine(_root, "worker", "Sync.Service.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Worker\"><PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("wpfExe", result!.SampleProfileId);
    }

    [Fact]
    public void Detect_ProjectWithBothWpfAndWinForms_PrefersWpf()
    {
        // UseWPF 优先生效：WinForms 互操作场景（WPF 工程显式开启 UseWindowsForms）不得被误判为 WinForms 方案
        File.WriteAllText(
            Path.Combine(_root, "Demo.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><UseWPF>true</UseWPF><UseWindowsForms>true</UseWindowsForms></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("wpfExe", result!.SampleProfileId);
    }

    [Fact]
    public void Detect_FastapiProject_RecommendsPython()
    {
        File.WriteAllText(Path.Combine(_root, "requirements.txt"), "fastapi==0.110.0\nuvicorn\n");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("python", result!.SampleProfileId);
    }

    [Fact]
    public void Detect_ElectronReactNetSidecar_RecommendsReactElectronDotNet()
    {
        // SmartVault 真实布局：Electron + React 前端 + 普通 Sdk 的 .NET sidecar 工程
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"react\":\"^18.0.0\"},\"devDependencies\":{\"electron\":\"^33.0.0\"}}");
        File.WriteAllText(Path.Combine(_root, "electron.vite.config.ts"), "export default {}");
        File.WriteAllText(Path.Combine(_root, "SmartVault.slnx"), "");
        Directory.CreateDirectory(Path.Combine(_root, "src-dotnet"));
        File.WriteAllText(
            Path.Combine(_root, "src-dotnet", "SmartVault.Sidecar.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("reactElectronDotNet", result!.SampleProfileId);
        // 配方回答必须带上渲染层框架，保证按配方可还原到同一变体
        Assert.Equal("react", result.BuildSampleAnswers()["frontend"]);
    }

    [Fact]
    public void Detect_ElectronVueNetSidecar_RecommendsVueElectronDotNet()
    {
        // Electron + Vue 渲染层 + .NET sidecar：frontend 证据来自 package.json 的 vue 依赖
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"vue\":\"^3.5.0\"},\"devDependencies\":{\"electron\":\"^33.0.0\"}}");
        File.WriteAllText(Path.Combine(_root, "electron.vite.config.ts"), "export default {}");
        File.WriteAllText(Path.Combine(_root, "SmartVault.slnx"), "");
        Directory.CreateDirectory(Path.Combine(_root, "src-dotnet"));
        File.WriteAllText(
            Path.Combine(_root, "src-dotnet", "SmartVault.Sidecar.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("vueElectronDotNet", result!.SampleProfileId);
        Assert.Equal("vue", result.BuildSampleAnswers()["frontend"]);
    }

    [Fact]
    public void Detect_ElectronNetWithoutRenderer_FrontendStaysUnconfirmed()
    {
        // Electron + .NET 但识别不出渲染层框架（无 react/vue 依赖）：
        // 证据只确认 form/shell/backend，frontend 必须保持未确认，
        // 输出两个 Electron 变体候选，不得默认 React
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"devDependencies\":{\"electron\":\"^33.0.0\"}}");
        File.WriteAllText(Path.Combine(_root, "electron.vite.config.ts"), "export default {}");
        Directory.CreateDirectory(Path.Combine(_root, "src-dotnet"));
        File.WriteAllText(
            Path.Combine(_root, "src-dotnet", "Sidecar.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.False(result!.Converged);
        Assert.Null(result.SampleProfileId);
        Assert.Contains("frontend", result.Unconfirmed);
        Assert.Equal("desktop", result.Confirmed["form"]);
        Assert.Equal("electron", result.Confirmed["shell"]);
        Assert.Equal("dotnet", result.Confirmed["backend"]);
        Assert.Equal(2, result.Candidates.Count);
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactElectronDotNet");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "vueElectronDotNet");
    }

    [Fact]
    public void Detect_BareReactSpa_BackendStaysUnconfirmed()
    {
        // 只有 package.json react 依赖：form/frontend 已确认，
        // 后端证据不足时不得隐式补出 .NET / Node 后端，输出全部候选
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"react\":\"^18.0.0\"}}");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.False(result!.Converged);
        Assert.Contains("backend", result.Unconfirmed);
        Assert.Equal("web", result.Confirmed["form"]);
        Assert.Equal("react", result.Confirmed["frontend"]);
        // 候选包含纯前端组合（含 AI 变体）后，「无后端」才能作为补答选项出现；
        // 分离组合另含部署拓扑变体（单容器 / 非容器化）
        Assert.Equal(18, result.Candidates.Count);
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNet-layered-ai");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactOnly");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactOnly-ai");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNet");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNetSingle");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkPython");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNet-ai");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "nextFullstack");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkdotNet-single-container");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactLinkPython-none");
    }

    [Fact]
    public void Detect_BareAngularSpa_RecommendsAngularOnly()
    {
        // 只有 package.json @angular/core 依赖：Angular SPA 无独立后端组合唯一收敛
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"@angular/core\":\"^19.0.0\"},\"devDependencies\":{\"@angular/cli\":\"^19.0.0\"}}");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.True(result!.Converged);
        Assert.Equal("angularOnly", result.SampleProfileId);
        Assert.Equal("angular", result.Confirmed["frontend"]);
        Assert.Equal("web", result.Confirmed["form"]);
        Assert.Contains(result.Reasons, reason => reason.Contains("@angular/core"));
    }

    [Fact]
    public void Detect_AngularSpaWithDotnetBackend_FormWebNotBackendOnly()
    {
        // Angular 前端伴随 .NET Web 工程：hasJsFrontend 命中 angular → form=web，
        // 不得误判为纯后端；该跨族组合暂无专属样例，按最接近样例给出并附说明
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"@angular/core\":\"^19.0.0\"}}");
        File.WriteAllText(
            Path.Combine(_root, "Api.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("web", result!.Confirmed["form"]);
        Assert.Equal("angular", result.Confirmed["frontend"]);
        Assert.Equal("dotnet", result.Confirmed["backend"]);
    }

    [Fact]
    public void Detect_ElectronReactWithoutDotnet_RecommendsReactElectron()
    {
        // 纯 Electron + React（无 .NET 工程）：backend=none 证据来自「未伴随 .NET 工程」，
        // 直接收敛到 reactElectron，不再就近推荐 Electron + .NET 变体
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"react\":\"^18.0.0\"},\"devDependencies\":{\"electron\":\"^33.0.0\"}}");
        File.WriteAllText(Path.Combine(_root, "electron.vite.config.ts"), "export default {}");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.True(result!.Converged);
        Assert.Equal("reactElectron", result.SampleProfileId);
        Assert.Equal("none", result.Confirmed["backend"]);
        Assert.Contains(result.Reasons, reason => reason.Contains("主进程"));
    }

    [Fact]
    public void Detect_ElectronVueWithoutDotnet_RecommendsVueElectron()
    {
        // 纯 Electron + Vue（无 .NET 工程）：与 React 变体对称
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"dependencies\":{\"vue\":\"^3.5.0\"},\"devDependencies\":{\"electron\":\"^33.0.0\"}}");
        File.WriteAllText(Path.Combine(_root, "electron-builder.yml"), "appId: demo");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.True(result!.Converged);
        Assert.Equal("vueElectron", result.SampleProfileId);
        Assert.Equal("none", result.Confirmed["backend"]);
        Assert.Equal("vue", result.BuildSampleAnswers()["frontend"]);
    }

    [Fact]
    public void Detect_ElectronWithoutRenderer_FrontendStaysUnconfirmedAmongPureVariants()
    {
        // 纯 Electron 但识别不出渲染层框架（无 react/vue 依赖）：
        // frontend 必须保持未确认，输出两个纯 Electron 变体候选，不得默认 React
        File.WriteAllText(
            Path.Combine(_root, "package.json"),
            "{\"devDependencies\":{\"electron\":\"^33.0.0\"}}");
        File.WriteAllText(Path.Combine(_root, "electron.vite.config.ts"), "export default {}");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.False(result!.Converged);
        Assert.Null(result.SampleProfileId);
        Assert.Contains("frontend", result.Unconfirmed);
        Assert.Equal("desktop", result.Confirmed["form"]);
        Assert.Equal("electron", result.Confirmed["shell"]);
        Assert.Equal("none", result.Confirmed["backend"]);
        Assert.Equal(2, result.Candidates.Count);
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "reactElectron");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "vueElectron");
    }

    [Fact]
    public void Detect_AvaloniaAppWithWebTestApi_RecommendsAvaloniaExe()
    {
        // ApixPress 真实布局：src 下 Avalonia 主工程 + Core，tools 下 Sdk.Web 测试 API。
        // 测试 API 属辅助工程，不得用 form=backend-only 与桌面形态打擂台，
        // 否则候选只剩通配的通用 Profile，推荐会收敛到「通用项目」
        File.WriteAllText(Path.Combine(_root, "ApixPress.slnx"), "");
        Directory.CreateDirectory(Path.Combine(_root, "src", "ApixPress.App"));
        Directory.CreateDirectory(Path.Combine(_root, "src", "ApixPress.Core"));
        Directory.CreateDirectory(Path.Combine(_root, "tools", "ApixPress.TestApi"));
        File.WriteAllText(
            Path.Combine(_root, "src", "ApixPress.App", "ApixPress.App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>WinExe</OutputType></PropertyGroup><ItemGroup><PackageReference Include=\"Avalonia\" Version=\"12.1.2\" /></ItemGroup></Project>");
        File.WriteAllText(
            Path.Combine(_root, "src", "ApixPress.Core", "ApixPress.Core.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"></Project>");
        File.WriteAllText(
            Path.Combine(_root, "tools", "ApixPress.TestApi", "ApixPress.TestApi.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.True(result!.Converged);
        Assert.Equal("avaloniaExe", result.SampleProfileId);
        Assert.Equal("desktop", result.Confirmed["form"]);
        Assert.Equal("avalonia", result.Confirmed["frontend"]);
        Assert.DoesNotContain(result.Notes, note => note.Contains("证据冲突"));
    }

    [Fact]
    public void Detect_WpfAppWithWebTestApi_RecommendsWpfExe()
    {
        // 与 Avalonia 场景对称：WPF 方案携带 Sdk.Web 测试 API 时同样收敛到桌面 Profile
        Directory.CreateDirectory(Path.Combine(_root, "src"));
        Directory.CreateDirectory(Path.Combine(_root, "tools"));
        File.WriteAllText(
            Path.Combine(_root, "src", "Demo.App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><UseWPF>true</UseWPF></PropertyGroup></Project>");
        File.WriteAllText(
            Path.Combine(_root, "tools", "Demo.TestApi.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.True(result!.Converged);
        Assert.Equal("wpfExe", result.SampleProfileId);
        Assert.DoesNotContain(result.Notes, note => note.Contains("证据冲突"));
    }

    [Fact]
    public void Detect_EmptyDirectory_ReturnsNull()
    {
        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.Null(result);
    }

    [Fact]
    public void Detect_CandidatesComeFromCompatibilityCases_WithCaseLabels()
    {
        // 组件口径：候选来源是兼容样例（结构上不再存在 Profile traits），
        // 标签取自样例携带的展示元数据
        File.WriteAllText(
            Path.Combine(_root, "Demo.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><UseWPF>true</UseWPF></PropertyGroup></Project>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.True(result!.Converged);
        Assert.Equal("wpfExe", result.SampleProfileId);
        Assert.Equal("desktop", result.Confirmed["form"]);
        Assert.Equal("wpf", result.Confirmed["frontend"]);
        var caseItem = _manifest.CompatibilityCases.Single(item => item.Profile == "wpfExe");
        Assert.Equal(caseItem.Label, result.SampleLabel);
    }

    [Fact]
    public void Detect_DeepNestedSolution_FindsCsprojBeyondDepthTwo()
    {
        // 嵌套解决方案布局（<方案>/<src>/<项目>/<项目>.csproj 在深度 3）：
        // 检测扫描深度不足时 csproj 探不到，首次与二次使用都会误判（ConvertToMoney 实测反馈）
        Directory.CreateDirectory(Path.Combine(_root, "CinemaHub", "src", "CinemaHub.Web", "Components"));
        File.WriteAllText(
            Path.Combine(_root, "CinemaHub", "CinemaHub.slnx"),
            "<Solution></Solution>");
        File.WriteAllText(
            Path.Combine(_root, "CinemaHub", "src", "CinemaHub.Web", "CinemaHub.Web.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"></Project>");
        File.WriteAllText(
            Path.Combine(_root, "CinemaHub", "src", "CinemaHub.Web", "Components", "App.razor"),
            "<div></div>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        // 深度 3 的 csproj / razor 已扫到，flavor 证据收敛为 webapp；
        // AI 能力无文件证据，no / yes 两候选保留待确认（不再收敛到单一样例）
        Assert.False(result!.Converged);
        Assert.Equal("webapp", result.Confirmed["blazor-flavor"]);
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "dotnetBlazorWebApp");
        Assert.Contains(result.Candidates, candidate => candidate.SampleProfileId == "dotnetBlazorWebApp-ai");
    }

    [Fact]
    public void Detect_PackageLibraryRepo_RecommendsDotnetNugetLibrary()
    {
        // 打包类库工程多于 Web 宿主工程：形态收敛为类库 / 包仓库，示例宿主不再声明 form 证据
        Directory.CreateDirectory(Path.Combine(_root, "src", "Shared"));
        foreach (var name in new[] { "Common.Core", "Common.Json" })
        {
            File.WriteAllText(
                Path.Combine(_root, "src", "Shared", name + ".csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><PackageId>"
                + name + "</PackageId><Version>1.0.0</Version></PropertyGroup></Project>");
        }

        Directory.CreateDirectory(Path.Combine(_root, "src", "Services", "DemoHost"));
        File.WriteAllText(
            Path.Combine(_root, "src", "Services", "DemoHost", "DemoHost.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"></Project>");
        File.WriteAllText(Path.Combine(_root, "PackPackages.slnx"), "<Solution></Solution>");

        var result = new ProjectDetector(_manifest).Detect(_root);

        Assert.NotNull(result);
        Assert.Equal("dotnet-nuget-library", result!.SampleProfileId);
        Assert.Contains(result.Reasons, reason => reason.Contains("NuGet 打包"));
    }
}
