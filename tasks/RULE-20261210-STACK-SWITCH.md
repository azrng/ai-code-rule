# RULE-20261210-STACK-SWITCH 换组合后的旧产物对账与清理

日期：2026-12-10
版本：3.37.8 → 3.37.9
状态：已完成（实现、验证、独立评审）

## 背景与目标

目标项目从 Blazor + .NET 迁移到 React + .NET 后重新生成规则，暴露三处缺口（用户实测反馈；目标项目 AI 读到残留的 Blazor 正文后把 `ui-AGENTS.md` 手改成 SPA 口径并自定 v4.0.0，该文件从此脱离生成器管理）：

1. **孤儿规则文件**：Blazor 组合产 `ui-AGENTS.md`，React + .NET 组合产 `frontend-AGENTS.md`。交互「重新选择组合」只写新清单，旧配方 `files` 里已不在新清单的文件既不删也不提示；根规则已不引用，AI 工具仍会读到并与新规则冲突。
2. **旧栈技能残留**：`mudblazor`、`browser-walkthrough` 按 `frontend=blazor` 预选导入，换栈后原样留在 `.zcode/skills/` 等目录。
3. **残留技能污染检测**（端到端验证时发现）：`mudblazor` 技能自带 `examples/*.razor`，检测器浅扫把 `.zcode/` 下的示例当成项目源码——迁移后的 React 项目前端维度报 Blazor / React 证据冲突，并压掉后端架构风格证据。

定性核对（`--emit` 55 样例）：React + .NET 四个组合正文 Blazor 字样 0 处，两套组合产物集差异恰为 `ui-AGENTS.md` ↔ `frontend-AGENTS.md`。问题全部在生成器的产物清单管理，不在片段内容；本批不改 `fragments/` 规则正文，只升版本号。

## 变更清单

1. **对账（`StaleArtifactGuard`）**：所有写入路径在写入前找出三类确定由生成器产出的项——
   - 旧配方 `files` 里不在本次产物清单的规则文件，按旧配方哈希判定是否未修改（原样或换行归一化后命中）；不在生成器产物名内的条目只可能来自手改配方，须哈希与磁盘一致才列；
   - 无配方记录的存量文件：文件名是生成器产物名且带生成器规则头（`rule_id:`），覆盖旧版生成器换栈后配方已被覆盖成新组合、或配方未随仓库提交的检出；
   - 旧配方记录、`when` 与新组合不再匹配的技术栈技能（旧配方带维度选择时还要求该技能在旧组合下确属推荐项，跨栈手选的不做推断；记在 `skill_exclusions` 里、用户此前选择保留本地版本的目标 / 技能对除外）。
2. **处置（`StaleArtifactFlow`）**：交互路径（重新选择组合 / 交互重放）列出残留并勾选清理——未修改的旧产物预选；含本地修改、无修改记录、技能目录只列不预选（技能目录被 `.gitignore` 默认忽略，删除后无法经 git 找回）。新规则落盘后才执行删除，任一确认环节取消不删；命令行 `--recipe` / `--upgrade` 没有确认环节，只告警不删除。
3. **安全边界**：`design-system.yaml` 属于产品资产，不产出时同样保留、不列为残留（有配方 / 无配方两条路径都显式跳过）；配方里的越界 / 无效相对路径直接跳过；技能目录以 `SKILL.md` 为准，不属于技能的同名目录不动；不做内容推断。
4. **健壮性**：配方可能被手改或损坏——`files` / `skills` 等字段为 `null` 或含空项时对账只少报不抛异常（评审发现：初版会让三条路径在写入前崩溃，相对 HEAD 是回归）；技能多目标删除逐个执行，某个目标失败不影响其余目标，且其余内容先删、`SKILL.md` 最后删，中途失败后该技能仍可被识别、下次对账会再次列出。
5. **检测器**：`ProjectDetector.SkipDirectories` 并入 AI 工具目录（清单与 `.gitignore` 的 `GitignoreTemplates.AiToolEntries` 同源，该清单注释已注明第二个使用方），导入技能自带的示例文件不再计入技术栈证据。
6. **重构**：本地修改判定的哈希比对抽为 `RecipeRecorder.IsUnmodified`，升级流程与对账共用同一口径（行为等价，读文件异常仍向上抛）；读目标目录已有配方抽为 `RecipeReplayer.TryReadRecipe`（三处重复实现合并）；`PlanUpgrade` 增加按 `RecipeRecord` 的重载，升级流程不再把配方解析两遍。
7. **版本**：3.37.8 → 3.37.9（生成器代码变更升版，规则正文未动）。

## 验证

- 单元测试新增 28 条（`StaleArtifactGuardTests` 27 + `ProjectDetectorTests` 1）：换栈孤儿产物、本地修改不预选、无哈希记录不预选、CRLF 不误判、同组合无残留、关闭能力、越界路径、手改配方列入非产物文件、无配方记录存量文件（含设计系统文件）、技能对账五种边界（推荐项 / 仍适用 / 目录不存在 / 不传维度 / 排除记录）、配方字段畸形（`files` 为 null 或含空项、技能字段含空项）、清理执行（多目标部分失败）、交互默认 / 补勾 / 无可预选项标题、命令行升级 / 交互升级 / 取消不删 / 命令行重放到另一组合目录（含告警断言）、导入技能示例不算证据。
- 全量：完整重建 0 警告 0 错误；351 通过 0 失败；`--check` 55 样例通过、问答决策树 55 可达、58 技能登记校验通过；`--audit` 0 项发现（报告落 `artifacts/test-out/RULE-20261210-STACK-SWITCH/`，未入库）。
- emit 基线：531 条，318 条哈希变更（带版本戳的 md 产物随 3.37.9 轮换），无条目增删，未变的 213 条是 165 个指针文件与 48 个 design-system.yaml。
- 端到端（Debug 构建 + 管道输入，样例项目 `D:\temp\stack-e2e`、`D:\temp\stack-e2e2`，缓存目录经 `USE_AI_RULE_CACHE` 隔离，样例与缓存在收尾时删除）：
  1. Blazor Web App 形态样例生成规则并导入 9 个技能到 `.zcode/skills/`；
  2. 删除 `.razor`、新增 `frontend/package.json`（react）模拟迁移后选「重新选择组合」：检测器修复前报「发现 .razor 组件文件 + 前端证据冲突（Blazor / React）」，需人工回答前端与架构风格；修复后直接确认 React / 单层；
  3. 残留清单列出 `ui-AGENTS.md`（预选）+ `browser-walkthrough`、`mudblazor`；确认后输出「已删除 ui-AGENTS.md」「已删除技能 …」，随后的技能导入走完（推荐项换成 `webapp-testing`），最终文件集无 `ui-AGENTS.md`、`.zcode/skills` 仅剩 8 个通用 / React 技能，配方记录同步为新组合；
  4. 汇总确认处取消：规则与残留文件均未变动；
  5. 存量孤儿（配方已是 React、`ui-AGENTS.md` 不在任何配方里）：`--upgrade` 只告警不删；交互重放列出（标题注明均不预选），勾选后删除并汇总「清理旧组合残留 1 个」；
  6. 畸形配方（`files` 为 null、技能字段含空项）：命令行 `--upgrade` 与交互「重新选择组合」均正常完成（退出码 0）。
- 独立评审（reviewer 子代理，只读）：结论通过，7 条验收标准全部符合；1 个重要项（畸形配方崩溃）与若干提示项已全部处置——采纳并修复：畸形配方、删除文案歧义与无预选项时的标题、设计系统文件在无配方路径的显式跳过、手改配方信任面、技能排除记录、多目标部分失败的提示与计数、注释与事实不符、`IsSkill` 显式判别、重复实现合并、跳过清单耦合注释、测试缺口。未复现 1 项：评审称 4 个文件工作区为 LF，实测全部为 CRLF。
- 测试输出落盘 `artifacts/test-out/RULE-20261210-STACK-SWITCH/`（stale-tests / build / full-test / check / audit-stdout）。

## 回执口径

目标项目升级到 3.37.9 后在项目根目录重新运行：交互模式「按配方重放」或「重新选择组合」会把 `ui-AGENTS.md`（手改版无哈希记录，不预选）与 `mudblazor`、`browser-walkthrough` 等旧栈技能列出供勾选清理。手改的 SPA 口径内容如需保留，先迁到项目自有文件或并入 `frontend-AGENTS.md` 的本地修改（`--upgrade` 默认保留本地修改），再勾选删除。

## 待确认：规则内容候选（未落片）

目标项目 AI 手写的 SPA 口径逐项对照生成器 React 规则后的结论——多数已有对应条款（Tailwind 4 CSS-first + shadcn、CVA + cn、组件内禁直接调 API、lucide-react、雪花 id 按 string、路由守卫、mock 接口注入、表单可访问名称），端口 / 演示模式参数 / E2E 定位技巧属项目专属事实。可泛化的缺口待用户确认后再落片：

1. 令牌存储与静默续期口径（`request-rules.md` 现只有「拦截器处理 token、错误」；参考做法为 Access 内存态 + HttpOnly 刷新 Cookie、令牌禁入 localStorage）。
2. 类型检查纳入前端提交前最小回归（参考做法为 `npm run build`（tsc）作为最小回归；现有条款只有手动 smoke test）。
3. 流式请求（SSE / fetch stream）在组件卸载或条件变化时用 AbortController 中断（现有条款只有 `useEffect` 清理的泛化条）。
4. 根规则「技术栈漂移」提示：规则描述的技术栈与项目实际不符时不逐条手改生成的子规则，先提示重新运行生成器切换组合（会给每个根规则增加一行，需权衡上下文预算）。

## 提交

`fix(generator): RULE-20261210-STACK-SWITCH 换组合后的旧产物对账与清理（3.37.9）`

## 例行收口

- TASK.md 滚动：本批置 DONE 移入最近完成表；完成表超 5 条，淘汰 RULE-20261206-FEEDBACK5 行（档案保留、无在途任务引用）；RULE-20261129-DEDUP 行因 DEDUP-T2 引用其档案、RULE-20261204-DEPLOY 行因在途 DEPLOY-T2 共用其档案继续保留，完成表维持 6 行（COMIC 批同款先例）。
