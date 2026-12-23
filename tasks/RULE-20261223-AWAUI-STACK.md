# RULE-20261223-AWAUI-STACK AwAUI 桌面技术栈组合批（awauiExe）

2026-12-23 承接用户委托：为 ai-code-rule 生成器新增 AwAUI 作为可选桌面技术栈（用户口述「后端再增加一种方法，好像也是跨平台的」，经确认为「桌面技术栈组合」，走 winformsExe 先例 78f2046 + 951d567）。版本 3.38.13 → 3.38.14（3.39.0 已被 RULE-20261204-DEPLOY-T2 预留）；emit 基线随版本升全量轮换 + awauiExe 新增 10 产物。

## 核对到的事实

- AwAUI 本体（本地 `D:\SourceCode\dotnetui\AwAUI`，上游 `github.com/AwAUI/AwAUI`）：纯 C# 自绘跨平台桌面 UI 框架，MIT，版本 0.3.9（`Directory.Build.props`），TFM net10.0/net11.0；无 XAML、无 XAML 绑定体系——界面 = C# 组件节点树（`Component.Build()` 返回 `Node` 树）+ 标准 CSS（Flexbox/Grid），可选 `.awaui` 标记须另引 `AwAUI.Markup`；状态 = 信号 `State<T>`/`Computed<T>`（写 `.Value` 触发重渲染）+ `Use<T>()` 跨组件共享 store，`AwAUI.Mvvm` 可选；主题 `AwAUI.Themes.Fluent`（token `var(--aw-*)` 命名空间）；NuGet 引用形态 = 元包 `AwAUI.Desktop.App`（按 RID 裁剪单平台，支持 NativeAOT/裁剪）。
- 窗口后端（Win32/AppKit/X11/Wayland）与渲染（软渲染兜底 + 自研 RHI）全自研、三平台一等公民（Linux 有 Docker 冒烟与 AT-SPI 无障碍测试）；0.x 快速演进期（0.3.7/8/9 同日发布），版本敏感 API 需回上游源码核实。
- 上批 3.38.13 已新增 awaui 技能（SKILL.md + references 9 篇），manifest 登记「无 when 仅分组」——当时明确不动 wizard 选项；本批组合落地后登记口径升级为 `when: { "frontend": "awaui" }`（与 avalonia / wpf 技能同款），技能内容本批未改动。
- 桌面族现状：avaloniaExe / wpfExe / winformsExe / dotnetConsole 四组合，全部 form=desktop + backend=none + shell=none，约束钳制（when frontend=X → require desktop/none/none）；doc 骨架复用 `shared/skeletons/desktop-xaml/doc-AGENTS.md`（内容全为 shared include，无 XAML 字样，对无 XAML 的 AwAUI 同样适用）。
- 计数基线核对：constraints 实际 39 条而 README 写「当前 33 条」已漂移（历次批未同步），本批顺手修正为真实值 40；样例计数守卫 55 → 56 共 4 处测试文件。

## 变更清单

1. `fragments/manifest.json`：① `wizard.options.frontend` 加 `awaui`（label「AwAUI」，desc「AwAUI 纯 C# 自绘跨平台桌面」，插在 winforms 之后）；② `components` 加 `awauiExe`（kind=form、family=desktop、when 全 8 维锚定、root 按桌面族适配文案、files 四条同 winformsExe 形态、designSystemSource 指 arch/awauiExe/design-system.yaml）；③ `constraints` 加 `when frontend=awaui → require form=desktop + shell=none + backend=none`；④ `compatibilityCases` 加 awauiExe 样例（family desktop）；⑤ skills 节点 awaui 行补 `when: { "frontend": "awaui" }`；⑥ `vars.version` 3.38.13 → 3.38.14。
2. 新增 `fragments/arch/awauiExe/`：ui-AGENTS.md（技术栈锚点无 XAML/CSS/信号、版本敏感 API 查证 0.x 纪律、内置控件库选型与禁止互套、`var(--aw-*)` token 纪律、组件/状态与重建/虚拟化/事件/导航对话框/平台服务/主题规则、阶段 1 沉淀型真栈原型）、application-AGENTS.md（Store 承担传统 ViewModel 职责、`组件→Store→Service→Repository→Model` 分层边界与目录职责映射自带小节——stack-mvvm/viewmodel-rules 两个 CommunityToolkit 专属 include 不适用）、infrastructure-AGENTS.md（同 avalonia 骨架，发布节补按 RID 裁剪与 NativeAOT 口径）、design-system.yaml（AwAUI 桌面端基线，tech_stack 以 state 字段替换 mvvm/messaging，semantic 以 `var(--aw-*)` CSS 自定义属性承载，mvvm 节改 state 节，testing.view 改无头冒烟）。规则不点名 awaui 技能（存量纪律），how-to 细节留在技能层。
3. `app/RuleAssembler/Detection/ProjectDetector.cs`：`DotnetProjectKind` 加 `AwauiDesktop`；`ClassifyDotnetProject` 按 csproj 含 `AwAUI` 判定（排在 Avalonia 之后、ElectronNET 之前）；`CollectEvidence` 发放 form=desktop + frontend=awaui 证据；`uiFormDefined` 守卫清单加入该类型。
4. 测试：`ProjectDetectorTests` 加 `Detect_AwauiProject_RecommendsAwauiExe`（net10.0 + PackageReference AwAUI.Desktop.App）；样例计数守卫 55→56（EmitBaselineTests / ComboRegressionTests / RootConsistencyValidatorTests / UnitTest1 共 4 处）；`SkillCatalogTests` 加 `awaui_组合预选awaui技能且其他桌面组合不预选`（awaui 与 avalonia 互不串预选）。
5. `app/RuleAssembler/README.md`：约束计数「当前 33 条」→「当前 40 条」（顺手修正漂移，实际原值 39）、「全部 39 个组合已组件化」→「全部 40 个」。
6. `doc/技能变更日志.md` awaui 小节补登记口径变更条目；`tasks/RULE-20261223-AWAUI-STACK.md`（本文件）+ `TASK.md` 最近完成表加行。

## 验证记录

- `dotnet test`：379 个测试全绿（原 377 + 检测器新测试 + 技能预选新测试；EmitBaseline 先以 UPDATE_EMIT_BASELINE=1 刷新后复跑绿）。
- `dotnet run --project app/RuleAssembler -- --check`：56 个兼容样例全部通过（awauiExe 默认 10 文件、全部能力开关组合校验过）；组件问答校验通过（全部交互路径可解析、56 样例可达且无歧义）；内置技能校验 60 个齐全。
- emit 基线 diff 审查：318 条 changed（版本戳轮换，与历次版本批口径一致）+ awauiExe 新增 10 条（AGENTS/CLAUDE/GEMINI/GROK/collaboration/ui/application/infrastructure/doc/design-system.yaml），removed 0。
- `--emit D:/temp/awauiEmit` 产物抽查：根 AGENTS.md front matter 版本 3.38.14、子规则索引四行齐（doc 行含 design-system 变体）、PowerShell `&&` 禁令在、按需阅读含 design-system 步；ui-AGENTS.md 无残留 include / if-feature / 槽位标记，Store 分层与 `var(--aw-*)` 口径在。
- 风险备注：AwAUI 上游 0.x 快速演进，规则层已用「版本以仓库引用为准 + 不主动升级 + 版本敏感 API 查证」条款对冲；`Platform.*` / `IsSupported` / ItemsRepeater / `--headless/--smoke` 等锚点均经上游源码或 awaui 技能核实事实转写为强制约束，未实测本批新组合的端到端真实项目（现有 DbTools 实战工程在后续反馈承接中验证）。
