# RULE-20261206-FEEDBACK4 规则效果反馈承接批

承接日期：2026-12-06；基线版本 3.31.1 → 3.32.0。来源：目标项目 `.ai-rule-feedback.md` 回传 3 条（均为新条目，无历史承接）+ 维护者追加的镜像架构口径问题 1 条。逐条判定经用户确认后落片，回执后目标项目可删除对应条目。

## 逐条判定

### 1. [2026-12-05] 容器化任务未先读 infra-AGENTS 致做后端独立容器 —— 采纳（触发面补强；违反本体属执行问题）

- 原始场景：用户要求「搞一个 Dockerfile 然后启动」，AI 据 README / AGENTS 与代码产出「后端单独镜像 + 前端 vite dev」两段式方案，未读 `infra-AGENTS.md`，违反合并单容器装配规则。
- 证据：产物根 `AGENTS.md` 子规则索引已有 infra 行（何时阅读 =「涉及部署、容器化、环境变量或交付链路时」），`infra-AGENTS.md`「适用范围」触发场景已含 Docker、启动方式——规则本体覆盖；缺口在索引行只有抽象类目，且「最小充分上下文」把单文件任务导向少读规则。
- 落地：`fragments/root/AGENTS.md`「子规则索引」节新增一条行级触发（`<!-- if-feature: infra -->`）：新增或修改 `Dockerfile`、`docker-compose.yml`、启动脚本或运行端口 → 出方案前先读基础设施子规则，仓库现状与规则不一致时先说明再定；明确此类任务涉及发布链路，不属于低风险单点改动。
- 影响面：51 个样例的根 `AGENTS.md`（同一行插入）；dotnetConsole / flutterMobile / staticHtml 无基础设施子规则，不落地。行放在「子规则索引」节，不占固定行为规则段预算（RootBudgetTests 最大值仍为 28 / 48，UniversalConstraintTests 模板 bullet 数不变）。
- 反向语义：根「最小充分上下文」首条（简单问题只读命中子规则）由新行显式排除；开发阶段可跳过阶段 0 的「配置、环境变量、部署脚本调整」只豁免需求与设计文档，不豁免读子规则；collaboration「免完整澄清流程」管的是澄清提问，不涉及读规则——三处口径一致，无需改写。

### 2. [2026-12-05] 单容器端口与 API 基址注入方式 infra 与 design-system 冲突 —— 采纳

- 原始场景：装配合并单容器时需定容器内 / 宿主端口与生产 API 基址注入方式。
- 证据（3.31.1 产物 `reactLinkdotNet-single-container/infra-AGENTS.md`）：①「默认端口」表写死 8080，下方称 `design-system.yaml` 是端口与 API 基址的唯一事实来源且「两处修改必须同步」，但没写不一致时谁优先；②「单容器装配规则」要求镜像构建阶段注入 `VITE_API_BASE_URL`，与同文件「生产构建后前端请求走同源相对路径」自相矛盾。目标项目已定制 `design-system.yaml`（backend=5273、改用 localStorage 配置基址、不使用环境变量注入），infra 重新生成后仍是基线值，冲突落地。
- 结构性缺口：infra 写死了本应由可定制的 `design-system.yaml` 拥有的取值与注入机制，且只要求「同步」未给裁决方向；`--upgrade` 会把未手改的 infra 恢复成基线值，两处天然漂移。
- 落地（同一模式覆盖 multi / single-container / none 三拓扑与 AI 变体）：
  - 新增共享片段 `shared/infra/ports-source-of-truth.md`，7 处 include：端口与 API 基址的唯一事实来源是 `design-system.yaml`（`default_ports` / `api_base_url`），infra 表值是基线默认值，不一致时以该文件为准并同步修正 infra 与部署配置，不得按 infra 改回基线值；项目未启用设计系统时按 infra 基线值执行。
  - API 基址条款不再写死 `http://localhost:8080`，改为「变量名与取值以 `design-system.yaml` `api_base_url` 为准」，保留基线变量名 `VITE_API_BASE_URL` 作为未启用设计系统时的兜底。
  - 单容器装配规则：容器端口取自 `default_ports.backend`，应用监听、`EXPOSE` 与映射三处一致；镜像构建阶段不注入绝对 API 地址（生产请求走同源相对路径），确需基址配置时方式与取值以 `design-system.yaml` 为准。保留原条款的有效技术事实：构建期变量须在镜像构建阶段传入，运行时环境变量改变不了已构建的前端产物（Vite 官方文档：env 常量在构建期静态替换）。
- 连带修复（Python 6 样例）：react / vue × Python 的 `design-system.yaml` 此前直接复用 .NET 端口段（backend 8080、注释 ASP.NET Core、基址 localhost:8080），而其 infra 表是 FastAPI 8000——基线自身不同步；补「以 yaml 为准」后会把 Python 项目导向错误端口，故同批修正：新增 `arch/reactLinkPython/` 与 `arch/vueLinkPython/` 各 3 个端口段 + 3 个 yaml 壳（head / body include 现有 .NET 片段，产物仅端口段变化），manifest 6 个前端组件的 `designSystemSource` 改指新壳。
- 影响面：21 个 `infra-AGENTS.md`（7 基样例 × 3 拓扑）+ 6 个 `design-system.yaml`；`design-system.yaml` 自身的 `default` 值保持（它就是事实来源），infra 不再出现写死的 localhost:8080。
- 反向语义：全量检索「两处修改必须同步」「统一指向 localhost:8080」「构建阶段注入，不在运行时依赖」，片段与产物残留 0；collaboration「规则族整体升级…具体取值（端口…）冲突…拍板后再落文件」与裁决方向一致（冲突时以 yaml 为准后同步落文件）。

### 3. [2026-12-06] 前端自检清单缺无障碍维度致 33 处控件漏检 —— 采纳

- 原始场景：apple-design 技能全量评审发现 12 个界面共 33 处表单控件无可访问名称（`<Label>` 未配 `htmlFor`、`SelectTrigger` 无 id / aria-label、placeholder 当标签），另有行点击不可键盘达、checkbox / 关闭按钮 / 行内链接按钮命中区不足、JS 动画不响应减少动态效果；既有自检清单（布局 / 间距 / 颜色 / 字体 / 状态）全部漏检。
- 证据：`shared/ui/visual-acceptance.md`「AI 自检清单」无无障碍维度；片段全仓相关条款只有 flutter / maui 触摸目标尺寸与 staticHtml 一句减少动效偏好。
- 落地（均在 shared，24 个界面子规则片段同步）：
  - 自检清单新增「无障碍（代码审查）」：可访问名称（标签与控件显式关联，placeholder 不充当标签）、命中区 ≥ 24×24（WCAG 2.2 SC 2.5.8 AA，含间距例外；移动端按平台触摸目标）、键盘可完成核心操作、动效响应「减少动态效果」。
  - 微小界面改动免截图路径的代码审查由三维改四维（字段增删类任务正是 33 处漏检的高发路径）。
  - `prototype-workflow.md`「覆盖范围」加键盘可操作性。
  - shadcn 配对约定：新增共享片段 `shared/frontend/shadcn-a11y.md`，挂到 `stack-react-tailwind.md` 与 AI 变体「关于 shadcn/ui 的工作方式」两处。
- 事实核对：W3C SC 2.5.8 Target Size (Minimum) 为 Level AA、24×24 CSS px；Radix Label 基于原生 label、靠包裹控件或 `htmlFor` 建立关联。
- 影响面：48 个界面子规则产物（frontend-AGENTS.md 39 + ui-AGENTS.md 9），其中 15 个另含 shadcn 配对行。
- 反向语义：「无 UI 改动的任务跳过」管视觉验收整体，无障碍维随之跳过，口径不变；试验 / POC 模式保留确认门控。

### 4. 镜像架构 x86 / arm 是否进向导 —— 采纳方案 A（规则默认 x86_64）

- 问题：3.31.0 把 companion 项目私仓 arch-tag 的拍板（每处 Dockerfile 配 `Dockerfile.arm64v8`）升为通用基线，覆盖 14 个容器化样例；多数项目只部署 x86_64，强制双文件是净负担。
- 方案对比：A 规则层默认 x86_64、arm64 按需——改 1 个共享片段，无 manifest / 引擎 / 样例增长；B wizard 新增 `image-arch` 维度——约 +10 组件、+10 样例（54 → 64）、约束与问答 / 配方测试，相当于再做一个部署拓扑批次。
- 判定：架构选择不改变其他规则内容，只差 3 行文本，为它翻倍组件与样例不划算；A 已满足「多数项目只要 x86」，日后确需显式选择再加 B 不冲突（维度空间可扩展）。
- 落地：`shared/infra/docker-multi-arch.md` 改为「目标架构」：默认只面向 x86_64（amd64），单 `Dockerfile`；部署目标含 arm64（用户明确提出或仓库已有兄弟文件）才配 `Dockerfile.arm64v8`，双文件一致性与同步修改条款保留；验证口径不变。
- 备注：`doc/部署拓扑对比.html` 的 arm64 行是 companion 项目的决策记录，不是规则来源，保持原样。公共基础镜像为多架构清单时也可用单 Dockerfile + buildx `--platform linux/amd64,linux/arm64`（Docker 官方文档），本批未写入规则。

## 验证记录

- `--check`：54 兼容样例全部通过；组件问答决策树 54 样例可达且无歧义；内置技能 52 个登记校验通过。
- 全量测试：299 通过 0 失败（含 EmitBaseline、RootBudget、UniversalConstraint、FeatureToggle「if-feature 标记不残留」、DesignSystemYaml 全样例 yaml 解析）。
- emit 基线：已刷新，526 条；changed 322 = 版本戳产物集 316 + Python 6 个 `design-system.yaml`；added 0 / removed 0。
- emit 归一化差异（去版本戳，对比 3.31.1 产物）：126 个产物，全部落在预期面——AGENTS.md 51（同一行插入）、infra-AGENTS.md 21、frontend-AGENTS.md 39 + ui-AGENTS.md 9、design-system.yaml 6；backend / doc / collaboration / 指针文件 0 变化。逐项计数：目标架构 14、端口裁决 21、单容器相对路径装配 7、无障碍维 48、shadcn 配对 15、Python 端口 6；旧标题「多架构镜像」与旧写死 URL 残留 0。
- `--audit`：3.32.0，0 项发现。

## 回执口径

处理结果随 3.32.0 发布生效；目标项目 `--upgrade`（或重新生成）后获得新条款，`.ai-rule-feedback.md` 对应 3 条可删除。注意两点：① 本地手改过的 `infra-AGENTS.md` 默认保留旧版，需 `--force` 或手工合并；② 已定制的 `design-system.yaml` 不会被覆盖，条目 2 的生产基址口径需自行在该文件 `api_base_url.rule` 写明「生产走同源相对路径」。

补充（RULE-20261206-FEEDBACK5）：3.32.0 未单独发布，本批条款随 3.33.0 一并生效。

## 例行收口

- TASK.md 最近完成表按规则滚动到 5 条：淘汰 RULE-20261120-DSYAML、RULE-20261120-WORKER、RULE-20261125-FEEDBACK 三行并删除对应档案（结论已在各自提交 9eb46ac / 42049c6 / ef6a2de 与规则正文）。
- DEPLOY-T2 目标版本顺延为 3.32.0 → 3.33.0（`tasks/RULE-20261204-DEPLOY.md` 待启动节同步）。
