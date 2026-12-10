namespace RuleAssembler;

// 交互主流程（组件口径）：问答 / 检测全部产出 Selection 走组合内核渲染（唯一渲染路径）；
// 更新检查已在 Program 启动阶段统一完成，本流程不再产生网络请求
internal static class InteractiveSession
{
    internal const string Banner = "AI Rule 拼接器 — 把一套完整 AI rule 释放到当前目录";

    internal static int Run(Manifest manifest, ResourceStore resources, SkillsStore skillsStore)
    {
        Console.WriteLine(Banner);
        Console.WriteLine($"当前目录：{Environment.CurrentDirectory}");
        // 交互实现只在入口处决定一次：stdin 重定向（管道冒烟/CI）强制走纯文本编号输入；
        // 终端不支持 ANSI 光标控制时 SelectionPrompt 无法擦除上一帧（旧版 conhost 会叠屏），同样回退编号输入
        IConsoleUi ui = Program.CreateUi();
        Console.WriteLine(ui is SpectreConsoleUi
            ? "方向键移动，空格切换勾选，回车确认。"
            : "输入编号后按回车，按各菜单提示选择或确认。");
        Console.WriteLine();
        var renderer = new RuleRenderer(resources);
        var planner = new CompositionPlanner(manifest);

        // 顶层模式选择：常用路径仍是生成规则文件；已有自维护规则的项目可只拿内置 Skills
        var mode = ui.Choose(
            "请选择要执行的操作：",
            "取消",
            new List<UiChoice>
            {
                new("生成规则文件（含可选 Skills 导入）", "检测 / 问答选择组合并释放 AGENTS.md 等规则文件"),
                new("检测当前目录组合（仅查看）", "只检测项目技术栈并展示推荐或待确认组合，不写入文件"),
                new("仅导入 Skills", "不生成规则文件，只把内置 Skills 导入到 Codex / ZCode / Claude Code / pi")
            });
        if (mode is null)
        {
            Console.WriteLine("已取消。");
            return 0;
        }

        if (mode == 1)
            return DetectCommand.Run(manifest, ui, Environment.CurrentDirectory);


        if (mode == 2)
            return ImportSkillsOnly(ui, skillsStore, manifest);

        // 交互模式同样尊重已有配方：当前目录存在 .ai-rule-profile.json 时优先提供按配方重放，
        // 避免第二次使用仍走目录检测误判（嵌套子目录检测不到特征文件时尤其明显）
        var recipePath = Path.Combine(Environment.CurrentDirectory, RecipeRecorder.RecordFileName);
        IReadOnlyList<string>? previousSkillTargets = null;
        RecipeRecord? previousRecipe = null;
        if (File.Exists(recipePath))
        {
            var replayChoice = ui.Choose(
                $"检测到已有配方记录 {RecipeRecorder.RecordFileName}（上次生成的选择留档）：",
                "取消",
                new List<UiChoice>
                {
                    new("按配方重放（推荐）", "沿用上次选择的组合与能力升级规则，可识别本地修改"),
                    new("重新选择组合", "忽略配方，重新检测 / 问答选择后生成（覆盖配方，旧组合残留可勾选清理）")
                });
            if (replayChoice is null)
            {
                Console.WriteLine("已取消。");
                return 0;
            }
            if (replayChoice == 0)
                return UpgradeFlow.Run(
                    manifest, resources, skillsStore, ui, Environment.CurrentDirectory, force: false, interactive: true);

            // 旧配方留作产物清单对账的依据：换栈 / 关闭能力后不再产出的文件与不再适用的技能据此识别
            previousRecipe = RecipeReplayer.TryReadRecipe(Environment.CurrentDirectory);
            previousSkillTargets = previousRecipe?.SkillTargets;
        }

        while (true)
        {
            var entry = InteractiveFlow.OfferEntry(manifest, ui);
            if (entry is null)
            {
                Console.WriteLine("已取消。");
                return 0;
            }

            List<PlannedFile> files;
            string summaryLabel;
            RecipeRecord record;
            string stackKey;
            CompositionPlan plan;
            try
            {
                plan = planner.Plan(entry.Selection);
            }
            catch (InvalidOperationException ex)
            {
                // 组合无法解析时回到入口菜单，不让用户从头再来
                Console.WriteLine($"组合无法解析：{ex.Message}");
                Console.WriteLine();
                continue;
            }

            var features = InteractiveFlow.ChooseFeaturesForPlan(manifest, ui, plan);
            files = renderer.Plan(manifest, plan, features);
            // 产物清单对账：旧配方记录的产物、带生成器规则头的存量文件、不再适用的技术栈技能
            var stale = StaleArtifactGuard.Find(
                manifest, Environment.CurrentDirectory, previousRecipe, files, entry.Selection);
            summaryLabel = InteractiveFlow.DescribeCompositionLabel(manifest, plan);
            stackKey = RecipeRecorder.StackKeyForComposition(manifest, plan);
            record = RecipeRecorder.BuildComposition(
                manifest, entry.Selection, plan.ComponentIds, entry.Mode,
                entry.Answers, entry.AnswerSources, features, files);

            // 已定制的设计系统文件属于产品资产：本次计划包含 design-system.yaml 且本地已是定制版时，保留本地不覆盖
            if (files.Any(file => file.Output.Equals("design-system.yaml", StringComparison.OrdinalIgnoreCase))
                && DesignSystemGuard.ShouldPreserve(Environment.CurrentDirectory))
            {
                // 保留前比对技术栈锚点：本地文件疑似旧组合基线时告警提示重置，不静默保留
                var baselineContent = files
                    .First(file => file.Output.Equals("design-system.yaml", StringComparison.OrdinalIgnoreCase))
                    .Content;
                var stackWarning = DesignSystemGuard.GetTechStackMismatchWarning(Environment.CurrentDirectory, baselineContent);
                files = files
                    .Where(file => !file.Output.Equals("design-system.yaml", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                Console.WriteLine("检测到已定制的 design-system.yaml：保留本地版本，本次不覆盖（如需重置基线，删除该文件后再生成）");
                if (stackWarning is not null)
                    Console.WriteLine(stackWarning);
            }

            Console.WriteLine();
            Console.WriteLine($"已选择：{summaryLabel}");
            Console.WriteLine($"命中组件：{string.Join("、", record.ComponentIds ?? new List<string>())}");
            Console.WriteLine("将释放以下文件：");
            foreach (var file in files)
                Console.WriteLine($"  - {file.Output}");
            Console.WriteLine($"另写入 {RecipeRecorder.RecordFileName}，并补齐 .gitignore。可选 Skills 导入将单独选择。");
            var existingFiles = files.Where(file => File.Exists(PathGuard.GetPathWithin(Environment.CurrentDirectory, file.Output))).ToList();
            if (existingFiles.Count > 0)
            {
                Console.WriteLine("以下已有文件将被覆盖（包括本地修改）：");
                foreach (var file in existingFiles)
                    Console.WriteLine($"  - {file.Output}");
            }
            // 这条提示只对引用 TASK.md 的软件项目规则有意义；漫画等独立核心规则的产物不提这些文件，不制造无关信息
            if (files.Any(file => file.Content.Contains("TASK.md", StringComparison.Ordinal)))
                Console.WriteLine("（不释放 TASK.md / rulelog / devlog）");
            Console.WriteLine();

            // 旧组合残留先勾选、新规则落盘后再删除：汇总确认取消时旧文件原样保留
            var staleToDelete = stale.Count > 0 ? StaleArtifactFlow.Choose(ui, stale) : new List<StaleArtifact>();

            // 汇总确认：能力开关可能增减产物，所有路径在此统一确认一次
            var confirm = ui.Choose(
                $"确认在当前目录生成 {files.Count} 个文件？",
                "取消",
                new List<UiChoice> { existingFiles.Count > 0
                    ? new("覆盖列出的已有文件并生成", "已有内容将被替换；保留本地修改请取消并使用按配方重放")
                    : new("开始生成", "") });
            if (confirm is null)
            {
                Console.WriteLine("已取消。");
                return 0;
            }

            var written = new OutputWriter().WriteFiles(files);

            var recorder = new RecipeRecorder();
            var gitignoreMessage = recorder.EnsureGitignored(Environment.CurrentDirectory, stackKey);
            recorder.Write(Environment.CurrentDirectory, record);
            Console.WriteLine($"已生成 {written} 个规则文件并保存 {RecipeRecorder.RecordFileName}（{gitignoreMessage}）。");
            if (staleToDelete.Count > 0)
                StaleArtifactFlow.ReportFailures(StaleArtifactFlow.Remove(Environment.CurrentDirectory, staleToDelete).Failures);

            var skillImport = SkillsImportFlow.OfferSkillsImport(
                ui, skillsStore, manifest, entry.Selection, previousTargets: previousSkillTargets);
            if (skillImport is not null)
            {
                Console.WriteLine($"导入 Skills 到 {Environment.CurrentDirectory}：");
                var result = SkillsImportFlow.ImportSelected(Environment.CurrentDirectory, skillImport, skillsStore);
                recorder.Write(Environment.CurrentDirectory, result.UpdateRecipe(record, skillImport));
                return result.Report();
            }
            return 0;
        }
    }

    // 仅导入 Skills：不生成规则文件、不写配方记录（配方是组合口径，空组合会让 --upgrade / --recipe
    // 尝试渲染规则文件，违背只要技能的意图）；更新技能重新运行导入即可（同名技能先删后写）。
    // gitignore 按 minimal 处理：仅导入模式不知道技术栈，取最保守模板；已存在时幂等追加 AI 工具目录忽略
    private static int ImportSkillsOnly(IConsoleUi ui, SkillsStore skillsStore, Manifest manifest)
    {
        var previousTargets = RecipeReplayer.TryReadRecipe(Environment.CurrentDirectory)?.SkillTargets;
        var skillImport = SkillsImportFlow.OfferSkillsImport(
            ui, skillsStore, manifest, confirmEntry: false, previousTargets: previousTargets);
        if (skillImport is null)
        {
            Console.WriteLine("未导入任何 Skills。");
            return 0;
        }

        Console.WriteLine($"导入 Skills 到 {Environment.CurrentDirectory}：");
        var gitignoreMessage = new RecipeRecorder().EnsureGitignored(Environment.CurrentDirectory, "minimal");
        Console.WriteLine(gitignoreMessage);
        return SkillsImportFlow.ImportSelected(Environment.CurrentDirectory, skillImport, skillsStore).Report();
    }
}
