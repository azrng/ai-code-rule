namespace RuleAssembler;

// 配方里的排除项也用于表示某个工具从未安装该技能。只有磁盘已有的副本可以恢复同步。
internal sealed record SkillUpgrade(RecipeRecord Record, List<LocalSkill> Writes)
{
    public static SkillUpgrade Prepare(string directory, RecipeRecord record, SkillsStore store, IConsoleUi? ui)
    {
        var targets = SkillTargets.All.Where(t => record.SkillTargets?.Contains(t.Id, StringComparer.OrdinalIgnoreCase) == true).ToList();
        var skills = store.Discover().Where(s => record.Skills?.Contains(s.Id, StringComparer.OrdinalIgnoreCase) == true).ToList();
        foreach (var id in record.Skills ?? [])
            if (store.Find(id) is null)
                Console.WriteLine($"告警：当前版本未包含技能 {id}，跳过。");
        if (skills.Count == 0 || targets.Count == 0)
            return new(record, []);

        var local = LocalSkill.Scan(directory, skills).Where(copy => targets.Contains(copy.Target)).ToList();
        var excluded = new HashSet<string>(record.SkillExclusions ?? [], StringComparer.OrdinalIgnoreCase);
        var restorable = local.Select(copy => copy.Key).Where(excluded.Contains).Distinct().Order().ToList();
        if (ui is not null && restorable.Count > 0)
        {
            var picked = ui.ChooseMany("此前保留的 Skills，勾选可恢复同步，未勾选继续保留",
                restorable.Select(key => new UiChoice(key, "")).ToList(), []);
            excluded.ExceptWith(picked.Select(i => restorable[i]));
        }
        var writes = new List<LocalSkill>();
        var conflicts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var target in targets)
        foreach (var skill in skills)
        {
            var item = new LocalSkill(target, skill, $"{target.RelativeRoot}/{skill.Id}");
            if (excluded.Contains(item.Key))
                continue;
            var copies = local.Where(copy => copy.Key == item.Key).ToList();
            if (copies.Count > 0)
            {
                if (copies.All(copy => copy.Matches(directory, store)))
                    continue;
                conflicts.Add(item.Key);
            }
            writes.Add(item);
        }

        if (ui is not null && conflicts.Count > 0)
        {
            var selected = SkillsImportFlow.ResolveConflicts(ui, skills, targets, conflicts)
                ?? throw new OperationCanceledException();
            if (selected.SkipKeys is not null)
                excluded.UnionWith(selected.SkipKeys);
            writes.RemoveAll(item => excluded.Contains(item.Key));
        }
        ui?.Bullets(writes.Select(item => $"{(conflicts.Contains(item.Key) ? "覆盖" : "新增")}  {item.RelativePath}"));
        if (!excluded.SetEquals(record.SkillExclusions ?? []))
            record = RecipeRecorder.WithSkills(record, record.Skills, record.SkillTargets, excluded);
        return new(record, writes);
    }
}
