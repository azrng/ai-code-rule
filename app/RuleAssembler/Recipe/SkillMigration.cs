namespace RuleAssembler;

// 技能合并时按工具迁移同步范围，避免把一个工具的勾选扩散到另一个工具。
internal static class SkillMigration
{
    // 旧 pi 配方改用共享目标。只迁移配方，不探测或清理 .pi 下的文件。
    public static RecipeRecord MergeAgentTargets(RecipeRecord record, string directory)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        bool IsAlias(string id) => comparer.Equals(id, "pi") || comparer.Equals(id, "omp");
        if (record.SkillTargets is not { } targets || !targets.Any(IsAlias))
            return record;

        var shared = SkillTargets.Find("codex")!;
        bool IsShared(string id) => IsAlias(id) || comparer.Equals(id, shared.Id);
        var sources = targets.Where(IsShared).ToList();
        var excluded = (record.SkillExclusions ?? []).Where(key => !string.IsNullOrWhiteSpace(key)).ToHashSet(comparer);
        var merged = excluded.Where(key => !IsShared(key.Split('/', 2)[0])).ToList();
        foreach (var id in (record.Skills ?? []).Where(SkillDefinition.IsShortId).Distinct(comparer))
        {
            // 合并两边实际勾选的技能。原 Codex 明确保留的本地副本不能被 pi 的勾选覆盖。
            var key = $"{shared.Id}/{id}";
            if (sources.All(t => excluded.Contains($"{t}/{id}"))
                || (excluded.Contains(key) && CopyPaths(directory, shared, id).Any()))
                merged.Add(key);
        }

        return record with
        {
            SkillTargets = targets.Select(t => IsShared(t) ? shared.Id : t).Distinct(comparer).Order().ToList(),
            SkillExclusions = merged.Count == 0 ? null : merged.Order().ToList()
        };
    }

    public static RecipeRecord Apply(Manifest manifest, RecipeRecord record, string directory, List<string> notes)
    {
        if (record.Skills is not { Count: > 0 } || record.SkillTargets is not { Count: > 0 })
            return record;

        var comparer = StringComparer.OrdinalIgnoreCase;
        var ids = record.Skills.ToHashSet(comparer);
        var excluded = (record.SkillExclusions ?? []).ToHashSet(comparer);
        var changed = false;
        var active = SkillRecipeSync.Active(record);
        // 已退役且没有唯一接替者的入口仅退出配方，不扩大勾选范围，不清理本地副本。
        foreach (var id in new[] { "weather-advisor", "test-analysis-extensions" })
        {
            if (manifest.Skills.Any(def => comparer.Equals(def.Id, id)) || !ids.Remove(id))
                continue;
            changed = true;
            foreach (var target in record.SkillTargets)
                excluded.Remove($"{target}/{id}");
            notes.Add(id == "weather-advisor"
                ? "weather-advisor 已下架，本地副本保留。"
                : "test-analysis-extensions 已随测试分析技能分发，不再单独同步，本地副本保留。");
        }
        foreach (var def in manifest.Skills.Where(def => def.Replaces is { Count: > 0 }))
        {
            var old = def.Replaces.Where(SkillDefinition.IsShortId).Where(ids.Contains)
                .Where(id => !manifest.Skills.Any(s => comparer.Equals(s.Id, id))).ToList();
            if (old.Count == 0)
                continue;

            changed = true;
            notes.Add($"技能 {string.Join("、", old)} 已并入 {def.Id}，旧目录不会自动删除。升级后可在「管理 Skills」核对并勾选清理。");
            ids.ExceptWith(old);
            var migrate = record.SkillTargets.Where(t => old.Any(id => active.Contains($"{t}/{id}"))).ToHashSet(comparer);
            if (migrate.Count > 0)
                ids.Add(def.Id);
            foreach (var target in record.SkillTargets)
            {
                var key = $"{target}/{def.Id}";
                foreach (var id in old)
                    excluded.Remove($"{target}/{id}");

                if (!ids.Contains(def.Id) || active.Contains(key))
                    continue;

                // 排除项可能仅为阻止跨工具安装。已有本地副本时保留，不能借合并覆盖它。
                var tool = SkillTargets.Find(target);
                if (migrate.Contains(target) && tool is not null && !CopyPaths(directory, tool, def.Id).Any())
                    excluded.Remove(key);
                else
                    excluded.Add(key);
            }
        }
        return changed ? RecipeRecorder.WithSkills(record, ids.ToList(), record.SkillTargets, excluded) : record;
    }

    // 只有旧配方实际同步且本次能接替的技能才提供清理选项，沿用未预选、提交成功后再删的流程。
    public static IEnumerable<StaleArtifact> RetiredCopies(Manifest manifest, RecipeRecord before, RecipeRecord after,
        string directory, SkillsStore store)
    {
        var previous = SkillRecipeSync.Active(before);
        var current = SkillRecipeSync.Active(after);
        foreach (var def in manifest.Skills.Where(def => def.Replaces is { Count: > 0 } && store.Find(def.Id) is not null))
        foreach (var id in def.Replaces.Where(SkillDefinition.IsShortId).Where(id => store.Find(id) is null))
        {
            var copies = (from t in SkillTargets.All
                          where previous.Contains($"{t.Id}/{id}") && !current.Contains($"{t.Id}/{id}")
                              && current.Contains($"{t.Id}/{def.Id}")
                          from path in CopyPaths(directory, t, id)
                          select (t.Id, path)).ToList();
            if (copies.Count == 0)
                continue;
            var paths = string.Join("、", copies.Select(copy => copy.path));
            yield return new StaleArtifact(id, $"已并入 {def.Id}，可能含本地修改：{paths}", false, true)
            {
                SkillTargets = copies.Select(copy => copy.Id).Distinct().ToList()
            };
        }
    }

    // 命令行升级后配方只记新名。旧目录可能是自建副本，逐路径提示，永不预选。
    public static List<string> ChooseRetired(IConsoleUi ui, Manifest manifest, RecipeRecord recipe,
        string directory, SkillsStore store, SkillsImportFlow.SkillImportSelection selection)
    {
        var active = SkillRecipeSync.Active(recipe);
        var choices = new List<UiChoice>();
        foreach (var target in selection.Targets)
        foreach (var def in manifest.Skills.Where(d => d.Replaces is { Count: > 0 }))
        {
            var key = $"{target.Id}/{def.Id}";
            if (!active.Contains(key) || !selection.Unchanged.Contains(key)
                || !selection.Skills.Any(s => s.Id == def.Id))
                continue;
            foreach (var id in def.Replaces.Where(SkillDefinition.IsShortId))
            {
                if (store.Find(id) is not null || recipe.Skills?.Contains(id, StringComparer.OrdinalIgnoreCase) == true)
                    continue;
                foreach (var path in CopyPaths(directory, target, id))
                    choices.Add(new(path, $"同名旧技能已并入 {def.Id}，请先检查本地修改"));
            }
        }
        if (choices.Count == 0)
            return [];
        return ui.ChooseMany("可选清理旧技能目录（来源未核实，默认全部保留）", choices, [])
            .Select(i => choices[i].Label).ToList();
    }

    private static IEnumerable<string> CopyPaths(string directory, SkillTarget target, string id) =>
        new[] { target.RelativeRoot, target.LegacyRoot }.Where(root => root is not null)
            .Select(root => $"{root}/{id}")
            .Where(path => File.Exists(PathGuard.GetPathWithin(directory, $"{path}/SKILL.md")));
}
