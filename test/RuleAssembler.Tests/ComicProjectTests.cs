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
        foreach (var id in new[] { "cognitive-path-comic-content", "baoyu-comic", "red-alarm", "xiaohongshu-prohibited-word" })
            Assert.Contains(id, recommended);
        selection.Dimensions["form"] = "web";
        var web = SkillCatalog.Recommend(manifest, selection, skills).Select(i => skills[i].Id).ToList();
        Assert.DoesNotContain("baoyu-comic", web);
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
}
