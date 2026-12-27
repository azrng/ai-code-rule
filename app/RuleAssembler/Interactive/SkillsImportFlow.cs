namespace RuleAssembler;

// Skills 导入流：规则文件落盘后的可选导入勾选（交互路径）与配方技能同步（重放 / 升级路径）
internal static class SkillsImportFlow
{
    // Skills 导入勾选结果：技能与目标都是多选；SkipKeys 是「<targetId>/<skillId>」的跳过集合（保留本地同名技能）；
    // null 表示用户跳过导入（不写入配方）
    internal sealed record SkillImportSelection(
        IReadOnlyList<SkillInfo> Skills,
        IReadOnlyList<SkillTarget> Targets,
        IReadOnlySet<string>? SkipKeys)
    {
        public IReadOnlySet<string> Unchanged { get; init; } = new HashSet<string>();
        public bool ShouldWrite(string key) => !Unchanged.Contains(key) && SkipKeys?.Contains(key) != true;
    }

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
                    new("选择 Skills 并导入", $"{skills.Count} 个内置技能，可选导入到 {string.Join("、", SkillTargets.All.Select(t => t.Label))}")
                });
            if (entry is null)
                return null;
        }

        // 推荐预选：按本次组合的维度选择推导（检测 / 问答一致口径），无上下文时全不勾
        var recommended = SkillCatalog.Recommend(manifest, context, skills);
        var local = LocalSkill.Scan(Environment.CurrentDirectory, skills, skillsStore);
        var picker = SkillPicker.Create("选择要追加的 Skills，未勾选的技能保持原样", manifest, skills, local, recommended, false);
        var picked = ui.SelectSkills(picker);
        if (picked.Count == 0)
        {
            Console.WriteLine("未勾选任何 Skill，跳过导入。");
            return null;
        }

        var selectedTargets = ChooseTargets(ui, previousTargets);
        if (selectedTargets.Count == 0)
            return null;

        var selectedSkills = picked.Select(index => skills[index]).ToList();
        var conflicts = local.Where(copy => copy.Different && selectedTargets.Contains(copy.Target)
            && selectedSkills.Contains(copy.Skill)).Select(copy => copy.Key).ToHashSet();
        var selection = ResolveConflicts(ui, selectedSkills, selectedTargets, conflicts, managed: confirmEntry);
        if (selection is null)
            return null;
        var overwrite = conflicts.Where(selection.ShouldWrite).ToList();
        if (overwrite.Count > 0)
        {
            ui.Bullets(overwrite.Select(key => $"覆盖  {key}"));
            if (ui.Review("覆盖会丢弃所列目录内的本地修改，是否继续？", [new("确认导入", "")], true) is null)
                return null;
        }
        return selection with
        {
            Unchanged = local.Select(copy => copy.Key).Except(conflicts).ToHashSet()
        };
    }

    internal static List<SkillTarget> ChooseTargets(IConsoleUi ui, IReadOnlyList<string>? previousTargets, bool sync = false)
    {
        var targetDefaults = Enumerable.Range(0, SkillTargets.All.Count)
            .Where(index => previousTargets?.Contains(SkillTargets.All[index].Id, StringComparer.OrdinalIgnoreCase) == true)
            .ToList();
        var targetPicked = ui.ChooseMany(
            sync ? "选择同步工具（只对勾选的工具增删，全部取消则退出）：" : targetDefaults.Count > 0
                ? "选择导入到哪些工具（已预选上次记录的目标）："
                : "请选择至少一个导入目标（项目级目录，可多选）：",
            SkillTargets.All.Select(target => new UiChoice(target.Label, $"{target.RelativeRoot}/<skill>/")).ToList(),
            targetDefaults);
        if (targetPicked.Count == 0)
            ui.Line("未选择任何目标工具，跳过导入。");
        return targetPicked.Select(index => SkillTargets.All[index]).ToList();
    }

    internal static SkillImportSelection? ResolveConflicts(
        IConsoleUi ui, IReadOnlyList<SkillInfo> selectedSkills, IReadOnlyList<SkillTarget> selectedTargets,
        IReadOnlySet<string> conflicts, bool managed = true)
    {
        if (conflicts.Count == 0)
            return new SkillImportSelection(selectedSkills, selectedTargets, null);
        var keys = conflicts.Order(StringComparer.Ordinal).ToList();
        ui.Line("以下技能与内置版本有差异，覆盖会替换整个目录。");
        ui.Bullets(keys);
        var choice = ui.Choose("如何处理已有 Skills？", "取消，不写入",
        [
            new("保留本地版本", managed ? "以后升级也跳过，直到重新纳入同步" : "只导入新增技能"),
            new("全部覆盖", "清理本地改动并使用内置版本"),
            new("逐项选择", "只覆盖下一步勾选的技能")
        ]);
        if (choice is null)
            return null;
        var skip = keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (choice == 1)
            skip.Clear();
        if (choice == 2)
        {
            var overwrite = ui.ChooseMany("勾选要覆盖的技能，其他保留本地版本",
                keys.Select(key => new UiChoice(key, "")).ToList(), []);
            skip.ExceptWith(overwrite.Select(i => keys[i]));
        }
        return new SkillImportSelection(selectedSkills, selectedTargets, skip);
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

            Console.Error.WriteLine($"{Failed.Count} 项 Skills 导入失败。修正上述路径后，可从「管理 Skills」重试失败项。");
            return 1;
        }
    }

    internal static ImportResult ImportSelected(string directory, SkillImportSelection selection, SkillsStore store,
        ProjectChanges? changes = null)
    {
        var importer = new SkillImporter();
        var failed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var written = 0;
        foreach (var target in selection.Targets)
        foreach (var skill in selection.Skills)
        {
            var key = $"{target.Id}/{skill.Id}";
            if (!selection.ShouldWrite(key))
                continue;
            try
            {
                written += changes?.Install(target, skill, store) ?? importer.Import(directory, [target], [skill], store);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failed.Add(key);
                Console.Error.WriteLine($"Skills 导入失败 [{key}]：{ex.Message}");
            }
        }
        return new ImportResult(written, failed);
    }

    internal static string TruncateDescription(string description)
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
