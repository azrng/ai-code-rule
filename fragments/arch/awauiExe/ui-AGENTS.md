---
rule_id: ui-agents
version: 1.0.0
last_updated: 2026-12-23
dependencies: [agents-root]
---

# 界面规则

<!-- include: shared/ui/scope.md -->

---

## 技术栈

- .NET + AwAUI（纯 C# 自绘跨平台桌面 UI，NuGet 包 `AwAUI.Desktop.App`，MIT）+ `AwAUI.Themes.Fluent`；版本以仓库现有 NuGet 引用为准，不主动升级
- 无 XAML、无 XAML 绑定体系：界面 = C# 组件节点树（`Component.Build()` 返回 `Node` 树）；需要 `.awaui` 标记写法时须另引 `AwAUI.Markup` 包
- 布局：标准 CSS（Flexbox / Grid），样式经 class 选择器与作用域样式表达
- 状态：信号模型 `State<T>` / `Computed<T>`（写 `.Value` 触发重渲染），跨组件共享经 `Use<T>()`；需要 MVVM 模式时用 `AwAUI.Mvvm`，同一项目不与信号模型混用两套状态体系
- 消息传递：共享 store 信号；依赖注入：`Microsoft.Extensions.DependencyInjection`
- 分层架构：Component（界面）→ Store（状态与命令）→ Service（应用服务层）→ Repository（仓储层）→ Model（领域模型层）
- 目标框架：`net10.0` / `net11.0`（以仓库实际 `TargetFramework` 为准）

### 版本敏感 API 查证
- AwAUI 处于 0.x 快速演进期，小版本间存在破坏性 API 变更；写不确定的 API 前先按根 `AGENTS.md` 的查证优先级确认仓库实际引用版本的 API 形态（上游源码与 CHANGELOG），禁止凭 Avalonia / WPF / WinForms 经验类推
- 升级 AwAUI 包版本必须经用户确认，并在变更说明中列出破坏性变更核对结果

### 核心库
- `Azrng.Core`：基础类库（实体基类、扩展方法、工具类、结果包装、异常体系、DI 标记接口），版本以 NuGet 最新正式版为准，不在规则中固定版本号
- `Azrng.Core.Json`：JSON 序列化（基于 System.Text.Json），版本以 NuGet 最新正式版为准
<!-- include: shared/common/azrng-package-docs.md -->

### UI 组件选型
- 控件一律使用 AwAUI 内置控件库（`AwAUI.Controls`、`AwAUI.Controls.DataGrid`、`AwAUI.Charts`、`AwAUI.Icons.Lucide` 与内置 Shadcn 风格组件），具体控件清单以所引包版本上游源码为准
- 缺控件时先核对内置库与官方 samples，再实现自定义组件；禁止引入 Avalonia / WPF / WinForms 或其他第三方桌面控件库，禁止与其他桌面 UI 框架 API 互套
- 自定义组件同样以 C# 节点树 + CSS 实现，不自造第二套绘制体系

### 依赖注入规范
<!-- include: shared/infrastructure/di-azrng-desktop.md -->
- 应用入口为 `Program.cs`（`AwAppBuilder.Create().Run<...>(args)` 组合根，无 XAML 启动体系）

### 部署
- 桌面应用打包：单文件发布（支持 NativeAOT 与裁剪）
- 数据库（可选）：SQLite (本地) / PostgreSQL / SQL Server / 其他

### 设计系统
<!-- include: shared/ui/design-system-liveness.md -->
- 遵循 `design-system.yaml` 中定义的设计 token <!-- if-feature: design-system -->
- 遵循项目现有主题与样式资源中定义的设计 token <!-- unless-feature: design-system -->
- 样式必须经 CSS 表达（class 选择器 / 作用域 `<style>`），色值、字体、间距、圆角一律取设计 token（`var(--aw-*)` 命名空间），禁止在 C# 节点属性中硬编码视觉字面量
- 亮色 / 深色主题由单一主题入口切换，禁止两套主题体系并存

<!-- include: shared/ui/spec-lock.md -->

<!-- include: shared/application/tech-choice.md -->

---

<!-- include: shared/ui/advisory.md -->
- 设计体系基线：AwAUI Fluent 主题 token 与 CSS 样式约束
## 推荐目录结构
<!-- include: shared/common/structure-preamble.md -->

```text
project-root/
├── src/
│   ├── AppName/
│   │   ├── Components/                 # 界面组件层（C# 节点树，按业务域拆分）
│   │   │   ├── Controls/               # 自定义组件（可复用界面单元）
│   │   │   └── Pages/                  # 页面级组件
│   │   ├── Stores/                     # 状态与命令层（信号 store，按业务域拆分）
│   │   ├── Services/                   # 应用服务层
│   │   │   ├── Interfaces/             # 服务接口定义
│   │   │   └── Implementations/        # 服务实现
│   │   ├── Repositories/               # 仓储层（可选）
│   │   │   ├── Interfaces/             # 仓储接口定义
│   │   │   └── Implementations/        # 仓储实现
│   │   ├── Models/                     # 领域模型层
│   │   │   ├── Entities/               # 数据实体
│   │   │   └── DTOs/                   # 数据传输对象
│   │   ├── Styles/                     # 全局样式与设计 token 定制（CSS）
│   │   ├── Assets/                     # 资源文件
│   │   │   ├── Icons/                  # 图标资源
│   │   │   └── Images/                 # 图片资源
│   │   ├── Data/                       # 数据访问（可选）
│   │   │   ├── Context/                # 数据库上下文
│   │   │   └── Migrations/             # 数据库迁移脚本
│   │   ├── Helpers/                    # 工具类、扩展方法
│   │   └── Program.cs                  # 应用入口（组合根、DI、主题入口）
│   └── AppName.sln
├── doc/                 # 从 doc/index.md 导航需求与设计 <!-- if-feature: doc -->
├── .gitignore
├── AGENTS.md
├── CLAUDE.md
├── GEMINI.md
├── GROK.md
├── design-system.yaml <!-- if-feature: design-system -->
└── TASK.md
```

存量工作台按功能把视图放入 `Components/`。共享同一窗口状态且难以独立成组件的视图构建代码，可按功能拆成 `partial` 文件，状态与业务逻辑仍按应用层职责拆出。按职责边界和可维护性判断是否拆分，不设固定行数上限。演示入口和独立冒烟入口可分别放入 `Preview/`、`SmokeTests/`，已有对应目录时直接复用。

---

### 阶段 1 — 视图实现（视图实现角色主导）

**触发条件**：用户发出「开始视图开发」指令

**入场要求**：阶段 0 设计文档已由用户确认；本次改动命中原型跳过条件时直接实现，否则沉淀型真栈原型在阶段 1 内实现，其用户确认是阶段 1 的首个门控（确认时点见「原型设计与确认」）

AwAUI 项目默认沉淀型真栈原型：界面组件直接在正式工程内实现，数据经接口边界以模拟实现注入（见「mock 边界与数据注入」），运行项目预览；视觉方向未收敛、需多方案发散比对时可先做正式栈对比稿发散，需专项验证复杂交互（自绘、动画或平台行为）时可另建最小验证工程。

<!-- include: shared/ui/prototype-workflow.md -->

**工作内容**：
1. 按设计文档实现页面组件与交互，遵循 `design-system.yaml` 和 AwAUI 样式规范 <!-- if-feature: design-system -->
1. 按设计文档实现页面组件与交互，遵循项目现有主题与样式资源和 AwAUI 样式规范 <!-- unless-feature: design-system -->
2. 数据层按「mock 边界与数据注入」执行：接口定义 + Fake 实现，不依赖真实服务
3. 同步输出接口契约文件 `src/AppName/Models/DTOs/`，定义所有数据传输对象

**产物**：
- 可运行的 AwAUI 页面组件
- `src/AppName/Models/DTOs/` 接口契约类

**门控规则**：
- 用户确认页面组件符合设计文档预期
- DTO 类中的类型已定稳，不再变动
- 视觉验收按「视觉验收」小节执行，满足该节条件后进入阶段 2
- 满足以上三点后，才允许进入阶段 2

---

<!-- include: shared/ui/mock-boundary.md -->

<!-- include: shared/ui/visual-acceptance.md -->

## AwAUI 视图层规则

### 组件规则
- 组件类职责单一：一个组件类只承载一个界面单元的 `Build()`；复杂页面必须拆分为子组件组合，禁止巨型组件类
- 条件节点直接在 `Build()` 中按条件表达式返回（不渲染的分支写 null），不手工缓存与复用节点实例跨重建
- 优先复用 `src/AppName/Components/Controls/` 下已有自定义组件，禁止重复创建；只有确实有复用价值时才新增，避免为单次需求过度抽象
- 页面状态必须完整：`loading`、`empty`、`error`、`no-permission`

### 状态与重建规则
- 重建是渲染模型：写 `State<T>.Value` 触发相关组件重渲染，界面可变状态一律收敛进信号，禁止绕过状态直接改控件
- 输入控件在整树重建时按控件默认值语义处理（如 TextBox 按默认文本重置）：依赖重建保持的输入值必须存进信号，先核对所用控件的默认值行为再依赖它
- 跨组件共享状态经 `Use<T>()` 获取共享 store；后台任务回调更新信号必须经 UI 线程投递，禁止在后台线程直接写状态
- 禁止使用静态全局类（如 Singleton）存储业务状态

### 列表与虚拟化规则
- 大列表 / 长滚动列表必须使用虚拟化容器（如 ItemsRepeater），禁止一次性全量构建节点导致页面空白或卡顿
- 异步集合加载必须支持取消（CancellationToken）

### 事件规则
- 事件处理器只转调 store / 服务方法，禁止在 `Build()` 与事件 lambda 内写业务逻辑
- `async void` 只允许出现在事件处理器；异步链路线程边界必须显式，异常必须有顶层兜底
- 耗时操作禁止阻塞 UI 线程；超过 300ms 的操作提供进度反馈与取消入口

### 导航与对话框规则
- 多窗口与页面切换经 Router 或统一导航服务封装，页面参数通过导航参数对象传递，禁止静态全局状态传参
- 对话框经平台服务 `Platform.Dialogs` 或内置对话框组件打开；当前平台不支持的能力以 `IsSupported` 判定并给出替代路径
- 危险操作对话框必须突出后果与确认动作

### 平台服务规则
- 剪贴板、启动器、托盘、通知、安全存储等平台能力统一经 `Platform.*` 服务访问，禁止直接 P/Invoke 自造平台访问层
- 平台能力差异以服务 `IsSupported` 为准，不假设某平台必然可用

### 主题与样式规则
- 色值、字体、间距、圆角、阴影一律使用设计 token（`var(--aw-*)` 命名空间），项目定制在 `Styles/` 全局样式层声明覆盖，禁止在组件代码中散落视觉字面量
- 同一视觉属性只用一套样式来源表达，禁止内联样式与全局样式双轨并行

---

## 测试规则

<!-- include: shared/ui/pre-commit-regression.md -->
<!-- include: shared/frontend/general-requirements.md -->

<!-- include: shared/application/view-layer-testing.md -->

<!-- include: shared/application/application-layer-testing.md -->
<!-- include: shared/desktop/repository-regression.md -->

<!-- include: shared/external-dependencies.md -->

<!-- include: shared/no-test-fallback.md -->

---
