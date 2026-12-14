using Spectre.Console;

namespace RuleAssembler;

// 多选菜单使用同一份状态处理检索、分组和翻页。每次仅渲染当前窗口。
internal sealed class SkillPickerPrompt(IAnsiConsole console, SkillPicker picker)
{
    private sealed record Row(string Text, IReadOnlyList<int> Indices, bool Header);
    private int _cursor;
    private List<Row> _rows = [];
    private int Page => Math.Clamp(console.Profile.Height - 7, 3, 12);

    internal IReadOnlyList<int> Run()
    {
        RefreshRows();
        console.Live(Render()).AutoClear(true).Start(context =>
        {
            // 首次读键会阻塞，先显示完整列表，后续按键由 UpdateTarget 刷新。
            context.Refresh();
            while (true)
            {
                var key = console.Input.ReadKey(true) ?? throw new OperationCanceledException();
                switch (key.Key)
                {
                    case ConsoleKey.Enter: return;
                    case ConsoleKey.Escape: throw new OperationCanceledException();
                    case ConsoleKey.UpArrow: _cursor--; break;
                    case ConsoleKey.DownArrow: _cursor++; break;
                    case ConsoleKey.PageUp: _cursor -= Page; break;
                    case ConsoleKey.PageDown: _cursor += Page; break;
                    case ConsoleKey.Home: _cursor = 0; break;
                    case ConsoleKey.End: _cursor = _rows.Count - 1; break;
                    case ConsoleKey.Spacebar:
                        if (_rows.Count > 0)
                            picker.Toggle(_rows[_cursor].Indices);
                        break;
                    case ConsoleKey.Tab:
                        picker.Filter = (picker.Filter + 1) % SkillPicker.Filters.Length;
                        _cursor = 0;
                        break;
                    case ConsoleKey.Backspace:
                        if (picker.Search.Length > 0)
                            picker.Search = picker.Search[..^1];
                        _cursor = 0;
                        break;
                    case ConsoleKey.Delete:
                        picker.Search = "";
                        picker.Filter = _cursor = 0;
                        break;
                    default:
                        if (!char.IsControl(key.KeyChar))
                        {
                            picker.Search += key.KeyChar;
                            _cursor = 0;
                        }
                        break;
                }
                RefreshRows();
                context.UpdateTarget(Render());
            }
        });
        return picker.Selected;
    }

    private void RefreshRows()
    {
        _rows.Clear();
        foreach (var group in picker.Visible())
        {
            _rows.Add(new Row($"{group.Title}（{group.SkillIndices.Count}）", group.SkillIndices, true));
            foreach (var index in group.SkillIndices)
            {
                var item = picker.Choices[index];
                _rows.Add(new Row($"{item.Label}  {item.Desc}", [index], false));
            }
        }
        _cursor = Math.Clamp(_cursor, 0, Math.Max(0, _rows.Count - 1));
    }

    private Markup Render()
    {
        var start = Math.Max(0, _cursor - Page + 1);
        var lines = new List<string>
        {
            Markup.Escape(picker.Title),
            $"[bold]已选 {picker.Checked.Count}/{picker.Choices.Count}[/]  {SkillPicker.Filters[picker.Filter]}  搜索 {Markup.Escape(picker.Search)}"
                + (_rows.Count > Page ? $"  · {_cursor + 1}/{_rows.Count}" : "")
        };
        if (_rows.Count == 0)
            lines.Add("[grey]没有匹配项，按 Delete 清除筛选[/]");
        for (var i = start; i < Math.Min(start + Page, _rows.Count); i++)
        {
            var row = _rows[i];
            var count = row.Indices.Count(picker.Checked.Contains);
            var check = count == 0 ? "□" : count == row.Indices.Count ? "■" : "◩";
            var line = (i == _cursor ? "> " : "  ") + (row.Header ? "" : "  ") + check + " " + row.Text;
            var style = i == _cursor ? "black on cyan" : row.Header ? "bold cyan" : "default";
            lines.Add($"[{style}]{Markup.Escape(Clip(line))}[/]");
        }
        lines.Add("[grey]输入搜索 · Tab 筛选 · Delete 清除 · 空格勾选项或整组 · 回车确认 · Esc 取消[/]");
        return new Markup(string.Join("\n", lines));
    }

    private string Clip(string line)
    {
        var width = 0;
        for (var i = 0; i < line.Length; i++)
        {
            width += line[i] < 128 ? 1 : 2;
            if (width >= console.Profile.Width - 2)
                return line[..i] + "…";
        }
        return line;
    }
}
