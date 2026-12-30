# AGENTS.md

本仓库维护跨架构的 AI 协作规则与技能，由 `app/RuleAssembler/` 生成并随单文件 exe 分发。

## 修改入口

- 规则只改 `fragments/`。根模板在 `root/`，架构差异在 `arch/<id>/`，公共约束用 `<!-- include: shared/... -->` 复用。不要逐份改生成结果。
- `fragments/manifest.json` 定义组合与技能推荐。维度看 `wizard.steps`，新增技术类型改 `components`、`constraints`、`compatibilityCases`，不恢复旧 profiles。
- 技能只改 `skills/`。目录名即短 ID，分组目录不计。登记 manifest 的 `skills`，改名保留 `replaces`。每个 ID 在[来源清单](doc/技能来源清单.md)登记形成方式、依据与合并前身，未核实不推断作者。同步[技能变更日志](doc/技能变更日志.md)。`skills/README.md` 仅供仓库查阅。
- 改组合、导入、重放、换栈或发布时，先读[生成器维护细则](doc/生成器维护细则.md)对应章节。保护本地修改、排除项和未选工具。已定制的 `design-system.yaml` 不覆盖、不列入清理，相关口径统一在 `shared/ui/design-system-liveness.md`。

## 维护边界

- 通用规则各架构一致。Windows / PowerShell 禁止用 `&&` 链接命令。代码与文档注释统一中文。
- 类、组件、页面和基类保持单一职责。文件持续膨胀、职责混杂或阅读困难时先拆分，避免巨型基类、工具类和服务。
- 收到目标项目的 `.ai-rule-feedback.md` 按[反馈承接](doc/规则效果反馈承接.md)登记、归属、验证并回执。各形态共用 `shared/common/rule-feedback.md`。
- 按[归属清单](doc/规则技能归属处理清单.md)分组处理并回写。项目必需约束在规则中自足，按需步骤放技能。按[退役清单](doc/规则退役清单.md)累计反馈，不凭单次体验删除行为规则。

## 验证与发布

- 修改规则、技能或生成器都要递增 manifest 的 `vars.version`（x.y.z），推送 master 会自动发布，版本须高于已发布最高 tag。
- 运行 `dotnet run --project app/RuleAssembler -- --check` 和相关测试。规则内容变化时先用 `--emit <临时目录>` 审查各样例差异，确认后在 PowerShell 中设置 `$env:UPDATE_EMIT_BASELINE = '1'`，运行 `dotnet test --filter EmitBaseline`，随后清除该环境变量再跑全量测试。随变更提交 `test/RuleAssembler.Tests/emit-baseline.json`，仅改技能或生成器无需刷新。
- 提交标题遵循 Conventional Commits。正文 ≤8 行且 ≤600 字符，只写任务指针、变更要点与真实风险。根因、决策和验证细节记入 `TASK.md`、`tasks/<ID>.md` 或 rulelog。
