using System.Text.Json;

namespace RuleAssembler;

// 交互升级与命令行共用文件比对。仅调整能力时，保留原配方的技能范围，不触发技能安装。
internal static class UpgradeFlow
{
    internal static int Run(Manifest manifest, ResourceStore resources, SkillsStore skillsStore, IConsoleUi ui,
        string targetDirectory, bool force, bool interactive, bool editFeatures = false)
    {
        var recipePath = Path.Combine(targetDirectory, RecipeRecorder.RecordFileName);
        var original = RecipeReplayer.ParseRecipe(File.ReadAllText(recipePath));
        var previous = SkillMigration.MergeAgentTargets(original, targetDirectory);
        var draft = previous;
        var replayer = new RecipeReplayer(manifest, new RuleRenderer(resources));
        try
        {
            while (true)
            {
                var plan = replayer.PlanUpgrade(draft, targetDirectory, interactive ? ui : null, editFeatures);
                var replay = plan.Replay;
                if (editFeatures && !FeatureSelection.Available(manifest, replay.Plan).Any(feature => feature.Id != "ai-capability"))
                {
                    ui.Line("当前技术栈没有可单独调整的规则能力。");
                    return 0;
                }
                foreach (var note in replay.Notes)
                    ui.Line(note);
                ui.Head(InteractiveFlow.DescribeCompositionLabel(manifest, replay.Plan));
                if (!plan.HashDetectable)
                    ui.Line("旧配方没有文件哈希，无法识别本地修改。写入会覆盖同名文件。");
                if (plan.SkippedFiles.Count > 0 && !force)
                {
                    ui.Line("以下文件有本地修改");
                    ui.Bullets(plan.SkippedFiles);
                    if (interactive)
                    {
                        var choice = ui.Choose("如何处理本地修改？", "取消，不写入",
                            [new("保留本地修改", "只更新其余文件"), new("全部覆盖", "丢弃本地修改")]);
                        if (choice is null)
                            return 0;
                        force = choice == 1;
                    }
                    else
                        ui.Line("保留本地修改，如需覆盖可使用 --force。");
                }
                var record = force ? replay.Record : plan.Record;
                var files = Changed(targetDirectory, force ? replay.Files : plan.FilesToWrite);
                ui.Line($"规则文件 · 需写入 {files.Count} 个 · 保留 {replay.Files.Count - files.Count} 个");
                var existing = files.Where(file => File.Exists(PathGuard.GetPathWithin(targetDirectory, file.Output)))
                    .Select(file => file.Output).ToHashSet(StringComparer.OrdinalIgnoreCase);
                ui.Bullets(files.Select(file => $"{(existing.Contains(file.Output) ? "覆盖" : "新增")}  {file.Output}"));
                if (plan.HashDetectable && existing.Any(name => !previous.FileHashes!.ContainsKey(name)))
                    ui.Line("覆盖清单中有旧配方未记录的同名文件，确认执行会替换其内容。");
                var skills = editFeatures ? new SkillUpgrade(record, [])
                    : SkillUpgrade.Prepare(targetDirectory, record, skillsStore, interactive ? ui : null);
                var stale = StaleArtifactGuard.Find(manifest, targetDirectory, previous, replay.Files);
                if (interactive && !editFeatures)
                    stale.AddRange(SkillMigration.RetiredCopies(manifest, previous, skills.Record, targetDirectory, skillsStore));
                if (!interactive)
                    StaleArtifactFlow.Report(stale);
                var clean = interactive && stale.Count > 0 ? StaleArtifactFlow.Choose(ui, stale) : [];
                ui.Bullets(SkillRecipeSync.DescribeChanges(previous, skills.Record));
                var recipeChanged = JsonSerializer.Serialize(original) !=
                    JsonSerializer.Serialize(skills.Record with { GeneratedAt = previous.GeneratedAt });
                if (files.Count + clean.Count + skills.Writes.Count == 0 && !recipeChanged)
                {
                    ui.Line("当前已是最新状态，无需写入。");
                    return 0;
                }
                if (interactive)
                {
                    var options = new List<UiChoice> { new("确认执行", recipeChanged ? "同步更新配方" : "") };
                    if (editFeatures)
                        options.Add(new("返回调整能力", ""));
                    ui.Bullets(clean.Select(item => $"删除  {item.Name}"));
                    var confirm = ui.Review($"写入 {files.Count} 个规则文件，更新 {skills.Writes.Count} 项技能，清理 {clean.Count} 项，是否执行？",
                        options, clean.Count > 0 || existing.Count > 0 || skills.Writes.Count > 0);
                    if (confirm is null)
                        return 0;
                    if (confirm == 1)
                    {
                        draft = previous with { Features = replay.Features.ToList() };
                        force = false;
                        continue;
                    }
                }

                using var changes = new ProjectChanges(targetDirectory);
                changes.WriteRules(files);
                foreach (var copy in skills.Writes)
                    changes.Install(copy.Target, copy.Skill, skillsStore);
                changes.Commit(skills.Record, RecipeRecorder.StackKeyForComposition(manifest, replay.Plan));
                var cleanup = StaleArtifactFlow.Remove(targetDirectory, clean);
                StaleArtifactFlow.ReportFailures(cleanup.Failures);
                ui.Line($"已更新 {files.Count} 个规则文件、{skills.Writes.Count} 项技能，清理 {cleanup.Removed} 项。");
                return cleanup.Failures.Count == 0 ? 0 : 1;
            }
        }
        catch (OperationCanceledException)
        {
            ui.Line("已取消，未写入文件。");
            return 0;
        }
    }

    internal static List<PlannedFile> Changed(string directory, IEnumerable<PlannedFile> files) =>
        files.Where(file =>
        {
            var path = PathGuard.GetPathWithin(directory, file.Output);
            return !File.Exists(path) || !RecipeRecorder.IsUnmodified(path, RecipeRecorder.HashContent(file.Content));
        }).ToList();
}
