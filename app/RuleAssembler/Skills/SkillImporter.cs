namespace RuleAssembler;

// Skills 导入目标（项目级目录约定，按各工具实际发现的目录）：
// Codex 和 OMP 共用 .agents/skills，只登记一个目标，避免重复扫描和写入。
internal sealed record SkillTarget(string Id, string Label, string RelativeRoot, string? LegacyRoot = null);

internal static class SkillTargets
{
    public static readonly IReadOnlyList<SkillTarget> All = new[]
    {
        // Codex 只发现 .agents/skills（项目级向上探测与用户级 ~/.agents/skills 同标准）；
        // LegacyRoot 是历史版本误写的 .codex/skills（Codex 不读取），导入同名技能时顺手清理迁移
        new SkillTarget("codex", "Codex / OMP", ".agents/skills", ".codex/skills"),
        new SkillTarget("zcode", "ZCode", ".zcode/skills"),
        new SkillTarget("claude", "Claude Code", ".claude/skills")
    };

    public static SkillTarget? Find(string id)
    {
        if (string.Equals(id, "omp", StringComparison.OrdinalIgnoreCase))
            id = "codex";
        return All.FirstOrDefault(target => target.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    }
}

// 技能释放：按 <目标目录>/<RelativeRoot>/<技能ID>/ 整体写入，字节级原样拷贝；导入是追加语义，未选中的技能不动。
// 同名技能（以 SKILL.md 为准）先准备完整版本再替换目录，清理旧文件；无 SKILL.md 的目录沿用追加语义。
// 技能不单独加入 .gitignore，但 .claude/ 等工具目录已随生成器默认忽略，需共享技能的项目自行取反（如 !.claude/skills/）
internal sealed class SkillImporter
{
    // 冲突检测键集合：「<targetId>/<skillId>」表示该目标下已存在同名技能目录（以 SKILL.md 为准）。
    // 冲突的处置（覆盖 / 跳过）由调用方决定，本类只负责发现与按 skipKeys 落盘
    public HashSet<string> DetectConflicts(
        string rootDirectory, IReadOnlyList<SkillTarget> targets, IReadOnlyList<SkillInfo> skills)
    {
        var conflicts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var target in targets)
        {
            foreach (var skill in skills)
            {
                var marker = PathGuard.GetPathWithin(rootDirectory, $"{target.RelativeRoot}/{skill.Id}/SKILL.md");
                if (File.Exists(marker))
                    conflicts.Add($"{target.Id}/{skill.Id}");
            }
        }

        return conflicts;
    }

    // 已导入技能的存在判定：以 SKILL.md 为准，无 SKILL.md 的目录不算技能
    public bool Exists(string rootDirectory, SkillTarget target, string skillId)
    {
        return File.Exists(PathGuard.GetPathWithin(rootDirectory, $"{target.RelativeRoot}/{skillId}/SKILL.md"));
    }

    // 删除已导入的技能目录（换组合后不再适用的技术栈技能），返回是否有目录被删除。
    // 同样以 SKILL.md 为准：不属于技能的同名目录不动；历史误写目录一并清理
    public bool Remove(string rootDirectory, SkillTarget target, string skillId)
    {
        var removed = RemoveSkillDirectory(rootDirectory, $"{target.RelativeRoot}/{skillId}");
        if (target.LegacyRoot is not null)
            removed |= RemoveSkillDirectory(rootDirectory, $"{target.LegacyRoot}/{skillId}");
        return removed;
    }

    // 其余内容先删、SKILL.md 最后删：中途失败（文件被占用 / 只读）时技能仍可被识别，下次对账会再次列出
    internal static bool RemoveSkillDirectory(string rootDirectory, string relativeRoot)
    {
        var path = GetSkillPath(rootDirectory, relativeRoot);
        var marker = Path.Combine(path, "SKILL.md");
        if (!File.Exists(marker))
            return false;
        foreach (var entry in Directory.GetFileSystemEntries(path))
        {
            if (entry.Equals(marker, StringComparison.OrdinalIgnoreCase))
                continue;
            if (Directory.Exists(entry))
                Directory.Delete(entry, recursive: true);
            else
                File.Delete(entry);
        }

        File.Delete(marker);
        Directory.Delete(path);
        return true;
    }

    // written 单位是文件数；同一技能会向每个选中目标各写一份，skipKeys 命中的「目标/技能」组合原样保留并打印跳过说明
    public int Import(
        string rootDirectory,
        IReadOnlyList<SkillTarget> targets,
        IReadOnlyList<SkillInfo> skills,
        SkillsStore store,
        IReadOnlySet<string>? skipKeys = null,
        Action<string, Exception>? onFailure = null)
    {
        var written = 0;
        foreach (var target in targets)
        {
            foreach (var skill in skills)
            {
                if (skipKeys is not null && skipKeys.Contains($"{target.Id}/{skill.Id}"))
                {
                    Console.WriteLine($"  [{target.Id}] {skill.Id}（已存在同名技能，跳过）");
                    continue;
                }

                try
                {
                    written += ImportSkill(rootDirectory, target, skill, store);
                }
                catch (Exception ex) when (onFailure is not null && ex is IOException or UnauthorizedAccessException)
                {
                    onFailure($"{target.Id}/{skill.Id}", ex);
                }
            }
        }

        return written;
    }

    private static int ImportSkill(string rootDirectory, SkillTarget target, SkillInfo skill, SkillsStore store)
    {
        var skillRoot = GetSkillPath(rootDirectory, $"{target.RelativeRoot}/{skill.Id}");
        var legacyPath = target.LegacyRoot is null ? null : GetSkillPath(rootDirectory, $"{target.LegacyRoot}/{skill.Id}");
        var files = store.ReadFiles(skill);
        var previousVersion = File.Exists(Path.Combine(skillRoot, "SKILL.md"));
        if (Directory.Exists(skillRoot) && !previousVersion)
        {
            // 不属于已有技能的目录沿用追加语义，保留里面的其他文件。
            WriteSkillFiles(skillRoot, files);
        }
        else
        {
            var temporary = $"{skillRoot}.staging-{Guid.NewGuid():N}";
            var backup = $"{temporary}.backup";
            try
            {
                WriteSkillFiles(temporary, files);
                if (previousVersion)
                    Directory.Move(skillRoot, backup);
                try
                {
                    Directory.Move(temporary, skillRoot);
                }
                catch
                {
                    if (Directory.Exists(backup))
                        Directory.Move(backup, skillRoot);
                    throw;
                }

                TryRemoveTemporaryDirectory(backup);
            }
            finally
            {
                TryRemoveTemporaryDirectory(temporary);
            }
        }

        if (legacyPath is not null && File.Exists(Path.Combine(legacyPath, "SKILL.md")))
            TryRemoveTemporaryDirectory(legacyPath);

        Console.WriteLine($"  [{target.Id}] {skill.Id}（{files.Count} 个文件）");
        return files.Count;
    }

    // 工具目录、skills 目录或技能本身可能链接到共享目录，不能沿链接改写或清理项目外的文件。
    internal static string GetSkillPath(string directory, string relativeRoot)
    {
        var path = PathGuard.GetPathWithin(directory, relativeRoot);
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        for (var current = new DirectoryInfo(path); current is not null && current.FullName != root; current = current.Parent)
        {
            if (current.LinkTarget is not null)
                throw new IOException($"技能路径包含目录链接，无法安全同步：{current.FullName}");
        }
        return path;
    }

    private static void WriteSkillFiles(string directory, IReadOnlyList<SkillFile> files)
    {
        foreach (var file in files)
        {
            var path = PathGuard.GetPathWithin(directory, file.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, file.Content);
        }
    }

    private static void TryRemoveTemporaryDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"未能清理 Skills 旧目录 {path}：{ex.Message}");
        }
    }
}
