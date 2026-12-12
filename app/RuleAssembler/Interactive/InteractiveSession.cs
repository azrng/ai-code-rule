namespace RuleAssembler;

internal static class InteractiveSession
{
    internal const string Banner = "AI Rule 项目管理";
    private enum Action { Generate, Upgrade, Skills, Configure, Detect, View }

    internal static int Run(Manifest manifest, ResourceStore resources, SkillsStore store)
    {
        var ui = Program.CreateUi();
        var directory = Environment.CurrentDirectory;
        ui.Line(ui is SpectreConsoleUi ? "方向键移动，空格勾选，回车确认。" : "输入编号后按回车，按菜单提示操作。");
        while (true)
        {
            var recipe = RecipeReplayer.TryReadRecipe(directory);
            var exists = File.Exists(Path.Combine(directory, RecipeRecorder.RecordFileName));
            var invalid = exists && (recipe is null || recipe.Answers is null || recipe.AnswerSources is null
                || recipe.Selection is not { Count: > 0 } && string.IsNullOrWhiteSpace(recipe.ProfileId));
            var newer = !invalid && recipe is not null && PackResolver.IsNewer(recipe.ManifestVersion, manifest.Vars.Version);
            var local = LocalSkill.Scan(directory, store.Discover());
            var action = Home(ui, directory, manifest, recipe, invalid, newer, local);
            if (action is null)
                return 0;
            var exit = 0;
            try
            {
                switch (action)
                {
                    case Action.Upgrade:
                    case Action.Configure:
                        exit = UpgradeFlow.Run(manifest, resources, store, ui, directory, false, true, action == Action.Configure);
                        break;
                    case Action.Skills:
                        exit = recipe is null ? ImportOnly(ui, store, manifest, directory)
                            : SkillsSyncFlow.Run(directory, ui, store, manifest, recipe);
                        break;
                    case Action.View:
                        ui.Bullets(local.Select(copy => copy.RelativePath));
                        if (local.Count == 0)
                            ui.Line("未检测到已安装的内置技能。");
                        continue;
                    case Action.Detect:
                        var result = new ProjectDetector(manifest).Detect(directory);
                        if (!OfferDetection(ui, result, newer))
                            continue;
                        var entry = InteractiveFlow.UseDetection(manifest, ui, result);
                        if (entry is null)
                            continue;
                        exit = GenerateFlow.Run(manifest, resources, store, ui, recipe, entry);
                        break;
                    default:
                        exit = GenerateFlow.Run(manifest, resources, store, ui, recipe);
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                ui.Line("已取消当前操作。");
                continue;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                ui.Line($"操作失败。{ex.Message} {ex.InnerException?.Message}");
                exit = 1;
            }
            if (ui.Choose("下一步", "退出", [new("返回首页", "")]) is null)
                return exit;
        }
    }

    private static Action? Home(IConsoleUi ui, string directory, Manifest manifest, RecipeRecord? recipe,
        bool invalid, bool newer, List<LocalSkill> local)
    {
        ui.Head(Banner);
        ui.Line($"当前项目  {directory}");
        var menu = new List<(Action Action, UiChoice Choice)>();
        if (invalid)
            ui.Line("配方异常或无法读取。可查看本地技能，修复配方后再同步，或重新初始化。");
        else if (recipe is null)
            ui.Line("项目状态  尚未初始化");
        else
        {
            var label = string.IsNullOrWhiteSpace(recipe.ProfileLabel) ? recipe.ProfileId : recipe.ProfileLabel;
            ui.Line($"项目类型  {(string.IsNullOrWhiteSpace(label) ? "自定义组合" : label)}");
            var version = string.IsNullOrWhiteSpace(recipe.ManifestVersion) ? "未记录" : recipe.ManifestVersion;
            ui.Line($"规则版本  {version} · 内置版本 {manifest.Vars.Version}");
            if (newer)
                ui.Line("当前 exe 版本低于项目配方，请更新 exe 后再修改项目。");
        }
        var tools = local.Select(copy => copy.Target.Label).Distinct().ToList();
        ui.Line($"已安装的内置技能  {local.Select(copy => copy.Skill.Id).Distinct().Count()} 个" +
                (tools.Count == 0 ? "" : $" · {string.Join("、", tools)}"));

        if (invalid || newer)
        {
            menu.Add((Action.View, new("查看已安装 Skills", "只读")));
            menu.Add((Action.Detect, new("检测当前项目", "")));
            if (!newer)
                menu.Add((Action.Generate, new("重新初始化", "确认后替换现有配方")));
        }
        else if (recipe is null)
        {
            menu.Add((Action.Generate, new("初始化 AI Rule", "检测项目或手动选择技术栈")));
            menu.Add((Action.Detect, new("检测当前项目", "查看推荐组合")));
            menu.Add((Action.Skills, new("仅导入 Skills", "追加导入，不生成规则和配方")));
        }
        else
        {
            menu.Add((Action.Upgrade, new("更新项目规则", "按配方更新规则和技能")));
            menu.Add((Action.Skills, new("管理 Skills", "查看、补齐或删除内置技能")));
            menu.Add((Action.Configure, new("调整规则配置", "保留技术栈，调整文档、基础设施等能力")));
            menu.Add((Action.Generate, new("重新选择技术栈", "更换组合并检查旧产物")));
            menu.Add((Action.Detect, new("检测当前项目", "查看推荐组合")));
        }
        var pick = ui.Choose("请选择操作", "退出", menu.Select(item => item.Choice).ToList());
        return pick is null ? null : menu[pick.Value].Action;
    }

    private static bool OfferDetection(IConsoleUi ui, DetectionResult? result, bool readOnly)
    {
        if (result is null)
            ui.Line("未识别出技术栈，可通过问答选择。");
        else
        {
            ui.Bullets(result.Reasons.Take(4).Concat(result.Notes));
            ui.Head(result.Converged ? $"推荐组合  {result.SampleLabel}" : "候选组合");
            if (!result.Converged)
                ui.Bullets(result.Candidates.Select(item => item.Label));
        }
        if (readOnly)
            return false;
        return ui.Choose("检测完成，尚未写入文件", "返回首页",
            [new(result is null ? "开始问答" : "使用检测结果生成规则", "写入前可确认")]) == 0;
    }

    private static int ImportOnly(IConsoleUi ui, SkillsStore store, Manifest manifest, string directory)
    {
        var selection = SkillsImportFlow.OfferSkillsImport(ui, store, manifest, confirmEntry: false);
        if (selection is null)
            return 0;
        ui.Line(new RecipeRecorder().EnsureGitignored(directory, "minimal"));
        return SkillsImportFlow.ImportSelected(directory, selection, store).Report();
    }
}
