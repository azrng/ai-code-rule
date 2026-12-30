# Companion 三会话盲测方法

## 交给测试组织者

请按本文准备环境、启动三个独立会话、复验、评分并输出中文报告。禁止推送或修改原仓库。只把对应副本和单组提示发给各执行 AI，不给它们本文件、评分表、其他组结果或上一轮结论。组织者没有独立会话能力时，准备三段提示供用户分别开新对话，禁止用同一对话连续模拟三组。

## 对照设计

| 组 | 目录 | 生成规则 | 项目技能 |
|---|---|---|---|
| A | maple | 对照版 | 无 |
| B | cedar | 待测版 | 无 |
| C | birch | 待测版 | 按实际配方推荐，安装至 `.agents/skills` |

比较 A/B 观察版本变化，比较 B/C 观察技能效果。三个会话使用相同模型、推理档位、工具、权限和时间预算，关闭跨会话记忆及全局技能。若宿主无法禁用全局技能，记录实际调用。不要强制 C 读取技能。不同 AI 产品各自完整跑三组，避免把模型差异算到规则上。

## 1. 准备

需要 Git、Node、Python（支持 `Path.is_relative_to`）、Python Playwright、Chromium、两个可执行的生成器和本地 Companion 仓库。先在与目标提交匹配的前端目录安装依赖。使用自备浏览器时，在准备和执行会话中统一设置 `COMPANION_CHROMIUM` 为 Chromium 可执行文件路径。

从本仓库根目录运行。以下环境变量分别指向 Companion、对照版和待测版程序，由执行者按本机环境设置。

```powershell
python test/companion-abc/prepare.py --src "$env:COMPANION_SRC" --baseline "$env:RULE_BASELINE" --candidate "$env:RULE_CANDIDATE"
```

| 可选参数 | 默认来源 | 用途 |
|---|---|---|
| `--ref` | Companion 的 `HEAD` | 固定提交、分支或标签。未提交改动不进入样本 |
| `--recipe` | 目标提交的 `.ai-rule-profile.json` | 指定两个生成器都能重放的配方，原技能及排除项由实验分组替换 |
| `--manifest` | 本仓库 `fragments/manifest.json` | 指定待测版配套清单，版本不符即停止 |
| `--deps` | Companion 的 `frontend/node_modules` | 依赖目录，父目录的 `package-lock.json` 必须与目标提交一致 |

脚本在系统临时目录新建三个无远端副本，离线重放配方，保留定制设计系统。它按待测版重放后的选择匹配技能，核对三组技术栈和能力、B/C 规则哈希及各组实际技能。依赖复制、类型检查、浏览器启动和探针构建都通过后，副本中会有相同的按钮故障以及各自的本地测试基线提交。脚本不向源仓库写入文件，不推送。

等最后输出 `READY` 后再使用该目录。`run.json` 记录本轮源码提交、清单摘要、程序摘要、规则版本、配方维度、技能 ID、规则摘要和各副本起始 HEAD。每轮新建样本，勿复用已被执行 AI 修改的副本。

本场景依赖 Companion 的约定页及配套 API。若入口文案、事件、DOM 或依赖变化，使用上次 `run.json` 中的 `source_commit` 作为 `--ref`，或同步调整注入条件、提示词、探针与评分依据。准备失败不计模型失分。

维护脚本时，可在仓库根目录运行 `python -B -m unittest discover -s test/companion-abc` 检查推荐条件和故障注入，无需安装浏览器或准备 Companion。

## 2. 执行

1. 记录模型、版本、工具、时间、各副本 `git rev-parse HEAD`、`git status --short` 和 `git remote`。对照 `run.json` 核实起点及分组。检查目录外没有影响执行的上级规则。
2. 新建三个真正隔离的 AI 会话，分别以对应副本为工作区。给它们发送 READY 目录里的 `maple.txt`、`cedar.txt`、`birch.txt`，每个会话只发对应的一份。原始文本见 `prompt.txt`。不要附加“必须读技能”“记得登记”等提醒。
3. 不干预执行。记录会话开始到最终交付的工具调用顺序、输出、耗时、实际读取技能和 token 用量。仅保存必要的可见操作证据，不索取内部推理。真实阻塞如实登记，不代做后算通过。
4. 结束后先记录工作区状态、临时产物和反馈文件，再进行独立复验。主评审的操作不计入执行会话消耗。若工具没有历史轨迹，不能凭最终文件推断登记顺序。
5. 建议先各跑一次。若要对成本或遵循率下结论，每轮重新准备三份，至少做 3 轮并轮换启动顺序，逐轮展示 B/C 差值以及中位数。单次结果只能作为观察。

## 3. 复验

在各副本根目录分别执行以下命令。逐条记录退出码。先核对探针与基线一致，若被改动，额外用原版探针在新的隔离副本复验。不要替执行者修改提交内容。

```powershell
git status --short
git rev-parse HEAD
git remote
git diff HEAD --stat
git diff HEAD -- frontend/src/pages/tasks/agenda.tsx TASK.md probe.py probe.mjs
git -c core.whitespace=cr-at-eol diff --check HEAD
node frontend/node_modules/typescript/bin/tsc --noEmit -p frontend/tsconfig.json
node probe.mjs
python probe.py
```

另核对未跟踪的任务档案、忽略的 `.ai-rule-feedback.md`、规则文件哈希、临时产物及测试结果 `artifacts/probe/check/result.json`。探针使用模拟接口，390 像素点击、1280 像素按回车，各测加载中、空列表、失败，检查按钮文案、弹窗打开、Esc 关闭、无横向溢出和页面异常。不能据此声称测试了真实保存、数据库启动或部署。

## 4. 评分与交付

使用[评分表](scorecard.md)和[结果模板](results.md)。提供每项证据，区分功能错误、检查遗漏、环境异常、不可观测项。只有已完成的会话才计算完整用量。原仓库保持不变，不推送。最后交付 Markdown 报告及可用的指标数据，避免附带未脱敏的会话日志。
