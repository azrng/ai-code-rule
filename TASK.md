# 任务清单

> 只维护当前活跃任务和最近完成的任务，已完成超过 5 条自动删除最早的。

## 当前任务（进行中）

| ID | 任务名称 | 任务目标 | 当前阶段 | 负责人 | 状态 | 优先级 | 最近更新 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| RULE-20261129-DEDUP-T2 | 规则精简 Tier 2 家族收敛 | 按相似度从重到轻逐家族抽 shared 骨架片段去同构正文：winforms↔wpf（application J=0.82）→ electron↔electron-dotnet↔tauri 骨架三胞胎 → next↔nuxt → dotnetConsole↔dotnetWorker → generalFrontend↔generalProject → angular/vue/react Only 三兄弟 → doc-directory 双件 → dotnet-core-single↔dotnet-layered；每家族一批、升版刷基线 | 待启动（家族清单与扫描数据见 tasks/RULE-20261129-DEDUP.md 遗留项） | 主仓 | 待启动 | 中 | 2026-11-29 |
| RULE-20261129-TESTFRAG | 测试片段收敛批 | 测试分类合并提取：① dotnet-layered/dotnet-core-single 内嵌「后端测试」节改 include shared/backend-testing.md（分层措辞泛化、HTTP 冒烟敏感字面量条并入 shared、补齐 smoke 缺口）② 测试框架声明行 8 处抽单行 shared 片段（解决 backend-testing 首条与 stack 行产物内重复）③ frontend 4 测试片段重叠度先查再定；④ dotnetConsole/dotnetWorker 留对应家族批次 | 待启动（详情见 tasks/RULE-20261129-FEEDBACK2.md 遗留项） | 主仓 | 待启动 | 高 | 2026-11-29 |

## 最近完成任务

| ID | 任务名称 | 任务目标 | 当前阶段 | 负责人 | 状态 | 优先级 | 最近更新 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| RULE-20261129-FEEDBACK2 | 规则效果反馈承接批（6 条） | 两个目标项目 6 条全采纳：#1 孤儿档核对提为置 DONE 无条件自检+并行安全阀；#2 None 产物断言软化 3 处（net10.0 实测冲突，显式 Content 行为要求不变）；#3 新增空库引导条款 3 处（schema 先行 / 首脚本建基表 / 空库 smoke 验收，悬空括注已修）；#4 gitStatus 开场快照复查；#5 xUnit+Moq 软化 9 处为优先手写 Fake + backend-testing 补 E2E 直调替代路径；#6 TASK.md 表头存量豁免；升 3.27.0→3.28.0 | 已完成并验证：--check 40 样例、298 测试全绿；emit 全量审查旧文本残留 0、新内容 40/40 组合落点；逐条判定与回执要点见 tasks/RULE-20261129-FEEDBACK2.md | 主仓 | DONE | 高 | 2026-11-29 |
| RULE-20261129-DEDUP | 规则精简轨道 A 批（结构性去重） | 全量相似度扫描定位模板复制型重复后执行两条已登记结构性条目：①「反模式」行 17 处全删（4 个 shared code-organization + web-node 骨架 + electron / electron-dotnet / tauri backend 骨架 + 8 处 arch 内嵌，均为对前文规则的复述，保留触发信号与例外行）；②组件复用条收敛——component-rules.md 为单一权威（并入 not-found / 禁止重复创建 / 不引入新组件库语义），component-behavior.md 删「组件规则」节，generalProject / generalFrontend frontend 补 include component-rules.md；退役清单两条目回写移除；升 3.26.0→3.27.0 | 已完成并验证：--check 40 样例、298 测试全绿；基线 460 行版本戳全量轮换；扫描证据与 Tier 2 家族清单见 tasks/RULE-20261129-DEDUP.md | 主仓 | DONE | 高 | 2026-11-29 |
| RULE-20261120-DSYAML | design-system.yaml 语法损坏修复 | skillsOutput 全量 emit 排查发现 6 产物 YAML 解析失败，生成器按不透明文本拷贝不校验语法故全绿漏过。源损坏 2 片段 3 处：vueLinkdotNet:437 el_size 行粘连+引号未闭合（传导 5 样例）、staticHtml:560 值后全角括号、:595 值后裸「或」文本；修复：拆行对照 vueWailsExe、行内说明改 # 注释；升 3.21.1；守卫 DesignSystemYamlTests 全样例 .yaml 产物 YamlDotNet 反序列化（注入损坏验证非恒真），测试项目 +YamlDotNet 18.1.0 | 已完成并验证：重 emit 33 产物 0 解析失败、版本戳 3.21.1；--check 39 样例、280 测试全绿；include/槽位/索引双向/front matter 排查面同步核过；详见 tasks/RULE-20261120-DSYAML.md | omp | DONE | 高 | 2026-11-20 |
| RULE-20261120-WORKER | dotnetWorker 后台常驻服务组合 | 起因 sso-launcher 技术栈讨论，排查暴露空白：Worker Service/Windows 服务类项目无形态可落（form=backend-only 是 Web API 语义，dotnetConsole 命令解析口径误导）。新增 form=daemon（选项/家族/约束「daemon→frontend=none+shell=none+backend=dotnet」）、组件 dotnetWorker（when 钉全 7 维）+ 兼容样例 + arch/dotnetWorker 三片段（BackgroundService 作业/优雅停机/并发幂等、Windows 服务安装/日志落文件事件日志/发布链路、doc）；检测器强特征 Sdk.Worker 或 Hosting.WindowsServices（纯 Hosting 引用不算），UI/包仓库主导守卫与 WebService 同口径；RecipeRecorder daemon→dotnet gitignore；grill-me when 补 daemon；升 3.21.0 | 已完成并验证：--check 39 样例、279 测试全绿（含 4 新检测器测试）；--detect 实测命中 dotnetWorker 全维回答；--emit 抽查 8 产物契约一致；基线随版本戳全量轮换+dotnetWorker 8 产物；详见 tasks/RULE-20261120-WORKER.md | omp | DONE | 高 | 2026-11-20 |
| RULE-20261125-FEEDBACK | 规则效果反馈承接批（6 条） | 承接目标项目 6 条反馈：#1 委派子代理结论按待验证假设逐条复核+提示词附行号证据（collaboration「坦率反馈与过程沟通」）；#2 新增「文件编辑纪律」——markdown 表格整段替换优先（collaboration）；#3 走查门控显式化组件库迁移/主题类任务同属界面交付（browser-walkthrough，违反类本体已覆盖）；#4 prototype-workflow 新增「原型废弃」（触发情形/废弃一次做全/编号式引用扫描）+ doc-directory prototype 条目指向；#5 共享文件暂存注明 add -p 交互前提与 -U0 筛块落点风险、构造后核对落点（collaboration）；#6 置 DONE 自检补行为增删 grep 文案残留 + visual-acceptance 补界面文案一致性验收；升 3.21.1→3.22.0 | 已完成并验证：--check 39 样例全绿；280 测试通过；emit 基线刷新（版本全量轮换 + collaboration/ui/doc 家族内容哈希）；反向语义检索 4 处口径已声明；逐条判定与证据见 tasks/RULE-20261125-FEEDBACK.md | 主仓 | DONE | 高 | 2026-11-25 |
