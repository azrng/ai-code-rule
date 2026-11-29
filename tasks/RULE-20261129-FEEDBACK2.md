# RULE-20261129-FEEDBACK2 规则效果反馈承接批（6 条）

## 起因

两个目标项目回传共 6 条 `.ai-rule-feedback.md` 条目：#1 孤儿档（2026-11-11，collaboration 3.3.1）、#2 None 产物断言（2026-11-27，backend 3.25.0，其引用的「数据库迁移规则（可选）」节题与 dotnetBlazor 内嵌节题一致）；#3-#6 来自 ChatRoom 工程（reactLinkdotNet 组合，3.26.0，2026-11-27/28）。逐条审查判定经用户确认后落片，6 条全部采纳。

## 逐条判定与变更

### #1 孤儿档（违反 + 缺失建议）→ 采纳
- 判定证据：9fc7078（3.4.1，2026-11-13）承接的是另两条（DONE 未滚动致堆积、滚动删除与删除确认冲突）；本条失败模式（滚动删行未删文件）未被处理，现行反向核对只在滚动分支触发，与反馈描述吻合。
- 变更：collaboration「任务收尾与滚动一致性」——孤儿档核对从滚动分支提为置 `DONE` 无条件自检（`ls tasks/` 对照本次收尾重读的两表任务 ID），删除前核对批次结论已被吸收；补并行安全阀（文件近期仍有写入的可能是并行会话刚创建、任务行尚未登记，只报告不删）。

### #2 None 产物断言与 net10.0 实测冲突（冲突）→ 采纳（软化归因）
- 变更 3 处：`shared/backend/db-migration.md`、`arch/dotnetBlazor/backend-AGENTS.md`、`arch/reactLinkdotNet-ai/backend-AGENTS.md`——删「默认发布集只含 wwwroot/配置文件、非 wwwroot 的 .sql 不进 build / publish 产物」绝对断言，改「None 标 CopyToOutputDirectory 是否进产物取决于 SDK 隐式行为，不保证可移植（net10.0 实测会隐式带上，其他版本/配置不保证），显式 Content 声明才可移植」；行为要求（显式 `<Content ... CopyToPublishDirectory="PreserveNewest" />`）不变。

### #3 迁移链缺空库引导（缺失）→ 采纳
- 变更 3 处：db-migration.md 新增「空库引导」条（① schema 含版本日志表所在 schema 先于日志表创建就位，包启动即建日志表时由部署初始化创建，否则空库启动即 3F000；② 首个脚本/基线脚本建基表，增量脚本不承担建基表职责，否则空库跑链全绿但启动即 42P01；③ 全新空库真实启动 smoke 验收）；dotnetBlazor、reactLinkdotNet-ai 内嵌迁移节同步补（-ai 版限定 `Azrng.SqlMigration` 场景）。
- 产物审查发现并修复：初版 ③ 括注「条款见『后端测试』节」对 dotnet-layered / dotnet-core-single 悬空（两组合 include db-migration.md 但其内嵌后端测试节无 smoke 条款），已删括注；两组合 smoke 条款缺口移交测试片段收敛批。

### #4 gitStatus 开场快照（有用 + 补强）→ 采纳
- 变更：collaboration「并行会话隔离」首条补「会话上下文里的 gitStatus 是开场快照，落文件与更新 TASK.md 前重新执行 `git status` 确认无并行暂存/修改波及本任务文件」。

### #5 xUnit + Moq 与现状冲突（冲突）→ 采纳（软化）
- 变更 9 处：「xUnit + Moq」统一改「xUnit；隔离依赖优先手写 Fake，确需动态替身再引 Moq」——shared 2 处（backend-testing.md、stack-backend-dotnet.md）+ arch 内嵌 7 处（reactLinkdotNet-ai、dotnetConsole、dotnetBlazor、dotnet-nuget-library、dotnet-layered、dotnet-core-single、dotnetWorker）。
- backend-testing.md 另补泛化替代路径：无单测基础设施的入口（实时 Hub、后台回调等）不为此新增 mock 或测试基础设施，用集成 / E2E 直调真实协议验证，不新增包（反馈中 SignalR Hub + 原始 ClientWebSocket 场景的泛化）。

### #6 TASK.md 表头命名冲突（冲突）→ 采纳（存量豁免）
- 变更：collaboration 文件结构条款补「存量 `TASK.md` 保持既有表头与列名，不因本条款改名——措辞差异不构成结构违规，避免无关格式改动混入任务提交」。

## 例行收口

- manifest `vars.version` 3.27.0 → 3.28.0（`vars.last_updated` 已为 2026-11-29 不变）。

## 验证

- `UPDATE_EMIT_BASELINE=1 dotnet test` 刷基线（460 行版本戳轮换 + 内容哈希），`dotnet test` 298/298 通过。
- `--check` 40 兼容样例全部通过，组件问答校验、内置技能校验（53 技能）通过。
- emit 全量 40 样例 350 md 至 `D:\temp\skillsOutput`：旧文本残留 0（xUnit + Moq / 不进 build / publish 产物 / 默认发布集 / 悬空括注），版本戳 3.28.0 × 230；新内容落点：孤儿档核对 / 开场快照 / 存量表头豁免各 40/40，空库引导与 None 软化各 11，手写 Fake 23，E2E 直调替代路径 9。

## 回执要点

- 目标项目 A（#1、#2）：#1 其 3.3.1 早于 3.4.1 滚动核对条款，升版即含滚动核对，本批再扩为无条件自检；#2 行为要求未变，升版即软化归因。
- 目标项目 B（#3-#6，ChatRoom / reactLinkdotNet 3.26.0）：6 条全部采纳落 3.28.0；其 E2E 侧 baseline-schema.sql 临时绕过与本批空库引导条款方向一致，建议升版后按新条款回补正式基线脚本并以空库 smoke 验收。

## 遗留项（测试片段收敛批 RULE-20261129-TESTFRAG，优先级提前）

本批 #5 一句话改 9 文件暴露测试片段复制面，用户拍板独立成批（Tier 2 家族收敛队列内提前）：

1. dotnet-layered:243 / dotnet-core-single:227 内嵌「### 后端测试」节 → include `shared/backend/backend-testing.md`：分层措辞泛化（Service / Application / AppService 按架构命名）、layered 独有「HTTP 冒烟敏感字面量」条并入 shared、数据访问/Repository 措辞统一，顺带补齐两组合 smoke 条款缺口。
2. 测试框架声明行 8 处 → 抽单行 shared 片段；顺带解决 backend-testing.md:2 首条与 stack 行在同时 include 的组合产物内重复出现两次的问题。
3. frontend 4 测试片段（testing / test-guidance / frontend-testing-minimal / frontend-testing-desktop）重叠度先查再定。
4. dotnetConsole / dotnetWorker 内嵌测试节留 Tier 2 对应家族批次（非 Web 语义，不直接复用 web 版）。
