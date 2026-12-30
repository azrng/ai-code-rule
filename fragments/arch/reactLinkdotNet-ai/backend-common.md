### 接口 / 路由规则
- 单一职责的轻量端点（如 Agent 调用入口、健康检查、简单 CRUD）优先用 **Minimal API**
- 需要模型校验过滤器、复杂约定或团队更熟悉时，用 **Controller**（`[ApiController]` + `[Route("api/[controller]")]`）
- 两种风格可在同一项目并存，但同一业务域内保持一致，避免混用造成阅读负担
- Controller 只负责 HTTP 处理，不包含业务逻辑；注入 Application 层服务接口，不直接依赖 Infrastructure

### Application 层规则
- 服务类实现接口，接口定义在 `Interfaces/` 目录
- 服务方法必须是异步的（返回 `Task<T>`）
- 使用 DTO 进行数据传递，不直接暴露 Domain 实体
- 使用 AutoMapper 进行对象映射（如需要）
- 禁止在 Controller、Service、Repository、Entity、DTO 等 C# 类中使用主构造函数（Primary Constructor），统一使用显式构造函数
- 业务异常抛出继承自 `BaseException` 的自定义异常
- Agent 编排与工具调度属于应用层（见 `ai-AGENTS.md`）。通过客户端抽象调用模型，不在此层手拼模型请求

<!-- include: shared/backend/domain-layer.md -->

### Infrastructure 层规则
- DbContext 实现数据上下文，配置连接和映射
- 数据库结构变更按「数据库迁移规则」选工具。
- 仓储实现依赖注入，遵循仓储模式
- 外部服务（邮件、文件存储等）实现在此层
- 模型客户端（`IChatClient` 注册、模型选择）属于基础设施层（见 `ai-AGENTS.md`），向 Application 暴露抽象

<!-- include: shared/backend/code-organization-dotnet.md -->

<!-- include: shared/application/kiss.md -->

<!-- include: shared/backend/data-access-rules.md -->

### 数据库切换规范（SQLite ↔ PostgreSQL）
- 默认 Provider：SQLite（`UseSqlite`），连接串指向本地文件（如 `Data Source=app.db`）
- 升级 Provider：PostgreSQL（`UseNpgsql`），通过配置切换；切换只改 Provider 与连接串，不改业务层
- 不同 Provider 的差异（如大小写敏感、JSON、数组类型、并发）需在迁移与查询中注意，必要时在对应模块的 `doc/design/<module>/<feature>.md` 或 `doc/design/architecture.md` 记录
- 迁移脚本必须保证在两种 Provider 下都可执行或分别提供，避免只跑通一边

<!-- include: shared/backend/response-format.md -->
- 流式接口（如 Agent 输出）可不套 `ResultModel<T>`，按 `ai-AGENTS.md` 与 `doc-AGENTS.md` 约定的事件结构返回 <!-- if-feature: doc -->
- 流式接口（如 Agent 输出）可不套 `ResultModel<T>`，按 `ai-AGENTS.md` 约定的事件结构返回 <!-- unless-feature: doc -->

<!-- include: shared/backend/exception-handling.md -->
- 模型调用异常（超时、限流、空响应）需转换为可读的业务异常，不向上层泄漏 SDK 细节

<!-- include: shared/backend/redis-cache.md -->
- Redis 为可选项：仅在明确需要缓存时引入，默认不引入

### 数据库迁移规则
- **迁移工具优先级**：**PostgreSQL 优先用 `Azrng.SqlMigration`（SQL 脚本迁移）**；**SQLite（默认）及其他场景优先用 EF Core Migrations**
- 两种工具可在同一项目并存，但同一数据库的同一变更只走一种，避免重复执行或互相覆盖

**仅 `Azrng.SqlMigration` 适用**

<!-- include: shared/backend/sql-migration.md -->

**EF Core Migrations**

- 用 `dotnet ef migrations add` 生成，注意 SQLite 与 PostgreSQL 的大小写、JSON、并发等 Provider 差异。
- 应用启动时自动执行迁移（可选配置）；默认 SQLite 需注意文件锁与并发限制，生产场景再评估是否切 PostgreSQL

<!-- include: shared/backend/field-naming.md -->

<!-- include: shared/backend/id-wire-type.md -->

<!-- include: shared/backend/comment-rules.md -->

<!-- include: shared/backend/time-contract-rules.md -->
- 行内注释的关注点额外包括模型调用风险与降级；注释与 XML 注释中不得泄露模型密钥、Base URL 或真实生产地址

<!-- include: shared/application/anti-patterns.md -->


---

## 测试规则

<!-- include: shared/backend/pre-commit-regression.md -->
- AI / Agent 改动：按 `ai-AGENTS.md` 用 mock `IChatClient` 验证链路

<!-- include: shared/common/general-requirements.md -->

<!-- include: shared/backend/logging-rules.md -->

<!-- include: shared/backend/server-side-authorization.md -->

<!-- include: shared/backend/backend-testing.md -->
- AI 测试：mock `IChatClient`，不真实调用模型服务；Repository 测试注意 SQLite In-Memory 与 PostgreSQL 的行为差异

<!-- include: shared/backend/dotnet-build-isolation.md -->
<!-- include: shared/backend/background-write-races.md -->
<!-- include: shared/backend/background-worker-rules.md -->

<!-- include: shared/external-dependencies.md -->

<!-- include: shared/no-test-fallback.md -->

---
