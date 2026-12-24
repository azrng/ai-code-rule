using System.Text;

namespace RuleAssembler.Tests;

public sealed class GameProjectTests
{
    private readonly SkillsStore _skills = new();

    private string ReadSkill(string id, string path)
    {
        var skill = Assert.Single(_skills.Discover(), item => item.Id == id);
        var file = Assert.Single(_skills.ReadFiles(skill), item => item.RelativePath.Replace('\\', '/') == path);
        return Encoding.UTF8.GetString(file.Content);
    }

    [Fact]
    public void 游戏规则与制作台账及验收清单共用十一阶段()
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var selection = new Selection();
        selection.Dimensions["form"] = "game";
        selection.Dimensions["frontend"] = "react";
        selection.Dimensions["backend"] = "none";
        selection.Dimensions["shell"] = "none";
        selection.Dimensions["arch-style"] = "single";
        selection.Dimensions["blazor-flavor"] = "none";
        selection.Dimensions["ai-capability"] = "no";
        var plan = new CompositionPlanner(manifest).Plan(selection);
        var files = new RuleRenderer(resources).Plan(manifest, plan, FeatureSelection.Defaults(manifest, plan));
        var root = Assert.Single(files, file => file.Output == "AGENTS.md").Content;
        var game = Assert.Single(files, file => file.Output == "game-AGENTS.md").Content;
        var frontend = Assert.Single(files, file => file.Output == "frontend-AGENTS.md").Content;
        var make = ReadSkill("game-make", "SKILL.md");
        var template = ReadSkill("game-make", "pipeline-template.md");
        var checks = ReadSkill("game-qa", "checks.md");
        string[] stages = ["玩法创意", "核心循环", "新手引导", "难度曲线", "风格与 UI", "庆祝演出",
            "音频", "素材", "动画原则", "性能", "复盘"];
        for (var i = 0; i < stages.Length; i++)
        {
            var stage = $"{i + 1} {stages[i]}";
            Assert.Contains($"阶段 {stage}", root);
            Assert.Contains($"| {stage} |", game);
            Assert.Contains($"| {i + 1} | {stages[i]} |", make);
            Assert.Contains($"| {i + 1} | {stages[i]} |", template);
            Assert.Contains($"## {stages[i]}", checks);
        }
        Assert.Contains("阶段 0（设计审批）归入游戏阶段 1", root);
        Assert.Contains("## 阶段 2 起的游戏实现", frontend);
        Assert.Contains("阶段 1 玩法创意与设计已确认", frontend);
        Assert.DoesNotContain("阶段 0", game);
        foreach (var text in new[] { root, game, make, template, checks })
            Assert.Contains("3–5 分钟", text);
        foreach (var text in new[] { frontend, game, make, checks })
            Assert.Contains("目标平台真机", text);
        Assert.Contains("## <slug>", template);
        Assert.Contains("不可发布", ReadSkill("game-qa", "SKILL.md"));
    }

    [Fact]
    public void 制作与验收技能分别内嵌手感指南并共用台账()
    {
        var template = ReadSkill("game-make", "pipeline-template.md");
        Assert.Contains("试玩假设与反例", template);
        Assert.Contains("操作、预期与实际", template);
        foreach (var (id, path, index) in new[]
        {
            ("game-make", "references/game-feel.md", "stages.md"),
            ("game-qa", "game-feel.md", "checks.md")
        })
        {
            Assert.Contains($"({path})", ReadSkill(id, "SKILL.md"));
            Assert.Contains($"({path})", ReadSkill(id, index));
            var guide = ReadSkill(id, path);
            foreach (var topic in new[] { "44 × 44 CSS px", "拖动", "冷却", "破纪录", "静音", "降级" })
                Assert.Contains(topic, guide);
        }
    }

    [Fact]
    public void 游戏技能默认推荐三项且可选素材技能携带许可与工具()
    {
        var manifest = new ManifestLoader(new ResourceStore()).Load();
        var selection = new Selection();
        selection.Dimensions["form"] = "game";
        var skills = _skills.Discover();
        var recommended = SkillCatalog.Recommend(manifest, selection, skills).Select(i => skills[i].Id).ToList();
        foreach (var id in new[] { "game-make", "game-qa", "sakurai" })
            Assert.Contains(id, recommended);
        foreach (var id in new[] { "pixelfx", "sprite-stacking", "phaser-core", "phaser-arcade-physics" })
        {
            Assert.DoesNotContain(id, recommended);
            Assert.Contains($"name: {id}", ReadSkill(id, "SKILL.md"));
            Assert.Contains("Copyright", ReadSkill(id, "LICENSE"));
            Assert.Contains(id, ReadSkill("game-make", "SKILL.md"));
        }
        foreach (var id in new[] { "phaser-core", "phaser-arcade-physics" })
            Assert.Contains("awesome-gamedev-agent-skills", ReadSkill(id, "NOTICE"));
        Assert.NotEmpty(ReadSkill("phaser-core", "references/scene-flow.md"));
        Assert.NotEmpty(ReadSkill("phaser-arcade-physics", "references/bodies-and-collision.md"));
        Assert.NotEmpty(ReadSkill("pixelfx", "NOTICE.md"));
        Assert.NotEmpty(ReadSkill("sprite-stacking", "scripts/views_to_slices.py"));
        Assert.NotEmpty(ReadSkill("sprite-stacking", "scripts/viewer.html"));
    }
}
