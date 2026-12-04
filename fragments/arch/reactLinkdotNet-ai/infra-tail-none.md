## 交付口径（非容器化）

- 不生成 `Dockerfile` 与 `docker-compose.yml`，以 `dotnet publish` 产物 + 主机进程方式部署运行（systemd、IIS、Kestrel 直跑等）
- 模型相关环境变量通过主机环境变量或 `.env` 注入，交付物必须包含环境变量清单（`.env.example`）
- 部署脚本或启动命令变更时，同步更新交付物清单与运行文档

---

<!-- include: shared/infra/pre-commit-regression-no-docker.md -->

<!-- include: shared/no-test-fallback.md -->

---
