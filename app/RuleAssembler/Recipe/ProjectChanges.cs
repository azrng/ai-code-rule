namespace RuleAssembler;

// 执行前验证配方可写。替换和删除的目录先在项目内暂存，配方原子写入成功后才清理备份。
internal sealed class ProjectChanges : IDisposable
{
    private readonly string _root;
    private readonly string _backup;
    private readonly Stack<Action> _undo = new();
    private bool _keepBackup;

    internal ProjectChanges(string root)
    {
        _root = root;
        var recipe = Path.Combine(root, RecipeRecorder.RecordFileName);
        if (File.Exists(recipe))
        {
            try
            {
                if (File.GetAttributes(recipe).HasFlag(FileAttributes.ReadOnly))
                    throw new UnauthorizedAccessException("文件为只读");
                using var check = File.Open(recipe, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new IOException($"无法写入 {RecipeRecorder.RecordFileName}，请解除只读或文件占用后重试。本次未修改项目。", ex);
            }
        }
        _backup = Directory.CreateDirectory(Path.Combine(root, $".rule-backup-{Guid.NewGuid():N}")).FullName;
    }

    private void SaveFile(string path)
    {
        if (!File.Exists(path))
        {
            _undo.Push(() =>
            {
                if (File.Exists(path))
                    File.Delete(path);
            });
            return;
        }

        var backup = Path.Combine(_backup, Guid.NewGuid().ToString("N"));
        File.Copy(path, backup);
        _undo.Push(() =>
        {
            if (!File.Exists(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(File.ReadAllBytes(backup)))
                File.Copy(backup, path, true);
        });
    }

    public int WriteRules(IReadOnlyList<PlannedFile> files)
    {
        if (files.Count == 0)
            return 0;
        foreach (var file in files)
            SaveFile(PathGuard.GetPathWithin(_root, file.Output));
        return new OutputWriter().WriteFiles(_root, files);
    }

    public void RemoveSkill(string relative)
    {
        var path = SkillImporter.GetSkillPath(_root, relative);
        if (!File.Exists(Path.Combine(path, "SKILL.md")))
            return;
        var backup = Path.Combine(_backup, Guid.NewGuid().ToString("N"));
        Directory.Move(path, backup);
        _undo.Push(() => Directory.Move(backup, path));
    }

    // 单项失败只回滚当前工具下的这个技能，其余项仍可继续导入。
    public int Install(SkillTarget target, SkillInfo skill, SkillsStore store)
    {
        var checkpoint = _undo.Count;
        try
        {
            var relative = $"{target.RelativeRoot}/{skill.Id}";
            var path = SkillImporter.GetSkillPath(_root, relative);
            RemoveSkill(relative);
            if (target.LegacyRoot is not null)
                RemoveSkill($"{target.LegacyRoot}/{skill.Id}");
            if (Directory.Exists(path))
            {
                // 无标记目录只合并，备份即将写入的文件，不能挪走用户目录。
                foreach (var file in store.ReadFiles(skill))
                    SaveFile(SkillImporter.GetSkillPath(path, file.RelativePath));
            }
            else
            {
                _undo.Push(() =>
                {
                    if (Directory.Exists(path))
                        Directory.Delete(path, recursive: true);
                });
            }
            return new SkillImporter().Import(_root, [target], [skill], store);
        }
        catch
        {
            Rollback(checkpoint);
            throw;
        }
    }

    public void Commit(RecipeRecord record, string stackKey)
    {
        if (_keepBackup)
            throw new IOException("有项目未能恢复，未提交配方。");
        SaveFile(Path.Combine(_root, ".gitignore"));
        var recorder = new RecipeRecorder();
        recorder.EnsureGitignored(_root, stackKey);
        recorder.Write(_root, record);
        _undo.Clear();
    }

    private void Rollback(int checkpoint)
    {
        while (_undo.Count > checkpoint)
        {
            try { _undo.Pop()(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _keepBackup = true;
                Console.Error.WriteLine($"未能完整恢复，请检查备份目录 {_backup}。{ex.Message}");
            }
        }
    }

    public void Dispose()
    {
        Rollback(0);
        if (_keepBackup)
            return;
        try { Directory.Delete(_backup, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"备份目录未能清理：{_backup}。{ex.Message}");
        }
    }
}
