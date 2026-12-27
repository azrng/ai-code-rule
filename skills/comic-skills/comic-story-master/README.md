# comic-story-master

漫画编剧共用一个 [技能入口](SKILL.md)，按题材选读[科普](references/knowledge.md)、[故事](references/story.md)或[喜剧](references/comedy.md)。绘制和成图质检由独立的 `baoyu-comic` 处理。

## 上游来源

- 科普部分来自 [cognitive-path-comic-content](https://github.com/xiaogege6697/cognitive-path-comic-content) 0.2.0，保留 [MIT 许可](references/knowledge/LICENSE)、行业模块、示例、模板与评测用例。
- 喜剧部分由本仓库独立编写，原技能名为 `comic-gag-story`。

故事部分基于两个上游技能本地合并改编（去漫剧化）。

- `manga-script-master`：https://github.com/snailzsh/manga-script-master （MIT）
  - 保留：四大赛道节奏模型、角色设定卡（视觉锚点 / AI 标签组 / 情绪表情库）、脚本铁律、多角色同框构图、一致性保障策略、质量检查清单框架。
  - 剔除：Seedance 2.0 视频分镜（@图片引用、时间戳、15 秒分段、2000 字限制）、转场/动效、配音 / BGM / 字幕特效、完播率秒数轴。
- `comic-webtoon-scriptwriter`（来源不详，原文为印尼语）
  - 保留：分页节奏（page turn 钩子）、景别中英文对照、对话气泡 25—30 字约束、SFX 拟声词列、留白后期加字约定。
  - 剔除：不存在的 helper 脚本引用（`fal_image_generator.py` 等）、Midjourney/DALL-E 之外的执行细节。

## 本地改编口径

- 时间轴概念从「秒 / 完播率」系统性替换为「页 / 上滑动力」，适配小红书图文（首图 + 5—8 张正文图）。
- 短篇按项目图数与格数选用节奏模型、引用已有角色资料并按需交付；多页流程与页分配仅作示例，不覆盖项目规格。
- 新增：与项目内出图技能（如 `baoyu-comic`）的衔接约定、小红书发布物料建议（标题 / 首图文案 / 标签）。

重新同步上游时注意：本目录为深度改编版本，不能直接覆盖。
