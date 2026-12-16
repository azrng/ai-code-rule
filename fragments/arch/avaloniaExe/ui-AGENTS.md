---
rule_id: ui-agents
version: 1.66.0
last_updated: 2026-11-07
dependencies: [agents-root]
---

# UI 层规则

<!-- include: shared/ui/scope.md -->

---

## 技术栈

### UI
- .NET + Avalonia + Ursa.Avalonia + CommunityToolkit.Mvvm；Avalonia 大版本以仓库实际引用的 NuGet 包为准，规则不锚定大版本（仓库可能已高于规则编写时的基线），不主动升级，新项目先联网检索当前最新正式版
- 设计风格：Fluent Design
- 消息传递：`IMessenger`

### 版本敏感 API 查证
- Avalonia 大版本之间存在破坏性 API 变更（动画、剪贴板、阴影等写法在 11.x 与 12.x 已不同）：涉及动画（RenderTransform / 关键帧）、剪贴板（`IClipboard`）、阴影（`BoxShadow`）或平台集成等版本敏感 API 时，先按根 `AGENTS.md` 的查证优先级确认项目实际引用大版本的 API 形态（仓库既有同领域写法、NuGet 引用程序集、锁定版本源码或官方升级说明），禁止凭旧大版本经验直接书写，仍无法确认时询问用户

### 设计系统
<!-- include: shared/ui/design-system-liveness.md -->
- 使用 `design-system.yaml` 中定义的设计 token <!-- if-feature: design-system -->
- 使用项目现有主题与样式资源中定义的设计 token <!-- unless-feature: design-system -->
- 样式必须使用 Avalonia 样式表（Styles / Classes），禁止把颜色、间距、圆角直接硬编码在控件属性中
- 颜色、间距、圆角必须来自样式资源，使用 `{StaticResource}` 或 `{DynamicResource}` 引用

<!-- include: shared/ui/spec-lock.md -->

<!-- include: shared/application/tech-choice.md -->

---

<!-- include: shared/ui/advisory.md -->
- 设计体系基线：Avalonia 样式资源（Fluent 主题）；工作区技能或仓库既有项目采用 Semi.Avalonia 等主题库时，按上方「技术选择原则」对齐既有栈并在设计文档记录所选主题
---

## 推荐目录结构

- UI 目录建议聚焦在 `src/AppName/Views/`、`src/AppName/ViewModels/`、`src/AppName/Assets/Styles/` 下组织，优先复用现有结构，不强制迁移。

```text
src/AppName/
├── Views/
│   ├── Controls/             # 自定义控件
│   ├── Converters/           # 值转换器
│   ├── Dialogs/              # 对话框视图
│   └── Pages/                # 页面视图（按业务域拆分）
├── ViewModels/
│   ├── Base/                 # ViewModel 基类
│   ├── Dialogs/              # 对话框 ViewModel
│   └── Pages/                # 页面 ViewModel（按业务域拆分）
├── Assets/
│   ├── Styles/
│   │   ├── Fluent.axaml      # Fluent 主题
│   │   ├── Colors.axaml      # 颜色资源
│   │   ├── Fonts.axaml       # 字体资源
│   │   └── Global.axaml      # 全局样式
│   └── Images/               # 图片资源
└── App.axaml                 # 应用级资源
```

---

## 阶段 1 — 视图实现（视图实现角色主导）

**触发条件**：用户发出「开始视图开发」指令

**入场要求**：阶段 0 设计文档已由用户确认；本次改动命中原型跳过条件时直接实现，否则沉淀型真栈原型在阶段 1 内实现，其用户确认是阶段 1 的首个门控（确认时点见「原型设计与确认」）

Avalonia 项目默认沉淀型真栈原型：页面直接在正式工程内实现，数据经接口边界以模拟实现注入（见「mock 边界与数据注入」），运行项目预览；视觉方向未收敛、需多方案发散比对时可先做正式栈对比稿发散，需专项验证复杂交互（手势、动画、拖拽或原生行为）时可另建最小验证工程。

<!-- include: shared/ui/prototype-workflow.md -->

**工作内容**：
1. 按设计文档实现页面和组件，遵循 `design-system.yaml` 和 Avalonia 样式规范。 <!-- if-feature: design-system -->
1. 按设计文档实现页面和组件，遵循项目现有主题与样式资源和 Avalonia 样式规范。 <!-- unless-feature: design-system -->
2. 数据层按「mock 边界与数据注入」执行：接口定义 + Fake 实现，不依赖真实服务。
3. 同步输出接口契约文件 `src/AppName/Models/DTOs/`，定义所有数据传输对象。

**产物**：
- 可运行的 Avalonia 视图页面
- `src/AppName/Models/DTOs/` 契约类

**门控规则**：
- 用户确认视图页面符合设计文档预期。
- DTO 类中的类型已初步定稳；阶段 2 若发现契约缺口，按 `collaboration-AGENTS.md`「纠错、回退与重构」先回到契约变更流程。
- 视觉验收按「视觉验收」小节执行，满足该节条件后进入阶段 2。
- 满足以上三点后，才允许进入阶段 2。

---

<!-- include: shared/ui/mock-boundary.md -->

<!-- include: shared/ui/visual-acceptance.md -->

## UI 规则

### 样式规则
- 所有样式使用 Avalonia Styles（`.axaml` 文件），禁止在控件中直接设置 `Background`、`Margin` 等样式属性。
- 所有颜色来自 `design-system.yaml` 中定义的语义化 token，通过样式资源引用。 <!-- if-feature: design-system -->
- 所有颜色来自项目现有主题与样式资源中定义的语义化 token，通过样式资源引用。 <!-- unless-feature: design-system -->
- 所有间距使用统一的资源或样式类，禁止硬编码数值。
- 响应式设计遵循窗口大小变化，必须在不同窗口尺寸下测试。

### 本栈组件与图标
- 优先复用 `src/AppName/Views/Controls/` 下已有组件，禁止重复创建
- 使用 Ursa.Avalonia 控件库优先，必要时使用 Avalonia 官方控件
- 图标统一使用 Avalonia 官方图形能力、Ursa 组件能力或仓库既有素材

<!-- include: shared/frontend/component-rules.md -->

<!-- include: shared/ui/mvvm-rules.md -->

### 导航规则
- 使用项目既有导航方案或 Ursa 导航能力进行页面切换。
- 导航逻辑封装在导航服务中，禁止在 ViewModel 中直接操作 View。
- 页面参数通过导航消息或显式参数对象传递，禁止使用静态全局状态。
- 需要历史记录时，应支持前进 / 后退。

### 对话框规则
- 使用项目既有对话框方案或 Ursa 的 Dialog / Overlay 组件实现对话框。
- 对话框内容必须使用 ViewModel，禁止在 Code-behind 编写业务逻辑。
- 对话框结果通过异步返回，禁止依赖隐式全局状态。
- 危险操作需提供明确的二次确认。

<!-- include: shared/ui/data-binding.md -->

<!-- include: shared/ui/state-management.md -->

---

## 测试规则

<!-- include: shared/ui/pre-commit-regression.md -->

<!-- include: shared/ui/general-requirements.md -->

<!-- include: shared/application/view-layer-testing.md -->
- 推荐使用 Avalonia Headless 或项目既有 UI 测试方案
- 按需实机验收：仅当用户要求检查真实桌面运行行为，且 Keincheck MCP 可用时启用；操作前先阅读客户端展示的 `mcp__keincheck_hub_guide`（或当前会话对应的指南入口），按实际公布的工具 Schema 操作。Hub 是代理，连接 Hub 不代表已选中目标应用；先核对并选择拥有目标窗口的正确实例，不得仅凭进程名或工具调用成功判定实例与验收通过。
- 用 `list_windows` / `query_controls` 等工具定位窗口与控件，核对控件可见性、稳定后的边界和状态；对真实输入先确认焦点元素，操作后通过界面文本、属性或截图核实结果。布局或异步操作需等待界面稳定及目标结果出现；空闲状态不等于操作完成。操作成功响应、Headless 测试或非空结果集合均不能单独证明真实界面验收通过。
- 真实数据库或外部服务仅在任务明确要求时使用；等待并核对界面实际呈现的结果、状态或错误。不得在反馈、测试报告或截图中暴露密码、连接凭据或含凭据的表单。
- Keincheck MCP 不可用、没有可安全使用的目标实例或无法取得可核实证据时，明确标注实机验收受限及原因，并继续执行适用的自动化测试；不得将其描述为实机验收通过。

<!-- include: shared/external-dependencies.md -->

<!-- include: shared/no-test-fallback.md -->

---
