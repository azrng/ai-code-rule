- Redis 仅在项目实际启用 `Common.Cache.Redis` 时才纳入 Compose 编排，并同样补充健康检查或启动等待策略。
- 前端 API 请求开发环境指向 `http://localhost:8080`，通过环境变量 `VITE_API_BASE_URL` 配置；生产构建后由后端同进程同端口供静态与 API，前端请求走同源相对路径，不允许硬编码。
- 端口与 API 基址的唯一事实来源是 `design-system.yaml`，两处修改必须同步。

---

## 单容器装配规则

- 仓库只保留一份多阶段 `Dockerfile`：builder 阶段构建前端，产物复制进后端运行镜像，不维护前端独立镜像
- 容器内单端口（后端监听端口）同时服务静态资源与 API，`EXPOSE` 与 Compose 映射只保留该端口
- 前端构建参数（如 `VITE_API_BASE_URL`）在镜像构建阶段注入，不在运行时依赖外部前端环境变量

---

## Docker 规则

<!-- include: shared/infra/general-requirements.md -->

<!-- include: shared/infra/docker-delivery-web.md -->

<!-- include: shared/infra/docker-multi-arch.md -->

---

<!-- include: shared/infra/pre-commit-regression.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->
