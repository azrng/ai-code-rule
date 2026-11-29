# RULE-20261129-DEDUP 规则精简轨道 A 批（结构性去重）

## 起因

用户发起 AI Rule 精简。按 `doc/规则退役清单.md` 口径拆两轨道：轨道 A（结构性重复，模板复制型，无证据门槛直接处理）、轨道 B（模型行为补丁退役，需 ≥5 个同类任务冗余反馈）。本批为轨道 A，用户拍板范围「只做 Tier 1（已登记条目）」，Tier 2 家族收敛另开批次。

## 扫描方法

- 行级扫描：全 fragments 归一化（去 include 注释 / markdown 符号 / 空白，长度 ≥12 字）后按完全相同行分组，报 ≥2 文件命中
- 文件对扫描：每对文件取归一化行集合（剔除 front matter、目录树行、include 行、短行），算 Jaccard + 交集数，报交集 ≥8 的对

## 执行清单（Tier 1，两条已登记结构性条目）

### ① 「反模式」行删除（17 处，均为对同节前文规则的复述，保留触发信号与例外行）

- `shared/frontend/code-organization.md`、`shared/application/code-organization.md`、`shared/backend/code-organization.md`、`shared/backend/code-organization-dotnet.md`（4 处）
- `shared/skeletons/web-node/backend-code-organization.md`、`shared/skeletons/electron/backend-AGENTS.md`、`shared/skeletons/electron-dotnet/backend-AGENTS.md`、`shared/skeletons/tauri/backend-AGENTS.md`（4 处，登记时漏网的骨架同型）
- arch 内嵌 8 处：flutterMobile ui/backend/application、dotnetWorker application、dotnetConsole application、generalProject backend、dotnet-layered backend、python backend
- 保留 `shared/application/anti-patterns.md`（底线清单，退役清单明确不删）

### ② 组件复用条收敛（登记第三处 ui/component-rules-core.md 已不存在，实际剩两处）

- `shared/frontend/component-rules.md` 改为单一权威：并入 component-behavior 的 not-found 语义与「现有组件目录」，保留禁止重复创建、不引入新组件库，共 4 条
- `shared/frontend/component-behavior.md` 删「组件规则」节，仅剩样式规则 + 表单规则
- `arch/generalProject/frontend-AGENTS.md`、`arch/generalFrontend/frontend-AGENTS.md` 补 `<!-- include: shared/frontend/component-rules.md -->`（置于 component-behavior 之前，产物顺序：组件规则 → 样式规则 → 表单规则）

### ③ 例行收口

- `doc/规则退役清单.md` 2026-11-12 表移除已完成两条目（反模式段、组件复用条）
- manifest `vars.version` 3.26.0 → 3.27.0；`vars.last_updated` 2026-11-27 → 2026-11-29（产物审查发现升版漏改，根文件 front matter 由此注入，已补）

## 验证

- `UPDATE_EMIT_BASELINE=1 dotnet test --filter EmitBaseline` 刷新，基线 460 行版本戳全量轮换（与历史批次口径一致）
- `dotnet test` 298/298 通过
- `--check` 40 兼容样例全部通过，组件问答校验、内置技能校验（53 技能）通过
- 残留检索：fragments 内「反模式」仅剩 anti-patterns.md 底线清单；shared/frontend 下「### 组件规则」仅剩 component-rules.md 单一权威

## 遗留项（Tier 2 家族收敛待启动，按相似度排序）

| 家族 | 证据（Jaccard / 交集行数） | 方向 |
| --- | --- | --- |
| winforms↔wpf | application J=0.82（交集 23）、infrastructure J=0.72（交集 21）、ui 交集 27 | 抽 desktop-xaml 骨架片段 |
| electron↔electron-dotnet↔tauri | backend 交集 43/30/28、infra 交集 26/24/21、doc 交集 14/11/11 | 骨架三胞胎抽公共片段 |
| next↔nuxt | backend 交集 27、frontend 交集 23、infra 交集 8 | 抽 fullstack 骨架片段 |
| dotnetConsole↔dotnetWorker | application 交集 30 | 抽 console/worker 骨架片段 |
| generalFrontend↔generalProject | frontend J=0.6（交集 18） | 合并或抽公共片段 |
| angular/vue/react Only | 两两交集 9-12 | 抽纯前端骨架片段 |
| doc-directory-api↔doc-directory | J=0.65（交集 11） | 合并 |
| dotnet-core-single↔dotnet-layered | backend 交集 29 | 谨慎：分层语义差异大，先逐行 diff |

约束：每家族一批、逐行 diff 后抽片段、升版刷基线；结构性重复合并不改产物语义，出现语义取舍时停下确认。

## 轨道 B 待用户输入

- 目标项目 `.ai-rule-feedback.md` 内容（冗余证据通道）
- 消费规则的模型清单（退役前提是模型能力基线）
