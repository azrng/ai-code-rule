namespace RuleAssembler;

// Skills 导入流：规则文件落盘后的可选导入勾选（交互路径）与配方技能同步（重放 / 升级路径）
internal static class SkillsImportFlow
{
    // Skills 导入勾选结果：技能与目标都是多选；SkipKeys 是「<targetId>/<skillId>」的跳过集合（保留本地同名技能）；
    // null 表示用户跳过导入（不写入配方）
    internal sealed record SkillImportSelection(
        IReadOnlyList<SkillInfo> Skills,
        IReadOnlyList<SkillTarget> Targets,
        IReadOnlySet<string>? SkipKeys);

    // Skills 导入：推荐优先展示；目标工具以配方记录预选，首次需主动勾选。
    // 同名技能先问覆盖还是跳过；任何一步取消或零勾选都视为跳过导入。
    // confirmEntry = false 跳过入口确认直接进技能多选；context = null 时不做推荐预选（无维度选择可依据）。
    internal static SkillImportSelection? OfferSkillsImport(
        IConsoleUi ui,
        SkillsStore skillsStore,
        Manifest manifest,
        Selection? context = null,
        bool confirmEntry = true,
        IReadOnlyList<string>? previousTargets = null)
    {
        var skills = skillsStore.Discover();
        if (skills.Count == 0)
            return null;

        if (confirmEntry)
        {
            var entry = ui.Choose(
                "是否导入 AI Skills（内置于生成器，免手动拷贝）？",
                "跳过，不导入",
                new List<UiChoice>
                {
                    new("选择 Skills 并导入", $"{skills.Count} 个内置技能，可选导入到 Codex / ZCode / Claude Code / pi")
                });
            if (entry is null)
                return null;
        }

        // 推荐预选：按本次组合的维度选择推导（检测 / 问答 / 经典入口一致口径），无上下文时全不勾
        var recommended = SkillCatalog.Recommend(manifest, context, skills);
        var groups = SkillCatalog.BuildGroups(manifest, skills, recommended);
        if (groups.Count == 1 && groups[0].Title == SkillCatalog.FallbackGroup)
            Console.WriteLine($"[pack] 告警：内容包缺少技能登记，全部技能归入「其他」且无推荐预选；请升级内容包后重试（当前 {manifest.Vars.Version}）");
        var picked = ui.ChooseManyGrouped(
            recommended.Count > 0
                ? $"选择要导入的 Skills（已按技术栈预选 {recommended.Count} 个，可调整，可多选）："
                : "选择要导入的 Skills（可多选）：",
            skills.Select(skill => new UiChoice(skill.Id, TruncateDescription(skill.Description))).ToList(),
            groups,
            recommended);
        if (picked.Count == 0)
        {
            Console.WriteLine("未勾选任何 Skill，跳过导入。");
            return null;
        }

        var targetDefaults = Enumerable.Range(0, SkillTargets.All.Count)
            .Where(index => previousTargets?.Contains(SkillTargets.All[index].Id, StringComparer.OrdinalIgnoreCase) == true)
            .ToList();
        var targetPicked = ui.ChooseMany(
            targetDefaults.Count > 0
                ? "选择导入到哪些工具（已预选上次记录的目标）："
                : "请选择至少一个导入目标（项目级目录，可多选）：",
            SkillTargets.All.Select(target => new UiChoice(target.Label, $"{target.RelativeRoot}/<skill>/")).ToList(),
            targetDefaults);
        if (targetPicked.Count == 0)
        {
            Console.WriteLine("未选择任何目标工具，跳过导入。");
            return null;
        }

        var selectedSkills = picked.Select(index => skills[index]).ToList();
        var selectedTargets = targetPicked.Select(index => SkillTargets.All[index]).ToList();

        // 同名冲突处置：追加导入的前提是同名技能显式确认；取消则整体放弃导入
        var conflicts = new SkillImporter().DetectConflicts(Environment.CurrentDirectory, selectedTargets, selectedSkills);
        IReadOnlySet<string>? skipKeys = null;
        if (conflicts.Count > 0)
        {
            Console.WriteLine($"检测到 {conflicts.Count} 个同名 Skills 已存在于目标目录：");
            foreach (var conflict in conflicts.Take(8))
            {
                var separator = conflict.IndexOf('/');
                Console.WriteLine($"  - [{conflict[..separator]}] {conflict[(separator + 1)..]}");
            }

            if (conflicts.Count > 8)
                Console.WriteLine($"  …等共 {conflicts.Count} 个");
            var overwrite = ui.Choose(
                "同名 Skills 如何处理？（未命中的新增技能照常导入）",
                "取消导入",
                new List<UiChoice>
                {
                    new("覆盖已存在的", "用完整内置版本替换本地同名技能目录，清理残留文件"),
                    new("跳过已存在的", "保留本地版本不动，只导入新增技能")
                });
            if (overwrite is null)
                return null;
            if (overwrite == 1)
                skipKeys = conflicts;
        }

        return new SkillImportSelection(selectedSkills, selectedTargets, skipKeys);
    }

    internal sealed record ImportResult(int Written, IReadOnlySet<string> Failed)
    {
        public RecipeRecord UpdateRecipe(RecipeRecord record, SkillImportSelection selection)
        {
            var retained = (from target in selection.Targets
                            from skill in selection.Skills
                            where !Failed.Contains($"{target.Id}/{skill.Id}")
                            select (Target: target.Id, Skill: skill.Id)).ToList();
            var targets = retained.Select(pair => pair.Target).Distinct().ToList();
            var skills = retained.Select(pair => pair.Skill).Distinct().ToList();
            var exclusions = from key in Failed.Concat(selection.SkipKeys?.AsEnumerable() ?? []).Distinct()
                             let parts = key.Split('/', 2)
                             where targets.Contains(parts[0]) && skills.Contains(parts[1])
                             select key;
            return RecipeRecorder.WithSkills(record, skills, targets, exclusions.ToList());
        }

        public int Report()
        {
            Console.WriteLine($"Skills 导入结束，已写入 {Written} 个文件。");
            if (Failed.Count == 0)
                return 0;

            Console.Error.WriteLine($"{Failed.Count} 项 Skills 导入失败。修正上述路径后，可从「仅导入 Skills」重试失败项。");
            return 1;
        }
    }

    internal static ImportResult ImportSelected(string directory, SkillImportSelection selection, SkillsStore store)
    {
        var importer = new SkillImporter();
        var failed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var written = importer.Import(directory, selection.Targets, selection.Skills, store, selection.SkipKeys,
            (key, error) =>
            {
                failed.Add(key);
                Console.Error.WriteLine($"Skills 导入失败 [{key}]：{error.Message}");
            });
        return new ImportResult(written, failed);
    }

    private static string TruncateDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return "（SKILL.md 未提供 description）";
        return description.Length <= 60 ? description : description[..60] + "…";
    }

    // 重放 / 升级路径的技能同步：配方记录了 skills + skill_targets 时按内置内容覆盖重放，
    // 技能或目标已不在当前版本生成器中时记告警跳过，不阻塞规则文件升级
    internal static int ImportRecordedSkills(string targetDirectory, RecipeRecord record, SkillsStore skillsStore)
    {
        if (record.Skills is not { Count: > 0 } || record.SkillTargets is not { Count: > 0 })
            return 0;

        var discovered = skillsStore.Discover();
        var skills = discovered
            .Where(skill => record.Skills.Contains(skill.Id, StringComparer.OrdinalIgnoreCase))
            .ToList();
        foreach (var missing in record.Skills.Where(skillId =>
            !discovered.Any(candidate => candidate.Id.Equals(skillId, StringComparison.OrdinalIgnoreCase))))
        {
            Console.WriteLine($"告警：配方记录的技能 {missing} 已不在当前版本生成器中，跳过");
        }

        var targets = record.SkillTargets
            .Select(SkillTargets.Find)
            .Where(target => target is not null)
            .Cast<SkillTarget>()
            .ToList();
        if (skills.Count == 0 || targets.Count == 0)
            return 0;

        Console.WriteLine($"按配方同步 Skills 到 {targetDirectory}（同名技能按内置内容整体替换）：");
        return new SkillImporter().Import(targetDirectory, targets, skills, skillsStore,
            record.SkillExclusions?.ToHashSet(StringComparer.OrdinalIgnoreCase));
    }

    internal static HashSet<string> RecordedConflicts(string targetDirectory, RecipeRecord record, SkillsStore store)
    {
        var skills = store.Discover().Where(skill =>
            record.Skills?.Contains(skill.Id, StringComparer.OrdinalIgnoreCase) == true).ToList();
        var targets = (record.SkillTargets ?? new List<string>()).Select(SkillTargets.Find)
            .Where(target => target is not null).Cast<SkillTarget>().ToList();
        var conflicts = new SkillImporter().DetectConflicts(targetDirectory, targets, skills);
        conflicts.ExceptWith(record.SkillExclusions ?? new List<string>());
        return conflicts;
    }
}
