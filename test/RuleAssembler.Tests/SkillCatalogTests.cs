namespace RuleAssembler.Tests;

// 技能目录测试：manifest.Skills 的推荐预选（when 命中语义）与分组构建（组序 / 兜底组）。
// 装载真实 manifest + 内嵌技能资源，顺带钉住「登记 ID 必须与可发现技能一致」的仓库不变量
public sealed class SkillCatalogTests
{
    private static Manifest LoadManifest()
    {
        return new ManifestLoader(new ResourceStore()).Load();
    }

    private static List<SkillInfo> DiscoverSkills()
    {
        return new SkillsStore().Discover().ToList();
    }

    private static Selection SelectionOf(params (string trait, string value)[] dims)
    {
        var selection = new Selection();
        foreach (var (trait, value) in dims)
            selection.Dimensions[trait] = value;
        return selection;
    }

    private static List<string> RecommendedIds(Manifest manifest, Selection selection)
    {
        var skills = DiscoverSkills();
        return SkillCatalog.Recommend(manifest, selection, skills)
            .Select(index => skills[index].Id)
            .ToList();
    }

    [Fact]
    public void 导入与管理均展示内置技能的中文简介并可按中文搜索()
    {
        var manifest = LoadManifest();
        var skills = DiscoverSkills();
        foreach (var sync in new[] { false, true })
        {
            var picker = SkillPicker.Create("技能", manifest, skills, [], [], sync);
            Assert.All(picker.Choices, choice => Assert.Matches("[一-鿿]", choice.Desc));
            picker.Search = "碰撞检测";
            var visible = picker.Visible().SelectMany(group => group.SkillIndices);
            Assert.Contains(visible, index => skills[index].Id == "phaser-arcade-physics");
        }
    }

    [Fact]
    public void 专项技能按框架和任务范围预选()
    {
        var manifest = LoadManifest();
        List<string> Pick(string form, string frontend, string backend = "none", string ai = "no")
            => RecommendedIds(manifest, SelectionOf(("form", form), ("frontend", frontend),
                ("backend", backend), ("ai-capability", ai)));

        var web = Pick("web", "react", "dotnet", "yes");
        Assert.Contains("vercel-react-best-practices", web);
        Assert.Contains("prompt-engineering", web);
        Assert.DoesNotContain("vue-best-practices", web);
        Assert.DoesNotContain("vue-testing-best-practices", web);
        Assert.DoesNotContain("vercel-react-best-practices", Pick("game", "react"));
        var vue = Pick("web", "vue", "python");
        Assert.Contains("vue-best-practices", vue);
        Assert.Contains("vue-testing-best-practices", vue);
        Assert.DoesNotContain("prompt-engineering", vue);
        Assert.DoesNotContain("vercel-react-best-practices", vue);
        Assert.Contains("winforms-expert", Pick("desktop", "winforms"));
        Assert.DoesNotContain("winforms-expert", Pick("desktop", "wpf"));

        // 向导不能判断实际数据库、性能任务和配图需求，保持手选。
        foreach (var id in new[] { "optimizing-ef-core-queries", "analyzing-dotnet-performance",
                     "supabase-postgres-best-practices", "baoyu-cover-image", "baoyu-article-illustrator",
                     "baoyu-infographic", "baoyu-markdown-to-html" })
            Assert.Empty(manifest.Skills.Single(skill => skill.Id == id).When ?? []);
    }

    [Fact]
    public void 无上下文时不做任何推荐()
    {
        var manifest = LoadManifest();
        var skills = DiscoverSkills();

        var recommended = SkillCatalog.Recommend(manifest, selection: null, skills: skills);

        Assert.Empty(recommended);
    }

    [Fact]
    public void dotnet_后端组合预选后端与测试技能且不含前端技能()
    {
        var manifest = LoadManifest();
        var recommended = RecommendedIds(manifest, SelectionOf(
            ("form", "backend-only"),
            ("backend", "dotnet"),
            ("frontend", "none"),
            ("arch-style", "layered")));

        Assert.Contains("aspnet-core", recommended);
        Assert.Contains("dotnet-best-practices", recommended);
        Assert.Contains("onion-architecture", recommended);
        Assert.Contains("run-tests", recommended);
        Assert.DoesNotContain(recommended, id => id == "maf"); // 未开启 ai-capability 时 maf 不推荐
    }

    [Fact]
    public void maf_仅在_ai_能力开启时推荐()
    {
        var manifest = LoadManifest();
        var withoutAi = RecommendedIds(manifest, SelectionOf(
            ("form", "web"), ("backend", "dotnet"), ("frontend", "react"), ("ai-capability", "no")));
        var withAi = RecommendedIds(manifest, SelectionOf(
            ("form", "web"), ("backend", "dotnet"), ("frontend", "react"), ("ai-capability", "yes")));

        Assert.DoesNotContain(withoutAi, id => id == "maf");
        Assert.Contains(withAi, id => id == "maf");
    }

    [Fact]
    public void 前端组合按形态预选前端技能()
    {
        var manifest = LoadManifest();
        var recommended = RecommendedIds(manifest, SelectionOf(
            ("form", "web"), ("backend", "none"), ("frontend", "vue")));

        Assert.Contains("frontend-design", recommended);
        Assert.Contains("webapp-testing", recommended); // frontend 任一命中：react / vue
        Assert.DoesNotContain(recommended, id => id == "aspnet-core");
        Assert.DoesNotContain(recommended, id => id == "flutter-implementation");
    }

    [Theory]
    [InlineData("web")]
    [InlineData("desktop")]
    [InlineData("static")]
    public void hallmark_可手动选择但不按形态预选(string form)
    {
        var manifest = LoadManifest();
        var skills = DiscoverSkills();
        var recommended = SkillCatalog.Recommend(manifest, SelectionOf(("form", form)), skills);
        var group = SkillCatalog.BuildGroups(manifest, skills).Single(item => item.Title == "前端 / UI");
        var hallmarkIndex = skills.FindIndex(skill => skill.Id == "hallmark");

        Assert.True(hallmarkIndex >= 0);
        Assert.Contains(hallmarkIndex, group.SkillIndices);
        Assert.DoesNotContain(hallmarkIndex, recommended);
    }

    [Fact]
    public void angular_组合预选前端设计与webapp测试技能()
    {
        // Angular 纯前端组合：webapp-testing 的 when 覆盖 frontend=angular，frontend-design 按形态预选；
        // blazor 专属技能不随 angular 组合预选
        var manifest = LoadManifest();
        var recommended = RecommendedIds(manifest, SelectionOf(
            ("form", "web"), ("backend", "none"), ("frontend", "angular")));

        Assert.Contains("frontend-design", recommended);
        Assert.Contains("webapp-testing", recommended);
        Assert.DoesNotContain(recommended, id => id == "mudblazor");
        Assert.DoesNotContain(recommended, id => id == "browser-walkthrough");
    }

    [Fact]
    public void blazor_组合仅预选mudblazor不预选bootstrapblazor()
    {
        // 用户反馈：Blazor 组合默认只推荐 MudBlazor，bootstrap-blazor 未登记 when 恒不预选、仅分组展示供手动勾选
        var manifest = LoadManifest();
        var recommended = RecommendedIds(manifest, SelectionOf(
            ("form", "web"), ("backend", "dotnet"), ("frontend", "blazor")));

        Assert.Contains("mudblazor", recommended);
        Assert.DoesNotContain(recommended, id => id == "bootstrap-blazor");
    }

    [Fact]
    public void awaui_组合预选awaui技能且其他桌面组合不预选()
    {
        // awaui 技能按 frontend=awaui 预选（登记 when 与 avalonia / wpf 同款）；
        // avalonia 组合预选 avalonia 技能，两组合互不串预选
        var manifest = LoadManifest();
        var recommended = RecommendedIds(manifest, SelectionOf(
            ("form", "desktop"), ("backend", "none"), ("frontend", "awaui")));
        var avaloniaRecommended = RecommendedIds(manifest, SelectionOf(
            ("form", "desktop"), ("backend", "none"), ("frontend", "avalonia")));

        Assert.Contains("awaui", recommended);
        Assert.DoesNotContain(recommended, id => id == "avalonia");
        Assert.Contains("avalonia", avaloniaRecommended);
        Assert.DoesNotContain(avaloniaRecommended, id => id == "awaui");
    }

    [Fact]
    public void 条件取值是任一命中_维度缺失视为证据不足()
    {
        var definition = new SkillDefinition
        {
            Id = "demo",
            When =
            [
                new Dictionary<string, List<string>> { ["backend"] = ["dotnet", "go"] },
            ],
        };

        Assert.True(SkillCatalog.Matches(definition, new Dictionary<string, string> { ["backend"] = "go" }));
        Assert.False(SkillCatalog.Matches(definition, new Dictionary<string, string> { ["backend"] = "python" }));
        Assert.False(SkillCatalog.Matches(definition, new Dictionary<string, string> { ["frontend"] = "go" }));
    }

    [Fact]
    public void 软件项目预选需求探索且实证调研保持按需()
    {
        var manifest = LoadManifest();
        foreach (var sample in manifest.CompatibilityCases)
        {
            var form = sample.Selection["form"];
            var ids = RecommendedIds(manifest, SelectionOf(("form", form)));
            var software = form is not ("video" or "fiction" or "education" or "wechat" or "xiaohongshu-comic");
            Assert.Equal(software, ids.Contains("brainstorming"));
            Assert.Equal(form == "wechat", ids.Contains("writer"));
            Assert.DoesNotContain("empirical-research", ids);
        }
    }

    [Fact]
    public void 通用工具类技能不参与预选()
    {
        // 用户反馈：天气 / 新闻 / 总结等通用技能不该默认勾上——manifest 未登记 when 的技能恒不预选
        var manifest = LoadManifest();
        var recommended = RecommendedIds(manifest, SelectionOf(
            ("form", "web"),
            ("backend", "dotnet"),
            ("frontend", "react"),
            ("shell", "none"),
            ("arch-style", "single")));

        Assert.DoesNotContain(DiscoverSkills(), skill => skill.Id == "weather-advisor");
        Assert.DoesNotContain(recommended, id => id == "news-summary");
        Assert.DoesNotContain(recommended, id => id == "summarize");
        Assert.DoesNotContain(recommended, id => id == "github");
        Assert.DoesNotContain(recommended, id => id == "web-access");
    }


    [Theory]
    [InlineData("web", "react", true, true)]
    [InlineData("web", "vue", true, false)]
    [InlineData("web", "blazor", true, false)]
    [InlineData("static", "html", true, false)]
    [InlineData("desktop", "react", true, false)]
    [InlineData("desktop", "wpf", false, false)]
    [InlineData("mobile", "maui", true, false)]
    [InlineData("mobile", "flutter", true, false)]
    [InlineData("game", "react", false, false)]
    public void 前端设计推荐按使用场景区分(string form, string frontend, bool apple, bool sleek)
    {
        var ids = RecommendedIds(LoadManifest(), SelectionOf(("form", form), ("frontend", frontend)));
        Assert.Equal(apple, ids.Contains("apple-design"));
        Assert.Equal(sleek, ids.Contains("design-mobile-apps"));
        Assert.Equal(form != "game", ids.Contains("grill-me"));
        Assert.DoesNotContain("ui-design-review", ids);
        Assert.DoesNotContain("hallmark", ids);
    }

    [Theory]
    [InlineData("library")]
    [InlineData("daemon")]
    [InlineData("mobile")]
    public void 类库后台任务和移动端不因使用Dotnet预选Web与数据访问(string form)
    {
        var ids = RecommendedIds(LoadManifest(), SelectionOf(("form", form), ("backend", "dotnet")));
        Assert.DoesNotContain("aspnet-core", ids);
        Assert.DoesNotContain("azrng-efcore", ids);
        Assert.Contains("grill-me", ids);
        Assert.Contains("run-tests", ids);
    }

    [Fact]
    public void 多组条件任一组命中即可_条件缺省恒不推荐()
    {
        var multiGroup = new SkillDefinition
        {
            Id = "demo",
            When =
            [
                new Dictionary<string, List<string>> { ["backend"] = ["dotnet"] },
                new Dictionary<string, List<string>> { ["frontend"] = ["avalonia"] },
            ],
        };
        var unconditioned = new SkillDefinition { Id = "demo", When = null };

        Assert.True(SkillCatalog.Matches(multiGroup, new Dictionary<string, string> { ["frontend"] = "avalonia" }));
        Assert.True(SkillCatalog.Matches(multiGroup, new Dictionary<string, string> { ["backend"] = "dotnet" }));
        Assert.False(SkillCatalog.Matches(multiGroup, new Dictionary<string, string> { ["backend"] = "python" }));
        // when 缺省 = 恒不预选，仅分组展示（通用工具类技能不默认勾选）
        Assert.False(SkillCatalog.Matches(unconditioned, new Dictionary<string, string>()));
    }

    [Fact]
    public void 分组按声明顺序构建且每个技能恰好归属一组()
    {
        var manifest = LoadManifest();
        var skills = DiscoverSkills();

        var groups = SkillCatalog.BuildGroups(manifest, skills).ToList();

        Assert.Equal(manifest.Skills.Select(def => def.Group).Distinct().Count(), groups.Count);
        var grouped = groups.SelectMany(group => group.SkillIndices).OrderBy(index => index).ToList();
        Assert.Equal(Enumerable.Range(0, skills.Count), grouped);
        Assert.DoesNotContain(groups, group => group.Title == SkillCatalog.FallbackGroup);
    }

    [Fact]
    public void 未登记技能兜底到其他组()
    {
        var manifest = LoadManifest();
        var skills = DiscoverSkills();
        skills.Add(new SkillInfo("orphan-skill", "orphan", "未登记技能", 1));

        var groups = SkillCatalog.BuildGroups(manifest, skills).ToList();

        var fallback = groups.Single(group => group.Title == SkillCatalog.FallbackGroup);
        var orphan = Assert.Single(fallback.SkillIndices);
        Assert.Equal("orphan-skill", skills[orphan].Id);
    }

    [Fact]
    public void 登记的技能ID必须与可发现技能一致()
    {
        var manifest = LoadManifest();
        var discovered = DiscoverSkills().Select(skill => skill.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.NotEmpty(manifest.Skills);
        Assert.All(manifest.Skills, def => Assert.Contains(def.Id, discovered));
    }
}
