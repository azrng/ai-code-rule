---
rule_id: backend-agents
version: 1.45.0
last_updated: 2026-09-03
dependencies: [agents-root, ai-agents]
---

# 后端规则

> 本规则采用 **单项目整洁架构**（单 .csproj，按依赖方向分层）；数据库 **SQLite 默认、PostgreSQL 可选**；Redis 为 **可选**；含 AI 集成边界（详见 `ai-AGENTS.md`）。

## 适用范围

- 作用域：单项目整洁架构、服务端实现、接口、服务、数据访问、异常处理与后端测试
- 触发场景：涉及接口、Service、Repository、异常处理、AI 集成边界或测试时阅读

---

## 技术栈

### 后端
- .NET + ASP.NET Core（Minimal API 与 Controller 按场景选用，详见「接口 / 路由规则」）；版本以仓库现有 `TargetFramework` 为准，不主动升级，新项目先联网检索当前最新正式版
- **单项目整洁架构**：一个 `.csproj`，项目内用文件夹遵循整洁架构依赖方向
<!-- include: arch/reactLinkdotNet-ai/backend-stack.md -->

## 推荐目录结构（单项目整洁架构）

- 后端聚焦在 `backend/` 下，单个启动项目即可。

```text
backend/
├── src/
│   └── YourProject/                     # 单个项目（一个 .csproj）
│       ├── Domain/                      # 领域层：零外部依赖
│       │   ├── Entities/                # 领域实体
│       │   ├── ValueObjects/            # 值对象
│       │   ├── Enums/                   # 枚举
│       │   ├── Events/                  # 领域事件
│       │   └── Exceptions/              # 领域异常
│       ├── Application/                 # 应用层：依赖 Domain
│       │   ├── Services/                # 应用服务接口与实现
│       │   ├── Interfaces/              # 应用服务接口
│       │   ├── DTOs/                    # 数据传输对象（按业务域拆分）
│       │   └── Mappings/                # 对象映射配置
│       ├── Infrastructure/              # 基础设施层：依赖 Application / Domain
│       │   ├── Data/
│       │   │   ├── Context/             # DbContext
│       │   │   ├── Configurations/      # EF Core 实体配置
│       │   │   ├── Migrations/          # EF Core 迁移文件（SQLite 默认场景）
│       │   │   └── Repositories/        # 仓储实现
│       │   └── Services/                # 外部服务实现（邮件、文件存储等；模型客户端在 AI/Clients/）
│       ├── AI/                          # AI 能力（见 ai-AGENTS.md）
│       │   ├── Clients/                 # IChatClient 注册与封装
│       │   ├── Agents/                  # Agent 定义与编排
│       │   ├── Tools/                   # Function Calling 工具
│       │   ├── Skills/                  # Skills 集合
│       │   ├── Prompts/                 # Prompt 模板
│       │   └── Options/                 # AIOptions 等配置
│       ├── Endpoints/                   # 接口入口（Minimal API 端点 或 Controllers）
│       │   └── ...                      # 按业务域组织端点映射或 Controller
│       ├── Program.cs                   # 应用入口（DI、中间件、IChatClient 注册）
│       ├── appsettings.json             # 配置文件
│       └── YourProject.csproj
├── tests/
│   ├── YourProject.UnitTests/
│   └── YourProject.IntegrationTests/
├── 部署文件                # 按 infra-AGENTS.md 部署拓扑生成 <!-- if-feature: infra -->
└── backend.sln
```

> 物理单层、逻辑整洁：文件夹依赖方向严格遵守「Domain ← Application ← Infrastructure / AI，Endpoints 为入口」。将来需要拆工程时，把文件夹升级为独立项目，代码几乎不动。

---

## 后端规则（单项目整洁架构）

### 分层依赖规则
```
Endpoints → Application → Domain ← Infrastructure / AI
                ↑____________________|
```
- `Domain`：无外部依赖，包含核心业务模型
- `Application`：依赖 Domain，定义服务接口和 DTO；Agent 编排放此层
- `Endpoints`：依赖 Application，处理 HTTP 请求（Minimal API 或 Controller）
- `Infrastructure`：依赖 Application 和 Domain，实现数据访问、外部服务（邮件、文件存储等）
- `AI`：平级 feature 文件夹，集中放所有 AI 代码；其中 `Clients/` 逻辑偏基础设施、`Agents/` 逻辑偏应用层、`Tools/` 是对 Domain / Repository 的薄封装

<!-- include: arch/reactLinkdotNet-ai/backend-common.md -->
