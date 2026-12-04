- 前端 API 请求统一指向 `http://localhost:8080`，通过环境变量 `VITE_API_BASE_URL` 配置，不允许硬编码。
- 端口与 API 基址的唯一事实来源是 `design-system.yaml`，两处修改必须同步。

---

## 交付口径（非容器化）

- 不生成 `Dockerfile` 与 `docker-compose.yml`，以构建产物 + 主机进程方式部署运行（.NET `dotnet publish` + systemd / IIS、Python 构建 + uvicorn / gunicorn 直跑等）
- 交付物至少包含：构建产物目录、环境变量清单（`.env.example`）、启动命令与目标端口
- 部署脚本或启动命令变更时，同步更新交付物清单与运行文档

---

<!-- include: shared/infra/pre-commit-regression-no-docker.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->
