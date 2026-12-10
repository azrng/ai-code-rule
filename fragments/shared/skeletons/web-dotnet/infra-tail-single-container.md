- Redis 仅在项目实际启用 `Common.Cache.Redis` 时才纳入 Compose 编排，并同样补充健康检查或启动等待策略。
- 前端 API 基址：开发环境按 `design-system.yaml` `api_base_url` 配置（基线变量 `VITE_API_BASE_URL`）；生产构建后由后端同进程同端口供静态与 API，请求走同源相对路径，生产构建未注入开发用变量时请求层按空基址处理，不允许硬编码 <!-- if-feature: design-system -->
- 开发环境通过项目环境变量配置 API 基址，基线变量为 VITE_API_BASE_URL；生产部署走同源相对路径，未注入开发变量时使用空基址。 <!-- unless-feature: design-system -->
<!-- include: shared/infra/ports-source-of-truth.md -->

---

## 单容器装配规则

- 仓库只保留一份多阶段 `Dockerfile`：builder 阶段构建前端，产物复制进后端运行镜像，不维护前端独立镜像
- 容器内单端口（后端监听端口）同时服务静态资源与 API，`EXPOSE` 与 Compose 映射只保留该端口；端口取值以 `design-system.yaml` `default_ports.backend` 为准（基线值见「默认端口」表），应用监听、`EXPOSE` 与映射三处一致 <!-- if-feature: design-system -->
- 容器内单端口同时服务静态资源与 API。应用监听、Dockerfile EXPOSE 与 Compose 映射三处一致，端口按现有部署配置或上表基线确定。 <!-- unless-feature: design-system -->
- 镜像构建阶段不注入绝对 API 地址（生产请求走同源相对路径）；项目请求层确需基址配置时，配置方式与取值以 `design-system.yaml` `api_base_url` 为准——构建期变量在镜像构建阶段传入，运行时环境变量改变不了已构建的前端产物 <!-- if-feature: design-system -->
- 生产请求走同源相对路径。前端确需构建期变量时，在镜像构建阶段注入，运行时变量不会改变已构建的前端产物。 <!-- unless-feature: design-system -->

---

## Docker 规则

<!-- include: shared/infra/general-requirements.md -->

<!-- include: shared/infra/docker-delivery-web.md -->

<!-- include: shared/infra/docker-multi-arch.md -->

---

<!-- include: shared/infra/pre-commit-regression.md -->

<!-- include: shared/no-test-fallback.md -->

<!-- include: shared/application/anti-patterns.md -->
