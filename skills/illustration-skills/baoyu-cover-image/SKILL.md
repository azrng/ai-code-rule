---
name: baoyu-cover-image
description: "为文章、公众号或小红书设计单张封面、首图和缩略图，生成画面或封面提示词。正文配图、漫画内页和网页组件不触发。"
license: MIT
---

# 封面设计

- 从定稿提取主题、读者和唯一视觉焦点。复用已定标题、品牌与参考图。没有明确尺寸时先按发布位置和项目已有规格选比例，标明假设。多端裁切时给核心主体和文字留出共同安全区。
- 按 [构图类型](references/types.md) 和 [自动选择](references/auto-selection.md) 选构图。观点用隐喻，故事用场景，产品用主体特写。按 [兼容表](references/compatibility.md) 核对配色与表现手法，组合示例见 [风格预设](references/style-presets.md)。
- 从 references/palettes/ 与 references/renderings/ 各取相关的一份。按需查 [视觉元素](references/visual-elements.md)、[文字](references/dimensions/text.md)、[字体](references/dimensions/font.md) 和 [情绪](references/dimensions/mood.md)。主标题已确定时逐字保留，无字封面不加装饰性字样。
- 用 [构图提示词](references/base-prompt.md) 描述主体、背景、对比度、裁切范围和标题区。示例中的人物简化与左右布局随项目调整。中文标题需可编辑时将底图和字层分开，避免重复出字。水印仅按需求添加。
- 按请求交付提示词或用可用绘图工具生成。检查缩略图焦点、窄屏裁切、字形和图文是否一致。只有实际生成并检查后才报告成图路径。局部改图时保留未要求变更的区域。
