using System.Text.Json;

namespace RuleAssembler;

// 按配方记录（.ai-rule-profile.json）重放生成：配方是可复现输入的唯一事实来源（selection 重建组合选择）。
// 组件集合必须与当前 manifest 解析结果一致，不一致说明规则演进过，需人工确认而不是静默生成。
// 已记录的能力开关按配方重放，缺失时补选；design-system 的「已定制保留」语义与交互路径一致。
internal sealed class RecipeReplayer
{
    private readonly Manifest _manifest;
    private readonly RuleRenderer _renderer;

    public RecipeReplayer(Manifest manifest, RuleRenderer renderer)
    {
        _manifest = manifest;
        _renderer = renderer;
    }

    public sealed record ReplayResult(
        CompositionPlan Plan,
        HashSet<string> Features,
        List<PlannedFile> Files,
        RecipeRecord Record,
        List<string> Notes);

    // 升级计划：在重放之上叠加本地修改检测——配方记录了生成时的内容哈希，
    // 磁盘内容与哈希不符的文件视为本地修改，默认保留（--force 覆盖）；
    // 早期配方无哈希时退化为不可检测（等同 --recipe 直接重放，明确提示）
    public sealed record UpgradePlan(
        ReplayResult Replay,
        List<string> ModifiedFiles,
        List<string> SkippedFiles,
        List<PlannedFile> FilesToWrite,
        bool HashDetectable,
        RecipeRecord Record);

    public ReplayResult Replay(string recipeJson, string targetDirectory)
    {
        return Replay(ParseRecipe(recipeJson), targetDirectory);
    }

    public UpgradePlan PlanUpgrade(string recipeJson, string targetDirectory, IConsoleUi? ui = null)
    {
        return PlanUpgrade(ParseRecipe(recipeJson), targetDirectory, ui);
    }

    public UpgradePlan PlanUpgrade(RecipeRecord recipe, string targetDirectory, IConsoleUi? ui = null, bool editFeatures = false)
    {
        var modified = new List<string>();
        var hashDetectable = recipe.FileHashes is { Count: > 0 };
        if (hashDetectable)
        {
            foreach (var pair in recipe.FileHashes!)
            {
                var path = Path.Combine(Path.GetFullPath(targetDirectory), pair.Key);
                if (!File.Exists(path))
                    continue;
                if (!RecipeRecorder.IsUnmodified(path, pair.Value))
                    modified.Add(pair.Key);
            }
        }

        var replay = Replay(recipe, targetDirectory, ui, editFeatures);
        var skipped = replay.Files
            .Where(file => modified.Contains(file.Output, StringComparer.OrdinalIgnoreCase))
            .Select(file => file.Output)
            .ToList();
        var filesToWrite = replay.Files
            .Where(file => !skipped.Contains(file.Output, StringComparer.OrdinalIgnoreCase))
            .ToList();

        // 回写配方以实际写入的文件为准：被保留的本地文件继续沿用旧哈希，下次升级仍可检测
        var record = recipe.FileHashes is { Count: > 0 }
            ? MergePreservedHashes(replay.Record, recipe.FileHashes, skipped)
            : replay.Record;

        return new UpgradePlan(replay, modified, skipped, filesToWrite, hashDetectable, record);
    }

    private static RecipeRecord MergePreservedHashes(
        RecipeRecord fresh, IReadOnlyDictionary<string, string> oldHashes, IReadOnlyList<string> skipped)
    {
        var hashes = new Dictionary<string, string>(fresh.FileHashes ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
        foreach (var path in skipped)
        {
            if (oldHashes.TryGetValue(path, out var hash))
                hashes[path] = hash;
        }

        return fresh with { FileHashes = hashes };
    }

    internal static RecipeRecord ParseRecipe(string recipeJson)
    {
        RecipeRecord? recipe;
        try
        {
            recipe = JsonSerializer.Deserialize<RecipeRecord>(recipeJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("配方文件不是有效的 JSON。", ex);
        }

        if (recipe is null)
            throw new InvalidOperationException("配方文件内容为空。");
        return recipe;
    }

    // 读目标目录的已有配方（产物对账 / 沿用技能目标用）：不存在、读不出或不是有效 JSON 时返回 null，
    // 不阻塞调用方——这些场景只影响提示信息，不该让生成或重放失败
    internal static RecipeRecord? TryReadRecipe(string targetDirectory)
    {
        var path = Path.Combine(targetDirectory, RecipeRecorder.RecordFileName);
        if (!File.Exists(path))
            return null;

        try
        {
            return SkillMigration.MergeAgentTargets(ParseRecipe(File.ReadAllText(path)), targetDirectory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    private ReplayResult Replay(RecipeRecord recipe, string targetDirectory, IConsoleUi? ui = null, bool editFeatures = false)
    {
        recipe = SkillMigration.MergeAgentTargets(recipe, targetDirectory);
        // 降级守卫：配方版本新于当前内容包 = 本次会话的内容来源落后于配方（典型：会话内更新了
        // 缓存但 manifest 未重建、引擎与内容包版本倒挂）。继续重放会把正文回退到旧版并把配方
        // 版本拉低，必须显式失败让用户先让新包生效，而不是静默生成旧内容
        if (PackResolver.IsNewer(recipe.ManifestVersion, _manifest.Vars.Version))
        {
            throw new InvalidOperationException(
                $"配方记录于规则版本 {recipe.ManifestVersion}，当前内容包为 {_manifest.Vars.Version}："
                + "继续重放会把规则正文回退到旧版本。请重新启动生成器（或用 --pack 指定新内容包）让新版本生效后再重放。");
        }

        var dimensions = recipe.Selection is { Count: > 0 }
            ? recipe.Selection
            : FromLegacyRecipe(recipe);
        var selection = new Selection
        {
            Dimensions = new Dictionary<string, string>(dimensions, StringComparer.Ordinal)
        };

        // 用历史缺省组合校验配方组件是否被篡改或发生不兼容演进，之后再补问缺失选项。
        var planner = new CompositionPlanner(_manifest);
        var plan = TryPlan(planner, selection);
        var incomplete = plan is null;
        if (plan is null)
        {
            foreach (var step in _manifest.Wizard.Steps)
            {
                if (step.Absent.Length > 0 && !selection.Dimensions.ContainsKey(step.Trait))
                {
                    selection.Dimensions[step.Trait] = step.Absent;
                }
            }

            plan = planner.Plan(selection);
        }

        // 组件集合是配方结构一致性的锚点：当前 manifest 解析不出同一组件集，说明组合已演进
        if (recipe.ComponentIds is { Count: > 0 }
            && !plan.ComponentIds.SequenceEqual(recipe.ComponentIds, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                $"配方与当前规则版本不一致：配方组件 [{string.Join("、", recipe.ComponentIds)}]，"
                + $"当前解析 [{string.Join("、", plan.ComponentIds)}]。请重新运行生成器确认组合后再生成。");
        }

        var answers = new Dictionary<string, string>(recipe.Answers, StringComparer.Ordinal);
        var answerSources = new Dictionary<string, string>(recipe.AnswerSources, StringComparer.Ordinal);
        // 旧版重放曾将缺省拓扑写入 selection，却不记录回答；再次升级时仍须补问。
        var unconfirmedTopology = dimensions.ContainsKey("deploy-topology")
            && !answers.ContainsKey("deploy-topology")
            && !answerSources.ContainsKey("deploy-topology");
        if (incomplete || unconfirmedTopology)
        {
            // 先校验旧配方与历史默认组合一致，再只补问当前组合真正缺失的维度。
            selection = new Selection { Dimensions = new Dictionary<string, string>(dimensions, StringComparer.Ordinal) };
            if (unconfirmedTopology)
                selection.Dimensions.Remove("deploy-topology");
            var engine = new SelectionEngine(_manifest);
            ui?.Line("旧配方缺少当前组合所需的选项，请补充确认：");
            while (true)
            {
                var derived = new List<(string Trait, string Value)>();
                var question = engine.NextQuestion(selection, derived);
                foreach (var (trait, value) in derived)
                {
                    answers[trait] = value;
                    answerSources[trait] = "derived";
                    ui?.Line($"已自动确定 {trait}={value}（当前组合下唯一取值）");
                }
                if (question is null)
                    break;
                if (ui is null)
                    throw new InvalidOperationException($"配方缺少需要确认的选项：{question.Question} 请在项目目录运行交互模式，选择更新项目规则并补充选择。");
                var choice = ui.Choose(question.Question, "取消，不写入", question.Options
                    .Select(option => new UiChoice(option.Label, option.Desc)).ToList());
                if (choice is null)
                    throw new OperationCanceledException();
                var selected = question.Options[choice.Value];
                selection.Dimensions[selected.Trait] = selected.Value;
                answers[selected.Trait] = selected.Value;
                answerSources[selected.Trait] = "manual";
            }
            plan = planner.Plan(selection);
        }

        // 缺少能力记录时由用户选择；显式空数组表示用户关闭全部能力，必须保留。
        HashSet<string> features;
        if (editFeatures && ui is not null)
            features = InteractiveFlow.ChooseFeaturesForPlan(_manifest, ui, plan, recipe.Features);
        else if (recipe.Features is null)
        {
            var available = FeatureSelection.Available(_manifest, plan)
                .Where(feature => !feature.Id.Equals("ai-capability", StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (ui is null && available.Count > 0)
                throw new InvalidOperationException("配方缺少能力选择，请在项目目录运行交互模式，选择更新项目规则并补充选择。");
            features = available.Count == 0
                ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                : ui!.ChooseMany("旧配方缺少能力记录，请选择本次启用的能力：",
                    available.Select(feature => new UiChoice(feature.Label, feature.Desc)).ToList(),
                    Array.Empty<int>())
                    .Select(index => available[index].Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (FeatureSelection.Defaults(_manifest, plan).Contains("ai-capability"))
                features.Add("ai-capability");
        }
        else
            features = FeatureSelection.Normalize(_manifest, plan, recipe.Features);
        var files = _renderer.Plan(_manifest, plan, features);

        var notes = new List<string>();
        if (!string.IsNullOrWhiteSpace(recipe.ManifestVersion)
            && !recipe.ManifestVersion.Equals(_manifest.Vars.Version, StringComparison.Ordinal))
        {
            // 能走到这里只剩「配方旧于当前」的正常升级路径（降级已在入口守卫拒绝）
            notes.Add($"配方记录于规则版本 {recipe.ManifestVersion}，当前为 {_manifest.Vars.Version}：规则内容有更新，正文已按当前（更新后）规则生成");
        }

        // 早期 React + .NET 的 AI 组合只能选单工程。保留历史选择，避免升级隐式换栈。
        if (PackResolver.IsNewer("3.57.0", recipe.ManifestVersion)
            && selection.Dimensions.GetValueOrDefault("backend") == "dotnet"
            && selection.Dimensions.GetValueOrDefault("frontend") == "react"
            && selection.Dimensions.GetValueOrDefault("ai-capability") == "yes"
            && selection.Dimensions.GetValueOrDefault("arch-style") == "single")
            notes.Add("已沿用原配方的单项目架构。若后端实际为多项目，请选「重新选择技术栈」，选择多项目架构并保留 AI 能力。");

        // 已定制的设计系统文件属于产品资产：重放同样保留本地版本
        if (files.Any(file => file.Output.Equals("design-system.yaml", StringComparison.OrdinalIgnoreCase))
            && DesignSystemGuard.ShouldPreserve(targetDirectory))
        {
            // 保留前比对技术栈锚点：本地文件疑似旧组合基线时告警提示重置，不静默保留
            var baselineContent = files
                .First(file => file.Output.Equals("design-system.yaml", StringComparison.OrdinalIgnoreCase))
                .Content;
            var stackWarning = DesignSystemGuard.GetTechStackMismatchWarning(targetDirectory, baselineContent);
            files = files
                .Where(file => !file.Output.Equals("design-system.yaml", StringComparison.OrdinalIgnoreCase))
                .ToList();
            notes.Add("检测到已定制的 design-system.yaml：保留本地版本，本次不覆盖");
            if (stackWarning is not null)
                notes.Add(stackWarning);
        }

        // 回写配方：版本与时间刷新为本次重放，selection / component_ids / 能力随之更新
        var record = RecipeRecorder.BuildComposition(
            _manifest, selection, plan.ComponentIds, recipe.Mode,
            answers, answerSources, features, files);

        // 技能勾选随配方重放：记录保持 skills / skill_targets，供调用方在规则落盘后同步技能
        record = RecipeRecorder.WithSkills(record, recipe.Skills, recipe.SkillTargets, recipe.SkillExclusions)
            with { ExtraFields = recipe.ExtraFields };
        if (!editFeatures)
            record = SkillMigration.Apply(_manifest, record, targetDirectory, notes);

        return new ReplayResult(plan, features, files, record, notes);
    }

    // 原样解析：组合无法解析（如证据不足）时返回 null，由调用方按缺省值补全后重试；补全后仍失败则错误原样抛出
    private static CompositionPlan? TryPlan(CompositionPlanner planner, Selection selection)
    {
        try
        {
            return planner.Plan(selection);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    // 旧配方兼容：早期记录只有 profile_id，经兼容样例反查完整维度组合
    private Dictionary<string, string> FromLegacyRecipe(RecipeRecord recipe)
    {
        if (string.IsNullOrWhiteSpace(recipe.ProfileId))
            throw new InvalidOperationException("配方缺少 selection 与 profile_id，无法重建组合选择。");

        var caseItem = _manifest.CompatibilityCases.FirstOrDefault(item =>
            item.Profile.Equals(recipe.ProfileId, StringComparison.OrdinalIgnoreCase));
        if (caseItem is null)
            throw new InvalidOperationException(
                $"配方仅有 profile_id={recipe.ProfileId}，当前规则未注册对应兼容样例，无法重放。");

        return caseItem.Selection;
    }
}
