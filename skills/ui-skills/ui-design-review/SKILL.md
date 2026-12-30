---
name: ui-design-review
description: "审查及改造现有界面的任务流程、视觉层级、错误恢复、文案与无障碍，按需查配色、字体、交互和图表资料。普通新页面不自动叠加整套审查。"
---
# ui-design-review

## 按问题选资料

已有产品以项目规则、品牌、组件库和已定制的 `design-system.yaml` 为准。新页面已有视觉方向时，仅针对未解决的问题查资料。用户只要求审查时，按影响排序给出位置、证据与修改建议，保留原稿。

- 评审流程、修复边界状态或优化文案时，按[真实任务走查](references/task-review.md)选取场景，区分局部精修与整体改版。
- 改造已有网站或应用时，先读[现有界面改造清单](references/redesign-existing-projects.md)。核对真实任务、状态与视觉层级，定位具体问题后再选针对性改法。
- 需要配色、字体、图表、无障碍或技术栈建议时，用下方索引和搜索脚本查对应资料。候选方案与品牌冲突时保留现有设计约束。
- 不主动重建设计系统，不在使用其他设计技能时重复制定视觉方向。纯 API、数据库、脚本与非视觉性能任务跳过。
- 需要准备可运行原型、展示多种状态或整理验收差异时，参考[原型演示与差异记录](references/prototype-review.md)。

## 从症状选检查项

- 键盘、焦点、触控、响应慢或布局跳动，查[无障碍、交互与性能](references/quick-reference-1-3.md)。
- 层级混乱、文字难读、动效过强、表单、导航或图表问题，查[视觉与组件](references/quick-reference-4-10.md)对应段落。
- 原生或跨平台移动应用，按需查[应用界面](references/professional-ui-rules.md)。平台惯例和团队组件优先于通用示例。
- 要求交付前全面复核时用[交付清单](references/delivery.md)。限定范围的审查只复验相关路径，标明没有实测的部分。

## 查设计资料

只在需要候选值或栈特定资料时读[查询指南](references/search-guide.md)和[命令示例](references/cli-commands-and-workflow.md)。在本技能目录运行，例如 `python scripts/search.py "error summary validation" --domain ux`。使用 Python 3 标准库，无需网络。没有 Python 时直接查相应参考页，不自动安装。

一次检索解决一个问题。项目已定色板时无需重建配色，需要跨页面的设计方向时才使用 `--design-system`。只有用户明确要求保存时才考虑 `--persist`，不要覆盖现有产品资产或新增并行的设计规范。
