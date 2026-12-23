# RULE-20261223-AWAUI-SKILL AwAUI 桌面技能批（awaui 技能）

2026-12-23 承接用户在 DbTools 项目（AwAUI 分支实战工程）的委托：结合该会话的完整工程实践记忆与 AwAUI 上游源码，为 ai-code-rule 仓库新增 awaui 技能。技能格式与质量对齐 avalonia 技能基准。版本 3.38.12 → 3.38.13；emit 基线随版本升全量轮换（版本戳传导，与历次版本批口径一致）。

## 核对到的事实

- AwAUI 版本锚点：`Directory.Build.props:10` `<Version>0.3.9</Version>`；TFM net10.0/net11.0；全库 IsAotCompatible/IsTrimmable；上游 `github.com/AwAUI/AwAUI`。
- 技能事实全部按上游 0.3.9 本地源码逐项核实（路径:行号写入 references）：Component.cs（Build:156 / GlobalStyleSheet:200 / Root:208 / Platform:214 / OnMount:159 / OnUnmount:162）、Reactive/State.cs（State/Computed）、BuiltIns.cs 节点清单、fluent.css token 与 :focus-visible 名单（:215）、Buttons.cs Apply aw-button（:36）、TextBox.cs（:43-49）、ItemsRepeater.cs（:72-88）、StorageProvider.cs（:100/117/124/150/157）、Win32StorageProvider.cs OpenFolderAsync（:71，FOS_PICKFOLDERS :36——修正 session 记忆中「Win32 缺目录选择器」的过期结论）、InputManager.cs PreviewKeyDown（:102）、Events.cs KeyEvent.Key（:176）、Disclosures.cs DialogHost（:190）、Window.cs ExtendClientArea（:21/139/240）。
- 官方范式核对：samples/PureCSharpTodo（TodoStore 细粒度 State + Provide/Use + Computed）为 canonical；实战工程的单 Rev 粗粒度计数器作为大页面变体收录并注明取舍。
- 实战经验锚点（DbTools AwAUI 分支实测）：非虚拟化大列表撑爆 flex 致整页空白、ItemsRepeater 需内联 Style 覆盖主题 max-height、CS0029（lambda 参数 `_` 遮蔽弃元）、TextBox 重建按 DefaultText 重置、PrintWindow(PW_RENDERFULL_CONTENT=2) 无鼠标截图、PostMessage 注入 Esc 验证弹框、--smoke 无窗口真链路冒烟。
- 登记面口径：dotnet-skills 同组技能（dotnet-library / avalonia）均不登记 skills/README.md——中途误登记过一条，按先例回滚；wizard frontend 选项亦不新增（技能无 when 恒不预选，仅分组展示，同 bootstrap-blazor 先例）。

## 变更清单

1. 新增 `skills/dotnet-skills/awaui/SKILL.md`（description 590 字符含 Keywords）+ `references/` 9 个主题文件（导航表与目录一一对应）。
2. manifest：`skills` 节点登记 `{ "id": "awaui", "group": ".NET 桌面" }`（无 when，仅分组）；`vars.version` 3.38.12 → 3.38.13、`last_updated` 2026-12-23。
3. `doc/技能变更日志.md` 新增 `## awaui` 小节（首版条目，独立编写非上游导入）。
4. `tasks/RULE-20261223-AWAUI-SKILL.md`（本文件）+ `TASK.md` 最近完成表加行，删最早两条（FEEDBACK7 / DEPLOY）凑齐 8 行。
5. 未动：skills/README.md、doc/skillsSource.md、fragments 规则正文、wizard 维度选项。

## 验证记录

- `dotnet run --project app/RuleAssembler -- --check`：55 个兼容样例全部通过；内置技能校验 60 个（59 → 60），分组与推荐登记齐全（目录发现与登记两侧一致）。
- SKILL.md description 590 字符 ≤ 1024；references 导航表 ↔ 目录 9 文件一致。
- emit 基线随版本升刷新：changed 318 / added 0 / removed 0，恰为版本戳轮换口径（与 LIBRARY-SKILL / COMIC-SKILLS 批一致）；`dotnet test --filter EmitBaseline` 通过。

## 例行收口

- 本批为用户主动设计需求（跨项目委托），非目标项目反馈承接，无回执。
- 风险：技能中的 AwAUI API 以 0.3.9 为准，升级后需按 SKILL「上游源码按需查证」重核行号；实战经验来自单一消费工程，覆盖面未经第二项目验证。
