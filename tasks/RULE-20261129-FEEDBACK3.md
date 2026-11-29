# RULE-20261129-FEEDBACK3 规则效果反馈承接批（规则批 10 条）

## 起因

用户整文件粘贴目标项目 `.ai-rule-feedback.md` 共 24 条（两段混贴）。对照 `tasks/` 近期批次与 `git log` 识别出 8 条历史已承接条目（目标项目回执后未删除），新条目 16 条；经逐条判定清单交用户确认，拍板「只落规则批，技能批另起」。规则批 10 条本批全采纳落片，升 3.28.0 → 3.29.0。

## 历史已承接条目（回执可删清单一）

| 条目 | 批次与落点 |
| --- | --- |
| [2026-11-24] -U0 筛块落点偏移（T109） | 3.22.0（RULE-20261125-FEEDBACK #5） |
| [2026-11-25] 置 DONE 自检不覆盖界面文案（T095→T110） | 3.22.0 #6 + 3.26.0「界面文案克制」 |
| [2026-11-27] 空库基线引导（T057） | 3.28.0（RULE-20261129-FEEDBACK2 #3） |
| [2026-11-28] gitStatus 开场快照 | 3.28.0 #4 |
| [2026-11-28] xUnit + Moq 冲突 | 3.28.0 #5（9 处软化 + E2E 直调替代路径） |
| [2026-11-28] TASK.md 表头命名冲突 | 3.28.0 #6（存量表头豁免） |
| [2026-11-09] 模板导入未比对仓库现实 | 7c2d8f1（11-09 九条批，collaboration「重复问题回顾」两条） |
| [2026-11-04] / [2026-11-14] / [2026-11-28] 有用类 | 按口径只聚合不立任务 |

## 逐条判定与变更（规则批）

### #1 [2026-11-27] 交接验证范围缺「来源与原因」→ 采纳
- 变更：collaboration「交接上下文落点」——验证范围的任何限制（不跑某类测试、免走查、原型不同步）必须写明来源（用户拍板 / 会话自定）、原因与解除条件；未写明来源的接手方不照字面执行，按缺口处理（先确认或补验）。

### #2 [2026-11-27] artifacts 走查 publish 归类不清 → 采纳
- 变更：collaboration「任务收尾清理」——「发布产物与回滚窗口类」仅指正式交付与发布回滚产物；`artifacts/**` 下构建、publish（含走查用 Debug publish）、测试与运行目录一律可再生临时产物；按会话 / 哈希新建目录的工具（ui-e2e 等）运行前先清同用途旧哈希目录。

### #3 [2026-11-27] 「只移表不淘汰」常态并行下永不滚动 → 采纳（冲突）
- 变更：collaboration「任务收尾与滚动一致性」——推迟仅限一次，表仍超限下次任何会话收尾必须执行淘汰；前会话遗留在「当前任务」表的 DONE 行由收尾会话归位移入最近完成表（仅状态错放归位，不改写内容，不算代改他人行）。

### #4 [2026-11-27] 刚收口任务小额后续强制新开编号 → 采纳
- 变更：同上条——父任务行仍在最近完成表内且收尾提交未推送（或同日）时，登记遗留项的小额后续在父任务行更新「最近更新」并解锁档案只读补记，不新开任务号、不触发滚动；出表、已推送且跨日或超小额范围按新任务。「移入最近完成表即转只读」补豁免括注。

### #5 [2026-11-29] doc status 存量取值 + 触发面不可复核 → 采纳
- 变更：doc-directory.md / doc-directory-api.md——存量历史取值（`confirmed`）视同 `approved`，下次内容变更改 `in-review` 走既有流程，不单独迁移。doc-update-core.md——是否命中用可复核动作判定：比对改动是否新增 / 修改对外接口路由（HTTP 路由、实时事件）、对外枚举、实体或 DTO 字段、配置项，命中即同步对应 REQ / DES / 契约文档。

### #6 [2026-11-27] 契约 superseded 存量追溯歧义 → 采纳
- 变更：contract-lifecycle.md——存量已落地旧契约遇到时复核后按「落地即转」条补转 `superseded`，不强制一次性追溯。目标项目侧已自行按①处理 CON-005，条款补口径封其余项目歧义。

### #7 [2026-11-15] scoped 捆包链接无入口检查 → 采纳
- 变更：blazor-scoped-css.md——涉及 `.razor.css` 先确认宿主引用 `{程序集}.styles.css` 捆包链接，缺失时 scoped 样式整体不加载且无编译报错，构建通过与仅断言 `Class` 的组件测试不能证明样式生效。

### #8 [2026-11-15] DotNetEnv 向上搜索击穿 artifacts 隔离 → 采纳（片段侧）
- 变更：dotnet-layered backend-AGENTS.md DotNetEnv 条——走查 / 独立实例目录先放本地 `.env`（哪怕只有注释行）阻断 `TraversePath` 向上搜索。技能侧（browser-walkthrough）一句随技能批。

### #9 [2026-11-14] bUnit 反射直调不触发重渲染 → 采纳
- 变更：dotnetBlazor / dotnetBlazorWebApp ui-AGENTS.md——bUnit 反射直调私有 / 异步方法不经事件管线，断言 `Markup` 前显式触发 `StateHasChanged`（`InvokeAsync` 包裹）或改走真实 DOM 事件；服务链对但 Markup 旧帧先查这条。run-tests / test-anti-patterns 技能范围均不覆盖、建新技能过重，落规则。

### #10 [2026-11-29] frontend 栈声明与仓库现实相反 → 部分采纳
- 变更：design-system-usage.md 技术选择原则——冲突按「用户显式指令 > 仓库现存实现 > 规则基线声明」裁决；栈级更换经用户拍板后同批修订规则技术栈声明与 `design-system.yaml` 的 `meta.tech_stack`（两处同一答案，只改其一必留矛盾）。
- 不随本批：`--check` 增加「frontend-AGENTS 技术栈声明与 design-system.yaml `meta.tech_stack` 互验」属生成器增强，建议单独立项。
- 回执附注：该项目根因是组合选错（reactLinkdotNet vs 实际 Vue 栈），应按拍板结果用正确组合重新生成，而非只靠裁决句兜底。

### 不改条款
- [2026-11-27] PowerShell `git commit -F -` 违反：条款已写明正确路径且禁 stdin，反馈自述仅留违反记录。

## 承接流程自身修订（随本批）

doc/规则效果反馈承接.md 两点：① 收集——粘贴内容混有已处理条目时先识别不重复立项，回执列全量可删清单；② 登记——逐条判定清单先交用户确认后才落片。

## 技能批待启（另批，升版随发版）

1. browser-walkthrough SKILL.md：「截图采集」小节（长页禁 fullPage:true、加高视口单帧 / 分段滚动、md5 查重防陈旧帧、样式修复先 `fetch(cache:'reload')`）+「IAB 交互失效降级链」小节（curl 携 jar 走服务端流程含中文 GBK 坑 → bUnit 导出真实 markup + 运行实例 CSS + 本地静态服务 + IAB 截图 + 图像模型复核）+ 独立实例隔离节补 .env 挡板一句。
2. mudblazor 技能：ChipSet 单选绑 SelectedValue/SelectedValueChanged（MUD0002）、MudDialog 无 CloseButton 参数走 DialogOptions、MudTimelineItem.DotStyle 过时（CS0618）改 DotClass、Validation 方法组需显式委托类型（CS8974）、MudChart YAxisTicks 默认 20 压扁计数类数据；落地前对照 v9 源码核对。
3. azrng-efcore 技能：providers.md 新增「Blazor Server 适配」（电路级 Scoped DbContext 单例语义、"A second operation was started" 症状、IDbContextFactory / 独立 Scope 模式）；postgres-time-pitfall.md 时间列默认口径——非用户显式指定全部 `timestamp without time zone` 三层一致（含手写迁移列），timestamptz 仅用户显式指定允许，legacy 开关维持 ❌ 反模式定位、其坑只作禁用证据（用户已纠正：不做「legacy 适配」小节）；另承接 [2026-11-29] 新反馈一条——补「扩展方法 API 速查」小节：`ToUnspecifiedDateTime`（Azrng.Core.Extension.DateTimeExtension，SpecifyKind 保留刻度不做时区换算）、`IsUnTimeZoneDateTime`（Azrng.EFCore.Extensions.PropertyBuilderExtensions，`IsUnTimeZoneDateTime<T>(this PropertyBuilder<T>, bool isPgsql = true)`，无参默认 true 无条件生效不查 `EfCoreGlobalConfig.DbType`，与基类显式 bool 的路径条件行为区分）、与场景 2 `SetColumnType` 批量循环的等价关系及适用差异（模型级 IMutableProperty vs PropertyBuilder）。

## 例行收口

- manifest `vars.version` 3.28.0 → 3.29.0（`vars.last_updated` 已为 2026-11-29 不变）。
- 档案轮换：删上一批 tasks/RULE-20261129-FEEDBACK2.md；其遗留项整备至 tasks/RULE-20261129-TESTFRAG.md，回执要点并入本文件。

## 验证

- `UPDATE_EMIT_BASELINE=1 dotnet test --filter EmitBaseline` 刷基线（版本戳轮换 + 本批内容哈希随动），`dotnet test` 全绿。
- `--check` 40 兼容样例、组件问答校验、内置技能校验通过。
- emit 全量至 `D:\temp\skillsOutput`：旧文本残留 0，新内容落点核对齐全。
- 产物审查发现并当场补齐两处传导缺口：① #10 裁决句原落 `design-system-usage.md` 仅传导 4 组合（含原始反馈项目类型 reactLinkdotNet 在内的多数组合不走该文件）——重构：`design-system-usage.md` 对齐 element-plus / ng-zorro 变体结构（bullets + include tech-choice），裁决句统一并入 `shared/application/tech-choice.md`（54 处 include，全组合传导）；② #5 可复核动作判定句原落 `doc-update-core.md` 仅传导 33 组合——补 `doc-update-desktop.md`（electron / electron-dotnet / tauri 骨架，桌面语义：IPC channel / Command / 推送事件）与 `dotnet-nuget-library/doc-AGENTS.md` 内联节（包语义：公开 API 接口 / DTO / Options / 扩展方法签名）。
- 确认不传导（维度 absent，合理）：`dotnet-nuget-library` 不含 doc status 存量体系（无 `confirmed`/`approved` 字段口径）与契约生命周期（该形态明确「不维护 CON- 契约草案库」），故「视同 `approved`」「落地即转」两句不达该组合属预期。

## 回执要点

目标项目 A（T 系列任务，3.8.0 规则族为旧轨道）：8 条历史条目见上表，随对应版本升级即含；本批 10 条随 3.29.0 发布生效，`--upgrade`（或重新生成）后删除 `.ai-rule-feedback.md` 中本批 + 历史已处理条目（上表 + 本文件「逐条判定」共 14 条日期主题一一对应）。
