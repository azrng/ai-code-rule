# RULE-20261129-SKILLS3 技能效果反馈承接批（技能侧）

## 起因

RULE-20261129-FEEDBACK3 规则批（3.29.0，14f7eca）拍板「只落规则批，技能批另起」。本批承接粘贴反馈 24 条口径中的技能侧内容 + [2026-11-29] azrng API 速查新反馈一条，共 4 个技能 8 个文件，升 3.29.0 → 3.30.0。

## 变更明细

### 1. azrng-efcore（3 文件）
- SKILL.md description：补 Blazor Server 命中词（circuit-scoped、second operation、电路、IDbContextFactory）。
- providers.md 新增「Blazor Server 适配」：`AddEntityFramework` 注册的 DbContext 是 Scoped，Blazor Server 下电路存活期间同一实例长期复用（非请求级）；症状 `A second operation was started on this context instance...`；处置 = `IServiceScopeFactory.CreateScope()` 独立 Scope + `AsNoTracking`；注册清单不含 `IDbContextFactory<TDbContext>`，需 factory 模式自行注册并复刻无时区配置。
- postgres-time-pitfall.md：
  - 顶部默认口径句：非用户显式指定时间列一律 `timestamp without time zone` 三层一致（含手写迁移列），`timestamptz` 仅用户显式指定允许（用户已纠正：legacy 开关维持 ❌ 反模式定位，不做「legacy 适配」小节）。
  - 新增「扩展方法 API 速查」（2026-11-29 锁定版本反射核实）：`ToUnspecifiedDateTime()`（Azrng.Core.Extension.DateTimeExtension，SpecifyKind(Unspecified) 刻度不变不做时区换算，存量赋值点可安全批量改写）；`IsUnTimeZoneDateTime<T>(this PropertyBuilder<T>, bool isPgsql = true)`（Azrng.EFCore.Extensions.PropertyBuilderExtensions，true→SetColumnType 无时区、false→no-op）；**无参默认 true 无条件生效、不查 `EfCoreGlobalConfig.DbType`**，与基类显式 bool 路径条件行为区分；与场景 2 `SetColumnType` 批量循环等价关系与适用差异（模型级 IMutableProperty vs PropertyBuilder）。
  - 场景 2 注释精化：`SetColumnType` 批量只能模型级 IMutableProperty，单属性等价 `IsUnTimeZoneDateTime()`。

### 1a. azrng-efcore 补遗（同批追加，两条新反馈）

用户复核「是否已处理」发现的漏项（[2026-11-29] 两条，首条 API 速查已随本批落，另两条未落）：

- **EF 表达式树内禁用 `ToUnspecifiedDateTime()`**：三层一致性要求补第 4 点——查询 lambda 内调用 Npgsql 抛 could not be translated（裸 `UtcNow` 反而可翻译），表达式树内用时间先查询外取局部变量；SQLite 单测验证不到（provider 翻译路径不同），仅真 PG E2E 复现（目标项目 6 处提升局部变量经 companion_e2e 回归通过）。API 速查表 `ToUnspecifiedDateTime` 行、反模式节、SKILL.md 高频陷阱三层列表各补指针/条目。
- **墙钟约定选型**：postgres-time-pitfall.md 新增小节——UTC 墙钟（`UtcNow`：部署时区免疫、多时区用户友好，UI 须按用户时区换算）vs 服务器本地墙钟（`Now`：DB 直查即所见、UI 零换算，押全部部署环境 TZ 一致且无夏令时，Docker 默认 UTC 须强制 `TZ=Asia/Shanghai`）两约定并列 + 互切成本清单（写入点改写、换算出口层重做、UI 硬编码清理、存量数据平移、定时任务语义切换）；不设技能默认，项目级拍板选一种全项目统一；反模式补「混用两种墙钟约定」条。SKILL.md description 补命中词（ToUnspecifiedDateTime、墙钟约定、EF 表达式树、could not be translated）。

### 2. mudblazor（3 文件，v9.11 源码核对）
本地源码 `D:\SourceCode\blazor\mudblazor\MudBlazor`（v9.11.0-166-g2b17a8295，2026-11-10）逐条核对，5 条全部证实，标注「v9.11 源码核对」：
- ChipSet 单选绑 `@bind-SelectedValue` + `SelectedValueChanged`（MudChipSet.razor.cs:249-260）；组件无 `Value` 参数，误用触发 MUD0002（`MudComponentUnknownParametersAnalyzer`，未知参数分析器）。
- MudDialog 无 `CloseButton` 参数；`DialogOptions.CloseButton`（Services/Dialog/DialogOptions.cs:77）+ Provider 级 + Container 回退链（options → GlobalDialogOptions）。
- MudTimelineItem.DotStyle `[Obsolete("Prefer the DotClass property with CSS")]`（CS0618）→ DotClass。
- MudChart `YAxisTicks` 语义修正：**刻度间距**默认 20（DefaultAxisChartOptions.cs:12），非「20 档」；小值域数据（值域 < 20）轴刻度网格稀疏、贴底难辨，按数据域显式设置。
- Validation 直传方法组 CS8974：`MudFormComponent.cs:300 public object? Validation`，方法组→`object?` 转换失败；改 lambda 或显式委托字段。
- 落点：SKILL.md 速览 5 条 + 幻觉表 2 行（ChipSet @bind-Value、MudDialog CloseButton）；components.md ChipSet 单选示例 + bullet；forms-and-validation.md 校验陷阱 CS8974 条 + Dialog 陷阱 CloseButton 条。

### 3. browser-walkthrough（1 文件）
- 新节「截图采集」：长页禁 `fullPage: true`（拼接伪影）→ 加高视口单帧 / 分段滚动多帧；连续操作间截图哈希（md5）比对防旧帧，帧未变视为操作未生效；样式修复复核先 `fetch(..., { cache: 'reload' })` 绕缓存防误判。
- 新节「交互失效降级链」：兜底顺序试尽仍失效时按链降级取证——curl 携 cookie jar 走服务端流程（PowerShell 中文响应 GBK 乱码坑，不因乱码误判接口失败）→ bUnit 导出真实 markup + 运行实例 CSS + 本地静态托管 + 走查浏览器截图 + 图像模型复核；每级证据与失败现象一并记录。
- 「独立实例隔离」补 DotNetEnv 挡板句：`TraversePath()` 向上搜索类应用，实例工作目录先放本地 `.env`（哪怕只含注释行）阻断向上命中开发配置。
- description 同步补关键词。

### 4. onion-architecture（1 文件）
- layer-responsibilities.md DotNetEnv 段（Program.cs 示例后说明段）补走查实例 `.env` 挡板一句，与规则批 dotnet-layered backend-AGENTS.md 条款同口径。

## 例行收口

- manifest `vars.version` 3.29.0 → 3.30.0（`vars.last_updated` 已为 2026-11-29 不变）。
- 档案轮换：删上一批 tasks/RULE-20261129-FEEDBACK3.md，回执要点并入本文件。

## 验证

- `UPDATE_EMIT_BASELINE=1 dotnet test` 全绿：298/298；基线 230 行轮换 = 含版本戳产物数，无技能外内容漂移（技能全量打进 exe 内嵌资源，不进 emit 产物）。
- `--check`：40 兼容样例 + 组件问答校验 + 内置技能校验（53 技能）通过。
- emit 全量至 `D:\temp\skillsOutput`：`3.29.0` 残留 0、`3.30.0` 戳 230 文件。
- mudblazor 5 条对照本地 v9.11 源码逐条证实后才落片（web 核对通道不可用，用户指引本地源码路径；源码根为 `MudBlazor/` 子目录）。

## 回执要点

随 FEEDBACK3 规则批回执合并转发：

- 规则批 10 条（+8 历史已承接）随 3.29.0 生效，见 tasks/RULE-20261129-FEEDBACK3.md（已删，要点并入本文件）与 TASK.md FEEDBACK3 行——`--upgrade` 后删除对应条目。
- 技能批 4 项随 3.30.0 发布生效：`--upgrade` 重放按配方同步（同名技能先删后写）或重新导入；目标项目删除 `.ai-rule-feedback.md` 中对应技能条目（[11-15] DotNetEnv 交互相关、mudblazor 5 条、azrng Blazor Server / 时间列 / API 速查、browser-walkthrough 截图与降级链）。
- FEEDBACK3 回执附注（不随版本消失）：[11-29] frontend 栈冲突条根因是组合选错（reactLinkdotNet vs 实际 Vue 栈），应按拍板用正确组合重新生成，而非只靠裁决句兜底。
