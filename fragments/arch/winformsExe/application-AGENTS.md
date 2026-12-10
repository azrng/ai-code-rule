---
rule_id: application-agents
version: 1.0.0
last_updated: 2026-11-20
dependencies: [agents-root]
---

# 应用规则

<!-- include: shared/application/scope.md -->

---

<!-- include: shared/application/advisory.md -->

---

### 阶段 2 — 业务逻辑实现（业务实现角色主导）

**触发条件**：用户发出「开始后端开发」指令

**入场要求**：`src/AppName/Models/DTOs/` 接口契约文件已定稳

**工作内容**：
1. 严格按照 DTO 中的类型定义实现 ViewModel 命令编排与 Service 层逻辑
2. 遵循 `ViewModel → Service → Model` 的应用层职责边界，持久化实现细则移交 `infrastructure-AGENTS.md` <!-- if-feature: infra -->
2. 遵循 `ViewModel → Service → Model` 的应用层职责边界，持久化实现交给基础设施层<!-- unless-feature: infra -->
3. ViewModel 只负责编排命令、状态与交互反馈，不直接编写数据访问细节
4. 每个服务方法和关键 ViewModel 命令都必须可通过单元测试独立验证
5. 无窗体 / 托盘常驻项目按同一口径执行：核心流程收敛为 Service（编排与业务规则可单测），托盘菜单、窗体等入口层只做转调

**字段命名约定**：
- C# 属性：PascalCase

**门控规则**：
- 核心业务逻辑单元测试通过后，才允许进入阶段 3

---

## 业务逻辑层规则

### 目录职责映射

按职责将类放到对应目录，文件命名与类名保持一致；窗体（`.cs` + `.Designer.cs`）的组织见 `ui-AGENTS.md`。

| 目录 | 放什么类 | 命名约定 |
| --- | --- | --- |
| `ViewModels/` | ViewModel（状态 + 命令编排） | `{名称}ViewModel.cs` |
| `Services/Interfaces/` | 服务接口 | `I{业务域}Service.cs` |
| `Services/` | 服务实现 | `{业务域}Service.cs` |
| `Models/DTOs/` | DTO（视图与业务层契约），一类一文件 | `{名称}Dto.cs` |
| `Models/Entities/` | 数据实体，一类一文件 | `{实体名}.cs` |

<!-- include: shared/application/service-layer-dotnet.md -->

### 应用层协作边界
- ViewModel 只依赖 Service 接口，不直接依赖 Repository、数据库连接或 SQL
- ViewModel 与 Service 不得引用 WinForms 类型（`System.Windows.Forms`、`System.Drawing`）：与 UI 的交互（提示框、托盘气泡、窗口操作）经接口边界由视图层实现
- 若业务需要持久化能力，可在应用层定义仓储接口或调用边界，但具体实现与数据访问规则统一放在 `infrastructure-AGENTS.md` <!-- if-feature: infra -->
- 若业务需要持久化能力，可在应用层定义仓储接口或调用边界，但具体实现与数据访问统一交给基础设施层<!-- unless-feature: infra -->
- 涉及缓存、数据库、文件系统或第三方 SDK 的具体接入时，必须同时阅读 `infrastructure-AGENTS.md` <!-- if-feature: infra -->
- 涉及缓存、数据库、文件系统或第三方 SDK 的接入时，先核对现有基础设施实现与配置<!-- unless-feature: infra -->

<!-- include: shared/application/code-organization.md -->

<!-- include: shared/application/kiss.md -->

<!-- include: shared/application/result-wrapping.md -->
- 异常处理使用 Azrng.Core 异常体系

### 异常处理规范
<!-- include: shared/application/azrng-exception-types.md -->
- 异常在 ViewModel 层捕获并转换为用户友好的提示信息
- 常驻进程（托盘 / 无窗体）必须保证单次操作失败不崩解主循环：顶层兜底见 `ui-AGENTS.md`「线程与消息循环规则」

<!-- include: shared/application/comment-rules.md -->

<!-- include: shared/application/anti-patterns.md -->


---

## 测试规则

<!-- include: shared/application/pre-commit-regression.md -->
<!-- include: shared/common/general-requirements.md -->

<!-- include: shared/application/view-layer-testing.md -->

<!-- include: shared/application/application-layer-testing.md -->

<!-- include: shared/backend/dotnet-build-isolation.md -->
<!-- include: shared/backend/background-write-races.md -->
<!-- include: shared/backend/background-worker-rules.md -->

<!-- include: shared/external-dependencies.md -->

<!-- include: shared/no-test-fallback.md -->

---
