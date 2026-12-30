---
rule_id: infra-agents
version: 1.33.0
last_updated: 2026-09-02
dependencies: [agents-root]
---

# 基础设施规则

<!-- include: shared/infra/scope.md -->

---

<!-- include: shared/infra/advisory-docker.md -->
---

## 默认端口

| 服务 | 容器内端口 | 宿主机映射端口 |
| --- | --- | --- |
| 后端（uvicorn） | 8000 | 8000 |
| 数据库（PostgreSQL，启用时） | 5432 | 5432 |
| 缓存（Redis，启用时） | 6379 | 6379 |

- 数据库与 Redis 仅在项目实际启用对应能力时才纳入 Compose 编排，并同样补充健康检查或启动等待策略。
- 若宿主机端口冲突，优先调整 Compose 映射端口（宿主机侧），容器内端口保持不变。

---

## Docker 规范

### Dockerfile

- 使用多阶段构建
- 基础镜像选择 `python:<版本>-slim`，版本与项目 `pyproject.toml` 锁定的 Python 版本保持一致
- 使用 `non-root` 用户运行
- 不在镜像中包含密钥或敏感信息
- 安装依赖禁用缓存（pip 用 `--no-cache-dir`，uv 用 `--no-cache`）。builder 只安装第三方依赖，使用 uv 时按锁文件执行 `uv sync --no-cache --frozen --no-install-project --no-dev`。
- 运行阶段复制虚拟环境、应用源码及按需启用的迁移目录。多阶段示例见 python-backend-howto。

### Docker Compose

- 默认包含 `app` 服务；`db`（PostgreSQL）与 `redis` 仅在项目实际启用数据库 / 缓存时纳入编排
- 纳入编排的服务配置健康检查（`healthcheck`）
- 端口冲突时调整宿主机端口映射
- 实现后必须执行构建并验证容器启动

---

<!-- include: shared/infra/service-delivery.md -->

---

<!-- include: shared/infra/pre-commit-regression.md -->

<!-- include: shared/no-test-fallback.md -->
