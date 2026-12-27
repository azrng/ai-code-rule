---
name: baoyu-infographic
description: "将有依据的材料整理成独立信息图，适用于流程图解、比较矩阵、时间线、结构与知识全景图。普通文章插图、界面设计和数据分析不触发。"
license: MIT
---

# 独立信息图

1. 用 [内容分析](references/analysis-framework.md) 提取一个读者问题。按 [结构模板](references/structured-content-template.md) 列出结论、区块、标签、单位、出处与时间范围。区分原文事实与视觉建议。缺失的数值不要猜，不将相关性画成因果。
2. 从 references/layouts/ 选一种阅读路径。顺序用 linear-progression，双向对比用 binary-comparison，多项对比用 comparison-matrix，构成用 structural-breakdown，层级用 tree-branching，中心与分支用 hub-spoke，循环用 circular-flow。复杂内容先删冗余，仍不可读时分图。
3. 从 references/styles/ 选择样式，例如教学用 hand-drawn-edu、技术拆解用 ikea-manual、强对比用 bold-graphic。只读选中的布局和风格文件，按 [绘制模板](references/base-prompt.md) 填入比例、语言和逐区块内容。系列图保持相同颜色语义和图例。
4. 要求精确数值比例时用可核实的数据绘图方法绘制图表，避免让生成模型估算长度或面积。文字多时优先可编辑字层，保留原文数字与归因。
5. 按需求交付结构稿、提示词或用可用工具出图。对照原稿逐项核验数字、单位、箭头、图例、顺序和小屏可读性。在没有生成或无法检查时说明哪些环节尚未验证。
