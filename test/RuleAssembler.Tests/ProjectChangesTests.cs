namespace RuleAssembler.Tests;

public sealed class ProjectChangesTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("rule-changes-").FullName;
    private readonly SkillsStore _store = new();
    private readonly SkillTarget _codex = SkillTargets.Find("codex")!;
    private string RecipePath => Path.Combine(_root, RecipeRecorder.RecordFileName);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void 配方只读时禁止开始同步()
    {
        File.WriteAllText(RecipePath, "{}");
        File.SetAttributes(RecipePath, FileAttributes.ReadOnly);
        try
        {
            var error = Assert.Throws<IOException>(() => new ProjectChanges(_root));
            Assert.Contains("未修改项目", error.Message);
            Assert.Empty(Directory.GetDirectories(_root));
        }
        finally { File.SetAttributes(RecipePath, FileAttributes.Normal); }
    }

    [Fact]
    public void 保存配方失败时恢复覆盖删除新增和忽略文件()
    {
        var original = Directory.CreateDirectory(Path.Combine(_root, ".agents/skills/brainstorming")).FullName;
        var deleted = Directory.CreateDirectory(Path.Combine(_root, ".zcode/skills/run-tests")).FullName;
        File.WriteAllText(Path.Combine(original, "SKILL.md"), "旧技能");
        File.WriteAllText(Path.Combine(deleted, "SKILL.md"), "待删除");
        File.WriteAllText(Path.Combine(_root, ".gitignore"), "原忽略规则");
        using (var changes = new ProjectChanges(_root))
        {
            changes.Install(_codex, _store.Find("brainstorming")!, _store);
            changes.Install(_codex, _store.Find("aspnet-core")!, _store);
            changes.RemoveSkill(".zcode/skills/run-tests");
            Assert.False(Directory.Exists(deleted));
            // 模拟预检通过后目标路径被占用，原子提交失败。
            Directory.CreateDirectory(RecipePath);
            var error = Record.Exception(() => changes.Commit(new RecipeRecord(), "minimal"));
            Assert.True(error is IOException or UnauthorizedAccessException);
        }

        Assert.Equal("旧技能", File.ReadAllText(Path.Combine(original, "SKILL.md")));
        Assert.Single(Directory.GetFiles(original));
        Assert.False(Directory.Exists(Path.Combine(_root, ".agents/skills/aspnet-core")));
        Assert.Equal("待删除", File.ReadAllText(Path.Combine(deleted, "SKILL.md")));
        Assert.Equal("原忽略规则", File.ReadAllText(Path.Combine(_root, ".gitignore")));
        Assert.Empty(Directory.GetDirectories(_root, ".rule-backup-*"));
    }

    [Fact]
    public void 未提交时无标记同名目录中的用户文件原样保留()
    {
        var path = Directory.CreateDirectory(Path.Combine(_root, ".agents/skills/aspnet-core")).FullName;
        File.WriteAllText(Path.Combine(path, "用户.md"), "保留");
        using (var changes = new ProjectChanges(_root))
            changes.Install(_codex, _store.Find("aspnet-core")!, _store);
        Assert.Equal("保留", File.ReadAllText(Path.Combine(path, "用户.md")));
        Assert.False(File.Exists(Path.Combine(path, "SKILL.md")));
    }
}
