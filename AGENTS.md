# AGENTS.md

## 项目说明

本仓库用于沉淀和维护不同技术架构下的 AI 协作开发规则模板。

- `fragments/` 是唯一维护源：`arch/<id>/` 维护各架构专属片段，`shared/` 维护跨架构共享小节（子规则通过 `<!-- include: shared/... -->` 引用，改一处同步全部组合），`manifest.json` 维护模块、家族与组合事实（组件 / 约束 / 兼容样例）
- 生成器 `app/RuleAssembler/` 按维度组合把片段拼装为 `AGENTS.md`、`CLAUDE.md`、`GEMINI.md` 与 `backend-AGENTS.md`、`frontend-AGENTS.md`、`doc-AGENTS.md`、`infra-AGENTS.md`、`ui-AGENTS.md`、`application-AGENTS.md`、`infrastructure-AGENTS.md`、`comic-AGENTS.md`、`video-AGENTS.md`、`education-AGENTS.md`、`fiction-AGENTS.md`、`wechat-AGENTS.md` 等子规则文件，部分组合另含 `design-system.yaml`
- 组合内核（持久口径）：manifest 的 `components` / `constraints` / `compatibilityCases` 是维度组合（形态 + 壳 + 前端 + 后端）的唯一事实来源（schema_version 3，`profiles` 节点与旧 Profile 渲染路径已删除，`--emit-all-legacy` 已下线）；组件可用 `coreModuleId` 指定替代默认 `core` 的核心模块（可选字段，schema_version 不升；同一组合只能有一个核心模块、一个根模板，多于一个直接报错；漫画、视频、教育、小说、公众号形态分别用 `comic-core`、`video-core`、`education-core`、`fiction-core`、`wechat-core`，不带软件项目的协作与开发规则），兼容样例携带展示元数据（label / desc / family），检测器候选展示与配方三件套（profile_id / profile_label / family）都按样例取值；维度空间唯一事实源为 wizard.steps，问答剪枝先过 `constraints` 钳制再做结构锚定校验（非 absent 维度取值必须被存续组件表达），`--plan` 与组合解析对违反钳制或缺组件锚定的组合显式报错；`--check` 对每个样例做组合口径输出契约校验（声明 vs 产物）+ 组件问答决策树仿真 + 内置技能校验；`--emit` 按样例输出组合产物；新增技术类型 = 加组件 + 约束 + 兼容样例（含 label / desc / family），不新增其他配置；只有需要独立根规则的非软件形态才另加核心模块与 wizard 形态取值
- 产物回归守卫：`test/RuleAssembler.Tests/emit-baseline.json` 固化全部兼容样例产物的 SHA-256 清单（`EmitBaselineTests` 比对，覆盖意外漂移：改错片段、include 叠加、组件传导面遗漏），规则内容变更导致基线不一致时测试失败；确认变更符合预期后必须刷新基线（`UPDATE_EMIT_BASELINE=1 dotnet test --filter EmitBaseline`）并随变更一起提交，基线文件的 diff 即本次变更的产物审查清单
- `skills/` 是 AI Skills 的唯一维护源：每个技能是一个含 `SKILL.md` 的目录（`dotnet-skills/` 等分组目录只是归档分层，技能 ID 取含 `SKILL.md` 的最外层目录名，短 ID 不含目录前缀），`skills/README.md` 是仓库文档不随包发布。生成器把 `skills/` 全量嵌入发布产物，交互生成在规则文件落盘后提供「选择 Skills 导入」：技能按 manifest `skills` 节点（`id` / `group` / `when`）登记的领域分组树形多选，并把本次组合推荐的技能集中放在首组预选（`when` 复用 wizard 维度语义，单组 = 组内全部命中、多组 = 任一组命中、组内取值支持任一命中清单，条件缺省 = 恒不预选仅分组展示；`--check` 校验登记 ID 与内置技能一致、维度取值可被问答表达）；未登记技能兜底归「其他」组。首次导入由用户勾选工具，之后可沿用配方里的目标；确认后按项目级目录约定整体拷贝（Codex / OMP 共用 `.agents/skills/<技能>/`（配方目标为 `codex`），旧配方的 `pi` 目标与排除项合并到该目标，不读取或清理 `.pi`，历史误写的 `.codex/skills` 同名技能在导入时自动迁移清理；ZCode → `.zcode/skills/<技能>/`、Claude Code → `.claude/skills/<技能>/`）。生成规则后的导入和无配方的单独导入采用追加语义，未选中的技能不动，目标目录已存在同名技能（含 SKILL.md）时先提示覆盖或跳过（跳过的目标 / 技能对保留本地版本，并记入配方排除清单；覆盖 = 暂存完整内置版本后整体替换同名目录，清理上游删改文件的残留，无 SKILL.md 的目录不算同名技能不删除）；`--recipe` / `--upgrade` 重放按配方同步、同名技能按内置版本整体替换。规则落盘后先保存配方与忽略规则；成功导入与明确保留的技能记录于 `.ai-rule-profile.json` 的 `skills` / `skill_targets` / `skill_exclusions`；交互重放在写入前展示同名技能冲突并提供保留或覆盖选择
- 已有配方时选择「管理 Skills」，按项目各工具目录中含 `SKILL.md` 的内置技能并集预选并标注工具，含 Codex 旧目录。只同步本次选中的工具，勾选补齐、取消勾选删除、全部取消可清空，同名内容一致的副本保持原样，差异副本可覆盖或保留。列出增删清单并确认后才执行，导入失败时暂停删除。按工具和技能更新已有配方的重放范围与排除项，未选工具保持原样，不生成规则文件。交互升级跳过内容一致的技能，恢复同步仅列出实际存在的排除项。换栈时保留未清理的技能记录。「调整规则配置」仅更新规则能力，不同步技能。
- 换组合后的旧产物对账（换栈如 Blazor → React、关闭能力、规则演进）：交互「重新选择技术栈」、交互重放与 `--recipe` / `--upgrade` 在写入前对账，只识别确定由生成器产出的项——旧配方 `files` 里不在本次产物清单的规则文件（不在生成器产物名内的条目须哈希与磁盘一致才列，防手改配方把项目文件列进来）、带生成器规则头（`rule_id:`）的生成器产物名存量文件（覆盖配方已被覆盖成新组合或配方未随仓库提交的项目）、旧配方记录且 `when` 不再匹配新组合的技术栈技能（记在 `skill_exclusions` 的保留项除外）；交互路径列出残留并勾选清理，与旧配方哈希一致的未修改产物预选，含本地修改 / 无修改记录 / 技能目录只列不预选，新规则落盘后才删除，确认环节取消不删；命令行路径只告警不删除；`design-system.yaml` 属于产品资产永不列为残留；配方字段畸形（null / 空项）只少报不报错；项目检测跳过 AI 工具目录（`.zcode/` 等，清单与 `.gitignore` 的 AI 工具目录同源），导入技能自带的示例文件不算项目证据
- `design-system.yaml` 的颜色、主题、字体、风格关键词是内置基线而非固定规范：规则层要求按产品品牌定制（`meta.status` 从「基线待定制」改为「已定制」），生成器对已定制的本地文件保留不覆盖；定制口径统一维护在 `shared/ui/design-system-liveness.md`，改一处同步全部界面子规则
- 通用执行约束需在各架构模板间保持一致；Windows / PowerShell 场景下统一禁止使用 `&&` 链式命令
- 通用注释口径需在各架构模板间保持一致：如果编写注释（含代码注释、文档注释、XML 注释、Go doc 注释等），统一使用中文，不使用纯英文注释
- 通用拆分口径需在各架构模板间保持一致：单个类、页面、组件、页面基类应保持职责单一，避免巨型文件和巨型类。发现文件持续膨胀、单类职责过多、阅读成本明显升高时，必须优先拆分为更小的组件、服务、辅助类或局部模块。禁止编写超大页面基类、超大工具类、超大 Service 类，禁止把多个无关职责长期堆在同一个类中。

## 规则效果反馈承接

目标项目会把规则命中 / 违反情况记录到其根目录 `.ai-rule-feedback.md`（条目约定见生成规则 `collaboration-AGENTS.md` 的「规则效果反馈」小节；漫画、视频、教育、小说和公众号项目没有协作子规则，各自根规则与软件协作子规则共用 `shared/common/rule-feedback.md`，由 `ComicProjectTests` 逐行比对防漂移；该文件是待处理清单，本地产物，已由生成器加入目标项目 `.gitignore` 不随项目提交，回传时直接粘贴文件内容）。承接口径统一维护在 `doc/规则效果反馈承接.md`：收集登记 → 按其「变更归属」表归属 → 改 `fragments/` → 验证升版 → 回传处理结果，由目标项目删除已处理条目。处理反馈时遵循该文件，不临时另立口径。

其中技能（skills）类条目直接修改 `skills/` 对应技能目录并核对内容（对照上游官方源或实战项目），无需 emit 基线刷新；但由于内容随 exe 发布统一携带版本号，技能变更后发版时同样递增 `vars.version`（emit 基线仍只在 fragments 变更时刷新），修正后由目标项目重新导入或 `--upgrade` 重放同步（同名技能按内置版本整体替换），回执口径与规则条目一致。

发布形态为 exe + 仅含 exe 的更新 zip + latest.json 清单（exe 是用户下载主产物，zip 仅供自更新压缩传输；内容包与包缓存已退役）：由 `.github/workflows/release.yml` 在推送 master 时自动发布，版本唯一事实源是 `fragments/manifest.json` 的 `vars.version`（`x.y.z`），exe（InformationalVersion 注入）、Release tag（v<版本>）、latest.json 同源；规则与技能内容全量打进 exe（程序集内嵌资源），不存在独立的包文件与包缓存，「内容落后于引擎」的中间态不再存在。改 fragments / skills / 生成器代码都必须升版（emit 基线仍只在规则内容变更时刷新），CI 对 push 触发的发布校验版本严格大于已发布最高 tag，不升版直接失败。latest.json 的 `engine_version` 是旧版 exe（2.x 引擎轨道口径）的兼容字段、写同值，助其一次性迁移到新 exe；新 exe 更新检查把 latest.json 的统一版本对照 exe 版本，落后且同时带 `engine_sha256` 与 `engine_package_sha256` 即确认后自更新（本机已校验 exe 缓存命中，或下载仅含 exe 的 zip → 校验 zip 与 exe → 原子替换；缓存根 `%LOCALAPPDATA%\use-ai-rule\`，`USE_AI_RULE_CACHE` 可整体替换，多目录副本命中已校验缓存免下载），安装成功即退出并提示重新运行生效——不做自动拉起（分离进程会与终端抢同一控制台的输入，菜单看似卡死）。仅生成器代码（`app/RuleAssembler/`）变更同样升版推 master，CI 自动出新 exe。exe 启动时经 PackResolver 决定内容来源：`--pack` 指定包（zip / 已解包目录，硬失败语义，本地验证用）→ 程序集内嵌兜底；`--offline` 仅表示跳过网络更新检查；交互模式启动时另做一次性更新检查（latest.json，失败降级），单 exe 无网络永远可用。

其中「冗余」反馈的判定、证据门槛与候选规则维护在 `doc/规则退役清单.md`，不得凭单次体验删除规则。
提交纪律：标题遵循 Conventional Commits；正文总计 ≤8 行且 ≤600 字符，只写任务指针（批次任务 ID 或 rulelog 路径）、变更要点与真实风险；根因分析、拍板过程、验证细节放 `TASK.md` 档案行、`tasks/<ID>.md` 或 rulelog，不在提交正文复述。

其中「rule / skill 放错平面」类条目（规范错放技能失去强制力、how-to 手册错放 rule 吃上下文预算）的判定测试与待处理项维护在 `doc/规则技能归属处理清单.md`；归属判定统一按其判定测试执行，处理时按清单分组（A 冲突缺陷 / B 基线上移 / C 拆基线+手册 / D 边缘）推进并回写处理记录。

---
