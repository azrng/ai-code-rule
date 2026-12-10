namespace RuleAssembler;

// 旧组合残留的处置流：交互路径列出并勾选删除项（写入成功后才执行删除），
// 命令行路径没有确认环节，只告警不删除。两条入口共用同一份清单与文案
internal static class StaleArtifactFlow
{
    // 清理结果：Removed 是至少删掉一项（文件 / 某个目标下的技能目录）的残留项数，Failures 是逐项失败说明
    internal sealed record RemoveResult(int Removed, List<string> Failures);

    // 命令行（--recipe / --upgrade）：只提示，由用户决定是否手动清理或改走交互模式
    public static void Report(IReadOnlyList<StaleArtifact> stale)
    {
        if (stale.Count == 0)
            return;

        Console.WriteLine($"发现 {stale.Count} 个旧组合残留（不在本次产物清单内；命令行模式不自动删除，确认不需要可手动删除，或用交互模式重放时勾选清理）：");
        foreach (var item in stale)
            Console.WriteLine($"  - {Describe(item)}");
    }

    // 交互：未修改的旧产物预选删除；含本地修改、无修改记录的旧产物与技能目录只列出，由用户确认内容不再需要后再勾选。
    // 返回勾选的删除项，空集合 = 全部保留
    public static List<StaleArtifact> Choose(IConsoleUi ui, IReadOnlyList<StaleArtifact> stale)
    {
        Console.WriteLine("检测到旧组合残留（新组合不再产出或不再适用，根规则已不引用，留着会与新规则冲突）：");
        foreach (var item in stale)
            Console.WriteLine($"  - {Describe(item)}");

        var preselected = stale
            .Select((item, index) => (item, index))
            .Where(pair => pair.item.Untouched)
            .Select(pair => pair.index)
            .ToList();
        var picked = ui.ChooseMany(
            preselected.Count > 0
                ? "勾选需要删除的旧组合残留（未修改的旧产物已预选；含本地修改的旧产物与技能目录不预选，确认内容不再需要后再勾选）："
                : "勾选需要删除的旧组合残留（以下各项均不预选，确认内容不再需要后再勾选）：",
            stale.Select(item => new UiChoice(item.Name, item.Detail)).ToList(),
            preselected);

        return picked.Select(index => stale[index]).ToList();
    }

    // 删除确认的残留项；逐项执行，单项失败不影响其余项，失败说明返回给调用方提示
    public static RemoveResult Remove(string targetDirectory, IEnumerable<StaleArtifact> chosen)
    {
        var removed = 0;
        var failures = new List<string>();
        var importer = new SkillImporter();
        foreach (var item in chosen)
        {
            var any = item.IsSkill
                ? RemoveSkill(targetDirectory, importer, item, failures)
                : RemoveRule(targetDirectory, item, failures);
            if (any)
                removed++;
        }

        return new RemoveResult(removed, failures);
    }

    // 删除失败的收尾提示
    public static void ReportFailures(IReadOnlyList<string> failures)
    {
        if (failures.Count == 0)
            return;

        Console.WriteLine($"以下 {failures.Count} 项旧组合残留未能删除，请手动处理：");
        foreach (var failure in failures)
            Console.WriteLine($"  - {failure}");
    }

    private static bool RemoveRule(string targetDirectory, StaleArtifact item, List<string> failures)
    {
        try
        {
            File.Delete(PathGuard.GetPathWithin(targetDirectory, item.Name));
            Console.WriteLine($"  已删除 {item.Name}");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            failures.Add($"{Describe(item)}：{ex.Message}");
            return false;
        }
    }

    // 技能按目标逐个删除：某个目标失败（文件被占用 / 只读）不影响其余目标，
    // 失败的目标保留 SKILL.md，下次对账仍会列出
    private static bool RemoveSkill(string targetDirectory, SkillImporter importer, StaleArtifact item, List<string> failures)
    {
        var any = false;
        foreach (var targetId in item.SkillTargets)
        {
            var target = SkillTargets.Find(targetId);
            if (target is null)
                continue;
            try
            {
                if (!importer.Remove(targetDirectory, target, item.Name))
                    continue;
                any = true;
                Console.WriteLine($"  已删除技能 {item.Name}（{target.RelativeRoot}/{item.Name}）");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failures.Add($"技能 {item.Name}（{target.RelativeRoot}/{item.Name}）：{ex.Message}");
            }
        }

        return any;
    }

    private static string Describe(StaleArtifact item)
    {
        return $"{item.Name}（{item.Detail}）";
    }
}
