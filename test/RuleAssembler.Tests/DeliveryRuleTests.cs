namespace RuleAssembler.Tests;

// 只依赖生成规则，避免让可选的操作手册成为验收前提。
public sealed class DeliveryRuleTests
{
    private static Dictionary<string, string> Render(string profile, params string[] disabled)
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var sample = manifest.CompatibilityCases.Single(c => c.Profile == profile);
        var plan = new CompositionPlanner(manifest).Plan(new Selection
        {
            Dimensions = new(sample.Selection, StringComparer.Ordinal)
        });
        var features = FeatureSelection.Defaults(manifest, plan);
        features.ExceptWith(disabled);
        return new RuleRenderer(resources).Plan(manifest, plan, features)
            .ToDictionary(file => file.Output, file => file.Content);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-single-container")]
    [InlineData("-none")]
    public void AI能力不决定工程边界(string suffix)
    {
        var single = Render("reactLinkdotNet-ai" + suffix);
        var layered = Render("reactLinkdotNet-layered-ai" + suffix);
        Assert.Equal(single.Keys.Order(), layered.Keys.Order());
        Assert.Equal(single["ai-AGENTS.md"], layered["ai-AGENTS.md"]);
        foreach (var name in new[] { "AGENTS.md", "backend-AGENTS.md" })
        {
            Assert.Contains("单项目整洁架构", single[name]);
            Assert.Contains("多项目整洁架构", layered[name]);
            Assert.DoesNotContain("单项目", layered[name]);
        }
        Assert.Contains("禁止循环引用", layered["backend-AGENTS.md"]);
        Assert.DoesNotContain("方案 A", layered["backend-AGENTS.md"]);
        Assert.Contains("只改文案", layered["collaboration-AGENTS.md"]);
        Assert.Contains("等效浏览器自动化", layered["frontend-AGENTS.md"]);
        Assert.Contains("BLOCKED", layered["frontend-AGENTS.md"]);
    }

    [Theory]
    [InlineData("reactLinkdotNet")]
    [InlineData("reactWailsExe")]
    [InlineData("vueElectronDotNet")]
    [InlineData("angularOnly")]
    public void 关闭可选能力仍须确认原型并限制提交范围(string profile)
    {
        var files = Render(profile, "doc", "infra", "design-system");
        var root = files["AGENTS.md"];
        Assert.Contains("| 分工 | 用户确认 |", root);
        Assert.Contains("仅免需求与设计文档", root);
        Assert.Contains("按阶段 0 回补", root);
        Assert.Contains("须先获明确确认", root);
        Assert.Contains("逐文件逐差异", root);
        Assert.Contains("仅明确授权才推送", root);
        Assert.DoesNotContain("出方案前先读上表基础设施规则", root);
        Assert.DoesNotContain("design-system.yaml", root);
        var frontend = files["frontend-AGENTS.md"];
        if (profile == "reactWailsExe")
            Assert.Contains("必须进行手动 smoke test", frontend);
        Assert.Contains("少于 10 行且不影响逻辑", frontend);
        Assert.Contains("类型检查不能替代 smoke test", frontend);
        Assert.Contains("关键状态、布局和核心交互未回退", frontend);
    }

    [Theory]
    [InlineData("reactLinkdotNet", false)]
    [InlineData("reactLinkdotNet-single-container", true)]
    [InlineData("reactLinkdotNet-ai-single-container", true)]
    [InlineData("vueLinkPython-single-container", true)]
    public void 容器规则在有无设计系统时都可独立执行(string profile, bool single)
    {
        foreach (var design in new[] { true, false })
        {
            var files = design ? Render(profile) : Render(profile, "design-system");
            Assert.Contains("出方案前先读上表基础设施规则", files["AGENTS.md"]);
            var infra = files["infra-AGENTS.md"];
            Assert.Equal(design, infra.Contains("meta.tech_stack"));
            Assert.Equal(design, infra.Contains("design-system.yaml"));
            Assert.Contains("交叉核对 Dockerfile", infra);
            Assert.Contains("修改既有部署配置先获明确确认", infra);
            Assert.Contains("不得直接停止未知进程", infra);
            Assert.Contains("关键服务可用", infra);
            Assert.Contains("回滚窗口", infra);
            Assert.Contains("Dockerfile.arm64v8", infra);
            Assert.Equal(single, infra.Contains("## 单容器装配规则"));
            if (!single) continue;
            Assert.Contains("同源相对路径", infra);
            Assert.Contains("使用空基址", infra);
            Assert.Contains("不建独立前端镜像", infra);
            Assert.Contains("后端唯一端口", infra);
            Assert.Equal(design, infra.Contains("backend_container"));
        }
    }

    [Theory]
    [InlineData("reactLinkdotNet-none")]
    [InlineData("reactLinkdotNet-ai-none")]
    [InlineData("vueLinkPython-none")]
    public void 主机部署无需容器验证(string profile)
    {
        var infra = Render(profile, "design-system")["infra-AGENTS.md"];
        Assert.Contains("不生成 `Dockerfile`", infra);
        Assert.Contains(".env.example", infra);
        Assert.Contains("构建并启动验证", infra);
        Assert.DoesNotContain("meta.tech_stack", infra);
        Assert.DoesNotContain("## Docker 规则", infra);
        Assert.DoesNotContain("## 单容器装配规则", infra);
    }

    [Theory]
    [InlineData("reactLinkdotNet-layered-ai-single-container")]
    [InlineData("vueLinkPython-none")]
    [InlineData("nextFullstack")]
    [InlineData("dotnet-layered")]
    public void 关键验证在不同后端和部署方式下均可执行(string profile)
    {
        var files = Render(profile, "design-system");
        var backend = files["backend-AGENTS.md"];
        Assert.Contains("真实请求管道", backend);
        Assert.Contains("无意外写入", backend);
        Assert.Contains("并发执行并核对最终状态", backend);
        Assert.Contains("不能只测健康检查", files["infra-AGENTS.md"]);
    }

    [Fact]
    public void 后端仍需隔离输出和对照失败基线()
    {
        var backend = Render("dotnet-layered")["backend-AGENTS.md"];
        Assert.Contains("dotnet vstest", backend);
        Assert.Contains("不改 `BaseIntermediateOutputPath`", backend);
        Assert.Contains("先停构建并诊断", backend);
        Assert.Contains("冒烟后还原备份", backend);
        Assert.Contains("基线工作区复跑同一完整集合", backend);
        Assert.Contains("不豁免测试", backend);
        var python = Render("python")["infra-AGENTS.md"];
        Assert.Contains("non-root", python);
        Assert.Contains("--no-install-project", python);
        Assert.Contains("healthcheck", python);
        Assert.Contains("镜像构建与容器化启动验证", python);
    }

    [Theory]
    [InlineData("reactElectron", "Electron ABI")]
    [InlineData("vueElectronDotNet", ".NET sidecar")]
    [InlineData("vueTauri", "Rust / Tauri")]
    public void 桌面签名回滚和特定运行时验证均保留(string profile, string runtime)
    {
        var infra = Render(profile)["infra-AGENTS.md"];
        Assert.Contains("签名流程和回滚策略", infra);
        Assert.Contains("本地开发构建、CI 构建和正式签名发布", infra);
        Assert.Contains("更新元数据、安装包和版本号必须一致", infra);
        Assert.Contains("发布前至少验证一次最终运行产物", infra);
        Assert.Contains(runtime, infra);
    }

    [Theory]
    [InlineData("avaloniaExe", "ViewModel / Service")]
    [InlineData("awauiExe", "Store / Service")]
    public void 共享数据层模板保留各自职责边界(string profile, string boundary)
    {
        var files = Render(profile);
        var infra = files["infrastructure-AGENTS.md"];
        Assert.Contains(boundary, infra);
        // 共用章节只在首个文件展开，其他文件必须能导航到该处。
        var source = Assert.Single(files, f => f.Value.Contains("从空环境到可运行状态"));
        if (source.Key != "infrastructure-AGENTS.md")
            Assert.Contains($"「仓储与数据验证」已在 `{source.Key}` 展开", infra);
        Assert.Contains("影响范围、备份方式和恢复方案", infra);
        Assert.Contains("回滚窗口", infra);
        Assert.Contains("核心访问链路", infra);
    }
}
