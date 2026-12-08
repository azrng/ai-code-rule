# RULE-20261208-FEEDBACK6 规则效果反馈承接批

承接日期：2026-12-08；基线版本 3.33.0 → 3.34.0。回传 7 条：前 4 条（委派子代理复核、Markdown 表格行级编辑、组件库迁移走查、原型废弃流程）已随 ef6a2de / 3.22.0 承接，不重复立项；本批处理新增 3 条，逐条判定经用户确认后落片，回执后目标项目可删除对应条目。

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
- 影响面：48 个界面产物（禁令行）+ 34 行索引涉及组合的全部根 AGENTS.md。

## 验证记录

- `--check`：54 兼容样例全部通过；组件问答决策树 54 样例可达且无歧义；52 内置技能登记校验通过。
- 全量测试：299 通过 0 失败（基线刷新前 EmitBaseline 1 失败为预期信号——内容变更未刷基线；`UPDATE_EMIT_BASELINE=1 dotnet test --filter EmitBaseline` 刷新后复跑全绿）。
- emit 基线：changed 316（全部 md 产物版本戳轮换，138 个内容变更含于其中）、added 0 / removed 0；design-system.yaml 48 项 hash 不变（本批未触及 yaml 内容）。
- emit 归一化差异（worktree 检出 3.33.0 与工作区 3.34.0 各全量 emit，去 version / last_updated 戳对比）：138 个产物，全部落在预期面——AGENTS.md 48（索引尾追）、backend-AGENTS.md 21（response-format 挂载组合）、frontend-AGENTS.md 39 + ui-AGENTS.md 9（48 界面产物，禁令行 + liveness 行）、infra-AGENTS.md 21（ports-source 挂载的 6 组 web 组合 × 3 拓扑，含 LinkPython 系）；doc / collaboration / design-system.yaml / 指针文件 0 变化；旧口径「不得开始视图实现；确认后」残留 0、索引未尾追残留 0。
- 抽查 diff：四个变化面各抽 1 产物逐行核对（reactLinkPython 根索引、reactLinkdotNetSingle backend、reactLinkdotNet infra、dotnetBlazor ui），均为本批插入 / 替换文本，无意外漂移。
- `--audit`：3.34.0，0 项发现（high 0 / low 0）；审计报告为本地产物未入库。

## 例行收口

- TASK.md 滚动：FEEDBACK6 置 DONE 移入最近完成表；最近完成表超 5 条，淘汰 RULE-20261129-FEEDBACK3 行（同日无档案、无在途任务引用）；RULE-20261129-DEDUP 行因 DEDUP-T2 引用其档案继续保留（FEEDBACK5 批次同款先例）。tasks/ 目录 6 个档案与两表任务一一对应，无孤儿档。

## 回执口径

处理结果随 3.34.0 发布生效，目标项目 `--upgrade` 后 `.ai-rule-feedback.md` 这 7 条均可删除：前 4 条（委派复核 / 表格编辑 / 组件库走查 / 原型废弃）已随 3.22.0（ef6a2de）生效，本批 3 条随 3.34.0 生效。条目 1 附言：项目级同形中间件自 3.34.0 起为规则明示允许，偏离注释继续保留；包中间件把非 Azrng 异常统一 500 且吞 message 的行为建议转包仓库独立评估（不在本仓范围）。
