namespace RuleAssembler;

internal static class SkillsSyncFlow
{
    public static int Run(string directory, IConsoleUi ui, SkillsStore store, Manifest manifest, RecipeRecord recipe)
    {
        var skills = store.Discover();
        if (skills.Count == 0)
            return 0;
        var local = LocalSkill.Scan(directory, skills, store);
        var context = recipe.Selection is null ? null : new Selection { Dimensions = recipe.Selection };
        var recommended = SkillCatalog.Recommend(manifest, context, skills);
        var targets = recipe.SkillTargets;
        List<int>? picked = null;
        var pickSkills = true;
        while (true)
        {
            if (pickSkills)
            {
                var picker = SkillPicker.Create("勾选会补齐到所选工具，取消勾选会在确认后删除", manifest,
                    skills, local, recommended, true, picked);
                picked = ui.SelectSkills(picker).ToList();
            }
            var selected = picked!.Select(i => skills[i]).ToList();
            if (selected.Count == 0 && local.Count == 0 && recipe.Skills is not { Count: > 0 })
                return 0;
            var tools = SkillsImportFlow.ChooseTargets(ui, targets, sync: true);
            if (tools.Count == 0)
                return 0;
            targets = tools.Select(t => t.Id).ToList();
            var scoped = local.Where(copy => tools.Contains(copy.Target)).ToList();
            var removals = scoped.Where(copy => !selected.Contains(copy.Skill)).ToList();
            var existing = scoped.Except(removals).ToList();
            var conflicts = existing.Where(copy => copy.Different).Select(copy => copy.Key).ToHashSet();
            var selection = SkillsImportFlow.ResolveConflicts(ui, selected, tools, conflicts);
            if (selection is null)
                return 0;
            selection = selection with { Unchanged = existing.Select(copy => copy.Key).Except(conflicts).ToHashSet() };
            var planned = SkillRecipeSync.Merge(recipe, store, selection, new HashSet<string>(), [], local);
            var retired = SkillMigration.ChooseRetired(ui, manifest, recipe, directory, store, selection);
            var choice = Review(ui, selection, existing, removals, retired, SkillRecipeSync.DescribeChanges(recipe, planned));
            if (choice is null)
                return 0;
            if (choice == 0)
                return Execute(directory, ui, store, recipe, selection, local, removals, retired: retired);
            pickSkills = choice == 1;
        }
    }

    private static int? Review(IConsoleUi ui, SkillsImportFlow.SkillImportSelection selection,
        List<LocalSkill> existing, List<LocalSkill> removals, List<string> retired, List<string> recipeChanges)
    {
        var installed = existing.Select(copy => copy.Key).ToHashSet();
        var writes = new List<string>();
        var overwrite = false;
        foreach (var tool in selection.Targets)
        {
            var added = 0;
            var updated = 0;
            foreach (var skill in selection.Skills)
            {
                var key = $"{tool.Id}/{skill.Id}";
                if (!selection.ShouldWrite(key))
                    continue;
                var replacing = installed.Contains(key);
                if (replacing)
                    updated++;
                else
                    added++;
                writes.Add($"{(replacing ? "覆盖" : "新增")}  {tool.RelativeRoot}/{skill.Id}");
            }
            overwrite |= updated > 0;
            var removed = removals.Count(copy => copy.Target == tool)
                + retired.Count(path => path.StartsWith(tool.RelativeRoot + "/")
                    || tool.LegacyRoot is not null && path.StartsWith(tool.LegacyRoot + "/"));
            ui.Line($"{tool.Label} · 新增 {added} · 更新 {updated} · 删除 {removed} · 保留 {selection.Skills.Count - added - updated}");
        }
        if (writes.Count + removals.Count + retired.Count + recipeChanges.Count == 0)
        {
            ui.Line("当前已是最新状态，未修改文件。");
            return null;
        }
        ui.Bullets(writes);
        ui.Bullets(retired.Select(path => $"删除旧目录  {path}"));
        ui.Bullets(existing.Where(copy => copy.Legacy && selection.ShouldWrite(copy.Key)).Select(copy => $"迁移后清理  {copy.RelativePath}"));
        ui.Bullets(removals.Select(copy => $"删除  {copy.RelativePath}" + (copy.Different ? "（含本地差异）" : "")));
        if (recipeChanges.Count > 0)
        {
            ui.Head("配方变更");
            ui.Bullets(recipeChanges);
        }
        var destructive = overwrite || removals.Count + retired.Count > 0;
        var recipeOnly = writes.Count == 0 && removals.Count == 0;
        return ui.Review(destructive ? "覆盖和删除会丢弃目录内的本地修改，是否执行？" : "确认以上变更？",
            [new("确认执行", ""), new("返回调整技能", ""), new("返回调整工具", "")], destructive || recipeOnly);
    }

    internal static int Execute(string directory, IConsoleUi ui, SkillsStore store, RecipeRecord recipe,
        SkillsImportFlow.SkillImportSelection selection, List<LocalSkill> local, List<LocalSkill> removals, bool append = false,
        List<string>? retired = null)
    {
        try
        {
            using var changes = new ProjectChanges(directory);
            var result = SkillsImportFlow.ImportSelected(directory, selection, store, changes);
            var retained = new List<LocalSkill>();
            retired ??= [];
            var deleted = 0;
            if (result.Failed.Count > 0 && removals.Count + retired.Count > 0)
            {
                ui.Line("部分技能导入失败，未执行删除。");
                retained = removals;
            }
            else
            {
                foreach (var path in removals.Select(copy => copy.RelativePath).Concat(retired))
                    changes.RemoveSkill(path);
                deleted = removals.Count + retired.Count;
            }
            changes.Commit(SkillRecipeSync.Merge(recipe, store, selection, result.Failed, retained, local, append), "minimal");
            ui.Line($"已更新配方，删除 {deleted} 个技能目录。");
            return result.Report();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ui.Line($"同步失败，已尝试恢复本次变动。{ex.Message}");
            return 1;
        }
    }
}
