# RULE-20261215-LIBRARY-SKILL 单类库简单分层批（dotnet-library 技能）

2026-12-15 承接用户提问：洋葱架构技能适合中大型多项目方案，「单个类库 + 简单分层」的项目该单独做技能还是写进洋葱。用户明确诉求：一个类库、简单分层。经核实维度事实后给方向判断，用户经问答拍板三项，随后按计划实施。版本 3.38.4 → 3.38.5；规则内容变更刷 emit 基线。

## 核对到的事实

- `form=library` 被 constraints 钳死为 `backend=dotnet / arch-style=single`（manifest constraints 节），而 onion-architecture 技能登记 `when: {backend: dotnet, arch-style: layered}`——类库组合永远预选不到洋葱技能；能预选洋葱的中大型项目又不是类库。往洋葱里塞「单类库分层」内容等于放进一个对该场景永不触发的手册。
- onion SKILL.md「何时该拆/不该拆」已有隔离条款：单项目拆类库按该项目自身规则文件声明的分层口径执行，不套用九项目清单。
- library 是唯一没有专属架构手册的后端形态（aspnet-core / avalonia / wpf / azrng-efcore 各管一摊）。
- SkillCatalogTests 双向约束：manifest 登记必须可发现、未登记技能会让兜底组出现——目录与登记必须同批。
- dotnet-nuget-library 组件只被同名兼容样例挂载，backend-AGENTS.md 改动只影响 1 个产物基线；片段 frontmatter（version/last_updated）跨历史多次正文修改保持冻结，版本纪律由 manifest `vars.version` 承载。
- 版本落点：3.38.4 已被 manifest 占用、已发布最高 tag v3.38.3、3.39.0 被 RULE-20261204-DEPLOY-T2 预留——本批用 3.38.5。
- 规则片段点名技能的指针先例在 dotnetBlazor / dotnetBlazorWebApp（「环境提供 xx skill 时优先遵循…否则以官方文档为准」），后端 arch 族本批为首个，沿用条件式措辞。

## 逐条拍板（均经用户问答确认）

- **单独新技能，不并入洋葱**：预选通路错开 + 参照系不同（洋葱是 9 项目 + 服务端横切手册，类库要的是单 csproj 内部分层 + 公开 API 收口），塞进洋葱违反拆分口径并稀释触发精度。
- **「简单分层」形态 = 目录分层**：单 csproj 内建契约 / 实现 / 外部封装 / DI 扩展文件夹，依赖单向靠约定维持，与 dotnet-core-single 文件夹版同构、将来可平滑拆多项目。
- **内容基调 = Azrng 生态口径**：异常体系、Options 启动期校验、`Add{能力}` 注册入口与既有规则条款对齐。
- **技能 + 规则红线双平面**：红线进 backend-AGENTS.md 有强制力（含阶段 1 门控项），技能承载 how-to 手册与示例——符合「规范错放技能失去强制力」的归属判定。

## 变更清单

1. 新增 `skills/dotnet-skills/dotnet-library/SKILL.md`（单文件约 150 行，v1 不建 references/）：适用与不适用、分层全景（契约/实现边界 + 依赖由外向内 ASCII 图）、推荐目录结构（`Abstractions/` + `{能力}/` + `Infrastructure/` 按需 + `Extensions/`，带「以现状为准」前言）、与 dotnet-core-single / 多项目洋葱的映射表、核心规则 4 条（公开面收口 / 依赖单向 / 按需分层 / 一个能力一个注册入口）、`InternalsVisibleTo` 与 DI 扩展两段最小示例、Azrng 生态口径 4 条、演进阶梯（平铺 → 目录分层 → 接口实现两包 → 洋葱）、常见反模式表、深入参考。不提主构造函数（dotnet-best-practices 有相反建议，遵循仓库主构造函数禁令不引入冲突）。
2. manifest skills 节点登记：`{ "id": "dotnet-library", "group": ".NET 后端", "when": { "form": "library", "backend": "dotnet" } }`；`vars.version` 3.38.4 → 3.38.5、`last_updated` 2026-12-15。
3. `fragments/arch/dotnet-nuget-library/backend-AGENTS.md`：「包间依赖与版本」之后新增「包内分层红线（单包内部目录）」三条（按需分层不强制 / 契约目录零实现引用且禁止循环、单 csproj 无编译期隔离靠约定维持 / 技能指针 + 拆包依据衔接）；「常见任务入口」补「新建包骨架 / 决定包内目录与类落点」行；阶段 1 门控补「启用分层的包契约目录未引用实现目录类型」。片段 frontmatter 未动（既有实践）。
4. `doc/技能变更日志.md` 新增 `## dotnet-library` 小节（生成条目，注明独立编写非上游导入）。
5. 未动：skills/README.md（dotnet-skills 全家本就不列）、doc/skillsSource.md（自研非上游导入）、doc/skillsDoc/（设计记录归本文件）。

## 验证记录

- 完整重建 0 警告 0 错误。
- 刷基线前全量：371 测试中 370 通过、`EmitBaselineTests` 1 失败（内容变更未刷基线的预期信号，差异 318 处）。
- `UPDATE_EMIT_BASELINE=1 dotnet test --filter EmitBaseline` 后全量 371 通过 0 失败。
- emit 基线：changed 318 / added 0 / removed 0——恰为版本戳轮换口径（与 COMIC-SYNC 版本批完全一致），dotnet-nuget-library 产物含真实内容变更。
- `--check`：55 个兼容样例全部通过、内置技能校验 59 个（58 → 59，新技能登记与发现两侧一致）。
- `--audit`：0 项发现（high 0 / low 0），新 SKILL.md 无围栏外失效本地链接。
- 产物抽查：`--emit` 后 dotnet-nuget-library/backend-AGENTS.md 含新小节（L83）、任务入口（L20）、技能指针（L87），版本戳 3.38.5。

## 例行收口

- TASK.md 最近完成表新增本批行，删除最早一条（RULE-20261129-DEDUP）维持 8 行。
- RULE-20261204-DEPLOY-T2 维持 3.39.0 预留，不受本批影响。
- 本批为用户主动设计需求，非目标项目反馈承接，无回执。
- 无 doc/ 索引行变更，FeatureToggleTests 字面量零触碰（实测全绿）。

## 补遗二（健康检查基线，3.38.6）

单项目 API 演示（OrderApi，dotnet-core-single 组合）补健康检查时发现**规则缺口**：洋葱族有探针口径（onion-architecture 技能 HealthController 模板），dotnet-core-single 片段零条款——AI 生成单项目 API 不带健康检查（演示项目实证）。用户确认后落片：`arch/dotnet-core-single/backend-AGENTS.md`「按需使用与演进」后新增「健康检查探针（宿主基线）」三条（alive/ready 双探针语义 + 管道装配不走全局包装不另建 HealthController + WebApplicationFactory 集成测试含 `public partial class Program` 声明坑）。升 3.38.5 → 3.38.6；验证：完整重建 0 警告、刷基线前 EmitBaseline 恰 1 失败（预期信号）、刷新后 371 全绿、基线 318 条轮换无增删、--check 55 样例 59 技能、--audit 0 发现、emit 抽查产物 L148 起带新节 + 版本戳 3.38.6。演示项目 OrderApi 同步实测该基线（alive/ready 双端点 + 2 集成测试，6/6 通过）。3.38.5 与 3.38.6 一次推送一并生效（先例 FEEDBACK6/7）。

## 补遗三（宿主装配基线，3.38.7）

用户审阅单项目演示输出后指出两条不合理：① `app.UseHttpsRedirection()` 应去掉；② 应增加 Startup 文件。核实：UseHttpsRedirection 全仓规则零条款（纯 webapi 模板默认值无约束，AI 生成宿主会一直带）；dotnet-layered 有 Startup 分工口径（Program 只留宿主生命周期）而 dotnet-core-single 零条款。落片 `arch/dotnet-core-single/backend-AGENTS.md`：「宿主装配（Program 与 Startup 分工）」三条（Program/Startup 职责拆分与 dotnetLayered 同构、Startup 显式构造函数、禁写 UseHttpsRedirection 及其反代场景理由）；健康探针条款同步修（AddHealthChecks 进 RegisterServices、MapHealthChecks 进 SetupMiddlewares，消除「探针直接写 Program.cs」与拆分口径的冲突）。升 3.38.6 → 3.38.7；验证：重建 0 警告、刷基线前 EmitBaseline 恰 1 失败、刷新后 371 全绿、基线 318 条轮换无增删、--check 55 样例 59 技能、emit 抽查 L148 宿主装配 / L152 禁 HTTPS / L156 探针改写全就位且与 include 的 di-rules 自洽。演示项目 OrderApi 同步改造（新增 Startup.cs、Program.cs 收敛为宿主生命周期、去 UseHttpsRedirection，6/6 测试全绿）。

## 补遗四（洋葱口径全投影 + 探针改控制器，3.38.8）

用户定调「单项目组合多参考洋葱：类库拆分不用那么明细，但大多数规则都要」，随后两轮审阅修正：① Startup 参考洋葱模板注入 `IConfiguration`（+ `IWebHostEnvironment`，`new Startup(builder.Configuration, builder.Environment)` 显式传入——minimal hosting 无框架自动激活）；② DI 改 azrng 批量注入（`IScopedDependency` + `RegisterBusinessServices`，替代逐个 AddScoped）；③ 健康检查**推翻补遗三的中间件版**，改洋葱 HealthController 口径。规则层落片：探针节整节重写为「健康检查控制器（宿主基线）」（`/api/health/alive|ready`、`sealed` + `[AllowAnonymous]` 类级 + `[NoWrapper]` 裸 JSON、不走 AddHealthChecks 中间件）；宿主装配节补 IConfiguration/IWebHostEnvironment 注入形态与「禁 new ConfigurationBuilder / 静态配置」。核实：core-single 片段本就 include response-format（三件套）与 di-rules（批量注入）——洋葱横切口径规则层已覆盖，本次缺口只在探针节与装配细节。升 3.38.7 → 3.38.8；验证：重建 0 警告、刷基线前 EmitBaseline 恰 1 失败、刷新后 371 全绿、基线 318 条轮换无增删、--check 55 样例 59 技能。演示项目 OrderApi 完整对齐洋葱口径：引 Azrng.Core 2.2.0 + Azrng.AspNetCore.Core 1.6.0（nuget.org 公开可得）、ProductAppService 标 IScopedDependency、Startup 注册三件套（AddMvcResultPackFilter + AddMvcModelVerifyFilter + UseGlobalException 最外层）、异常改 Azrng 体系（NotFoundException/ParameterException，删自定义异常类）、HealthController 按洋葱模板；测试 9/9 含三件套消费方集成验证（成功包装 isSuccess=true、业务异常 404 失败包装非裸 500、参数校验失败包装、探针 [NoWrapper] 裸 JSON 无 isSuccess 字段）。用户曾手改 Startup（AddHealthChecks + /api/health 路径），按其控制器指令重写覆盖。

## 提交

单提交落在 016b20e 之上，版本 3.38.5；不推送（推送时机由用户决定）。rule-audit-report.md / .json 为本地审计产物，不随提交。

## 补遗（75ed31a，并入 3.38.5 不单独升版）

`StackKeyFor` 的 family switch 缺 `dotnet-package` 映射——library 组合 `--recipe` 重放时 .gitignore 落 minimal 模板，丢 `[Bb]in/` / `[Oo]bj/` 等 .NET 忽略规则（首次真实重放暴露：在 D:/temp/skillsOutput/TextToolkit 演示项目按配方落规则 + 导入技能时 bin/obj 混入 git 暂存）。修复：映射补 `"dotnet-package" => "dotnet"` 一行 + `RecipeRecorderTests.StackKeyFor_MapsFamiliesToTemplates` 补断言；主仓 371 测试全绿（引擎变更不触 emit 基线）；演示项目删 .gitignore 重放后 .NET 模板齐全。本次演示同时实证：配方重放 8 规则文件 + 6 技能 13 文件落 `.zcode/skills/`、技能同步幂等（二次重放整体替换无残留）、项目 0 警告 2/2 测试通过。

## 补遗五（Adapter Bo/Ho 红线 + 必填配置快速失败，3.38.10）

用户审阅 OrderApi（dotnet-core-single 组合演示）定调两条缺口 + 一条技能路由口径：

- **A：外部适配器 Bo/Ho 红线**。OrderApi 实操里 AI 已按洋葱族口径写出 `Domain/Adapters/Bo/Frankfurter/CurrencyRateBo.cs` 与 `Infrastructure/Adapters/Ho/Frankfurter/RateResponseHo.cs`，但 dotnet-core-single 规则文件只有 `Domain/Adapters/`、`Infrastructure/Adapters/` 两行，Bo/Ho 子目录无登记——单项目产物里该口径全靠 onion-architecture 技能带，规则无防线。落点：目录表补 `Domain/Adapters/Bo/{外部系统}/`、`Infrastructure/Adapters/Ho/{外部系统}/` 两行（命名 `{名称}Bo.cs` / `{名称}Ho.cs`，与演示一致）；「宿主装配」前的正文补红线：Adapter 接口签名与对外返回值一律 Bo，Ho 只在 `Infrastructure/Adapters/` 内出现，Application / Controllers 引用 Ho 即依赖方向违规（与 dotnetLayered 的 Adapter 层规则同口径，单项目无编译期隔离更需明文）。
- **B：必填配置启动期快速失败**。演示 Startup 已写 `GetConnectionString("Default") ?? throw new InvalidOperationException("缺少连接字符串 ConnectionStrings:Default")`，规则无此条款。落点：「宿主装配（Program 与 Startup 分工）」补一条——启动必需配置在 `RegisterServices` 读取处即校验、缺失立即抛错，禁止空值/默认值兜底带病启动到首个请求才暴露；配置项多时改 `IValidateOptions<T>` 启动期一次性校验。与分层族既有门控「文件夹依赖方向未被破坏」互补，不新增阶段。
- **C：技能路由（用户拍板：不改）**。曾提案把 `skills.onion-architecture.when` 扩到 `single` 让单项目组合预选洋葱技能 + SKILL.md 加单项目适用段，用户否决：「单项目的时候不会引用洋葱 skills」——单项目组合归 dotnet-core-single 规则文件自足（A/B 两条就是把洋葱族口径投影进该文件），onion 技能维持 `arch-style:layered` 专用（多项目组合）。OrderApi 演示此前导入的 6 技能含 onion 属旧配方产物，3.38.10 起重放不再带入。

版本：在制品 3.38.9 被未提交的 avalonia 批次占用，本批用 3.38.10；emit 基线在 3.38.10 时间戳下重生成，同时含 avalonia 在制品片段的散列（该批次单独提交时基线已随其刷新，属仓库既有纪律）。
