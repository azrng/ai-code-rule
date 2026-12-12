namespace RuleAssembler;

// 每个实际目录独立记录。Codex 的新旧目录可能同时存在，勾选按技能合并，删除按预览中的实际目录执行。
internal sealed record LocalSkill(SkillTarget Target, SkillInfo Skill, string RelativePath)
{
    public bool Different { get; init; }
    public string Key => $"{Target.Id}/{Skill.Id}";
    public bool Legacy => Target.LegacyRoot is not null && RelativePath.StartsWith(Target.LegacyRoot + "/", StringComparison.Ordinal);

    public static List<LocalSkill> Scan(string directory, IReadOnlyList<SkillInfo> skills, SkillsStore? compare = null)
    {
        var result = new List<LocalSkill>();
        foreach (var target in SkillTargets.All)
        {
            foreach (var root in new[] { target.RelativeRoot, target.LegacyRoot })
            {
                if (root is null)
                    continue;
                foreach (var skill in skills)
                {
                    var path = $"{root}/{skill.Id}";
                    if (File.Exists(PathGuard.GetPathWithin(directory, $"{path}/SKILL.md")))
                    {
                        var copy = new LocalSkill(target, skill, path);
                        result.Add(copy with { Different = compare is not null && !copy.Matches(directory, compare) });
                    }
                }
            }
        }
        return result;
    }

    // 未改动的副本直接保留。额外文件也视为本地修改，避免整体替换时静默丢失。
    public bool Matches(string directory, SkillsStore store)
    {
        var path = SkillImporter.GetSkillPath(directory, RelativePath);
        if (Legacy)
            return false;
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = false
        };
        var count = 0;
        foreach (var item in new DirectoryInfo(path).EnumerateFileSystemInfos("*", options))
        {
            if (item.Attributes.HasFlag(FileAttributes.ReparsePoint))
                return false;
            if (item is FileInfo)
                count++;
        }
        return count == Skill.FileCount && store.ReadFiles(Skill).All(file =>
        {
            var local = PathGuard.GetPathWithin(path, file.RelativePath);
            return File.Exists(local) && file.Content.AsSpan().SequenceEqual(File.ReadAllBytes(local));
        });
    }
}
