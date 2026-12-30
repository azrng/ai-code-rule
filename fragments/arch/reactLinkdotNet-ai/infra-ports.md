### 部署
- Docker + Docker Compose
- 数据库：SQLite 默认（文件持久化）；PostgreSQL 可选（生产 / 并发场景）

### 数据库与缓存策略
- **默认 SQLite**：无额外服务依赖，数据文件挂载到宿主机卷即可持久化；适合本地开发与 MVP
- **可选 PostgreSQL**：出现并发、并发写入、大容量或生产部署需求时切换；切换通过 EF Core Provider 与连接串完成
- **缓存（Redis）**：默认不部署；确有热点 / 会话缓存需求时再作为可选 Compose 服务加入
- Compose 中数据库服务按需启用；默认配置应让 `docker compose up` 只起前后端 + SQLite 文件即可用

### 默认端口
| 服务                 | 容器内端口 | 宿主机映射端口 |
| -------------------- | ---------- | -------------- |
| 前端（React + Vite） | 3000       | 3000           |
| 后端（.NET）         | 8080       | 8080           |
| 数据库（PostgreSQL，可选） | 5432  | 5432           |
| 数据库（SQLite，默认）    | —     | 文件卷挂载，无端口 |
| 缓存（Redis，启用时） | 6379       | 6379           |

- Redis 仅在项目实际启用 `Common.Cache.Redis` 时才纳入 Compose 编排，并同样补充健康检查或启动等待策略。
- 若宿主机端口冲突，优先调整 Compose 映射端口（宿主机侧），容器内端口保持不变
- 前端 API 基址通过环境变量配置（基线变量 `VITE_API_BASE_URL`，指向后端服务），变量名与取值以 `design-system.yaml` `api_base_url` 为准，不允许硬编码 <!-- if-feature: design-system -->
- VITE_API_BASE_URL 由项目环境变量配置并指向后端服务，禁止硬编码 API 地址。 <!-- unless-feature: design-system -->
<!-- include: shared/infra/ports-source-of-truth.md -->
- 容器部署还须交叉核对 Dockerfile `EXPOSE` 和 Compose / chart 的实际映射。

### 模型相关环境变量（AI 产品核心配置）
- 模型密钥、端点、模型名一律通过环境变量注入，不得入库、不得入镜像、不得下发前端
- 变量命名（实际以 `appsettings` 与 `AIOptions` 为准）：

| 变量名（示例） | 作用 | 是否必填 |
| -------------- | ---- | -------- |
| `AI__Provider` | 模型提供方（OpenAI / DeepSeek / Azure / GitHub / 本地） | 是 |
| `AI__Endpoint` | 模型 Base URL（兼容 OpenAI 接口） | 是 |
| `AI__ApiKey` | 模型密钥 | 是 |
| `AI__ModelId` | 默认模型名 | 是 |
| `AI__Temperature` | 采样温度 | 否 |
| `AI__MaxOutputTokens` | 单次最大输出 token | 否 |
| `AI__Timeout` | 调用超时（秒） | 否 |

- 新增模型相关变量时，必须同步更新 `.env.example`、`appsettings` 与本文件
- 多模型场景（对话模型 + Embedding 模型）按 `AI__*` / `Embedding__*` 前缀分组管理

---
