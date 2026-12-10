# RULE-20261209-COMIC 小红书漫画创作形态

承接日期：2026-12-09；基线版本 3.35.0 → 3.36.0（首条提交）→ 3.36.1（工作区补遗 + 审查补遗并入）。来源：从现有漫画项目导入漫画规则与技能，新增一种非软件项目形态。本档案记录设计决定、审查结论与验证口径；提交信息只留指针。

## 设计决定

### 1. 独立核心模块，而不是在 `core` 上做条件裁剪

- 决定：wizard 形态新增 `xiaohongshu-comic`，组件声明 `coreModuleId: comic-core`（根模板 `root/comic-AGENTS.md`），不带软件项目的协作流程、编码约束与 `collaboration-AGENTS.md`。
- 理由：软件根规则的阶段流程、TASK.md / rulelog、编码硬约束对漫画项目全是噪声；在 `core` 模板上加条件裁剪会让 54 个存量样例的根模板都背上分支。
- 代价：内核多一个可选字段（schema_version 不升，向后兼容）。`ResolveModuleIds` 与 `RequireRootModule` 由「静默取第一个」改为「多于一个直接报错」。

### 2. 漫画族不挂约束

- 所有非形态组件的 `when` 都带 `form`，漫画形态只有 `form` 一个维度。混入后端 / 前端 / AI 取值时没有任何选中组件表达它，由结构锚定校验拒绝，不需要额外约束（`ComicProjectTests.漫画形态与其他维度混选会被拒绝`）。

### 3. 四个漫画技能按形态预选，分工与优先级写在规则层

- 预选依据「与本次组合强相关」口径。`cognitive-path-comic-content` 与 `baoyu-comic` 触发词重叠、默认策略相反（多页批量出图 + 首次 5 问配置 + 合并 PDF 对 5—8 页逐页串行验收），分工原本只写在不随包发布的 `skills/README.md`，目标项目的 Agent 无从取舍。
- 落点：`root/comic-AGENTS.md`「子规则索引」补两条——分工（认知路径负责选题与认知路径，baoyu-comic 负责分镜及出图，red-alarm 辅助内容审查，prohibited-word 做词库扫描）与优先级（项目已确认的规格、画风与 `comic-AGENTS.md` 优先于技能的默认值和固定步骤；技能首次配置按项目约定与默认值直接写入，不逐项询问）。不在技能里继续打补丁，减少与上游的差异。

### 4. 通用约束测试对漫画族的豁免范围

- 豁免：PowerShell `&&` 禁令、中文注释口径、计划关卡——只对写代码的软件项目有意义。
- 不豁免：规则效果反馈。漫画根规则补同文条款（正文与协作子规则逐行一致，`ComicProjectTests.漫画根规则的反馈条款与协作子规则同文` 比对），`UniversalConstraintTests` 的反馈闭环断言恢复为覆盖全部样例。

## 审查补遗（并入 3.36.1）

1. `baoyu-comic` SKILL.md「Text correction policy」的后期处理限制补例外：本地补丁把上游「禁止任何方式后期叠字」换成允许「留白 + 后期叠字」，但同文件 252 / 254 行仍是上游的禁止口径，而规则的核心手法正是后期叠字。
2. `cognitive-path-comic-content` 剔除 `assets/showcase/` 3 张示例图（5.98MB，仅 README 配图、执行不读）；用户问「压缩还是删除」，结论删除——无损重压只省 3%～13%，有损（JPEG q80）可到 757KB 但仍随 exe 与每个导入目标各带一份，上游 README 保留原图。删除并入首条提交，远端历史不出现这批图片。
3. `xiaohongshu-prohibited-word` 适配命令行 Agent（上游来自 ClawHub，原文按聊天助手的「文件卡片」能力编写），明细见 `doc/技能变更日志.md`「漫画创作技能」。
4. `comic-AGENTS.md` 的「记录」给出落点：提示词与实际传入的参考图 → 提示词文件；质检结果 → `qa-report.md`（沿用技能已有文件名，不新造约定）；素材与发布版本 → 交付说明。「情绪与笑点」改为「情绪与记忆点（搞笑题材为笑点）」，与预选的科普漫画技能主用途对齐。
5. 回放引擎：缺省维度补全只在原样解析失败时进行。问答本就不问这些维度的配方（漫画、通用项目）原样可解析，原先无条件补全会把 7 个无关维度写回配方并报「按缺省值补全」；旧配方（缺规则升版新增维度）的补全与提示行为不变。交互汇总的「（不释放 TASK.md / rulelog / devlog）」改为仅当产物引用 TASK.md 时打印。
6. 经典入口「技术大类」里漫画族从第 1 位移到末尾（与 `general` 同为兜底性质，软件大类保持连续）。
7. 删除 `README.en.md`（用户确认不需要）。
8. 档案同步：仓库 `AGENTS.md` 组合内核口径补 `coreModuleId` / `comic-core`；DEPLOY-T2 目标版本由 3.36.0 顺延为 3.37.0（TASK.md 行、`tasks/RULE-20261204-DEPLOY.md` 待启动节、`tasks/RULE-20261208-FEEDBACK7.md` 追记）。
9. `red-alarm` 读图口径与漫画规则对齐：能读图的运行时先看实际画面，不能读图才退回文字描述并注明「未直接核验画面」；处置建议按创作者发布前自查的口径写。明细见 `doc/技能变更日志.md`。
10. 提交信息按 Conventional Commits 补齐（首条 amend 改标题与正文，第二条为补遗提交）。

## 验证

- 首条提交内容（3.35.0 → 3.36.0）：302 测试全绿；`--check` 55 样例、`--audit` 0 发现；归一化 emit 存量 54 样例逐字节不变，仅新增 `xiaohongshu-comic/` 5 个文件；基线 +5 / −0 / 316 轮换，316 恰为内嵌版本号的 md 集合。
- 补遗后（3.36.1）：307 测试全绿（新增 5 条）；`--check` 55 样例、`--audit` 0 发现；基线仍为 531 条、318 条轮换，其中相对首条提交只多改漫画 2 个产物；管道走查问答 / 经典入口 / 技能导入 / `--recipe` / `--upgrade` 全链路。
- 技能上游基线（逐字 diff）：`baoyu-comic` = JimLiu/baoyu-skills 1.117.4；`cognitive-path-comic-content` = xiaogege6697 0.2.0；`xiaohongshu-prohibited-word` = ClawHub if530770/xhs-prohibited-word 1.0.5；`red-alarm` 上游仓库未能确认。

## 遗留（不随本批处理）

- `TASK.md`「最近完成任务」加入本批后为 6 行，超过「超过 5 条滚动淘汰」口径。按 RULE-20261208-FEEDBACK7 批的先例，淘汰 = 删行并删档案，前提是无在途任务引用：DEDUP 档案被 DEDUP-T2 引用，DEPLOY 档案承接 DEPLOY-T2 待启动节，FEEDBACK5 档案被 `doc/规则退役清单.md` 引用，FEEDBACK6 / FEEDBACK7 尚未推送且回执待发。当前没有可淘汰的行，暂留 6 行；FEEDBACK6 / FEEDBACK7 推送并回执后可淘汰其中较早的一条。
- `root/comic-AGENTS.md`（漫画项目根模板，输出 `AGENTS.md`）与 `arch/xiaohongshu-comic/comic-AGENTS.md`（子规则，输出 `comic-AGENTS.md`）同名易混。不随本批改名：改名要动 manifest 与多处文档，收益只是可读性；根模板的 `rule_id: agents-root` 与指针文件、子规则的 `dependencies: [agents-root]` 配套，保持不动。
