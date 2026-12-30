---
rule_id: backend-agents
version: 1.45.0
last_updated: 2026-09-03
dependencies: [agents-root, ai-agents]
---

# 后端规则

> 本规则采用 **多项目整洁架构**（按工程引用分层）；数据库 **SQLite 默认、PostgreSQL 可选**；Redis 为 **可选**；含 AI 集成边界（详见 `ai-AGENTS.md`）。

## 适用范围

- 作用域：多项目整洁架构、服务端实现、接口、服务、数据访问、异常处理与后端测试
- 触发场景：涉及接口、Service、Repository、异常处理、AI 集成边界或测试时阅读

---

## 技术栈

### 后端
- .NET + ASP.NET Core（Minimal API 与 Controller 按场景选用，详见「接口 / 路由规则」）；版本以仓库现有 `TargetFramework` 为准，不主动升级，新项目先联网检索当前最新正式版
- **多项目整洁架构**：沿用仓库现有工程划分，启用 AI 不改变工程边界
<!-- include: arch/reactLinkdotNet-ai/backend-stack.md -->

## 后端规则（多项目整洁架构）

- Web 宿主负责路由、鉴权、依赖注册和启动，业务用例放在 Application。核对工程引用和实际类型，Domain 不依赖 Web、ORM、基础设施或模型 SDK。
- Application 依赖领域与抽象，Infrastructure 实现数据访问和外部服务适配。已有独立持久化工程时，沿用其映射、迁移入口与各数据库脚本链路。
- Agent 编排和工具调用归应用层，模型客户端实现归基础设施层。保留已有 AI 工程，按接口跨层调用，禁止循环引用。
- 工程名按仓库实际映射，不因示例新建工程或合并现有工程。测试覆盖受影响的应用用例及宿主集成边界。

<!-- include: arch/reactLinkdotNet-ai/backend-common.md -->
