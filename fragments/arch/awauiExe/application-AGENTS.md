---
rule_id: application-agents
version: 1.0.0
last_updated: 2026-12-23
dependencies: [agents-root]
---

# 应用层规则

<!-- include: shared/application/scope.md -->

---

## 技术栈

- 状态与命令默认用 AwAUI 信号模型：`State<T>` / `Computed<T>`，跨组件共享经 `Use<T>()`；Store 承担传统 ViewModel 职责（状态 + 命令编排）
- 需要 MVVM 模式时用 `AwAUI.Mvvm`，同一项目不与信号模型混用两套状态体系
- `Azrng.Core.Json`：基于 `System.Text.Json` 的 JSON 序列化

<!-- include: shared/application/advisory.md -->

---

### 阶段 2 — 业务逻辑实现（业务实现角色主导）

**触发条件**：用户发出「开始业务逻辑开发」指令

**入场要求**：界面视图已完成，`src/AppName/Models/DTOs/` 契约文件已明确

**工作内容**：
1. 严格按照 DTO 中的类型定义实现 Store 命令编排与 Service 层逻辑
2. 遵循 `Store → Service → Repository → Model` 完整分层
3. 涉及数据访问或数据库结构变更时，结合 `infrastructure-AGENTS.md` 同步补齐仓储实现与迁移脚本 <!-- if-feature: infra -->
3. 涉及数据访问或数据库结构变更时，结合项目基础设施实现约定同步补齐仓储实现与迁移脚本 <!-- unless-feature: infra -->
4. 每个关键服务方法和关键 Store 命令都必须可通过测试独立验证

**字段命名约定**：
- C# 类型 / 属性：PascalCase
- DTO / 序列化字段：遵循当前协议约定并保持一致
- 数据库存储字段和映射规则见 `infrastructure-AGENTS.md` <!-- if-feature: infra -->
- 数据库存储字段和映射规则见项目基础设施实现约定<!-- unless-feature: infra -->

**门控规则**：
- 核心业务逻辑单元测试通过后，才允许进入阶段 3

---

## 应用层规则

### 分层边界规则
- `组件 → Store → Service → Repository → Model`：组件只负责展示（构建节点树），Store 负责状态与命令编排，Service 负责业务逻辑，Repository 负责数据访问边界，Model 负责领域数据表达
- Store 是组件层的唯一业务状态来源：组件从 Store 读信号、调用命令方法，不在组件内自建业务状态
- Service 负责业务逻辑、流程编排和规则校验，不感知组件与节点
- Repository 是数据访问边界，具体实现细则见 `infrastructure-AGENTS.md` <!-- if-feature: infra -->
- Repository 是数据访问边界，具体实现细则见项目基础设施实现约定 <!-- unless-feature: infra -->
- Model / DTO 负责承载业务数据，不在其中夹带 UI 行为

### 目录职责映射

按职责将类放到对应目录，文件命名与类名保持一致；界面组件的组织见 `ui-AGENTS.md`。

| 目录 | 放什么类 | 命名约定 |
| --- | --- | --- |
| `Stores/` | 信号 store（状态 + 命令编排，一个业务域一个 store） | `{业务域}Store.cs` |
| `Services/Interfaces/` | 服务接口 | `I{业务域}Service.cs` |
| `Services/Implementations/` | 服务实现 | `{业务域}Service.cs` |
| `Models/Entities/` | 数据实体，一类一文件 | `{实体名}.cs` |
| `Models/DTOs/` | DTO（视图与业务层契约），一类一文件 | `{名称}Dto.cs` |

存量工作台新增功能时，沿用项目已有分层。例如新增导出功能，窗口的选项状态、执行命令与异步协调归入 `Stores/`，可独立验证的导出计划构建与参数校验提取到 `Services/` 并补单元测试，避免把这些职责继续堆进窗口类。

### 状态与命令规则
- store 职责单一：一个 store 只承载一个业务域的状态与命令，状态持续膨胀时按业务域拆分，禁止巨型 store 类
- 信号持有收敛在 store 内：`State<T>` 私有持有、对外提供只读访问与命令方法，禁止界面层直接改写内部信号绕过命令语义
- 派生状态用 `Computed<T>` 表达，不用手动同步或重复赋值
- 命令执行后的成功、失败、空状态必须显式反馈到界面状态
- 异常在 Store / Service 层转换为用户友好的提示信息，不把底层异常原样暴露给用户
- 跨组件协作经共享 store 或显式服务，不依赖静态全局状态

<!-- include: shared/application/service-layer-dotnet.md -->

<!-- include: shared/application/dto-rules.md -->

<!-- include: shared/application/code-organization.md -->

<!-- include: shared/application/kiss.md -->

<!-- include: shared/application/result-wrapping.md -->

### 异常处理规范
<!-- include: shared/application/azrng-exception-types.md -->
- 禁止抛出非 Azrng 体系的随意自定义异常
- 异常处理应尽量保留可定位信息，同时对用户输出友好、可理解的提示

<!-- include: shared/application/comment-rules.md -->

<!-- include: shared/application/anti-patterns.md -->


---

## 测试规则

<!-- include: shared/application/pre-commit-regression.md -->

<!-- include: shared/common/general-requirements.md -->

<!-- include: shared/application/application-layer-testing.md -->
<!-- include: shared/backend/dotnet-build-isolation.md -->
<!-- include: shared/backend/background-write-races.md -->
<!-- include: shared/backend/background-worker-rules.md -->

<!-- include: shared/external-dependencies.md -->

<!-- include: shared/no-test-fallback.md -->

---
