namespace RuleAssembler.Tests;

public sealed class SkillsSyncFlowTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("rule-skills-sync-").FullName;
    private readonly SkillsStore _store = new();
    private readonly Manifest _manifest = new ManifestLoader(new ResourceStore()).Load();

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Marker(string target, string id) =>
        Path.Combine(_root, SkillTargets.Find(target)!.RelativeRoot, id, "SKILL.md");

    private void Install(string target, string id) =>
        new SkillImporter().Import(_root, [SkillTargets.Find(target)!], [_store.Find(id)!], _store);

    private int Sync(SyncUi ui, RecipeRecord recipe)
    {
        new RecipeRecorder().Write(_root, recipe);
        return SkillsSyncFlow.Run(_root, ui, _store, _manifest, recipe);
    }

    [Fact]
    public void 并集按实际目录去重并标注工具_保留勾选会补齐缺失副本()
    {
        Install("codex", "brainstorming");
        Install("zcode", "brainstorming");
        Install("zcode", "aspnet-core");
        var ui = new SyncUi();
        var recipe = new RecipeRecord
        {
            Skills = ["run-tests"], SkillTargets = ["codex", "zcode"],
            FileHashes = new() { ["AGENTS.md"] = "原哈希" }, ProfileId = "原组合"
        };
        Assert.Equal(0, Sync(ui, recipe));

        Assert.Equal(["aspnet-core", "brainstorming"], ui.Installed);
        Assert.Contains("Codex / OMP、ZCode", ui.Descriptions["brainstorming"]);
        Assert.Contains("ZCode", ui.Descriptions["aspnet-core"]);
        Assert.True(File.Exists(Marker("codex", "aspnet-core")));
        Assert.Contains(ui.Lines, line => line.Contains("新增") && line.Contains(".agents/skills/aspnet-core"));
        var saved = RecipeReplayer.TryReadRecipe(_root)!;
        Assert.Equal(ui.Installed, saved.Skills);
        Assert.Equal("原组合", saved.ProfileId);
        Assert.Equal("原哈希", saved.FileHashes!["AGENTS.md"]);
        Assert.False(File.Exists(Path.Combine(_root, "AGENTS.md")));
    }

    [Fact]
    public void 只勾选部分工具_增删与重放都不影响其他工具()
    {
        Install("codex", "brainstorming");
        Install("zcode", "brainstorming");
        var ui = new SyncUi { Skills = ["aspnet-core"], Targets = ["zcode"] };
        var recipe = new RecipeRecord { Skills = ["brainstorming"], SkillTargets = ["codex", "zcode"] };
        Assert.Equal(0, Sync(ui, recipe));

        var saved = RecipeReplayer.TryReadRecipe(_root)!;
        Assert.Equal(["codex/aspnet-core", "zcode/brainstorming"], saved.SkillExclusions);
        SkillsImportFlow.ImportRecordedSkills(_root, saved, _store);
        Assert.True(File.Exists(Marker("codex", "brainstorming")));
        Assert.True(File.Exists(Marker("zcode", "aspnet-core")));
        Assert.False(File.Exists(Marker("zcode", "brainstorming")));
        Assert.False(File.Exists(Marker("codex", "aspnet-core")));

        Assert.Equal(0, Sync(new SyncUi { Skills = [], Targets = ["zcode"] }, saved));
        var afterClear = RecipeReplayer.TryReadRecipe(_root)!;
        Assert.Equal(["codex"], afterClear.SkillTargets);
        Assert.Equal(["brainstorming"], afterClear.Skills);
    }

    [Fact]
    public void 全部取消勾选_仅清理内置技能和旧目录_保留自建和无标记目录()
    {
        var legacy = Path.Combine(_root, ".codex/skills/brainstorming");
        Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(legacy, "SKILL.md"), "旧技能");
        var custom = Marker("codex", "custom");
        Directory.CreateDirectory(Path.GetDirectoryName(custom)!);
        File.WriteAllText(custom, "自建");
        var other = Directory.CreateDirectory(Path.GetDirectoryName(Marker("codex", "aspnet-core"))!);
        var ui = new SyncUi { Skills = [] };
        Assert.Equal(0, Sync(ui, new RecipeRecord { Skills = ["brainstorming"], SkillTargets = ["codex"] }));

        Assert.Equal(["brainstorming"], ui.Installed);
        Assert.Contains(ui.Lines, line => line.Contains("删除") && line.Contains(".codex/skills/brainstorming"));
        Assert.False(Directory.Exists(legacy));
        Assert.Equal("自建", File.ReadAllText(custom));
        Assert.True(Directory.Exists(other.FullName));
        Assert.Null(RecipeReplayer.TryReadRecipe(_root)!.Skills);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 放弃最终确认或不选工具_不改动目录与配方(bool selectTarget)
    {
        Install("zcode", "brainstorming");
        var ui = new SyncUi { Skills = ["aspnet-core"], Targets = selectTarget ? ["zcode"] : [], Accept = false };
        Assert.Equal(0, Sync(ui, new RecipeRecord()));
        Assert.Equal(selectTarget, ui.Confirmed);
        Assert.True(File.Exists(Marker("zcode", "brainstorming")));
        Assert.False(File.Exists(Marker("zcode", "aspnet-core")));
        Assert.False(File.Exists(Path.Combine(_root, ".gitignore")));
        Assert.Null(RecipeReplayer.TryReadRecipe(_root)!.Skills);
    }

    [Fact]
    public void 保留本地改动_仍能补齐其他工具且重放不覆盖()
    {
        Install("zcode", "brainstorming");
        var extra = Path.Combine(Path.GetDirectoryName(Marker("zcode", "brainstorming"))!, "本地.md");
        File.WriteAllText(extra, "保留");
        var ui = new SyncUi { Targets = ["codex", "zcode"], ConflictChoice = 0 };
        Assert.Equal(0, Sync(ui, new RecipeRecord()));
        var saved = RecipeReplayer.TryReadRecipe(_root)!;
        Assert.Equal(["zcode/brainstorming"], saved.SkillExclusions);
        SkillsImportFlow.ImportRecordedSkills(_root, saved, _store);
        Assert.True(File.Exists(Marker("codex", "brainstorming")));
        Assert.Equal("保留", File.ReadAllText(extra));
    }

    [Fact]
    public void 新增失败时暂停删除并保留旧配方()
    {
        Install("zcode", "brainstorming");
        File.WriteAllText(Path.Combine(_root, ".agents"), "阻止写入");
        var ui = new SyncUi { Targets = ["codex", "zcode"], Skills = ["aspnet-core"] };
        Assert.Equal(1, Sync(ui, new RecipeRecord { Skills = ["brainstorming"], SkillTargets = ["zcode"] }));
        Assert.True(File.Exists(Marker("zcode", "brainstorming")));
        var saved = RecipeReplayer.TryReadRecipe(_root)!;
        Assert.Equal(["zcode"], saved.SkillTargets);
        Assert.Equal(["aspnet-core", "brainstorming"], saved.Skills);
    }

    [Fact]
    public void 内容和配方均未变化时不询问也不写入()
    {
        Install("zcode", "brainstorming");
        var ui = new SyncUi();
        Assert.Equal(0, Sync(ui, new RecipeRecord { Skills = ["brainstorming"], SkillTargets = ["zcode"] }));
        Assert.False(ui.Confirmed);
        Assert.Contains(ui.Lines, line => line.Contains("最新状态"));
        Assert.False(File.Exists(Path.Combine(_root, ".gitignore")));
    }

    [Fact]
    public void 仅配方变化也必须展示和确认()
    {
        Install("zcode", "brainstorming");
        var ui = new SyncUi { Accept = false };
        Assert.Equal(0, Sync(ui, new RecipeRecord { Skills = ["brainstorming", "aspnet-core"], SkillTargets = ["zcode"] }));
        Assert.True(ui.Confirmed);
        Assert.Contains(ui.Lines, line => line.Contains("停止升级") && line.Contains("zcode/aspnet-core"));
        Assert.Contains("aspnet-core", RecipeReplayer.TryReadRecipe(_root)!.Skills!);
    }

    [Fact]
    public void 换栈保留原有技能范围并排除确认清理的技能()
    {
        Install("zcode", "brainstorming");
        var old = new RecipeRecord { Skills = ["brainstorming", "aspnet-core"], SkillTargets = ["zcode", "codex"],
            SkillExclusions = ["zcode/brainstorming", "codex/aspnet-core"] };
        var saved = SkillRecipeSync.CarryForward(new RecipeRecord(), old, LocalSkill.Scan(_root, _store.Discover()),
            [new StaleArtifact("aspnet-core", "", false, true) { SkillTargets = ["zcode"] }]);
        Assert.Equal(["brainstorming"], saved.Skills);
        Assert.Equal(["zcode/brainstorming"], saved.SkillExclusions);
        Assert.Equal("codex/brainstorming", Assert.Single(SkillRecipeSync.Active(saved)));
    }

    [Fact]
    public void 升级跳过一致的副本且不把未安装的交叉组合当作保留项()
    {
        Install("codex", "brainstorming");
        Install("zcode", "aspnet-core");
        var record = new RecipeRecord { Skills = ["brainstorming", "aspnet-core"], SkillTargets = ["zcode", "codex"],
            SkillExclusions = ["zcode/brainstorming", "codex/aspnet-core"] };
        var ui = new ScriptedConsoleUi();
        var plan = SkillUpgrade.Prepare(_root, record, _store, ui);
        Assert.Empty(ui.Titles);
        Assert.Empty(plan.Writes);
        Assert.Same(record, plan.Record);
    }

    [Fact]
    public void 逐项覆盖只重写勾选的技能()
    {
        var ui = new ScriptedConsoleUi(2, 1, null);
        var result = SkillsImportFlow.ResolveConflicts(ui, [], [], new HashSet<string> { "codex/a", "zcode/b" });
        Assert.Equal("zcode/b", Assert.Single(result!.SkipKeys!));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void 升级后仅清理明确勾选且确认的同工具旧副本(bool pick, bool accept)
    {
        foreach (var tool in new[] { "codex", "zcode" })
        {
            Install(tool, "ui-design-review");
            var path = Marker(tool, "ui-ux-pro-max");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "本地修改");
        }
        var recipe = new RecipeRecord { Skills = ["ui-design-review"], SkillTargets = ["codex", "zcode"] };
        var ui = new SyncUi { Targets = ["codex"], PickRetired = pick, Accept = accept };
        Assert.Equal(0, Sync(ui, recipe));
        Assert.Equal(pick && accept, !File.Exists(Marker("codex", "ui-ux-pro-max")));
        Assert.True(File.Exists(Marker("zcode", "ui-ux-pro-max")));
        Assert.True(File.Exists(Marker("codex", "ui-design-review")));
        Assert.Equal(pick, ui.Confirmed);
    }

    private sealed class SyncUi : IConsoleUi
    {
        public string[]? Skills { get; init; }
        public string[]? Targets { get; init; }
        public bool PickRetired { get; init; }
        public bool Accept { get; init; } = true;
        public int? ConflictChoice { get; init; }
        public bool Confirmed { get; private set; }
        public List<string> Installed { get; private set; } = [];
        public Dictionary<string, string> Descriptions { get; private set; } = [];
        public List<string> Lines { get; } = [];

        public IReadOnlyList<int> ChooseManyGrouped(string title, IReadOnlyList<UiChoice> choices,
            IReadOnlyList<SkillGroupChoice> groups, IReadOnlyList<int> selected)
        {
            Assert.Equal("本地已安装", groups[0].Title);
            Assert.Equal(selected, groups[0].SkillIndices);
            Assert.Equal(Enumerable.Range(0, choices.Count), groups.SelectMany(g => g.SkillIndices).Order());
            Installed = selected.Select(i => choices[i].Label).ToList();
            Descriptions = choices.ToDictionary(c => c.Label, c => c.Desc);
            return Skills is null ? selected : Skills.Select(id => choices.ToList().FindIndex(c => c.Label == id)).ToList();
        }

        public IReadOnlyList<int> ChooseMany(string title, IReadOnlyList<UiChoice> choices, IReadOnlyList<int> selected)
        {
            if (title.Contains("可选清理"))
            {
                Assert.Empty(selected);
                Assert.Equal(".agents/skills/ui-ux-pro-max", Assert.Single(choices).Label);
                return PickRetired ? [0] : [];
            }
            return Targets is null ? selected : Targets.Select(id => SkillTargets.All.ToList().FindIndex(t => t.Id == id)).ToList();
        }

        public int? Choose(string title, string zeroHint, IReadOnlyList<UiChoice> choices) => ConflictChoice;
        public int? Review(string title, IReadOnlyList<UiChoice> choices, bool destructive)
            => Confirm(title, false) ? 0 : null;
        public bool Confirm(string prompt, bool defaultValue)
        {
            Assert.False(defaultValue);
            Confirmed = true;
            return Accept;
        }

        public void Head(string text) => Lines.Add(text);
        public void Line(string text) => Lines.Add(text);
        public void Bullets(IEnumerable<string> items) => Lines.AddRange(items);
        public void FileTable(string title, IEnumerable<string> files) => Lines.AddRange(files);
        public T WithProgress<T>(string label, Func<T> action) => action();
    }
}
