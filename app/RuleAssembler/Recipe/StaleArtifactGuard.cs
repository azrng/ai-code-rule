namespace RuleAssembler;

// 旧组合残留项：Name 是规则文件输出名（如 ui-AGENTS.md）或技能 ID。
// Untouched = 磁盘内容仍与旧配方记录的生成时哈希一致，可安全删除；
// IsSkill 区分技能残留，其 SkillTargets 列出该技能仍存在的导入目标 ID（规则文件残留恒为空）
internal sealed record StaleArtifact(string Name, string Detail, bool Untouched, bool IsSkill = false)
{
    public IReadOnlyList<string> SkillTargets { get; init; } = Array.Empty<string>();
}

// 重新生成 / 重放前的产物清单对账：换组合（如 Blazor → React 后遗留的 ui-AGENTS.md）、
// 关闭能力或规则演进后，旧产物不再产出，根规则也不再引用，但文件留在项目里仍会被 AI 工具读到并与新规则冲突。
// 只识别确定由生成器产出的项——旧配方记录的产物与技能，或带生成器规则头的生成器产物名文件；不做内容推断
internal static class StaleArtifactGuard
{
    private const string DesignSystemFile = "design-system.yaml";
    private const int HeaderLineLimit = 12;

    // 对账入口：currentFiles 是本次计划的产物清单；design-system.yaml 属于产品资产，在不在清单内都不参与对账。
    // currentSelection 是本次组合的维度选择（技能适用条件按它判定，重放路径可不传）
    public static List<StaleArtifact> Find(
        Manifest manifest,
        string targetDirectory,
        RecipeRecord? previous,
        IReadOnlyList<PlannedFile> currentFiles,
        Selection? currentSelection = null)
    {
        var currentOutputs = currentFiles.Select(file => file.Output).ToList();
        var known = KnownOutputNames(manifest);
        var tracked = FindTrackedOutputs(targetDirectory, previous, currentOutputs, known);
        var untracked = FindUntrackedOutputs(targetDirectory, currentOutputs, known, tracked.Select(item => item.Name));
        return tracked
            .Concat(untracked)
            .Concat(FindStaleSkills(manifest, targetDirectory, previous, currentSelection))
            .ToList();
    }

    // 旧配方记录的产物中不在本次清单内的文件。design-system.yaml 不产出时同样保留
    // （已定制保留 / 能力关闭均如此），不列为残留
    private static List<StaleArtifact> FindTrackedOutputs(
        string targetDirectory,
        RecipeRecord? previous,
        IReadOnlyCollection<string> currentOutputs,
        IReadOnlySet<string> known)
    {
        var result = new List<StaleArtifact>();
        if (previous?.Files is not { } trackedFiles)
            return result;

        var current = new HashSet<string>(currentOutputs, StringComparer.OrdinalIgnoreCase);
        // 配方可能被手改或损坏：空白条目跳过，不因单个坏条目中断整个流程
        foreach (var output in trackedFiles.Where(item => !string.IsNullOrWhiteSpace(item))
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (current.Contains(output) || output.Equals(DesignSystemFile, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!TryGetExistingFile(targetDirectory, output, out var path))
                continue;

            var untouched = previous.FileHashes is not null
                && previous.FileHashes.TryGetValue(output, out var hash)
                && IsUnmodifiedSafely(path, hash);

            // 不在生成器产物名内的条目只可能来自手改配方，须哈希与磁盘一致才列为残留，避免把项目文件当成旧产物
            if (!untouched && !known.Contains(output))
                continue;

            result.Add(new StaleArtifact(output, untouched ? "旧配方产物，未修改" : "旧配方产物，含本地修改或无修改记录", untouched));
        }

        return result;
    }

    // 无配方记录的存量残留：文件名是生成器产物名、带生成器规则头，但不在本次清单内。
    // 覆盖旧版生成器换栈后已把配方覆盖成新组合的项目，以及配方未随仓库提交的检出
    private static List<StaleArtifact> FindUntrackedOutputs(
        string targetDirectory,
        IReadOnlyCollection<string> currentOutputs,
        IReadOnlySet<string> known,
        IEnumerable<string> alreadyTracked)
    {
        var current = new HashSet<string>(currentOutputs, StringComparer.OrdinalIgnoreCase);
        var excluded = new HashSet<string>(alreadyTracked, StringComparer.OrdinalIgnoreCase);
        var result = new List<StaleArtifact>();
        // 按名称排序保证提示顺序稳定
        foreach (var name in known.OrderBy(item => item, StringComparer.OrdinalIgnoreCase))
        {
            if (current.Contains(name) || excluded.Contains(name)
                || name.Equals(DesignSystemFile, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!TryGetExistingFile(targetDirectory, name, out var path) || !HasGeneratorHeader(path))
                continue;

            result.Add(new StaleArtifact(name, "带生成器规则头但不在本次产物清单内，无配方记录", false));
        }

        return result;
    }

    // 适用条件与新组合不再匹配的技术栈技能（旧配方记录的导入项）。
    // 无适用条件的技能与组合无关不列；旧配方带维度选择时，还要求该技能在旧组合下确属推荐项——
    // 用户跨栈手动勾选的技能不做推断
    private static List<StaleArtifact> FindStaleSkills(
        Manifest manifest, string targetDirectory, RecipeRecord? previous, Selection? currentSelection)
    {
        var result = new List<StaleArtifact>();
        if (previous?.Skills is not { Count: > 0 } || previous.SkillTargets is not { Count: > 0 } || currentSelection is null)
            return result;

        var importer = new SkillImporter();
        // 用户此前选择「保留已有 Skills」的目标 / 技能对留的是本地版本，不属于生成器为旧组合导入的残留
        var excluded = (previous.SkillExclusions ?? new List<string>())
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var targets = previous.SkillTargets
            .Select(id => SkillTargets.Find(id))
            .Where(target => target is not null)
            .Cast<SkillTarget>()
            .ToList();
        foreach (var skillId in previous.Skills.Where(id => !string.IsNullOrWhiteSpace(id)))
        {
            var definition = manifest.Skills.FirstOrDefault(item => item.Id.Equals(skillId, StringComparison.OrdinalIgnoreCase));
            if (definition is null || definition.When is not { Count: > 0 })
                continue;
            if (SkillCatalog.Matches(definition, currentSelection.Dimensions))
                continue;
            if (previous.Selection is { Count: > 0 } && !SkillCatalog.Matches(definition, previous.Selection))
                continue;

            var present = targets
                .Where(target => !excluded.Contains($"{target.Id}/{skillId}")
                    && importer.Exists(targetDirectory, target, skillId))
                .Select(target => target.Id)
                .ToList();
            if (present.Count == 0)
                continue;

            var roots = present
                .Select(id => SkillTargets.Find(id)!.RelativeRoot + "/" + skillId)
                .ToList();
            result.Add(new StaleArtifact(skillId, "为旧组合导入的技术栈技能：" + string.Join("、", roots), false, true)
            {
                SkillTargets = present
            });
        }

        return result;
    }

    // 读不出的文件无法证明未修改，按含本地修改处理（只列出不预选）
    private static bool IsUnmodifiedSafely(string path, string hash)
    {
        try
        {
            return RecipeRecorder.IsUnmodified(path, hash);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // 生成器全部产物名：模块与组件声明的文件、指针与根文件（根文件不走声明，固定产出）
    private static HashSet<string> KnownOutputNames(Manifest manifest)
    {
        return manifest.Modules.SelectMany(module => module.Files.Select(file => file.Output))
            .Concat(manifest.Modules.SelectMany(module => module.Pointers))
            .Concat(manifest.Components.SelectMany(component => component.Files.Select(file => file.Output)))
            .Append("AGENTS.md")
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    // 路径必须落在目标目录内且是现有文件；越界 / 无效路径（配方可能被手改）直接跳过
    private static bool TryGetExistingFile(string targetDirectory, string output, out string path)
    {
        path = "";
        if (!PathGuard.TryNormalizeRelative(output, out var canonical))
            return false;
        var candidate = Path.Combine(Path.GetFullPath(targetDirectory), canonical.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(candidate))
            return false;
        path = candidate;
        return true;
    }

    // 生成器规则头：文件以 front matter 起始且头部含 rule_id 字段；读不出按不带处理
    private static bool HasGeneratorHeader(string path)
    {
        try
        {
            var lines = File.ReadLines(path).Take(HeaderLineLimit).ToList();
            if (lines.Count == 0 || !lines[0].TrimStart('\uFEFF', ' ', '\t').StartsWith("---", StringComparison.Ordinal))
                return false;
            return lines.Any(line => line.TrimStart().StartsWith("rule_id:", StringComparison.Ordinal));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
