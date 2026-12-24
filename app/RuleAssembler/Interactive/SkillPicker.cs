namespace RuleAssembler;

// 过滤只改变可见项。勾选始终以全部技能的下标保存，隐藏项不受全选、反选影响。
internal sealed class SkillPicker(
    string title, IReadOnlyList<UiChoice> choices, IReadOnlyList<SkillGroupChoice> groups,
    IReadOnlyList<int> selected, IReadOnlyList<int>? installed = null, IReadOnlyList<int>? recommended = null)
{
    public string Title => title;
    public IReadOnlyList<UiChoice> Choices => choices;
    public IReadOnlyList<SkillGroupChoice> Groups => groups;
    public HashSet<int> Checked { get; } = selected.ToHashSet();
    public List<int> Selected => Checked.Order().ToList();
    public string Search { get; set; } = "";
    public int Filter { get; set; }
    public static readonly string[] Filters = ["全部", "已安装", "未安装", "推荐", "已勾选"];

    public List<SkillGroupChoice> Visible() => groups
        .Select(group => new SkillGroupChoice(group.Title, group.SkillIndices.Where(Matches).ToList()))
        .Where(group => group.SkillIndices.Count > 0).ToList();

    private bool Matches(int index)
    {
        var choice = choices[index];
        if (Search.Length > 0 && !choice.Label.Contains(Search, StringComparison.OrdinalIgnoreCase)
            && !choice.Desc.Contains(Search, StringComparison.OrdinalIgnoreCase))
            return false;
        return Filter switch
        {
            1 => installed?.Contains(index) == true,
            2 => installed?.Contains(index) != true,
            3 => recommended?.Contains(index) == true,
            4 => Checked.Contains(index),
            _ => true
        };
    }

    public void Toggle(IReadOnlyList<int> indices)
    {
        if (indices.All(Checked.Contains))
            Checked.ExceptWith(indices);
        else
            Checked.UnionWith(indices);
    }

    internal static SkillPicker Create(string title, Manifest manifest, IReadOnlyList<SkillInfo> skills,
        IReadOnlyList<LocalSkill> local, IReadOnlyList<int> recommended, bool sync, IReadOnlyList<int>? previous = null)
    {
        var sources = local.ToLookup(copy => copy.Skill);
        var descriptions = manifest.Skills.ToLookup(def => def.Id, def => def.Desc, StringComparer.OrdinalIgnoreCase);
        var installed = Enumerable.Range(0, skills.Count).Where(i => sources.Contains(skills[i])).ToList();
        var choices = skills.Select(skill =>
        {
            var labels = sources[skill].Select(copy => copy.Legacy ? $"{copy.Target.Label} 旧目录" : copy.Target.Label);
            var prefix = sources.Contains(skill) ? $"已安装于 {string.Join("、", labels)} · " : "";
            if (sources[skill].Any(copy => copy.Different))
                prefix += "有差异 · ";
            var description = descriptions[skill.Id].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(description))
                description = skill.Description;
            return new UiChoice(skill.Id, prefix + SkillsImportFlow.TruncateDescription(description));
        }).ToList();
        var suggested = recommended.Except(sync ? installed : []).ToList();
        var first = sync ? installed.Concat(suggested).ToList() : suggested;
        var groups = SkillCatalog.BuildGroups(manifest, skills, first).ToList();
        if (sync && installed.Count > 0)
        {
            groups[0] = new SkillGroupChoice("本地已安装", installed);
            if (suggested.Count > 0)
                groups.Insert(1, new SkillGroupChoice("当前技术栈推荐", suggested));
        }
        return new SkillPicker(title, choices, groups, previous ?? (sync ? installed : recommended), installed, recommended);
    }
}
