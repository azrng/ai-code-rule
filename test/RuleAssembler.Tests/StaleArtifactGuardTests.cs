using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace RuleAssembler.Tests;

// 换组合 / 关闭能力后的旧产物对账（StaleArtifactGuard）与处置流（StaleArtifactFlow）行为回归。
// 实测踩坑场景：项目从 Blazor 迁到 React 后重新生成，旧组合的 ui-AGENTS.md 不在新产物清单内，
// 既不删也不提示，留在项目里继续被 AI 工具读到并与新规则冲突
public sealed class StaleArtifactGuardTests : IDisposable
{
    private readonly Manifest _manifest;
    private readonly RuleRenderer _renderer;
    private readonly string _tempDir;

    public StaleArtifactGuardTests()
    {
        var resources = new ResourceStore();
        _manifest = new ManifestLoader(resources).Load();
        _renderer = new RuleRenderer(resources);
        _tempDir = Path.Combine(Path.GetTempPath(), "ruleassembler-stale-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    // ---------- 对账：旧配方记录的产物 ----------

    [Fact]
    public void 换栈_旧配方产物不在新清单_列为残留且未修改项可安全删除()
    {
        var previous = Generate("dotnetBlazorWebApp");

        var stale = Find(previous, "reactLinkdotNetSingle");

        var orphan = Assert.Single(stale);
        Assert.Equal("ui-AGENTS.md", orphan.Name);
        Assert.True(orphan.Untouched);
        Assert.False(orphan.IsSkill);
        Assert.Empty(orphan.SkillTargets);
    }

    [Fact]
    public void 换栈_旧产物含本地修改_列为残留但不预选()
    {
        var previous = Generate("dotnetBlazorWebApp");
        Append("ui-AGENTS.md", "\n<!-- 本地定制追加 -->\n");

        var orphan = Assert.Single(Find(previous, "reactLinkdotNetSingle"));

        Assert.Equal("ui-AGENTS.md", orphan.Name);
        Assert.False(orphan.Untouched);
    }

    [Fact]
    public void 换栈_旧产物仅换行符被git转换_仍视为未修改()
    {
        // Windows 上 git autocrlf 会把落盘 LF 转成 CRLF，不能因此把可安全删除的旧产物降级为含本地修改
        var previous = Generate("dotnetBlazorWebApp");
        foreach (var output in previous.Files)
        {
            var path = Path.Combine(_tempDir, output);
            File.WriteAllText(path, File.ReadAllText(path).Replace("\n", "\r\n"));
        }

        var orphan = Assert.Single(Find(previous, "reactLinkdotNetSingle"));

        Assert.True(orphan.Untouched);
    }

    [Fact]
    public void 换栈_旧配方无哈希记录_列为残留但不预选()
    {
        // 哈希字段引入前的早期配方：无法证明旧产物未被本地修改，只能列出让用户确认
        var previous = Generate("dotnetBlazorWebApp");
        var node = RecipeNode(previous);
        node.Remove("file_hashes");

        var orphan = Assert.Single(Find(RecipeFromJson(node.ToJsonString()), "reactLinkdotNetSingle"));

        Assert.Equal("ui-AGENTS.md", orphan.Name);
        Assert.False(orphan.Untouched);
    }

    [Fact]
    public void 同组合重新生成_无残留()
    {
        var previous = Generate("reactLinkdotNetSingle");

        Assert.Empty(Find(previous, "reactLinkdotNetSingle"));
    }

    [Fact]
    public void 关闭能力_对应子规则成为残留_设计系统文件不列()
    {
        var previous = Generate("reactLinkdotNetSingle");
        var current = Render("reactLinkdotNetSingle", features =>
        {
            features.Remove("doc");
            features.Remove("design-system");
        });

        var stale = StaleArtifactGuard.Find(_manifest, _tempDir, previous, current, SelectionOf("reactLinkdotNetSingle"));

        // design-system.yaml 属于产品资产：本次不产出时同样保留，不进入清理清单
        Assert.Equal("doc-AGENTS.md", Assert.Single(stale).Name);
    }

    [Fact]
    public void 配方含越界路径_不列为残留()
    {
        var previous = Generate("reactLinkdotNetSingle");
        var tampered = JsonSerializer.Serialize(previous, JsonOptions).Replace(
            "\"files\": [",
            "\"files\": [\n    \"../outside.md\",",
            StringComparison.Ordinal);
        var outside = Path.Combine(Path.GetDirectoryName(_tempDir)!, "ruleassembler-stale-outside-" + Guid.NewGuid().ToString("N"));
        try
        {
            File.WriteAllText(outside, "目录外文件");

            var stale = StaleArtifactGuard.Find(_manifest, _tempDir, RecipeFromJson(tampered),
                Render("reactLinkdotNetSingle"));

            Assert.Empty(stale);
            Assert.Equal("目录外文件", File.ReadAllText(outside));
        }
        finally
        {
            File.Delete(outside);
        }
    }

    [Fact]
    public void 手改配方列入的非产物文件_无哈希佐证不列为残留()
    {
        // 配方可能被手改：不在生成器产物名内的条目须哈希与磁盘一致才算旧产物，否则不把项目文件列进清理清单
        var previous = Generate("reactLinkdotNetSingle");
        Write(".gitignore", "用户自己的忽略规则");
        var node = RecipeNode(previous);
        node["files"] = new JsonArray("AGENTS.md", ".gitignore");

        var stale = Find(RecipeFromJson(node.ToJsonString()), "reactLinkdotNetSingle");

        Assert.Empty(stale);
    }

    // ---------- 对账：无配方记录的存量残留 ----------

    [Fact]
    public void 无配方记录_仅带生成器规则头的产物名文件列为残留()
    {
        // 旧版生成器换栈后已把配方覆盖成新组合：孤儿文件不在任何配方里，只能按产物名 + 规则头识别
        var blazor = Render("dotnetBlazorWebApp");
        Write("ui-AGENTS.md", blazor.First(file => file.Output == "ui-AGENTS.md").Content);
        // 项目自建的同类命名文件、不带生成器规则头的同名文件都不做推断
        Write("notes-AGENTS.md", "---\nrule_id: notes\n---\n\n# 项目自建规则\n");
        Write("ai-AGENTS.md", "# 手写的 AI 说明\n");

        var stale = Find(null, "reactLinkdotNetSingle");

        var orphan = Assert.Single(stale);
        Assert.Equal("ui-AGENTS.md", orphan.Name);
        Assert.False(orphan.Untouched);
    }

    [Fact]
    public void 无配方记录_设计系统文件即使带规则头也不列为残留()
    {
        // design-system.yaml 属于产品资产：能力关闭后本次不产出，仍不得进入清理清单
        Write("design-system.yaml", "---\nrule_id: design-system\n---\n\n# 技术栈：React\n");
        var current = Render("reactLinkdotNetSingle", features => features.Remove("design-system"));

        var stale = StaleArtifactGuard.Find(_manifest, _tempDir, null, current, SelectionOf("reactLinkdotNetSingle"));

        Assert.Empty(stale);
    }

    // ---------- 对账：技术栈技能 ----------

    [Fact]
    public void 换栈_旧组合的技术栈技能列为残留_通用技能与仍适用技能不列()
    {
        var previous = Generate("dotnetBlazorWebApp");
        var skills = new[] { "brainstorming", "browser-walkthrough", "mudblazor", "run-tests" };
        foreach (var skill in skills)
            Write($".zcode/skills/{skill}/SKILL.md", "# " + skill);
        var recorded = RecipeRecorder.WithSkills(previous, skills, new[] { "zcode" });

        var stale = Find(recorded, "reactLinkdotNetSingle");

        // 技能目录没有修改记录可核对，技能残留一律不预选
        var skillItems = stale.Where(item => item.IsSkill).ToList();
        Assert.Equal(
            new[] { "browser-walkthrough", "mudblazor" },
            skillItems.Select(item => item.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray());
        Assert.All(skillItems, item => Assert.Equal(new[] { "zcode" }, item.SkillTargets));
        Assert.All(skillItems, item => Assert.False(item.Untouched));
        Assert.Equal("ui-AGENTS.md", Assert.Single(stale, item => !item.IsSkill).Name);
    }

    [Fact]
    public void 同组合重新生成_技能不列为残留()
    {
        var previous = Generate("dotnetBlazorWebApp");
        var skills = new[] { "browser-walkthrough", "mudblazor", "run-tests" };
        foreach (var skill in skills)
            Write($".zcode/skills/{skill}/SKILL.md", "# " + skill);

        Assert.Empty(Find(RecipeRecorder.WithSkills(previous, skills, new[] { "zcode" }), "dotnetBlazorWebApp"));
    }

    [Fact]
    public void 技能已不在目标目录_不列为残留()
    {
        var previous = Generate("dotnetBlazorWebApp");

        var stale = Find(RecipeRecorder.WithSkills(previous, new[] { "mudblazor" }, new[] { "zcode" }), "reactLinkdotNetSingle");

        Assert.DoesNotContain(stale, item => item.IsSkill);
    }

    [Fact]
    public void 重放路径不传维度选择_不做技能对账()
    {
        var previous = Generate("dotnetBlazorWebApp");
        Write(".zcode/skills/mudblazor/SKILL.md", "# mudblazor");

        var stale = StaleArtifactGuard.Find(_manifest, _tempDir,
            RecipeRecorder.WithSkills(previous, new[] { "mudblazor" }, new[] { "zcode" }),
            Render("reactLinkdotNetSingle"));

        Assert.DoesNotContain(stale, item => item.IsSkill);
    }

    [Fact]
    public void 技能排除记录的目标不列为残留()
    {
        // 用户此前对某目标选择「保留已有 Skills」：那里留的是本地版本，不算生成器为旧组合导入的残留
        var previous = Generate("dotnetBlazorWebApp");
        Write(".zcode/skills/mudblazor/SKILL.md", "# 本地保留版");
        Write(".claude/skills/mudblazor/SKILL.md", "# 生成器导入版");
        var recorded = RecipeRecorder.WithSkills(
            previous, new[] { "mudblazor" }, new[] { "zcode", "claude" }, new[] { "zcode/mudblazor" });

        var item = Assert.Single(Find(recorded, "reactLinkdotNetSingle"), stale => stale.IsSkill);

        Assert.Equal(new[] { "claude" }, item.SkillTargets);
        Assert.Contains(".claude/skills/mudblazor", item.Detail);
        Assert.DoesNotContain(".zcode/skills/mudblazor", item.Detail);
    }

    // ---------- 配方畸形 ----------

    [Theory]
    [InlineData("null")]
    [InlineData("[ null, \"\" ]")]
    public void 命令行升级_配方files字段畸形_不崩溃不误报(string filesJson)
    {
        // 配方被手改或损坏时对账只应少报，不能让升级在写入前崩掉
        var node = RecipeNode(BuildRecipe("reactOnly", writeFiles: false));
        node["files"] = JsonNode.Parse(filesJson);
        File.WriteAllText(Path.Combine(_tempDir, RecipeRecorder.RecordFileName), node.ToJsonString());

        var output = CaptureConsole(() => Assert.Equal(0, UpgradeFlow.Run(
            _manifest, new ResourceStore(), new SkillsStore(), new PlainConsoleUi(), _tempDir, false, interactive: false)));

        Assert.DoesNotContain("旧组合残留", output);
        Assert.True(File.Exists(Path.Combine(_tempDir, "AGENTS.md")));
    }

    [Fact]
    public void 配方技能字段含空项_技能对账不抛异常()
    {
        var previous = Generate("dotnetBlazorWebApp");
        Write(".zcode/skills/mudblazor/SKILL.md", "# mudblazor");
        var node = RecipeNode(previous);
        node["skills"] = new JsonArray((JsonNode?)null, "mudblazor");
        node["skill_targets"] = new JsonArray((JsonNode?)null, "zcode");
        node["skill_exclusions"] = new JsonArray((JsonNode?)null);

        var stale = Find(RecipeFromJson(node.ToJsonString()), "reactLinkdotNetSingle");

        var item = Assert.Single(stale, staleItem => staleItem.IsSkill);
        Assert.Equal("mudblazor", item.Name);
        Assert.Equal(new[] { "zcode" }, item.SkillTargets);
    }

    // ---------- 处置流 ----------

    [Fact]
    public void 清理_删除勾选的规则文件与技能目录_未勾选项与无SKILL目录不动()
    {
        var previous = Generate("dotnetBlazorWebApp");
        Write(".zcode/skills/mudblazor/SKILL.md", "# mudblazor");
        Write(".zcode/skills/mudblazor/extra.md", "技能内文件");
        Write(".claude/skills/mudblazor/keep.md", "无 SKILL.md 的同名目录不属于技能");
        Write(".zcode/skills/run-tests/SKILL.md", "# run-tests");
        var stale = Find(RecipeRecorder.WithSkills(previous, new[] { "mudblazor", "run-tests" }, new[] { "zcode", "claude" }),
            "reactLinkdotNetSingle");
        var chosen = stale.Where(item => item.Name is "ui-AGENTS.md" or "mudblazor").ToList();

        var result = StaleArtifactFlow.Remove(_tempDir, chosen);

        Assert.Empty(result.Failures);
        Assert.Equal(2, result.Removed);
        Assert.False(File.Exists(Path.Combine(_tempDir, "ui-AGENTS.md")));
        Assert.False(Directory.Exists(Path.Combine(_tempDir, ".zcode", "skills", "mudblazor")));
        Assert.True(File.Exists(Path.Combine(_tempDir, ".zcode", "skills", "run-tests", "SKILL.md")));
        Assert.True(File.Exists(Path.Combine(_tempDir, ".claude", "skills", "mudblazor", "keep.md")));
    }

    [Fact]
    public void 清理_技能多目标部分失败_成功目标已删且失败目标仍可被识别()
    {
        if (!OperatingSystem.IsWindows())
            return;

        // 只读文件会让删除中途失败：其余目标照常清理，失败目标保留 SKILL.md，下次对账仍会列出
        var previous = Generate("dotnetBlazorWebApp");
        Write(".zcode/skills/mudblazor/SKILL.md", "# mudblazor");
        Write(".claude/skills/mudblazor/SKILL.md", "# mudblazor");
        var locked = Path.Combine(_tempDir, ".claude", "skills", "mudblazor", "locked.bin");
        File.WriteAllText(locked, "被占用的文件");
        File.SetAttributes(locked, FileAttributes.ReadOnly);
        try
        {
            var recorded = RecipeRecorder.WithSkills(previous, new[] { "mudblazor" }, new[] { "zcode", "claude" });
            var item = Assert.Single(Find(recorded, "reactLinkdotNetSingle"), stale => stale.IsSkill);

            var result = StaleArtifactFlow.Remove(_tempDir, new[] { item });

            Assert.Equal(1, result.Removed);
            var failure = Assert.Single(result.Failures);
            Assert.Contains(".claude/skills/mudblazor", failure);
            Assert.False(Directory.Exists(Path.Combine(_tempDir, ".zcode", "skills", "mudblazor")));
            Assert.True(new SkillImporter().Exists(_tempDir, SkillTargets.Find("claude")!, "mudblazor"));
        }
        finally
        {
            File.SetAttributes(locked, FileAttributes.Normal);
        }
    }

    [Fact]
    public void 交互_默认只勾选未修改项_含本地修改项保留()
    {
        var previous = Generate("dotnetBlazorWebApp");
        Append("ui-AGENTS.md", "\n<!-- 本地定制追加 -->\n");
        // doc 能力同时关闭：doc-AGENTS.md 是未修改的残留，ui-AGENTS.md 含本地修改
        var stale = Find(previous, "reactLinkdotNetSingle", features => features.Remove("doc"));
        Assert.Equal(2, stale.Count);
        var ui = new ScriptedConsoleUi();

        var chosen = StaleArtifactFlow.Choose(ui, stale);

        Assert.Contains(ui.Titles, title => title.Contains("旧组合残留") && title.Contains("已预选"));
        var deleted = Assert.Single(chosen);
        Assert.Equal("doc-AGENTS.md", deleted.Name);
        Assert.Empty(StaleArtifactFlow.Remove(_tempDir, chosen).Failures);
        Assert.False(File.Exists(Path.Combine(_tempDir, "doc-AGENTS.md")));
        Assert.True(File.Exists(Path.Combine(_tempDir, "ui-AGENTS.md")));
    }

    [Fact]
    public void 交互_勾选含本地修改项后一并删除()
    {
        var previous = Generate("dotnetBlazorWebApp");
        Append("ui-AGENTS.md", "\n<!-- 本地定制追加 -->\n");
        var stale = Find(previous, "reactLinkdotNetSingle", features => features.Remove("doc"));

        // 残留顺序沿用旧配方产物顺序，按名称定位要补勾的含本地修改项；预选的未修改项保持勾选
        var modifiedIndex = stale.FindIndex(item => item.Name == "ui-AGENTS.md");
        var chosen = StaleArtifactFlow.Choose(new ScriptedConsoleUi(modifiedIndex + 1, null), stale);

        Assert.Equal(
            new[] { "doc-AGENTS.md", "ui-AGENTS.md" },
            chosen.Select(item => item.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void 交互_无可预选项时标题说明均不预选()
    {
        var blazor = Render("dotnetBlazorWebApp");
        Write("ui-AGENTS.md", blazor.First(file => file.Output == "ui-AGENTS.md").Content);
        var stale = Find(null, "reactLinkdotNetSingle");
        var ui = new ScriptedConsoleUi();

        var chosen = StaleArtifactFlow.Choose(ui, stale);

        Assert.Empty(chosen);
        var title = Assert.Single(ui.Titles);
        Assert.Contains("以下各项均不预选", title);
        Assert.DoesNotContain("已预选", title);
    }

    // ---------- 接入：--upgrade / --recipe ----------

    // 规则演进后旧配方产物不再产出：把旧组合的 ui-AGENTS.md 记进当前组合的配方模拟
    private RecipeRecord TrackOrphanInRecipe()
    {
        var selection = SelectionOf("reactLinkdotNetSingle");
        var plan = new CompositionPlanner(_manifest).Plan(selection);
        var features = FeatureSelection.Defaults(_manifest, plan);
        var orphanContent = Render("dotnetBlazorWebApp").First(file => file.Output == "ui-AGENTS.md").Content;
        Write("ui-AGENTS.md", orphanContent);
        var files = _renderer.Plan(_manifest, plan, features)
            .Append(new PlannedFile { Output = "ui-AGENTS.md", Content = orphanContent })
            .ToList();
        var record = BuildRecord(plan, features, files);
        File.WriteAllText(Path.Combine(_tempDir, RecipeRecorder.RecordFileName), JsonSerializer.Serialize(record, JsonOptions));
        return record;
    }

    [Fact]
    public void 漫画技能合并_交互升级勾选清理并确认后才移除旧目录()
    {
        var recipe = RecipeRecorder.WithSkills(Generate("xiaohongshu-comic"),
            ["comic-gag-story", "cognitive-path-comic-content"], ["codex"]);
        Write(RecipeRecorder.RecordFileName, JsonSerializer.Serialize(recipe, JsonOptions));
        const string old = ".agents/skills/comic-gag-story/SKILL.md";
        const string kept = ".agents/skills/cognitive-path-comic-content/SKILL.md";
        const string merged = ".agents/skills/comic-story-master/references/comedy.md";
        Write(old, "喜剧");
        Write(kept, "科普");
        int Run(int? confirm) => UpgradeFlow.Run(_manifest, new ResourceStore(), new SkillsStore(),
            new ScriptedConsoleUi(2, null, confirm), _tempDir, false, interactive: true);

        Assert.Equal(0, Run(null));
        Assert.True(File.Exists(Path.Combine(_tempDir, old)));
        Assert.False(File.Exists(Path.Combine(_tempDir, merged)));

        Assert.Equal(0, Run(0));
        Assert.False(File.Exists(Path.Combine(_tempDir, old)));
        Assert.True(File.Exists(Path.Combine(_tempDir, kept)));
        Assert.True(File.Exists(Path.Combine(_tempDir, merged)));
        Assert.Equal(new[] { "comic-story-master" }, RecipeReplayer.TryReadRecipe(_tempDir)!.Skills);
    }

    [Fact]
    public void 命令行升级_旧配方残留只告警不删除()
    {
        TrackOrphanInRecipe();

        var output = CaptureConsole(() => Assert.Equal(0, UpgradeFlow.Run(
            _manifest, new ResourceStore(), new SkillsStore(), new PlainConsoleUi(), _tempDir, false, interactive: false)));

        Assert.Contains("旧组合残留", output);
        Assert.Contains("ui-AGENTS.md", output);
        Assert.Contains("命令行模式不自动删除", output);
        Assert.True(File.Exists(Path.Combine(_tempDir, "ui-AGENTS.md")));
    }

    [Fact]
    public void 交互升级_确认后删除未修改的旧配方残留()
    {
        TrackOrphanInRecipe();

        // 清理勾选直接回车（保留预选），随后确认写入
        var exit = UpgradeFlow.Run(_manifest, new ResourceStore(), new SkillsStore(),
            new ScriptedConsoleUi(null, 0), _tempDir, false, interactive: true);

        Assert.Equal(0, exit);
        Assert.False(File.Exists(Path.Combine(_tempDir, "ui-AGENTS.md")));
        // 新配方不再记录已删除的旧产物
        var saved = RecipeFromJson(File.ReadAllText(Path.Combine(_tempDir, RecipeRecorder.RecordFileName)));
        Assert.DoesNotContain("ui-AGENTS.md", saved.Files);
    }

    [Fact]
    public void 交互升级_清理勾选后取消写入_不删除残留()
    {
        TrackOrphanInRecipe();

        var exit = UpgradeFlow.Run(_manifest, new ResourceStore(), new SkillsStore(),
            new ScriptedConsoleUi(null, null), _tempDir, false, interactive: true);

        Assert.Equal(0, exit);
        Assert.True(File.Exists(Path.Combine(_tempDir, "ui-AGENTS.md")));
    }

    [Fact]
    public void 命令行重放到另一组合的目录_只告警不删除()
    {
        var previous = Generate("dotnetBlazorWebApp");
        File.WriteAllText(Path.Combine(_tempDir, RecipeRecorder.RecordFileName), JsonSerializer.Serialize(previous, JsonOptions));
        var recipePath = Path.Combine(_tempDir, "react-recipe.json");
        File.WriteAllText(recipePath, JsonSerializer.Serialize(BuildRecipe("reactLinkdotNetSingle", writeFiles: false), JsonOptions));

        var output = CaptureConsole(() => Assert.Equal(0, RecipeCommand.Run(
            new[] { "--recipe", recipePath, _tempDir }, _manifest, new ResourceStore(), new SkillsStore())));

        Assert.Contains("旧组合残留", output);
        Assert.Contains("ui-AGENTS.md", output);
        Assert.True(File.Exists(Path.Combine(_tempDir, "ui-AGENTS.md")));
        Assert.True(File.Exists(Path.Combine(_tempDir, "frontend-AGENTS.md")));
    }

    // ---------- 辅助 ----------

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static RecipeRecord RecipeFromJson(string json)
    {
        return JsonSerializer.Deserialize<RecipeRecord>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;
    }

    private static JsonObject RecipeNode(RecipeRecord record)
    {
        return JsonNode.Parse(JsonSerializer.Serialize(record, JsonOptions))!.AsObject();
    }

    // 命令行路径的告警走 Console：临时接管标准输出取文本，结束后还原
    private static string CaptureConsole(Action action)
    {
        var original = Console.Out;
        var writer = new StringWriter();
        try
        {
            Console.SetOut(writer);
            action();
        }
        finally
        {
            Console.SetOut(original);
        }

        return writer.ToString();
    }

    private Selection SelectionOf(string profileId)
    {
        return new Selection
        {
            Dimensions = _manifest.CompatibilityCases.First(item => item.Profile == profileId).Selection
        };
    }

    private List<PlannedFile> Render(string profileId, Action<HashSet<string>>? adjustFeatures = null)
    {
        var plan = new CompositionPlanner(_manifest).Plan(SelectionOf(profileId));
        var features = FeatureSelection.Defaults(_manifest, plan);
        adjustFeatures?.Invoke(features);
        return _renderer.Plan(_manifest, plan, features);
    }

    // 按交互生成口径构造某样例的配方（含内容哈希）；writeFiles = true 时同时把产物落盘
    private RecipeRecord BuildRecipe(string profileId, bool writeFiles)
    {
        var plan = new CompositionPlanner(_manifest).Plan(SelectionOf(profileId));
        var features = FeatureSelection.Defaults(_manifest, plan);
        var files = _renderer.Plan(_manifest, plan, features);
        if (writeFiles)
        {
            foreach (var file in files)
                Write(file.Output, file.Content);
        }
        return BuildRecord(plan, features, files);
    }

    private RecipeRecord Generate(string profileId) => BuildRecipe(profileId, writeFiles: true);

    // 维度作答随配方记录：否则重放会把「未问即缺省」的部署拓扑当作待补选项去问交互层
    private RecipeRecord BuildRecord(CompositionPlan plan, HashSet<string> features, IReadOnlyList<PlannedFile> files)
    {
        var answers = new Dictionary<string, string>(plan.Selection.Dimensions, StringComparer.Ordinal);
        return RecipeRecorder.BuildComposition(
            _manifest, plan.Selection, plan.ComponentIds, "detected", answers,
            answers.Keys.ToDictionary(key => key, _ => "manual", StringComparer.Ordinal), features, files);
    }

    private List<StaleArtifact> Find(RecipeRecord? previous, string currentProfile, Action<HashSet<string>>? adjustFeatures = null)
    {
        return StaleArtifactGuard.Find(
            _manifest, _tempDir, previous, Render(currentProfile, adjustFeatures), SelectionOf(currentProfile));
    }

    private void Write(string output, string content)
    {
        var path = Path.Combine(_tempDir, output);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private void Append(string output, string suffix)
    {
        var path = Path.Combine(_tempDir, output);
        File.WriteAllText(path, File.ReadAllText(path) + suffix);
    }
}
