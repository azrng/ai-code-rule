namespace RuleAssembler;

// 配方升级共享实现：--upgrade 命令行与交互模式「按配方重放」走同一口径，
// 避免两条入口各自演化导致行为漂移；ui 由调用方传入（交互模式共享方向键 UI，
// 命令行模式传纯文本实现——interactive=false 不触发确认，仅作兜底）；interactive=true 时写入前再确认一次
internal static class UpgradeFlow
{
    internal static int Run(
        Manifest manifest, ResourceStore resources, SkillsStore skillsStore, IConsoleUi ui,
        string targetDirectory, bool force, bool interactive)
    {
        var recipePath = Path.Combine(targetDirectory, RecipeRecorder.RecordFileName);
        var replayer = new RecipeReplayer(manifest, new RuleRenderer(resources));
        RecipeRecord previous;
        RecipeReplayer.UpgradePlan plan;
        try
        {
            // 配方只解析一次：升级计划与产物对账共用同一份记录
            previous = RecipeReplayer.ParseRecipe(File.ReadAllText(recipePath));
            plan = replayer.PlanUpgrade(previous, targetDirectory, interactive ? ui : null);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("已取消，未写入文件。");
            return 0;
        }
        var replay = plan.Replay;

        foreach (var note in replay.Notes)
            Console.WriteLine(note);
        Console.WriteLine($"命中组件：{string.Join("、", replay.Plan.ComponentIds)}");

        if (plan.ModifiedFiles.Count > 0 && plan.HashDetectable)
        {
            Console.WriteLine($"检测到 {plan.ModifiedFiles.Count} 个本地修改过的文件：");
            foreach (var file in plan.ModifiedFiles)
                Console.WriteLine($"  - {file}" + (plan.SkippedFiles.Contains(file, StringComparer.OrdinalIgnoreCase) ? "（保留本地版本）" : ""));
            if (!force)
                Console.WriteLine("默认保留本地修改；确认全部覆盖请追加 --force 重新运行。");
        }
        else if (plan.HashDetectable)
        {
            Console.WriteLine("未检测到本地修改过的文件。");
        }
        else
        {
            Console.WriteLine("配方未记录内容哈希（早期版本生成），无法识别本地修改，将按配方直接重放覆盖。");
        }

        if (plan.ModifiedFiles.Count > 0 && plan.HashDetectable && force)
        {
            // --force / 交互选择覆盖：被保留的修改文件重新纳入写入集合，配方按全新写入重算哈希
            plan = new RecipeReplayer.UpgradePlan(
                replay, plan.ModifiedFiles, new List<string>(), replay.Files, plan.HashDetectable, replay.Record);
        }

        Console.WriteLine($"将写入 {plan.FilesToWrite.Count} 个文件到 {targetDirectory}" +
                          (plan.SkippedFiles.Count > 0 ? $"（跳过本地修改的 {plan.SkippedFiles.Count} 个）" : "") + "：");
        foreach (var file in plan.FilesToWrite)
            Console.WriteLine($"  - {file.Output}");

        // 产物清单对账：规则演进后旧配方产物不再产出，以及无配方记录的存量残留文件。
        // 命令行模式没有确认环节，只告警不删除
        var stale = StaleArtifactGuard.Find(manifest, targetDirectory, previous, replay.Files);
        var staleToDelete = new List<StaleArtifact>();
        if (!interactive)
            StaleArtifactFlow.Report(stale);

        if (interactive)
        {
            if (stale.Count > 0)
                staleToDelete = StaleArtifactFlow.Choose(ui, stale);
            if (plan.Record.Skills is { Count: > 0 } && plan.Record.SkillTargets is { Count: > 0 })
            {
                Console.WriteLine($"配方还将同步 Skills：{string.Join("、", plan.Record.Skills)}；目标：{string.Join("、", plan.Record.SkillTargets)}。");
                if (plan.Record.SkillExclusions is { Count: > 0 } exclusions)
                {
                    var excluded = exclusions.Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(item => item, StringComparer.Ordinal).ToList();
                    var restored = ui.ChooseMany("此前保留的 Skills：勾选需要重新纳入同步的项目，不勾选则继续保留：",
                        excluded.Select(item => new UiChoice(item, "")).ToList(), Array.Empty<int>());
                    var restoredKeys = restored.Select(index => excluded[index]).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    var remaining = excluded.Where(item => !restoredKeys.Contains(item)).ToList();
                    plan = plan with { Record = RecipeRecorder.WithSkills(plan.Record, plan.Record.Skills, plan.Record.SkillTargets, remaining) };
                }
                var skillConflicts = SkillsImportFlow.RecordedConflicts(targetDirectory, plan.Record, skillsStore);
                if (skillConflicts.Count > 0)
                {
                    Console.WriteLine("以下同名 Skills 将被整体覆盖：");
                    foreach (var conflict in skillConflicts.OrderBy(item => item, StringComparer.Ordinal))
                        Console.WriteLine($"  - {conflict}");
                    var skillChoice = ui.Choose("如何处理已有 Skills？", "取消，不写入", new List<UiChoice>
                    {
                        new("保留已有 Skills", "跳过这些目标下的同名技能，新增技能继续同步"),
                        new("覆盖已有 Skills", "按内置版本整体重写")
                    });
                    if (skillChoice is null)
                    {
                        Console.WriteLine("已取消，未写入文件。");
                        return 0;
                    }
                    if (skillChoice == 0)
                    {
                        skillConflicts.UnionWith(plan.Record.SkillExclusions ?? new List<string>());
                        var updated = RecipeRecorder.WithSkills(plan.Record, plan.Record.Skills, plan.Record.SkillTargets, skillConflicts);
                        plan = plan with { Record = updated };
                    }
                }
            }
            if (plan.SkippedFiles.Count > 0)
            {
                // 有被跳过的本地修改文件时给用户二次选择：目标项目有 git 兜底时可直接覆盖，不行再撤回
                var overwrite = ui.Choose(
                    $"检测到 {plan.SkippedFiles.Count} 个本地修改过的文件将被保留（跳过可能导致规则停留在旧版）：",
                    "取消，不写入",
                    new List<UiChoice>
                    {
                        new("保留本地修改并升级其余文件", "跳过的文件不动，只更新未修改文件"),
                        new("全部覆盖为最新版", "本地修改的文件也重写为当前版本规则；如有本地定制请先自行备份或依赖 git 撤回")
                    });
                if (overwrite is null)
                {
                    Console.WriteLine("已取消。");
                    return 0;
                }
                if (overwrite == 1)
                {
                    plan = new RecipeReplayer.UpgradePlan(
                        replay, plan.ModifiedFiles, new List<string>(), replay.Files, plan.HashDetectable,
                        RecipeRecorder.WithSkills(replay.Record, plan.Record.Skills, plan.Record.SkillTargets, plan.Record.SkillExclusions));
                }
            }
            else
            {
                var confirm = ui.Choose(
                    $"确认写入 {plan.FilesToWrite.Count} 个文件到 {targetDirectory}？",
                    "取消",
                    new List<UiChoice> { new("开始升级", "按配方重放并写入最新版规则") });
                if (confirm is null)
                {
                    Console.WriteLine("已取消。");
                    return 0;
                }
            }
        }

        var written = new OutputWriter().WriteFiles(targetDirectory, plan.FilesToWrite);
        var recorder = new RecipeRecorder();
        var gitignoreMessage = recorder.EnsureGitignored(
            targetDirectory,
            RecipeRecorder.StackKeyForComposition(manifest, replay.Plan));
        recorder.Write(targetDirectory, plan.Record);
        Console.WriteLine($"已写入配方记录 {RecipeRecorder.RecordFileName}（{gitignoreMessage}）");
        var skillWritten = SkillsImportFlow.ImportRecordedSkills(targetDirectory, plan.Record, skillsStore);

        // 新规则落盘后才清理勾选的旧组合残留；确认步骤取消时不会走到这里
        var cleanup = staleToDelete.Count > 0
            ? StaleArtifactFlow.Remove(targetDirectory, staleToDelete)
            : new StaleArtifactFlow.RemoveResult(0, new List<string>());
        StaleArtifactFlow.ReportFailures(cleanup.Failures);

        Console.WriteLine($"完成：已升级 {written} 个文件（规则版本 {manifest.Vars.Version}）" +
            (cleanup.Removed > 0 ? $"，清理旧组合残留 {cleanup.Removed} 个" : "") +
            (skillWritten > 0 ? $"，另同步 Skills {skillWritten} 个文件" : ""));
        return 0;
    }
}
