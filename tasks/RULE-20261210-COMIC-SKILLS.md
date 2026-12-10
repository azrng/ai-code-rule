# RULE-20261210-COMIC-SKILLS 漫画技能扩展批

日期：2026-12-10
版本：3.36.1 → 3.37.0
状态：已完成（3.37.0 提交 9ed3319，目录归组 7409348；3.37.2 ce89612 按制作流程收敛；已随 v3.37.4 发布）

## 背景与目标

用户在 `skills/comic-skills/` 放入两个上游技能（`manga-script-master`、`comic-webtoon-scriptwriter`），本意是需要一个**生成漫画故事**的技能（静态图文漫画，明确不做漫剧）。两个素材都不直接可用：

- `manga-script-master`：中文、结构完整，但满篇漫剧向——Seedance 2.0 视频分镜、转场动效、配音 / BGM / 字幕特效、完播率秒数轴。
- `comic-webtoon-scriptwriter`：整篇印尼语，引用不存在的 helper 脚本（`fal_image_generator.py` 等）。

## 变更清单

1. **目录归组**：4 个存量漫画技能 `git mv` 到 `skills/comic-skills/`（与 `dotnet-skills/`、`ui-skills/` 分层口径一致）。发现机制按内嵌资源 `*/SKILL.md` 通用扫描、短 ID 不含目录前缀，ID 与登记不受影响（提交一，独立可二分）。
2. **合并改造**：`manga-script-master` 目录改名为 `comic-story-master` 并整体重写 SKILL.md；`comic-webtoon-scriptwriter` 目录删除（精华融入）。改造口径：
   - 保留（manga-script-master）：四大赛道节奏模型、角色设定卡（视觉锚点 / AI 标签组 / 情绪表情库）、脚本铁律、多角色同框构图、一致性保障策略、质量检查清单框架。
   - 保留（webtoon）：分页节奏（page turn 钩子 → 上滑动力）、景别中英文对照、气泡 25—30 字约束、SFX 拟声词列、留白后期加字约定。
   - 剔除：Seedance 2.0 全部（@图片引用、时间戳分镜、15 秒分段、2000 字限制、视频衔接）、转场/动效、配音 / BGM / 字幕特效、完播率秒数轴、不存在的 helper 脚本。
   - 新增：页轴故事脚本（首图 / 情绪点 / 尾图钩子）、与 `baoyu-comic` 出图技能的衔接约定、小红书发布物料建议。
   - README.md 留上游溯源与「深度改编版本，不能直接覆盖」警示（重新同步上游会覆盖的 COMIC 批风险已在此登记）。
3. **登记与口径**：
   - `fragments/manifest.json` skills 节点登记 `{ id: comic-story-master, group: 漫画创作, when: form=xiaohongshu-comic }`。
   - `fragments/root/comic-AGENTS.md` 分工句：`cognitive-path-comic-content` 知识科普选题与认知路径、`comic-story-master` 故事向创意与连载脚本、`baoyu-comic` 收敛为批量出图与成图质检。
   - `skills/README.md` 漫画创作小节同步分工句。
   - `app/RuleAssembler/Skills/SkillsStore.cs` 注释去掉过时技能计数（49，实际 58），改「全量」。
4. **版本**：占 3.37.0；DEPLOY-T2 目标版本顺延 3.38.0（TASK.md 行 + `tasks/RULE-20261204-DEPLOY.md` 待启动节两处同步，先例同 FEEDBACK7 批三处同步口径，本批档案即第三处记录）。

## 验证

- ComicProjectTests 按短 ID 断言（Contains），新技能登记后漫画形态预选从 4 个变 5 个，断言仍通过；web 形态 DoesNotContain 不受影响。
- 技能计数测试仅断言 `>= 30`，无精确总数依赖。
- root/comic-AGENTS.md 为规则内容变更 → 刷新 emit 基线（漫画样例根产物变更）。
- 全量 dotnet test。
- 技能变更不刷 emit 基线（仅 fragments 变更刷新），本批因根规则分工句变更而刷新。

## 提交

1. `chore(skills): 漫画技能归入 comic-skills/ 分层目录`（纯移动，可二分）
2. `feat(skills): RULE-20261210-COMIC-SKILLS 新增故事向漫画技能 comic-story-master（3.37.0）`

## 回执

无需目标项目回执（本批为主仓技能内容扩展，无规则语义变更外溢；漫画根规则分工句变更随 3.37.0 发布，目标项目 `--upgrade` 重放同步）。已导入漫画技能的目标项目在 3.37.0 发布后按需重新导入 comic-story-master。
