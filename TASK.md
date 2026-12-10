# 任务清单

> 只维护当前活跃任务和最近完成的任务，已完成超过 5 条自动删除最早的。

## 当前任务（进行中）

| ID | 任务名称 | 任务目标 | 当前阶段 | 负责人 | 状态 | 优先级 | 最近更新 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| RULE-20261204-DEPLOY-T2 | 部署拓扑维度批次 2 | 同进程 web（blazor 族）与 backend-only（python / dotnet）组合补 none 非容器化拓扑变体；评估检测器 Dockerfile / compose 文件证据探测；升 3.36.1 → 3.37.0（3.35.0 / 3.36.0 / 3.36.1 已由 RULE-20261208-FEEDBACK7 / RULE-20261209-COMIC 占用） | 待启动 | 主仓 | 待启动 | 中 | 2026-12-09 |
| RULE-20261129-DEDUP-T2 | 规则精简 Tier 2 家族收敛 | 按相似度从重到轻逐家族抽 shared 骨架片段去同构正文：winforms↔wpf（application J=0.82）→ electron↔electron-dotnet↔tauri 骨架三胞胎 → next↔nuxt → dotnetConsole↔dotnetWorker → generalFrontend↔generalProject → angular/vue/react Only 三兄弟 → doc-directory 双件 → dotnet-core-single↔dotnet-layered；每家族一批、升版刷基线 | 待启动（家族清单与扫描数据见 tasks/RULE-20261129-DEDUP.md 遗留项） | 主仓 | 待启动 | 中 | 2026-11-29 |
| RULE-20261129-TESTFRAG | 测试片段收敛批 | 测试分类合并提取：① dotnet-layered/dotnet-core-single 内嵌「后端测试」节改 include shared/backend-testing.md（分层措辞泛化、HTTP 冒烟敏感字面量条并入 shared、补齐 smoke 缺口）② 测试框架声明行 8 处抽单行 shared 片段（解决 backend-testing 首条与 stack 行产物内重复）③ frontend 4 测试片段重叠度先查再定；④ dotnetConsole/dotnetWorker 留对应家族批次 | 待启动（遗留项整备见 tasks/RULE-20261129-TESTFRAG.md） | 主仓 | 待启动 | 高 | 2026-11-29 |

## 最近完成任务

| ID | 任务名称 | 任务目标 | 当前阶段 | 负责人 | 状态 | 优先级 | 最近更新 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| RULE-20261209-COMIC | 小红书漫画创作形态（新形态 + 漫画技能） | wizard 形态新增 xiaohongshu-comic（comic 族 / comic-core 核心模块 / 同名组件与样例，产物 AGENTS.md + comic-AGENTS.md + 3 指针）；内核新增组件属性 coreModuleId（可替换默认 core，多核心模块 / 多根模板直接报错）；4 个漫画技能登记「漫画创作」组并按形态预选；审查补遗并入：技能分工与优先级写入漫画根规则、漫画根补规则效果反馈同文条款、baoyu-comic 后期叠字口径消除自相矛盾、剔除 5.98MB 示例图、xiaohongshu-prohibited-word 适配命令行 Agent、回放仅在原样解析失败时补全缺省维度、经典入口漫画族移到末尾；升 3.35.0 → 3.36.1；明细见 tasks/RULE-20261209-COMIC.md | 已完成并验证：--check 55 样例、307 测试全绿、--audit 0 发现；归一化 emit 存量 54 样例零漂移，基线 531（漫画 5 新增，补遗只改漫画 2 个产物） | 主仓 | DONE | 中 | 2026-12-09 |
| RULE-20261208-FEEDBACK7 | 规则效果反馈承接批（3 条 + 补遗） | 基线缺陷阻塞验收处置、文档状态写回与收尾待确认、React Router 去主版本号 + 补遗（Vue 族技术栈行、Nuxt 去版本号与目录位置口径、版本来源句补齐、nuxt design-system.yaml 框架语义修正、Vue 样例展示文案去版本号）；升 3.35.0；明细见 tasks/RULE-20261208-FEEDBACK7.md | 已完成并验证：--check 54 样例、299 测试全绿、--audit 0 发现；归一化 diff 123 + 16 + 9 + 1 产物整集合核对无意外行；基线随每次内容变更刷新 | 主仓 | DONE | 高 | 2026-12-09 |
| RULE-20261208-FEEDBACK6 | 规则效果反馈承接批（4 条） | 响应格式项目级同形豁免、栈更换 design-system 同步、原型门控禁后端先行 + 界面索引尾追 34 行、README 最小化（阶段性状态不进 README + 根写侧提示 + doc 索引尾追 49 行）；升 3.34.0；明细见 tasks/RULE-20261208-FEEDBACK6.md | 已完成并验证：--check 54 样例、299 测试全绿、--audit 0 发现；归一化 diff 198 产物整集合核对无意外行（根 54 / backend 21 / doc 54 / frontend 39+ui 9 / infra 21） | 主仓 | DONE | 高 | 2026-12-08 |
| RULE-20261206-FEEDBACK5 | 规则效果反馈承接批（4 条） | shadcn 拉取核对与 cn 包口径、沉淀型选型免单独确认、起草工具优先、截图落点；升 3.33.0；明细见 tasks/RULE-20261206-FEEDBACK5.md | 已完成并验证：--check 54 样例、299 测试全绿、--audit 0 发现；基线 changed 331（117 内容变更 + 版本戳） | 主仓 | DONE | 高 | 2026-12-06 |
| RULE-20261204-DEPLOY | 部署拓扑维度批次 1（前后端分离组合） | wizard 新增第 8 步 deploy-topology 三取值（multi-container 分容器缺省 / single-container 合并单容器 / none 非容器化），前后端分离组合（react/vue × dotnet/python，含 AI 变体）全覆盖：组件 +24（10 frontend + 14 backend 变体）、样例 +14（7 基样例 × 单容器/非容器化）、约束 +6、12 存量组件补 multi 锚定；arm64 双 Dockerfile 口径落 shared/infra/docker-multi-arch.md + pre-commit-regression-no-docker.md；3 组 design-system.yaml 拆 head/ports/body + 变体（multi yaml 产物字节不变）；ai infra 拆 head/ports/tail 三段 sources（tail 首 `---` 移 ports 末，拼接字节等价）；目录树 Dockerfile 行 7 文件中性化；RecipeReplayer 旧配方「未问即缺省」兼容修复；部署拓扑检测候选保持用户选择（三候选待确认，blazor -ai 先例）；升 3.30.0→3.31.0 | 已完成并验证：299 测试全绿；--check 54 样例+53 技能；基线 added 142（恰为新样例分布）/ removed 0 / changed 230（版本戳集）/ yaml 0 变更；emit 全量 D:\temp\skillsOutput 抽查落地正确；批次 2（同进程 web + backend-only 的 none、检测器文件证据探测）见 RULE-20261204-DEPLOY-T2 行；审查补遗（3.31.1：ai head-none 中性化对齐、5 组 none ports 补 Redis 行、档案修正、apple-design 登记）见 tasks/RULE-20261204-DEPLOY.md 补遗节 | 主仓 | DONE | 高 | 2026-12-04 |
| RULE-20261129-DEDUP | 规则精简轨道 A 批（结构性去重） | 全量相似度扫描定位模板复制型重复后执行两条已登记结构性条目：①「反模式」行 17 处全删（4 个 shared code-organization + web-node 骨架 + electron / electron-dotnet / tauri backend 骨架 + 8 处 arch 内嵌，均为对前文规则的复述，保留触发信号与例外行）；②组件复用条收敛——component-rules.md 为单一权威（并入 not-found / 禁止重复创建 / 不引入新组件库语义），component-behavior.md 删「组件规则」节，generalProject / generalFrontend frontend 补 include component-rules.md；退役清单两条目回写移除；升 3.26.0→3.27.0 | 已完成并验证：--check 40 样例、298 测试全绿；基线 460 行版本戳全量轮换；扫描证据与 Tier 2 家族清单见 tasks/RULE-20261129-DEDUP.md | 主仓 | DONE | 高 | 2026-11-29 |
