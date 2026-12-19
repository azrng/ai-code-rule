namespace RuleAssembler;

// 目标项目缺失 .gitignore 时按技术栈生成默认忽略规则（精选自 github/gitignore 标准模板）。
// 只覆盖构建产物、本地环境与编辑器目录，末尾统一带 AI rule 忽略块。
internal static class GitignoreTemplates
{
    // 配方记录文件名（RecipeRecorder.RecordFileName 指向此常量）：记录生成选择，属可复现的项目状态，
    // 随目标仓库提交供团队 --upgrade / --recipe 重放，不进忽略清单；
    // EnsureGitignored 会移除旧版本追加的遗留忽略行
    public const string RecipeEntry = ".ai-rule-profile.json";

    // 生成器本体：使用方式是拷贝到目标项目根目录执行，属于本地产物，不应提交。
    // 用通配覆盖全部发布名变体（use-ai-rule.exe、无扩展名产物与历史带 RID 后缀的副本），避免逐个枚举遗漏
    public const string ExeEntry = "use-ai-rule*";

    // 规则效果反馈记录：目标项目 AI 执行过程的本地登记文件，属本地产物，不随项目提交，回传规则源仓库时显式复制内容
    public const string FeedbackEntry = ".ai-rule-feedback.md";

    // 生成器本地产物忽略条目（配方记录不在此列：属项目状态，随目标仓库提交）
    public static readonly string[] GeneratorEntries = { ExeEntry, FeedbackEntry };

    // AI 工具本地目录：ZCode / Claude Code / Codex / pi / Cursor 等的会话状态、本地缓存与导入副本，属本地产物不提交。
    // 口径与规则源仓库自身 .gitignore 的「ai忽略文件」块一致；其中 .agents / .claude / .zcode / .pi 也是技能导入目标
    // （Codex 技能目录为 .agents/skills，.codex 仅剩其配置与会话状态），默认忽略后技能不再随项目提交，
    // 需要共享技能的项目自行取反（如 !.claude/skills/）。
    // 本清单另被 ProjectDetector 用作项目检测的跳过目录：只能追加目录条目，非目录条目会悄悄改变检测行为
    public static readonly string[] AiToolEntries =
    {
        ".agents/",
        ".zcode/",
        ".claude/",
        ".dotnet/",
        ".codex/",
        ".pi/",
        ".cursor/",
        ".codegraph/",
        ".learnings/"
    };

    // 执行生成器时需要忽略的本地调试产物与敏感配置，避免被提交到目标项目
    public static readonly string[] LocalDevelopmentEntries =
    {
        ".artifacts/",
        "artifacts/",
        ".env",
        ".env.local",
        ".env.*.local"
    };

    // EnsureGitignored 对已存在 .gitignore 的追加清单：生成器本地产物、AI 工具目录与本地调试产物
    public static readonly string[] AllGitignoreEntries =
        GeneratorEntries.Concat(AiToolEntries).Concat(LocalDevelopmentEntries).ToArray();

    public const string GeneratorComment =
        "# AI rule 本地产物、AI 工具目录与本地调试文件（use-ai-rule 生成，勿提交）\n";

    public static readonly string GeneratorBlock =
        GeneratorComment + string.Join("\n", AllGitignoreEntries) + "\n";

    public static string Get(string stackKey)
    {
        return stackKey switch
        {
            "dotnet" => DotNet,
            "python" => Python,
            "node" => Node,
            "hybrid" => Hybrid,
            "webstack" => WebStack,
            "flutter" => Flutter,
            _ => Minimal
        };
    }

    private const string CommonOs =
        "# 操作系统杂项\n" +
        ".DS_Store\n" +
        "Thumbs.db\n" +
        "desktop.ini\n";

    private static readonly string DotNet =
        "# .NET 构建产物与本地环境\n" +
        "[Bb]in/\n" +
        "[Oo]bj/\n" +
        "[Rr]elease/\n" +
        "[Dd]ebug/\n" +
        ".vs/\n" +
        "*.user\n" +
        "*.suo\n" +
        "*.binlog\n" +
        "TestResults/\n" +
        "publish/\n" +
        "*.pubxml.user\n" +
        ".idea/\n" +
        "*.DotSettings.user\n" +
        "\n" + CommonOs + "\n" + GeneratorBlock;

    private static readonly string Python =
        "# Python 构建产物与虚拟环境\n" +
        "__pycache__/\n" +
        "*.py[cod]\n" +
        ".venv/\n" +
        "venv/\n" +
        "dist/\n" +
        "build/\n" +
        "*.egg-info/\n" +
        ".pytest_cache/\n" +
        ".ruff_cache/\n" +
        ".mypy_cache/\n" +
        ".coverage\n" +
        "htmlcov/\n" +
        ".idea/\n" +
        "\n" + CommonOs + "\n" + GeneratorBlock;

    private static readonly string Node =
        "# Node.js 构建产物\n" +
        "node_modules/\n" +
        "dist/\n" +
        "coverage/\n" +
        "*.log\n" +
        ".vite/\n" +
        ".idea/\n" +
        "\n" + CommonOs + "\n" + GeneratorBlock;

    // Web 前后端分离：前端 Node 产物 + .NET 后端产物都要覆盖
    private static readonly string WebStack =
        "# Node.js 构建产物（前端）\n" +
        "node_modules/\n" +
        "dist/\n" +
        "coverage/\n" +
        "*.log\n" +
        ".vite/\n" +
        "\n" +
        "# .NET 构建产物与本地环境（后端）\n" +
        "[Bb]in/\n" +
        "[Oo]bj/\n" +
        ".vs/\n" +
        "*.user\n" +
        "TestResults/\n" +
        "publish/\n" +
        ".idea/\n" +
        "\n" + CommonOs + "\n" + GeneratorBlock;

    private static readonly string Hybrid =
        "# 桌面混合项目构建产物（Go + Node）\n" +
        "node_modules/\n" +
        "dist/\n" +
        "coverage/\n" +
        "*.log\n" +
        "build/bin/\n" +
        "*.exe\n" +
        "*.test\n" +
        "*.out\n" +
        ".idea/\n" +
        "\n" + CommonOs + "\n" + GeneratorBlock;

    private static readonly string Flutter =
        "# Flutter 构建产物\n" +
        ".dart_tool/\n" +
        ".flutter-plugins\n" +
        ".flutter-plugins-dependencies\n" +
        "build/\n" +
        "*.iml\n" +
        ".idea/\n" +
        "\n" + CommonOs + "\n" + GeneratorBlock;

    private static readonly string Minimal =
        "# 通用本地文件\n" +
        "*.log\n" +
        ".idea/\n" +
        ".vscode/\n" +
        "\n" + CommonOs + "\n" + GeneratorBlock;
}
