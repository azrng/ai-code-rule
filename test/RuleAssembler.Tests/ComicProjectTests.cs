using System.Text.Json;

namespace RuleAssembler.Tests;

public sealed class ComicProjectTests
{
    [Theory]
    [InlineData("xiaohongshu-comic", "comic", "一张封面加一张四格")]
    [InlineData("video", "video", "成片")]
    [InlineData("education", "education", "独立")]
    [InlineData("fiction", "fiction", "伏笔")]
    [InlineData("wechat", "wechat", "公众号")]
    public void 非软件形态能选择并生成独立规则(string form, string family, string keyword)
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var selection = new Selection();
        selection.Dimensions["form"] = form;
        Assert.Null(new SelectionEngine(manifest).NextQuestion(selection));
        Assert.Equal(new[] { form }, SelectionEngine.MatchCompatibilityCases(manifest, selection));
        var plan = new CompositionPlanner(manifest).Plan(selection);
        Assert.Equal(new[] { $"{family}-core" }, plan.ModuleIds);
        var files = new RuleRenderer(resources).Plan(manifest, plan, FeatureSelection.Defaults(manifest, plan));
        var root = Assert.Single(files, file => file.Output == "AGENTS.md");
        var subrule = $"{family}-AGENTS.md";
        var expected = new List<string> { "AGENTS.md", "CLAUDE.md", "GEMINI.md", "GROK.md", subrule };
        if (form == "xiaohongshu-comic")
            expected.Add("fiction-AGENTS.md");
        Assert.Equal(expected.Order(), files.Select(file => file.Output).Order());
        var content = Assert.Single(files, file => file.Output == subrule).Content;
        Assert.Contains($"rule_id: {family}-agents", content);
        Assert.Contains(keyword, content);
        foreach (var id in new[] { "comic", "video", "education", "fiction", "wechat" })
        {
            var name = $"{id}-AGENTS.md";
            Assert.Equal(expected.Contains(name), root.Content.Contains(name, StringComparison.Ordinal));
        }
        Assert.DoesNotContain("编码硬约束", root.Content);
    }

    [Fact]
    public void 旧小红书配方保留技能选择并分开加载小说与漫画规则()
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var result = new RecipeReplayer(manifest, new RuleRenderer(resources)).Replay("""
            {
              "schema_version": 1,
              "profile_id": "xiaohongshu-comic",
              "profile_label": "小红书漫画创作",
              "skills": ["xiaohongshu-content"],
              "skill_targets": ["codex"]
            }
            """, Path.Combine(Path.GetTempPath(), "ruleassembler-xiaohongshu-replay"));

        Assert.Equal("xiaohongshu-comic", result.Record.ProfileId);
        Assert.Equal("小红书创作", result.Record.ProfileLabel);
        Assert.Equal(new[] { "xiaohongshu-content" }, result.Record.Skills);
        var root = result.Files.Single(file => file.Output == "AGENTS.md").Content;
        var comic = result.Files.Single(file => file.Output == "comic-AGENTS.md").Content;
        var fiction = result.Files.Single(file => file.Output == "fiction-AGENTS.md").Content;
        Assert.Contains("fiction-writer", root);
        Assert.Contains("跳过漫画规则", root);
        Assert.Contains("伏笔", fiction);
        foreach (var item in new[] { "NN-标题/", "故事.md", "提示词.md", "发布方案-小红书.md", "一张封面加一张四格" })
        {
            Assert.Contains(item, comic);
            Assert.DoesNotContain(item, root);
            Assert.DoesNotContain(item, fiction);
        }
    }

    [Fact]
    public void 各形态只预选自己的技能()
    {
        var manifest = new ManifestLoader(new ResourceStore()).Load();
        var skills = new SkillsStore().Discover();
        var expected = new Dictionary<string, string[]>
        {
            ["xiaohongshu-comic"] = [
                "xiaohongshu-content", "cross-platform-rewrite", "fiction-writer", "comic-story-master", "baoyu-comic"
            ],
            ["video"] = ["anime-video-director"],
            ["education"] = ["personal-tutor"],
            ["fiction"] = ["fiction-writer"],
            ["wechat"] = ["wechat-writer"]
        };

        foreach (var (form, ids) in expected)
            Assert.Equal(ids.Order(), Recommended(form).Order());

        var web = Recommended("web").ToHashSet();
        foreach (var id in new[] { "red-alarm", "xiaohongshu-prohibited-word", "chinese-culture-illustration", "wechat-sticker-pack" })
        {
            Assert.Contains(skills, skill => skill.Id == id);
            Assert.DoesNotContain(id, web);
        }

        foreach (var id in expected.Values.SelectMany(ids => ids))
            Assert.DoesNotContain(id, web);

        IEnumerable<string> Recommended(string form)
        {
            var selection = new Selection();
            selection.Dimensions["form"] = form;
            return SkillCatalog.Recommend(manifest, selection, skills).Select(i => skills[i].Id);
        }
    }

    [Fact]
    public void 创作专项工具可单独导入且不因平台自动预选()
    {
        var manifest = new ManifestLoader(new ResourceStore()).Load();
        var store = new SkillsStore();
        var required = new Dictionary<string, string[]>
        {
            ["baoyu-xhs-images"] = ["LICENSE", "references/style-layout-matrix.md", "references/elements/canvas.md"],
            ["xiaohongshu-card-renderer"] = ["scripts/render.py", "scripts/layout.js", "scripts/cards.css", "assets/example.md"],
            ["content-material-library"] = ["scripts/library.py", "assets/materials.json"],
            ["content-planner"] = ["scripts/plan.py", "scripts/schedule.py", "assets/add.json", "assets/edit.json"],
            ["content-analytics"] = [
                "scripts/analyze.py", "scripts/metrics.py", "scripts/sources.py", "scripts/report.html",
                "assets/example.csv", "assets/mapping.json"
            ],
            ["content-fact-check"] = ["references/evidence.md", "references/report.md"]
        };
        foreach (var (id, paths) in required)
        {
            var definition = manifest.Skills.Single(skill => skill.Id == id);
            Assert.Empty(definition.When ?? []);
            var files = store.ReadFiles(store.Find(id)!).Select(file => file.RelativePath).ToList();
            Assert.All(paths, path => Assert.Contains(path, files));
            Assert.DoesNotContain(files, path => path.Contains("__pycache__"));
            if (id == "baoyu-xhs-images")
            {
                Assert.Equal(12, files.Count(path => path.StartsWith("references/presets/", StringComparison.Ordinal)));
                Assert.Equal(3, files.Count(path => path.StartsWith("references/palettes/", StringComparison.Ordinal)));
            }
        }
    }

    [Theory]
    [InlineData("wechat-writer", "references/operations.md")]
    [InlineData("wechat-writer", "references/article-analysis.md")]
    [InlineData("xiaohongshu-content", "references/search-intent.md")]
    public void 平台专项参考随原写作技能导入(string id, string reference)
    {
        var store = new SkillsStore();
        var files = store.ReadFiles(store.Find(id)!);
        Assert.Contains(files, file => file.RelativePath == reference);
    }

    [Fact]
    public void 漫画编剧只保留一个入口并内嵌三类参考和原许可()
    {
        var store = new SkillsStore();
        Assert.DoesNotContain(store.Discover(), skill => skill.Id is "comic-gag-story" or "cognitive-path-comic-content");
        var files = store.ReadFiles(store.Find("comic-story-master")!).Select(file => file.RelativePath).ToList();
        Assert.Single(files, path => path.EndsWith("SKILL.md", StringComparison.OrdinalIgnoreCase));
        foreach (var name in new[] { "knowledge", "story", "comedy" })
            Assert.Contains($"references/{name}.md", files);
        Assert.Contains("references/knowledge/LICENSE", files);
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

    [Theory]
    [InlineData("xiaohongshu-comic")]
    [InlineData("video")]
    [InlineData("education")]
    [InlineData("fiction")]
    [InlineData("wechat")]
    public void 非软件形态与其他维度混选会被拒绝(string form)
    {
        var manifest = new ManifestLoader(new ResourceStore()).Load();
        var selection = new Selection();
        selection.Dimensions["form"] = form;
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

    [Theory]
    [InlineData("xiaohongshu-comic")]
    [InlineData("video")]
    [InlineData("education")]
    [InlineData("fiction")]
    [InlineData("wechat")]
    public void 非软件配方重放不补全无关维度(string form)
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var renderer = new RuleRenderer(resources);
        var selection = new Selection();
        selection.Dimensions["form"] = form;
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
            json, Path.Combine(Path.GetTempPath(), $"ruleassembler-{form}-replay"));

        // 问答没问过的维度不写回配方，也不报「按缺省值补全」；产物与组合渲染逐字节一致
        Assert.Equal(new[] { "form" }, result.Record.Selection!.Keys.ToArray());
        Assert.Equal(form, result.Record.Selection["form"]);
        Assert.DoesNotContain(result.Notes, note => note.Contains("补全", StringComparison.Ordinal));
        Assert.Equal(files.Select(file => file.Output), result.Files.Select(file => file.Output));
        foreach (var (expected, actual) in files.Zip(result.Files))
            Assert.Equal(expected.Content, actual.Content);
    }

    [Theory]
    [InlineData("xiaohongshu-comic")]
    [InlineData("video")]
    [InlineData("education")]
    [InlineData("fiction")]
    [InlineData("wechat")]
    public void 非软件根规则的反馈条款与协作子规则同文(string form)
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var renderer = new RuleRenderer(resources);

        var root = Render(form).Single(file => file.Output == "AGENTS.md").Content;
        var collaboration = Render("generalProject").Single(file => file.Output == "collaboration-AGENTS.md").Content;

        Assert.Equal(FeedbackSection(collaboration), FeedbackSection(root));
        Assert.Contains(".ai-rule-feedback.md", FeedbackSection(root));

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
