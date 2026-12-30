using System.Text.Json;
using Xunit;

namespace RuleAssembler.Tests;

// RecipeReplayer（P2 阶段 4 配方重放）行为回归：
// 新配方逐字节还原、旧配方（仅 profile_id）经兼容样例反查、组件集合不一致显式报错、
// 能力子集按配方重放、非法组合拒绝。
public sealed class RecipeReplayerTests : IDisposable
{
    private readonly Manifest _manifest;
    private readonly RuleRenderer _renderer;
    private readonly RecipeReplayer _replayer;
    private readonly string _tempDir;

    public RecipeReplayerTests()
    {
        var resources = new ResourceStore();
        _manifest = new ManifestLoader(resources).Load();
        _renderer = new RuleRenderer(resources);
        _replayer = new RecipeReplayer(_manifest, _renderer);
        _tempDir = Path.Combine(Path.GetTempPath(), "ruleassembler-replay-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-single-container")]
    [InlineData("-none")]
    public void 旧AI配方保留组件顺序和工程选择并提示显式换栈(string suffix)
    {
        var (recipe, _) = BuildRecipe("reactLinkdotNet-ai" + suffix);
        string[] ids = ["web-dotnet-ai-shell", "web-frontend-react-ai" + suffix,
            "web-backend-react-single-ai" + suffix, "web-ai-capability-dotnet"];
        var old = recipe with { ManifestVersion = "3.46.1", ComponentIds = ids.ToList() };
        var result = _replayer.Replay(JsonSerializer.Serialize(old), _tempDir);
        Assert.Equal(ids, result.Record.ComponentIds);
        Assert.Equal("single", result.Record.Selection!["arch-style"]);
        Assert.Contains(result.Notes, note => note.Contains("重新选择技术栈"));
        var again = _replayer.Replay(JsonSerializer.Serialize(result.Record), _tempDir);
        Assert.DoesNotContain(again.Notes, note => note.Contains("重新选择技术栈"));
    }

    [Theory]
    [InlineData("reactLinkdotNet-ai-single-container")]
    [InlineData("reactLinkdotNet-layered-ai-single-container")]
    public void 升级入口规则不改变技能同步范围和技术栈(string profile)
    {
        var (recipe, _) = BuildRecipe(profile);
        var old = RecipeRecorder.WithSkills(recipe with { ManifestVersion = "3.57.0" },
            ["webapp-testing", "onion-architecture"], ["claude", "codex"], ["claude/webapp-testing"]);
        var result = _replayer.PlanUpgrade(JsonSerializer.Serialize(old), _tempDir).Record;
        Assert.Equal(old.Selection, result.Selection);
        Assert.Equal(old.ComponentIds, result.ComponentIds);
        Assert.Equal(old.Features, result.Features);
        Assert.Equal(old.Skills, result.Skills);
        Assert.Equal(old.SkillTargets, result.SkillTargets);
        Assert.Equal(old.SkillExclusions, result.SkillExclusions);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private (RecipeRecord Record, string Json) BuildRecipe(string profileId, IReadOnlySet<string>? features = null)
    {
        var caseItem = _manifest.CompatibilityCases.First(item => item.Profile == profileId);
        var selection = new Selection
        {
            Dimensions = new Dictionary<string, string>(caseItem.Selection, StringComparer.Ordinal)
        };
        var plan = new CompositionPlanner(_manifest).Plan(selection);
        var effectiveFeatures = features ?? FeatureSelection.Defaults(_manifest, plan);
        var files = _renderer.Plan(_manifest, plan, effectiveFeatures);
        var record = RecipeRecorder.BuildComposition(
            _manifest, selection, plan.ComponentIds, "wizard",
            new Dictionary<string, string>(selection.Dimensions),
            selection.Dimensions.Keys.ToDictionary(key => key, _ => "manual"), effectiveFeatures, files);
        var json = JsonSerializer.Serialize(record, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
        return (record, json);
    }

    // 按样例解析组合并渲染（与 BuildRecipe 同口径，供重放结果比对）
    private List<PlannedFile> RenderCase(string profileId, IReadOnlySet<string>? features = null)
    {
        var caseItem = _manifest.CompatibilityCases.First(item => item.Profile == profileId);
        var plan = new CompositionPlanner(_manifest).Plan(new Selection
        {
            Dimensions = new Dictionary<string, string>(caseItem.Selection, StringComparer.Ordinal)
        });
        return _renderer.Plan(_manifest, plan, features ?? FeatureSelection.Defaults(_manifest, plan));
    }

    [Fact]
    public void 新配方重放_产物与组合渲染逐字节一致()
    {
        var (record, json) = BuildRecipe("vueWailsExe");
        var result = _replayer.Replay(json, _tempDir);

        var expectedFiles = RenderCase("vueWailsExe");
        Assert.Equal(expectedFiles.Count, result.Files.Count);
        foreach (var (expected, actual) in expectedFiles.Zip(result.Files))
        {
            Assert.Equal(expected.Output, actual.Output);
            Assert.Equal(expected.Content, actual.Content);
        }

        Assert.Equal("vueWailsExe", result.Record.ProfileId);
        Assert.Equal(record.ComponentIds, result.Record.ComponentIds);
        Assert.Equal(_manifest.Vars.Version, result.Record.ManifestVersion);
    }

    [Fact]
    public void 旧配方仅有profileId_经兼容样例反查完成重放()
    {
        var json = """
            {
              "schema_version": 1,
              "manifest_version": "1.40.0",
              "generated_at": "2026-09-01T10:00:00+08:00",
              "mode": "classic",
              "profile_id": "reactOnly",
              "features": ["doc", "infra", "design-system"],
              "files": []
            }
            """;
        var result = _replayer.Replay(json, _tempDir);

        var expectedFiles = RenderCase("reactOnly");
        Assert.Equal(expectedFiles.Select(file => file.Output), result.Files.Select(file => file.Output));
        Assert.Equal("reactOnly", result.Record.ProfileId);
        // 版本差异以提示说明，不阻断重放
        Assert.Contains(result.Notes, note => note.Contains("1.40.0"));
    }

    [Fact]
    public void 旧配方缺规则升版新增维度_非交互重放要求补选()
    {
        // 规则升版新增 wizard 维度（如 deploy-topology）后，旧配方 selection 不含该维度：
        // 非交互重放不能替用户选择，应提示通过交互入口补选。
        var (_, json) = BuildRecipe("reactLinkdotNet");
        var recipe = RecipeRecordFromJson(json);
        Assert.True(recipe.Selection!.Remove("deploy-topology"));
        recipe.Answers.Remove("deploy-topology");
        recipe.AnswerSources.Remove("deploy-topology");
        var oldJson = JsonSerializer.Serialize(recipe, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

        var error = Assert.Throws<InvalidOperationException>(() => _replayer.Replay(oldJson, _tempDir));
        Assert.Contains("交互模式", error.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 交互升级_旧配方缺失或曾被自动补全的拓扑_由用户补选(bool alreadyFilled)
    {
        var (record, _) = BuildRecipe("reactLinkdotNet");
        record.Answers.Remove("deploy-topology");
        record.AnswerSources.Remove("deploy-topology");
        if (!alreadyFilled)
            record.Selection!.Remove("deploy-topology");
        var seed = new Selection { Dimensions = new Dictionary<string, string>(record.Selection!) };
        seed.Dimensions.Remove("deploy-topology");
        var question = new SelectionEngine(_manifest).NextQuestion(seed)!;
        var index = question.Options.FindIndex(option => option.Value == "none");
        Assert.True(index >= 0);
        var ui = new ScriptedConsoleUi(index);
        File.WriteAllText(Path.Combine(_tempDir, "AGENTS.md"), "本地修改");

        var result = _replayer.PlanUpgrade(JsonSerializer.Serialize(record), _tempDir, ui);

        Assert.Contains(question.Question, ui.Titles);
        Assert.Equal("none", result.Record.Selection!["deploy-topology"]);
        Assert.Equal("none", result.Record.Answers["deploy-topology"]);
        Assert.Equal("manual", result.Record.AnswerSources["deploy-topology"]);
        Assert.Equal("reactLinkdotNet-none", result.Record.ProfileId);
        Assert.Contains("AGENTS.md", result.SkippedFiles);
        Assert.DoesNotContain(result.Replay.Notes, note => note.Contains("按缺省值补全"));
        var nextUi = new ScriptedConsoleUi();
        _replayer.PlanUpgrade(JsonSerializer.Serialize(result.Record), _tempDir, nextUi);
        Assert.Empty(nextUi.Titles);
    }

    [Fact]
    public void 交互升级_补选时取消_不修改文件()
    {
        var (record, _) = BuildRecipe("reactLinkdotNet");
        record.Selection!.Remove("deploy-topology");
        record.Answers.Remove("deploy-topology");
        record.AnswerSources.Remove("deploy-topology");
        var path = Path.Combine(_tempDir, "AGENTS.md");
        File.WriteAllText(path, "原内容");

        Assert.Throws<OperationCanceledException>(() =>
            _replayer.PlanUpgrade(JsonSerializer.Serialize(record), _tempDir, new ScriptedConsoleUi()));
        Assert.Equal("原内容", File.ReadAllText(path));
    }

    [Fact]
    public void 旧配方缺少能力字段_交互补选且非交互拒绝默认()
    {
        var (_, json) = BuildRecipe("reactOnly");
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        node.Remove("features");
        var oldJson = node.ToJsonString();
        Assert.Throws<InvalidOperationException>(() => _replayer.Replay(oldJson, _tempDir));
        var ui = new ScriptedConsoleUi(1, null);
        var result = _replayer.PlanUpgrade(oldJson, _tempDir, ui);
        Assert.Contains(ui.Titles, title => title.Contains("能力记录"));
        Assert.Single(result.Record.Features!);
        Assert.Empty(_replayer.PlanUpgrade(JsonSerializer.Serialize(result.Record), _tempDir, new ScriptedConsoleUi()).Replay.Notes);
    }

    [Fact]
    public void 本地已定制设计系统技术栈不匹配_保留且告警()
    {
        // 实测踩坑场景：项目从 React 组合切到 Blazor 组合后，本地留存的旧技术栈基线不得被静默保留
        File.WriteAllText(
            Path.Combine(_tempDir, "design-system.yaml"),
            "# 设计系统唯一事实来源\n# 技术栈：React + TypeScript + Ant Design 5 + ECharts + Zustand\nmeta:\n  status: \"已定制\"\n");
        var (_, json) = BuildRecipe("dotnetBlazorWebApp");

        var result = _replayer.Replay(json, _tempDir);

        Assert.DoesNotContain(result.Files, file => file.Output == "design-system.yaml");
        Assert.Contains(result.Notes, note =>
            note.Contains("React + TypeScript + Ant Design 5", StringComparison.Ordinal)
            && note.Contains("Blazor Server + 组件库", StringComparison.Ordinal)
            && note.Contains("技术栈描述", StringComparison.Ordinal)
            && note.Contains("不同，请核对", StringComparison.Ordinal));
    }

    [Fact]
    public void Electron设计系统技术栈不匹配_保留且告警()
    {
        // Electron 共享设计系统也必须携带技术栈锚点，避免切换组合时静默保留旧基线
        File.WriteAllText(
            Path.Combine(_tempDir, "design-system.yaml"),
            "# 设计系统唯一事实来源\n"
            + "# 技术栈：React + TypeScript + Tailwind CSS + Radix UI Primitive + Electron\n"
            + "meta:\n  status: \"已定制\"\n");
        var (_, json) = BuildRecipe("vueElectron");

        var result = _replayer.Replay(json, _tempDir);

        Assert.DoesNotContain(result.Files, file => file.Output == "design-system.yaml");
        Assert.Contains(result.Notes, note =>
            note.Contains("React + TypeScript + Tailwind CSS + Radix UI Primitive + Electron", StringComparison.Ordinal)
            && note.Contains("Vue 3 + TypeScript + Element Plus + ECharts + Pinia + Electron", StringComparison.Ordinal)
            && note.Contains("技术栈描述", StringComparison.Ordinal)
            && note.Contains("不同，请核对", StringComparison.Ordinal));
    }

    [Fact]
    public void 组件集合与当前manifest不一致时报错_不静默生成()
    {
        var (_, json) = BuildRecipe("reactLinkdotNet");
        var tampered = json.Replace(
            "\"component_ids\": [",
            "\"component_ids\": [\n    \"ghost-component\",",
            StringComparison.Ordinal);

        var ex = Assert.Throws<InvalidOperationException>(() => _replayer.Replay(tampered, _tempDir));
        Assert.Contains("配方与当前规则版本不一致", ex.Message);
        Assert.Contains("ghost-component", ex.Message);
    }

    [Fact]
    public void 能力子集按配方重放_关闭doc后无doc文件()
    {
        var (_, json) = BuildRecipe("reactElectron", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "infra" });
        var result = _replayer.Replay(json, _tempDir);

        Assert.DoesNotContain(result.Files, file => file.Output == "doc-AGENTS.md");
        Assert.DoesNotContain(result.Files, file => file.Output == "design-system.yaml");
        var expectedFiles = RenderCase("reactElectron", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "infra" });
        Assert.Equal(expectedFiles.Select(file => file.Output), result.Files.Select(file => file.Output));
        // 配方中无 doc，根导航也不得引用
        var root = result.Files.First(file => file.Output == "AGENTS.md").Content;
        Assert.DoesNotContain("doc-AGENTS.md", root);
    }

    [Fact]
    public void 能力全关配方重放_保持全关不回退默认()
    {
        // 用户显式关闭全部可选能力时配方写 "features": []：重放/升级必须保持全关，
        // 不得因数组为空回退默认能力集（否则已关闭的 doc / infra / design-system 会在升级时复活）
        var (_, json) = BuildRecipe("reactElectron", new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        var result = _replayer.Replay(json, _tempDir);

        Assert.DoesNotContain(result.Files, file => file.Output == "doc-AGENTS.md");
        Assert.DoesNotContain(result.Files, file => file.Output == "infra-AGENTS.md");
        Assert.DoesNotContain(result.Files, file => file.Output == "design-system.yaml");
        var expectedFiles = RenderCase("reactElectron", new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        Assert.Equal(expectedFiles.Select(file => file.Output), result.Files.Select(file => file.Output));
        // 回写配方同样保持全关记录，下次升级不复活
        Assert.NotNull(result.Record.Features);
        Assert.Empty(result.Record.Features);
    }

    [Fact]
    public void 仅有profileId的旧配方无features字段_交互补选()
    {
        // 字段引入前的旧配方没有 features 键，必须补选而不是静默启用默认能力。
        var json = """
            {
              "schema_version": 1,
              "manifest_version": "1.40.0",
              "generated_at": "2026-09-01T10:00:00+08:00",
              "mode": "classic",
              "profile_id": "reactElectron",
              "files": []
            }
            """;
        var result = _replayer.PlanUpgrade(json, _tempDir, new ScriptedConsoleUi()).Replay;
        Assert.Empty(result.Record.Features!);
        Assert.DoesNotContain(result.Files, file => file.Output == "doc-AGENTS.md");
    }

    [Fact]
    public void 非法组合配方被组合器拒绝()
    {
        var json = """
            {
              "schema_version": 1,
              "manifest_version": "1.51.0",
              "mode": "wizard",
              "profile_id": "",
              "selection": { "form": "web", "shell": "electron", "frontend": "react", "backend": "none" },
              "features": [],
              "files": []
            }
            """;

        var ex = Assert.Throws<InvalidOperationException>(() => _replayer.Replay(json, _tempDir));
        Assert.Contains("违反约束", ex.Message);
    }

    [Fact]
    public void 无selection且无profileId的配方报错()
    {
        var json = """
            {
              "schema_version": 1,
              "manifest_version": "1.51.0",
              "mode": "wizard",
              "features": [],
              "files": []
            }
            """;

        var ex = Assert.Throws<InvalidOperationException>(() => _replayer.Replay(json, _tempDir));
        Assert.Contains("无法重建组合选择", ex.Message);
    }

    [Fact]
    public void 配方版本新于当前内容包_拒绝重放防止正文回退()
    {
        // 会话内更新内容包未生效（或引擎与内容包版本倒挂）时，配方版本可能新于当前 manifest：
        // 继续重放会把正文回退到旧版并把配方版本回写降级，必须在两个重放入口都显式拒绝
        var (_, json) = BuildRecipe("reactOnly");
        var tampered = json.Replace(
            $"\"manifest_version\": \"{_manifest.Vars.Version}\"",
            "\"manifest_version\": \"999.0.0\"",
            StringComparison.Ordinal);

        var ex = Assert.Throws<InvalidOperationException>(() => _replayer.PlanUpgrade(tampered, _tempDir));
        Assert.Contains("回退", ex.Message);
        Assert.Contains("999.0.0", ex.Message);
        Assert.Throws<InvalidOperationException>(() => _replayer.Replay(tampered, _tempDir));
    }

    [Fact]
    public void 配方版本旧于当前内容包_正常升级重放并提示更新()
    {
        var (_, json) = BuildRecipe("reactOnly");
        var tampered = json.Replace(
            $"\"manifest_version\": \"{_manifest.Vars.Version}\"",
            "\"manifest_version\": \"0.0.9\"",
            StringComparison.Ordinal);

        var result = _replayer.Replay(tampered, _tempDir);

        Assert.Contains(result.Notes, note =>
            note.Contains("0.0.9", StringComparison.Ordinal)
            && note.Contains("规则内容有更新", StringComparison.Ordinal));
        Assert.Equal(_manifest.Vars.Version, result.Record.ManifestVersion);
    }

    // ---------- --upgrade：本地修改检测 ----------

    private List<PlannedFile> WriteGeneratedFiles(string profileId)
    {
        var caseItem = _manifest.CompatibilityCases.First(item => item.Profile == profileId);
        var selection = new Selection
        {
            Dimensions = new Dictionary<string, string>(caseItem.Selection, StringComparer.Ordinal)
        };
        var plan = new CompositionPlanner(_manifest).Plan(selection);
        var files = _renderer.Plan(_manifest, plan, FeatureSelection.Defaults(_manifest, plan));
        foreach (var file in files)
            File.WriteAllText(Path.Combine(_tempDir, file.Output), file.Content);
        return files;
    }

    private string BuildRecipeJson(string profileId, IReadOnlyList<PlannedFile> files, bool withHashes)
    {
        var caseItem = _manifest.CompatibilityCases.First(item => item.Profile == profileId);
        var selection = new Selection
        {
            Dimensions = new Dictionary<string, string>(caseItem.Selection, StringComparer.Ordinal)
        };
        var plan = new CompositionPlanner(_manifest).Plan(selection);
        var record = RecipeRecorder.BuildComposition(
            _manifest, selection, plan.ComponentIds, "wizard",
            new Dictionary<string, string>(), new Dictionary<string, string>(),
            FeatureSelection.Defaults(_manifest, plan), files);
        if (!withHashes)
            record = new RecipeRecord
            {
                SchemaVersion = record.SchemaVersion,
                ManifestVersion = record.ManifestVersion,
                GeneratedAt = record.GeneratedAt,
                Mode = record.Mode,
                ProfileId = record.ProfileId,
                ProfileLabel = record.ProfileLabel,
                Family = record.Family,
                Selection = record.Selection,
                ComponentIds = record.ComponentIds,
                Answers = record.Answers,
                AnswerSources = record.AnswerSources,
                Features = record.Features,
                FileHashes = null,
                Files = record.Files
            };
        return JsonSerializer.Serialize(record, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
    }

    [Fact]
    public void 升级_未修改时全部文件纳入写入()
    {
        var files = WriteGeneratedFiles("reactOnly");
        var json = BuildRecipeJson("reactOnly", files, withHashes: true);

        var upgrade = _replayer.PlanUpgrade(json, _tempDir);

        Assert.True(upgrade.HashDetectable);
        Assert.Empty(upgrade.ModifiedFiles);
        Assert.Empty(upgrade.SkippedFiles);
        Assert.Equal(files.Count, upgrade.FilesToWrite.Count);
    }
    [Fact]
    public void 升级_文件被换行符转换但内容未修改_不误判为本地修改()
    {
        // Windows 上 git autocrlf / 编辑器会把 LF 落盘为 CRLF：内容寻址比对前必须先归一化换行
        var files = WriteGeneratedFiles("reactOnly");
        var json = BuildRecipeJson("reactOnly", files, withHashes: true);
        foreach (var file in files)
            File.WriteAllText(Path.Combine(_tempDir, file.Output), file.Content.Replace("\n", "\r\n"));

        var upgrade = _replayer.PlanUpgrade(json, _tempDir);

        Assert.True(upgrade.HashDetectable);
        Assert.Empty(upgrade.ModifiedFiles);
        Assert.Empty(upgrade.SkippedFiles);
        Assert.Equal(files.Count, upgrade.FilesToWrite.Count);
    }

    [Fact]
    public void 升级_换行符转换后真有内容修改_仍能识别()
    {
        var files = WriteGeneratedFiles("reactOnly");
        var json = BuildRecipeJson("reactOnly", files, withHashes: true);
        var target = Path.Combine(_tempDir, "AGENTS.md");
        File.WriteAllText(target, File.ReadAllText(target).Replace("\n", "\r\n") + "<!-- 本地定制追加 -->\r\n");

        var upgrade = _replayer.PlanUpgrade(json, _tempDir);

        Assert.Contains("AGENTS.md", upgrade.ModifiedFiles);
        Assert.DoesNotContain(upgrade.FilesToWrite, file => file.Output == "AGENTS.md");
    }

    [Fact]
    public void 升级_本地修改的文件默认保留且配方沿用旧哈希()
    {
        var files = WriteGeneratedFiles("reactOnly");
        var json = BuildRecipeJson("reactOnly", files, withHashes: true);
        var target = Path.Combine(_tempDir, "AGENTS.md");
        File.WriteAllText(target, File.ReadAllText(target) + "\n<!-- 本地定制追加 -->\n");

        var upgrade = _replayer.PlanUpgrade(json, _tempDir);

        Assert.Contains("AGENTS.md", upgrade.ModifiedFiles);
        Assert.Contains("AGENTS.md", upgrade.SkippedFiles);
        Assert.DoesNotContain(upgrade.FilesToWrite, file => file.Output == "AGENTS.md");
        Assert.Equal(files.Count - 1, upgrade.FilesToWrite.Count);
        // 配方中被保留的文件沿用生成时的旧哈希，下次升级仍可检测
        Assert.Equal(
            RecipeRecorder.HashContent(files.First(file => file.Output == "AGENTS.md").Content),
            upgrade.Record.FileHashes!["AGENTS.md"]);
    }

    [Fact]
    public void 升级_旧配方无哈希_不可检测并按配方重放()
    {
        var files = WriteGeneratedFiles("reactOnly");
        var json = BuildRecipeJson("reactOnly", files, withHashes: false);

        var upgrade = _replayer.PlanUpgrade(json, _tempDir);

        Assert.False(upgrade.HashDetectable);
        Assert.Empty(upgrade.ModifiedFiles);
        Assert.Equal(files.Count, upgrade.FilesToWrite.Count);
    }

    [Fact]
    public void 配方记录的哈希与生成内容一致()
    {
        var content = "# 测试内容\n中文与 emoji 🔒";
        Assert.Equal(RecipeRecorder.HashContent(content), RecipeRecorder.HashContent(content));
        Assert.NotEqual(RecipeRecorder.HashContent(content), RecipeRecorder.HashContent(content + "x"));
        Assert.Equal(64, RecipeRecorder.HashContent(content).Length);
    }

    [Fact]
    public void 重放_配方带技能勾选_记录保持skills字段()
    {
        // 技能勾选随配方重放：重写记录保留 skills / skill_targets，供升级与重放路径同步技能
        var (record, json) = BuildRecipe("vueWailsExe");
        var skillJson = JsonSerializer.Serialize(
            RecipeRecorder.WithSkills(record, new[] { "brainstorming" }, new[] { "codex", "claude" }),
            new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

        var result = _replayer.Replay(skillJson, _tempDir);

        Assert.Equal(new[] { "brainstorming" }, result.Record.Skills);
        Assert.Equal(new[] { "claude", "codex" }, result.Record.SkillTargets);
    }

    [Fact]
    public void 旧pi与Codex合并同步范围且保留已排除的本地副本()
    {
        var (record, _) = BuildRecipe("vueWailsExe");
        var source = RecipeRecorder.WithSkills(record, ["brainstorming", "aspnet-core", "run-tests"],
            ["codex", "PI", "claude"], ["pi/brainstorming", "codex/aspnet-core", "codex/run-tests", "claude/run-tests"]);
        var local = Directory.CreateDirectory(Path.Combine(_tempDir, ".agents/skills/run-tests"));
        File.WriteAllText(Path.Combine(local.FullName, "SKILL.md"), "本地版本");

        var merged = _replayer.Replay(JsonSerializer.Serialize(source), _tempDir).Record;
        Assert.Equal(["claude", "codex"], merged.SkillTargets);
        Assert.Equal(["claude/run-tests", "codex/run-tests"], merged.SkillExclusions);
        var plan = _replayer.PlanUpgrade(source, _tempDir);
        Assert.Equal(merged.SkillTargets, plan.Record.SkillTargets);
        Assert.Equal(merged.SkillExclusions, plan.Record.SkillExclusions);
        var writes = SkillUpgrade.Prepare(_tempDir, plan.Record, new SkillsStore(), null).Writes;
        Assert.Equal(["codex/aspnet-core", "codex/brainstorming"],
            writes.Where(item => item.Target.Id == "codex").Select(item => item.Key).Order());
    }

    [Fact]
    public void 写作和界面技能改名保留各工具排除项()
    {
        var (record, _) = BuildRecipe("reactLinkdotNet");
        var source = RecipeRecorder.WithSkills(record,
            ["wechat-writer", "ui-ux-pro-max", "redesign-existing-projects"],
            ["codex", "claude"], ["codex/wechat-writer", "claude/ui-ux-pro-max", "claude/redesign-existing-projects"]);
        var upgraded = _replayer.PlanUpgrade(source, _tempDir).Record;
        Assert.Equal(["ui-design-review", "writer"], upgraded.Skills);
        Assert.Equal(["claude/ui-design-review", "codex/writer"], upgraded.SkillExclusions);
        var replay = _replayer.Replay(JsonSerializer.Serialize(upgraded), _tempDir);
        Assert.Equal(upgraded.Skills, replay.Record.Skills);
        Assert.Equal(upgraded.SkillExclusions, replay.Record.SkillExclusions);
    }

    [Fact]
    public void 旧测试与界面技能按工具迁移且退役入口不扩选其他技能()
    {
        var (record, _) = BuildRecipe("dotnet-layered");
        var source = RecipeRecorder.WithSkills(record,
            ["filter-syntax", "platform-detection", "test-gap-analysis", "test-analysis-extensions",
             "weather-advisor", "redesign-existing-projects"],
            ["claude", "codex"], ["claude/platform-detection", "claude/filter-syntax", "codex/weather-advisor",
             "claude/test-analysis-extensions", "codex/redesign-existing-projects", "codex/test-gap-analysis"]);
        var upgraded = _replayer.PlanUpgrade(source, _tempDir).Record;
        Assert.Equal(["run-tests", "test-gap-analysis", "ui-design-review"], upgraded.Skills);
        Assert.Equal(["claude/run-tests", "codex/test-gap-analysis", "codex/ui-design-review"], upgraded.SkillExclusions);
        var replay = _replayer.Replay(JsonSerializer.Serialize(upgraded), _tempDir);
        Assert.Equal(upgraded.Skills, replay.Record.Skills);
        Assert.Equal(upgraded.SkillExclusions, replay.Record.SkillExclusions);
        Assert.Equal(source.Skills, _replayer.PlanUpgrade(source, _tempDir, editFeatures: true).Record.Skills);
    }

    [Fact]
    public void 合并漫画编剧时按工具去重且保留其他技能的排除项()
    {
        var (record, _) = BuildRecipe("xiaohongshu-comic");
        var source = RecipeRecorder.WithSkills(record,
            ["comic-gag-story", "cognitive-path-comic-content", "comic-story-master", "baoyu-comic"],
            ["claude", "codex", "zcode"], ["codex/comic-story-master", "zcode/comic-story-master",
                "zcode/comic-gag-story", "zcode/cognitive-path-comic-content", "claude/baoyu-comic"]);

        var merged = _replayer.PlanUpgrade(source, _tempDir).Record;
        Assert.Equal(new[] { "baoyu-comic", "comic-story-master" }, merged.Skills);
        Assert.Equal(new[] { "claude/baoyu-comic", "zcode/comic-story-master" }, merged.SkillExclusions);
        var replay = _replayer.Replay(JsonSerializer.Serialize(merged), _tempDir);
        Assert.Equal(merged.Skills, replay.Record.Skills);
        Assert.Equal(merged.SkillExclusions, replay.Record.SkillExclusions);
        Assert.Equal(source.Skills, _replayer.PlanUpgrade(source, _tempDir, editFeatures: true).Record.Skills);
    }

    [Theory]
    [InlineData("cognitive-path-comic-content")]
    [InlineData("comic-gag-story")]
    public void 单独选过旧技能也能重放且本地同名技能不被覆盖(string old)
    {
        var (record, _) = BuildRecipe("xiaohongshu-comic");
        var source = RecipeRecorder.WithSkills(record, [old], ["codex", "claude", "zcode"], [$"zcode/{old}"]);
        void Install(string root, string id)
        {
            var folder = Directory.CreateDirectory(Path.Combine(_tempDir, root, "skills", id));
            File.WriteAllText(Path.Combine(folder.FullName, "SKILL.md"), "本地版本");
        }
        Install(".agents", old);
        Install(".claude", old);
        Install(".zcode", old);
        Install(".claude", "comic-story-master");

        var merged = _replayer.Replay(JsonSerializer.Serialize(source), _tempDir).Record;
        Assert.Equal(new[] { "comic-story-master" }, merged.Skills);
        Assert.Equal(new[] { "claude/comic-story-master", "zcode/comic-story-master" }, merged.SkillExclusions);
        var store = new SkillsStore();
        var item = Assert.Single(SkillMigration.RetiredCopies(_manifest, source, merged, _tempDir, store));
        Assert.False(item.Untouched);
        Assert.Equal(new[] { "codex" }, item.SkillTargets);
        Assert.Equal("codex/comic-story-master", Assert.Single(SkillUpgrade.Prepare(_tempDir, merged, store, null).Writes).Key);
    }

    [Fact]
    public void 升级_技能跳过记录随配方保留()
    {
        var (record, _) = BuildRecipe("reactOnly");
        var withSkills = RecipeRecorder.WithSkills(record, new[] { "brainstorming" },
            new[] { "codex", "claude" }, new[] { "codex/brainstorming" });
        var result = _replayer.PlanUpgrade(JsonSerializer.Serialize(withSkills), _tempDir);
        Assert.Equal(new[] { "codex/brainstorming" }, result.Record.SkillExclusions);
    }

    [Fact]
    public void 调整配置_新增能力遇到未记录的文件时预警且可以取消()
    {
        var (record, _) = BuildRecipe("dotnet-layered", new HashSet<string>());
        new RecipeRecorder().Write(_tempDir, record);
        var doc = Path.Combine(_tempDir, "doc-AGENTS.md");
        File.WriteAllText(doc, "已有的项目约定");
        var ui = new ScriptedConsoleUi(1, null, null);
        var exit = UpgradeFlow.Run(_manifest, new ResourceStore(), new SkillsStore(), ui, _tempDir,
            force: false, interactive: true, editFeatures: true);
        Assert.Equal(0, exit);
        Assert.Contains(ui.Lines, line => line.Contains("旧配方未记录的同名文件"));
        Assert.Equal("已有的项目约定", File.ReadAllText(doc));
        Assert.Empty(RecipeReplayer.TryReadRecipe(_tempDir)!.Features!);
    }

    [Fact]
    public void 交互升级_确认前提示技能冲突_保留后写入排除记录()
    {
        var (record, _) = BuildRecipe("reactOnly");
        var withSkills = RecipeRecorder.WithSkills(record, new[] { "brainstorming" }, new[] { "codex" });
        File.WriteAllText(Path.Combine(_tempDir, RecipeRecorder.RecordFileName), JsonSerializer.Serialize(withSkills));
        var skillDir = Path.Combine(_tempDir, ".agents", "skills", "brainstorming");
        Directory.CreateDirectory(skillDir);
        File.WriteAllText(Path.Combine(skillDir, "SKILL.md"), "本地技能");
        var ui = new ScriptedConsoleUi(0, 0);

        var exit = UpgradeFlow.Run(_manifest, new ResourceStore(), new SkillsStore(), ui, _tempDir, false, true);

        Assert.Equal(0, exit);
        Assert.Contains("如何处理已有 Skills？", ui.Titles);
        Assert.Equal("本地技能", File.ReadAllText(Path.Combine(skillDir, "SKILL.md")));
        var saved = RecipeRecordFromJson(File.ReadAllText(Path.Combine(_tempDir, RecipeRecorder.RecordFileName)));
        Assert.Contains("codex/brainstorming", saved.SkillExclusions!);
    }

    [Fact]
    public void 交互升级_可恢复此前排除的技能并再次确认覆盖()
    {
        var (record, _) = BuildRecipe("reactOnly");
        var withSkills = RecipeRecorder.WithSkills(record, new[] { "brainstorming" },
            new[] { "codex" }, new[] { "codex/brainstorming" });
        var recipePath = Path.Combine(_tempDir, RecipeRecorder.RecordFileName);
        File.WriteAllText(recipePath, JsonSerializer.Serialize(withSkills));
        var skillDir = Path.Combine(_tempDir, ".agents", "skills", "brainstorming");
        Directory.CreateDirectory(skillDir);
        File.WriteAllText(Path.Combine(skillDir, "SKILL.md"), "本地技能");
        // 勾选恢复、确认多选，再选择覆盖同名技能并确认升级。
        var ui = new ScriptedConsoleUi(1, null, 1, 0);

        var exit = UpgradeFlow.Run(_manifest, new ResourceStore(), new SkillsStore(), ui, _tempDir, false, true);

        Assert.Equal(0, exit);
        Assert.Contains(ui.Titles, title => title.Contains("此前保留的 Skills"));
        Assert.Contains("如何处理已有 Skills？", ui.Titles);
        Assert.NotEqual("本地技能", File.ReadAllText(Path.Combine(skillDir, "SKILL.md")));
        Assert.Empty(RecipeRecordFromJson(File.ReadAllText(recipePath)).SkillExclusions!);
    }

    [Fact]
    public void 交互升级_恢复技能后取消_不写入配方或覆盖技能()
    {
        var (record, _) = BuildRecipe("reactOnly");
        var withSkills = RecipeRecorder.WithSkills(record, new[] { "brainstorming" },
            new[] { "codex" }, new[] { "codex/brainstorming" });
        var recipePath = Path.Combine(_tempDir, RecipeRecorder.RecordFileName);
        var json = JsonSerializer.Serialize(withSkills);
        File.WriteAllText(recipePath, json);
        var skillDir = Path.Combine(_tempDir, ".agents", "skills", "brainstorming");
        Directory.CreateDirectory(skillDir);
        File.WriteAllText(Path.Combine(skillDir, "SKILL.md"), "本地技能");

        var exit = UpgradeFlow.Run(_manifest, new ResourceStore(), new SkillsStore(),
            new ScriptedConsoleUi(1, null, null), _tempDir, false, true);

        Assert.Equal(0, exit);
        Assert.Equal(json, File.ReadAllText(recipePath));
        Assert.Equal("本地技能", File.ReadAllText(Path.Combine(skillDir, "SKILL.md")));
    }

    [Fact]
    public void 升级_本地修改保留时技能字段不丢失()
    {
        var files = WriteGeneratedFiles("reactOnly");
        var json = BuildRecipeJson("reactOnly", files, withHashes: true);
        var recipe = RecipeRecordFromJson(json);
        var skillJson = JsonSerializer.Serialize(
            RecipeRecorder.WithSkills(recipe, new[] { "summarize" }, new[] { "zcode" }),
            new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

        // 本地修改一个文件，升级默认保留它；技能勾选不受影响地写入新配方
        var firstRule = files[0].Output;
        File.WriteAllText(Path.Combine(_tempDir, firstRule), "本地修改过");

        var upgrade = _replayer.PlanUpgrade(skillJson, _tempDir);

        Assert.Contains(firstRule, upgrade.SkippedFiles);
        Assert.Equal(new[] { "summarize" }, upgrade.Record.Skills);
        Assert.Equal(new[] { "zcode" }, upgrade.Record.SkillTargets);
    }

    private static RecipeRecord RecipeRecordFromJson(string json)
    {
        return JsonSerializer.Deserialize<RecipeRecord>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;
    }
}
