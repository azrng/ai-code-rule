- 前端 API 基址通过环境变量配置（基线变量 `VITE_API_BASE_URL`，指向后端服务），变量名与取值以 `design-system.yaml` `api_base_url` 为准，不允许硬编码 <!-- if-feature: design-system -->
- VITE_API_BASE_URL 由项目环境变量配置并指向后端服务，禁止硬编码 API 地址。 <!-- unless-feature: design-system -->
<!-- include: shared/infra/ports-source-of-truth.md -->

---

## 交付口径（非容器化）

- 不生成 `Dockerfile` 与 `docker-compose.yml`，以构建产物 + 主机进程方式部署运行（.NET `dotnet publish` + systemd / IIS、Python 构建 + uvicorn / gunicorn 直跑等）
- 交付物至少包含：构建产物目录、环境变量清单（`.env.example`）、启动命令与目标端口
- 部署脚本或启动命令变更时，同步更新交付物清单与运行文档

---

<!-- include: shared/infra/pre-commit-regression-no-docker.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->
