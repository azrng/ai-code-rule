using System.Text;

namespace RuleAssembler.Tests;

public sealed class TechnicalRuleTests
{
    // 只渲染规则，不依赖已导入技能或外部项目文件。
    private static Dictionary<string, string> Render(string profile, bool doc = true, bool design = true)
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var sample = manifest.CompatibilityCases.Single(c => c.Profile == profile);
        var plan = new CompositionPlanner(manifest).Plan(new Selection
        {
            Dimensions = new(sample.Selection, StringComparer.Ordinal)
        });
        var features = FeatureSelection.Defaults(manifest, plan);
        if (!doc) features.Remove("doc");
        if (!design) features.Remove("design-system");
        return new RuleRenderer(resources).Plan(manifest, plan, features)
            .ToDictionary(file => file.Output, file => file.Content);
    }

    [Theory]
    [InlineData("dotnet-layered")]
    [InlineData("dotnet-core-single")]
    [InlineData("reactLinkdotNet")]
    [InlineData("vueLinkdotNetSingle")]
    [InlineData("dotnetBlazor")]
    [InlineData("reactLinkdotNet-ai")]
    public void 关闭文档仍约束迁移且保留各栈选型(string profile)
    {
        var files = Render(profile, doc: false);
        Assert.DoesNotContain("doc-AGENTS.md", files.Keys);
        var backend = files["backend-AGENTS.md"];
        Assert.Contains("不得放在 `wwwroot/` 或任何静态服务根下", backend);
        Assert.Contains("CopyToOutputDirectory=\"PreserveNewest\" CopyToPublishDirectory=\"PreserveNewest\"", backend);
        Assert.Contains("ContentRootPath", backend);
        Assert.Contains("VersionPrefix = string.Empty", backend);
        Assert.Contains("AddSqlMigrationService(...).AddAutoMigration()", backend);
        Assert.Contains("已应用脚本不可改", backend);
        Assert.Contains("创建版本日志表前", backend);
        Assert.Contains("基线脚本建基表", backend);
        Assert.Contains("全新空库真实启动", backend);

        if (profile == "reactLinkdotNet-ai")
        {
            Assert.Contains("SQLite（默认）及其他场景优先用 EF Core Migrations", backend);
            Assert.Contains("同一数据库的同一变更只走一种", backend);
            Assert.DoesNotContain("不使用 EF Core Code-First Migrations", backend);
        }
        else if (profile == "dotnetBlazor")
        {
            Assert.Contains("数据库迁移规则（可选）", backend);
            Assert.Contains("Web/MigrationSql/", backend);
        }
        else
        {
            Assert.Contains("即使暂无实体或业务 SQL 也不得延后", backend);
            Assert.Contains("仅用户明确单实例且不扩副本可省", backend);
            Assert.Contains("AddRedisLockProvider", backend);
            Assert.Contains("AddDbLockProvider", backend);
            Assert.Contains("返回 null 必须 `?? throw`", backend);
            Assert.Contains("锁有效期须覆盖长脚本", backend);
            Assert.Contains("禁止在读事务中做外部调用", backend);
            Assert.Contains("EnableRetry = false", backend);
        }
    }

    [Theory]
    [InlineData("python")]
    [InlineData("vueLinkPython")]
    public void Python保留可选数据库与迁移验收(string profile)
    {
        var backend = Render(profile)["backend-AGENTS.md"];
        Assert.Contains("仅需数据库时", backend);
        Assert.Contains("AsyncSession", backend);
        Assert.Contains("Alembic", backend);
        Assert.Contains("自动生成后必须检查并确认", backend);
        Assert.Contains("**upgrade** 和 **downgrade**", backend);
        Assert.Contains("生产环境执行迁移前必须备份数据库", backend);
        Assert.DoesNotContain("Azrng.SqlMigration", backend);
    }

    [Theory]
    [InlineData("angularOnly", "frontend-AGENTS.md")]
    [InlineData("dotnetWorker", "application-AGENTS.md")]
    [InlineData("python", "backend-AGENTS.md")]
    [InlineData("wpfExe", "ui-AGENTS.md")]
    public void 工程结构不再建议创建旧版单文件文档(string profile, string file)
    {
        var rule = Render(profile)[file];
        Assert.Contains("doc/index.md", rule);
        Assert.DoesNotContain("requirement.md", rule);
        Assert.DoesNotContain("设计文档.md", rule);
        Assert.DoesNotContain("doc/index.md", Render(profile, doc: false)[file]);
    }

    [Theory]
    [InlineData("azrng-efcore")]
    [InlineData("onion-architecture")]
    public void 内置迁移示例不将脚本放入静态目录(string id)
    {
        var store = new SkillsStore();
        var files = store.ReadFiles(store.Find(id)!);
        var markdown = string.Join("\n", files.Where(f => f.RelativePath.EndsWith(".md", StringComparison.Ordinal))
            .Select(f => Encoding.UTF8.GetString(f.Content)));
        Assert.Contains("Service/MigrationSql/", markdown);
        Assert.Contains("CopyToPublishDirectory", markdown);
        Assert.DoesNotMatch("""(?i)wwwroot(?:[/\\]|"\s*,\s*")MigrationSql""", markdown);
    }

    [Theory]
    [InlineData("dotnet-layered", false)]
    [InlineData("reactLinkdotNet", true)]
    [InlineData("mauiMobile", true)]
    public void 文档审批与契约落地不依赖设计系统(string profile, bool ui)
    {
        var doc = Render(profile, design: false)["doc-AGENTS.md"];
        Assert.Contains("禁止自行批准", doc);
        Assert.Contains("需求、设计和新增契约草案全部 `approved` 才能进入阶段 1", doc);
        Assert.Contains("重新确认后再批准", doc);
        Assert.Contains("超过约 300 行", doc);
        Assert.Contains("禁止事后补录", doc);
        Assert.Contains("草案立即转 `superseded`", doc);
        Assert.Contains("先回到契约变更流程", doc);
        Assert.Equal(ui, doc.Contains("同时检查行数和章节归属"));
        Assert.Equal(ui, doc.Contains("doc/design/prototype/"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 各前端栈保留独立的路由状态和请求约束(bool design)
    {
        var react = Render("reactLinkdotNet", design: design)["frontend-AGENTS.md"];
        var vue = Render("vueLinkdotNet", design: design)["frontend-AGENTS.md"];
        var angular = Render("angularOnly", design: design)["frontend-AGENTS.md"];
        Assert.Contains("锁定版本不支持则沿用旧写法", react);
        Assert.Contains("immer", react);
        Assert.Contains("禁止组件直接改 state", vue);
        Assert.Contains("src/router/index.ts", vue);
        Assert.Contains("禁止组件直注 `HttpClient`", angular);
        Assert.Contains("存量 ≤ 18", angular);
        Assert.Contains("takeUntilDestroyed", angular);
        foreach (var text in new[] { react, vue, angular })
        {
            Assert.Contains("前端用 `string`", text);
            Assert.Contains("`not-found`、`no-permission`", text);
        }
        foreach (var text in new[] { react, vue })
        {
            Assert.Contains("禁止组件直调后端", text);
            Assert.Contains(design ? "变量来自 `design-system.yaml`" : "变量来自项目现有主题与样式资源", text);
            Assert.Contains("新增文件仍移动优先", text);
        }
    }
}
