# RULE-20261206-FEEDBACK5 规则效果反馈承接批

承接日期：2026-12-06；基线版本 3.32.0 → 3.33.0。回传 7 条：前 3 条（容器化触发、端口与 API 基址、无障碍自检）即 RULE-20261206-FEEDBACK4 的条目 1–3，已在 3.32.0 承接（提交 808e006），不重复立项；本批处理新增 4 条。逐条判定经用户确认后落片，回执后目标项目可删除对应条目。

## 逐条判定

### 4. [2026-12-06] shadcn CLI 拉取组件时把 cn 工具函数解析成 npm 依赖 —— 采纳修正版（反馈诊断不成立）

- 原始场景：知识库切换器需要 dropdown-menu，按规则用 `npx shadcn@latest add dropdown-menu` 拉取，`package.json` 被写入 `"cn": "^0.5.2"` 并改了 lockfile；反馈认为 CLI 把本地 `cn` helper 误当成第三方包，建议回退依赖并改回 `@/utils/cn`。
- 事实核对（上游一手来源）：shadcn/ui 官方变更日志「September 2026 - cn」——组件统一从 `cn` 包导入；每个使用 `cn` 的 registry 条目都把它声明为依赖，`shadcn add` 会为存量项目安装；`cn`（shadcn-ui/cn）是 `twMerge(clsx(...))` 的等价替代；存量项目 `lib/utils.ts` 继续可用，本地 wrapper 可改为 `export { cn } from "cn"`，整体迁移用 `npx shadcn@latest migrate cn`（改写导入、替换 `twMerge(clsx(...))`、无引用时移除旧包）。
- 判定：`"cn": "^0.5.2"` 是预期依赖，不是 CLI 误解析；原建议的回退会让项目逆着上游走（下次 add 仍会安装；只回退依赖不改导入则构建失败）。根因在本仓规则：多处仍写「cn()（clsx + tailwind-merge）」「clsx + tailwind-merge（shadcn 标配）」，是上游变更前的口径。
- 落地：
  - 新增共享片段 `shared/frontend/shadcn-cli.md`，挂到 `stack-react-tailwind.md` 与 AI 变体「关于 shadcn/ui 的工作方式」两处：CLI 拉取后核对 diff（新增依赖只应是组件声明依赖，落位与导入路径符合 `components.json` 别名，无关改动才回退）；`cn` 来自上游 `cn` 包不回退，存量本地 helper 为标准写法时改为 `export { cn } from "cn"` 或执行 `npx shadcn@latest migrate cn`，有定制时保留并注明，同一项目只保留一套实现。
  - 10 处旧口径改为「上游 `cn` 包」：`stack-react-tailwind.md` 技术栈行；`reactLinkdotNet` / `reactOnly` / `reactWailsExe` frontend 样式规则行；AI 变体 frontend 技术栈行与样式规则行、`design-system-head.md` 的 variants；`reactLinkdotNet` 与 AI 变体 `design-system-body.md`、`reactWailsExe/design-system.yaml` 的 usage_rules 行。
- 不改：Radix 通用写法（`stack-react-radix.md`、electron / tauri 的 design-system variants）不是 shadcn CLI 约定，保持原样。
- 影响面：15 个 frontend-AGENTS.md（含核对片段）、15 个 design-system.yaml。

### 5. [2026-12-06] 沉淀型选型确认与阶段 0 确认疑似重复 —— 采纳（收窄确认门控）

- 原始场景：知识库原型命中决策表默认行（沉淀型），无其他可选形态，用户已下达「开始做」；反馈认为开工前的选型确认与阶段 0 文档确认、随后的原型确认三处重复，本次未停下来等选型确认。
- 证据：该确认来自 10 月「原型先行门控」批次，早于后来加入的计划确认关卡；规则间也不一致——collaboration 对常规细节只要求「执行前简述利弊与选择」，界面子规则却一律要求「经用户确认后再开始」。默认行没有取舍，单独确认无信息量。
- 落地：`prototype-workflow.md` 技术选型决策表下的确认条改为——选对比稿或验证型时仍须开工前确认；选默认行（沉淀型）时不单独等待确认，选型说明随开工简述或与原型一并提交；计划确认与原型的用户确认门控照常执行。
- 反向语义：根「跳过阶段 0 只豁免需求与设计文档，不豁免界面门控」仍成立（原型仍必须做并经用户确认）；「门槛判断有歧义时由用户拍板是否启用」未动；「用户对选型另有指定时以用户指定为准」未动。
- 未按《规则退役清单》只登记候选的原因：这不是随模型能力退役，而是同一确认在三个关卡重复、且两条规则要求不一致，属于口径对齐；原型门控本身保留。
- 影响面：24 个界面子规则片段（48 个产物）。

### 6. [2026-12-06] 并行会话下共享文件提交：有按行归属起草工具时手工构造索引规则未被使用 —— 采纳（补优先级，不退役）

- 原始场景：T018 H-D 提交时 `TASK.md` 与并行会话同文件各改一行；运行环境提供按行归属起草提交的工具，手工构造法整段未用，提交内容回读仅含本任务改动。
- 落地：`collaboration-AGENTS.md`「Git、验证与交付」共享文件暂存条开头补优先级——运行环境提供按改动行归属起草提交的工具时优先使用，提交前用其差异预览核对只含本任务行；无该能力时再按 `add -p` / 构造暂存的手工方法（原两条一字未删，作为无该工具环境的兜底）。
- 退役登记：手工构造两条已作为单次「冗余」候选证据登记进 `doc/规则退役清单.md`，起草工具成为普遍能力后再评审。
- 影响面：54 个样例的 `collaboration-AGENTS.md`（同一行替换）。

### 7. [2026-12-06] 临时产物目录约定未被执行：验收截图落在项目根 shots/ —— 采纳

- 原始场景：T018 三批验收截图写入项目根 `shots/`（未跟踪且未被忽略），第四批才改用 `artifacts/shots/`。
- 证据：落点约定只在 `collaboration-AGENTS.md`「并行会话隔离」，单会话做截图验证读不到；`artifacts/` 已在生成器写入的 .gitignore 模板，项目根 `shots/` 则会污染并行会话的 `git status`；技能与 harness 浏览器文档均无 `shots/` 来源，属会话自选目录。
- 落地：`visual-acceptance.md`「逐页截图对比」首条补一句——截图与对比稿等本地验证产物落 `artifacts/<用途>/<任务名>/`，不放项目根或源码目录（口径指回 collaboration「并行会话隔离」）。位置取截图动作所在小节而非反馈建议的「验证手段分层」，两者相邻，就近可查的目标一致。
- 影响面：24 个界面子规则片段（48 个产物）。

## 验证记录

- `--check`：54 兼容样例全部通过；问答决策树 54 样例可达且无歧义；内置技能 52 个登记校验通过。
- 全量测试：299 通过 0 失败。
- emit 基线：已刷新，526 条；changed 331 = 版本戳产物集 316 + 15 个 `design-system.yaml`；added 0 / removed 0。
- emit 归一化差异（去版本戳，对比 3.32.0 产物）：117 个产物——collaboration-AGENTS.md 54（同一行替换）、frontend-AGENTS.md 39 + ui-AGENTS.md 9（选型确认与截图落点两句各 48 处，shadcn 核对片段 15 处）、design-system.yaml 15；根 AGENTS、backend、doc、infra、指针文件 0 变化。旧口径「cn()（clsx + tailwind-merge）」残留 0。
- `--audit`：3.33.0，0 项发现。

## 回执口径

处理结果随 3.33.0 发布生效（3.32.0 未单独发布，FEEDBACK4 的 3 条与本批一并生效）；目标项目 `--upgrade` 后 `.ai-rule-feedback.md` 这 7 条均可删除。条目 4 需目标项目纠正做法：保留 `cn` 依赖，把本地 `cn` helper 改为 `export { cn } from "cn"`（或执行 `npx shadcn@latest migrate cn`），不要按原反馈回退依赖。

## 例行收口

- TASK.md 最近完成表滚动到 5 条：淘汰 RULE-20261129-SKILLS3 行（同日三行中唯一无档案、无在途任务引用；回执要点已在 `tasks/RULE-20261204-DEPLOY.md` 承接），DEDUP 行因待启动任务 DEDUP-T2 引用其档案而保留。
- DEPLOY-T2 目标版本顺延为 3.33.0 → 3.34.0（`tasks/RULE-20261204-DEPLOY.md` 待启动节同步）。
