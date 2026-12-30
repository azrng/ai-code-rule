namespace RuleAssembler.Tests;

public sealed class SkillSourceTests
{
    [Fact]
    public void 逐项来源与在用技能一一对应且记录合并前身()
    {
        var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "..", "..", "..", "..", "..", "doc", "技能来源清单.md"));
        var rows = File.ReadLines(path)
            .SkipWhile(line => line != "## 逐项来源索引").Skip(1)
            .TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal))
            .Where(line => line.StartsWith("| `", StringComparison.Ordinal))
            .Select(line => line.Trim('|').Split('|', StringSplitOptions.TrimEntries))
            .ToDictionary(row => row[0].Trim('`'), StringComparer.Ordinal);
        var manifest = new ManifestLoader(new ResourceStore()).Load();
        Assert.Equal(manifest.Skills.Select(s => s.Id).Order(), rows.Keys.Order());
        foreach (var skill in manifest.Skills)
        {
            var row = rows[skill.Id];
            Assert.Equal(4, row.Length);
            Assert.All(row, field => Assert.False(string.IsNullOrWhiteSpace(field), skill.Id));
            foreach (var oldId in skill.Replaces)
                Assert.Contains(oldId, row[2]);
        }
    }
}
