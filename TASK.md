# 任务清单

> 只维护当前活跃任务和最近完成的任务，已完成超过 5 条自动删除最早的。

## 当前任务（进行中）

| ID | 任务名称 | 任务目标 | 当前阶段 | 负责人 | 状态 | 优先级 | 最近更新 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| RULE-20261204-DEPLOY-T2 | 部署拓扑维度批次 2 | 同进程 web（blazor 族）与 backend-only（python / dotnet）组合补 none 非容器化拓扑变体；评估检测器 Dockerfile / compose 文件证据探测；升 3.33.0 → 3.34.0（3.33.0 已由 RULE-20261206-FEEDBACK5 占用） | 待启动 | 主仓 | 待启动 | 中 | 2026-12-06 |
| RULE-20261129-DEDUP-T2 | 规则精简 Tier 2 家族收敛 | 按相似度从重到轻逐家族抽 shared 骨架片段去同构正文：winforms↔wpf（application J=0.82）→ electron↔electron-dotnet↔tauri 骨架三胞胎 → next↔nuxt → dotnetConsole↔dotnetWorker → generalFrontend↔generalProject → angular/vue/react Only 三兄弟 → doc-directory 双件 → dotnet-core-single↔dotnet-layered；每家族一批、升版刷基线 | 待启动（家族清单与扫描数据见 tasks/RULE-20261129-DEDUP.md 遗留项） | 主仓 | 待启动 | 中 | 2026-11-29 |
| RULE-20261129-TESTFRAG | 测试片段收敛批 | 测试分类合并提取：① dotnet-layered/dotnet-core-single 内嵌「后端测试」节改 include shared/backend-testing.md（分层措辞泛化、HTTP 冒烟敏感字面量条并入 shared、补齐 smoke 缺口）② 测试框架声明行 8 处抽单行 shared 片段（解决 backend-testing 首条与 stack 行产物内重复）③ frontend 4 测试片段重叠度先查再定；④ dotnetConsole/dotnetWorker 留对应家族批次 | 待启动（遗留项整备见 tasks/RULE-20261129-TESTFRAG.md） | 主仓 | 待启动 | 高 | 2026-11-29 |

## 最近完成任务

| ID | 任务名称 | 任务目标 | 当前阶段 | 负责人 | 状态 | 优先级 | 最近更新 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| RULE-20261206-FEEDBACK5 | 规则效果反馈承接批（4 条） | shadcn 拉取核对与 cn 包口径、沉淀型选型免单独确认、起草工具优先、截图落点；升 3.33.0；明细见 tasks/RULE-20261206-FEEDBACK5.md | 已完成并验证：--check 54 样例、299 测试全绿、--audit 0 发现；基线 changed 331（117 内容变更 + 版本戳） | 主仓 | DONE | 高 | 2026-12-06 |
| RULE-20261206-FEEDBACK4 | 规则效果反馈承接批（3 条 + 架构口径） | infra 触发行、端口与 API 基址裁决（含 Python 端口段）、无障碍自检、镜像默认 x86_64；升 3.32.0；明细见 tasks/RULE-20261206-FEEDBACK4.md | 已完成并验证：--check 54 样例、299 测试全绿、--audit 0 发现；基线 changed 322（126 内容变更 + 版本戳） | 主仓 | DONE | 高 | 2026-12-06 |
| RULE-20261204-DEPLOY | 部署拓扑维度批次 1（前后端分离组合） | wizard 新增第 8 步 deploy-topology 三取值（multi-container 分容器缺省 / single-container 合并单容器 / none 非容器化），前后端分离组合（react/vue × dotnet/python，含 AI 变体）全覆盖：组件 +24（10 frontend + 14 backend 变体）、样例 +14（7 基样例 × 单容器/非容器化）、约束 +6、12 存量组件补 multi 锚定；arm64 双 Dockerfile 口径落 shared/infra/docker-multi-arch.md + pre-commit-regression-no-docker.md；3 组 design-system.yaml 拆 head/ports/body + 变体（multi yaml 产物字节不变）；ai infra 拆 head/ports/tail 三段 sources（tail 首 `---` 移 ports 末，拼接字节等价）；目录树 Dockerfile 行 7 文件中性化；RecipeReplayer 旧配方「未问即缺省」兼容修复；部署拓扑检测候选保持用户选择（三候选待确认，blazor -ai 先例）；升 3.30.0→3.31.0 | 已完成并验证：299 测试全绿；--check 54 样例+53 技能；基线 added 142（恰为新样例分布）/ removed 0 / changed 230（版本戳集）/ yaml 0 变更；emit 全量 D:\temp\skillsOutput 抽查落地正确；批次 2（同进程 web + backend-only 的 none、检测器文件证据探测）见 RULE-20261204-DEPLOY-T2 行；审查补遗（3.31.1：ai head-none 中性化对齐、5 组 none ports 补 Redis 行、档案修正、apple-design 登记）见 tasks/RULE-20261204-DEPLOY.md 补遗节 | 主仓 | DONE | 高 | 2026-12-04 |
| RULE-20261129-FEEDBACK3 | 规则效果反馈承接批（规则批 10 条） | 粘贴反馈 24 条分流：8 条历史已承接（3.22.0/3.28.0/7c2d8f1）回执列可删清单；规则侧 10 条全采纳、措辞从简——collaboration 4（交接验证范围写来源/原因/解除条件、artifacts 可再生临时产物归类+旧哈希目录清理、滚动推迟仅限一次+DONE 残留行归位、小额后续不新开任务号）、doc 2（status 存量 confirmed 视同 approved+触发面可复核判定、契约存量复核补转 superseded）、ui/测试 3（scoped 捆包链接入口检查、DotNetEnv 独立实例 .env 挡板、bUnit 反射直调不触发重渲染）、frontend 1（栈冲突裁决「用户显式指令>仓库现存实现>规则基线声明」+design-system.yaml tech_stack 同批修订）；bUnit 落 dotnetBlazor/dotnetBlazorWebApp；承接 doc 补「已处理条目识别+判定先确认」两点；升 3.28.0→3.29.0 | 已完成并验证：--check 40 样例、测试全绿；emit 基线版本戳轮换；产物审查旧文本残留 0、新内容落点齐全；技能批已另批完成（见 RULE-20261129-SKILLS3）；逐条判定与回执要点以本行为准（SKILLS3 档案已随 RULE-20261204-DEPLOY 批轮换删除） | 主仓 | DONE | 高 | 2026-11-29 |
| RULE-20261129-DEDUP | 规则精简轨道 A 批（结构性去重） | 全量相似度扫描定位模板复制型重复后执行两条已登记结构性条目：①「反模式」行 17 处全删（4 个 shared code-organization + web-node 骨架 + electron / electron-dotnet / tauri backend 骨架 + 8 处 arch 内嵌，均为对前文规则的复述，保留触发信号与例外行）；②组件复用条收敛——component-rules.md 为单一权威（并入 not-found / 禁止重复创建 / 不引入新组件库语义），component-behavior.md 删「组件规则」节，generalProject / generalFrontend frontend 补 include component-rules.md；退役清单两条目回写移除；升 3.26.0→3.27.0 | 已完成并验证：--check 40 样例、298 测试全绿；基线 460 行版本戳全量轮换；扫描证据与 Tier 2 家族清单见 tasks/RULE-20261129-DEDUP.md | 主仓 | DONE | 高 | 2026-11-29 |
