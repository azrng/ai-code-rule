# ai-code-rule

沉淀和维护不同技术架构下的 AI 协作开发规则模板：`fragments/` 是唯一维护源，生成器 `app/RuleAssembler/` 按维度组合把片段拼装为各技术栈的 `AGENTS.md` 与子规则文件，并全量打包内置 AI Skills。

## 项目简介

目标是给不同形态的项目（Web、桌面、移动、控制台、包仓库、小红书、视频、教育、小说、公众号）生成一套「轻量入口 + 按需子规则」的 AI 协作规则：根 `AGENTS.md` 只保留硬约束与导航，领域细则放子规则，按任务命中阅读。规则在目标项目使用中发现问题可回传本仓库（`.ai-rule-feedback.md`），形成反馈闭环。

## 技术栈

- .NET 10（C#）控制台应用：规则生成器与内容打包
- xUnit：回归测试（产物 emit 基线守卫 214+ 条目）
- GitHub Actions：推送 master 自动发布 exe

## 支持的组合家族

| 家族 | 覆盖 |
| --- | --- |
| web-fullstack | 前后端分离 / 全栈（Vue、React、Blazor、Next.js、Nuxt，配 .NET / Python 后端） |
| dotnet-backend | .NET 控制台与 API 后端（单层 / 分层） |
| dotnet-package | .NET NuGet 包仓库（多包工程 + 逐包测试 + CI 发布链路） |
| python-backend | Python API 后端（FastAPI） |
| desktop | Windows / 跨平台桌面（WPF、Avalonia） |
| hybrid-app | 混合桌面（Electron、Tauri、Wails 配 Web 前端） |
| mobile | 移动客户端（.NET MAUI、Flutter） |
| frontend-static | 纯前端 SPA 与静态站点 |
| general | 技术栈未定的通用项目协作模板 |
| comic | 小红书文字与图文笔记、小说、漫画、发布文案和复盘 |
| video | 短片策划、时间轴分镜、视频提示词与成片检查 |
| education | 课业辅导、成人自学、练习设计与学习进度跟踪 |
| fiction | 小说与故事的构思、成稿、续写和修订 |
| wechat | 微信公众号选题、写作、审稿与个人文风 |

完整清单、维度约束与适用场景见 `fragments/manifest.json` 的 `compatibilityCases`，或直接运行 exe 的「检测当前目录组合」由证据推荐。小红书、视频、教育、小说和公众号可以在项目形态中直接选择，无需回答软件技术栈问题。

| 项目形态 | 独立子规则 | 默认推荐 |
| --- | --- | --- |
| 小红书创作 | `fiction-AGENTS.md`、`comic-AGENTS.md` | 小红书内容、[跨平台改写](skills/writing-skills/cross-platform-rewrite/SKILL.md)、[小说](skills/writing-skills/fiction-writer/SKILL.md)、[漫画编剧](skills/comic-skills/comic-story-master/SKILL.md)、漫画绘制 |
| 视频创作 | `video-AGENTS.md` | `anime-video-director` |
| 教育与个人学习 | `education-AGENTS.md` | `personal-tutor` |
| 小说与故事创作 | `fiction-AGENTS.md` | `fiction-writer` |
| 微信公众号创作 | `wechat-AGENTS.md` | `writer` |

选择「小红书创作」后，写笔记可直接交稿，写小说读小说子规则，制作漫画才读漫画子规则。保留原有的 `xiaohongshu-comic` 配方标识。已有项目可在「管理 Skills」中补选 `fiction-writer` 和 `cross-platform-rewrite`。

在「管理 Skills」或「仅导入 Skills」中，小红书多页插画可选 [baoyu-xhs-images](skills/illustration-skills/baoyu-xhs-images/SKILL.md)，需要 Markdown 逐字排成 PNG 时选 [xiaohongshu-card-renderer](skills/illustration-skills/xiaohongshu-card-renderer/SKILL.md)。公众号和小红书都可按需使用[创作管理](skills/README.md#创作管理)分组里的素材库、内容日历、作品数据分析和事实核查。可用本地 CSV 或 XLSX 生成离线复盘报告，无需登录平台。

旧配方中单独勾选的科普和喜剧技能在升级或重放时合并到 `comic-story-master`。交互升级会列出可清理的旧目录，确认没有需要保留的本地修改后再勾选。命令行不会删除这些目录。

选择「微信公众号创作」后，可以直接给 [writer](skills/writing-skills/writer/SKILL.md) 一句话、随手记的素材或一份旧稿。例如“围绕为什么越忙越想整理书桌写一篇轻松的公众号随笔”，或“把这段语音转写整理成读书分享，保留我不认同作者的那部分”。也可以在已有项目中单独导入该技能，处理普通文章和去 AI 味审稿。

软件项目默认勾选 `brainstorming`，可取消。需要对照验证再选 `empirical-research`，界面审查与设计资料检索选 `ui-design-review`。从旧版升级时，配方记录的 `wechat-writer`、`ui-ux-pro-max` 分别迁至 `writer`、`ui-design-review`。旧目录按残留清单核对，本地修改或自行安装的第三方版本请保留。

选择「教育与个人学习」后可以直接要求“根据最近的错题安排一节 15 分钟的短课，学生题与家长答案分开”。选择「小说与故事创作」后可以要求“读完前两章，只修正第三章提前泄露的线索，其他场景保持原样”。学习档案和章节按实际任务建立，生成规则时不会预填个人资料或故事内容。

## 项目结构

```text
fragments/            # 唯一维护源：root 骨架、shared 共享小节、arch 架构片段、manifest.json
app/RuleAssembler/    # 生成器 exe（组合内核、交互问答、Skills 导入、更新检查）
skills/               # 内置 AI Skills 全量源（随 exe 发布）
test/                 # xUnit 回归 + emit 基线守卫
doc/                  # 反馈承接、规则退役、归属处理等仓库级文档
```

## 环境要求

- .NET SDK 10（构建；发布产物为 win-x64 框架依赖单文件，目标机自装 .NET 10 运行时）
- Windows（交互式生成与 Skills 导入的目录约定按 Windows 验证）

## 快速开始

目标项目使用（推荐，无需本仓库）：

1. 从 GitHub Release 下载 `use-ai-rule.exe`（或本地构建：`./app/RuleAssembler/publish.ps1`，产物在 `dist/`）。
2. 复制到目标项目根目录并运行。新项目可选「初始化 AI Rule」「检测当前项目」或「仅导入 Skills」。初始化时按检测结果补答问题，选择规则能力，预览后确认生成。
3. 生成器写入 `AGENTS.md`、子规则和配方 `.ai-rule-profile.json`。部分组合还有 `design-system.yaml`。之后可选择追加导入 Skills。
4. 再次启动可在首页查看项目类型、规则版本和各工具的本地技能概况。操作完成后可返回首页继续管理。

| 已初始化项目的入口 | 用途 |
|---|---|
| 更新项目规则 | 按配方比较磁盘内容，仅写入有变化的规则与技能。可保留本地修改。旧配方缺少选项时可补答。 |
| 管理 Skills | 独立调整项目的技能和工具。 |
| 调整规则配置 | 沿用原技术栈和已选能力，增减文档、基础设施、设计系统等规则，不同步技能。 |
| 重新选择技术栈 | 切换架构，选择清理旧产物。跳过追加导入会沿用保留的技能记录。 |
| 检测当前项目 | 查看推荐结果，选择继续生成或返回首页。 |

命令行可用 `--recipe .ai-rule-profile.json` 按记录重放，或用 `--upgrade` 原地升级。升级默认保留本地规则修改，使用 `--force` 可覆盖。命令行遇到旧产物只告警。

React + .NET 项目可分别选择后端架构、AI 能力和部署方式。原 AI 配方升级时保留单项目选择。已有多个后端工程的项目可选「重新选择技术栈」，确认多项目架构、AI 能力和原部署方式后再生成。

### 单独管理项目 Skills

项目已有 `.ai-rule-profile.json` 时，运行 exe 并选「管理 Skills」。首组「本地已安装」会合并 Codex / OMP、ZCode 和 Claude Code 实际安装的内置技能，每项标明所在工具。勾选要保留或新增的技能，再选要同步的工具。

使用 OMP 时勾选「Codex / OMP」。两者共用 `.agents/skills/`，增删技能会同时生效。旧配方的 `pi` 目标会合并到 `codex`，原有 `.pi/` 目录不会被扫描或清理。

例如 Codex / OMP 有 A、B，ZCode 有 B、C，界面会预选 A、B、C。取消 A 并选择这两个目标，确认后两边都会有 B、C。只选 ZCode 时，Codex / OMP 的 A、B 保持原样。

- 输入关键词搜索，Tab 在全部、已安装、未安装、推荐和已勾选之间切换，Delete 清除筛选。空格切换单项或当前可见分组，回车确认，Esc 取消。编号模式使用 `/关键词` 搜索、`f` 切换筛选、`/` 清除、`0` 取消。
- 同步前按工具展示新增、覆盖、删除和保留数量，单列配方升级范围变化。可返回调整技能或工具。取消全部技能可清空所选工具中的内置技能。未选工具或放弃最后确认时，项目保持原样。
- 技能内容有差异时可统一保留、全部覆盖或逐项选择。删除会移除整个技能目录，包括本地修改。常规同步不删除非内置技能或缺少 `SKILL.md` 的目录。
- 旧技能合并后，命令行升级保留旧目录。「管理 Skills」仅在同一工具已同步且保留新版技能时，单列有 `SKILL.md` 的已知旧名目录（如 `ui-ux-pro-max`）。名称相同也可能是自建技能，默认全部保留。先核对本地修改，再逐路径勾选并确认。
- 同步只更新已有配方的技能记录，供后续升级重放。无配方或生成规则后导入时仍按追加方式处理。

配方无法读取时可查看本地技能或重新初始化。配方版本较新时请先更新 exe。同步前会检查配方是否可写，保存失败时尝试还原本次变动。

### 本仓库开发

```powershell
dotnet test                                    # 全量回归（含 emit 基线）
dotnet run --project app/RuleAssembler -- --check   # 校验全部兼容样例
dotnet run --project app/RuleAssembler -- --audit  # 规则源体检：不可达 / 重复 / 冲突候选 / Skill 引用 / 上下文体积报告
```

## 使用说明

- 协作入口：AI 在目标项目先读根 `AGENTS.md`，再按任务命中对应子规则，不默认预读全部文件。
- 改规则内容（fragments / skills）或生成器代码后必须升版：版本唯一事实源是 `fragments/manifest.json` 的 `vars.version`，推送 master 后 CI 自动发布并校验版本严格递增；规则内容变更还需刷新 emit 基线（`UPDATE_EMIT_BASELINE=1 dotnet test --filter EmitBaseline`）。
- 规则效果反馈：目标项目把命中 / 违反情况记入 `.ai-rule-feedback.md`，按 `doc/规则效果反馈承接.md` 的口径回传处理。

## 相关文档

- [Companion 三会话对照测试](test/companion-abc/README.md)用于比较规则版本、推荐技能、遵循率和 Token 消耗。

- `AGENTS.md` — 本仓库维护规则与约束
- `app/RuleAssembler/README.md` — 生成器架构与维护说明
- `fragments/manifest.json` — 维度组合内核（组件 / 约束 / 兼容样例 / 技能登记）
- `doc/规则效果反馈承接.md` — 反馈承接流程
- `doc/规则退役清单.md`、`doc/规则技能归属处理清单.md` — 规则治理
