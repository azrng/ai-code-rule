# RULE-20261208-FEEDBACK6 规则效果反馈承接批

承接日期：2026-12-08；基线版本 3.33.0 → 3.34.0。回传 8 条：前 4 条（委派子代理复核、Markdown 表格行级编辑、组件库迁移走查、原型废弃流程）已随 ef6a2de / 3.22.0 承接，不重复立项；本批处理新增 4 条（条目 1–3 随 fe86736 落片，条目 4 为同日补遗提交，并入 3.34.0），逐条判定经用户确认后落片，回执后目标项目可删除对应条目。

## 逐条判定

### 1. [2026-12-07] 统一响应格式规定 UseGlobalException 与存量前端契约冲突 —— 采纳（补同形豁免）

- 探针实测：包中间件把 `UnauthorizedAccessException` / `InvalidOperationException` 统一映射 500 且吞 message，破坏目标项目「401→跳登录」「409 携机器码 / 中文原因」契约与登录防枚举文案透传；response-format「按异常类型返回真实状态码」与包实际行为矛盾。
- 落地：`shared/backend/response-format.md` 追加一条——包映射破坏既有对外契约（状态码语义被改写、message 被吞、前端依赖的约定失效）时，允许项目级中间件承接异常终态做同形替代：失败壳形状仍统一 `ResultModel`、保留项目既有状态码与 message 映射、代码注释记录偏离理由；豁免仅限异常终态中间件，业务层禁止手工包装的约束不放宽，能以 Azrng 业务异常表达的仍优先走包默认路径。
- 用户备注「是否要修改包源码」：包仓库不在本仓范围；非 Azrng 异常统一 500 是否设计兜底，转包仓库独立评估（写入回执口径），不阻塞本批。
- 影响面：7 个挂载点的 backend-AGENTS.md 产物（dotnet-layered / dotnet-core-single / dotnetBlazor / reactLinkdotNet / reactLinkdotNet-ai / vueLinkdotNet / web-dotnet 骨架 backend-single）。

### 2. [2026-12-07] 栈级更换后 design-system.yaml 专属章节与端口键无强制同步步骤 —— 采纳（双片段）

- 场景：Blazor→React 栈更换后 yaml 仍留 `blazor_app: 8080`、MudBlazor 原则、`wwwroot/css/app.css` 读序，而 Dockerfile `EXPOSE 5000`、chart `internalPort: 5000` 已是新口径；按 ports-source-of-truth 字面执行会把部署配置反向同步回 8080——唯一事实来源在栈迁移后反向误导。
- 落地：
  - `shared/infra/ports-source-of-truth.md` 追加失效条件：`meta.tech_stack` 与实际栈不符时该文件视为过期基线、丧失唯一事实来源资格，禁止把部署配置反向同步回其取值；先按界面子规则「设计系统基线与定制」重建或修正（含 `default_ports` 键名、框架专属章节、`usage.read_order`）后再按本条执行；端口取值落地前与 Dockerfile `EXPOSE`、Compose / chart 映射实测值交叉核对，不一致时先判定哪侧失真再定向同步，不单方向盲改。
  - `shared/ui/design-system-liveness.md` 追加栈更换收口必做：同步重建框架专属章节——重命名 `default_ports` 端口键、重写组件库原则、同步 `usage.read_order` 主题文件路径，并与部署配置实测值交叉核对一致；已定制文件不会被 `use-ai-rule` 重新生成覆盖，栈更换后必须手动完成，不得留到下次界面任务才暴露。
- 反向语义：「项目未启用设计系统按本文件基线值」「宿主机冲突优先调 Compose 映射」两既有条款不变，失效条件只作用于「以 yaml 为准」的同步方向。
- 影响面：ports-source 6 个挂载点（web-dotnet 骨架 head/tail 系 ×3 + ai infra-ports 系 ×3）的 infra 产物 + 24 个界面子规则片段（48 产物）。

### 3. [2026-12-08] 原型确认门控未拦住后端先行 —— 采纳（合并禁令 + 根索引尾追）

- 场景：设计文档后用户未逐条确认要点，按 collaboration「计划输出后进入等待确认」判定门槛已过，直接进入阶段 1 先写 `RegistryClient` / `TarPackager` 等真实数据接入代码；原型门控是阶段 1 首关的先后顺序只在 ui-AGENTS 内部一行小字，跨文件导航无提示。
- 落地：
  - `shared/ui/prototype-workflow.md`「用户确认门控」合并为一条显式禁令：未经用户确认，不得开始视图实现，也不得先行实现任何真实数据接入（网络、存储、外部服务，含独立的后端 / 服务层代码）——「先写后端、确认后再接」同样违反本门控。
  - manifest 34 行子规则索引（`frontend-AGENTS.md` 27 + `ui-AGENTS.md` 7，共 17 种文本变体，含 staticHtml、wails 数据层、Electron、tauri react/vue、Next、Nuxt、fs 数据行、AI、winforms、Razor 系、flutter、maui）「何时阅读」列统一尾追「新功能 / 新模块开发开工前，必读其『原型设计与确认』」，把原型门控提升到根导航可见。
- 不采纳落点：collaboration「需求澄清与计划关卡」不加界面提示——该文件全形态共享（console / worker / nuget-lib 项目无界面规则），加了是污染；任务类型触发的阅读提示在本体系里归索引行（正是上述落点）。
- 反向语义：原型跳过条件三款（Bug 修复 / 字段增删 / 文案样式微调）、「试验 / POC」模式、FEEDBACK5「沉淀型选型不单独等待确认」均不受影响——它们豁免的是原型专项或选型确认，不是原型的用户确认门控；计划确认（collaboration）≠ 原型确认（界面子规则），新禁令只堵「确认前写后端」这一缺口。
- 影响面：48 个界面产物（禁令行）+ 34 行索引涉及组合的 48 个根 AGENTS.md。

### 4. [2026-12-08] README 首写未命中 doc-AGENTS「项目 README 维护」—— 采纳（反例 + 写侧导航）

- 场景：原型交付收口首次创建 `README.md`，按习惯写了工作流程、tar 结构、配置细节、「当前边界（原型 → 正式版）」等章节；规则本身明确（最小可用版本、仅有真实内容的章节才保留），属执行时未读——根索引 doc 行触发条件「涉及阶段 0、架构契约或文档维护」不覆盖「交付收尾时首次创建 README」，根文件原则只约束消费侧（先读 README）。
- 落地：
  - `shared/doc/readme.md`「项目 README 维护」首条后补显式反例：阶段性 / 过渡性状态（原型边界、进行中的迁移、「原型 → 正式版」类当前限制）不进 README，写 `TASK.md`（活动任务）或设计文档；README 只保留交付后仍然成立的事实内容。
  - `fragments/root/AGENTS.md`「根文件原则」消费侧条后补写侧对称提示：首次创建或改写根 `README.md` 前先读 `doc-AGENTS.md` 的「项目 README 维护」；行尾 `<!-- if-feature: doc -->`，doc 能力关闭时整行移除，不留指向未产出文件的悬空引用。
  - manifest 49 行 doc 子规则索引（16 种文本变体）「何时阅读」列统一尾追「或首次创建 / 改写 README 时」。
- 反向语义：推荐结构与「仅有真实内容的章节才保留」、使用者可感知变化才同步 README 两既有条款不变；本节作用域声明「约束项目根 README，子级 README 按专项规范」不变——nuget-library 包目录 README 的「当前版本简要变更」属交付后仍成立的事实，不受反例约束；`shared/doc`（readme.md 除外）与 `shared/common` 无其他 README 条款，也无「把已知限制 / 当前状态写入 README」的反向要求（已检索）。
- 测试随契约更新：`FeatureToggleTests.cs` 的 doc 行断言字面量随 manifest 索引行同步（断言意图不变：设计系统关闭后 doc 行落到无 yaml 档）。
- 影响面：doc-AGENTS.md 54（全部样例）+ 根 AGENTS.md 54（含条目 3 未触达根文件的 6 个无界面子规则组合：dotnet-layered / dotnet-core-single / dotnetConsole / dotnetWorker / dotnet-nuget-library / python）。

## 验证记录

- `--check`：54 兼容样例全部通过；组件问答决策树 54 样例可达且无歧义；52 内置技能登记校验通过。
- 全量测试：299 通过 0 失败。基线刷新前 EmitBaseline 1 失败为预期信号（内容变更未刷基线），`UPDATE_EMIT_BASELINE=1 dotnet test --filter EmitBaseline` 刷新后复跑全绿。条目 4 落片后首轮 3 失败：FeatureToggleTests（doc 行断言字面量未随 manifest 更新，已同步）、EmitBaseline（预期），另 1 个在后续 3 次全量复跑中未再现、未能定位（首轮输出未落盘无法回溯名字，此后测试输出均落盘 `artifacts/test-out/RULE-20261208-FEEDBACK6/`）。
- emit 基线（对比 3.33.0）：changed 316（全部 md 版本戳产物，198 个内容变更含于其中）、added 0 / removed 0；design-system.yaml 48 项 hash 不变。条目 4 相对 fe86736 增量 108 = 根 AGENTS.md 54 + doc-AGENTS.md 54。
- emit 归一化差异（worktree 检出 59e967a / 3.33.0 与工作区各全量 emit，去 version / last_updated 戳对比）：198 个产物——AGENTS.md 54（界面索引 34 行 + doc 索引 49 行 + 根文件原则写侧提示）、backend-AGENTS.md 21（response-format 挂载组合）、doc-AGENTS.md 54（README 反例）、frontend-AGENTS.md 39 + ui-AGENTS.md 9（禁令行 + liveness 行）、infra-AGENTS.md 21（ports-source 挂载的 6 组 web 组合 × 3 拓扑，含 LinkPython 系）；collaboration / design-system.yaml / 指针文件 0 变化。
- 差异整集合核对（整批最终态，不抽查）：198 个文件的差异行去重后，删除 32 种 = 索引行 31（doc 14 + frontend 11 + ui 6）+ 旧原型禁令 1，新增 37 种 = 索引行 31 + 正文 6（六处正文改动各一）；逐文件行数 tally——doc / backend / infra 各 +1 −0，frontend / ui 各 +2 −1，根 AGENTS.md 48 个 +3 −2、6 个（无界面子规则组合）+2 −1，无文件多带一行。
- manifest 行数与产物行数的差额：界面索引 34 行 = 17 种文本全部出现在产物；doc 索引 49 行 = 16 种文本，产物出现 14 种，另 2 种（「设计文档」档、「…AI 产品交互补充」不带 yaml 档）是设计系统关闭时的备选行，默认样例不渲染，manifest 内同样已尾追（残留 0）。
- `--audit`：3.34.0，0 项发现（high 0 / low 0）；审计报告为本地产物未入库。
- 提交：fe86736（条目 1–3）+ 补遗提交（条目 4，并入 3.34.0，未单独升版——同任务同日未发布，沿 dd8ae1e「并入 3.31.1」先例；按「提交后发现问题优先追加修复提交」不改写已有提交），两个提交需一次推送。

## 例行收口

- TASK.md 滚动：FEEDBACK6 置 DONE 移入最近完成表；最近完成表超 5 条，淘汰 RULE-20261129-FEEDBACK3 行（同日无档案、无在途任务引用）；RULE-20261129-DEDUP 行因 DEDUP-T2 引用其档案继续保留（FEEDBACK5 批次同款先例）。tasks/ 目录 6 个档案与两表任务一一对应，无孤儿档。

## 回执口径

处理结果随 3.34.0 发布生效，目标项目 `--upgrade` 后 `.ai-rule-feedback.md` 这 8 条均可删除：前 4 条（委派复核 / 表格编辑 / 组件库走查 / 原型废弃）已随 3.22.0（ef6a2de）生效，本批 4 条随 3.34.0 生效。条目 1 附言：项目级同形中间件自 3.34.0 起为规则明示允许，偏离注释继续保留；包中间件把非 Azrng 异常统一 500 且吞 message 的行为建议转包仓库独立评估（不在本仓范围）。

补充（RULE-20261208-FEEDBACK7）：3.35.0 承接批提交时 3.34.0 仍未推送；两者一并推送时 3.34.0 不单独发布，本批 4 条随 3.35.0 生效。
