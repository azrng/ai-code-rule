## 单容器装配规则

- 仓库只保留一份多阶段 `Dockerfile`：builder 阶段构建前端，产物复制进后端运行镜像，不维护前端独立镜像
- 容器内单端口（后端监听端口）同时服务静态资源与 API，`EXPOSE` 与 Compose 映射只保留该端口
- 前端构建参数（如 `VITE_API_BASE_URL`）在镜像构建阶段注入，不在运行时依赖外部前端环境变量

---

## Docker 规则

<!-- include: shared/infra/general-requirements.md -->
- 部署链路要可追踪
- SQLite 默认场景下，数据文件通过卷挂载持久化，避免写进容器可写层

<!-- include: shared/infra/docker-delivery-web.md -->
- 模型对接配置的新增或修改同样触发上述容器化验证；验证清单额外包括：模型调用链路是否可达（密钥已注入，非真实业务调用可通过健康检查 / 日志确认配置加载）

<!-- include: shared/infra/docker-multi-arch.md -->

<!-- include: shared/infra/pre-commit-regression.md -->

<!-- include: shared/no-test-fallback.md -->

---
