namespace RuleAssembler;

// 纯文本编号输入实现：用于 stdin 重定向（echo 管道冒烟、CI）等非交互场景，
// 多选确认保留当前勾选，输入编号可调整；技能列表另外支持关键词和筛选
internal sealed class PlainConsoleUi : IConsoleUi
{
    public int? Choose(string title, string zeroHint, IReadOnlyList<UiChoice> choices)
    {
        Console.WriteLine(title);
        for (var i = 0; i < choices.Count; i++)
        {
            var suffix = string.IsNullOrWhiteSpace(choices[i].Desc) ? "" : $" — {choices[i].Desc}";
            Console.WriteLine($"  {i + 1}. {choices[i].Label}{suffix}");
        }

        Console.Write($"输入编号 (1-{choices.Count})，0 {zeroHint}：");
        while (true)
        {
            var input = Console.ReadLine()?.Trim();
            if (input is null || input == "0")
                return null;
            if (int.TryParse(input, out var index) && index >= 1 && index <= choices.Count)
                return index - 1;

            Console.Write($"输入无效，请输入 1-{choices.Count}，0 {zeroHint}：");
        }
    }

    public IReadOnlyList<int> ChooseMany(string title, IReadOnlyList<UiChoice> choices, IReadOnlyList<int> selected)
    {
        var state = choices.Select((_, index) => selected.Contains(index)).ToArray();
        while (true)
        {
            Console.WriteLine(title);
            for (var i = 0; i < choices.Count; i++)
            {
                var suffix = string.IsNullOrWhiteSpace(choices[i].Desc) ? "" : $" — {choices[i].Desc}";
                Console.WriteLine($"  {i + 1}. [{(state[i] ? "x" : " ")}] {choices[i].Label}{suffix}");
            }

            Console.Write("输入编号切换勾选（可多个，如 1,3），直接回车确认：");
            var input = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(input))
                return Enumerable.Range(0, state.Length).Where(index => state[index]).ToList();
            foreach (var token in input.Split(',', ' ', '，', '、', ';', '；'))
            {
                if (int.TryParse(token.Trim(), out var number) && number >= 1 && number <= state.Length)
                    state[number - 1] = !state[number - 1];
            }
        }
    }

    public IReadOnlyList<int> ChooseManyGrouped(string title, IReadOnlyList<UiChoice> choices,
        IReadOnlyList<SkillGroupChoice> groups, IReadOnlyList<int> selected)
        => SelectSkills(new SkillPicker(title, choices, groups, selected));

    public IReadOnlyList<int> SelectSkills(SkillPicker picker)
    {
        while (true)
        {
            var flat = new List<int>();
            Console.WriteLine(picker.Title);
            Console.WriteLine($"已选 {picker.Checked.Count}/{picker.Choices.Count} · {SkillPicker.Filters[picker.Filter]} · 搜索 {picker.Search}");
            foreach (var group in picker.Visible())
            {
                Console.WriteLine($"  [{group.Title}]");
                foreach (var index in group.SkillIndices)
                {
                    flat.Add(index);
                    var item = picker.Choices[index];
                    Console.WriteLine($"  {flat.Count}. [{(picker.Checked.Contains(index) ? "x" : " ")}] {item.Label} — {item.Desc}");
                }
            }

            Console.Write("编号切换，a 切换可见项，/关键词 搜索，/ 清除，f 切换筛选，回车确认，0 取消：");
            var input = Console.ReadLine()?.Trim();
            if (input is null or "0")
                throw new OperationCanceledException();
            if (input.Length == 0)
                return picker.Selected;
            if (input.StartsWith('/'))
            {
                picker.Search = input[1..];
                if (input.Length == 1)
                    picker.Filter = 0;
            }
            else if (input.Equals("f", StringComparison.OrdinalIgnoreCase))
                picker.Filter = (picker.Filter + 1) % SkillPicker.Filters.Length;
            else if (input.Equals("a", StringComparison.OrdinalIgnoreCase))
                picker.Toggle(flat);
            else
                foreach (var token in input.Split(',', ' ', '，', '、', ';', '；'))
                    if (int.TryParse(token, out var number) && number >= 1 && number <= flat.Count)
                        picker.Toggle([flat[number - 1]]);
        }
    }

    public void Head(string text)
    {
        Console.WriteLine(text);
    }

    public void Line(string text)
    {
        Console.WriteLine(text);
    }

    public void Bullets(IEnumerable<string> items)
    {
        foreach (var item in items)
            Console.WriteLine($"  - {item}");
    }

    public void FileTable(string title, IEnumerable<string> files)
    {
        Console.WriteLine(title);
        foreach (var file in files)
            Console.WriteLine($"  - {file}");
    }

    // 纯文本 / 管道场景不做动画：直接执行（stdout 是日志与编号交互流，插帧只会污染它）
    public T WithProgress<T>(string label, Func<T> action)
        => action();

    // 纯文本是非确认：按行读取 y/n（大小写不敏感，yes/no 亦可），空输入（含流末尾）取默认值
    public bool Confirm(string prompt, bool defaultValue)
    {
        var hint = defaultValue ? "Y/n" : "y/N";
        Console.Write($"{prompt} [{hint}]：");
        while (true)
        {
            var input = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(input))
                return defaultValue;
            if (input is "y" or "yes")
                return true;
            if (input is "n" or "no")
                return false;
            Console.Write($"输入无效，请输入 y 或 n（回车取 {hint}）：");
        }
    }
}
