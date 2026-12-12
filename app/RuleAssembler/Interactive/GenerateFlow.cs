namespace RuleAssembler;

// 初始化与重新选择技术栈共用预览。规则提交后可单独追加技能，放弃追加不影响已保存的同步范围。
internal static class GenerateFlow
{
    public static int Run(Manifest manifest, ResourceStore resources, SkillsStore store, IConsoleUi ui,
        RecipeRecord? previous, InteractiveFlow.EntryOutcome? entry = null)
    {
        var root = Environment.CurrentDirectory;
        var renderer = new RuleRenderer(resources);
        var planner = new CompositionPlanner(manifest);
        HashSet<string>? features = null;
        while (true)
        {
            entry ??= InteractiveFlow.OfferEntry(manifest, ui);
            if (entry is null)
                return 0;
            CompositionPlan plan;
            try { plan = planner.Plan(entry.Selection); }
            catch (InvalidOperationException ex)
            {
                ui.Line($"组合无法解析。{ex.Message}");
                entry = null;
                continue;
            }

            features = InteractiveFlow.ChooseFeaturesForPlan(manifest, ui, plan, features);
            var files = renderer.Plan(manifest, plan, features);
            var design = files.FirstOrDefault(file => file.Output.Equals("design-system.yaml", StringComparison.OrdinalIgnoreCase));
            if (design is not null && DesignSystemGuard.ShouldPreserve(root))
            {
                ui.Line("已保留本地定制的 design-system.yaml。");
                var warning = DesignSystemGuard.GetTechStackMismatchWarning(root, design.Content);
                if (warning is not null)
                    ui.Line(warning);
                files.Remove(design);
            }
            var changed = UpgradeFlow.Changed(root, files);
            var stale = StaleArtifactGuard.Find(manifest, root, previous, files, entry.Selection);
            var clean = stale.Count == 0 ? [] : StaleArtifactFlow.Choose(ui, stale);
            var local = LocalSkill.Scan(root, store.Discover());
            var fresh = RecipeRecorder.BuildComposition(manifest, entry.Selection, plan.ComponentIds,
                entry.Mode, entry.Answers, entry.AnswerSources, features, files);
            var record = SkillRecipeSync.CarryForward(fresh, previous, local, clean);

            ui.Head(InteractiveFlow.DescribeCompositionLabel(manifest, plan));
            bool Exists(PlannedFile file) => File.Exists(PathGuard.GetPathWithin(root, file.Output));
            ui.Bullets(changed.Select(file => $"{(Exists(file) ? "覆盖" : "新增")}  {file.Output}"));
            ui.Bullets(clean.Select(item => $"删除  {item.Name}"));
            if (previous is not null)
                ui.Bullets(SkillRecipeSync.DescribeChanges(previous, record));
            ui.Line($"将保存 {RecipeRecorder.RecordFileName} 并补齐 .gitignore，保留 {SkillRecipeSync.Active(record).Count} 项技能同步记录。");
            var dangerous = changed.Any(Exists) || clean.Count > 0 || File.Exists(Path.Combine(root, RecipeRecorder.RecordFileName));
            var options = new List<UiChoice> { new("确认生成", dangerous ? "覆盖和删除会丢弃对应的本地修改" : "") };
            if (FeatureSelection.Available(manifest, plan).Any(feature => feature.Id != "ai-capability"))
                options.Add(new("返回调整能力", ""));
            options.Add(new("重新选择技术栈", ""));
            var choice = ui.Review($"写入 {changed.Count} 个规则文件，清理 {clean.Count} 项，是否执行？", options, dangerous);
            if (choice is null)
                return 0;
            if (choice == options.Count - 1)
            {
                entry = null;
                features = null;
                continue;
            }
            if (choice != 0)
                continue;

            using (var changes = new ProjectChanges(root))
            {
                changes.WriteRules(changed);
                foreach (var item in clean.Where(item => item.IsSkill))
                foreach (var id in item.SkillTargets)
                {
                    var target = SkillTargets.Find(id)!;
                    changes.RemoveSkill($"{target.RelativeRoot}/{item.Name}");
                    if (target.LegacyRoot is not null)
                        changes.RemoveSkill($"{target.LegacyRoot}/{item.Name}");
                }
                changes.Commit(record, RecipeRecorder.StackKeyForComposition(manifest, plan));
            }
            var cleanup = StaleArtifactFlow.Remove(root, clean.Where(item => !item.IsSkill));
            StaleArtifactFlow.ReportFailures(cleanup.Failures);
            ui.Line($"已写入 {changed.Count} 个规则文件并保存配方。");
            var selection = SkillsImportFlow.OfferSkillsImport(ui, store, manifest, entry.Selection, previousTargets: record.SkillTargets);
            var exit = selection is null ? 0 : SkillsSyncFlow.Execute(root, ui, store, record, selection,
                LocalSkill.Scan(root, store.Discover()), [], append: true);
            return cleanup.Failures.Count > 0 ? 1 : exit;
        }
    }
}
