# RULE-20261208-FEEDBACK7 规则效果反馈承接批

承接日期：2026-12-08；基线版本 3.34.0 → 3.35.0。来源：目标项目 `.ai-rule-feedback.md` 回传 3 条（2026-12-02 记录，目标项目产物 front matter 3.30.0）。`tasks/` 档案与 `git log` 均无承接记录，三处被点名的条款自 3.30.0 起未改动，均为新条目。逐条判定经用户确认后落片，回执后目标项目可删除对应条目。

## 逐条判定

### 1. [2026-12-02] 阶段 3 联调发现基线缺陷阻塞本任务验收，缺少处置口径 —— 部分采纳

- 原始场景：T010（跨文档实体消歧后端）联调接入真实模型，入库管道在基线上 100% 失败（抽取单元实体集合空引用、分块向量 SQL 列名不存在、摘要失败未降级），验收项无法执行；目标会话自定「最小修复 + 独立 fix 提交 + 交付说明单列，先复现再修」。
- 证据：基线条（8317bb2 / 3.0.3 引入）末句「不得顺手修复混入本任务提交」只有禁止；范围扩大的一般路径在同文件「需求澄清与计划关卡」末条（「确需扩大范围先说明原因并更新范围再继续」），两者没有衔接。现状下 AI 遇到阻塞验收的基线缺陷只有三条路：停下问、违反、在实现层绕开——第三种会把基线缺陷固化成新代码里的兜底而不是修根因。
- 落地：`shared/common/collaboration-AGENTS.md`「Git、验证与交付」基线条末追加——基线缺陷落在本次验收路径上、不修就无法验收时，以基线工作区可复现认定，按「需求澄清与计划关卡」先说明原因并更新范围，再做最小修复：修复与功能改动分开提交，交付说明单列现象、根因与验证。
- 较反馈建议加严两点：① 加认定标准「基线工作区可复现」——基线条本就要求检出基线工作区，用它区分基线缺陷与本任务引入的回归，防止把回归包装成「基线缺陷」挪到旁边提交；② 挂回既有的范围扩大路径，不另开许可，也不新增确认关卡。
- 不采纳后半句「不阻塞的基线缺陷只记录（`tasks/<ID>.md`）不修」：已有口径覆盖（同条「交付说明列出既有失败清单」+ 计划关卡「发现但不碰，不顺手改」）；`tasks/<ID>.md` 按规则是跨会话交接上下文，任务滚出表即删，缺陷登记在那里会静默丢失；确需跟进走 `TASK.md` 任务行；另设记录仪式不符合省 token 口径。
- 反向语义：「发现但不碰，不顺手改」与「交付说明列出既有失败清单」不变，作用于不阻塞验收的既有失败；`shared/backend/pre-commit-regression.md` 指向行不变；试验 / POC 与免澄清路径不涉及基线对照。
- 影响面：54 个样例的 `collaboration-AGENTS.md`（同一行追加）。

### 2. [2026-12-02] 规则文件与实现间存在文档状态缺口：draft 文档已进入实现 —— 采纳（落点调整；门控本体已有，违反属执行问题）

- 原始场景：接手 T010 收尾时需求 / 设计 / 契约三份文档仍是 `draft`、实现已完成；收尾需把契约转 `superseded`、把联调结论写回设计文档，没有条目说明谁、在什么时机把 `draft` 推进到 `approved`，也没有说明收尾会话遇到 draft 文档如何处置。目标会话处理：需求 / 设计保持 `draft`，契约按「落地即转」改 `superseded`，被同步修改过的已批准概览设计改 `in-review`，交付说明列出待用户复核的文档。
- 证据：status 行已写「只有对应需求、设计和新增契约草案均为 `approved` 时，才允许进入阶段 1」，实现完成时仍为 `draft` 即当时未过门控，违反成立。「谁 / 何时」可由 `stage0-gate.md`「用户明确确认对应的需求文档和设计文档后，才允许进入阶段 1」推出，缺的是写回动作没有点名；真正的缺口在收尾侧——接手会话不能自行批准，也没有条款让它把待确认摆出来，`draft` 持续挂起，下个任务撞上一个过不去的门。
- 落地：`shared/doc/doc-directory.md` 与 `shared/doc/doc-directory-api.md` 两条 status 行末同款追加——`draft` / `in-review` 经用户确认后由当前会话改为 `approved`，不自行批准；任务收尾时仍为 `draft` / `in-review` 的文档在交付说明列为待确认项。
- 落点不放 collaboration 收尾条（反馈建议处）：collaboration 全形态共享，`if-feature` 行级条件只在根模板支持（`RuleRenderer`），doc 能力关闭的组合会收到悬空口径——与 RULE-20261208-FEEDBACK6 条目 3 不往 collaboration 加界面提示同一理由；收尾钩子已有（「置 DONE 前自检文档触发面」指向 doc-AGENTS「文档更新要求」）。
- 列待确认项不属于记录仪式：AI 无法代批，是必须交用户决定的事项；最终输出口径本就要求列「阻塞或假设」。
- 不改：契约生命周期「落地即转 `superseded`」与「已批准文档变更先转 `in-review`，确认后恢复」不变；收尾文档同步触及已批准文档产生的 `in-review` 按新句列为待确认，用户确认后写回 `approved`。
- 影响面：53 个样例的 `doc-AGENTS.md`（两条源行，两个变体）；dotnet-nuget-library 的 `doc-AGENTS.md` 为包文档口径、无 `status` 字段约定，不涉及。

### 3. [2026-12-02] frontend-AGENTS 路由规范写死 React Router 6，与「新项目取最新正式版」口径冲突 —— 采纳（扩到反馈未点到的 AI 变体技术栈）

- 原始场景：T011 React 重建联网核对依赖版本，技术栈条要求「新项目先联网检索当前最新正式版」，npm 上 react-router 最新为 8.5.3，而路由管理规范写「使用 React Router 6 的 `createBrowserRouter` + `RouterProvider`」；目标会话按技术栈条取 8.5.3。
- 事实核对：① npm registry `react-router` latest = 8.5.3（2026-12-08 复核）；② 8.5.3 包类型声明中 `createBrowserRouter`（`lib/dom/lib.d.ts`）与 `RouterProvider`（`lib/dom/dom-router-provider.d.ts`）均存在，`@deprecated` 仅涉及视图过渡（`useViewTransitionState` 等），数据路由 API 未废弃。
- 证据：写死主版本号不止路由条——`arch/reactLinkdotNet-ai/frontend-AGENTS.md` 技术栈行「React Router 6（路由管理）」（反馈未点到）。AI 变体前端技术栈整段没有版本来源条款（非 AI 的 `stack-react-tailwind.md` 首行有），另写「React 19」；两行均为 36b736b（2026-08-15）遗留，945f774 React 栈统一未触达 AI 变体。只删路由条的「6」，AI 变体里「版本交给技术栈条」没有可交代的对象。
- 落地：
  - `shared/frontend/routing-management-react.md`：改为「使用 React Router 的 `createBrowserRouter` + `RouterProvider`（数据路由 API，6.4 起提供）；版本按技术栈条，存量项目锁定版本不含该 API 时沿用既有写法，不为此升级」。
  - `arch/reactLinkdotNet-ai/frontend-AGENTS.md` 技术栈两行对齐非 AI 变体：「React + TypeScript + Vite；版本以仓库锁定为准，不主动升级，新项目先联网检索当前最新正式版」与「React Router（路由管理）」。
  - 范围外发现、同批并入（较用户确认的方案多一格）：产物残留扫描发现 reactOnly-ai 根 `AGENTS.md`「技术栈总览（速查）」表写「React 19 + TypeScript + Vite」（manifest `fsai-extr-0` 内嵌文本，片段 grep 不覆盖），而同组合 frontend-AGENTS 走「版本以仓库锁定为准」——本就不一致；改为「React + TypeScript + Vite」，无测试钉该字面量。
- 保留「6.4 起提供」而非彻底去数字：它是存量回退的判据（锁在 5.x 的项目没有该 API），是不会过期的历史事实；「6」被读成当前主版本才会过期。存量回退半句是较反馈多加的——没有它，锁在 6.4 以下的项目会在「以仓库锁定为准」与「使用该 API」之间无解。
- 兄弟片段核对：`routing-management-vue.md` 无版本号（Vue 技术栈行的「Vue Router 4」当时漏查，见文末补遗）；`angular-routing.md` 只有存量边界（≤ 18）、不约束新项目路径；`stack-react-radix.md`（reactTauriExe / Electron React）不含路由条；`skills/` 无 React Router 字样。「Tailwind CSS 4」为结构性基线（CSS-first 配置为 v4 专有），未动；vueOnly-ai 速查表的「Vue 3」当时未动，见文末补遗。
- 影响面：路由条 → 15 个 `frontend-AGENTS.md`（经 `arch/reactLinkdotNet/frontend-AGENTS.md` 传导到 reactLinkdotNet、reactLinkdotNetSingle、reactLinkPython 各 3 拓扑，加 reactLinkdotNet-ai 3 拓扑、reactOnly、reactOnly-ai、reactWailsExe）；技术栈两行 → reactLinkdotNet-ai 的 3 个（reactOnly-ai 走非 AI 技术栈片段）；速查表格 → reactOnly-ai 根 `AGENTS.md` 1 个。

## 验证记录

- `--check`：54 兼容样例全部通过；组件问答决策树 54 样例可达且无歧义；52 内置技能登记校验通过（速查表格修正后复跑同结果）。
- 全量测试：299 通过 0 失败。刷基线前首轮 298 通过、EmitBaseline 1 失败为预期信号（内容变更未刷基线）；`UPDATE_EMIT_BASELINE=1 dotnet test --filter EmitBaseline` 刷新后复跑全绿。
- emit 基线（526 条）：changed 316（全部为 md 版本戳产物，配对键 316），added 0 / removed 0；design-system.yaml 48 项哈希不变。
- emit 归一化差异：HEAD 75dacf5 / 3.34.0 源码经 `git archive` 解包后独立构建全量 emit，对比工作区全量 emit，两侧各自把版本号替换为占位后比较；对照基有效性已验（旧侧 version 3.34.0 且无新句，新侧 3.35.0 且含新句）。123 个产物——collaboration-AGENTS.md 54、doc-AGENTS.md 53、frontend-AGENTS.md 15、根 AGENTS.md 1（reactOnly-ai 速查表）；其余根 AGENTS 53、backend、infra、ui、application、infrastructure、design-system.yaml、指针文件 0 变化，added 0 / removed 0。
- 差异整集合核对（逐行去重，不抽查）：删除行 6 种 = 基线条旧文 54 + status 行旧文 53 + 路由条旧文 15 + 「React Router 6（路由管理）」3 + 「React 19 + TypeScript + Vite」3 + 速查表格 1；新增行 6 种为各自新文，计数一一对应；逐文件 +1 −1（reactLinkdotNet-ai 的 frontend-AGENTS.md 3 个为 +3 −3），无文件多带一行。「React Router 6」「React 19 + TypeScript」产物残留 0。
- `--audit`：0 项发现（high 0 / low 0）；报告为本地产物未入库。
- 提交：本批单个提交；3.34.0（fe86736 + 75dacf5）在本批提交时仍未推送。

## 例行收口

- TASK.md 滚动：FEEDBACK7 置 DONE 移入最近完成表，表超 5 条；淘汰 RULE-20261206-FEEDBACK4 行并删档案——无在途任务引用，逐条结论在 808e006 提交信息与规则正文，回执由 `tasks/RULE-20261206-FEEDBACK5.md` 的 7 条合并口径承接（FEEDBACK4 档案另有的两点目标项目注意事项已在 808e006「风险」行：已定制 design-system.yaml 的项目升级后以 yaml 为准；手改过的 infra-AGENTS.md 需 `--force` 才更新）。DEPLOY 行因 DEPLOY-T2 待启动节与 SKILLS3 回执要点仍由其档案承接而保留（DEDUP 行因 DEDUP-T2 引用其档案同款先例）。tasks/ 目录 6 个档案与两表任务一一对应，无孤儿档。
- DEPLOY-T2 目标版本顺延为 3.35.0 → 3.36.0（TASK.md 行与 `tasks/RULE-20261204-DEPLOY.md` 待启动节同步）。
- 2026-12-09 追记：3.36.0 / 3.36.1 已被 RULE-20261209-COMIC 小红书漫画批占用，DEPLOY-T2 目标版本再顺延为 3.37.0（TASK.md 行、`tasks/RULE-20261204-DEPLOY.md` 待启动节与本条三处同步）。
- artifacts 清理：本会话创建的测试输出、emit 对照、审计报告目录与 /tmp 对照源在收口时全部删除。

## 回执口径

处理结果随 3.35.0 发布生效；目标项目 `--upgrade` 后 `.ai-rule-feedback.md` 这 3 条可删除。

- 条目 1 后半句未采纳：不阻塞验收的基线缺陷维持既有口径（交付说明列既有失败清单、不修），不另设 `tasks/<ID>.md` 登记。
- 条目 2：T010 收尾把需求 / 设计留在 `draft`、把同步修改过的已批准设计改为 `in-review` 的处理符合新口径；这些文档按新句在交付说明列为待确认项，用户确认后由会话写回 `approved`。
- 条目 3：T011 取 8.5.3 的做法符合新口径；reactLinkdotNet-ai 组合的技术栈行不再写「React 19 / React Router 6」，版本以仓库锁定为准。
- 发布口径：3.34.0 若与本批一并推送则不单独发布，RULE-20261208-FEEDBACK6 的 4 条随 3.35.0 生效（附注已补入该档案）；需 3.34.0 单独发布时先推 75dacf5 再推 master。
- 补遗回执：Vue 族组合（vueOnly-ai、vueOnly、vueLinkdotNet / vueLinkdotNetSingle / vueLinkPython、vueWailsExe、vueTauri、Electron-Vue）技术栈行的「Vue Router 4」已去掉主版本号，新项目按技术栈条取最新正式版（vue-router 当前 5.x），随 3.35.0 生效。

## 补遗：Vue 族技术栈行对齐（并入 3.35.0）

- 起因：主批收口时「发现但不碰」列出 vueOnly-ai 根 `AGENTS.md` 速查表「Vue 3 + TypeScript + Vite」，用户要求一并处理。
- 事实核对（npm registry，2026-12-08）：`vue-router` latest = 5.6.1（peerDependencies：vue `^3.5.34 || ^3.6.0-0 || ^4.0.0`），Vue 技术栈行写死的「Vue Router 4」已过期——与条目 3 的「React Router 6」同款，是主批残留扫描只搜了 React Router 的遗漏；`vue` latest = 3.5.47，「Vue 3」本身不过期，按用户要求对齐 React 族写法（版本交给技术栈条）。
- 范围较字面的「一格」扩大，原因：vueOnly-ai 的 `frontend-AGENTS.md` 由共享片段拼出，只改根速查表则它自己的子规则仍写死。
  - manifest `fsai-extr-0`（vueOnly-ai 速查表）：「Vue 3 + TypeScript + Vite」→「Vue + TypeScript + Vite」。
  - `shared/frontend/stack-vue-element.md`：「Vue 3 + TypeScript + Vite」→「Vue + TypeScript + Vite；版本以仓库锁定为准，不主动升级，新项目先联网检索当前最新正式版」（与 `stack-react-tailwind.md` 首行同款，原整段无版本来源条款）；「Vue Router 4（路由管理）」→「Vue Router（路由管理）」。
  - `arch/vueOnly/frontend-AGENTS.md`「工作内容」首句：「基于 Vue 3 + Vite 实现…」→「基于 Vue + Vite 实现…」（与 reactOnly 同句对齐）。
  - 另两处「Vue Router 4（页面与导航）」→「Vue Router（页面与导航）」：`arch/vueTauri/frontend-AGENTS.md`、`shared/skeletons/electron/frontend-vue-AGENTS.md`。
- 影响面（emit 实测）：16 个产物——vueOnly-ai 根 `AGENTS.md` 1 个（速查表）；`frontend-AGENTS.md` 15 个：技术栈两行 12 个（vueOnly、vueOnly-ai、vueWailsExe、vueLinkdotNet / vueLinkdotNetSingle / vueLinkPython 各 3 拓扑），路由行 3 个（vueTauri、vueElectron、vueElectronDotNet），工作内容句 2 个（vueOnly、vueOnly-ai）。design-system.yaml 与其余产物 0 变化。
- 验证：`--check` 54 样例通过；全量测试 299 通过 0 失败（刷基线前 EmitBaseline 1 失败为预期信号）；基线相对 7e41221 changed 16（配对键 16，added 0 / removed 0）；emit 差异（HEAD 7e41221 与工作区同为 3.35.0，直接对比）逐行去重 = 删除 4 种 / 新增 4 种（技术栈行 ×12、路由行 ×3、工作内容句 ×2、速查表格 ×1），逐文件行数与预期一一对应；「Vue Router 4」产物残留 0；`--audit` 0 项发现。
- 未动并上报（发现但不碰；2026-12-09 续处理见文末「补遗：版本口径对齐」，其中第 3 项经核实为升级指纹、决定不动）：
  1. `nuxtFullstack`「Nuxt 3 + Vue 3」（`frontend-AGENTS.md` 与 `design-system.yaml`）：npm `nuxt` latest = 4.7.1，已过期；但 Nuxt 4 的目录结构等口径与 3 不同，需单独评估后改，不是去个数字。
  2. 其余「Vue 3 + TypeScript」描述：`arch/vueTauri/frontend-AGENTS.md`（技术栈行与「基于 Vue 3 + Vite 实现…」）、`shared/skeletons/electron/frontend-vue-AGENTS.md`（「Electron（渲染进程）+ Vue 3 + …」与同款工作内容句）。
  3. design-system.yaml 技术栈注释行的「Vue 3」：Vue 族 16 个 yaml（产物归项目所有，已定制不覆盖）。
  4. `stack-react-radix.md` 与 Electron Vue / React 骨架的技术栈段没有版本来源条款，与 `stack-react-tailwind.md`、`stack-angular-zorro.md`、本补遗后的 `stack-vue-element.md` 不齐。
- 版本：并入 3.35.0 不单独升版（同任务同日未发布，沿 75dacf5「并入 3.34.0」先例）；基线随内容变更刷新；按「提交后发现问题优先追加修复提交」不改写 7e41221。

## 补遗：版本口径对齐（并入 3.35.0，2026-12-09）

- 起因：Vue 补遗收口时上报 4 项未动，用户裁决「一起修改了吧」。
- 事实核对：
  1. npm `nuxt` latest = 4.7.1，「Nuxt 3」已过期。
  2. Nuxt 官方文档（4.x Directory Structure）：`app/` 是应用主目录，`server/`、`public/`、`shared/`、`modules/`、`content/`、`layers/` 与 `nuxt.config.ts` 在项目根。现有规则只写 `pages/`、`layouts/`、`components/`、`composables/`、`app.vue` 的目录名，没说所在层级，新建的 Nuxt 4 项目会被读成根目录结构。
  3. `DesignSystemGuard.GetTechStackMismatchWarning` 对 design-system.yaml 顶部「# 技术栈：」锚点做整行精确比较，不一致即提示「技术栈描述不同，请核对」（`--upgrade` 与交互生成都触发）。
- 上报的第 3 项（Vue 族 15 个 design-system.yaml 锚点里的「Vue 3」）不做：锚点是升级时的栈指纹而不是规则文本；Vue 最新仍是 3.x，锚点对新项目依然准确；改了会让存量已定制项目每次升级都收到栈不匹配提示，规则层面没有收益。
- 落地：
  - `arch/nuxtFullstack/frontend-AGENTS.md`：技术栈行「Nuxt 3 + Vue 3 + TypeScript」→「Nuxt + Vue + TypeScript」并补版本来源句；「Nuxt / 文件路由规范」补目录位置口径——`pages/`、`layouts/`、`components/`、`composables/`、`app.vue` 的所在位置以锁定版本的 Nuxt 约定与 `nuxt.config.ts` 的 `srcDir` 为准，Nuxt 4 起默认在 `app/` 下，Nuxt 3 默认在项目根，不为对齐目录位置迁移。
  - `arch/nuxtFullstack/design-system.yaml`：栈锚点与 `meta.tech_stack.framework` 去版本号。Nuxt 3 的锚点对新建的 Nuxt 4 项目是错误描述，必须改；存量已定制的 Nuxt 项目升级时会收到栈描述不一致提示，属应知会的基线变化。
  - manifest：nuxtFullstack 样例 label「Nuxt 3 全栈」→「Nuxt 全栈」，样例 desc 与前端组件 desc 同步去版本号（展示文案，无测试钉住）。
  - `arch/vueTauri/frontend-AGENTS.md`、`shared/skeletons/electron/frontend-vue-AGENTS.md`：「Vue 3 + TypeScript + Vite」→「Vue + TypeScript + Vite」并补版本来源句；「基于 Vue 3 + Vite 实现…」→「基于 Vue + Vite 实现…」。
  - 版本来源句补齐：`shared/frontend/stack-react-radix.md`（reactTauriExe / Electron-React 共用）与 `arch/nextFullstack/frontend-AGENTS.md`。Next 不在上报清单内，是 Nuxt 的镜像伙伴，只补 Nuxt 会让这一对不齐。
  - manifest `vars.last_updated` → 2026-12-09（内容跨零点变更，3.35.0 未发布）。
- 影响面（emit 实测，日期戳归一化后）：9 个产物——`frontend-AGENTS.md` 8 个（nextFullstack、nuxtFullstack、reactTauriExe、reactElectron、reactElectronDotNet、vueTauri、vueElectron、vueElectronDotNet）+ nuxtFullstack 的 `design-system.yaml` 1 个；其余产物 0 变化。
- 验证：`--check` 54 样例通过；全量测试 299 通过 0 失败（刷基线前 EmitBaseline 1 失败为预期信号）；基线相对 3576916 changed 317（316 个 md 的 `last_updated` 日期戳 + nuxtFullstack 的 design-system.yaml，配对键 317，added 0 / removed 0）；emit 差异逐行去重与上述改动一一对应；「Vue Router 4」产物残留 0，「Nuxt 3」只剩目录位置口径里的存量边界表述；`--audit` 0 项发现。
- 未动并上报（发现但不碰；第 1、3 项已于同日后续处理，见文末「补遗：nuxt design-system.yaml 框架语义修正与 Vue 样例展示文案」）：
  1. nuxtFullstack 的 design-system.yaml 是 Next 那份的近似拷贝（412 行中 28 行不同），14 处是 Next / React 专有概念，与它自己的 Nuxt 规则正文矛盾：`state_global` 写 Zustand（规则是 Pinia）；`state_server` / `server_rule` / `server_state` 写 Server Component + Server Action + Route Handler（规则是 `useFetch` / `useAsyncData` + Nitro 路由）；页面状态写 `loading.tsx` / `not-found.tsx`（规则是文件路由 + `app.vue`）；`do` / `dont` 里的 Server Component / Server Action / Zustand。这是框架语义错误而不是版本写死，需按规则正文逐项改写，建议单独处理。
  2. 版本口径的剩余空白：flutterMobile（「Flutter + Dart」）、mauiMobile（「.NET MAUI + XAML」）、staticHtml（「Bootstrap 5（唯一 CSS 框架，通过 CDN 引入）」）的技术栈段没有任何版本表述；generalFrontend / generalProject 是框架无关口径（「以现有项目为准」），不涉及。
  3. manifest 中 Vue 族样例的展示文案仍写「Vue 3」（label / desc 约 20 处，如「Vue 3 前端（.NET 分离）」）：是展示名而不是规则，Vue 最新仍是 3.x，未动。
- 版本：并入 3.35.0 不单独升版——父任务仍未推送，按「收尾未推送的小额后续不新开号」口径；本节是跨零点的同一会话续作。

## 补遗：nuxt design-system.yaml 框架语义修正与 Vue 样例展示文案（并入 3.35.0，2026-12-09）

- 起因：上一节上报的第 1、3 项，用户裁决「处理」。
- nuxtFullstack 的 design-system.yaml：此前只把 Next 那份的头部、图标、表单与本地状态改成 Nuxt 口径，状态管理、取数、页面状态、目录归属、命名、do / dont 仍是 Next / React 概念，与它自己的 Nuxt 规则正文矛盾。本节按 `arch/nuxtFullstack/frontend-AGENTS.md` 的口径逐项改写，21 行替换、净增 3 行：
  - 技术栈：`state_global` → Pinia；`state_server` → useFetch / useAsyncData + Nitro Server Routes；`server_rule` → Nitro 服务端路由内部直接复用 `server/utils/`，不绕路请求自己的 `/api`；原则「优先 Server Component」→「页面默认 SSR：取数统一 useFetch / useAsyncData，交互逻辑再下沉到客户端」。
  - 状态管理：全局状态 tool → Pinia；`server_state` 三项 → useFetch / useAsyncData 取数（SSR + 缓存键）、浏览器端 `$fetch('/api/...')` 提交、server/api 路由服务浏览器调用与 Webhook（服务端内部逻辑直接复用 server/utils）。
  - 页面状态：loading → `<NuxtLoadingIndicator>` + 取数 pending 态用 Skeleton；not-found → `throw createError({ statusCode: 404, fatal: true })`，由 `error.vue` 统一展示。
  - 目录归属：`app` → app.vue / error.vue；`features` → `pages` / `layouts` / `composables`，业务域组件并入 `components` 的说明；`server` → Nitro 服务端路由（server/api、server/routes）与 server/utils 服务层。
  - 命名：`hooks` → `composables`；组件命名补「（.vue 文件）」。
  - 图标：「颜色通过 className 控制」→「颜色通过 class 控制」。
  - do / dont：Server Component / Server Action / Zustand 四条换成 Nuxt 口径，dont 新增「不要在 setup 里裸写 $fetch 做首屏取数」。
  - 结构契约：全仓检索没有技能或引擎按键名读这份 yaml，`DesignSystemYamlTests` 只要求可被 YAML 解析；栈锚点行未动。
  - 依据边界：这些 Nuxt 用法（`useFetch` / `useAsyncData`、`$fetch`、`createError` + `error.vue`、`<NuxtLoadingIndicator>`、`server/api` / `server/utils`）按公开的 Nuxt 3 / 4 文档口径与既有规则正文写成，本会话只联网核实了目录结构，未逐条复核其余 API。
- manifest 展示文案：Vue 族样例与组件的 label / desc 共 27 行「Vue 3」→「Vue」（如「Vue 3 前端（.NET 分离）」→「Vue 前端（.NET 分离）」、「Vue 3 SPA（Vite）」→「Vue SPA（Vite）」）；`bk-dv-1` 两行 yaml 栈锚点按上一节结论不动。无测试钉这些文案。
- 影响面（emit 实测）：产物只有 nuxtFullstack 的 design-system.yaml 变化，manifest 文案不进产物。存量项目下次 `--upgrade` 时配方 `.ai-rule-profile.json` 的 `profile_label` 会随新文案刷新（`RecipeReplayer` 重放取当前样例 label），目标项目会看到一处文案 diff。
- 验证：`--check` 54 样例通过；全量测试 299 通过 0 失败（含全部样例 yaml 可解析；刷基线前 EmitBaseline 1 失败为预期信号）；基线相对 178eb4e changed 1（配对键 1，added 0 / removed 0）；yaml 中 React / Next 专有概念残留 0；`--audit` 0 项发现。
- 仍未动：flutterMobile、mauiMobile、staticHtml 的技术栈段没有版本口径（上一节第 2 项，用户本次未要求）。
- 版本：并入 3.35.0 不单独升版（父任务仍未推送）。
