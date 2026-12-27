namespace RuleAssembler;

// 按「工具/技能」合并本次变动，最终再编码为配方的两张列表和排除项。
// 例如只给 ZCode 新增 A 时，原来仅使用 B 的 Codex 不能在下次重放时收到 A。
internal static class SkillRecipeSync
{
    public static RecipeRecord Merge(
        RecipeRecord recipe, SkillsStore store, SkillsImportFlow.SkillImportSelection selection,
        IReadOnlySet<string> failed,
        IReadOnlyList<LocalSkill> retained, IReadOnlyList<LocalSkill> local, bool append = false)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var excluded = new HashSet<string>(recipe.SkillExclusions ?? [], comparer);
        var scoped = selection.Targets.Select(target => target.Id).ToHashSet(comparer);
        var preserved = retained.Select(copy => copy.Key).Concat(failed).ToHashSet(comparer);
        var installed = local.Select(copy => copy.Key).ToHashSet(comparer);
        var pairs = new Dictionary<string, (string Target, string Skill)>(comparer);
        foreach (var target in recipe.SkillTargets ?? [])
        foreach (var skill in recipe.Skills ?? [])
        {
            if (string.IsNullOrWhiteSpace(target) || string.IsNullOrWhiteSpace(skill))
                continue;
            // 本次所选工具的内置技能按最终勾选重建，避免配方里已缺失的旧副本在升级时复活。
            var key = $"{target}/{skill}";
            // 无本地副本的排除项仅用于阻止交叉安装，不应单独保留已经清空的技能或工具。
            if (excluded.Contains(key) && !installed.Contains(key) && store.Find(skill) is not null)
                continue;
            if (append || !scoped.Contains(target) || preserved.Contains(key) || store.Find(skill) is null)
                pairs[key] = (target, skill);
        }

        foreach (var target in selection.Targets)
        foreach (var skill in selection.Skills)
        {
            var key = $"{target.Id}/{skill.Id}";
            if (failed.Contains(key))
                continue;
            pairs[key] = (target.Id, skill.Id);
            if (selection.SkipKeys?.Contains(key) == true)
                excluded.Add(key);
            else if (!selection.Unchanged.Contains(key))
                excluded.Remove(key);
        }

        return Encode(recipe, pairs, excluded);
    }

    public static RecipeRecord CarryForward(RecipeRecord fresh, RecipeRecord? previous, IEnumerable<LocalSkill> local,
        IEnumerable<StaleArtifact> removed)
    {
        if (previous is null)
            return fresh;
        var excluded = new HashSet<string>(previous.SkillExclusions ?? [], StringComparer.OrdinalIgnoreCase);
        var installed = local.Select(copy => copy.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var deleted = removed.Where(item => item.IsSkill)
            .SelectMany(item => item.SkillTargets.Select(id => $"{id}/{item.Name}")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var pairs = new Dictionary<string, (string Target, string Skill)>(StringComparer.OrdinalIgnoreCase);
        foreach (var target in previous.SkillTargets ?? [])
        foreach (var skill in previous.Skills ?? [])
        {
            var key = $"{target}/{skill}";
            if (!string.IsNullOrWhiteSpace(skill) && !string.IsNullOrWhiteSpace(target) && !deleted.Contains(key)
                && (!excluded.Contains(key) || installed.Contains(key)))
                pairs[key] = (target, skill);
        }
        return Encode(fresh with { ExtraFields = previous.ExtraFields }, pairs, excluded);
    }

    private static RecipeRecord Encode(RecipeRecord recipe, Dictionary<string, (string Target, string Skill)> pairs,
        IReadOnlySet<string> excluded)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var targets = pairs.Values.Select(pair => pair.Target).Distinct(comparer).ToList();
        var skills = pairs.Values.Select(pair => pair.Skill).Distinct(comparer).ToList();
        var exclusions = from target in targets
                         from skill in skills
                         let key = $"{target}/{skill}"
                         where !pairs.ContainsKey(key) || excluded.Contains(key)
                         select key;
        return RecipeRecorder.WithSkills(recipe, skills, targets, exclusions.ToList());
    }

    public static HashSet<string> Active(RecipeRecord record)
    {
        var keys = (from target in record.SkillTargets ?? []
                    from id in record.Skills ?? []
                    where !string.IsNullOrWhiteSpace(target) && !string.IsNullOrWhiteSpace(id)
                    select $"{target}/{id}").ToHashSet(StringComparer.OrdinalIgnoreCase);
        keys.ExceptWith(record.SkillExclusions ?? []);
        return keys;
    }

    public static List<string> DescribeChanges(RecipeRecord before, RecipeRecord after)
    {
        var old = Active(before);
        var current = Active(after);
        var changes = current.Except(old, old.Comparer).Select(key => $"纳入升级  {key}")
            .Concat(old.Except(current, old.Comparer).Select(key => $"停止升级  {key}")).ToList();
        if (changes.Count == 0 && (!Same(before.Skills, after.Skills) || !Same(before.SkillTargets, after.SkillTargets)
            || !Same(before.SkillExclusions, after.SkillExclusions)))
            changes.Add("更新配方中的工具与保留项记录");
        return changes;
    }

    private static bool Same(List<string>? left, List<string>? right) =>
        new HashSet<string>(left ?? [], StringComparer.OrdinalIgnoreCase).SetEquals(right ?? []);
}
