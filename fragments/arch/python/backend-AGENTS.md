---
rule_id: backend-agents
version: 1.45.0
last_updated: 2026-09-03
dependencies: [agents-root]
---

# 后端规则

<!-- include: shared/backend/scope.md -->

---

<!-- include: shared/application/tech-choice.md -->

---

<!-- include: shared/backend/advisory.md -->
---

## 技术栈

### 核心框架

- Python 3.12+ 配类型注解。FastAPI（`fastapi`）运行于 ASGI，推荐 `uvicorn[standard]`。Pydantic V2（`pydantic`）做校验与序列化。
- 仅需数据库时用异步 SQLAlchemy 2.0+（`sqlalchemy[asyncio]`）和 Alembic（`alembic`）。

### 常用库

- 异步 HTTP 用 `httpx`，结构化日志用 `loguru`，环境与配置用 `pydantic-settings`。按需用 `redis[hiredis]` 做缓存与消息队列、`celery[redis]` 做异步任务。
- 测试用 `pytest`、`pytest-asyncio` 和 `httpx`。检查和格式化用 `ruff` 取代 flake8、isort、black。

### 包管理

使用 **uv** 作为包管理工具（替代 pip），统一管理依赖和虚拟环境；常用命令（init / add / add --dev / sync）见 python-backend-howto 技能，未导入技能时按 uv 官方文档执行。

### 数据库支持（可选）

当项目需要数据库时，默认 PostgreSQL（推荐 `asyncpg` 驱动），可选：

- MySQL / MariaDB（`aiomysql`）
- SQLite（`aiosqlite`，仅开发/测试）
- SQL Server（`aioodbc`）

asyncpg 时间语义约定：

- `timestamptz` 列返回带时区的 aware datetime，`timestamp` 列返回 naive datetime；同一项目内统一一种语义，禁止 naive / aware 混用后直接比较或写回数据库
- 时间字段统一一种约定（如全部 aware UTC 或全部 naive 本地时间），跨语义转换只在服务层显式完成，不在 Pydantic 序列化时隐式处理

### 依赖注入

使用 FastAPI 原生 `Depends` 机制进行依赖注入，结合 `Annotated` 类型注解实现声明式注入。

---

## 项目结构

- 后端根放 `.env.example`、`pyproject.toml`（PEP 621）、自动生成的 `uv.lock` 和 `tests/`（`conftest.py`、`unit/`、`integration/`、`e2e/`）。完整目录树见 python-backend-howto。
- `app/` 及其子包保留 `__init__.py`。入口 `main.py`、配置 `config.py`、全局依赖 `dependencies.py`、异常 `exceptions.py`，中间件在 `middleware/`（`error_handler.py`、`logging.py`）。
- `app/` 内路由注册用 `api/v1/router.py`，公共依赖用 `api/deps.py`。业务在 `services/`，接口在其 `interfaces/`。DTO 基类在 `schemas/base.py`，缓存和工具用 `cache/redis.py`、`utils/helpers.py`。
- 仅有数据库时保留 `app/database.py`（引擎与会话）、`app/models/`（`base.py`、`entities/`）、`app/repositories/base.py` 与根下 `migrations/`（`env.py`、`alembic.ini`、`versions/`）。
- 项目根保留 `AGENTS.md`、`CLAUDE.md`、`GEMINI.md`、`GROK.md` 和 `TASK.md`。
- 文档从 `doc/index.md` 导航需求与设计。 <!-- if-feature: doc -->
- 部署文件按 `infra-AGENTS.md` 拓扑生成。 <!-- if-feature: infra -->

---

## {{slot:py-stage-title}}

**触发条件**：用户发出「开始开发」或「开始后端开发」指令

**入场要求**：{{slot:py-stage-entry}}

**工作内容**：
1. 先根据需求定位涉及的层级（路由、服务、数据访问、Schema），再在正确层内实现对应职责。
2. 保持依赖方向正确：路由只编排服务，服务不感知 HTTP 细节，数据访问不包含业务规则。
3. 所有增删改必须真实生效，并能通过 Swagger 或测试独立验证。
4. 涉及数据库结构变更时，同步补齐 Alembic 迁移脚本和初始化说明。

**门控规则**：
- 关键接口路径已可通过 Swagger 独立验证。
- 核心业务改动已补测试或在交付说明中解释未补原因。
- 分层职责与依赖方向未被破坏。
- 后续实现发现契约缺口时，按 `collaboration-AGENTS.md`「纠错、回退与重构」回到 Schema / 接口定义变更流程，不在实现层绕过契约。

---

## 后端开发规则

### API 路由层（Controller）

- 路由只处理 HTTP，不写业务。用 `APIRouter` 按版本隔离（`api/v1/`），用 `async def`、Pydantic 请求体验证与 `Depends` 服务注入。

### 服务层（Service）

- 核心业务用 `Protocol` 定义服务接口，方法一律 `async`。传输用 Pydantic Schema（DTO），禁止直接暴露 ORM 模型。
- 各层代码模板见 python-backend-howto，未导入时按本规则和 FastAPI / SQLAlchemy 官方文档实现。

### 数据模型（Model）

#### ORM 模型（SQLAlchemy，可选）

- 声明式映射配 `Mapped`，继承含 `id`、`created_at`、`updated_at`、`is_deleted` 的统一 `Base`。

#### Pydantic Schema（DTO）

- 按用途拆分 `*Request`（创建、更新、查询参数）、`*Response`（返回数据）、`*Filter`（查询过滤）。

### 数据访问层（Repository，可选）

- SQLAlchemy 2.0 用 `AsyncSession` 异步执行 `select` / `execute`，按 `is_deleted` 过滤软删除。通用 Repository 封装 CRUD，专用仓储继承扩展。

### 统一响应格式
- 所有路由无论成功失败均用 `ResultResponse[T]`（code / message / data）。

### 异常处理

定义五种标准业务异常，由全局异常处理中间件统一捕获：

| 异常类 | HTTP 状态码 | 用途 |
|--------|-------------|------|
| `BusinessException` | 400 | 通用业务逻辑错误 |
| `ParameterException` | 422 | 参数校验错误 |
| `NotFoundException` | 404 | 资源未找到 |
| `ForbiddenException` | 403 | 权限不足 |
| `InternalServerException` | 500 | 服务器内部错误 |

### 缓存

- **分布式缓存**：使用 `redis.asyncio` 封装 `RedisProvider`
- **本地缓存**：使用 `cachetools` 的 `TTLCache`
- **两级缓存**：先查本地缓存，未命中再查 Redis

### 数据库迁移（可选）

- 使用 **Alembic** 进行数据库版本管理
- 迁移脚本自动生成后必须检查并确认
- 每个迁移必须包含 **upgrade** 和 **downgrade**
- 生产环境执行迁移前必须备份数据库

### API 文档

FastAPI 自带 Swagger UI 和 ReDoc，确保：
- 所有路由添加 `summary` 和 `description`
- 使用 `response_model` 明确响应类型
- Pydantic 模型添加 `description` 字段说明
- 按 `tags` 分组管理接口

### 命名规范
- 文件、函数、方法、变量、数据库表和列用 snake_case，表名用复数。类用 PascalCase，常量和环境变量用 UPPER_SNAKE_CASE。API 路径用小写复数 kebab-case（`/api/v1/user-roles`）。

### 代码组织规范
- 一个文件只放一个主对象：路由处理、Service、Repository、ORM Model、Pydantic Schema、配置类各自独立文件，文件名与主对象一致。
- 数据契约（请求 / 响应 / DTO / Schema）按业务域分文件定义（`schemas/requests/`、`schemas/responses/`），不合并到一个 `models.py` / `schemas.py`。
- 触发拆分的信号：单文件出现多个主类、函数或字段持续堆叠、模块跨多个不相关业务。
- 允许例外：紧耦合的常量、Protocol 接口分组、测试 fixture。
<!-- include: shared/application/comment-discipline.md -->

---

## 测试规则

<!-- include: shared/backend/pre-commit-regression.md -->

<!-- include: shared/backend/logging-rules.md -->

<!-- include: shared/backend/server-side-authorization.md -->

### 测试框架

- **pytest** + **pytest-asyncio** 作为测试框架
- API 集成测试使用 `httpx.AsyncClient` 与 `httpx.ASGITransport`。测试依赖启动或关闭钩子时，由 fixture 管理应用生命周期。
- 测试中使用 `aiosqlite` 内存数据库，不依赖真实数据库

### 测试分类

| 类型 | 说明 | 示例 |
|------|------|------|
| 单元测试 | Mock 外部依赖，测试单一函数/类 | Service 层逻辑测试 |
| 集成测试 | 测试多组件协作，使用内存数据库 | Repository 数据访问测试 |
| API 测试 | 通过 ASGITransport 在进程内发起异步请求 | 验证路由、参数校验、响应与异常映射 |

### 测试规范

- 测试文件命名：`test_*.py`
- 测试函数命名：`test_<功能>_<场景>_<预期结果>`
- 每个测试独立，不依赖执行顺序
- 使用 `fixtures`（conftest.py）管理测试数据
- 覆盖率目标：核心业务逻辑 ≥ 80%；pytest fixture 与 API 测试示例见 python-backend-howto 技能

### 验证命令

Python 验证优先使用 uv 的临时依赖执行方式，不要求预装开发依赖：

- 测试：`uv run --with pytest --with pytest-asyncio --with httpx python -m pytest ...`
- 代码质量检查：`uv run --with ruff ruff check ...`

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->

---
