---
rule_id: ui-agents
version: 1.61.0
last_updated: 2026-11-07
dependencies: [agents-root]
---

# 界面规则

<!-- include: shared/ui/scope.md -->

---

## 技术栈

- .NET + WPF + WPF-UI + CommunityToolkit.Mvvm；版本以仓库现有 `TargetFramework` 为准，不主动升级，新项目先联网检索当前最新正式版
- 分层架构：View (视图层) → ViewModel (视图模型层) → Service (应用服务层) → Repository (仓储层) → Model (领域模型层)
- 数据访问（可选）：Dapper + SQLite / PostgreSQL / 其他数据库
- 消息传递：CommunityToolkit.Mvvm IMessenger
- 依赖注入：Microsoft.Extensions.DependencyInjection

### 核心库
- `Azrng.Core`：基础类库（实体基类、扩展方法、工具类、结果包装、异常体系、DI 标记接口），版本以 NuGet 最新正式版为准，不在规则中固定版本号
- `Azrng.Core.Json`：JSON 序列化（基于 System.Text.Json），版本以 NuGet 最新正式版为准
<!-- include: shared/common/azrng-package-docs.md -->

### WPF-UI (Wpf.Ui)
- NuGet 包：`WPF-UI`（最新稳定版；程序集与 C# 命名空间为 `Wpf.Ui`）
- 提供 Fluent Design 风格控件库与内置浅色 / 深色主题切换，具体控件清单以所引包版本文档为准
- 控件前缀命名空间：`xmlns:ui="http://schemas.lepo.co/wpfui/2022/xaml"`；以所引用包程序集 XmlnsDefinition 实际注册的 URI 为准（4.x 为 2022/xaml），禁止凭记忆改写年份段

### 依赖注入规范
<!-- include: shared/infrastructure/di-azrng-desktop.md -->
- 应用入口为 App.xaml.cs

### 部署
- 桌面应用打包：单文件发布
- 数据库（可选）：SQLite (本地) / PostgreSQL / SQL Server / 其他

### 设计系统
<!-- include: shared/ui/design-system-liveness.md -->
- 使用 Fluent Design 风格，遵循 `design-system.yaml` 中定义的设计 token <!-- if-feature: design-system -->
- 使用 Fluent Design 风格，遵循项目现有主题与样式资源中定义的设计 token <!-- unless-feature: design-system -->
- 样式必须使用 WPF 资源字典 (ResourceDictionary)，禁止硬编码在控件属性中
- 颜色、间距、圆角必须来自样式资源，使用 `{StaticResource}` 或 `{DynamicResource}` 引用
- WPF-UI 内置 Fluent 主题，在此基础上扩展自定义样式

<!-- include: shared/ui/spec-lock.md -->

<!-- include: shared/application/tech-choice.md -->

---

<!-- include: shared/ui/advisory.md -->
- 设计体系基线：WPF 样式资源与 Fluent Design 约束
## 推荐目录结构
<!-- include: shared/common/structure-preamble.md -->

```text
project-root/
├── src/
│   ├── AppName/
│   │   ├── Views/                    # 视图层
│   │   │   ├── Controls/             # 自定义控件
│   │   │   ├── Converters/           # 值转换器
│   │   │   ├── Dialogs/              # 对话框视图
│   │   │   ├── Pages/                # 页面视图（按业务域拆分）
│   │   │   └── Windows/              # 窗口视图
│   │   ├── ViewModels/               # 视图模型层
│   │   │   ├── Base/                 # ViewModel 基类
│   │   │   ├── Dialogs/              # 对话框 ViewModel
│   │   │   └── Pages/                # 页面 ViewModel（按业务域拆分）
│   │   ├── Services/                 # 应用服务层
│   │   │   ├── Interfaces/           # 服务接口定义
│   │   │   └── Implementations/      # 服务实现
│   │   ├── Repositories/             # 仓储层（可选）
│   │   │   ├── Interfaces/           # 仓储接口定义
│   │   │   └── Implementations/      # 仓储实现
│   │   ├── Models/                   # 领域模型层
│   │   │   ├── Entities/             # 数据实体
│   │   │   └── DTOs/                 # 数据传输对象
│   │   ├── Helpers/                  # 工具类、扩展方法
│   │   ├── Assets/                   # 资源文件
│   │   │   ├── Styles/               # WPF 资源字典
│   │   │   │   ├── Theme.xaml        # WPF-UI 主题配置
│   │   │   │   ├── Colors.xaml       # 颜色资源
│   │   │   │   ├── Fonts.xaml        # 字体资源
│   │   │   │   └── Global.xaml       # 全局样式
│   │   │   ├── Icons/                # 图标资源
│   │   │   └── Images/               # 图片资源
│   │   ├── Data/                     # 数据访问（可选）
│   │   │   ├── Context/              # 数据库上下文
│   │   │   └── Migrations/           # 数据库迁移脚本
│   │   ├── App.xaml                  # 应用级资源和启动配置
│   │   ├── App.xaml.cs               # 应用入口代码
│   │   └── AssemblyInfo.cs           # 程序集信息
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

---

### 阶段 1 — 视图实现（视图实现角色主导）

**触发条件**：用户发出「开始视图开发」指令

**入场要求**：阶段 0 设计文档已由用户确认；本次改动命中原型跳过条件时直接实现，否则沉淀型真栈原型在阶段 1 内实现，其用户确认是阶段 1 的首个门控（确认时点见「原型设计与确认」）

WPF 项目默认沉淀型真栈原型：页面直接在正式工程内实现，数据经接口边界以模拟实现注入（见「mock 边界与数据注入」），运行项目预览；视觉方向未收敛、需多方案发散比对时可先做正式栈对比稿发散，需专项验证复杂交互（手势、动画、拖拽或原生行为）时可另建最小验证工程。

<!-- include: shared/ui/prototype-workflow.md -->

**工作内容**：
1. 按设计文档实现页面和组件，遵循 `design-system.yaml` 和 WPF 样式规范 <!-- if-feature: design-system -->
1. 按设计文档实现页面和组件，遵循项目现有主题与样式资源和 WPF 样式规范 <!-- unless-feature: design-system -->
2. 数据层按「mock 边界与数据注入」执行：接口定义 + Fake 实现，不依赖真实服务
3. 同步输出接口契约文件 `src/AppName/Models/DTOs/`，定义所有数据传输对象

**产物**：
- 可运行的 WPF 视图页面
- `src/AppName/Models/DTOs/` 接口契约类

**门控规则**：
- 用户确认视图页面符合设计文档预期
- DTO 类中的类型已定稳，不再变动
- 视觉验收按「视觉验收」小节执行，满足该节条件后进入阶段 2
- 满足以上三点后，才允许进入阶段 2

---

<!-- include: shared/ui/mock-boundary.md -->

<!-- include: shared/ui/visual-acceptance.md -->

## WPF 视图层规则

### 样式规则
- 所有样式使用 WPF 资源字典 (`.xaml` 文件)，禁止在控件中直接设置 `Background`、`Margin` 等属性
- 所有颜色来自 `design-system.yaml` 中定义的语义化 token，通过资源字典引用 <!-- if-feature: design-system -->
- 所有颜色来自项目现有主题与样式资源中定义的语义化 token，通过资源字典引用 <!-- unless-feature: design-system -->
- 所有间距使用 Margin / Padding 工具类，禁止硬编码数值
- 响应式设计遵循窗口大小变化，必须在不同窗口尺寸下测试
- WPF-UI 主题通过 `App.xaml` 中的 `<ui:ThemesDictionary>` 和 `<ui:ControlsDictionary>` 引入

### 窗口规则
- 主窗口继承 `ui:FluentWindow`（WPF-UI 提供的现代窗口基类）
- 对话框窗口同样继承 `ui:FluentWindow`
- 窗口圆角和 Mica/Acrylic 背景效果通过 WPF-UI 内置支持实现

### 组件规则
- 优先复用 `src/AppName/Views/Controls/` 下已有组件，禁止重复创建
- 只有确实有复用价值时才新增共享组件，避免为单次需求过度抽象
- 页面状态必须完整：`loading`、`empty`、`error`、`no-permission`
- 优先使用 WPF-UI 控件（ui:Button、ui:TextBox、ui:DataGrid 等），必要时使用 WPF 原生控件

### MVVM 模式规则
- **ViewModel 基类**：所有 ViewModel 最终都必须继承 `ObservableObject`（CommunityToolkit.Mvvm）；若项目已有 `BaseViewModel`，应由基类继承 `ObservableObject` 后统一复用
- **属性通知**：使用 `[ObservableProperty]` 特性自动生成 INotifyPropertyChanged
- **命令定义**：使用 `[RelayCommand]` 特性生成 ICommand，禁止手动创建 RelayCommand
- **消息传递**：ViewModel 间通信使用 `IMessenger` (CommunityToolkit.Mvvm)
- **依赖注入**：ViewModel 依赖通过构造函数注入
- **服务注册**：服务类实现 `ITransientDependency`/`IScopedDependency`/`ISingletonDependency` 接口表达生命周期，在 App.xaml.cs 中显式 `AddTransient`/`AddScoped`/`AddSingleton` 注册（`RegisterBusinessServices` 属 `Azrng.AspNetCore.Core`，桌面项目不使用）

### 导航规则
- 使用 WPF-UI 的 `ui:NavigationView` 进行页面切换
- 页面视图继承 `ui:UiPage` 或 `Page`
- 导航逻辑封装在 NavigationService 中，禁止在 ViewModel 中直接操作 View
- 页面参数通过导航消息传递，禁止使用静态全局状态
- 支持导航历史记录（前进/后退）

### 对话框规则
- 使用 WPF-UI 的 Dialog 组件或 `ui:MessageBox` 实现对话框
- 对话框内容必须使用 ViewModel，禁止 Code-behind 写业务逻辑
- 对话框结果通过 TaskCompletionSource 异步返回
- 危险操作对话框必须突出后果与确认动作

### 数据绑定规则
- 列表数据使用 `ObservableCollection<T>`
- 复杂集合变更使用批量更新方式，避免逐项添加导致频繁刷新
- 异步数据加载必须支持取消（CancellationToken）
- 绑定路径必须正确，禁止使用 `x:Name` 在 ViewModel 中访问控件
- 使用 `{Binding Path=Property, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}` 确保双向绑定及时更新

### 状态管理规则
- **本地状态**：使用 ObservableProperty 特性管理 ViewModel 状态
- **全局共享状态**：使用 IMessenger 传递跨 ViewModel 消息
- 禁止使用静态全局类（如 Singleton）存储业务状态
- Application.Current.Resources 仅用于主题、语言等低频全局配置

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
