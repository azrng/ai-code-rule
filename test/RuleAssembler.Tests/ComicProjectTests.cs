using System.Text.Json;

namespace RuleAssembler.Tests;

public sealed class ComicProjectTests
{
    [Fact]
    public void 漫画形态能选择并生成独立规则()
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var selection = new Selection();
        selection.Dimensions["form"] = "xiaohongshu-comic";
        Assert.Null(new SelectionEngine(manifest).NextQuestion(selection));
        Assert.Equal(new[] { "xiaohongshu-comic" }, SelectionEngine.MatchCompatibilityCases(manifest, selection));
        var plan = new CompositionPlanner(manifest).Plan(selection);
        Assert.Equal(new[] { "comic-core" }, plan.ModuleIds);
        var files = new RuleRenderer(resources).Plan(manifest, plan, FeatureSelection.Defaults(manifest, plan));
        var root = Assert.Single(files, file => file.Output == "AGENTS.md");
        var comic = Assert.Single(files, file => file.Output == "comic-AGENTS.md");
        Assert.Contains("comic-AGENTS.md", root.Content);
        Assert.Contains("一张封面加一张四格", comic.Content);
        Assert.DoesNotContain(files, file => file.Output == "backend-AGENTS.md" || file.Output == "collaboration-AGENTS.md");
        Assert.DoesNotContain("编码硬约束", root.Content);
    }

    [Fact]
    public void 漫画技能只在漫画形态预选()
    {
        var manifest = new ManifestLoader(new ResourceStore()).Load();
        var skills = new SkillsStore().Discover();
        var selection = new Selection();
        selection.Dimensions["form"] = "xiaohongshu-comic";
        var recommended = SkillCatalog.Recommend(manifest, selection, skills).Select(i => skills[i].Id).ToList();
        foreach (var id in new[] { "cognitive-path-comic-content", "baoyu-comic", "comic-story-master", "comic-gag-story" })
            Assert.Contains(id, recommended);
        foreach (var id in new[] { "red-alarm", "xiaohongshu-prohibited-word" })
        {
            Assert.Contains(skills, skill => skill.Id == id);
            Assert.DoesNotContain(id, recommended);
        }
        selection.Dimensions["form"] = "web";
        var web = SkillCatalog.Recommend(manifest, selection, skills).Select(i => skills[i].Id).ToList();
        Assert.DoesNotContain("baoyu-comic", web);
        Assert.DoesNotContain("comic-gag-story", web);
    }

    [Fact]
    public void 核心模块无根模板时拒绝清单()
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        manifest.Components.Single(item => item.Id == "xiaohongshu-comic").CoreModuleId = "ai-capability";
        var error = Assert.Throws<InvalidOperationException>(() => new ManifestValidator(resources).Validate(manifest));
        Assert.Contains("核心模块不存在或没有 rootSource", error.Message);
    }

    [Fact]
    public void 漫画形态与其他维度混选会被拒绝()
    {
        // 漫画形态只有 form 一个维度；混入后端等取值时没有任何选中组件表达它，必须报错而不是产出混血规则
        var manifest = new ManifestLoader(new ResourceStore()).Load();
        var selection = new Selection();
        selection.Dimensions["form"] = "xiaohongshu-comic";
        selection.Dimensions["backend"] = "dotnet";
        var error = Assert.Throws<InvalidOperationException>(() => new CompositionPlanner(manifest).Plan(selection));
        Assert.Contains("未被任何选中组件表达", error.Message);
    }

    [Fact]
    public void 组件声明多个核心模块时拒绝解析()
    {
        // 模拟后续给漫画形态再挂一个使用默认 core 的组件：同一组合出现两个核心模块必须显式报错，不能静默取其一
        var manifest = new ManifestLoader(new ResourceStore()).Load();
        manifest.Components.Add(new ComponentDefinition
        {
            Id = "fake-comic-extra",
            Kind = ComponentDefinition.KindCapability,
            When = new Dictionary<string, string> { ["form"] = "xiaohongshu-comic" },
            Family = "comic",
            CoreModuleId = "core"
        });
        var selection = new Selection();
        selection.Dimensions["form"] = "xiaohongshu-comic";
        var error = Assert.Throws<InvalidOperationException>(() => new CompositionPlanner(manifest).Plan(selection));
        Assert.Contains("组件声明了多个核心模块", error.Message);
    }

    [Fact]
    public void 同一组合含多个根模块时渲染报错()
    {
        // 旧实现取第一个根模块静默通过；现在多个根模板必须报错，防止换核心模块后渲染到错误的根
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var plan = new CompositionPlan
        {
            ComponentIds = new List<string> { "xiaohongshu-comic" },
            ModuleIds = new List<string> { "comic-core", "core" }
        };
        var error = Assert.Throws<InvalidOperationException>(
            () => new RuleRenderer(resources).Plan(manifest, plan, FeatureSelection.Defaults(manifest, plan)));
        Assert.Contains("包含多个公共根模块", error.Message);
    }

    [Fact]
    public void 漫画配方重放不补全无关维度()
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var renderer = new RuleRenderer(resources);
        var selection = new Selection();
        selection.Dimensions["form"] = "xiaohongshu-comic";
        var plan = new CompositionPlanner(manifest).Plan(selection);
        var files = renderer.Plan(manifest, plan, FeatureSelection.Defaults(manifest, plan));
        var record = RecipeRecorder.BuildComposition(
            manifest, selection, plan.ComponentIds, "wizard",
            new Dictionary<string, string>(), new Dictionary<string, string>(), FeatureSelection.Defaults(manifest, plan), files);
        var json = JsonSerializer.Serialize(record, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

        var result = new RecipeReplayer(manifest, renderer).Replay(
            json, Path.Combine(Path.GetTempPath(), "ruleassembler-comic-replay"));

        // 问答没问过的维度不写回配方，也不报「按缺省值补全」；产物与组合渲染逐字节一致
        Assert.Equal(new[] { "form" }, result.Record.Selection!.Keys.ToArray());
        Assert.DoesNotContain(result.Notes, note => note.Contains("补全", StringComparison.Ordinal));
        Assert.Equal(files.Select(file => file.Output), result.Files.Select(file => file.Output));
        foreach (var (expected, actual) in files.Zip(result.Files))
            Assert.Equal(expected.Content, actual.Content);
    }

    [Fact]
    public void 漫画根规则的反馈条款与协作子规则同文()
    {
        // 漫画形态没有 collaboration-AGENTS.md，规则效果反馈条款落在漫画根规则；
        // 正文必须与软件项目协作子规则的同一条款逐行一致，防止两处各改各的
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var renderer = new RuleRenderer(resources);

        var comic = Render("xiaohongshu-comic").Single(file => file.Output == "AGENTS.md").Content;
        var collaboration = Render("generalProject").Single(file => file.Output == "collaboration-AGENTS.md").Content;

        Assert.Equal(FeedbackSection(collaboration), FeedbackSection(comic));
        Assert.Contains(".ai-rule-feedback.md", FeedbackSection(comic));

        List<PlannedFile> Render(string profile)
        {
            var caseItem = manifest.CompatibilityCases.First(item => item.Profile == profile);
            var plan = new CompositionPlanner(manifest).Plan(new Selection
            {
                Dimensions = new Dictionary<string, string>(caseItem.Selection, StringComparer.Ordinal)
            });
            return renderer.Plan(manifest, plan, FeatureSelection.Defaults(manifest, plan));
        }
    }

    // 取「规则效果反馈」章节正文（到下一个二级标题或分隔线为止），去掉空行与行尾空白后比较
    private static string FeedbackSection(string content)
    {
        const string heading = "## 规则效果反馈";
        var start = content.IndexOf(heading, StringComparison.Ordinal);
        Assert.True(start >= 0, "缺少「规则效果反馈」章节");
        var bodyStart = start + heading.Length;
        var ends = new[]
        {
            content.IndexOf("\n## ", bodyStart, StringComparison.Ordinal),
            content.IndexOf("\n---", bodyStart, StringComparison.Ordinal)
        };
        var nearest = ends.Where(index => index >= 0).DefaultIfEmpty(-1).Min();
        var body = nearest < 0 ? content[bodyStart..] : content[bodyStart..nearest];
        return string.Join("\n", body.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Trim().Length > 0));
    }
}
