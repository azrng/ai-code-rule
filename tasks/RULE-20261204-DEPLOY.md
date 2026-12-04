# RULE-20261204-DEPLOY 部署拓扑维度批次 1（前后端分离组合）

## 起因

companion 目标项目部署讨论拍板新增部署拓扑选择（记忆 dotnet-single-container-deploy-option）：前后端分离组合（react/vue × dotnet/python，含 AI 变体）新增 deploy-topology 维度三取值——multi-container（分容器，缺省）/ single-container（合并单容器）/ none（非容器化），multi 取值补 arm64 双 Dockerfile 口径。设计对比稿 `doc/部署拓扑对比.html`，实施计划 `.deveco/plans/1796368812071-eager-otter.md`。升 3.30.0 → 3.31.0。

## 变更明细

### 1. RecipeReplayer 兼容修复（引擎）

- 旧配方重放「记录时未问即缺省」：Selection 缺 deploy-topology 键时按向导步 absent 值（multi-container）补齐，老配方不报错；RecipeReplayerTests 回归（经 `recipe.Selection!.Remove(...)` 构造旧配方）。

### 2. 片段层

- 3 组 design-system.yaml 拆分（reactLinkdotNet / vueLinkdotNet / reactLinkdotNet-ai）：head/ports/body + single-container/none 薄壳 yaml 与 ports 变体；roundtrip 验证 3 组 multi yaml 产物字节不变。
- ai infra 拆三段：infra-head（拓扑中性，front matter 保留）/ infra-ports ×3 / infra-tail ×3，原 infra-AGENTS.md 删除。多源拼接第 2+ 源不得携带 front matter（校验器规则），tail 首行 `---` 分隔线移至 ports 末尾，拼接字节等价。
- web-dotnet 骨架 6 变体（head/ports/tail × single-container/none）+ 4 组非 ai ports 变体（reactLinkdotNet / vueLinkdotNet / reactLinkPython / vueLinkPython）。
- shared 新片段：infra/docker-multi-arch.md（arm64 双 Dockerfile 口径）、infra/pre-commit-regression-no-docker.md（非容器化预提交回归）。
- 目录树中性化 7 文件 9 行：树内 Dockerfile / docker-compose.yml 行改「部署文件 # 按 infra-AGENTS.md 部署拓扑生成」，消除树与拓扑取值的矛盾（reactLinkdotNet/vueLinkdotNet frontend+backend、backend-single-AGENTS、python backend、ai frontend+backend）。

### 3. manifest

- wizard 第 8 步 deploy-topology（absent=multi-container）+ options 三取值。
- 约束 +6：single-container 与 none 各 3（require form=web / forbid frontend=blazor / forbid backend=node），问答剪枝先过钳制。
- 组件 85：新增 24（10 frontend + 14 backend 变体，基 id + `-single-container`/`-none` 后缀）、12 存量组件 when 补 multi-container 锚定、web-backend-react-single-ai 的 infra 改三段 sources 数组。
- 样例 54：新增 14（7 基样例 × single-container/none，label「合并单容器」「非容器化」）、7 存量样例补 deploy-topology=multi-container；ai 前端变体 extra-sections「部署」行按拓扑改写。
- vars 3.30.0 → 3.31.0，last_updated 2026-12-04。

### 4. 测试

- 4 处样例计数 40 → 54（EmitBaseline / ComboRegression / RootConsistencyValidator / UnitTest1）。
- SelectionEngineTests：3 个问答流（AI / Single / Python 路径）补 deploy-topology 提问与作答、全路径仿真测试名 34 → 54 样例。
- ProjectDetectorTests 语义调整：部署拓扑是用户选择而非文件证据（本批），react+dotnet / react+python 检测候选由唯一收敛变三候选待确认（blazor -ai 双候选同款先例），2 个 Recommends 测试改 AwaitsDeployTopologyChoice；bare react spa 候选 7 → 15。Dockerfile / compose 文件证据探测留待批次 2 评估。

## 例行收口

- 档案轮换：删上一批 tasks/RULE-20261129-SKILLS3.md。其回执要点承接：技能批 4 项随 3.30.0 发布生效，`--upgrade` 重放按配方同步（同名技能先删后写）或重新导入，目标项目删除 `.ai-rule-feedback.md` 对应技能条目；FEEDBACK3 附注（frontend 栈冲突条根因是组合选错，应按拍板用正确组合重新生成）仍有效。
- 基线审查：added 142（恰为 14 新样例产物分布：ai 变体 11、其余 10）、removed 0、changed 230（= 版本戳产物集，与历次口径一致，arm64 / 目录树中性化均落在该集合内）、changed yaml 0、3 组 multi design-system.yaml hash 不变。

## 验证

- 299 测试全绿（RecipeReplayer 修复 + 基线刷新后）。
- `--check`：54 兼容样例 + 组件问答决策树仿真 + 53 内置技能通过。
- emit 全量至 `D:\temp\skillsOutput`：抽查 single-container（单容器装配规则 + 多架构镜像）、none（非容器化交付口径）、multi（arm64 双 Dockerfile）、目录树中性化均正确落地。
- ai multi 产物字节级验证：展开后原稿 vs 展开后组合 diff 仅为 multi-arch 节插入（此前「展开 vs 未展开」对比是仿真伪差异，已修正）。

## 待启动（批次 2，见 TASK.md RULE-20261204-DEPLOY-T2 行）

同进程 web（blazor 族）与 backend-only（python / dotnet）的 none 拓扑变体；检测器 Dockerfile / compose 文件证据探测评估；升 3.31.0 → 3.32.0。
