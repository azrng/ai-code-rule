---
name: baoyu-xhs-images
description: "把已有主题或定稿拆成一组适合小红书滑动阅读的插画卡片，规划各页画面与文案、保持系列一致、按需出图或局部返修。仅写笔记、单张封面、单幅信息图、漫画、诗词与传统色专项组图或把 Markdown 原样排版成 PNG 时不触发。"
license: MIT
---

# 小红书系列插画卡片

先确定读者看完能说清或做到的一件事。读原稿、已确定的封面与项目视觉约定，保留出处、例外与原有立场。只需改平台文案时用已有的 cross-platform-rewrite 或 xiaohongshu-content。沿用漫画、诗词或传统色栏目的既定画面，不套通用卡片重做原稿。

## 拆页

按滑动顺序组织信息。教程可从结果回到关键动作，比较题让同一对象在相同条件下出现两次，经历分享从场景推进到决定。先列每页的任务、可见短句、主体及动作、与前后页的关系。每页多给读者一条信息，合并重复页。按素材与指定页数取舍，不虚构案例、数据或最佳页数。

例如把“搬家时纸箱叠起来看不见箱顶编号”做成三张卡：

| 页 | 读者看到的短句 | 画面与衔接 |
|---|---|---|
| 1 | 三号箱在哪儿？ | 正视一摞无侧标的纸箱，露出顶箱标签，制造找不到编号的具体问题 |
| 2 | 箱子一摞，顶标就被挡住了 | 同一摞箱子拆开，侧上方看到中间箱的数字 3 |
| 3 | 在朝外的一面再写一次 | 回到第一张视角，数字 3 出现在中间箱正面，顶标保留 |

## 统一视觉

1. 项目已有设定优先。需要选择时参照[风格组合](references/style-presets.md)与[兼容表](references/style-layout-matrix.md)，只读选中的 `references/presets/<风格>.md`。例如教程用 [sketch-notes](references/presets/sketch-notes.md)，生活场景用 [warm](references/presets/warm.md)，强对比用 [bold](references/presets/bold.md)。参考中的 `--preset` 等是选择项记号，无需安装命令行。
2. 按[画布](references/elements/canvas.md)选择疏密、清单、对比、流程、思维导图或四象限。全组统一比例、角色、线条和字级，内页可按任务变布局。需要覆盖风格原配色时选 [macaron](references/palettes/macaron.md)、[warm](references/palettes/warm.md) 或 [neon](references/palettes/neon.md)。指定色值优先。配色名、内部编号和绘图指令不印在图上。
3. 每页提示词都要独立可用。写清共同视觉约定、人物特征、局部构图、朝向、阅读顺序、逐字文案、留白与不应出现的元素。区分用户授权的角色参考、风格参考和色板。支持参考图时可用首张合格样图维持后续一致性，不能传图时复述关键特征。按需查[字体](references/elements/typography.md)、[装饰](references/elements/decorations.md)和[质感](references/elements/image-effects.md)。

## 出图与复核

- 只要拆页或提示词时交到该步。需要出图时使用当前可用的绘图能力，先核对首张再继续。没有工具时说明交付范围，不伪造图片或路径。
- 长段中文、精确数字、代码和频繁改字的页面，优先交付可排版的文字。若已安装 xiaohongshu-card-renderer，可将每页文案写成 Markdown，以独占一行的 `---` 明确换页，已有封面时用 `--no-cover`。需要文字后置时底图预留区域，逐字校对后再合成。
- 按顺序看缩略图和原图。核对编号、承诺兑现、角色与器物、单位、错字和裁切。修一页时保留原版本和已通过页面，若改了顺序同时复核相邻页。交付清单只列实际成品，区分待补画和待核验内容。
